using System.ComponentModel;
using System.Windows;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Resources;
using MediaVisualTreeHelper = System.Windows.Media.VisualTreeHelper;
using MediaRenderTargetBitmap = System.Windows.Media.Imaging.RenderTargetBitmap;
using MediaPixelFormats = System.Windows.Media.PixelFormats;
using MediaPngBitmapEncoder = System.Windows.Media.Imaging.PngBitmapEncoder;
using MediaBitmapFrame = System.Windows.Media.Imaging.BitmapFrame;
using DMM_Line.Common.Instruments;
using DMM_Line.Reports;
using DMM_Line.ViewModels.Pages;
using System.Globalization;
using ScottPlot;
using ScottPlot.Plottables;
using Wpf.Ui.Appearance;

namespace DMM_Line.Views
{
    public partial class AnalysisView : UserControl
    {
        private const string PlotSymbolFontName = "Segoe UI Symbol";
        private const double HistogramKdeBandwidthFactor = 0.85d;
        private AnalysisViewModel? _viewModel;
        private VerticalLine? _cursor1Line;
        private VerticalLine? _cursor2Line;
        private AxisLine? _cursorBeingDragged;
        private double _timeSeriesMinX;
        private double _timeSeriesMaxX;
        private double _timeSeriesMinY;
        private double _timeSeriesMaxY;
        private IYAxis? _timeSeriesTy720Axis;

        public AnalysisView()
        {
            InitializeComponent();
            ApplyOverlayFonts();
            Loaded += HandleLoaded;
            Unloaded += HandleUnloaded;
            DataContextChanged += HandleDataContextChanged;
            SizeChanged += HandleSizeChanged;
            plot_TimeSeries.MouseLeftButtonDown += Plot_TimeSeries_MouseLeftButtonDown;
            plot_TimeSeries.MouseMove += Plot_TimeSeries_MouseMove;
            plot_TimeSeries.MouseLeftButtonUp += Plot_TimeSeries_MouseLeftButtonUp;
            plot_TimeSeries.MouseLeave += Plot_TimeSeries_MouseLeftButtonUp;
            plot_TimeSeries.Plot.RenderManager.RenderFinished += HandleTimeSeriesRenderFinished;
        }

        private void HandleLoaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(DataContext as AnalysisViewModel);
            UpdateMeasurementGridHeaders();
            UpdateExportUiState();
            RefreshPlots();
        }

        private void HandleUnloaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(null);
        }

        private void HandleTimeSeriesRenderFinished(object? sender, RenderDetails e)
        {
            if (!IsLoaded)
            {
                return;
            }

            Dispatcher.BeginInvoke(UpdateCursorOverlay);
        }

        private void HandleSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!IsLoaded)
            {
                return;
            }

            RefreshPlots();
        }

        private void HandleDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachViewModel(e.NewValue as AnalysisViewModel);
            UpdateMeasurementGridHeaders();
            RefreshPlots();
        }

        private void AnalysisPlots_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ReferenceEquals(tab_AnalysisPlots.SelectedItem, tab_TestDescription))
            {
                return;
            }

            Dispatcher.BeginInvoke(() =>
            {
                tb_TestDescription.Focus();
                Keyboard.Focus(tb_TestDescription);
                tb_TestDescription.CaretIndex = tb_TestDescription.Text?.Length ?? 0;
            }, System.Windows.Threading.DispatcherPriority.Input);
        }

        private void AttachViewModel(AnalysisViewModel? newViewModel)
        {
            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged -= HandleViewModelPropertyChanged;
                _viewModel.SessionLoaded -= HandleSessionLoaded;
            }

            _viewModel = newViewModel;

            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged += HandleViewModelPropertyChanged;
                _viewModel.SessionLoaded += HandleSessionLoaded;
            }
        }

        private void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(AnalysisViewModel.SelectedInstrumentFilter) or
                nameof(AnalysisViewModel.SearchFilterText) or
                nameof(AnalysisViewModel.LoadedSessionName) or
                nameof(AnalysisViewModel.SelectedDerivedQuantity))
            {
                Dispatcher.Invoke(RefreshPlots);
            }

            if (e.PropertyName is nameof(AnalysisViewModel.IsExporting) or
                nameof(AnalysisViewModel.CanExportAnalysis))
            {
                Dispatcher.Invoke(UpdateExportUiState);
            }

            if (e.PropertyName is nameof(AnalysisViewModel.MeasurementsColumnElapsed) or
                nameof(AnalysisViewModel.MeasurementsColumnMeasurement) or
                nameof(AnalysisViewModel.MeasurementsColumnUnit) or
                nameof(AnalysisViewModel.MeasurementsColumnTimestamp) or
                nameof(AnalysisViewModel.MeasurementsColumnRaw))
            {
                Dispatcher.Invoke(UpdateMeasurementGridHeaders);
            }
        }

        private void HandleSessionLoaded(object? sender, EventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                RefreshPlots();
                SelectFirstAvailableTab();
            });
        }

        private void ApplyConfiguration_Click(object sender, RoutedEventArgs e)
        {
            _viewModel?.ApplyLoadedConfiguration();
        }

        private async void ExportAnalysis_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null || !_viewModel.HasDocumentLoaded)
            {
                return;
            }

            try
            {
                string? filePath = await _viewModel.BeginPdfExportAsync();
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return;
                }

                AnalysisPdfReportData reportData = BuildAnalysisPdfReportData();
                await Task.Run(() =>
                {
                    AnalysisPdfReportDocument document = new(reportData);
                    document.GeneratePdf(filePath);
                });
                _viewModel.CompletePdfReportExport(filePath);
            }
            catch (Exception ex)
            {
                _viewModel.FailPdfReportExport(ex);
            }
        }

        private void UpdateExportUiState()
        {
            bool isExporting = _viewModel?.IsExporting == true;
            btn_OpenSession.IsEnabled = !isExporting;
            cb_TestsInstrumentFilter.IsEnabled = !isExporting;
            sp_ExportProgress.Visibility = isExporting ? Visibility.Visible : Visibility.Collapsed;
            txt_ExportProgress.Content = _viewModel?.IsPortugueseBrazil == true ? "Gerando PDF..." : "Generating PDF...";
            Mouse.OverrideCursor = isExporting ? Cursors.Wait : null;
        }

        private AnalysisPdfReportData BuildAnalysisPdfReportData()
        {
            if (_viewModel is null)
            {
                throw new InvalidOperationException("A análise não está disponível para exportação.");
            }

            bool isPtBr = _viewModel.IsPortugueseBrazil;

            return new AnalysisPdfReportData(
                ReportTitle: isPtBr ? "Relatório de análise" : "Analysis report",
                ReportSubtitle: _viewModel.LoadedSessionName,
                FooterText: "DMM-Line",
                LogoBytes: LoadReportLogoBytes(),
                SummaryTitle: isPtBr ? "Resumo do ensaio" : "Run summary",
                SummaryMetrics:
                [
                    new AnalysisPdfReportMetric(_viewModel.LoadedSessionNameTitle, _viewModel.LoadedSessionName),
                    new AnalysisPdfReportMetric(_viewModel.SummaryTestDateTitle, _viewModel.SummaryTestDateValue),
                    new AnalysisPdfReportMetric(_viewModel.SummaryMaximumTitle, _viewModel.SummaryMaximumValue),
                    new AnalysisPdfReportMetric(_viewModel.SummaryMinimumTitle, _viewModel.SummaryMinimumValue),
                    new AnalysisPdfReportMetric(_viewModel.SummaryAverageTitle, _viewModel.SummaryAverageValue),
                    new AnalysisPdfReportMetric(_viewModel.SummaryStdDevTitle, _viewModel.SummaryStdDevValue),
                    new AnalysisPdfReportMetric(_viewModel.SummaryOutlierTitle, _viewModel.SummaryOutlierValue),
                    new AnalysisPdfReportMetric(_viewModel.SummaryExtraTitle, _viewModel.SummaryExtraValue)
                ],
                TimeSeriesTitle: _viewModel.TimeSeriesTabTitle,
                TimeSeriesFigures:
                [
                    new AnalysisPdfReportFigure(
                        isPtBr ? "Série temporal completa" : "Complete time series",
                        RenderCompleteTimeSeriesPlotBytes(1600, 900),
                        BuildCompleteTimeSeriesMetrics()),
                    new AnalysisPdfReportFigure(
                        isPtBr ? "Série temporal visualizada" : "Displayed time series",
                        RenderCurrentTimeSeriesPlotBytes(1600, 900),
                        BuildDisplayedTimeSeriesMetrics())
                ],
                StatisticsSections: BuildStatisticsSections(),
                DerivedTimeSeriesSection: BuildDerivedTimeSeriesSection(),
                DerivedStatisticsSection: BuildDerivedStatisticsSection(),
                AnalysisTables: BuildAnalysisTables(),
                DescriptionTitle: _viewModel.TestDescriptionTabTitle,
                Description: _viewModel.SessionDescription,
                EmptyDescriptionText: "-");
        }

        private IReadOnlyList<AnalysisPdfReportMetric> BuildCompleteTimeSeriesMetrics()
        {
            if (_viewModel is null)
            {
                return [];
            }

            List<AnalysisPdfReportMetric> metrics =
            [
                new(_viewModel.SummaryMaximumTitle, _viewModel.SummaryMaximumValue),
                new(_viewModel.SummaryMinimumTitle, _viewModel.SummaryMinimumValue),
                new(_viewModel.SummaryAverageTitle, _viewModel.SummaryAverageValue),
                new(_viewModel.SummaryStdDevTitle, _viewModel.SummaryStdDevValue),
                new(_viewModel.SummaryOutlierTitle, _viewModel.SummaryOutlierValue)
            ];

            IReadOnlyList<AnalysisViewModel.PlotSeriesDefinition> series = _viewModel.GetVisiblePlotSeries();
            string channelsLabel = _viewModel.IsPortugueseBrazil ? "Canais exibidos" : "Displayed channels";
            string samplesLabel = _viewModel.IsPortugueseBrazil ? "Séries com amostras" : "Series with samples";
            metrics.Insert(0, new AnalysisPdfReportMetric(channelsLabel, string.Join(" | ", series.Select(item => item.Label))));
            metrics.Insert(1, new AnalysisPdfReportMetric(samplesLabel, series.Count.ToString(CultureInfo.InvariantCulture)));
            return metrics;
        }

        private IReadOnlyList<AnalysisPdfReportMetric> BuildDisplayedTimeSeriesMetrics()
        {
            if (_viewModel is null)
            {
                return [];
            }

            CultureInfo culture = _viewModel.IsPortugueseBrazil
                ? new CultureInfo("pt-BR")
                : CultureInfo.InvariantCulture;
            string cursor1Label = _viewModel.IsPortugueseBrazil ? "Cursor 1" : "Cursor 1";
            string cursor2Label = _viewModel.IsPortugueseBrazil ? "Cursor 2" : "Cursor 2";
            string deltaLabel = _viewModel.IsPortugueseBrazil ? "Delta entre cursores" : "Cursor delta";
            string visibleRangeLabel = _viewModel.IsPortugueseBrazil ? "Faixa visível" : "Visible range";

            if (_cursor1Line is null || _cursor2Line is null)
            {
                return
                [
                    new AnalysisPdfReportMetric(visibleRangeLabel, FormatVisibleAxisRange(culture))
                ];
            }

            List<AnalysisPdfReportMetric> metrics =
            [
                new AnalysisPdfReportMetric(cursor1Label, $"{_cursor1Line.X.ToString("0.000", culture)} s"),
                new AnalysisPdfReportMetric(cursor2Label, $"{_cursor2Line.X.ToString("0.000", culture)} s"),
                new AnalysisPdfReportMetric(deltaLabel, $"{Math.Abs(_cursor2Line.X - _cursor1Line.X).ToString("0.000", culture)} s"),
                new AnalysisPdfReportMetric(visibleRangeLabel, FormatVisibleAxisRange(culture))
            ];

            if (_viewModel.HasSeriesForInstrument(InstrumentKind.HantekHdm3065))
            {
                metrics.Add(new AnalysisPdfReportMetric(
                    _viewModel.GetCursorAverageLabel(InstrumentKind.HantekHdm3065),
                    _viewModel.GetCursorAverageDisplay(InstrumentKind.HantekHdm3065, _cursor1Line.X, _cursor2Line.X)));
            }

            if (_viewModel.HasSeriesForInstrument(InstrumentKind.YokogawaTy720))
            {
                metrics.Add(new AnalysisPdfReportMetric(
                    _viewModel.GetCursorAverageLabel(InstrumentKind.YokogawaTy720),
                    _viewModel.GetCursorAverageDisplay(InstrumentKind.YokogawaTy720, _cursor1Line.X, _cursor2Line.X)));
            }

            if (_viewModel.HasSeriesForInstrument(InstrumentKind.Hp3478A))
            {
                metrics.Add(new AnalysisPdfReportMetric(
                    _viewModel.GetCursorAverageLabel(InstrumentKind.Hp3478A),
                    _viewModel.GetCursorAverageDisplay(InstrumentKind.Hp3478A, _cursor1Line.X, _cursor2Line.X)));
            }

            return metrics;
        }

        private IReadOnlyList<AnalysisPdfReportSection> BuildStatisticsSections()
        {
            if (_viewModel is null)
            {
                return [];
            }

            List<AnalysisPdfReportSection> sections = [];

            if (_viewModel.HasHantekMeasurements)
            {
                sections.Add(new AnalysisPdfReportSection(
                    _viewModel.HantekHistogramTabTitle,
                    RenderPlotBytes(plot_HantekHistogram, 1400, 850),
                    BuildHistogramMetrics(
                        _viewModel.GetHistogram(InstrumentKind.HantekHdm3065),
                        _viewModel.GetHistogramSpecification(InstrumentKind.HantekHdm3065))));
            }

            if (_viewModel.HasTy720Measurements)
            {
                sections.Add(new AnalysisPdfReportSection(
                    _viewModel.Ty720HistogramTabTitle,
                    RenderPlotBytes(plot_Ty720Histogram, 1400, 850),
                    BuildHistogramMetrics(
                        _viewModel.GetHistogram(InstrumentKind.YokogawaTy720),
                        _viewModel.GetHistogramSpecification(InstrumentKind.YokogawaTy720))));
            }

            if (_viewModel.HasHpMeasurements)
            {
                sections.Add(new AnalysisPdfReportSection(
                    _viewModel.HpHistogramTabTitle,
                    RenderPlotBytes(plot_HpHistogram, 1400, 850),
                    BuildHistogramMetrics(
                        _viewModel.GetHistogram(InstrumentKind.Hp3478A),
                        _viewModel.GetHistogramSpecification(InstrumentKind.Hp3478A))));
            }

            return sections;
        }

        private AnalysisPdfReportSection? BuildDerivedTimeSeriesSection()
        {
            if (_viewModel is null || !_viewModel.HasSelectedDerivedQuantity)
            {
                return null;
            }

            AnalysisViewModel.DerivedSeriesDefinition? series = _viewModel.GetDerivedPlotSeries();
            if (series is null)
            {
                return null;
            }

            return new AnalysisPdfReportSection(
                _viewModel.DerivedTimeSeriesTabTitle,
                RenderPlotBytes(plot_DerivedTimeSeries, 1400, 850),
                BuildDerivedSeriesMetrics(series));
        }

        private AnalysisPdfReportSection? BuildDerivedStatisticsSection()
        {
            if (_viewModel is null || !_viewModel.HasSelectedDerivedQuantity || _viewModel.GetDerivedPlotSeries() is null)
            {
                return null;
            }

            return new AnalysisPdfReportSection(
                _viewModel.DerivedStatisticsTabTitle,
                RenderPlotBytes(plot_DerivedHistogram, 1400, 850),
                BuildHistogramMetrics(
                    _viewModel.GetDerivedHistogram(),
                    specification: null));
        }

        private IReadOnlyList<AnalysisPdfReportTable> BuildAnalysisTables()
        {
            if (_viewModel is null)
            {
                return [];
            }

            List<AnalysisPdfReportTable> tables = [];

            if (_viewModel.JointMetrics.Count > 0)
            {
                tables.Add(new AnalysisPdfReportTable(
                    _viewModel.JointGridTitle,
                    _viewModel.JointMetrics
                        .Select(row => new AnalysisPdfReportMetric(row.Label, row.Value))
                        .ToArray()));
            }

            return tables;
        }

        private IReadOnlyList<AnalysisPdfReportMetric> BuildDerivedSeriesMetrics(AnalysisViewModel.DerivedSeriesDefinition series)
        {
            if (_viewModel is null)
            {
                return [];
            }

            CultureInfo culture = _viewModel.IsPortugueseBrazil
                ? new CultureInfo("pt-BR")
                : CultureInfo.InvariantCulture;
            string samplesLabel = _viewModel.IsPortugueseBrazil ? "Amostras" : "Samples";
            string minimumLabel = _viewModel.IsPortugueseBrazil ? "Mínimo" : "Minimum";
            string maximumLabel = _viewModel.IsPortugueseBrazil ? "Máximo" : "Maximum";

            return
            [
                new AnalysisPdfReportMetric(_viewModel.SummaryExtraTitle, series.Label),
                new AnalysisPdfReportMetric(samplesLabel, series.Ys.Length.ToString(culture)),
                new AnalysisPdfReportMetric(minimumLabel, FormatValueWithUnit(series.Ys.Min(), series.Unit, culture)),
                new AnalysisPdfReportMetric(maximumLabel, FormatValueWithUnit(series.Ys.Max(), series.Unit, culture))
            ];
        }

        private IReadOnlyList<AnalysisPdfReportMetric> BuildHistogramMetrics(
            AnalysisViewModel.HistogramDefinition histogram,
            AnalysisViewModel.HistogramSpecificationDefinition? specification)
        {
            if (_viewModel is null || histogram.Values.Length == 0)
            {
                return [];
            }

            HistogramStatisticsSnapshot snapshot = HistogramStatisticsSnapshot.Create(histogram.Values);
            CultureInfo culture = _viewModel.IsPortugueseBrazil
                ? new CultureInfo("pt-BR")
                : CultureInfo.InvariantCulture;

            string meanLabel = _viewModel.IsPortugueseBrazil ? "Média" : "Mean";
            string medianLabel = _viewModel.IsPortugueseBrazil ? "Mediana" : "Median";

            List<AnalysisPdfReportMetric> metrics =
            [
                new(meanLabel, FormatValueWithUnit(snapshot.Mean, histogram.Unit, culture)),
                new(medianLabel, FormatValueWithUnit(snapshot.Median, histogram.Unit, culture)),
                new("-1s, +1s", $"{FormatValueWithUnit(snapshot.MinusSigma1, histogram.Unit, culture)} | {FormatValueWithUnit(snapshot.PlusSigma1, histogram.Unit, culture)}"),
                new("-2s, +2s", $"{FormatValueWithUnit(snapshot.MinusSigma2, histogram.Unit, culture)} | {FormatValueWithUnit(snapshot.PlusSigma2, histogram.Unit, culture)}")
            ];

            if (specification is not null)
            {
                metrics.Add(new AnalysisPdfReportMetric("LSL", FormatValueWithUnit(specification.LowerSpecLimit, histogram.Unit, culture)));
                metrics.Add(new AnalysisPdfReportMetric("USL", FormatValueWithUnit(specification.UpperSpecLimit, histogram.Unit, culture)));
            }

            return metrics;
        }

        private string FormatVisibleAxisRange(CultureInfo culture)
        {
            var limits = plot_TimeSeries.Plot.Axes.GetLimits();
            return $"{limits.Left.ToString("0.000", culture)} s - {limits.Right.ToString("0.000", culture)} s";
        }

        private static string FormatValueWithUnit(double value, string unit, CultureInfo culture)
        {
            string number = value.ToString("0.###", culture);
            return string.IsNullOrWhiteSpace(unit) ? number : $"{number} {unit}";
        }

        private static byte[] RenderPlotBytes(ScottPlot.WPF.WpfPlot plot, int width, int height)
        {
            string tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");

            try
            {
                plot.Plot.SavePng(tempFilePath, width, height);
                return File.ReadAllBytes(tempFilePath);
            }
            finally
            {
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }
            }
        }

        private byte[] RenderCompleteTimeSeriesPlotBytes(int width, int height)
        {
            if (_viewModel is null)
            {
                return [];
            }

            ScottPlot.Plot plot = new();
            ApplyStandalonePlotSurface(plot, _viewModel.PlotCardTitle, isHistogramPlot: false, useTimeSeriesAxisPadding: true);
            IReadOnlyList<AnalysisViewModel.PlotSeriesDefinition> seriesList = _viewModel.GetVisiblePlotSeries();
            Color[] palette =
            [
                ScottPlot.Colors.DodgerBlue,
                ScottPlot.Colors.OrangeRed,
                ScottPlot.Colors.ForestGreen
            ];

            bool hasHantekSeries = seriesList.Any(series => series.Kind == InstrumentKind.HantekHdm3065);
            bool hasTy720Series = seriesList.Any(series => series.Kind == InstrumentKind.YokogawaTy720);
            bool hasHpSeries = seriesList.Any(series => series.Kind == InstrumentKind.Hp3478A);
            var leftAxis = plot.Axes.Left;
            IYAxis? ty720Axis = hasHantekSeries && hasTy720Series
                ? plot.Axes.AddLeftAxis()
                : null;
            IYAxis? rightAxis = hasHantekSeries && hasHpSeries
                ? plot.Axes.Right
                : null;

            if (ty720Axis is not null)
            {
                plot.Layout.Fixed(new PixelPadding(132, 86, 40, 40));
            }

            for (int index = 0; index < seriesList.Count; index++)
            {
                AnalysisViewModel.PlotSeriesDefinition series = seriesList[index];
                var scatter = plot.Add.Scatter(series.Xs, series.Ys, color: palette[index % palette.Length]);
                scatter.LegendText = series.Label;
                scatter.LineWidth = 2.8f;
                scatter.MarkerSize = 3;
                scatter.Axes.XAxis = plot.Axes.Bottom;
                scatter.Axes.YAxis = series.Kind switch
                {
                    InstrumentKind.Hp3478A when rightAxis is not null => rightAxis,
                    InstrumentKind.YokogawaTy720 when ty720Axis is not null => ty720Axis,
                    _ => leftAxis
                };
            }

            plot.Title(_viewModel.PlotCardTitle);
            plot.XLabel(_viewModel.MeasurementsColumnTimestamp);

            if (seriesList.Count > 0)
            {
                ConfigureStandaloneAxis(plot, leftAxis, BuildAxisLabel(seriesList, hasHantekSeries ? InstrumentKind.HantekHdm3065 : InstrumentKind.YokogawaTy720),
                    hasHantekSeries ? ScottPlot.Colors.DodgerBlue : ScottPlot.Colors.ForestGreen,
                    hasHantekSeries || hasTy720Series || !hasHpSeries);

                if (ty720Axis is not null)
                {
                    ConfigureStandaloneAxis(
                        plot,
                        ty720Axis,
                        BuildAxisLabel(seriesList, InstrumentKind.YokogawaTy720),
                        ScottPlot.Colors.ForestGreen,
                        true);
                }

                if (rightAxis is not null)
                {
                    ConfigureStandaloneAxis(
                        plot,
                        rightAxis,
                        BuildAxisLabel(seriesList, InstrumentKind.Hp3478A),
                        ScottPlot.Colors.OrangeRed,
                        true);
                }

                plot.ShowLegend();
                plot.Axes.AutoScaleX(plot.Axes.Bottom);

                if (hasHantekSeries || hasTy720Series || !hasHpSeries)
                {
                    plot.Axes.AutoScaleY(leftAxis);
                }

                if (ty720Axis is not null)
                {
                    plot.Axes.AutoScaleY(ty720Axis);
                }

                if (rightAxis is not null)
                {
                    plot.Axes.AutoScaleY(rightAxis);
                }

                ConfigureStandaloneTimeSeriesXAxis(plot, seriesList);
            }
            else
            {
                var text = plot.Add.Text(_viewModel.PlotEmptyMessage, 0.5, 0.5);
                text.Alignment = Alignment.MiddleCenter;
                text.LabelFontSize = 16;
                text.LabelFontColor = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark
                    ? ScottPlot.Color.FromHex("#FFFFFF")
                    : ScottPlot.Color.FromHex("#111827");
                plot.Axes.SetLimits(0, 1, 0, 1);
            }

            string tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
            try
            {
                plot.SavePng(tempFilePath, width, height);
                return File.ReadAllBytes(tempFilePath);
            }
            finally
            {
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                }
            }
        }

        private void ConfigureStandaloneTimeSeriesXAxis(ScottPlot.Plot plot, IReadOnlyList<AnalysisViewModel.PlotSeriesDefinition> seriesList)
        {
            if (_viewModel is null || seriesList.Count == 0)
            {
                return;
            }

            DateTime? startTimestamp = _viewModel.GetTimeSeriesStartTimestamp();
            if (!startTimestamp.HasValue)
            {
                return;
            }

            double visibleMin = Math.Max(0d, Math.Floor(seriesList.Min(series => series.Xs.Min())));
            double visibleMax = Math.Ceiling(seriesList.Max(series => series.Xs.Max()));
            double span = Math.Max(visibleMax - visibleMin, 1d);
            int stepSeconds = GetTimeAxisStepSeconds(span);

            List<double> positions = [];
            List<string> labels = [];

            if (visibleMin <= 0d && visibleMax >= 0d)
            {
                positions.Add(0d);
                labels.Add($"{startTimestamp.Value:dd/MM/yyyy}\n{startTimestamp.Value:HH:mm:ss}");
            }

            double firstTick = Math.Ceiling(visibleMin / stepSeconds) * stepSeconds;
            for (double second = firstTick; second <= visibleMax; second += stepSeconds)
            {
                if (Math.Abs(second) < 0.000001d)
                {
                    continue;
                }

                positions.Add(second);
                labels.Add(FormatTimeAxisTickLabel(startTimestamp.Value, second));
            }

            plot.Axes.Bottom.SetTicks([.. positions], [.. labels]);
        }

        private byte[] RenderCurrentTimeSeriesPlotBytes(int width, int height)
        {
            if (border_TimeSeriesVisualCaptureHost.ActualWidth > 0 &&
                border_TimeSeriesVisualCaptureHost.ActualHeight > 0)
            {
                UpdateCursorOverlay();
                plot_TimeSeries.UpdateLayout();
                canvas_TimeSeriesCursorOverlay.UpdateLayout();
                grid_TimeSeriesVisualHost.UpdateLayout();
                border_TimeSeriesVisualCaptureHost.UpdateLayout();
                return RenderFrameworkElementBytes(border_TimeSeriesVisualCaptureHost);
            }

            return RenderPlotBytes(plot_TimeSeries, width, height);
        }

        private static byte[] RenderFrameworkElementBytes(FrameworkElement element)
        {
            DpiScale dpi = MediaVisualTreeHelper.GetDpi(element);
            double logicalWidth = Math.Max(1d, element.ActualWidth);
            double logicalHeight = Math.Max(1d, element.ActualHeight);
            int pixelWidth = Math.Max(1, (int)Math.Ceiling(logicalWidth * dpi.DpiScaleX));
            int pixelHeight = Math.Max(1, (int)Math.Ceiling(logicalHeight * dpi.DpiScaleY));

            MediaRenderTargetBitmap bitmap = new(pixelWidth, pixelHeight, 96d * dpi.DpiScaleX, 96d * dpi.DpiScaleY, MediaPixelFormats.Pbgra32);
            bitmap.Render(element);

            MediaPngBitmapEncoder encoder = new();
            encoder.Frames.Add(MediaBitmapFrame.Create(bitmap));

            using MemoryStream stream = new();
            encoder.Save(stream);
            return stream.ToArray();
        }

        private static void ConfigureStandaloneAxis(
            ScottPlot.Plot plot,
            IAxis axis,
            string label,
            ScottPlot.Color axisColor,
            bool isVisible)
        {
            if (axis is ScottPlot.AxisPanels.AxisBase axisBase)
            {
                axisBase.IsVisible = isVisible;
                axisBase.MinimumSize = isVisible
                    ? ReferenceEquals(axis, plot.Axes.Left)
                        ? label.Contains("|", StringComparison.Ordinal) ? 108 : 72
                        : 86
                    : 0;
                axisBase.ClipLabel = false;
            }

            axis.Label.Text = label;
            axis.Label.FontName = PlotSymbolFontName;
            axis.Label.SetBestFont();
            plot.Axes.Color(axis, axisColor);
        }

        private void ApplyStandalonePlotSurface(
            ScottPlot.Plot plot,
            string title,
            bool isHistogramPlot,
            bool useTimeSeriesAxisPadding = false)
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var figureColor = isDark ? Color.FromHex("#1B2230") : Colors.White;
            var dataColor = isDark ? Color.FromHex("#151B26") : Color.FromHex("#F8FAFD");
            var gridColor = isDark ? Color.FromHex("#344051") : Color.FromHex("#D6E0EA");
            var textColor = isDark ? Color.FromHex("#E8ECF4") : Color.FromHex("#1A237E");

            plot.Title(title);
            plot.Layout.Fixed(isHistogramPlot
                ? new PixelPadding(54, 86, 54, 40)
                : new PixelPadding(useTimeSeriesAxisPadding ? 72 : 54, 86, 40, 40));
            plot.Axes.Margins(left: 0.04, right: 0.02, bottom: 0.04, top: 0.06);
            plot.Axes.ContinuouslyAutoscale = false;
            plot.FigureBackground.Color = figureColor;
            plot.DataBackground.Color = dataColor;
            plot.Grid.MajorLineColor = gridColor;
            plot.Axes.Color(textColor);
            plot.Axes.Bottom.Label.FontName = PlotSymbolFontName;
            plot.Axes.Left.Label.FontName = PlotSymbolFontName;
            plot.Axes.Right.Label.FontName = PlotSymbolFontName;
            plot.Axes.Bottom.Label.SetBestFont();
            plot.Axes.Left.Label.SetBestFont();
            plot.Axes.Right.Label.SetBestFont();
        }

        private static byte[] LoadReportLogoBytes()
        {
            Uri resourceUri = new("pack://application:,,,/Assets/Images/Logo_DaVinci_Completo.png", UriKind.Absolute);
            StreamResourceInfo? resource = Application.GetResourceStream(resourceUri);
            if (resource?.Stream is null)
            {
                throw new FileNotFoundException("Não foi possível localizar o logo do relatório.");
            }

            using MemoryStream buffer = new();
            resource.Stream.CopyTo(buffer);
            return buffer.ToArray();
        }

        private void RefreshPlots()
        {
            UpdateAnalysisTabsVisibility();
            RefreshAnalysisTabHeaderLayout();
            UpdateMeasurementGridHeaders();
            ApplyMeasurementGridStyling();
            ConfigureTimeSeriesPlot();
            ConfigureDerivedTimeSeriesPlot();
            ConfigureDerivedStatisticsPlot();
            ConfigureHistogramPlot(plot_HantekHistogram, InstrumentKind.HantekHdm3065, _viewModel?.HantekHistogramTabTitle ?? "HDM3065 histogram");
            ConfigureHistogramPlot(plot_Ty720Histogram, InstrumentKind.YokogawaTy720, _viewModel?.Ty720HistogramTabTitle ?? "TY720 histogram");
            ConfigureHistogramPlot(plot_HpHistogram, InstrumentKind.Hp3478A, _viewModel?.HpHistogramTabTitle ?? "HP 3478A histogram");
        }

        private void RefreshCursorAnalysis_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null || _cursor1Line is null || _cursor2Line is null)
            {
                return;
            }

            _viewModel.ApplyCursorWindow(_cursor1Line.X, _cursor2Line.X);
            ConfigureDerivedTimeSeriesPlot();
            ConfigureDerivedStatisticsPlot();
            ConfigureHistogramPlot(plot_HantekHistogram, InstrumentKind.HantekHdm3065, _viewModel.HantekHistogramTabTitle);
            ConfigureHistogramPlot(plot_Ty720Histogram, InstrumentKind.YokogawaTy720, _viewModel.Ty720HistogramTabTitle);
            ConfigureHistogramPlot(plot_HpHistogram, InstrumentKind.Hp3478A, _viewModel.HpHistogramTabTitle);
        }

        private void CalculateMeasurementSelection_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null)
            {
                return;
            }

            _viewModel.CalculateSelectedMeasurements(
                dg_HantekMeasurements.SelectedItems.OfType<AnalysisViewModel.MeasurementGridRow>(),
                dg_Ty720Measurements.SelectedItems.OfType<AnalysisViewModel.MeasurementGridRow>(),
                dg_HpMeasurements.SelectedItems.OfType<AnalysisViewModel.MeasurementGridRow>());
        }

        private void HistogramLineToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null)
            {
                return;
            }

            ConfigureDerivedStatisticsPlot();
            ConfigureHistogramPlot(plot_HantekHistogram, InstrumentKind.HantekHdm3065, _viewModel.HantekHistogramTabTitle);
            ConfigureHistogramPlot(plot_Ty720Histogram, InstrumentKind.YokogawaTy720, _viewModel.Ty720HistogramTabTitle);
            ConfigureHistogramPlot(plot_HpHistogram, InstrumentKind.Hp3478A, _viewModel.HpHistogramTabTitle);
        }

        private void UpdateMeasurementGridHeaders()
        {
            if (_viewModel is null)
            {
                return;
            }

            ApplyMeasurementHeaders(dg_HantekMeasurements);
            ApplyMeasurementHeaders(dg_Ty720Measurements);
            ApplyMeasurementHeaders(dg_HpMeasurements);
        }

        private void ApplyMeasurementHeaders(DataGrid grid)
        {
            if (grid.Columns.Count < 5)
            {
                return;
            }

            grid.Columns[0].Header = _viewModel?.MeasurementsColumnElapsed;
            grid.Columns[1].Header = _viewModel?.MeasurementsColumnMeasurement;
            grid.Columns[2].Header = _viewModel?.MeasurementsColumnUnit;
            grid.Columns[3].Header = _viewModel?.MeasurementsColumnTimestamp;
            grid.Columns[4].Header = _viewModel?.MeasurementsColumnRaw;
        }

        private void UpdateAnalysisTabsVisibility()
        {
            bool hasHantek = _viewModel?.HasHantekMeasurements == true;
            bool hasTy720 = _viewModel?.HasTy720Measurements == true;
            bool hasHp = _viewModel?.HasHpMeasurements == true;
            bool hasDerived = _viewModel?.HasSelectedDerivedQuantity == true;

            tab_DerivedTimeSeries.Visibility = hasDerived ? Visibility.Visible : Visibility.Collapsed;
            tab_DerivedStatistics.Visibility = hasDerived ? Visibility.Visible : Visibility.Collapsed;
            tab_HantekHistogram.Visibility = hasHantek ? Visibility.Visible : Visibility.Collapsed;
            tab_HantekMeasurements.Visibility = hasHantek ? Visibility.Visible : Visibility.Collapsed;
            tab_Ty720Histogram.Visibility = hasTy720 ? Visibility.Visible : Visibility.Collapsed;
            tab_Ty720Measurements.Visibility = hasTy720 ? Visibility.Visible : Visibility.Collapsed;
            tab_HpHistogram.Visibility = hasHp ? Visibility.Visible : Visibility.Collapsed;
            tab_HpMeasurements.Visibility = hasHp ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RefreshAnalysisTabHeaderLayout()
        {
            Dispatcher.BeginInvoke(() =>
            {
                tab_AnalysisPlots.InvalidateMeasure();
                tab_AnalysisPlots.InvalidateArrange();
                tab_AnalysisPlots.UpdateLayout();

                foreach (TabItem item in tab_AnalysisPlots.Items.OfType<TabItem>())
                {
                    item.InvalidateMeasure();
                    item.InvalidateArrange();
                    item.InvalidateVisual();
                }
            }, System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void ConfigureDerivedTimeSeriesPlot()
        {
            plot_DerivedTimeSeries.Plot.Clear();
            ConfigurePlotSurface(plot_DerivedTimeSeries, _viewModel?.DerivedTimeSeriesTabTitle ?? "Derived time series");

            if (_viewModel is null)
            {
                plot_DerivedTimeSeries.Refresh();
                return;
            }

            AnalysisViewModel.DerivedSeriesDefinition? series = _viewModel.GetDerivedPlotSeries();
            if (series is null || series.Xs.Length == 0)
            {
                AddEmptyState(plot_DerivedTimeSeries, _viewModel.PlotEmptyMessage);
                plot_DerivedTimeSeries.Refresh();
                return;
            }

            var scatter = plot_DerivedTimeSeries.Plot.Add.Scatter(series.Xs, series.Ys, ScottPlot.Color.FromHex("#7E57C2"));
            scatter.LegendText = series.Label;
            scatter.LineWidth = 2.8f;
            scatter.MarkerSize = 3;
            plot_DerivedTimeSeries.Plot.XLabel(_viewModel.MeasurementsColumnElapsed);
            plot_DerivedTimeSeries.Plot.YLabel(series.Unit);
            plot_DerivedTimeSeries.Plot.ShowLegend();
            plot_DerivedTimeSeries.Plot.Axes.AutoScale();
            plot_DerivedTimeSeries.Refresh();
        }

        private void ConfigureDerivedStatisticsPlot()
        {
            plot_DerivedHistogram.Plot.Clear();
            ConfigurePlotSurface(plot_DerivedHistogram, _viewModel?.DerivedStatisticsTabTitle ?? "Derived statistics");

            if (_viewModel is null)
            {
                ResetDerivedHistogramSummary();
                plot_DerivedHistogram.Refresh();
                return;
            }

            AnalysisViewModel.HistogramDefinition histogram = _viewModel.GetDerivedHistogram();
            if (histogram.Values.Length == 0)
            {
                ResetDerivedHistogramSummary();
                AddEmptyState(plot_DerivedHistogram, _viewModel.PlotEmptyMessage);
                plot_DerivedHistogram.Refresh();
                return;
            }

            int binCount = Math.Clamp((int)Math.Sqrt(histogram.Values.Length), 8, 24);
            double minimum = histogram.Values.Min();
            double maximum = histogram.Values.Max();

            if (maximum <= minimum)
            {
                minimum -= 0.5d;
                maximum += 0.5d;
            }

            var statsHistogram = ScottPlot.Statistics.Histogram.WithBinCount(binCount, minimum, maximum);
            statsHistogram.AddRange(histogram.Values);

            var histogramBars = plot_DerivedHistogram.Plot.Add.Histogram(statsHistogram, ScottPlot.Color.FromHex("#7E57C2"), false);
            histogramBars.BarWidthFraction = 0.9;
            AppendHistogramBarCounts(plot_DerivedHistogram, histogram.Values, minimum, maximum, binCount);
            AppendHistogramTrendCurve(plot_DerivedHistogram, histogram.Values, minimum, maximum, binCount, InstrumentKind.HantekHdm3065);

            HistogramStatisticsSummary summary = AppendDerivedHistogramStatistics(plot_DerivedHistogram, histogram.Values);
            UpdateDerivedHistogramSummary(summary, histogram.Unit);
            plot_DerivedHistogram.Plot.XLabel(histogram.Unit);
            plot_DerivedHistogram.Plot.YLabel("Contagem");
            plot_DerivedHistogram.Plot.Axes.AutoScale();
            plot_DerivedHistogram.Refresh();
        }

        private void ConfigureTimeSeriesPlot()
        {
            if (_timeSeriesTy720Axis is not null)
            {
                plot_TimeSeries.Plot.Axes.Remove(_timeSeriesTy720Axis);
                _timeSeriesTy720Axis = null;
            }

            plot_TimeSeries.Plot.Clear();
            ConfigurePlotSurface(plot_TimeSeries, _viewModel?.PlotCardTitle ?? "Time series");
            plot_TimeSeries.Plot.Axes.Bottom.MinimumSize = 64;
            ResetCursorReferences();

            if (_viewModel is null)
            {
                plot_TimeSeries.Refresh();
                UpdateCursorInfo();
                return;
            }

            Color[] palette =
            [
                ScottPlot.Colors.DodgerBlue,
                ScottPlot.Colors.OrangeRed,
                ScottPlot.Colors.ForestGreen
            ];

            IReadOnlyList<AnalysisViewModel.PlotSeriesDefinition> seriesList = _viewModel.GetVisiblePlotSeries();
            bool hasHantekSeries = seriesList.Any(series => series.Kind == InstrumentKind.HantekHdm3065);
            bool hasTy720Series = seriesList.Any(series => series.Kind == InstrumentKind.YokogawaTy720);
            bool hasHpSeries = seriesList.Any(series => series.Kind == InstrumentKind.Hp3478A);
            bool hasLeftAxisSeries = hasHantekSeries || hasTy720Series;
            var leftAxis = plot_TimeSeries.Plot.Axes.Left;
            IYAxis? ty720Axis = hasHantekSeries && hasTy720Series
                ? plot_TimeSeries.Plot.Axes.AddLeftAxis()
                : null;
            _timeSeriesTy720Axis = ty720Axis;
            IYAxis? rightAxis = hasHpSeries && hasLeftAxisSeries
                ? plot_TimeSeries.Plot.Axes.Right
                : null;

            if (ty720Axis is not null)
            {
                plot_TimeSeries.Plot.Layout.Fixed(new PixelPadding(132, 86, 40, 40));
            }

            for (int index = 0; index < seriesList.Count; index++)
            {
                AnalysisViewModel.PlotSeriesDefinition series = seriesList[index];
                var scatter = plot_TimeSeries.Plot.Add.Scatter(series.Xs, series.Ys, color: palette[index % palette.Length]);
                scatter.LegendText = series.Label;
                scatter.LineWidth = 2.8f;
                scatter.MarkerSize = 3;
                scatter.Axes.XAxis = plot_TimeSeries.Plot.Axes.Bottom;
                scatter.Axes.YAxis = series.Kind switch
                {
                    InstrumentKind.Hp3478A when rightAxis is not null => rightAxis,
                    InstrumentKind.YokogawaTy720 when ty720Axis is not null => ty720Axis,
                    _ => leftAxis
                };
            }

            plot_TimeSeries.Plot.XLabel(_viewModel?.MeasurementsColumnTimestamp ?? "Date and time");
            ConfigureAxisAppearance(
                plot_TimeSeries,
                leftAxis,
                BuildAxisLabel(seriesList, hasHantekSeries ? InstrumentKind.HantekHdm3065 : InstrumentKind.YokogawaTy720),
                hasHantekSeries ? ScottPlot.Colors.DodgerBlue : ScottPlot.Colors.ForestGreen,
                hasLeftAxisSeries || !hasHpSeries);

            if (ty720Axis is not null)
            {
                ConfigureAxisAppearance(
                    plot_TimeSeries,
                    ty720Axis,
                    BuildAxisLabel(seriesList, InstrumentKind.YokogawaTy720),
                    ScottPlot.Colors.ForestGreen,
                    true);
            }

            if (rightAxis is not null)
            {
                ConfigureAxisAppearance(
                    plot_TimeSeries,
                    rightAxis,
                    BuildAxisLabel(seriesList, InstrumentKind.Hp3478A),
                    ScottPlot.Colors.OrangeRed,
                    true);
            }

            if (seriesList.Count > 0)
            {
                plot_TimeSeries.Plot.ShowLegend();
                plot_TimeSeries.Plot.Axes.AutoScaleX(plot_TimeSeries.Plot.Axes.Bottom);
                if (hasLeftAxisSeries || !hasHpSeries)
                {
                    plot_TimeSeries.Plot.Axes.AutoScaleY(leftAxis);
                }

                if (ty720Axis is not null)
                {
                    plot_TimeSeries.Plot.Axes.AutoScaleY(ty720Axis);
                }

                if (rightAxis is not null)
                {
                    plot_TimeSeries.Plot.Axes.AutoScaleY(rightAxis);
                }
                UpdateTimeSeriesBounds(seriesList);
                ConfigureTimeSeriesXAxis();
                EnsureCursors();
                ApplyCursorVisuals();
            }
            else
            {
                AddEmptyState(plot_TimeSeries, _viewModel?.PlotEmptyMessage ?? "Open a .dmm file to display the time series.");
            }

            plot_TimeSeries.Refresh();
            UpdateCursorOverlay();
            UpdateCursorInfo();
        }

        private void ConfigureHistogramPlot(ScottPlot.WPF.WpfPlot plot, InstrumentKind kind, string title)
        {
            plot.Plot.Clear();
            ConfigurePlotSurface(plot, title);

            if (_viewModel is null)
            {
                ResetHistogramSummary(kind);
                plot.Refresh();
                return;
            }

            AnalysisViewModel.HistogramDefinition histogram = _viewModel.GetHistogram(kind);
            double[] sanitizedValues = histogram.Values
                .Where(value => !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) < 1e30d)
                .ToArray();

            if (sanitizedValues.Length > 0)
            {
                Color color = kind == InstrumentKind.HantekHdm3065
                    ? ScottPlot.Colors.DodgerBlue
                    : kind == InstrumentKind.YokogawaTy720
                        ? ScottPlot.Colors.ForestGreen
                    : ScottPlot.Colors.OrangeRed;

                int binCount = Math.Clamp((int)Math.Sqrt(sanitizedValues.Length), 8, 24);
                double minimum = sanitizedValues.Min();
                double maximum = sanitizedValues.Max();

                if (maximum <= minimum)
                {
                    minimum -= 0.5d;
                    maximum += 0.5d;
                }

                if (maximum <= minimum || double.IsNaN(minimum) || double.IsNaN(maximum) || double.IsInfinity(minimum) || double.IsInfinity(maximum))
                {
                    ResetHistogramSummary(kind);
                    AddEmptyState(plot, _viewModel.PlotEmptyMessage);
                    plot.Refresh();
                    return;
                }

                var statsHistogram = ScottPlot.Statistics.Histogram.WithBinCount(
                    binCount,
                    minimum,
                    maximum);

                statsHistogram.AddRange(sanitizedValues);

                var histogramBars = plot.Plot.Add.Histogram(statsHistogram, color, false);
                histogramBars.BarWidthFraction = 0.9;

                AppendHistogramBarCounts(plot, sanitizedValues, minimum, maximum, binCount);
                AppendHistogramTrendCurve(plot, sanitizedValues, minimum, maximum, binCount, kind);
                HistogramStatisticsSummary summary = AppendHistogramStatistics(plot, sanitizedValues, kind);
                UpdateHistogramSummary(kind, summary, histogram.Unit);
                plot.Plot.XLabel(histogram.Unit);
                plot.Plot.YLabel("Contagem");
                plot.Plot.Axes.AutoScale();
            }
            else
            {
                ResetHistogramSummary(kind);
                AddEmptyState(plot, _viewModel.PlotEmptyMessage);
            }

            plot.Refresh();
        }

        private static void AppendHistogramTrendCurve(
            ScottPlot.WPF.WpfPlot plot,
            IReadOnlyList<double> values,
            double minimum,
            double maximum,
            int binCount,
            InstrumentKind kind)
        {
            if (values.Count < 2)
            {
                return;
            }

            double mean = values.Average();
            double variance = values
                .Select(value => Math.Pow(value - mean, 2d))
                .Sum() / (values.Count - 1);
            double standardDeviation = Math.Sqrt(variance);

            if (standardDeviation <= 0.0001d)
            {
                return;
            }

            double bandwidth = 1.06d * standardDeviation * Math.Pow(values.Count, -0.2d) * HistogramKdeBandwidthFactor;
            if (bandwidth <= 0.0001d)
            {
                return;
            }

            double binWidth = (maximum - minimum) / Math.Max(1, binCount);
            const int pointCount = 120;
            double[] xs = new double[pointCount + 1];
            double[] ys = new double[pointCount + 1];

            for (int pointIndex = 0; pointIndex <= pointCount; pointIndex++)
            {
                double x = minimum + ((maximum - minimum) * pointIndex / pointCount);
                double kernelSum = 0d;

                foreach (double value in values)
                {
                    double z = (x - value) / bandwidth;
                    kernelSum += Math.Exp(-0.5d * z * z);
                }

                double density = kernelSum / (values.Count * bandwidth * Math.Sqrt(2d * Math.PI));
                double scaledY = density * values.Count * binWidth;

                xs[pointIndex] = x;
                ys[pointIndex] = scaledY;
            }

            Color trendColor = kind == InstrumentKind.HantekHdm3065
                ? ScottPlot.Color.FromHex("#FF8F00")
                : kind == InstrumentKind.YokogawaTy720
                    ? ScottPlot.Color.FromHex("#2E7D32")
                : ScottPlot.Color.FromHex("#C62828");

            var scatter = plot.Plot.Add.Scatter(xs, ys, color: trendColor);
            scatter.LineWidth = 2.5f;
            scatter.MarkerSize = 0;
            scatter.LegendText = "Tendência";
            plot.Plot.ShowLegend();
        }

        private HistogramStatisticsSummary AppendHistogramStatistics(
            ScottPlot.WPF.WpfPlot plot,
            IReadOnlyList<double> values,
            InstrumentKind kind)
        {
            return AppendHistogramStatistics(
                plot,
                values,
                lineKind => ShouldShowHistogramLine(kind, lineKind),
                _viewModel?.GetHistogramSpecification(kind));
        }

        private HistogramStatisticsSummary AppendDerivedHistogramStatistics(
            ScottPlot.WPF.WpfPlot plot,
            IReadOnlyList<double> values)
        {
            return AppendHistogramStatistics(
                plot,
                values,
                ShouldShowDerivedHistogramLine,
                specification: null);
        }

        private static HistogramStatisticsSummary AppendHistogramStatistics(
            ScottPlot.WPF.WpfPlot plot,
            IReadOnlyList<double> values,
            Func<HistogramLineKind, bool> shouldShowLine,
            AnalysisViewModel.HistogramSpecificationDefinition? specification)
        {
            HistogramStatisticsSummary summary = BuildBasicHistogramStatistics(values);
            if (summary == HistogramStatisticsSummary.Empty)
            {
                return summary;
            }

            if (shouldShowLine(HistogramLineKind.Mean))
            {
                AddHistogramVerticalLine(plot, summary.Mean, ScottPlot.Color.FromHex("#2E7D32"), 2f, "Média");
            }

            if (shouldShowLine(HistogramLineKind.Median))
            {
                AddHistogramVerticalLine(plot, summary.Median, ScottPlot.Color.FromHex("#6A1B9A"), 2f, "Mediana");
            }

            if (summary.MinusSigma1.HasValue && summary.PlusSigma1.HasValue && shouldShowLine(HistogramLineKind.Sigma1))
            {
                AddHistogramVerticalLine(plot, summary.MinusSigma1.Value, ScottPlot.Color.FromHex("#00838F"), 1.5f, "-1s");
                AddHistogramVerticalLine(plot, summary.PlusSigma1.Value, ScottPlot.Color.FromHex("#00838F"), 1.5f, "+1s");
            }

            if (summary.MinusSigma2.HasValue && summary.PlusSigma2.HasValue && shouldShowLine(HistogramLineKind.Sigma2))
            {
                AddHistogramVerticalLine(plot, summary.MinusSigma2.Value, ScottPlot.Color.FromHex("#EF6C00"), 1.5f, "-2s");
                AddHistogramVerticalLine(plot, summary.PlusSigma2.Value, ScottPlot.Color.FromHex("#EF6C00"), 1.5f, "+2s");
            }

            if (specification is not null)
            {
                if (shouldShowLine(HistogramLineKind.Lsl))
                {
                    AddHistogramVerticalLine(plot, specification.LowerSpecLimit, ScottPlot.Color.FromHex("#C62828"), 2f, "LSL");
                }

                if (shouldShowLine(HistogramLineKind.Usl))
                {
                    AddHistogramVerticalLine(plot, specification.UpperSpecLimit, ScottPlot.Color.FromHex("#C62828"), 2f, "USL");
                }
            }

            plot.Plot.ShowLegend();
            return summary with
            {
                LowerSpecLimit = specification?.LowerSpecLimit,
                UpperSpecLimit = specification?.UpperSpecLimit
            };
        }

        private static void AppendHistogramBarCounts(
            ScottPlot.WPF.WpfPlot plot,
            IReadOnlyList<double> values,
            double minimum,
            double maximum,
            int binCount)
        {
            if (values.Count == 0 || binCount <= 0)
            {
                return;
            }

            int[] counts = new int[binCount];
            double binWidth = (maximum - minimum) / binCount;
            if (binWidth <= 0d)
            {
                return;
            }

            foreach (double value in values)
            {
                int index = value >= maximum
                    ? binCount - 1
                    : Math.Clamp((int)((value - minimum) / binWidth), 0, binCount - 1);
                counts[index]++;
            }

            int maxCount = counts.Max();
            double labelOffset = Math.Max(0.35d, maxCount * 0.03d);
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            Color labelColor = isDark ? ScottPlot.Color.FromHex("#E8ECF4") : ScottPlot.Color.FromHex("#374151");

            for (int index = 0; index < counts.Length; index++)
            {
                if (counts[index] <= 0)
                {
                    continue;
                }

                double center = minimum + (binWidth * index) + (binWidth / 2d);
                var text = plot.Plot.Add.Text(counts[index].ToString(CultureInfo.InvariantCulture), center, counts[index] + labelOffset);
                text.Alignment = Alignment.LowerCenter;
                text.LabelFontSize = 11;
                text.LabelFontColor = labelColor;
            }
        }

        private static HistogramStatisticsSummary BuildBasicHistogramStatistics(IReadOnlyList<double> values)
        {
            if (values.Count == 0)
            {
                return HistogramStatisticsSummary.Empty;
            }

            double mean = values.Average();
            double median = CalculateMedian(values);
            double standardDeviation = values.Count > 1
                ? Math.Sqrt(values.Select(value => Math.Pow(value - mean, 2d)).Sum() / (values.Count - 1))
                : 0d;

            double? minusSigma1 = standardDeviation > 0d ? mean - standardDeviation : null;
            double? plusSigma1 = standardDeviation > 0d ? mean + standardDeviation : null;
            double? minusSigma2 = standardDeviation > 0d ? mean - (2d * standardDeviation) : null;
            double? plusSigma2 = standardDeviation > 0d ? mean + (2d * standardDeviation) : null;

            return new HistogramStatisticsSummary(mean, median, minusSigma1, plusSigma1, minusSigma2, plusSigma2, null, null);
        }

        private static void AddHistogramVerticalLine(
            ScottPlot.WPF.WpfPlot plot,
            double x,
            Color color,
            float lineWidth,
            string legendText)
        {
            var line = plot.Plot.Add.VerticalLine(x);
            line.Color = color;
            line.LineWidth = lineWidth;
            line.LegendText = legendText;
        }

        private static double CalculateMedian(IReadOnlyList<double> values)
        {
            double[] ordered = [.. values.OrderBy(value => value)];
            int middle = ordered.Length / 2;

            return ordered.Length % 2 == 0
                ? (ordered[middle - 1] + ordered[middle]) / 2d
                : ordered[middle];
        }

        private void UpdateHistogramSummary(InstrumentKind kind, HistogramStatisticsSummary summary, string unit)
        {
            System.Windows.Controls.Label meanText = kind switch
            {
                InstrumentKind.HantekHdm3065 => txt_HantekHistogramMean,
                InstrumentKind.YokogawaTy720 => txt_Ty720HistogramMean,
                _ => txt_HpHistogramMean
            };
            System.Windows.Controls.Label medianText = kind switch
            {
                InstrumentKind.HantekHdm3065 => txt_HantekHistogramMedian,
                InstrumentKind.YokogawaTy720 => txt_Ty720HistogramMedian,
                _ => txt_HpHistogramMedian
            };
            System.Windows.Controls.Label sigma1Text = kind switch
            {
                InstrumentKind.HantekHdm3065 => txt_HantekHistogramSigma1,
                InstrumentKind.YokogawaTy720 => txt_Ty720HistogramSigma1,
                _ => txt_HpHistogramSigma1
            };
            System.Windows.Controls.Label sigma2Text = kind switch
            {
                InstrumentKind.HantekHdm3065 => txt_HantekHistogramSigma2,
                InstrumentKind.YokogawaTy720 => txt_Ty720HistogramSigma2,
                _ => txt_HpHistogramSigma2
            };
            System.Windows.Controls.Label lslText = kind switch
            {
                InstrumentKind.HantekHdm3065 => txt_HantekHistogramLsl,
                InstrumentKind.YokogawaTy720 => txt_Ty720HistogramLsl,
                _ => txt_HpHistogramLsl
            };
            System.Windows.Controls.Label uslText = kind switch
            {
                InstrumentKind.HantekHdm3065 => txt_HantekHistogramUsl,
                InstrumentKind.YokogawaTy720 => txt_Ty720HistogramUsl,
                _ => txt_HpHistogramUsl
            };

            if (summary == HistogramStatisticsSummary.Empty)
            {
                meanText.Content = "Média: -";
                medianText.Content = "Mediana: -";
                sigma1Text.Content = "-1s, +1s: -";
                sigma2Text.Content = "-2s, +2s: -";
                lslText.Content = "LSL: -";
                uslText.Content = "USL: -";
                return;
            }

            meanText.Content = $"Média: {FormatHistogramValue(summary.Mean, unit)}";
            medianText.Content = $"Mediana: {FormatHistogramValue(summary.Median, unit)}";
            sigma1Text.Content = summary.MinusSigma1.HasValue && summary.PlusSigma1.HasValue
                ? $"-1s, +1s: {FormatHistogramValue(summary.MinusSigma1.Value, unit)} | {FormatHistogramValue(summary.PlusSigma1.Value, unit)}"
                : "-1s, +1s: -";
            sigma2Text.Content = summary.MinusSigma2.HasValue && summary.PlusSigma2.HasValue
                ? $"-2s, +2s: {FormatHistogramValue(summary.MinusSigma2.Value, unit)} | {FormatHistogramValue(summary.PlusSigma2.Value, unit)}"
                : "-2s, +2s: -";
            lslText.Content = summary.LowerSpecLimit.HasValue
                ? $"LSL: {FormatHistogramValue(summary.LowerSpecLimit.Value, unit)}"
                : "LSL: -";
            uslText.Content = summary.UpperSpecLimit.HasValue
                ? $"USL: {FormatHistogramValue(summary.UpperSpecLimit.Value, unit)}"
                : "USL: -";
        }

        private void ResetHistogramSummary(InstrumentKind kind)
        {
            UpdateHistogramSummary(kind, HistogramStatisticsSummary.Empty, string.Empty);
        }

        private static string FormatHistogramValue(double value, string unit)
        {
            return string.IsNullOrWhiteSpace(unit)
                ? value.ToString("0.######")
                : $"{value:0.######} {unit}";
        }

        private void ConfigurePlotSurface(ScottPlot.WPF.WpfPlot plot, string title)
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var figureColor = isDark ? Color.FromHex("#1B2230") : Colors.White;
            var dataColor = isDark ? Color.FromHex("#151B26") : Color.FromHex("#F8FAFD");
            var gridColor = isDark ? Color.FromHex("#344051") : Color.FromHex("#D6E0EA");
            var textColor = isDark ? Color.FromHex("#E8ECF4") : Color.FromHex("#1A237E");

            plot.UserInputProcessor.Enable();
            plot.UserInputProcessor.Reset();
            plot.Plot.Title(title);
            bool isHistogramPlot = ReferenceEquals(plot, plot_HantekHistogram) ||
                                   ReferenceEquals(plot, plot_Ty720Histogram) ||
                                   ReferenceEquals(plot, plot_HpHistogram) ||
                                   ReferenceEquals(plot, plot_DerivedHistogram);
            bool isTimeSeriesPlot = ReferenceEquals(plot, plot_TimeSeries);
            plot.Plot.Layout.Fixed(isHistogramPlot
                ? new PixelPadding(54, 86, 54, 40)
                : new PixelPadding(isTimeSeriesPlot ? 72 : 54, 86, 40, 40));
            plot.Plot.Axes.Margins(left: 0.04, right: 0.02, bottom: 0.04, top: 0.06);
            plot.Plot.Axes.ContinuouslyAutoscale = false;
            plot.Plot.FigureBackground.Color = figureColor;
            plot.Plot.DataBackground.Color = dataColor;
            plot.Plot.Grid.MajorLineColor = gridColor;
            plot.Plot.Axes.Color(textColor);
            ApplyPlotLabelFonts(plot);
        }

        private void ConfigureAxisAppearance(
            ScottPlot.WPF.WpfPlot plot,
            IAxis axis,
            string label,
            Color axisColor,
            bool isVisible)
        {
            if (axis is ScottPlot.AxisPanels.AxisBase axisBase)
            {
                axisBase.IsVisible = isVisible;
                axisBase.MinimumSize = isVisible
                    ? ReferenceEquals(axis, plot.Plot.Axes.Left)
                        ? label.Contains("|", StringComparison.Ordinal)
                            ? (ReferenceEquals(plot, plot_TimeSeries) ? 108 : 94)
                            : (ReferenceEquals(plot, plot_TimeSeries) ? 60 : 58)
                        : 64
                    : 0;
                axisBase.ClipLabel = false;
            }

            axis.Label.Text = label;
            axis.Label.FontName = PlotSymbolFontName;
            axis.Label.SetBestFont();
            plot.Plot.Axes.Color(axis, axisColor);
        }

        private static void ApplyPlotLabelFonts(ScottPlot.WPF.WpfPlot plot)
        {
            plot.Plot.Axes.Bottom.Label.FontName = PlotSymbolFontName;
            plot.Plot.Axes.Left.Label.FontName = PlotSymbolFontName;
            plot.Plot.Axes.Right.Label.FontName = PlotSymbolFontName;

            plot.Plot.Axes.Bottom.Label.SetBestFont();
            plot.Plot.Axes.Left.Label.SetBestFont();
            plot.Plot.Axes.Right.Label.SetBestFont();
        }

        private void ApplyOverlayFonts()
        {
            var symbolFont = new System.Windows.Media.FontFamily(PlotSymbolFontName);
            txt_Cursor1Info.FontFamily = symbolFont;
            txt_Cursor2Info.FontFamily = symbolFont;
            txt_CursorDeltaInfo.FontFamily = symbolFont;
            txt_CursorHantekAverageInfo.FontFamily = symbolFont;
            txt_CursorTy720AverageInfo.FontFamily = symbolFont;
            txt_CursorHpAverageInfo.FontFamily = symbolFont;
            txt_TimeSeriesCursor1Overlay.FontFamily = symbolFont;
            txt_TimeSeriesCursor2Overlay.FontFamily = symbolFont;
        }

        private static string BuildAxisLabel(IReadOnlyList<AnalysisViewModel.PlotSeriesDefinition> seriesList, params InstrumentKind[] kinds)
        {
            List<AnalysisViewModel.PlotSeriesDefinition> axisSeries = seriesList
                .Where(series => kinds.Contains(series.Kind))
                .ToList();

            if (axisSeries.Count == 0)
            {
                return string.Empty;
            }

            if (axisSeries.Count == 1)
            {
                return axisSeries[0].Unit;
            }

            return string.Join(
                " | ",
                axisSeries.Select(series => $"{GetInstrumentShortName(series.Kind)} {series.Unit}"));
        }

        private static string GetInstrumentShortName(InstrumentKind kind)
        {
            return kind switch
            {
                InstrumentKind.HantekHdm3065 => "HDM3065",
                InstrumentKind.YokogawaTy720 => "TY720",
                InstrumentKind.Hp3478A => "HP 3478A",
                _ => kind.ToString()
            };
        }

        private void ConfigureTimeSeriesXAxis()
        {
            if (_viewModel is null)
            {
                return;
            }

            DateTime? startTimestamp = _viewModel.GetTimeSeriesStartTimestamp();
            if (!startTimestamp.HasValue)
            {
                return;
            }

            double visibleMin = Math.Max(0d, Math.Floor(_timeSeriesMinX));
            double visibleMax = Math.Ceiling(_timeSeriesMaxX);
            double span = Math.Max(visibleMax - visibleMin, 1d);
            int stepSeconds = GetTimeAxisStepSeconds(span);

            List<double> positions = [];
            List<string> labels = [];

            if (visibleMin <= 0d && visibleMax >= 0d)
            {
                positions.Add(0d);
                labels.Add($"{startTimestamp.Value:dd/MM/yyyy}\n{startTimestamp.Value:HH:mm:ss}");
            }

            double firstTick = Math.Ceiling(visibleMin / stepSeconds) * stepSeconds;
            for (double second = firstTick; second <= visibleMax; second += stepSeconds)
            {
                if (Math.Abs(second) < 0.000001d)
                {
                    continue;
                }

                positions.Add(second);
                labels.Add(FormatTimeAxisTickLabel(startTimestamp.Value, second));
            }

            plot_TimeSeries.Plot.Axes.Bottom.SetTicks([.. positions], [.. labels]);
        }

        private static int GetTimeAxisStepSeconds(double spanSeconds)
        {
            if (spanSeconds <= 20d)
            {
                return 1;
            }

            if (spanSeconds <= 45d)
            {
                return 2;
            }

            if (spanSeconds <= 120d)
            {
                return 5;
            }

            if (spanSeconds <= 300d)
            {
                return 10;
            }

            return 30;
        }

        private static string FormatTimeAxisTickLabel(DateTime startTimestamp, double elapsedSeconds)
        {
            int roundedElapsedSeconds = (int)Math.Round(Math.Max(0d, elapsedSeconds), MidpointRounding.AwayFromZero);
            if (roundedElapsedSeconds < 60)
            {
                return $"{roundedElapsedSeconds} s";
            }

            TimeSpan elapsed = TimeSpan.FromSeconds(roundedElapsedSeconds);
            return $"{(int)elapsed.TotalMinutes:00} min\n{elapsed.Seconds:00} s";
        }

        private static void AddEmptyState(ScottPlot.WPF.WpfPlot plot, string message)
        {
            var text = plot.Plot.Add.Text(message, 0.5, 0.5);
            text.Alignment = Alignment.MiddleCenter;
            text.LabelFontSize = 16;
            text.LabelFontColor = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark
                ? ScottPlot.Color.FromHex("#FFFFFF")
                : ScottPlot.Color.FromHex("#111827");
            plot.Plot.Axes.SetLimits(0, 1, 0, 1);
        }

        private void UpdateTimeSeriesBounds(IReadOnlyList<AnalysisViewModel.PlotSeriesDefinition> seriesList)
        {
            _timeSeriesMinX = seriesList.Min(series => series.Xs.Min());
            _timeSeriesMaxX = seriesList.Max(series => series.Xs.Max());
            _timeSeriesMinY = seriesList.Min(series => series.Ys.Min());
            _timeSeriesMaxY = seriesList.Max(series => series.Ys.Max());

            if (Math.Abs(_timeSeriesMaxY - _timeSeriesMinY) < double.Epsilon)
            {
                _timeSeriesMaxY += 1;
                _timeSeriesMinY -= 1;
            }
        }

        private void UpdateDerivedHistogramSummary(HistogramStatisticsSummary summary, string unit)
        {
            if (summary == HistogramStatisticsSummary.Empty)
            {
                ResetDerivedHistogramSummary();
                return;
            }

            txt_DerivedHistogramMean.Content = $"Média: {FormatHistogramValue(summary.Mean, unit)}";
            txt_DerivedHistogramMedian.Content = $"Mediana: {FormatHistogramValue(summary.Median, unit)}";
            txt_DerivedHistogramSigma1.Content = summary.MinusSigma1.HasValue && summary.PlusSigma1.HasValue
                ? $"-1s, +1s: {FormatHistogramValue(summary.MinusSigma1.Value, unit)} | {FormatHistogramValue(summary.PlusSigma1.Value, unit)}"
                : "-1s, +1s: -";
            txt_DerivedHistogramSigma2.Content = summary.MinusSigma2.HasValue && summary.PlusSigma2.HasValue
                ? $"-2s, +2s: {FormatHistogramValue(summary.MinusSigma2.Value, unit)} | {FormatHistogramValue(summary.PlusSigma2.Value, unit)}"
                : "-2s, +2s: -";
            txt_DerivedHistogramLsl.Content = summary.LowerSpecLimit.HasValue
                ? $"LSL: {FormatHistogramValue(summary.LowerSpecLimit.Value, unit)}"
                : "LSL: -";
            txt_DerivedHistogramUsl.Content = summary.UpperSpecLimit.HasValue
                ? $"USL: {FormatHistogramValue(summary.UpperSpecLimit.Value, unit)}"
                : "USL: -";
        }

        private void ResetDerivedHistogramSummary()
        {
            txt_DerivedHistogramMean.Content = "Média: -";
            txt_DerivedHistogramMedian.Content = "Mediana: -";
            txt_DerivedHistogramSigma1.Content = "-1s, +1s: -";
            txt_DerivedHistogramSigma2.Content = "-2s, +2s: -";
            txt_DerivedHistogramLsl.Content = "LSL: -";
            txt_DerivedHistogramUsl.Content = "USL: -";
        }

        private void EnsureCursors()
        {
            if (_timeSeriesMaxX <= _timeSeriesMinX)
            {
                return;
            }

            var cursor1Style = GetCursorStyle(1);
            var cursor2Style = GetCursorStyle(2);

            double span = _timeSeriesMaxX - _timeSeriesMinX;
            double cursor1X = _cursor1Line?.X ?? (_timeSeriesMinX + span * 0.25d);
            double cursor2X = _cursor2Line?.X ?? (_timeSeriesMinX + span * 0.75d);

            cursor1X = Math.Clamp(cursor1X, _timeSeriesMinX, _timeSeriesMaxX);
            cursor2X = Math.Clamp(cursor2X, cursor1X, _timeSeriesMaxX);

            _cursor1Line = plot_TimeSeries.Plot.Add.VerticalLine(cursor1X);
            _cursor1Line.LineColor = ScottPlot.Color.FromHex("#00000000");
            _cursor1Line.LineWidth = 4;
            _cursor1Line.LinePattern = LinePattern.Dashed;
            _cursor1Line.Text = string.Empty;
            _cursor1Line.IsDraggable = true;
            _cursor1Line.IsVisible = true;
            _cursor1Line.LabelOppositeAxis = false;
            _cursor1Line.LabelAlignment = Alignment.UpperCenter;
            _cursor1Line.LabelRotation = 0;
            _cursor2Line = plot_TimeSeries.Plot.Add.VerticalLine(cursor2X);
            _cursor2Line.LineColor = ScottPlot.Color.FromHex("#00000000");
            _cursor2Line.LineWidth = 4;
            _cursor2Line.LinePattern = LinePattern.Dashed;
            _cursor2Line.Text = string.Empty;
            _cursor2Line.IsDraggable = true;
            _cursor2Line.IsVisible = true;
            _cursor2Line.LabelOppositeAxis = false;
            _cursor2Line.LabelAlignment = Alignment.UpperCenter;
            _cursor2Line.LabelRotation = 0;
        }

        private void ApplyCursorVisuals()
        {
            if (_cursor1Line is null || _cursor2Line is null)
            {
                return;
            }

            var cursor1Style = GetCursorStyle(1);
            var cursor2Style = GetCursorStyle(2);

            _cursor1Line.X = Math.Clamp(_cursor1Line.X, _timeSeriesMinX, _cursor2Line.X);
            _cursor2Line.X = Math.Clamp(_cursor2Line.X, _cursor1Line.X, _timeSeriesMaxX);
            _cursor1Line.LineColor = ScottPlot.Color.FromHex("#00000000");
            _cursor2Line.LineColor = ScottPlot.Color.FromHex("#00000000");
        }

        private static CursorVisualStyle GetCursorStyle(int cursorIndex)
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;

            if (isDark)
            {
                return cursorIndex == 1
                    ? new CursorVisualStyle(
                        ScottPlot.Color.FromHex("#FF7CFC00"),
                        System.Windows.Media.Color.FromArgb(255, 124, 252, 0),
                        System.Windows.Media.Brushes.Black)
                    : new CursorVisualStyle(
                        ScottPlot.Color.FromHex("#FFFF8C00"),
                        System.Windows.Media.Color.FromArgb(255, 255, 140, 0),
                        System.Windows.Media.Brushes.Black);
            }

            return cursorIndex == 1
                ? new CursorVisualStyle(
                    ScottPlot.Color.FromHex("#FF1E3A5F"),
                    System.Windows.Media.Color.FromArgb(255, 30, 58, 95),
                    System.Windows.Media.Brushes.White)
                : new CursorVisualStyle(
                    ScottPlot.Color.FromHex("#FFB45309"),
                    System.Windows.Media.Color.FromArgb(255, 180, 83, 9),
                    System.Windows.Media.Brushes.White);
        }

        private void ApplyMeasurementGridStyling()
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var rowBrush = new System.Windows.Media.SolidColorBrush(isDark
                ? System.Windows.Media.Color.FromRgb(31, 40, 56)
                : System.Windows.Media.Color.FromRgb(247, 250, 252));
            var alternatingBrush = new System.Windows.Media.SolidColorBrush(isDark
                ? System.Windows.Media.Color.FromRgb(24, 32, 46)
                : System.Windows.Media.Color.FromRgb(228, 236, 246));

            dg_HantekMeasurements.RowBackground = rowBrush;
            dg_HantekMeasurements.AlternatingRowBackground = alternatingBrush;
            dg_HpMeasurements.RowBackground = rowBrush;
            dg_HpMeasurements.AlternatingRowBackground = alternatingBrush;
            dg_Ty720Measurements.RowBackground = rowBrush;
            dg_Ty720Measurements.AlternatingRowBackground = alternatingBrush;
        }

        private bool ShouldShowHistogramLine(InstrumentKind kind, HistogramLineKind lineKind)
        {
            return (kind, lineKind) switch
            {
                (InstrumentKind.HantekHdm3065, HistogramLineKind.Mean) => chk_HantekHistogramMeanLine.IsChecked == true,
                (InstrumentKind.HantekHdm3065, HistogramLineKind.Median) => chk_HantekHistogramMedianLine.IsChecked == true,
                (InstrumentKind.HantekHdm3065, HistogramLineKind.Sigma1) => chk_HantekHistogramSigma1Line.IsChecked == true,
                (InstrumentKind.HantekHdm3065, HistogramLineKind.Sigma2) => chk_HantekHistogramSigma2Line.IsChecked == true,
                (InstrumentKind.HantekHdm3065, HistogramLineKind.Lsl) => chk_HantekHistogramLslLine.IsChecked == true,
                (InstrumentKind.HantekHdm3065, HistogramLineKind.Usl) => chk_HantekHistogramUslLine.IsChecked == true,
                (InstrumentKind.YokogawaTy720, HistogramLineKind.Mean) => chk_Ty720HistogramMeanLine.IsChecked == true,
                (InstrumentKind.YokogawaTy720, HistogramLineKind.Median) => chk_Ty720HistogramMedianLine.IsChecked == true,
                (InstrumentKind.YokogawaTy720, HistogramLineKind.Sigma1) => chk_Ty720HistogramSigma1Line.IsChecked == true,
                (InstrumentKind.YokogawaTy720, HistogramLineKind.Sigma2) => chk_Ty720HistogramSigma2Line.IsChecked == true,
                (InstrumentKind.YokogawaTy720, HistogramLineKind.Lsl) => chk_Ty720HistogramLslLine.IsChecked == true,
                (InstrumentKind.YokogawaTy720, HistogramLineKind.Usl) => chk_Ty720HistogramUslLine.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Mean) => chk_HpHistogramMeanLine.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Median) => chk_HpHistogramMedianLine.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Sigma1) => chk_HpHistogramSigma1Line.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Sigma2) => chk_HpHistogramSigma2Line.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Lsl) => chk_HpHistogramLslLine.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Usl) => chk_HpHistogramUslLine.IsChecked == true,
                _ => true
            };
        }

        private bool ShouldShowDerivedHistogramLine(HistogramLineKind lineKind)
        {
            return lineKind switch
            {
                HistogramLineKind.Mean => chk_DerivedHistogramMeanLine.IsChecked == true,
                HistogramLineKind.Median => chk_DerivedHistogramMedianLine.IsChecked == true,
                HistogramLineKind.Sigma1 => chk_DerivedHistogramSigma1Line.IsChecked == true,
                HistogramLineKind.Sigma2 => chk_DerivedHistogramSigma2Line.IsChecked == true,
                HistogramLineKind.Lsl => chk_DerivedHistogramLslLine.IsChecked == true,
                HistogramLineKind.Usl => chk_DerivedHistogramUslLine.IsChecked == true,
                _ => true
            };
        }

        private void ResetCursorReferences()
        {
            _cursor1Line = null;
            _cursor2Line = null;
            _cursorBeingDragged = null;
            HideCursorOverlay();
        }

        private void Plot_TimeSeries_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_cursor1Line is null || _cursor2Line is null)
            {
                return;
            }

            Pixel mousePixel = plot_TimeSeries.GetPlotPixelPosition(e);
            AxisLine? lineUnderMouse = GetCursorLineUnderMouse(mousePixel);
            if (lineUnderMouse is null)
            {
                return;
            }

            _cursorBeingDragged = lineUnderMouse;
            plot_TimeSeries.UserInputProcessor.Disable();
            plot_TimeSeries.CaptureMouse();
            e.Handled = true;
        }

        private void Plot_TimeSeries_MouseMove(object sender, MouseEventArgs e)
        {
            if (_cursor1Line is null || _cursor2Line is null)
            {
                return;
            }

            Pixel mousePixel = plot_TimeSeries.GetPlotPixelPosition(e);
            CoordinateRect rect = plot_TimeSeries.Plot.GetCoordinateRect(
                mousePixel,
                radius: 10,
                plot_TimeSeries.Plot.Axes.Bottom,
                plot_TimeSeries.Plot.Axes.Left);

            if (_cursorBeingDragged is null)
            {
                AxisLine? lineUnderMouse = GetCursorLineUnderMouse(mousePixel);
                Cursor = lineUnderMouse is null ? Cursors.Arrow : Cursors.SizeWE;
                return;
            }

            MoveActiveCursor(rect.HorizontalCenter);
            e.Handled = true;
        }

        private void Plot_TimeSeries_MouseLeftButtonUp(object? sender, RoutedEventArgs e)
        {
            _cursorBeingDragged = null;
            plot_TimeSeries.UserInputProcessor.Enable();
            Cursor = Cursors.Arrow;
            plot_TimeSeries.ReleaseMouseCapture();
        }

        private void MoveActiveCursor(double targetX)
        {
            if (_cursor1Line is null || _cursor2Line is null)
            {
                return;
            }

            if (ReferenceEquals(_cursorBeingDragged, _cursor1Line))
            {
                _cursor1Line.X = Math.Clamp(targetX, _timeSeriesMinX, _cursor2Line.X);
            }
            else if (ReferenceEquals(_cursorBeingDragged, _cursor2Line))
            {
                _cursor2Line.X = Math.Clamp(targetX, _cursor1Line.X, _timeSeriesMaxX);
            }

            ApplyCursorVisuals();
            plot_TimeSeries.Refresh();
            UpdateCursorOverlay();
            UpdateCursorInfo();
        }

        private AxisLine? GetCursorLineUnderMouse(Pixel mousePixel)
        {
            CoordinateRect rect = plot_TimeSeries.Plot.GetCoordinateRect(
                mousePixel,
                radius: 10,
                plot_TimeSeries.Plot.Axes.Bottom,
                plot_TimeSeries.Plot.Axes.Left);

            foreach (AxisLine line in plot_TimeSeries.Plot.GetPlottables<AxisLine>().Reverse())
            {
                if ((ReferenceEquals(line, _cursor1Line) || ReferenceEquals(line, _cursor2Line)) && line.IsUnderMouse(rect))
                {
                    return line;
                }
            }

            return null;
        }

        private void UpdateCursorInfo()
        {
            const string DeltaSymbol = "\u0394";

            CultureInfo culture = _viewModel?.IsPortugueseBrazil == true
                ? new CultureInfo("pt-BR")
                : CultureInfo.InvariantCulture;

            txt_Cursor1Info.Content = _cursor1Line is null
                ? "Cursor 1: -"
                : $"Cursor 1: {_cursor1Line.X.ToString("0.000", culture)} s";
            txt_Cursor2Info.Content = _cursor2Line is null
                ? "Cursor 2: -"
                : $"Cursor 2: {_cursor2Line.X.ToString("0.000", culture)} s";
            txt_CursorDeltaInfo.Content = _cursor1Line is null || _cursor2Line is null
                ? $"{DeltaSymbol}: -"
                : $"{DeltaSymbol}: {Math.Abs(_cursor2Line.X - _cursor1Line.X).ToString("0.000", culture)} s";

            UpdateCursorAverageInfo();
        }

        private void UpdateCursorAverageInfo()
        {
            if (_viewModel is null || _cursor1Line is null || _cursor2Line is null)
            {
                txt_CursorHantekAverageInfo.Visibility = Visibility.Collapsed;
                txt_CursorTy720AverageInfo.Visibility = Visibility.Collapsed;
                txt_CursorHpAverageInfo.Visibility = Visibility.Collapsed;
                return;
            }

            bool hasHantek = _viewModel.HasSeriesForInstrument(InstrumentKind.HantekHdm3065);
            bool hasTy720 = _viewModel.HasSeriesForInstrument(InstrumentKind.YokogawaTy720);
            bool hasHp = _viewModel.HasSeriesForInstrument(InstrumentKind.Hp3478A);

            txt_CursorHantekAverageInfo.Visibility = hasHantek ? Visibility.Visible : Visibility.Collapsed;
            txt_CursorTy720AverageInfo.Visibility = hasTy720 ? Visibility.Visible : Visibility.Collapsed;
            txt_CursorHpAverageInfo.Visibility = hasHp ? Visibility.Visible : Visibility.Collapsed;

            if (hasHantek)
            {
                string averageLabel = _viewModel.GetCursorAverageLabel(InstrumentKind.HantekHdm3065);
                string averageText = _viewModel.GetCursorAverageDisplay(
                    InstrumentKind.HantekHdm3065,
                    _cursor1Line.X,
                    _cursor2Line.X);
                txt_CursorHantekAverageInfo.Content = $"{averageLabel}: {averageText}";
            }

            if (hasTy720)
            {
                string averageLabel = _viewModel.GetCursorAverageLabel(InstrumentKind.YokogawaTy720);
                string averageText = _viewModel.GetCursorAverageDisplay(
                    InstrumentKind.YokogawaTy720,
                    _cursor1Line.X,
                    _cursor2Line.X);
                txt_CursorTy720AverageInfo.Content = $"{averageLabel}: {averageText}";
            }

            if (hasHp)
            {
                string averageLabel = _viewModel.GetCursorAverageLabel(InstrumentKind.Hp3478A);
                string averageText = _viewModel.GetCursorAverageDisplay(
                    InstrumentKind.Hp3478A,
                    _cursor1Line.X,
                    _cursor2Line.X);
                txt_CursorHpAverageInfo.Content = $"{averageLabel}: {averageText}";
            }
        }

        private void UpdateCursorOverlay()
        {
            if (_cursor1Line is null || _cursor2Line is null)
            {
                HideCursorOverlay();
                return;
            }

            PixelRect dataRect = plot_TimeSeries.Plot.LastRender.DataRect;
            DpiScale dpi = MediaVisualTreeHelper.GetDpi(plot_TimeSeries);
            double scaleX = dpi.DpiScaleX <= 0 ? 1d : dpi.DpiScaleX;
            double scaleY = dpi.DpiScaleY <= 0 ? 1d : dpi.DpiScaleY;
            double dataLeft = dataRect.TopLeft.X / scaleX;
            double dataRight = dataRect.TopRight.X / scaleX;
            double cursor1X = plot_TimeSeries.Plot.Axes.Bottom.GetPixel(_cursor1Line.X, dataRect) / scaleX;
            double cursor2X = plot_TimeSeries.Plot.Axes.Bottom.GetPixel(_cursor2Line.X, dataRect) / scaleX;
            bool isCursor1Visible = cursor1X >= dataLeft && cursor1X <= dataRight;
            bool isCursor2Visible = cursor2X >= dataLeft && cursor2X <= dataRight;
            double topY = dataRect.TopLeft.Y / scaleY;
            double bottomY = dataRect.BottomLeft.Y / scaleY;
            var cursor1Style = GetCursorStyle(1);
            var cursor2Style = GetCursorStyle(2);
            double labelTop = Math.Min(
                Math.Max(0d, bottomY + 2d),
                Math.Max(0d, canvas_TimeSeriesCursorOverlay.ActualHeight - border_TimeSeriesCursor1Label.Height));
            double label1Left = Math.Clamp(
                cursor1X - (border_TimeSeriesCursor1Label.Width / 2d),
                dataLeft,
                Math.Max(dataLeft, dataRight - border_TimeSeriesCursor1Label.Width));
            double label2Left = Math.Clamp(
                cursor2X - (border_TimeSeriesCursor2Label.Width / 2d),
                dataLeft,
                Math.Max(dataLeft, dataRight - border_TimeSeriesCursor2Label.Width));

            line_TimeSeriesCursor1.X1 = cursor1X;
            line_TimeSeriesCursor1.X2 = cursor1X;
            line_TimeSeriesCursor1.Y1 = topY;
            line_TimeSeriesCursor1.Y2 = labelTop;
            line_TimeSeriesCursor1.Stroke = new System.Windows.Media.SolidColorBrush(cursor1Style.WpfColor);
            line_TimeSeriesCursor1.Visibility = isCursor1Visible ? Visibility.Visible : Visibility.Collapsed;

            line_TimeSeriesCursor2.X1 = cursor2X;
            line_TimeSeriesCursor2.X2 = cursor2X;
            line_TimeSeriesCursor2.Y1 = topY;
            line_TimeSeriesCursor2.Y2 = labelTop;
            line_TimeSeriesCursor2.Stroke = new System.Windows.Media.SolidColorBrush(cursor2Style.WpfColor);
            line_TimeSeriesCursor2.Visibility = isCursor2Visible ? Visibility.Visible : Visibility.Collapsed;

            border_TimeSeriesCursor1Label.Background = new System.Windows.Media.SolidColorBrush(cursor1Style.WpfColor);
            border_TimeSeriesCursor1Label.BorderBrush = new System.Windows.Media.SolidColorBrush(cursor1Style.WpfColor);
            txt_TimeSeriesCursor1Overlay.Foreground = cursor1Style.TextBrush;
            txt_TimeSeriesCursor1Overlay.Text = "1";
            Canvas.SetLeft(border_TimeSeriesCursor1Label, label1Left);
            Canvas.SetTop(border_TimeSeriesCursor1Label, labelTop);
            border_TimeSeriesCursor1Label.Visibility = isCursor1Visible ? Visibility.Visible : Visibility.Collapsed;

            border_TimeSeriesCursor2Label.Background = new System.Windows.Media.SolidColorBrush(cursor2Style.WpfColor);
            border_TimeSeriesCursor2Label.BorderBrush = new System.Windows.Media.SolidColorBrush(cursor2Style.WpfColor);
            txt_TimeSeriesCursor2Overlay.Foreground = cursor2Style.TextBrush;
            txt_TimeSeriesCursor2Overlay.Text = "2";
            Canvas.SetLeft(border_TimeSeriesCursor2Label, label2Left);
            Canvas.SetTop(border_TimeSeriesCursor2Label, labelTop);
            border_TimeSeriesCursor2Label.Visibility = isCursor2Visible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void HideCursorOverlay()
        {
            line_TimeSeriesCursor1.Visibility = Visibility.Collapsed;
            line_TimeSeriesCursor2.Visibility = Visibility.Collapsed;
            border_TimeSeriesCursor1Label.Visibility = Visibility.Collapsed;
            border_TimeSeriesCursor2Label.Visibility = Visibility.Collapsed;
        }

        private void SelectFirstAvailableTab()
        {
            if (_viewModel is null)
            {
                return;
            }

            tab_AnalysisPlots.SelectedItem = tab_TimeSeries;

            if (_viewModel.HasHantekMeasurements)
            {
                return;
            }

            if (_viewModel.HasTy720Measurements)
            {
                tab_AnalysisPlots.SelectedItem = tab_Ty720Histogram;
                return;
            }

            if (_viewModel.HasHpMeasurements)
            {
                tab_AnalysisPlots.SelectedItem = tab_HpHistogram;
            }
        }

        private readonly record struct HistogramStatisticsSummary(
            double Mean,
            double Median,
            double? MinusSigma1,
            double? PlusSigma1,
            double? MinusSigma2,
            double? PlusSigma2,
            double? LowerSpecLimit,
            double? UpperSpecLimit)
        {
            public static HistogramStatisticsSummary Empty { get; } = new(0d, 0d, null, null, null, null, null, null);
        }

        private readonly record struct HistogramStatisticsSnapshot(
            double Mean,
            double Median,
            double MinusSigma1,
            double PlusSigma1,
            double MinusSigma2,
            double PlusSigma2)
        {
            public static HistogramStatisticsSnapshot Create(IReadOnlyList<double> values)
            {
                double[] ordered = [.. values.OrderBy(value => value)];
                double mean = ordered.Average();
                double variance = ordered.Sum(value => Math.Pow(value - mean, 2d)) / ordered.Length;
                double sigma = Math.Sqrt(variance);
                double median = ordered.Length % 2 == 0
                    ? (ordered[(ordered.Length / 2) - 1] + ordered[ordered.Length / 2]) / 2d
                    : ordered[ordered.Length / 2];

                return new HistogramStatisticsSnapshot(
                    mean,
                    median,
                    mean - sigma,
                    mean + sigma,
                    mean - (sigma * 2d),
                    mean + (sigma * 2d));
            }
        }

        private readonly record struct CursorVisualStyle(
            Color ScottColor,
            System.Windows.Media.Color WpfColor,
            System.Windows.Media.Brush TextBrush);

        private enum HistogramLineKind
        {
            Mean,
            Median,
            Sigma1,
            Sigma2,
            Lsl,
            Usl
        }
    }
}



