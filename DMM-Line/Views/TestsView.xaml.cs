using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MediaVisualTreeHelper = System.Windows.Media.VisualTreeHelper;
using DMM_Line.Common.Instruments;
using DMM_Line.ViewModels.Pages;
using Microsoft.Win32;
using ScottPlot;
using ScottPlot.Plottables;
using Wpf.Ui.Appearance;

namespace DMM_Line.Views
{
    public partial class TestsView : UserControl
    {
        private const double HistogramKdeBandwidthFactor = 0.85d;
        private TestsViewModel? _viewModel;
        private VerticalLine? _cursor1Line;
        private VerticalLine? _cursor2Line;
        private AxisLine? _cursorBeingDragged;
        private double _timeSeriesMinX;
        private double _timeSeriesMaxX;
        private double _timeSeriesMinY;
        private double _timeSeriesMaxY;

        public TestsView()
        {
            InitializeComponent();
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
            AttachViewModel(DataContext as TestsViewModel);
            UpdateMeasurementGridHeaders();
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
            AttachViewModel(e.NewValue as TestsViewModel);
            UpdateMeasurementGridHeaders();
            RefreshPlots();
        }

        private void AttachViewModel(TestsViewModel? newViewModel)
        {
            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged -= HandleViewModelPropertyChanged;
            }

            _viewModel = newViewModel;

            if (_viewModel is not null)
            {
                _viewModel.PropertyChanged += HandleViewModelPropertyChanged;
            }
        }

        private void HandleViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(TestsViewModel.SelectedInstrumentFilter) or
                nameof(TestsViewModel.SearchFilterText) or
                nameof(TestsViewModel.LoadedSessionName) or
                nameof(TestsViewModel.SelectedDerivedQuantity))
            {
                Dispatcher.Invoke(RefreshPlots);
            }

            if (e.PropertyName is nameof(TestsViewModel.MeasurementsColumnElapsed) or
                nameof(TestsViewModel.MeasurementsColumnMeasurement) or
                nameof(TestsViewModel.MeasurementsColumnUnit) or
                nameof(TestsViewModel.MeasurementsColumnTimestamp) or
                nameof(TestsViewModel.MeasurementsColumnRaw))
            {
                Dispatcher.Invoke(UpdateMeasurementGridHeaders);
            }
        }

        private async void OpenSession_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null)
            {
                return;
            }

            OpenFileDialog dialog = new()
            {
                Title = "Abrir ensaio",
                Filter = "DMM-Line Test (*.dmm)|*.dmm",
                DefaultExt = ".dmm",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                await _viewModel.LoadSessionAsync(dialog.FileName);
                RefreshPlots();
                SelectFirstAvailableTab();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Abrir ensaio", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyConfiguration_Click(object sender, RoutedEventArgs e)
        {
            _viewModel?.ApplyLoadedConfiguration();
        }

        private async void ExportAnalysis_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null)
            {
                return;
            }

            SaveFileDialog dialog = new()
            {
                Title = "Exportar análise",
                Filter = "CSV (*.csv)|*.csv",
                DefaultExt = ".csv",
                FileName = "analise_ensaio.csv"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                await _viewModel.ExportAnalysisAsync(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Exportar análise", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshPlots()
        {
            UpdateAnalysisTabsVisibility();
            UpdateMeasurementGridHeaders();
            ApplyMeasurementGridStyling();
            ConfigureTimeSeriesPlot();
            ConfigureDerivedTimeSeriesPlot();
            ConfigureDerivedStatisticsPlot();
            ConfigureHistogramPlot(plot_HantekHistogram, InstrumentKind.HantekHdm3065, _viewModel?.HantekHistogramTabTitle ?? "HDM3065 histogram");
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
            ConfigureHistogramPlot(plot_HpHistogram, InstrumentKind.Hp3478A, _viewModel.HpHistogramTabTitle);
        }

        private void HistogramLineToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (_viewModel is null)
            {
                return;
            }

            ConfigureHistogramPlot(plot_HantekHistogram, InstrumentKind.HantekHdm3065, _viewModel.HantekHistogramTabTitle);
            ConfigureHistogramPlot(plot_HpHistogram, InstrumentKind.Hp3478A, _viewModel.HpHistogramTabTitle);
        }

        private void UpdateMeasurementGridHeaders()
        {
            if (_viewModel is null)
            {
                return;
            }

            ApplyMeasurementHeaders(dg_HantekMeasurements);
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
            bool hasHp = _viewModel?.HasHpMeasurements == true;
            bool hasDerived = _viewModel?.HasSelectedDerivedQuantity == true;

            tab_DerivedTimeSeries.Visibility = hasDerived ? Visibility.Visible : Visibility.Collapsed;
            tab_DerivedStatistics.Visibility = hasDerived ? Visibility.Visible : Visibility.Collapsed;
            tab_HantekHistogram.Visibility = hasHantek ? Visibility.Visible : Visibility.Collapsed;
            tab_HantekMeasurements.Visibility = hasHantek ? Visibility.Visible : Visibility.Collapsed;
            tab_HpHistogram.Visibility = hasHp ? Visibility.Visible : Visibility.Collapsed;
            tab_HpMeasurements.Visibility = hasHp ? Visibility.Visible : Visibility.Collapsed;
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

            TestsViewModel.DerivedSeriesDefinition? series = _viewModel.GetDerivedPlotSeries();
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

            TestsViewModel.HistogramDefinition histogram = _viewModel.GetDerivedHistogram();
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
            AppendHistogramTrendCurve(plot_DerivedHistogram, histogram.Values, minimum, maximum, binCount, InstrumentKind.HantekHdm3065);

            HistogramStatisticsSummary summary = BuildBasicHistogramStatistics(histogram.Values);
            UpdateDerivedHistogramSummary(summary, histogram.Unit);
            plot_DerivedHistogram.Plot.XLabel(histogram.Unit);
            plot_DerivedHistogram.Plot.YLabel("Contagem");
            plot_DerivedHistogram.Plot.Axes.AutoScale();
            plot_DerivedHistogram.Refresh();
        }

        private void ConfigureTimeSeriesPlot()
        {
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

            IReadOnlyList<TestsViewModel.PlotSeriesDefinition> seriesList = _viewModel.GetVisiblePlotSeries();
            bool hasHantekSeries = seriesList.Any(series => series.Kind == InstrumentKind.HantekHdm3065);
            bool hasHpSeries = seriesList.Any(series => series.Kind == InstrumentKind.Hp3478A);
            var leftAxis = plot_TimeSeries.Plot.Axes.Left;
            IYAxis? rightAxis = hasHantekSeries && hasHpSeries
                ? plot_TimeSeries.Plot.Axes.Right
                : null;

            for (int index = 0; index < seriesList.Count; index++)
            {
                TestsViewModel.PlotSeriesDefinition series = seriesList[index];
                var scatter = plot_TimeSeries.Plot.Add.Scatter(series.Xs, series.Ys, color: palette[index % palette.Length]);
                scatter.LegendText = series.Label;
                scatter.LineWidth = 2.8f;
                scatter.MarkerSize = 3;
                scatter.Axes.XAxis = plot_TimeSeries.Plot.Axes.Bottom;
                scatter.Axes.YAxis = series.Kind == InstrumentKind.Hp3478A && hasHantekSeries
                    ? rightAxis!
                    : leftAxis;
            }

            plot_TimeSeries.Plot.XLabel(_viewModel?.MeasurementsColumnTimestamp ?? "Date and time");
            ConfigureAxisAppearance(
                plot_TimeSeries,
                leftAxis,
                hasHantekSeries
                    ? seriesList.First(series => series.Kind == InstrumentKind.HantekHdm3065).Unit
                    : seriesList.FirstOrDefault()?.Unit ?? string.Empty,
                hasHantekSeries ? ScottPlot.Colors.DodgerBlue : ScottPlot.Colors.OrangeRed,
                hasHantekSeries || !hasHpSeries);

            if (rightAxis is not null)
            {
                ConfigureAxisAppearance(
                    plot_TimeSeries,
                    rightAxis,
                    seriesList.First(series => series.Kind == InstrumentKind.Hp3478A).Unit,
                    ScottPlot.Colors.OrangeRed,
                    true);
            }

            if (seriesList.Count > 0)
            {
                plot_TimeSeries.Plot.ShowLegend();
                plot_TimeSeries.Plot.Axes.AutoScaleX(plot_TimeSeries.Plot.Axes.Bottom);
                if (hasHantekSeries || !hasHpSeries)
                {
                    plot_TimeSeries.Plot.Axes.AutoScaleY(leftAxis);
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

            TestsViewModel.HistogramDefinition histogram = _viewModel.GetHistogram(kind);
            if (histogram.Values.Length > 0)
            {
                Color color = kind == InstrumentKind.HantekHdm3065
                    ? ScottPlot.Colors.DodgerBlue
                    : ScottPlot.Colors.OrangeRed;

                int binCount = Math.Clamp((int)Math.Sqrt(histogram.Values.Length), 8, 24);
                double minimum = histogram.Values.Min();
                double maximum = histogram.Values.Max();

                if (maximum <= minimum)
                {
                    minimum -= 0.5d;
                    maximum += 0.5d;
                }

                var statsHistogram = ScottPlot.Statistics.Histogram.WithBinCount(
                    binCount,
                    minimum,
                    maximum);

                statsHistogram.AddRange(histogram.Values);

                var histogramBars = plot.Plot.Add.Histogram(statsHistogram, color, false);
                histogramBars.BarWidthFraction = 0.9;

                AppendHistogramTrendCurve(plot, histogram.Values, minimum, maximum, binCount, kind);
                HistogramStatisticsSummary summary = AppendHistogramStatistics(plot, histogram.Values, kind);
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

            if (ShouldShowHistogramLine(kind, HistogramLineKind.Mean))
            {
                AddHistogramVerticalLine(plot, mean, ScottPlot.Color.FromHex("#2E7D32"), 2f, "Média");
            }

            if (ShouldShowHistogramLine(kind, HistogramLineKind.Median))
            {
                AddHistogramVerticalLine(plot, median, ScottPlot.Color.FromHex("#6A1B9A"), 2f, "Mediana");
            }

            if (standardDeviation > 0d)
            {
                if (ShouldShowHistogramLine(kind, HistogramLineKind.Sigma1))
                {
                    AddHistogramVerticalLine(plot, minusSigma1!.Value, ScottPlot.Color.FromHex("#00838F"), 1.5f, "-1σ");
                    AddHistogramVerticalLine(plot, plusSigma1!.Value, ScottPlot.Color.FromHex("#00838F"), 1.5f, "+1σ");
                }

                if (ShouldShowHistogramLine(kind, HistogramLineKind.Sigma2))
                {
                    AddHistogramVerticalLine(plot, minusSigma2!.Value, ScottPlot.Color.FromHex("#EF6C00"), 1.5f, "-2σ");
                    AddHistogramVerticalLine(plot, plusSigma2!.Value, ScottPlot.Color.FromHex("#EF6C00"), 1.5f, "+2σ");
                }
            }

            TestsViewModel.HistogramSpecificationDefinition? specification = _viewModel?.GetHistogramSpecification(kind);
            if (specification is not null)
            {
                if (ShouldShowHistogramLine(kind, HistogramLineKind.Lsl))
                {
                    AddHistogramVerticalLine(plot, specification.LowerSpecLimit, ScottPlot.Color.FromHex("#C62828"), 2f, "LSL");
                }

                if (ShouldShowHistogramLine(kind, HistogramLineKind.Usl))
                {
                    AddHistogramVerticalLine(plot, specification.UpperSpecLimit, ScottPlot.Color.FromHex("#C62828"), 2f, "USL");
                }
            }

            plot.Plot.ShowLegend();
            return new HistogramStatisticsSummary(
                mean,
                median,
                minusSigma1,
                plusSigma1,
                minusSigma2,
                plusSigma2,
                specification?.LowerSpecLimit,
                specification?.UpperSpecLimit);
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
            System.Windows.Controls.Label meanText = kind == InstrumentKind.HantekHdm3065 ? txt_HantekHistogramMean : txt_HpHistogramMean;
            System.Windows.Controls.Label medianText = kind == InstrumentKind.HantekHdm3065 ? txt_HantekHistogramMedian : txt_HpHistogramMedian;
            System.Windows.Controls.Label sigma1Text = kind == InstrumentKind.HantekHdm3065 ? txt_HantekHistogramSigma1 : txt_HpHistogramSigma1;
            System.Windows.Controls.Label sigma2Text = kind == InstrumentKind.HantekHdm3065 ? txt_HantekHistogramSigma2 : txt_HpHistogramSigma2;
            System.Windows.Controls.Label lslText = kind == InstrumentKind.HantekHdm3065 ? txt_HantekHistogramLsl : txt_HpHistogramLsl;
            System.Windows.Controls.Label uslText = kind == InstrumentKind.HantekHdm3065 ? txt_HantekHistogramUsl : txt_HpHistogramUsl;

            if (summary == HistogramStatisticsSummary.Empty)
            {
                meanText.Content = "Média: -";
                medianText.Content = "Mediana: -";
                sigma1Text.Content = "-1σ, +1σ: -";
                sigma2Text.Content = "-2σ, +2σ: -";
                lslText.Content = "LSL: -";
                uslText.Content = "USL: -";
                return;
            }

            meanText.Content = $"Média: {FormatHistogramValue(summary.Mean, unit)}";
            medianText.Content = $"Mediana: {FormatHistogramValue(summary.Median, unit)}";
            sigma1Text.Content = summary.MinusSigma1.HasValue && summary.PlusSigma1.HasValue
                ? $"-1σ, +1σ: {FormatHistogramValue(summary.MinusSigma1.Value, unit)} | {FormatHistogramValue(summary.PlusSigma1.Value, unit)}"
                : "-1σ, +1σ: -";
            sigma2Text.Content = summary.MinusSigma2.HasValue && summary.PlusSigma2.HasValue
                ? $"-2σ, +2σ: {FormatHistogramValue(summary.MinusSigma2.Value, unit)} | {FormatHistogramValue(summary.PlusSigma2.Value, unit)}"
                : "-2σ, +2σ: -";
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

        private static void ConfigurePlotSurface(ScottPlot.WPF.WpfPlot plot, string title)
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var figureColor = isDark ? Color.FromHex("#1B2230") : Colors.White;
            var dataColor = isDark ? Color.FromHex("#151B26") : Color.FromHex("#F8FAFD");
            var gridColor = isDark ? Color.FromHex("#344051") : Color.FromHex("#D6E0EA");
            var textColor = isDark ? Color.FromHex("#E8ECF4") : Color.FromHex("#1A237E");

            plot.UserInputProcessor.Enable();
            plot.UserInputProcessor.Reset();
            plot.Plot.Title(title);
            plot.Plot.Layout.Fixed(new PixelPadding(54, 86, 40, 40));
            plot.Plot.Axes.Margins(left: 0.04, right: 0.02, bottom: 0.04, top: 0.06);
            plot.Plot.Axes.ContinuouslyAutoscale = false;
            plot.Plot.FigureBackground.Color = figureColor;
            plot.Plot.DataBackground.Color = dataColor;
            plot.Plot.Grid.MajorLineColor = gridColor;
            plot.Plot.Axes.Color(textColor);
        }

        private static void ConfigureAxisAppearance(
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
                    ? ReferenceEquals(axis, plot.Plot.Axes.Left) ? 58 : 64
                    : 0;
            }

            axis.Label.Text = label;
            plot.Plot.Axes.Color(axis, axisColor);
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

        private void UpdateTimeSeriesBounds(IReadOnlyList<TestsViewModel.PlotSeriesDefinition> seriesList)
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
            txt_DerivedHistogramMean.Content = $"Média: {FormatHistogramValue(summary.Mean, unit)}";
            txt_DerivedHistogramMedian.Content = $"Mediana: {FormatHistogramValue(summary.Median, unit)}";
            txt_DerivedHistogramSigma1.Content = summary.MinusSigma1.HasValue && summary.PlusSigma1.HasValue
                ? $"-1σ, +1σ: {FormatHistogramValue(summary.MinusSigma1.Value, unit)} | {FormatHistogramValue(summary.PlusSigma1.Value, unit)}"
                : "-1σ, +1σ: -";
            txt_DerivedHistogramSigma2.Content = summary.MinusSigma2.HasValue && summary.PlusSigma2.HasValue
                ? $"-2σ, +2σ: {FormatHistogramValue(summary.MinusSigma2.Value, unit)} | {FormatHistogramValue(summary.PlusSigma2.Value, unit)}"
                : "-2σ, +2σ: -";
            txt_DerivedHistogramLsl.Content = "LSL: -";
            txt_DerivedHistogramUsl.Content = "USL: -";
        }

        private void ResetDerivedHistogramSummary()
        {
            txt_DerivedHistogramMean.Content = "Média: -";
            txt_DerivedHistogramMedian.Content = "Mediana: -";
            txt_DerivedHistogramSigma1.Content = "-1σ, +1σ: -";
            txt_DerivedHistogramSigma2.Content = "-2σ, +2σ: -";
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
                (InstrumentKind.Hp3478A, HistogramLineKind.Mean) => chk_HpHistogramMeanLine.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Median) => chk_HpHistogramMedianLine.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Sigma1) => chk_HpHistogramSigma1Line.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Sigma2) => chk_HpHistogramSigma2Line.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Lsl) => chk_HpHistogramLslLine.IsChecked == true,
                (InstrumentKind.Hp3478A, HistogramLineKind.Usl) => chk_HpHistogramUslLine.IsChecked == true,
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

            double minimumGap = Math.Max((_timeSeriesMaxX - _timeSeriesMinX) * 0.001d, 0.000001d);

            if (ReferenceEquals(_cursorBeingDragged, _cursor1Line))
            {
                _cursor1Line.X = Math.Clamp(targetX, _timeSeriesMinX, _cursor2Line.X - minimumGap);
            }
            else if (ReferenceEquals(_cursorBeingDragged, _cursor2Line))
            {
                _cursor2Line.X = Math.Clamp(targetX, _cursor1Line.X + minimumGap, _timeSeriesMaxX);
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
            txt_Cursor1Info.Content = _cursor1Line is null
                ? "Cursor 1: -"
                : $"Cursor 1: {_cursor1Line.X:0.000} s";
            txt_Cursor2Info.Content = _cursor2Line is null
                ? "Cursor 2: -"
                : $"Cursor 2: {_cursor2Line.X:0.000} s";
            txt_CursorDeltaInfo.Content = _cursor1Line is null || _cursor2Line is null
                ? "Delta: -"
                : $"Delta: {Math.Abs(_cursor2Line.X - _cursor1Line.X):0.000} s";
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
            double cursor1X = plot_TimeSeries.Plot.Axes.Bottom.GetPixel(_cursor1Line.X, dataRect) / scaleX;
            double cursor2X = plot_TimeSeries.Plot.Axes.Bottom.GetPixel(_cursor2Line.X, dataRect) / scaleX;
            double topY = dataRect.TopLeft.Y / scaleY;
            double bottomY = dataRect.BottomLeft.Y / scaleY;
            var cursor1Style = GetCursorStyle(1);
            var cursor2Style = GetCursorStyle(2);
            double labelTop = Math.Min(
                Math.Max(0d, bottomY + 2d),
                Math.Max(0d, canvas_TimeSeriesCursorOverlay.ActualHeight - border_TimeSeriesCursor1Label.Height));
            double label1Left = Math.Clamp(
                cursor1X - (border_TimeSeriesCursor1Label.Width / 2d),
                0d,
                Math.Max(0d, canvas_TimeSeriesCursorOverlay.ActualWidth - border_TimeSeriesCursor1Label.Width));
            double label2Left = Math.Clamp(
                cursor2X - (border_TimeSeriesCursor2Label.Width / 2d),
                0d,
                Math.Max(0d, canvas_TimeSeriesCursorOverlay.ActualWidth - border_TimeSeriesCursor2Label.Width));

            line_TimeSeriesCursor1.X1 = cursor1X;
            line_TimeSeriesCursor1.X2 = cursor1X;
            line_TimeSeriesCursor1.Y1 = topY;
            line_TimeSeriesCursor1.Y2 = labelTop;
            line_TimeSeriesCursor1.Stroke = new System.Windows.Media.SolidColorBrush(cursor1Style.WpfColor);
            line_TimeSeriesCursor1.Visibility = Visibility.Visible;

            line_TimeSeriesCursor2.X1 = cursor2X;
            line_TimeSeriesCursor2.X2 = cursor2X;
            line_TimeSeriesCursor2.Y1 = topY;
            line_TimeSeriesCursor2.Y2 = labelTop;
            line_TimeSeriesCursor2.Stroke = new System.Windows.Media.SolidColorBrush(cursor2Style.WpfColor);
            line_TimeSeriesCursor2.Visibility = Visibility.Visible;

            border_TimeSeriesCursor1Label.Background = new System.Windows.Media.SolidColorBrush(cursor1Style.WpfColor);
            border_TimeSeriesCursor1Label.BorderBrush = new System.Windows.Media.SolidColorBrush(cursor1Style.WpfColor);
            txt_TimeSeriesCursor1Overlay.Foreground = cursor1Style.TextBrush;
            txt_TimeSeriesCursor1Overlay.Text = "1";
            Canvas.SetLeft(border_TimeSeriesCursor1Label, label1Left);
            Canvas.SetTop(border_TimeSeriesCursor1Label, labelTop);
            border_TimeSeriesCursor1Label.Visibility = Visibility.Visible;

            border_TimeSeriesCursor2Label.Background = new System.Windows.Media.SolidColorBrush(cursor2Style.WpfColor);
            border_TimeSeriesCursor2Label.BorderBrush = new System.Windows.Media.SolidColorBrush(cursor2Style.WpfColor);
            txt_TimeSeriesCursor2Overlay.Foreground = cursor2Style.TextBrush;
            txt_TimeSeriesCursor2Overlay.Text = "2";
            Canvas.SetLeft(border_TimeSeriesCursor2Label, label2Left);
            Canvas.SetTop(border_TimeSeriesCursor2Label, labelTop);
            border_TimeSeriesCursor2Label.Visibility = Visibility.Visible;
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

