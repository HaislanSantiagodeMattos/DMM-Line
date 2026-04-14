using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Theming;
using DMM_Line.ViewModels.Pages;
using ScottPlot;
using Wpf.Ui.Appearance;

namespace DMM_Line.Views
{
    public partial class AcquisitionView : UserControl
    {
        private readonly List<double> _hantekXs = [];
        private readonly List<double> _hantekYs = [];
        private readonly List<double> _hpXs = [];
        private readonly List<double> _hpYs = [];
        private bool _plotsInitialized;
        private CancellationTokenSource? _acquisitionCts;
        private Task? _acquisitionTask;
        private Stopwatch? _acquisitionStopwatch;
        private bool _isPaused;

        public AcquisitionView()
        {
            InitializeComponent();
            Loaded += AcquisitionView_Loaded;
            Unloaded += AcquisitionView_Unloaded;
            btn_StartAcquisition.Click += Btn_StartAcquisition_Click;
            btn_PauseAcquisition.Click += Btn_PauseAcquisition_Click;
            btn_StopAcquisition.Click += Btn_StopAcquisition_Click;
        }

        private async void AcquisitionView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_plotsInitialized)
            {
                ApplySampleColumnHeaders();
                ConfigureSignalPlot();
                return;
            }

            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);

            cb_HantekNplc.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HantekSampleRate.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HantekMeasurementType.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HantekRange.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpResolution.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpSampleRate.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpMeasurementType.SelectionChanged += AcquisitionConfiguration_SelectionChanged;
            cb_HpRange.SelectionChanged += AcquisitionConfiguration_SelectionChanged;

            ApplySampleColumnHeaders();
            ConfigureSignalPlot();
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
                if (vm.IsHantekConnected)
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.HantekHdm3065, validationMessage);
                }

                if (vm.IsHpConnected)
                {
                    vm.SetInstrumentConfigurationError(InstrumentKind.Hp3478A, validationMessage);
                }

                return;
            }

            TimeSpan configuredDuration = GetSelectedPeriod();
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

            _acquisitionCts?.Cancel();
            _acquisitionCts = new CancellationTokenSource();
            _acquisitionStopwatch = Stopwatch.StartNew();
            _isPaused = false;

            _hantekXs.Clear();
            _hantekYs.Clear();
            _hpXs.Clear();
            _hpYs.Clear();

            vm.ResetAcquisitionData();
            vm.BeginAcquisition();
            ConfigureSignalPlot();

            _acquisitionTask = RunAcquisitionLoopAsync(vm, channels, configuredDuration, _acquisitionCts.Token);

            try
            {
                await _acquisitionTask;
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _acquisitionStopwatch?.Stop();
                _acquisitionCts?.Dispose();
                _acquisitionCts = null;
                _acquisitionTask = null;
            }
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

        private async void Btn_StopAcquisition_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AcquisitionViewModel vm)
            {
                return;
            }

            _isPaused = false;
            _acquisitionCts?.Cancel();

            if (_acquisitionTask is not null)
            {
                try
                {
                    await _acquisitionTask;
                }
                catch (OperationCanceledException)
                {
                }
            }

            vm.StopAcquisition();
        }

        private async Task RunAcquisitionLoopAsync(
            AcquisitionViewModel vm,
            List<AcquisitionChannel> channels,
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
                    vm.UpdateElapsed(elapsed);

                    if (elapsed >= configuredDuration)
                    {
                        vm.CompleteAcquisition();
                        break;
                    }

                    bool hasRenderedSample = false;

                    foreach (AcquisitionChannel channel in channels)
                    {
                        while (elapsed >= channel.NextSampleAt)
                        {
                            if (await CaptureSampleAsync(vm, channel, elapsed, cancellationToken))
                            {
                                hasRenderedSample = true;
                            }

                            channel.NextSampleAt += channel.Interval;
                            elapsed = _acquisitionStopwatch?.Elapsed ?? elapsed;
                        }
                    }

                    if (hasRenderedSample)
                    {
                        RenderSignalPlot(vm);
                    }

                    TimeSpan remaining = configuredDuration - (_acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero);
                    if (remaining <= TimeSpan.Zero)
                    {
                        vm.CompleteAcquisition();
                        break;
                    }

                    TimeSpan nextDue = channels
                        .Select(channel => channel.NextSampleAt - (_acquisitionStopwatch?.Elapsed ?? TimeSpan.Zero))
                        .Where(delay => delay > TimeSpan.Zero)
                        .DefaultIfEmpty(TimeSpan.FromMilliseconds(50))
                        .Min();

                    int delayMilliseconds = (int)Math.Clamp(nextDue.TotalMilliseconds, 10, 250);
                    await Task.Delay(delayMilliseconds, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                if (vm.IsAcquisitionRunning || vm.IsAcquisitionPaused)
                {
                    vm.StopAcquisition();
                }

                throw;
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
                    InstrumentKind.Hp3478A => await vm.ReadHpMeasurementAsync(cancellationToken),
                    _ => string.Empty
                };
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

            double? numericValue = vm.RegisterMeasurement(channel.Kind, rawMeasurement, DateTime.Now);
            if (!numericValue.HasValue)
            {
                return false;
            }

            if (channel.Kind == InstrumentKind.HantekHdm3065)
            {
                _hantekXs.Add(elapsed.TotalSeconds);
                _hantekYs.Add(numericValue.Value);
            }
            else
            {
                _hpXs.Add(elapsed.TotalSeconds);
                _hpYs.Add(numericValue.Value);
            }

            return true;
        }

        private async void AcquisitionConfiguration_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DataContext is not AcquisitionViewModel vm)
            {
                return;
            }

            try
            {
                if (sender == cb_HantekNplc || sender == cb_HantekSampleRate || sender == cb_HantekMeasurementType || sender == cb_HantekRange)
                {
                    await vm.ApplyHantekConfigurationAsync(
                        GetSelectedContent(cb_HantekNplc),
                        GetSelectedContent(cb_HantekSampleRate),
                        GetSelectedContent(cb_HantekMeasurementType),
                        GetSelectedContent(cb_HantekRange));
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

            if (_plotsInitialized)
            {
                ConfigureSignalPlot();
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

            if (TryGetThemeService(out IAppThemeService? themeService) && themeService is not null)
            {
                themeService.ThemeChanged -= ThemeService_ThemeChanged;
            }
        }

        private void ThemeService_ThemeChanged(object? sender, AppThemeOption theme)
        {
            Dispatcher.Invoke(() =>
            {
                ConfigureSignalPlot();
                if (_hantekYs.Count > 0 || _hpYs.Count > 0)
                {
                    RenderSignalPlot(DataContext as AcquisitionViewModel);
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

        private void ConfigureSignalPlot()
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var figureColor = isDark ? Color.FromHex("#1B2230") : Colors.White;
            var dataColor = isDark ? Color.FromHex("#151B26") : Color.FromHex("#F8FAFD");
            var gridColor = isDark ? Color.FromHex("#344051") : Color.FromHex("#D6E0EA");
            var textColor = isDark ? Color.FromHex("#E8ECF4") : Color.FromHex("#1A237E");

            plot_Signal.Plot.Clear();
            plot_Signal.Plot.FigureBackground.Color = figureColor;
            plot_Signal.Plot.DataBackground.Color = dataColor;
            plot_Signal.Plot.Title(DataContext is AcquisitionViewModel vm ? vm.ChartTitle : "Acquisition chart");
            plot_Signal.Plot.XLabel("Tempo (s)");
            plot_Signal.Plot.YLabel(GetYAxisLabel());
            plot_Signal.Plot.Axes.Color(textColor);
            plot_Signal.Plot.Axes.Margins(left: 0.08, right: 0.02, bottom: 0.12, top: 0.08);
            plot_Signal.Plot.Grid.MajorLineColor = gridColor;
            plot_Signal.Refresh();
        }

        private void RenderSignalPlot(AcquisitionViewModel? vm)
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var hantekColor = isDark ? Color.FromHex("#61B2FF") : Color.FromHex("#1D4ED8");
            var hpColor = isDark ? Color.FromHex("#F59E0B") : Color.FromHex("#C2410C");

            ConfigureSignalPlot();

            if (_hantekYs.Count > 0)
            {
                var hantekSeries = plot_Signal.Plot.Add.Scatter(_hantekXs.ToArray(), _hantekYs.ToArray(), color: hantekColor);
                hantekSeries.LegendText = vm?.HantekTabTitle ?? "HDM3065";
            }

            if (_hpYs.Count > 0)
            {
                var hpSeries = plot_Signal.Plot.Add.Scatter(_hpXs.ToArray(), _hpYs.ToArray(), color: hpColor);
                hpSeries.LegendText = vm?.HpTabTitle ?? "HP 3478A";
            }

            if (_hantekYs.Count > 0 || _hpYs.Count > 0)
            {
                plot_Signal.Plot.ShowLegend();
            }

            plot_Signal.Refresh();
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

            col_HpMeasurement.Header = vm.SampleMeasurementColumn;
            col_HpUnit.Header = vm.SampleUnitColumn;
            col_HpDateTime.Header = vm.SampleDateTimeColumn;
        }

        private string GetYAxisLabel()
        {
            string? hantekType = GetSelectedContent(cb_HantekMeasurementType);
            string? hpType = GetSelectedContent(cb_HpMeasurementType);

            if (!string.IsNullOrWhiteSpace(hantekType) && !string.IsNullOrWhiteSpace(hpType) && !string.Equals(hantekType, hpType, StringComparison.OrdinalIgnoreCase))
            {
                return "Valor medido";
            }

            return hpType ?? hantekType ?? "Measured value";
        }

        private TimeSpan GetSelectedPeriod()
        {
            int hours = ParseComboValue(cb_PeriodHours);
            int minutes = ParseComboValue(cb_PeriodMinutes);
            int seconds = ParseComboValue(cb_PeriodSeconds);
            return new TimeSpan(hours, minutes, seconds);
        }

        private bool TryCreateChannels(AcquisitionViewModel vm, out List<AcquisitionChannel> channels, out string validationMessage)
        {
            channels = [];

            if (vm.IsHantekConnected)
            {
                if (!TryBuildChannel(InstrumentKind.HantekHdm3065, vm.SelectedHantekMeasurementType, vm.SelectedHantekSampleRate, out AcquisitionChannel? hantekChannel, out validationMessage))
                {
                    return false;
                }

                channels.Add(hantekChannel!);
            }

            if (vm.IsHpConnected)
            {
                if (!TryBuildChannel(InstrumentKind.Hp3478A, vm.SelectedHpMeasurementType, vm.SelectedHpSampleRate, out AcquisitionChannel? hpChannel, out validationMessage))
                {
                    return false;
                }

                channels.Add(hpChannel!);
            }

            validationMessage = string.Empty;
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
                validationMessage = "Selecione o tipo de medição antes de iniciar a coleta.";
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

        private static int ParseComboValue(ComboBox comboBox)
        {
            string? value = GetSelectedContent(comboBox);
            return int.TryParse(value, out int parsedValue) ? parsedValue : 0;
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
    }
}
