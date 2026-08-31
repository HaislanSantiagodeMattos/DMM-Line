using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
        private const float SingleAxisRightPadding = 32f;
        private readonly List<double> _hantekXs = [];
        private readonly List<double> _hantekYs = [];
        private readonly List<double> _ty720Xs = [];
        private readonly List<double> _ty720Ys = [];
        private readonly List<double> _hpXs = [];
        private readonly List<double> _hpYs = [];
        private readonly PlotSeriesScaleState _hantekPlotState = new();
        private readonly PlotSeriesScaleState _ty720PlotState = new();
        private readonly PlotSeriesScaleState _hpPlotState = new();
        private readonly List<PendingSample> _pendingSamples = [];
        private readonly object _plotLock = new();
        private readonly object _pendingSamplesLock = new();
        private readonly SemaphoreSlim _configurationApplyLock = new(1, 1);
        private readonly SemaphoreSlim _testSaveLock = new(1, 1);
        private ScottPlot.Plottables.Scatter? _hantekScatter;
        private ScottPlot.Plottables.Scatter? _ty720Scatter;
        private ScottPlot.Plottables.Scatter? _hpScatter;
        private IYAxis? _signalLeftAxis;
        private IYAxis? _signalRightAxis;
        private bool _plotsInitialized;
        private CancellationTokenSource? _acquisitionCts;
        private Task? _acquisitionTask;
        private Stopwatch? _acquisitionStopwatch;
        private AcquisitionTimebase? _acquisitionTimebase;
        private volatile bool _isPaused;
        private int _plotDirty;
        private int _configurationRevision;
        private IAcquisitionTestSession? _testSession;
        private string? _temporaryTestFilePath;
        private string? _pendingTestSaveFilePath;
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
            btn_SaveAcquisition.Click += Btn_SaveAcquisition_Click;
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
            cb_HantekMeasurementType.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HantekRange.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_Ty720MeasurementType.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpResolution.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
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

            IAcquisitionTestSession? testSession = await vm.PrepareTemporaryTestSessionAsync();
            if (testSession is null)
            {
                return;
            }

            if (_testSession is not null)
            {
                await _testSession.DisposeAsync();
                _testSession = null;
            }

            _testSession = testSession;
            _temporaryTestFilePath = testSession.FilePath;
            _pendingTestSaveFilePath = null;
            vm.SetTemporaryTestReadyToSave();

            _acquisitionCts?.Cancel();
            _acquisitionCts = new CancellationTokenSource();
            _acquisitionTimebase = AcquisitionTimebase.Start();
            _acquisitionStopwatch = Stopwatch.StartNew();
            _isPaused = false;
            Interlocked.Exchange(ref _plotDirty, 0);
            _signalAutoFollow = true;

            _hantekXs.Clear();
            _hantekYs.Clear();
            _ty720Xs.Clear();
            _ty720Ys.Clear();
            _hpXs.Clear();
            _hpYs.Clear();
            _hantekPlotState.Reset();
            _ty720PlotState.Reset();
            _hpPlotState.Reset();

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

        private async void Btn_SaveAcquisition_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AcquisitionViewModel vm ||
                string.IsNullOrWhiteSpace(_temporaryTestFilePath))
            {
                return;
            }

            string? filePath = vm.RequestTestSavePath();
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            _pendingTestSaveFilePath = filePath;
            if (_testSession is not null)
            {
                vm.SetTestSaveScheduled(filePath);
                return;
            }

            await FinalizePendingTestSaveAsync(vm);
        }

        private async Task FinalizePendingTestSaveAsync(AcquisitionViewModel vm)
        {
            await _testSaveLock.WaitAsync();
            try
            {
                if (_testSession is not null ||
                    string.IsNullOrWhiteSpace(_temporaryTestFilePath) ||
                    string.IsNullOrWhiteSpace(_pendingTestSaveFilePath))
                {
                    return;
                }

                string temporaryFilePath = _temporaryTestFilePath;
                string destinationFilePath = _pendingTestSaveFilePath;
                try
                {
                    string? destinationDirectory = Path.GetDirectoryName(destinationFilePath);
                    if (!string.IsNullOrWhiteSpace(destinationDirectory))
                    {
                        Directory.CreateDirectory(destinationDirectory);
                    }

                    File.Copy(temporaryFilePath, destinationFilePath, overwrite: true);
                    try
                    {
                        File.Delete(temporaryFilePath);
                    }
                    catch
                    {
                        // The saved copy is already complete. A stale temporary file can be
                        // cleaned later without reporting the save itself as failed.
                    }

                    _temporaryTestFilePath = null;
                    _pendingTestSaveFilePath = null;
                    vm.SetTestSaved(destinationFilePath);
                }
                catch (Exception ex)
                {
                    _pendingTestSaveFilePath = null;
                    vm.SetTestSaveFailed(ex.Message);
                }
            }
            finally
            {
                _testSaveLock.Release();
            }
        }

        private async Task RunChannelLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            CancellationToken cancellationToken)
        {
            if (channel.Kind == InstrumentKind.HantekHdm3065 && !vm.IsHantekAutoRangeSelected)
            {
                channel.ActiveRange = vm.GetConfiguredRangeForInstrument(channel.Kind);
            }

            if (channel.Kind == InstrumentKind.YokogawaTy720 &&
                vm.IsTy720CapacitanceMeasurement)
            {
                await RunTy720CapacitanceChannelLoopAsync(vm, channel, configuredDuration, cancellationToken);
                return;
            }

            if (channel.Kind == InstrumentKind.HantekHdm3065 &&
                vm.TryGetConfiguredHantekSampleRate(out double hantekSamplesPerSecond) &&
                hantekSamplesPerSecond > 5d)
            {
                bool bufferedCompleted = vm.IsHantekAutoRangeSelected
                    ? await TryRunHantekAutoRangeBatchLoopAsync(vm, channel, configuredDuration, hantekSamplesPerSecond, cancellationToken)
                    : await TryRunHantekBufferedChannelLoopAsync(vm, channel, configuredDuration, hantekSamplesPerSecond, cancellationToken);
                if (bufferedCompleted)
                {
                    return;
                }

                vm.SetInstrumentConfigurationError(
                    InstrumentKind.HantekHdm3065,
                    "Aquisição rápida em lote indisponível. Alternando para o modo de leitura unitária.");
            }

            if (channel.Kind == InstrumentKind.HantekHdm3065)
            {
                await vm.PrepareHantekSingleReadAsync(cancellationToken);
            }

            await RunStandardChannelLoopAsync(vm, channel, configuredDuration, cancellationToken);
        }

        private async Task<bool> TryRunHantekAutoRangeBatchLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            double samplesPerSecond,
            CancellationToken cancellationToken)
        {
            int preferredBatchSize = Math.Clamp(
                (int)Math.Ceiling(samplesPerSecond * 0.5d),
                4,
                32);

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

                    int remainingSamples = Math.Max(
                        1,
                        (int)Math.Ceiling((configuredDuration - elapsed).TotalSeconds * samplesPerSecond));
                    int currentBatchSize = Math.Min(preferredBatchSize, remainingSamples);
                    double nominalBatchMilliseconds = currentBatchSize * 1000d / samplesPerSecond;
                    int timeoutMilliseconds = (int)Math.Clamp(
                        Math.Ceiling((nominalBatchMilliseconds * 4d) + 5000d),
                        5000d,
                        30000d);

                    AcquisitionTimePoint requestStarted = CaptureTimePoint();
                    IReadOnlyList<string> rawMeasurements;
                    try
                    {
                        rawMeasurements = await vm.ReadHantekAutoRangeBatchAsync(
                            currentBatchSize,
                            timeoutMilliseconds,
                            cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
                        return false;
                    }

                    AcquisitionTimePoint responseReceived = CaptureTimePoint();
                    if (rawMeasurements.Count == 0)
                    {
                        return false;
                    }

                    channel.ActiveRange = await vm.QueryHantekActiveRangeAsync(cancellationToken) ?? channel.ActiveRange;

                    int segmentNumber = channel.NextSegmentNumber++;
                    TimeSpan batchElapsed = responseReceived.ActiveElapsed - requestStarted.ActiveElapsed;
                    TimeSpan batchUtc = responseReceived.Utc - requestStarted.Utc;
                    double uncertaintyMilliseconds = Math.Max(
                        channel.Interval.TotalMilliseconds,
                        batchElapsed.TotalMilliseconds / rawMeasurements.Count);

                    for (int index = 0; index < rawMeasurements.Count; index++)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            break;
                        }

                        double position = (index + 0.5d) / rawMeasurements.Count;
                        TimeSpan estimatedElapsed = requestStarted.ActiveElapsed + TimeSpan.FromTicks(
                            (long)Math.Round(batchElapsed.Ticks * position));
                        DateTime estimatedUtc = requestStarted.Utc + TimeSpan.FromTicks(
                            (long)Math.Round(batchUtc.Ticks * position));
                        long sequenceNumber = channel.NextSequenceNumber++;
                        SampleTiming timing = new(
                            sequenceNumber,
                            segmentNumber,
                            index,
                            estimatedUtc,
                            responseReceived.Utc,
                            estimatedElapsed,
                            AcquisitionTimestampSource.HostQueryWindow,
                            uncertaintyMilliseconds);

                        if (!await CapturePreparedSampleAsync(
                                vm,
                                channel,
                                rawMeasurements[index],
                                timing,
                                cancellationToken))
                        {
                            return false;
                        }

                        Interlocked.Exchange(ref _plotDirty, 1);
                    }

                    channel.NextSampleAt = responseReceived.ActiveElapsed;
                }

                return true;
            }
            finally
            {
                try
                {
                    await vm.AbortHantekAcquisitionAsync(CancellationToken.None);
                }
                catch
                {
                }
            }
        }

        private async Task RunTy720CapacitanceChannelLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            CancellationToken cancellationToken)
        {
            bool consecutiveAcquisitionActive = false;

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (_isPaused)
                    {
                        if (consecutiveAcquisitionActive)
                        {
                            await vm.StopTy720ConsecutiveAcquisitionAsync(CancellationToken.None);
                            consecutiveAcquisitionActive = false;
                        }

                        await Task.Delay(100, cancellationToken);
                        continue;
                    }

                    TimeSpan elapsed = _acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero;
                    if (elapsed >= configuredDuration)
                    {
                        break;
                    }

                    if (!consecutiveAcquisitionActive)
                    {
                        await vm.StartTy720ConsecutiveAcquisitionAsync(cancellationToken);
                        consecutiveAcquisitionActive = true;
                    }

                    string rawMeasurement;
                    try
                    {
                        rawMeasurement = await vm.ReadTy720ConsecutiveMeasurementAsync(cancellationToken);
                    }
                    catch (TimeoutException)
                    {
                        // The 50 mF range may take more than 30 seconds per measurement.
                        // A serial timeout is only a polling boundary while RR,2 remains active.
                        continue;
                    }

                    if (_isPaused || cancellationToken.IsCancellationRequested)
                    {
                        continue;
                    }

                    AcquisitionTimePoint responseReceived = CaptureTimePoint();
                    SampleTiming timing = CreateTy720ConsecutiveSampleTiming(channel, responseReceived);
                    if (await CapturePreparedSampleAsync(
                            vm,
                            channel,
                            rawMeasurement,
                            timing,
                            cancellationToken))
                    {
                        Interlocked.Exchange(ref _plotDirty, 1);
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
            }
            finally
            {
                if (consecutiveAcquisitionActive)
                {
                    try
                    {
                        await vm.StopTy720ConsecutiveAcquisitionAsync(CancellationToken.None);
                    }
                    catch
                    {
                    }
                }
            }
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

                    TimeSpan scheduledSampleAt = channel.NextSampleAt;

                    if (await CaptureSampleAsync(vm, channel, cancellationToken))
                    {
                        Interlocked.Exchange(ref _plotDirty, 1);
                    }
                    TimeSpan sampleEnd = _acquisitionStopwatch?.Elapsed ?? elapsed;
                    channel.NextSampleAt = GetNextScheduledSample(scheduledSampleAt, channel.Interval, sampleEnd);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
        }

        private async Task<bool> TryRunHantekBufferedChannelLoopAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            TimeSpan configuredDuration,
            double samplesPerSecond,
            CancellationToken cancellationToken)
        {
            const int SegmentSize = 1000;
            TimeSpan sampleInterval = TimeSpan.FromSeconds(1d / samplesPerSecond);
            TimeSpan readinessMargin = TimeSpan.FromMilliseconds(
                Math.Clamp(sampleInterval.TotalMilliseconds * 0.10d, 2d, 10d));
            TimeSpan drainInterval = TimeSpan.FromMilliseconds(
                Math.Clamp(sampleInterval.TotalMilliseconds * 8d, 50d, 100d));
            int readTimeoutMilliseconds = (int)Math.Clamp(
                (sampleInterval.TotalMilliseconds * 2d) + 100d,
                250d,
                1000d);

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

                    try
                    {
                        await vm.StartHantekBufferedAcquisitionAsync(currentSegmentSize, cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
                        return false;
                    }

                    // The HDM3065 returns only FIFO values. INIT acceptance anchors the
                    // estimated cadence; R? delivery time is stored separately for auditing.
                    AcquisitionTimePoint segmentAnchor = CaptureTimePoint();
                    int segmentNumber = channel.NextSegmentNumber++;
                    TimeSpan segmentStart = segmentAnchor.ActiveElapsed;
                    TimeSpan nextMeasurementAt = segmentStart + sampleInterval;
                    TimeSpan nextQueryAt = segmentStart + drainInterval + readinessMargin;
                    int segmentDelivered = 0;
                    bool abortedForPause = false;

                    while (!cancellationToken.IsCancellationRequested && segmentDelivered < currentSegmentSize)
                    {
                        if (_isPaused)
                        {
                            // INIT continues acquiring independently of this task. Abort before
                            // waiting so a pause cannot fill/overflow the 1000-reading FIFO.
                            await vm.AbortHantekAcquisitionAsync(CancellationToken.None);
                            abortedForPause = true;
                            break;
                        }

                        TimeSpan beforeQuery = _acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero;
                        if (beforeQuery < nextQueryAt)
                        {
                            await Task.Delay(nextQueryAt - beforeQuery, cancellationToken);
                            beforeQuery = _acquisitionStopwatch?.Elapsed ?? nextQueryAt;
                        }

                        int estimatedCompletedReadings = (int)Math.Clamp(
                            Math.Floor((beforeQuery - segmentStart).TotalSeconds / sampleInterval.TotalSeconds),
                            segmentDelivered + 1d,
                            currentSegmentSize);
                        int requestedReadings = Math.Clamp(
                            estimatedCompletedReadings - segmentDelivered,
                            1,
                            Math.Min(64, currentSegmentSize - segmentDelivered));
                        IReadOnlyList<string> rawMeasurements;
                        AcquisitionTimePoint responseReceived;
                        try
                        {
                            rawMeasurements = await vm.RemoveHantekMeasurementsAsync(
                                requestedReadings,
                                readTimeoutMilliseconds,
                                cancellationToken);
                            responseReceived = CaptureTimePoint();
                        }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            vm.SetInstrumentConfigurationError(channel.Kind, ex.Message);
                            return false;
                        }

                        if (rawMeasurements.Count == 0)
                        {
                            // The VISA service has reopened the session. Do not continue this
                            // segment: a missing reply makes its FIFO/index association uncertain.
                            return false;
                        }

                        foreach (string rawMeasurement in rawMeasurements)
                        {
                            if (cancellationToken.IsCancellationRequested)
                            {
                                break;
                            }

                            int sampleIndexInSegment = segmentDelivered;
                            TimeSpan sampleElapsed = segmentStart + TimeSpan.FromTicks(
                                sampleInterval.Ticks * (sampleIndexInSegment + 1L));
                            DateTime estimatedMeasurementUtc = segmentAnchor.Utc + TimeSpan.FromTicks(
                                sampleInterval.Ticks * (sampleIndexInSegment + 1L));
                            long sequenceNumber = channel.NextSequenceNumber++;
                            SampleTiming timing = new(
                                sequenceNumber,
                                segmentNumber,
                                sampleIndexInSegment,
                                estimatedMeasurementUtc,
                                responseReceived.Utc,
                                sampleElapsed,
                                AcquisitionTimestampSource.NominalCadence,
                                TimestampUncertaintyMilliseconds: null);
                            if (!await CapturePreparedSampleAsync(
                                    vm,
                                    channel,
                                    rawMeasurement,
                                    timing,
                                    cancellationToken))
                            {
                                return false;
                            }

                            segmentDelivered++;
                            nextMeasurementAt = segmentStart + TimeSpan.FromTicks(sampleInterval.Ticks * (segmentDelivered + 1L));
                            channel.NextSampleAt = nextMeasurementAt;
                            Interlocked.Exchange(ref _plotDirty, 1);
                        }

                        nextQueryAt = responseReceived.ActiveElapsed + drainInterval;
                    }

                    if (abortedForPause)
                    {
                        while (_isPaused && !cancellationToken.IsCancellationRequested)
                        {
                            await Task.Delay(100, cancellationToken);
                        }

                        continue;
                    }

                    if (segmentDelivered == 0)
                    {
                        return false;
                    }

                    if (segmentDelivered < currentSegmentSize &&
                        (_acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero) < configuredDuration)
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
                    // The acquisition token is normally cancelled before cleanup. A fresh token
                    // is required so ABOR actually reaches the instrument on Stop/duration end.
                    await vm.AbortHantekAcquisitionAsync(CancellationToken.None);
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

                    if (Interlocked.Exchange(ref _plotDirty, 0) == 1)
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
            CancellationToken cancellationToken)
        {
            string rawMeasurement;
            AcquisitionTimePoint requestStarted = CaptureTimePoint();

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

            AcquisitionTimePoint responseReceived = CaptureTimePoint();
            if (channel.Kind == InstrumentKind.HantekHdm3065 &&
                vm.IsHantekAutoRangeSelected &&
                responseReceived.ActiveElapsed >= channel.NextRangeProbeAt)
            {
                channel.ActiveRange = await vm.QueryHantekActiveRangeAsync(cancellationToken) ?? channel.ActiveRange;
                channel.NextRangeProbeAt = responseReceived.ActiveElapsed + TimeSpan.FromSeconds(2);
            }

            SampleTiming timing = CreateStandardSampleTiming(channel, requestStarted, responseReceived);
            return await CapturePreparedSampleAsync(
                vm,
                channel,
                rawMeasurement,
                timing,
                cancellationToken);
        }

        private async Task<bool> CapturePreparedSampleAsync(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            string rawMeasurement,
            SampleTiming timing,
            CancellationToken cancellationToken)
        {
            InstrumentKind kind = channel.Kind;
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

            DateTime sampleTime = timing.EstimatedMeasurementTimestampUtc.ToLocalTime();
            double sampleSeconds = timing.Elapsed.TotalSeconds;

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
                            vm.GetMeasurementUnit(kind),
                            timing.SequenceNumber,
                            timing.SegmentNumber,
                            timing.SampleIndexInSegment,
                            timing.EstimatedMeasurementTimestampUtc,
                            timing.ReceivedTimestampUtc,
                            timing.TimestampSource,
                            timing.TimestampUncertaintyMilliseconds,
                            channel.ActiveRange),
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    vm.SetInstrumentConfigurationError(kind, $"Falha ao salvar o ensaio: {ex.Message}");
                    _acquisitionCts?.Cancel();
                    return false;
                }
            }

            UpdateChannelPerformance(vm, channel, sampleSeconds);
            return true;
        }

        private static void UpdateChannelPerformance(
            AcquisitionViewModel vm,
            AcquisitionChannel channel,
            double sampleSeconds)
        {
            if (channel.LastCapturedSampleSeconds.HasValue)
            {
                double gapSeconds = sampleSeconds - channel.LastCapturedSampleSeconds.Value;
                double gapThresholdSeconds = Math.Max(1d, channel.Interval.TotalSeconds * 5d);
                if (gapSeconds > gapThresholdSeconds)
                {
                    channel.GapCount++;
                    channel.LargestGapSeconds = Math.Max(channel.LargestGapSeconds, gapSeconds);
                }
            }

            channel.FirstCapturedSampleSeconds ??= sampleSeconds;
            channel.LastCapturedSampleSeconds = sampleSeconds;
            channel.CapturedSampleCount++;

            if (channel.Kind != InstrumentKind.HantekHdm3065 ||
                sampleSeconds < channel.NextPerformanceUpdateSeconds)
            {
                return;
            }

            double measuredDuration = sampleSeconds - channel.FirstCapturedSampleSeconds.GetValueOrDefault(sampleSeconds);
            double effectiveRate = measuredDuration > 0d && channel.CapturedSampleCount > 1
                ? (channel.CapturedSampleCount - 1d) / measuredDuration
                : 0d;
            double targetRate = channel.Interval.TotalSeconds > 0d
                ? 1d / channel.Interval.TotalSeconds
                : 0d;
            vm.UpdateHantekAcquisitionPerformance(
                effectiveRate,
                targetRate,
                channel.GapCount,
                channel.LargestGapSeconds);
            channel.NextPerformanceUpdateSeconds = sampleSeconds + 1d;
        }

        private AcquisitionTimePoint CaptureTimePoint()
        {
            long monotonicTimestamp = Stopwatch.GetTimestamp();
            TimeSpan elapsed = _acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero;
            DateTime utc = _acquisitionTimebase?.GetUtc(monotonicTimestamp) ?? DateTime.UtcNow;
            return new AcquisitionTimePoint(monotonicTimestamp, utc, elapsed);
        }

        private static SampleTiming CreateStandardSampleTiming(
            AcquisitionChannel channel,
            AcquisitionTimePoint requestStarted,
            AcquisitionTimePoint responseReceived)
        {
            TimeSpan requestDuration = responseReceived.Utc - requestStarted.Utc;
            bool useReceptionTime = channel.Kind == InstrumentKind.YokogawaTy720;
            DateTime estimatedUtc = useReceptionTime
                ? responseReceived.Utc
                : requestStarted.Utc + TimeSpan.FromTicks(requestDuration.Ticks / 2);
            TimeSpan estimatedElapsed = useReceptionTime
                ? responseReceived.ActiveElapsed
                : requestStarted.ActiveElapsed + TimeSpan.FromTicks(
                    (responseReceived.ActiveElapsed - requestStarted.ActiveElapsed).Ticks / 2);
            AcquisitionTimestampSource source = channel.Kind switch
            {
                InstrumentKind.Hp3478A => AcquisitionTimestampSource.HostTrigger,
                InstrumentKind.YokogawaTy720 => AcquisitionTimestampSource.HostReception,
                _ => AcquisitionTimestampSource.HostQueryWindow
            };
            double uncertaintyMilliseconds = useReceptionTime
                ? Math.Max(channel.Interval.TotalMilliseconds, Math.Max(0d, requestDuration.TotalMilliseconds))
                : Math.Max(0d, requestDuration.TotalMilliseconds / 2d);
            long sequenceNumber = channel.NextSequenceNumber++;

            return new SampleTiming(
                sequenceNumber,
                0,
                SaturatingToInt(sequenceNumber),
                estimatedUtc,
                responseReceived.Utc,
                estimatedElapsed,
                source,
                uncertaintyMilliseconds);
        }

        private static SampleTiming CreateTy720ConsecutiveSampleTiming(
            AcquisitionChannel channel,
            AcquisitionTimePoint responseReceived)
        {
            long sequenceNumber = channel.NextSequenceNumber++;
            return new SampleTiming(
                sequenceNumber,
                0,
                SaturatingToInt(sequenceNumber),
                responseReceived.Utc,
                responseReceived.Utc,
                responseReceived.ActiveElapsed,
                AcquisitionTimestampSource.HostReception,
                TimestampUncertaintyMilliseconds: null);
        }

        private static int SaturatingToInt(long value)
        {
            return value >= int.MaxValue ? int.MaxValue : value <= int.MinValue ? int.MinValue : (int)value;
        }

        private static TimeSpan GetNextScheduledSample(
            TimeSpan previousScheduledSample,
            TimeSpan interval,
            TimeSpan sampleCompletedAt)
        {
            long intervalTicks = Math.Max(interval.Ticks, 1L);
            long nextTicks = previousScheduledSample.Ticks + intervalTicks;
            return TimeSpan.FromTicks(Math.Max(nextTicks, sampleCompletedAt.Ticks));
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
                    AddScaledPlotValue(
                        vm,
                        kind,
                        _hantekXs,
                        _hantekYs,
                        _hantekPlotState,
                        plotValue,
                        sampleSeconds);
                }
                else if (kind == InstrumentKind.YokogawaTy720)
                {
                    AddPlotValueWithGap(
                        vm,
                        kind,
                        _ty720Xs,
                        _ty720Ys,
                        _ty720PlotState,
                        plotValue,
                        sampleSeconds);
                }
                else
                {
                    AddScaledPlotValue(
                        vm,
                        kind,
                        _hpXs,
                        _hpYs,
                        _hpPlotState,
                        plotValue,
                        sampleSeconds);
                }
            }
        }

        private static void AddScaledPlotValue(
            AcquisitionViewModel vm,
            InstrumentKind kind,
            List<double> xs,
            List<double> ys,
            PlotSeriesScaleState state,
            double baseValue,
            double sampleSeconds)
        {
            state.MaximumAbsoluteValue = Math.Max(state.MaximumAbsoluteValue, Math.Abs(baseValue));
            (string displayUnit, double multiplier) = vm.GetPlotDisplayScale(kind, state.MaximumAbsoluteValue);
            if (multiplier > 0d && Math.Abs(multiplier - state.Multiplier) > double.Epsilon)
            {
                double ratio = multiplier / state.Multiplier;
                for (int index = 0; index < ys.Count; index++)
                {
                    if (double.IsFinite(ys[index]))
                    {
                        ys[index] *= ratio;
                    }
                }

                state.Multiplier = multiplier;
            }

            state.DisplayUnit = displayUnit;
            AddPlotValueWithGap(vm, kind, xs, ys, state, baseValue * state.Multiplier, sampleSeconds);
        }

        private static void AddPlotValueWithGap(
            AcquisitionViewModel vm,
            InstrumentKind kind,
            List<double> xs,
            List<double> ys,
            PlotSeriesScaleState state,
            double plotValue,
            double sampleSeconds)
        {
            double gapThresholdSeconds = GetPlotGapThresholdSeconds(vm.GetSampleRate(kind));
            if (state.LastSampleSeconds.HasValue &&
                sampleSeconds - state.LastSampleSeconds.Value > gapThresholdSeconds)
            {
                xs.Add(sampleSeconds);
                ys.Add(double.NaN);
            }

            xs.Add(sampleSeconds);
            ys.Add(plotValue);
            state.LastSampleSeconds = sampleSeconds;
        }

        private static double GetPlotGapThresholdSeconds(string? sampleRate)
        {
            return !string.IsNullOrWhiteSpace(sampleRate) &&
                   TryParseSampleRate(sampleRate, out double samplesPerSecond) &&
                   samplesPerSecond > 0d
                ? Math.Max(1d, 5d / samplesPerSecond)
                : 1d;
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

                if (sender == cb_HantekNplc || sender == cb_HantekMeasurementType || sender == cb_HantekRange)
                {
                    await vm.ApplyHantekConfigurationAsync(
                        GetSelectedContent(cb_HantekNplc),
                        GetSelectedContent(cb_HantekMeasurementType),
                        GetSelectedContent(cb_HantekRange));
                }
                else if (sender == cb_Ty720MeasurementType)
                {
                    await vm.ApplyTy720ConfigurationAsync(GetSelectedContent(cb_Ty720MeasurementType));
                }
                else if (sender == cb_HpResolution || sender == cb_HpMeasurementType || sender == cb_HpRange)
                {
                    await vm.ApplyHpConfigurationAsync(
                        GetSelectedContent(cb_HpResolution),
                        GetSelectedContent(cb_HpMeasurementType),
                        GetSelectedContent(cb_HpRange));
                }
            }
            catch (Exception ex)
            {
                if (sender == cb_HantekNplc || sender == cb_HantekMeasurementType || sender == cb_HantekRange)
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
            cb_HantekMeasurementType.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HantekRange.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
            cb_HpResolution.SelectionChanged -= AcquisitionConfiguration_SelectionChanged;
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

            SetBrushResource("SaveButtonHoverBrush", isDark ? "#FF2DD4BF" : "#FF0D9488");
            SetBrushResource("SaveButtonPressedBrush", isDark ? "#FF14B8A6" : "#FF115E59");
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
                plot_Signal.Plot.Layout.Default();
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

                _hantekScatter = null;
                _ty720Scatter = null;
                _hpScatter = null;

                if (showHantek)
                {
                    _hantekScatter = plot_Signal.Plot.Add.Scatter(_hantekXs, _hantekYs, color: hantekColor);
                    _hantekScatter.LegendText = vm?.HantekTabTitle ?? "HDM3065";
                    _hantekScatter.LineWidth = 2.8f;
                    _hantekScatter.MarkerSize = 4;
                    _hantekScatter.Axes.XAxis = plot_Signal.Plot.Axes.Bottom;
                    _hantekScatter.Axes.YAxis = _signalLeftAxis;
                }

                if (showTy720)
                {
                    _ty720Scatter = plot_Signal.Plot.Add.Scatter(_ty720Xs, _ty720Ys, color: ty720Color);
                    _ty720Scatter.LegendText = vm?.Ty720TabTitle ?? "TY720";
                    _ty720Scatter.LineWidth = 2.8f;
                    _ty720Scatter.MarkerSize = 4;
                    _ty720Scatter.Axes.XAxis = plot_Signal.Plot.Axes.Bottom;
                    _ty720Scatter.Axes.YAxis = showHantek ? _signalLeftAxis : (showHp ? _signalRightAxis ?? _signalLeftAxis : _signalLeftAxis);
                }

                if (showHp)
                {
                    _hpScatter = plot_Signal.Plot.Add.Scatter(_hpXs, _hpYs, color: hpColor);
                    _hpScatter.LegendText = vm?.HpTabTitle ?? "HP 3478A";
                    _hpScatter.LineWidth = 2.8f;
                    _hpScatter.MarkerSize = 4;
                    _hpScatter.Axes.XAxis = plot_Signal.Plot.Axes.Bottom;
                    _hpScatter.Axes.YAxis = needsRightAxis ? _signalRightAxis! : _signalLeftAxis;
                }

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
                showHantek || showHp,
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
                // Preserve space for the centered label of the last X tick when no right Y axis is rendered.
                rightAxisBase.MinimumSize = SingleAxisRightPadding;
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
                ? NormalizeAxisUnit(string.IsNullOrWhiteSpace(_hantekPlotState.DisplayUnit)
                    ? vm?.HantekDisplayUnit
                    : _hantekPlotState.DisplayUnit)
                : kind == InstrumentKind.YokogawaTy720
                    ? NormalizeAxisUnit(vm?.Ty720DisplayUnit)
                : NormalizeAxisUnit(string.IsNullOrWhiteSpace(_hpPlotState.DisplayUnit)
                    ? vm?.HpDisplayUnit
                    : _hpPlotState.DisplayUnit);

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
                Exception? persistenceException = null;

                if (currentTestSession is not null)
                {
                    try
                    {
                        await currentTestSession.CompleteAsync();
                    }
                    catch (Exception ex)
                    {
                        persistenceException = ex;
                    }

                    try
                    {
                        await currentTestSession.DisposeAsync();
                    }
                    catch (Exception ex)
                    {
                        persistenceException ??= ex;
                    }
                }

                if (ReferenceEquals(_testSession, currentTestSession))
                {
                    _testSession = null;
                }

                if (persistenceException is null)
                {
                    await FinalizePendingTestSaveAsync(vm);
                }
                else
                {
                    _pendingTestSaveFilePath = null;
                    vm.SetTestSaveFailed(persistenceException.Message);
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

            ScrollLatestSamplesIntoView();
        }

        private void ScrollLatestSamplesIntoView()
        {
            ScrollFirstItemIntoView(dg_HantekSamples);
            ScrollFirstItemIntoView(dg_HpSamples);
            ScrollFirstItemIntoView(dg_Ty720Samples);
        }

        private static void ScrollFirstItemIntoView(DataGrid dataGrid)
        {
            if (dataGrid.Items.Count > 0)
            {
                dataGrid.ScrollIntoView(dataGrid.Items[0]);
            }
        }

        private void SamplesDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not DataGrid dataGrid ||
                e.Key != Key.C ||
                !Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                return;
            }

            e.Handled = TryCopySelectedSampleCells(dataGrid);
        }

        private void CopySelectedSamples_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuItem menuItem ||
                ItemsControl.ItemsControlFromItemContainer(menuItem) is not ContextMenu contextMenu ||
                contextMenu.PlacementTarget is not DataGrid dataGrid)
            {
                return;
            }

            TryCopySelectedSampleCells(dataGrid);
        }

        private static bool TryCopySelectedSampleCells(DataGrid dataGrid)
        {
            List<DataGridCellInfo> selectedCells = dataGrid.SelectedCells
                .Where(cell => cell.IsValid)
                .OrderBy(cell => dataGrid.Items.IndexOf(cell.Item))
                .ThenBy(cell => cell.Column.DisplayIndex)
                .ToList();

            if (selectedCells.Count == 0 && dataGrid.CurrentCell.IsValid)
            {
                selectedCells.Add(dataGrid.CurrentCell);
            }

            if (selectedCells.Count == 0)
            {
                return false;
            }

            DataGridColumn[] selectedColumns = selectedCells
                .Select(cell => cell.Column)
                .Distinct()
                .OrderBy(column => column.DisplayIndex)
                .ToArray();

            object[] selectedItems = selectedCells
                .Select(cell => cell.Item)
                .Distinct()
                .OrderBy(dataGrid.Items.IndexOf)
                .ToArray();

            HashSet<(object Item, DataGridColumn Column)> selectedCoordinates = selectedCells
                .Select(cell => (cell.Item, cell.Column))
                .ToHashSet();

            StringBuilder clipboardText = new();
            for (int rowIndex = 0; rowIndex < selectedItems.Length; rowIndex++)
            {
                if (rowIndex > 0)
                {
                    clipboardText.AppendLine();
                }

                object item = selectedItems[rowIndex];
                for (int columnIndex = 0; columnIndex < selectedColumns.Length; columnIndex++)
                {
                    if (columnIndex > 0)
                    {
                        clipboardText.Append('\t');
                    }

                    DataGridColumn column = selectedColumns[columnIndex];
                    if (!selectedCoordinates.Contains((item, column)))
                    {
                        continue;
                    }

                    object? value = column.OnCopyingCellClipboardContent(item);
                    clipboardText.Append(NormalizeClipboardCell(value));
                }
            }

            return TrySetClipboardText(clipboardText.ToString());
        }

        private static string NormalizeClipboardCell(object? value)
        {
            return value?.ToString()?
                .Replace('\t', ' ')
                .Replace("\r\n", " ")
                .Replace('\r', ' ')
                .Replace('\n', ' ') ?? string.Empty;
        }

        private static bool TrySetClipboardText(string text)
        {
            const int maximumAttempts = 3;

            for (int attempt = 1; attempt <= maximumAttempts; attempt++)
            {
                try
                {
                    Clipboard.SetDataObject(text, true);
                    return true;
                }
                catch (ExternalException)
                {
                    if (attempt == maximumAttempts)
                    {
                        return false;
                    }

                    Thread.Sleep(20);
                }
            }

            return false;
        }

        private bool TryCreateChannels(AcquisitionViewModel vm, out List<AcquisitionChannel> channels, out string validationMessage)
        {
            channels = [];
            List<string> validationMessages = [];

            if (vm.IsHantekConnected)
            {
                if (!TryBuildChannel(InstrumentKind.HantekHdm3065, vm.SelectedHantekMeasurementType, vm.GetSampleRate(InstrumentKind.HantekHdm3065), out AcquisitionChannel? hantekChannel, out validationMessage))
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
                if (vm.IsTy720CapacitanceMeasurement)
                {
                    channels.Add(new AcquisitionChannel(InstrumentKind.YokogawaTy720, TimeSpan.Zero));
                }
                else if (!TryBuildChannel(InstrumentKind.YokogawaTy720, vm.SelectedTy720MeasurementType, vm.GetSampleRate(InstrumentKind.YokogawaTy720), out AcquisitionChannel? ty720Channel, out validationMessage))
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
                if (!TryBuildChannel(InstrumentKind.Hp3478A, vm.SelectedHpMeasurementType, vm.GetSampleRate(InstrumentKind.Hp3478A), out AcquisitionChannel? hpChannel, out validationMessage))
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
                validationMessage = "Não foi possível determinar automaticamente a maior taxa teórica para a configuração atual.";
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

            public long NextSequenceNumber { get; set; }

            public int NextSegmentNumber { get; set; }

            public string? ActiveRange { get; set; }

            public TimeSpan NextRangeProbeAt { get; set; }

            public long CapturedSampleCount { get; set; }

            public double? FirstCapturedSampleSeconds { get; set; }

            public double? LastCapturedSampleSeconds { get; set; }

            public int GapCount { get; set; }

            public double LargestGapSeconds { get; set; }

            public double NextPerformanceUpdateSeconds { get; set; }
        }

        private sealed class PlotSeriesScaleState
        {
            public double MaximumAbsoluteValue { get; set; }

            public double Multiplier { get; set; } = 1d;

            public string DisplayUnit { get; set; } = string.Empty;

            public double? LastSampleSeconds { get; set; }

            public void Reset()
            {
                MaximumAbsoluteValue = 0d;
                Multiplier = 1d;
                DisplayUnit = string.Empty;
                LastSampleSeconds = null;
            }
        }

        private sealed record AcquisitionTimePoint(long MonotonicTimestamp, DateTime Utc, TimeSpan ActiveElapsed);

        private sealed record SampleTiming(
            long SequenceNumber,
            int SegmentNumber,
            int SampleIndexInSegment,
            DateTime EstimatedMeasurementTimestampUtc,
            DateTime ReceivedTimestampUtc,
            TimeSpan Elapsed,
            AcquisitionTimestampSource TimestampSource,
            double? TimestampUncertaintyMilliseconds);

        private sealed class AcquisitionTimebase
        {
            private readonly DateTime _anchorUtc;
            private readonly long _anchorTimestamp;

            private AcquisitionTimebase(DateTime anchorUtc, long anchorTimestamp)
            {
                _anchorUtc = anchorUtc;
                _anchorTimestamp = anchorTimestamp;
            }

            public static AcquisitionTimebase Start()
            {
                long timestamp = Stopwatch.GetTimestamp();
                return new AcquisitionTimebase(DateTime.UtcNow, timestamp);
            }

            public DateTime GetUtc(long monotonicTimestamp)
            {
                double seconds = (monotonicTimestamp - _anchorTimestamp) / (double)Stopwatch.Frequency;
                return _anchorUtc + TimeSpan.FromSeconds(seconds);
            }
        }

        private sealed record PendingSample(InstrumentKind Kind, string RawMeasurement, DateTime SampleTime);
    }
}


