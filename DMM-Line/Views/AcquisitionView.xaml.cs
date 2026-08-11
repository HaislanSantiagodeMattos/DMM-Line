using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Theming;
using DMM_Line.Common.Tests;
using DMM_Line.ViewModels.Formatting;
using DMM_Line.ViewModels.Instruments;
using DMM_Line.ViewModels.Pages;
using ScottPlot;
using Wpf.Ui.Appearance;
using MediaColor = System.Windows.Media.Color;
using MediaSolidColorBrush = System.Windows.Media.SolidColorBrush;
using MediaColorConverter = System.Windows.Media.ColorConverter;

namespace DMM_Line.Views
{
    public partial class AcquisitionView : UserControl
    {
        private const string PlotSymbolFontName = "Segoe UI Symbol";
        private readonly List<double> _hantekXs = [];
        private readonly List<double> _hantekYs = [];
        private readonly List<double> _ty720Xs = [];
        private readonly List<double> _ty720Ys = [];
        private readonly List<double> _hpXs = [];
        private readonly List<double> _hpYs = [];
        private readonly List<PendingSample> _pendingSamples = [];
        private readonly object _plotLock = new();
        private readonly object _pendingSamplesLock = new();
        private readonly SemaphoreSlim _configurationApplyLock = new(1, 1);
        private ScottPlot.Plottables.Scatter? _hantekScatter;
        private ScottPlot.Plottables.Scatter? _ty720Scatter;
        private ScottPlot.Plottables.Scatter? _hpScatter;
        private IYAxis? _signalLeftAxis;
        private IYAxis? _signalRightAxis;
        private bool _plotsInitialized;
        private CancellationTokenSource? _acquisitionCts;
        private Task? _acquisitionTask;
        private Stopwatch? _acquisitionStopwatch;
        private bool _isPaused;
        private bool _plotDirty;
        private int _configurationRevision;
        private IAcquisitionTestSession? _testSession;
        private bool _signalAutoFollow = true;

        public AcquisitionView()
        {
            InitializeComponent();
            Loaded += AcquisitionView_Loaded;
            Unloaded += AcquisitionView_Unloaded;
            plot_Signal.MouseEnter += (_, _) => plot_Signal.Focus();
            plot_Signal.MouseWheel += (_, _) => _signalAutoFollow = false;
            plot_Signal.MouseLeftButtonDown += (_, _) => _signalAutoFollow = false;
            plot_Signal.MouseRightButtonDown += (_, _) => _signalAutoFollow = false;
            btn_StartAcquisition.Click += Btn_StartAcquisition_Click;
            btn_PauseAcquisition.Click += Btn_PauseAcquisition_Click;
            btn_StopAcquisition.Click += Btn_StopAcquisition_Click;
        }

        private async void AcquisitionView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_plotsInitialized)
            {
                ApplySampleColumnHeaders();
                ConfigureSignalPlot(DataContext as AcquisitionViewModel);
                return;
            }

            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);

            if (DataContext is AcquisitionViewModel vm)
            {
                vm.PropertyChanged -= AcquisitionViewModel_PropertyChanged;
                vm.PropertyChanged += AcquisitionViewModel_PropertyChanged;
            }

            cb_HantekNplc.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HantekSampleRate.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HantekMeasurementType.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HantekRange.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_Ty720MeasurementType.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_Ty720SampleRate.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpResolution.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpSampleRate.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpMeasurementType.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpRange.SelectionChanged += AcquisitionConfiguration_SelectionChanged;

            ApplySampleColumnHeaders();
            ApplyAcquisitionButtonTheme();
            ConfigureSignalPlot(DataContext as AcquisitionViewModel);
            SyncConnectedTabs();
            SubscribeThemeService();
            _plotsInitialized = true;
        }

        private async void Btn_StartAcquisition_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AcquisitionViewModel vm)
            {
                return;
            }

            if (vm.IsAcquisitionPaused && _acquisitionTask is not null && !_acquisitionTask.IsCompleted)
            {
                _isPaused = false;
                _acquisitionStopwatch?.Start();
                vm.ResumeAcquisition();
                return;
            }

            if (vm.IsAcquisitionRunning)
            {
                return;
            }

            if (!TryCreateChannels(vm, out List<AcquisitionChannel> channels, out string validationMessage))
            {
                if (vm.IsHantekConnected && string.IsNullOrWhiteSpace(vm.HantekDisplayStatus))
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.HantekHdm3065, validationMessage);
                }

                if (vm.IsTy720Connected && string.IsNullOrWhiteSpace(vm.Ty720DisplayStatus))
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.YokogawaTy720, validationMessage);
                }

                if (vm.IsHpConnected && string.IsNullOrWhiteSpace(vm.HpDisplayStatus))
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.Hp3478A, validationMessage);
                }

                return;
            }

            TimeSpan configuredDuration = vm.GetConfiguredDuration();
            if (configuredDuration <= TimeSpan.Zero)
            {
                string message = "Selecione um período de coleta maior que zero.";
                if (vm.IsHantekConnected)
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.HantekHdm3065, message);
                }

                if (vm.IsHpConnected)
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.Hp3478A, message);
                }

                return;
            }

            (bool shouldStart, IAcquisitionTestSession? testSession) = await vm.PrepareTestSessionAsync();
            if (!shouldStart)
            {
                return;
            }

            if (_testSession is not null)
            {
                await _testSession.DisposeAsync();
                _testSession = null;
            }

            _testSession = testSession;

            _acquisitionCts?.Cancel();
            _acquisitionCts = new CancellationTokenSource();
            _acquisitionStopwatch = Stopwatch.StartNew();
            _isPaused = false;
            _signalAutoFollow = true;

            _hantekXs.Clear();
            _hantekYs.Clear();
            _ty720Xs.Clear();
            _ty720Ys.Clear();
            _hpXs.Clear();
            _hpYs.Clear();

            vm.ResetAcquisitionData();
            vm.BeginAcquisition();
            ConfigureSignalPlot(vm);

            CancellationTokenSource currentCts = _acquisitionCts;
            Task[] channelTasks = channels
                .Select(channel => Task.Run(() => RunChannelLoopAsync(vm, channel, configuredDuration, currentCts.Token), currentCts.Token))
                .ToArray();
            Task supervisorTask = Task.Run(() => RunAcquisitionSupervisorAsync(vm, configuredDuration, currentCts.Token), currentCts.Token);
            _acquisitionTask = Task.WhenAll(channelTasks.Append(supervisorTask));
            _ = MonitorAcquisitionCompletionAsync(vm, currentCts, _acquisitionTask);
        }

        private void Btn_PauseAcquisition_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AcquisitionViewModel vm || !vm.IsAcquisitionRunning || vm.IsAcquisitionPaused)
            {
                return;
            }

            _isPaused = true;
            _acquisitionStopwatch?.Stop();
            vm.PauseAcquisition();
        }

        private void Btn_StopAcquisition_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AcquisitionViewModel vm)
            {
                return;
            }

            _isPaused = false;
            _acquisitionCts?.Cancel();
            vm.StopAcquisition();
        }

        private async Task RunChannelLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            CancellationToken cancellationToken)
        {
            if (channel.Kind == InstrumentKind.HantekHdm3065 &&
                vm.TryGetConfiguredHantekSampleRate(out double hantekSamplesPerSecond) &&
                hantekSamplesPerSecond > 5d)
            {
                bool fastCompleted = await TryRunHantekFastChannelLoopAsync(vm, channel, configuredDuration, hantekSamplesPerSecond, cancellationToken);
                if (fastCompleted)
                {
                    return;
                }

                vm.SetInstrumentConfigurationError(
                    InstrumentKind.HantekHdm3065,
                    "Aquisição rápida indisponível. Alternando para o modo de leitura unitária.");
            }

            if (channel.Kind == InstrumentKind.HantekHdm3065)
            {
                await vm.PrepareHantekSingleReadAsync(cancellationToken);
            }

            await RunStandardChannelLoopAsync(vm, channel, configuredDuration, cancellationToken);

#if false
            if (EnableExperimentalHantekBufferedAcquisition &&
                channel.Kind == InstrumentKind.HantekHdm3065 &&
                vm.TryGetConfiguredHantekSampleRate(out double hantekSamplesPerSecond) &&
                hantekSamplesPerSecond >= 10d)
            {
                bool bufferedCompleted = await TryRunHantekBufferedChannelLoopAsync(vm, channel, configuredDuration, hantekSamplesPerSecond, cancellationToken);
                if (bufferedCompleted)
                {
                    return;
                }

                vm.SetInstrumentConfigurationError(
                    InstrumentKind.HantekHdm3065,
                    "Aquisição otimizada indisponível. Alternando para o modo de leitura unitária.");
                await RunStandardChannelLoopAsync(vm, channel, configuredDuration, cancellationToken);
                return;
            }

            await RunStandardChannelLoopAsync(vm, channel, configuredDuration, cancellationToken);
#endif
        }

        private async Task RunStandardChannelLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (_isPaused)
                    {
                        await Task.Delay(100, cancellationToken);
                        continue;
                    }

                    TimeSpan elapsed = _acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero;
                    if (elapsed >= configuredDuration)
                    {
                        break;
                    }

                    if (elapsed < channel.NextSampleAt)
                    {
                        TimeSpan waitTime = channel.NextSampleAt - elapsed;
                        int delayMilliseconds = (int)Math.Clamp(waitTime.TotalMilliseconds, 10, 250);
                        await Task.Delay(delayMilliseconds, cancellationToken);
                        continue;
                    }

                    while (elapsed >= channel.NextSampleAt && !cancellationToken.IsCancellationRequested)
                    {
                        TimeSpan scheduledSampleAt = channel.NextSampleAt;
                        TimeSpan sampleStart = _acquisitionStopwatch?.Elapsed ?? elapsed;

                        if (await CaptureSampleAsync(vm, channel, sampleStart, cancellationToken))
                        {
                            _plotDirty = true;
                        }

                        TimeSpan sampleEnd = _acquisitionStopwatch?.Elapsed ?? sampleStart;
                        channel.NextSampleAt = scheduledSampleAt + channel.Interval;
                        elapsed = sampleEnd;
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
        }

        private async Task<bool> TryRunHantekFastChannelLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            double samplesPerSecond,
            CancellationToken cancellationToken)
        {
            double batchWindowSeconds = vm.IsHpConnected ? 0.1d : 0.2d;
            int batchSize = (int)Math.Clamp(Math.Round(samplesPerSecond * batchWindowSeconds), 3, vm.IsHpConnected ? 10 : 20);

            while (!cancellationToken.IsCancellationRequested)
            {
                if (_isPaused)
                {
                    await Task.Delay(100, cancellationToken);
                    continue;
                }

                TimeSpan elapsed = _acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero;
                if (elapsed >= configuredDuration)
                {
                    break;
                }

                if (elapsed < channel.NextSampleAt)
                {
                    TimeSpan waitTime = channel.NextSampleAt - elapsed;
                    int delayMilliseconds = (int)Math.Clamp(waitTime.TotalMilliseconds, 10, 250);
                    await Task.Delay(delayMilliseconds, cancellationToken);
                    continue;
                }

                TimeSpan batchScheduledStart = channel.NextSampleAt;
                int remainingSamples = Math.Max(1, (int)Math.Ceiling((configuredDuration - batchScheduledStart).TotalSeconds * samplesPerSecond));
                int currentBatchSize = Math.Min(batchSize, remainingSamples);

                IReadOnlyList<string> rawMeasurements;
                try
                {
                    rawMeasurements = await vm.ReadHantekMeasurementBatchAsync(currentBatchSize, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return false;
                }
                catch (Exception ex)
                {
                    vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
                    return false;
                }

                if (rawMeasurements.Count == 0)
                {
                    return false;
                }

                int deliveredCount = Math.Min(rawMeasurements.Count, currentBatchSize);

                for (int index = 0; index < deliveredCount; index++)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }

                    TimeSpan sampleElapsed = batchScheduledStart + TimeSpan.FromTicks(channel.Interval.Ticks * index);
                    if (!await CapturePreparedSampleAsync(vm, channel.Kind, rawMeasurements[index], sampleElapsed, cancellationToken))
                    {
                        return false;
                    }

                    _plotDirty = true;
                }

                channel.NextSampleAt = batchScheduledStart + TimeSpan.FromTicks(channel.Interval.Ticks * deliveredCount);
            }

            return true;
        }

        private async Task<bool> TryRunHantekBufferedChannelLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            double samplesPerSecond,
            CancellationToken cancellationToken)
        {
            const int SegmentSize = 1000;
            int readChunkSize = (int)Math.Clamp(Math.Round(samplesPerSecond * 0.04d), 1, 4);
            TimeSpan pollInterval = TimeSpan.FromMilliseconds(Math.Clamp(1000d / samplesPerSecond, 10d, 40d));
            int readTimeoutMilliseconds = (int)Math.Clamp(pollInterval.TotalMilliseconds + 10d, 15d, 60d);
            double intervalSeconds = 1d / samplesPerSecond;
            int deliveredSamples = 0;

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (_isPaused)
                    {
                        await Task.Delay(100, cancellationToken);
                        continue;
                    }

                    TimeSpan elapsed = _acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero;
                    if (elapsed >= configuredDuration)
                    {
                        break;
                    }

                    int remainingSamples = Math.Max(1, (int)Math.Ceiling((configuredDuration - elapsed).TotalSeconds * samplesPerSecond));
                    int currentSegmentSize = Math.Min(SegmentSize, remainingSamples);
                    TimeSpan segmentStart = _acquisitionStopwatch?.Elapsed ?? elapsed;
                    TimeSpan segmentExpectedEnd = segmentStart + TimeSpan.FromSeconds(currentSegmentSize * intervalSeconds);

                    try
                    {
                        await vm.StartHantekBufferedAcquisitionAsync(currentSegmentSize, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
                        return false;
                    }

                    int segmentDelivered = 0;
                    int emptyPollsAfterEnd = 0;

                    while (!cancellationToken.IsCancellationRequested && segmentDelivered < currentSegmentSize)
                    {
                        if (_isPaused)
                        {
                            await Task.Delay(100, cancellationToken);
                            continue;
                        }

                        try
                        {
                            await Task.Delay(pollInterval, cancellationToken);
                        }
                        catch (OperationCanceledException)
                        {
                            throw;
                        }

                        IReadOnlyList<string> rawMeasurements;
                        try
                        {
                            rawMeasurements = await vm.RemoveHantekMeasurementsAsync(
                                Math.Min(readChunkSize, currentSegmentSize - segmentDelivered),
                                readTimeoutMilliseconds,
                                cancellationToken);
                        }
                        catch (Exception ex)
                        {
                            vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
                            return false;
                        }

                        if (rawMeasurements.Count == 0)
                        {
                            if ((_acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero) >= segmentExpectedEnd)
                            {
                                emptyPollsAfterEnd++;
                                if (emptyPollsAfterEnd >= 3)
                                {
                                    break;
                                }
                            }

                            continue;
                        }

                        emptyPollsAfterEnd = 0;

                        for (int index = 0; index < rawMeasurements.Count; index++)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                break;
                            }

                            TimeSpan sampleElapsed = TimeSpan.FromSeconds((deliveredSamples + segmentDelivered) * intervalSeconds);
                            if (!await CapturePreparedSampleAsync(vm, channel.Kind, rawMeasurements[index], sampleElapsed, cancellationToken))
                            {
                                return false;
                            }

                            segmentDelivered++;
                            _plotDirty = true;
                        }
                    }

                    deliveredSamples += segmentDelivered;
                    channel.NextSampleAt = TimeSpan.FromSeconds(deliveredSamples * intervalSeconds);

                    if (segmentDelivered == 0)
                    {
                        return false;
                    }
                }

                return true;
            }
            finally
            {
                try
                {
                    await vm.AbortHantekAcquisitionAsync(cancellationToken);
                }
                catch
                {
                }
            }
        }

        private async Task RunAcquisitionSupervisorAsync(
            AcquisitionViewModel vm,
            TimeSpan configuredDuration,
            CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    TimeSpan elapsed = _acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero;
                    await Dispatcher.InvokeAsync(() => vm.UpdateElapsed(elapsed), DispatcherPriority.Background);

                    if (elapsed >= configuredDuration)
                    {
                        await Dispatcher.InvokeAsync(vm.CompleteAcquisition, DispatcherPriority.Background);
                        _acquisitionCts?.Cancel();
                        break;
                    }

                    if (_plotDirty)
                    {
                        await Dispatcher.InvokeAsync(() =>
                        {
                            FlushPendingSamples(vm);
                            RefreshSignalPlot(vm);
                        }, DispatcherPriority.Background);
                    }
                    else if (HasPendingSamples())
                    {
                        await Dispatcher.InvokeAsync(() => FlushPendingSamples(vm), DispatcherPriority.Background);
                    }

                    await Task.Delay(100, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task<bool> CaptureSampleAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan elapsed,
            CancellationToken cancellationToken)
        {
            string rawMeasurement;

            try
            {
                rawMeasurement = channel.Kind switch
                {
                    InstrumentKind.HantekHdm3065 => await vm.ReadHantekMeasurementAsync(cancellationToken),
                    InstrumentKind.YokogawaTy720 => await vm.ReadTy720MeasurementAsync(cancellationToken),
                    InstrumentKind.Hp3478A => await vm.ReadHpMeasurementAsync(cancellationToken),
                    _ => string.Empty
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
            catch (Exception ex)
            {
                vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
                return false;
            }

            if (string.IsNullOrWhiteSpace(rawMeasurement))
            {
                return false;
            }

            if (!TryParseMeasurement(rawMeasurement, out double numericValue))
            {
                if (!(channel.Kind == InstrumentKind.YokogawaTy720 &&
                      Ty720Functions.TryParseRealtimeResponse(rawMeasurement, out numericValue, out _, out _, out _)))
                {
                    vm.SetInstrumentConfigurationError(channel.Kind, $"Leitura inválida: {rawMeasurement}");
                    return false;
                }
            }

            DateTime sampleTime = DateTime.Now;
            double sampleSeconds = elapsed.TotalSeconds;

            AddPlotSample(vm, channel.Kind, rawMeasurement, numericValue, sampleSeconds);

            lock (_pendingSamplesLock)
            {
                _pendingSamples.Add(new PendingSample(channel.Kind, rawMeasurement, sampleTime));
            }

            if (_testSession is not null)
            {
                try
                {
                    await _testSession.AppendMeasurementAsync(
                        channel.Kind,
                        new AcquisitionTestMeasurement(
                            sampleTime,
                            sampleSeconds,
                            rawMeasurement,
                            numericValue,
                            vm.GetMeasurementUnit(channel.Kind)),
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    vm.SetInstrumentConfigurationError(channel.Kind, $"Falha ao salvar o ensaio: {ex.Message}");
                    _acquisitionCts?.Cancel();
                    return false;
                }
            }

            return true;
        }

        private async Task<bool> CapturePreparedSampleAsync(
            AcquisitionViewModel vm,
            InstrumentKind kind,
            string rawMeasurement,
            TimeSpan elapsed,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(rawMeasurement))
            {
                return false;
            }

            if (!TryParseMeasurement(rawMeasurement, out double numericValue))
            {
                if (!(kind == InstrumentKind.YokogawaTy720 &&
                      Ty720Functions.TryParseRealtimeResponse(rawMeasurement, out numericValue, out _, out _, out _)))
                {
                    vm.SetInstrumentConfigurationError(kind, $"Leitura inválida: {rawMeasurement}");
                    return false;
                }
            }

            DateTime sampleTime = DateTime.Now;
            double sampleSeconds = elapsed.TotalSeconds;

            AddPlotSample(vm, kind, rawMeasurement, numericValue, sampleSeconds);

            lock (_pendingSamplesLock)
            {
                _pendingSamples.Add(new PendingSample(kind, rawMeasurement, sampleTime));
            }

            if (_testSession is not null)
            {
                try
                {
                    await _testSession.AppendMeasurementAsync(
                        kind,
                        new AcquisitionTestMeasurement(
                            sampleTime,
                            sampleSeconds,
                            rawMeasurement,
                            numericValue,
                            vm.GetMeasurementUnit(kind)),
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    vm.SetInstrumentConfigurationError(kind, $"Falha ao salvar o ensaio: {ex.Message}");
                    _acquisitionCts?.Cancel();
                    return false;
                }
            }

            return true;
        }

        private void AddPlotSample(
            AcquisitionViewModel vm,
            InstrumentKind kind,
            string rawMeasurement,
            double numericValue,
            double sampleSeconds)
        {
            if (!vm.TryGetPlotValue(kind, rawMeasurement, numericValue, out double plotValue))
            {
                return;
            }

            lock (_plotLock)
            {
                if (kind == InstrumentKind.HantekHdm3065)
                {
                    _hantekXs.Add(sampleSeconds);
                    _hantekYs.Add(plotValue);
                }
                else if (kind == InstrumentKind.YokogawaTy720)
                {
                    _ty720Xs.Add(sampleSeconds);
                    _ty720Ys.Add(plotValue);
                }
                else
                {
                    _hpXs.Add(sampleSeconds);
                    _hpYs.Add(plotValue);
                }
            }
        }

        private async void AcquisitionConfiguration_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not AcquisitionViewModel vm)
            {
                return;
            }

            int currentRevision = Interlocked.Increment(ref _configurationRevision);

            try
            {
                await _configurationApplyLock.WaitAsync();
                if (currentRevision != _configurationRevision)
                {
                    return;
                }

                if (sender == cb_HantekNplc || sender == cb_HantekSampleRate || sender == cb_HantekMeasurementType || sender == cb_HantekRange)
                {
                    await vm.ApplyHantekConfigurationAsync(
                        GetSelectedContent(cb_HantekNplc),
                        GetSelectedContent(cb_HantekSampleRate),
                        GetSelectedContent(cb_HantekMeasurementType),
                        GetSelectedContent(cb_HantekRange));
                }
                else if (sender == cb_Ty720MeasurementType || sender == cb_Ty720SampleRate)
                {
                    await vm.ApplyTy720ConfigurationAsync(
                        GetSelectedContent(cb_Ty720SampleRate),
                        GetSelectedContent(cb_Ty720MeasurementType));
                }
                else if (sender == cb_HpResolution || sender == cb_HpSampleRate || sender == cb_HpMeasurementType || sender == cb_HpRange)
                {
                    await vm.ApplyHpConfigurationAsync(
                        GetSelectedContent(cb_HpResolution),
                        GetSelectedContent(cb_HpSampleRate),
                        GetSelectedContent(cb_HpMeasurementType),
                        GetSelectedContent(cb_HpRange));
                }
            }
            catch (Exception ex)
            {
                if (sender == cb_HantekNplc || sender == cb_HantekSampleRate || sender == cb_HantekMeasurementType || sender == cb_HantekRange)
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.HantekHdm3065, ex.Message);
                }
                else
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.Hp3478A, ex.Message);
                }
            }
            finally
            {
                if (_configurationApplyLock.CurrentCount == 0)
                {
                    _configurationApplyLock.Release();
                }
            }

            if (_plotsInitialized)
            {
                UpdateSignalPlotLabels(vm, _hantekYs.Count > 0 || vm?.IsHantekConnected == true, _hpYs.Count > 0 || vm?.IsHpConnected == true);
                plot_Signal.Refresh();
            }
        }

        private void AcquisitionView_Unloaded(object sender, RoutedEventArgs e)
        {
            Loaded -= AcquisitionView_Loaded;
            Unloaded -= AcquisitionView_Unloaded;

            cb_HantekNplc.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HantekSampleRate.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HantekMeasurementType.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HantekRange.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HpResolution.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HpSampleRate.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HpMeasurementType.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HpRange.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;

            if (DataContext is AcquisitionViewModel vm)
            {
                vm.PropertyChanged -= AcquisitionViewModel_PropertyChanged;
            }

            if (TryGetThemeService(out IAppThemeService? themeService) && themeService is not null)
            {
                themeService.ThemeChanged -= ThemeService_ThemeChanged;
            }
        }

        private void ThemeService_ThemeChanged(object? sender, AppThemeOption theme)
        {
            Dispatcher.Invoke(() =>
            {
                ApplyAcquisitionButtonTheme();
                ConfigureSignalPlot(DataContext as AcquisitionViewModel);
                if (_hantekYs.Count > 0 || _ty720Ys.Count > 0 || _hpYs.Count > 0)
                {
                    RefreshSignalPlot(DataContext as AcquisitionViewModel);
                }
            });
        }

        private void SubscribeThemeService()
        {
            if (TryGetThemeService(out IAppThemeService? themeService) && themeService is not null)
            {
                themeService.ThemeChanged -= ThemeService_ThemeChanged;
                themeService.ThemeChanged += ThemeService_ThemeChanged;
            }
        }

        private bool TryGetThemeService(out IAppThemeService? themeService)
        {
            if (Application.Current?.MainWindow?.DataContext is DMM_Line.ViewModels.MainWindowViewModel vm)
            {
                themeService = vm.AppThemeService;
                return true;
            }

            themeService = null;
            return false;
        }

        private void ApplyAcquisitionButtonTheme()
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;

            SetBrushResource("StartButtonHoverBrush", isDark ? "#FF48BB78" : "#FF276749");
            SetBrushResource("StartButtonPressedBrush", isDark ? "#FF38A169" : "#FF22543D");

            SetBrushResource("PauseButtonHoverBrush", isDark ? "#FF60A5FA" : "#FF1D4ED8");
            SetBrushResource("PauseButtonPressedBrush", isDark ? "#FF3B82F6" : "#FF1E40AF");

            SetBrushResource("StopButtonHoverBrush", isDark ? "#FFEF4444" : "#FFB91C1C");
            SetBrushResource("StopButtonPressedBrush", isDark ? "#FFE53E3E" : "#FF991B1B");
        }

        private void SetBrushResource(string key, string hexColor)
        {
            MediaColor color = (MediaColor)MediaColorConverter.ConvertFromString(hexColor)!;

            if (Resources[key] is MediaSolidColorBrush brush)
            {
                brush.Color = color;
                return;
            }

            Resources[key] = new MediaSolidColorBrush(color);
        }

        private void ConfigureSignalPlot(AcquisitionViewModel? vm)
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var figureColor = isDark ? Color.FromHex("#1B2230") : Colors.White;
            var dataColor = isDark ? Color.FromHex("#151B26") : Color.FromHex("#F8FAFD");
            var gridColor = isDark ? Color.FromHex("#344051") : Color.FromHex("#D6E0EA");
            var textColor = isDark ? Color.FromHex("#E8ECF4") : Color.FromHex("#1A237E");
            var hantekColor = isDark ? Color.FromHex("#61B2FF") : Color.FromHex("#1D4ED8");
            var ty720Color = isDark ? Color.FromHex("#34D399") : Color.FromHex("#047857");
            var hpColor = isDark ? Color.FromHex("#F59E0B") : Color.FromHex("#C2410C");

            lock (_plotLock)
            {
                plot_Signal.UserInputProcessor.Enable();
                plot_Signal.UserInputProcessor.Reset();
                plot_Signal.Plot.Clear();
                plot_Signal.Plot.Layout.Fixed(new PixelPadding(68, 80, 52, 40));
                plot_Signal.Plot.FigureBackground.Color = figureColor;
                plot_Signal.Plot.DataBackground.Color = dataColor;
                plot_Signal.Plot.Axes.ContinuouslyAutoscale = false;
                plot_Signal.Plot.Axes.Bottom.MinimumSize = 56;
                plot_Signal.Plot.Axes.Color(textColor);
                plot_Signal.Plot.Axes.Margins(left: 0.04, right: 0.02, bottom: 0.1, top: 0.06);
                plot_Signal.Plot.Grid.MajorLineColor = gridColor;
                ApplyPlotLabelFonts();
                _signalLeftAxis = plot_Signal.Plot.Axes.Left;
                bool showHantek = _hantekYs.Count > 0 || vm?.IsHantekConnected == true;
                bool showTy720 = _ty720Ys.Count > 0 || vm?.IsTy720Connected == true;
                bool showHp = _hpYs.Count > 0 || vm?.IsHpConnected == true;
                bool needsRightAxis = (showHantek && showHp) || (showTy720 && showHp);
                _signalRightAxis = needsRightAxis
                    ? plot_Signal.Plot.Axes.Right
                    : null;

                _hantekScatter = plot_Signal.Plot.Add.Scatter(_hantekXs, _hantekYs, color: hantekColor);
                _hantekScatter.LegendText = vm?.HantekTabTitle ?? "HDM3065";
                _hantekScatter.LineWidth = 2.8f;
                _hantekScatter.MarkerSize = 4;
                _hantekScatter.Axes.XAxis = plot_Signal.Plot.Axes.Bottom;
                _hantekScatter.Axes.YAxis = _signalLeftAxis;

                _ty720Scatter = plot_Signal.Plot.Add.Scatter(_ty720Xs, _ty720Ys, color: ty720Color);
                _ty720Scatter.LegendText = vm?.Ty720TabTitle ?? "TY720";
                _ty720Scatter.LineWidth = 2.8f;
                _ty720Scatter.MarkerSize = 4;
                _ty720Scatter.Axes.XAxis = plot_Signal.Plot.Axes.Bottom;
                _ty720Scatter.Axes.YAxis = showHantek ? _signalLeftAxis : (showHp ? _signalRightAxis ?? _signalLeftAxis : _signalLeftAxis);

                _hpScatter = plot_Signal.Plot.Add.Scatter(_hpXs, _hpYs, color: hpColor);
                _hpScatter.LegendText = vm?.HpTabTitle ?? "HP 3478A";
                _hpScatter.LineWidth = 2.8f;
                _hpScatter.MarkerSize = 4;
                _hpScatter.Axes.XAxis = plot_Signal.Plot.Axes.Bottom;
                _hpScatter.Axes.YAxis = needsRightAxis ? _signalRightAxis! : _signalLeftAxis;

                ConfigureSignalAxes(vm, hantekColor, hpColor, showHantek || showTy720, showHp);
                UpdateSignalPlotLabels(vm, showHantek || showTy720, showHp);

                if (_hantekYs.Count > 0 || _ty720Ys.Count > 0 || _hpYs.Count > 0)
                {
                    plot_Signal.Plot.ShowLegend();
                    ApplySignalAutoScaleIfEnabled(showHantek || showTy720, showHp);
                }

                plot_Signal.Refresh();
            }
        }

        private void RefreshSignalPlot(AcquisitionViewModel? vm)
        {
            lock (_plotLock)
            {
                bool showHantek = _hantekYs.Count > 0 || vm?.IsHantekConnected == true;
                bool showTy720 = _ty720Ys.Count > 0 || vm?.IsTy720Connected == true;
                bool showHp = _hpYs.Count > 0 || vm?.IsHpConnected == true;
                UpdateSignalPlotLabels(vm, showHantek || showTy720, showHp);

                bool hasData = _hantekYs.Count > 0 || _ty720Ys.Count > 0 || _hpYs.Count > 0;
                if (hasData)
                {
                    ApplySignalAutoScaleIfEnabled(showHantek || showTy720, showHp);
                    plot_Signal.Plot.ShowLegend();
                }

                plot_Signal.Refresh();
            }
            _plotDirty = false;
        }

        private void UpdateSignalPlotLabels(AcquisitionViewModel? vm, bool showHantek, bool showHp)
        {
            plot_Signal.Plot.Title(vm?.ChartTitle ?? "Acquisition chart");
            plot_Signal.Plot.XLabel(vm?.TimeAxisLabel ?? "Time (s)");
            if (_signalLeftAxis is not null)
            {
                SetAxisLabel(
                    _signalLeftAxis,
                    showHantek
                        ? GetInstrumentAxisLabel(vm, InstrumentKind.HantekHdm3065)
                        : (showHp ? GetInstrumentAxisLabel(vm, InstrumentKind.Hp3478A) : string.Empty));
            }

            if (_signalRightAxis is not null)
            {
                SetAxisLabel(
                    _signalRightAxis,
                    showHantek && showHp
                        ? GetInstrumentAxisLabel(vm, InstrumentKind.Hp3478A)
                        : string.Empty);
            }
        }

        private void ConfigureSignalAxes(AcquisitionViewModel? vm, Color hantekColor, Color hpColor, bool showHantek, bool showHp)
        {
            if (_signalLeftAxis is null)
            {
                return;
            }

            ConfigureSignalAxisAppearance(
                _signalLeftAxis,
                showHantek ? hantekColor : hpColor,
                showHantek || !showHp,
                showHantek
                    ? GetInstrumentAxisLabel(vm, InstrumentKind.HantekHdm3065)
                    : (showHp ? GetInstrumentAxisLabel(vm, InstrumentKind.Hp3478A) : string.Empty));

            if (_signalRightAxis is not null)
            {
                ConfigureSignalAxisAppearance(
                    _signalRightAxis,
                    hpColor,
                    showHantek && showHp,
                    showHantek && showHp
                        ? GetInstrumentAxisLabel(vm, InstrumentKind.Hp3478A)
                        : string.Empty);
            }
            else if (plot_Signal.Plot.Axes.Right is ScottPlot.AxisPanels.AxisBase rightAxisBase)
            {
                rightAxisBase.IsVisible = false;
                rightAxisBase.MinimumSize = 0;
            }
        }

        private void ConfigureSignalAxisAppearance(IYAxis axis, Color color, bool isVisible, string label)
        {
            if (axis is ScottPlot.AxisPanels.AxisBase axisBase)
            {
                axisBase.IsVisible = isVisible;
                axisBase.MinimumSize = isVisible
                    ? ReferenceEquals(axis, _signalLeftAxis) ? 68 : 60
                    : 0;
                axisBase.ClipLabel = false;
            }

            SetAxisLabel(axis, label);
            plot_Signal.Plot.Axes.Color(axis, color);
        }

        private void ApplyPlotLabelFonts()
        {
            plot_Signal.Plot.Axes.Bottom.Label.FontName = PlotSymbolFontName;
            plot_Signal.Plot.Axes.Left.Label.FontName = PlotSymbolFontName;
            plot_Signal.Plot.Axes.Right.Label.FontName = PlotSymbolFontName;

            plot_Signal.Plot.Axes.Bottom.Label.SetBestFont();
            plot_Signal.Plot.Axes.Left.Label.SetBestFont();
            plot_Signal.Plot.Axes.Right.Label.SetBestFont();
        }

        private static void SetAxisLabel(IAxis axis, string label)
        {
            axis.Label.Text = label;
            axis.Label.FontName = PlotSymbolFontName;
            axis.Label.SetBestFont();
        }

        private void ApplySignalAutoScaleIfEnabled(bool showHantek, bool showHp)
        {
            if (!_signalAutoFollow)
            {
                return;
            }

            plot_Signal.Plot.Axes.AutoScaleX(plot_Signal.Plot.Axes.Bottom);
            if (showHantek && _signalLeftAxis is not null)
            {
                plot_Signal.Plot.Axes.AutoScaleY(_signalLeftAxis);
            }

            IYAxis? hpAxis = showHantek && showHp ? _signalRightAxis : _signalLeftAxis;
            if (showHp && hpAxis is not null)
            {
                plot_Signal.Plot.Axes.AutoScaleY(hpAxis);
            }
        }

        private string GetInstrumentAxisLabel(AcquisitionViewModel? vm, InstrumentKind kind)
        {
            string? measurementType = kind == InstrumentKind.HantekHdm3065
                ? GetSelectedContent(cb_HantekMeasurementType)
                : kind == InstrumentKind.YokogawaTy720
                    ? GetSelectedContent(cb_Ty720MeasurementType)
                : GetSelectedContent(cb_HpMeasurementType);

            string unit = kind == InstrumentKind.HantekHdm3065
                ? NormalizeAxisUnit(vm?.HantekDisplayUnit)
                : kind == InstrumentKind.YokogawaTy720
                    ? NormalizeAxisUnit(vm?.Ty720DisplayUnit)
                : NormalizeAxisUnit(vm?.HpDisplayUnit);

            if (string.IsNullOrWhiteSpace(unit))
            {
                unit = ResolveAxisUnitFromMeasurementType(measurementType);
            }

            if (!string.IsNullOrWhiteSpace(unit))
            {
                return MeasurementPresentation.DecorateDisplayedUnit(measurementType, unit);
            }

            return vm?.MeasuredValueAxisLabel ?? "Measured value";
        }

        private static string NormalizeAxisUnit(string? unit)
        {
            if (string.IsNullOrWhiteSpace(unit))
            {
                return string.Empty;
            }

            string normalized = MeasurementPresentation.NormalizeUnit(unit);
            if (normalized.StartsWith("\u2393 ", StringComparison.Ordinal) ||
                normalized.StartsWith("\u223F ", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2).TrimStart();
            }

            return normalized;
        }

        private static string ResolveAxisUnitFromMeasurementType(string? measurementType)
        {
            if (string.IsNullOrWhiteSpace(measurementType))
            {
                return string.Empty;
            }

            if (measurementType.Contains("V ", StringComparison.OrdinalIgnoreCase))
            {
                return "V";
            }

            if (measurementType.Contains("A ", StringComparison.OrdinalIgnoreCase))
            {
                return "A";
            }

            if (measurementType.Contains("Resistance", StringComparison.OrdinalIgnoreCase) || measurementType.Contains("Ω", StringComparison.OrdinalIgnoreCase))
            {
                return "Ω";
            }

            if (measurementType.Contains("Frequency", StringComparison.OrdinalIgnoreCase))
            {
                return "Hz";
            }

            if (measurementType.Contains("Capacitance", StringComparison.OrdinalIgnoreCase))
            {
                return "F";
            }

            if (measurementType.Contains("Temperature", StringComparison.OrdinalIgnoreCase))
            {
                return "°C";
            }

            return string.Empty;
        }

        private async Task MonitorAcquisitionCompletionAsync(
            AcquisitionViewModel vm,
            CancellationTokenSource currentCts,
            Task acquisitionTask)
        {
            try
            {
                await acquisitionTask;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                await Dispatcher.InvokeAsync(() =>
                {
                    if (vm.IsHantekConnected)
                    {
                        vm.SetInstrumentConfigurationError(InstrumentKind.HantekHdm3065, ex.Message);
                    }

                    if (vm.IsHpConnected)
                    {
                        vm.SetInstrumentConfigurationError(InstrumentKind.Hp3478A, ex.Message);
                    }

                    vm.StopAcquisition();
                });
            }
            finally
            {
                IAcquisitionTestSession? currentTestSession = _testSession;
                _testSession = null;

                if (currentTestSession is not null)
                {
                    try
                    {
                        await currentTestSession.CompleteAsync();
                    }
                    finally
                    {
                        await currentTestSession.DisposeAsync();
                    }
                }

                await Dispatcher.InvokeAsync(() =>
                {
                    _acquisitionStopwatch?.Stop();

                    if (ReferenceEquals(_acquisitionCts, currentCts))
                    {
                        _acquisitionCts?.Dispose();
                        _acquisitionCts = null;
                        _acquisitionTask = null;
                    }

                    if (!vm.IsAcquisitionRunning && !vm.IsAcquisitionPaused)
                    {
                        FlushPendingSamples(vm);
                        RefreshSignalPlot(vm);
                    }
                });
            }
        }

        private void AcquisitionViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(AcquisitionViewModel.IsHantekConnected) or nameof(AcquisitionViewModel.IsTy720Connected) or nameof(AcquisitionViewModel.IsHpConnected))
            {
                Dispatcher.Invoke(SyncConnectedTabs);
            }
        }

        private void SyncConnectedTabs()
        {
            if (DataContext is not AcquisitionViewModel vm)
            {
                return;
            }

            if (vm.IsHantekConnected)
            {
                tab_AcquisitionMeterConfiguration.SelectedItem = tab_HantekConfiguration;
                tab_MeterDisplays.SelectedItem = tab_HantekDisplay;
                tab_SamplesGrids.SelectedItem = tab_HantekSamples;
                return;
            }

            if (vm.IsHpConnected)
            {
                tab_AcquisitionMeterConfiguration.SelectedItem = tab_HpConfiguration;
                tab_MeterDisplays.SelectedItem = tab_HpDisplay;
                tab_SamplesGrids.SelectedItem = tab_HpSamples;
                return;
            }

            if (vm.IsTy720Connected)
            {
                tab_AcquisitionMeterConfiguration.SelectedItem = tab_Ty720Configuration;
                tab_MeterDisplays.SelectedItem = tab_Ty720Display;
                tab_SamplesGrids.SelectedItem = tab_Ty720Samples;
                return;
            }

            tab_AcquisitionMeterConfiguration.SelectedIndex = 0;
            tab_MeterDisplays.SelectedIndex = 0;
            tab_SamplesGrids.SelectedIndex = 0;
        }

        private void ApplySampleColumnHeaders()
        {
            if (DataContext is not AcquisitionViewModel vm)
            {
                return;
            }

            col_HantekMeasurement.Header = vm.SampleMeasurementColumn;
            col_HantekUnit.Header = vm.SampleUnitColumn;
            col_HantekDateTime.Header = vm.SampleDateTimeColumn;

            if (dg_Ty720Samples.Columns.Count >= 3)
            {
                dg_Ty720Samples.Columns[0].Header = vm.SampleMeasurementColumn;
                dg_Ty720Samples.Columns[1].Header = vm.SampleUnitColumn;
                dg_Ty720Samples.Columns[2].Header = vm.SampleDateTimeColumn;
            }

            col_HpMeasurement.Header = vm.SampleMeasurementColumn;
            col_HpUnit.Header = vm.SampleUnitColumn;
            col_HpDateTime.Header = vm.SampleDateTimeColumn;
        }

        private bool HasPendingSamples()
        {
            lock (_pendingSamplesLock)
            {
                return _pendingSamples.Count > 0;
            }
        }

        private void FlushPendingSamples(AcquisitionViewModel vm)
        {
            List<PendingSample> samplesToFlush;
            lock (_pendingSamplesLock)
            {
                if (_pendingSamples.Count == 0)
                {
                    return;
                }

                samplesToFlush = [.. _pendingSamples];
                _pendingSamples.Clear();
            }

            foreach (PendingSample sample in samplesToFlush)
            {
                vm.RegisterMeasurement(sample.Kind, sample.RawMeasurement, sample.SampleTime);
            }
        }

        private bool TryCreateChannels(AcquisitionViewModel vm, out List<AcquisitionChannel> channels, out string validationMessage)
        {
            channels = [];
            List<string> validationMessages = [];

            if (vm.IsHantekConnected)
            {
                if (!TryBuildChannel(InstrumentKind.HantekHdm3065, vm.SelectedHantekMeasurementType, vm.SelectedHantekSampleRate, out AcquisitionChannel? hantekChannel, out validationMessage))
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.HantekHdm3065, validationMessage);
                    validationMessages.Add(validationMessage);
                }
                else
                {
                    channels.Add(hantekChannel!);
                }
            }

            if (vm.IsTy720Connected)
            {
                if (!TryBuildChannel(InstrumentKind.YokogawaTy720, vm.SelectedTy720MeasurementType, vm.SelectedTy720SampleRate, out AcquisitionChannel? ty720Channel, out validationMessage))
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.YokogawaTy720, validationMessage);
                    validationMessages.Add(validationMessage);
                }
                else
                {
                    channels.Add(ty720Channel!);
                }
            }

            if (vm.IsHpConnected)
            {
                if (!TryBuildChannel(InstrumentKind.Hp3478A, vm.SelectedHpMeasurementType, vm.SelectedHpSampleRate, out AcquisitionChannel? hpChannel, out validationMessage))
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.Hp3478A, validationMessage);
                    validationMessages.Add(validationMessage);
                }
                else
                {
                    channels.Add(hpChannel!);
                }
            }

            validationMessage = validationMessages.Count > 0
                ? validationMessages[0]
                : string.Empty;
            return channels.Count > 0;
        }

        private static bool TryBuildChannel(
            InstrumentKind kind,
            string? measurementType,
            string? sampleRate,
            out AcquisitionChannel? channel,
            out string validationMessage)
        {
            if (string.IsNullOrWhiteSpace(measurementType))
            {
                validationMessage = "Selecione a função de medição antes de iniciar a coleta.";
                channel = null;
                return false;
            }

            if (string.IsNullOrWhiteSpace(sampleRate))
            {
                validationMessage = "Selecione o Sample Rate antes de iniciar a coleta.";
                channel = null;
                return false;
            }

            if (!TryParseSampleRate(sampleRate, out double samplesPerSecond) || samplesPerSecond <= 0)
            {
                validationMessage = $"Sample Rate inválido: {sampleRate}";
                channel = null;
                return false;
            }

            channel = new AcquisitionChannel(kind, TimeSpan.FromSeconds(1d / samplesPerSecond));
            validationMessage = string.Empty;
            return true;
        }

        private static bool TryParseSampleRate(string sampleRate, out double samplesPerSecond)
        {
            string token = sampleRate.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            return double.TryParse(token.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out samplesPerSecond);
        }

        private static bool TryParseMeasurement(string rawMeasurement, out double numericValue)
        {
            foreach (string token in EnumerateMeasurementTokens(rawMeasurement))
            {
                string normalized = token
                    .Trim()
                    .Replace(",", ".", StringComparison.Ordinal)
                    .Replace(" ", string.Empty, StringComparison.Ordinal);

                if (double.TryParse(
                    normalized,
                    System.Globalization.NumberStyles.Float | System.Globalization.NumberStyles.AllowLeadingSign,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out numericValue))
                {
                    return true;
                }
            }

            numericValue = 0d;
            return false;
        }

        private static IEnumerable<string> EnumerateMeasurementTokens(string rawMeasurement)
        {
            if (string.IsNullOrWhiteSpace(rawMeasurement))
            {
                yield break;
            }

            string trimmed = rawMeasurement.Trim();

            if (trimmed.Contains(',', StringComparison.Ordinal))
            {
                string[] values = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                for (int index = values.Length - 1; index >= 0; index--)
                {
                    yield return values[index];
                }

                yield break;
            }

            yield return trimmed;
        }

        private static string? GetSelectedContent(ComboBox comboBox)
        {
            return comboBox.SelectedItem switch
            {
                ComboBoxItem item => item.Content?.ToString(),
                string text => text,
                _ => null
            };
        }

        private sealed class AcquisitionChannel
        {
            public AcquisitionChannel(InstrumentKind kind, TimeSpan interval)
            {
                Kind = kind;
                Interval = interval;
                NextSampleAt = TimeSpan.Zero;
            }

            public InstrumentKind Kind { get; }

            public TimeSpan Interval { get; }

            public TimeSpan NextSampleAt { get; set; }
        }

        private sealed record PendingSample(InstrumentKind Kind, string RawMeasurement, DateTime SampleTime);
    }
}


