using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
        private ScottPlot.Plottables.Text? _cursor1Label;
        private ScottPlot.Plottables.Text? _cursor2Label;
        private int? _activeCursorIndex;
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
        }

        private void HandleLoaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(DataContext as TestsViewModel);
            RefreshPlots();
        }

        private void HandleUnloaded(object sender, RoutedEventArgs e)
        {
            AttachViewModel(null);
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
            if (e.PropertyName is nameof(TestsViewModel.StatusMessage) or
                nameof(TestsViewModel.SelectedInstrumentFilter) or
                nameof(TestsViewModel.SearchFilterText) or
                nameof(TestsViewModel.LoadedSessionName))
            {
                Dispatcher.Invoke(RefreshPlots);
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
            ConfigureTimeSeriesPlot();
            ConfigureHistogramPlot(plot_HantekHistogram, InstrumentKind.HantekHdm3065, _viewModel?.HantekHistogramTabTitle ?? "HDM3065 histogram");
            ConfigureHistogramPlot(plot_HpHistogram, InstrumentKind.Hp3478A, _viewModel?.HpHistogramTabTitle ?? "HP 3478A histogram");
        }

        private void UpdateAnalysisTabsVisibility()
        {
            bool hasHantek = _viewModel?.HasHantekMeasurements == true;
            bool hasHp = _viewModel?.HasHpMeasurements == true;

            tab_HantekHistogram.Visibility = hasHantek ? Visibility.Visible : Visibility.Collapsed;
            tab_HantekMeasurements.Visibility = hasHantek ? Visibility.Visible : Visibility.Collapsed;
            tab_HpHistogram.Visibility = hasHp ? Visibility.Visible : Visibility.Collapsed;
            tab_HpMeasurements.Visibility = hasHp ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ConfigureTimeSeriesPlot()
        {
            plot_TimeSeries.Plot.Clear();
            ConfigurePlotSurface(plot_TimeSeries, _viewModel?.PlotCardTitle ?? "Time series");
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
            for (int index = 0; index < seriesList.Count; index++)
            {
                TestsViewModel.PlotSeriesDefinition series = seriesList[index];
                var scatter = plot_TimeSeries.Plot.Add.Scatter(series.Xs, series.Ys, color: palette[index % palette.Length]);
                scatter.LegendText = series.Label;
                scatter.LineWidth = 2f;
                scatter.MarkerSize = 3;
            }

            plot_TimeSeries.Plot.XLabel("Tempo (s)");
            plot_TimeSeries.Plot.YLabel(seriesList.FirstOrDefault()?.Unit ?? string.Empty);

            if (seriesList.Count > 0)
            {
                plot_TimeSeries.Plot.ShowLegend();
                plot_TimeSeries.Plot.Axes.AutoScale();
                UpdateTimeSeriesBounds(seriesList);
                EnsureCursors();
                ApplyCursorVisuals();
            }
            else
            {
                AddEmptyState(plot_TimeSeries, _viewModel.PlotEmptyMessage);
            }

            plot_TimeSeries.Refresh();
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

            AddHistogramVerticalLine(plot, mean, ScottPlot.Color.FromHex("#2E7D32"), 2f, "Média");
            AddHistogramVerticalLine(plot, median, ScottPlot.Color.FromHex("#6A1B9A"), 2f, "Mediana");

            if (standardDeviation > 0d)
            {
                AddHistogramVerticalLine(plot, minusSigma1!.Value, ScottPlot.Color.FromHex("#00838F"), 1.5f, "-1σ");
                AddHistogramVerticalLine(plot, plusSigma1!.Value, ScottPlot.Color.FromHex("#00838F"), 1.5f, "+1σ");
                AddHistogramVerticalLine(plot, minusSigma2!.Value, ScottPlot.Color.FromHex("#EF6C00"), 1.5f, "-2σ");
                AddHistogramVerticalLine(plot, plusSigma2!.Value, ScottPlot.Color.FromHex("#EF6C00"), 1.5f, "+2σ");
            }

            TestsViewModel.HistogramSpecificationDefinition? specification = _viewModel?.GetHistogramSpecification(kind);
            if (specification is not null)
            {
                AddHistogramVerticalLine(plot, specification.LowerSpecLimit, ScottPlot.Color.FromHex("#C62828"), 2f, "LSL");
                AddHistogramVerticalLine(plot, specification.UpperSpecLimit, ScottPlot.Color.FromHex("#C62828"), 2f, "USL");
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
            plot.Plot.Layout.Fixed(new PixelPadding(68, 18, 50, 40));
            plot.Plot.Axes.Margins(left: 0.08, right: 0.03, bottom: 0.12, top: 0.08);
            plot.Plot.Axes.ContinuouslyAutoscale = false;
            plot.Plot.FigureBackground.Color = figureColor;
            plot.Plot.DataBackground.Color = dataColor;
            plot.Plot.Grid.MajorLineColor = gridColor;
            plot.Plot.Axes.Color(textColor);
        }

        private static void AddEmptyState(ScottPlot.WPF.WpfPlot plot, string message)
        {
            var text = plot.Plot.Add.Text(message, 0.5, 0.5);
            text.Alignment = Alignment.MiddleCenter;
            text.LabelFontSize = 16;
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

        private void EnsureCursors()
        {
            if (_timeSeriesMaxX <= _timeSeriesMinX)
            {
                return;
            }

            double span = _timeSeriesMaxX - _timeSeriesMinX;
            double cursor1X = _cursor1Line?.X ?? (_timeSeriesMinX + span * 0.25d);
            double cursor2X = _cursor2Line?.X ?? (_timeSeriesMinX + span * 0.75d);

            cursor1X = Math.Clamp(cursor1X, _timeSeriesMinX, _timeSeriesMaxX);
            cursor2X = Math.Clamp(cursor2X, cursor1X, _timeSeriesMaxX);

            _cursor1Line = plot_TimeSeries.Plot.Add.VerticalLine(cursor1X);
            _cursor1Line.Color = ScottPlot.Colors.MediumPurple;
            _cursor1Line.LineWidth = 2;

            _cursor2Line = plot_TimeSeries.Plot.Add.VerticalLine(cursor2X);
            _cursor2Line.Color = ScottPlot.Colors.Orange;
            _cursor2Line.LineWidth = 2;

            double labelY = _timeSeriesMaxY;
            _cursor1Label = plot_TimeSeries.Plot.Add.Text("1", cursor1X, labelY);
            _cursor1Label.Alignment = Alignment.LowerCenter;
            _cursor1Label.LabelFontSize = 16;

            _cursor2Label = plot_TimeSeries.Plot.Add.Text("2", cursor2X, labelY);
            _cursor2Label.Alignment = Alignment.LowerCenter;
            _cursor2Label.LabelFontSize = 16;
        }

        private void ApplyCursorVisuals()
        {
            if (_cursor1Line is null || _cursor2Line is null || _cursor1Label is null || _cursor2Label is null)
            {
                return;
            }

            double labelOffset = (_timeSeriesMaxY - _timeSeriesMinY) * 0.04d;
            _cursor1Line.X = Math.Clamp(_cursor1Line.X, _timeSeriesMinX, _cursor2Line.X);
            _cursor2Line.X = Math.Clamp(_cursor2Line.X, _cursor1Line.X, _timeSeriesMaxX);
            _cursor1Label.Location = new Coordinates(_cursor1Line.X, _timeSeriesMaxY - labelOffset);
            _cursor2Label.Location = new Coordinates(_cursor2Line.X, _timeSeriesMaxY - labelOffset);
        }

        private void ResetCursorReferences()
        {
            _cursor1Line = null;
            _cursor2Line = null;
            _cursor1Label = null;
            _cursor2Label = null;
            _activeCursorIndex = null;
        }

        private void Plot_TimeSeries_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_cursor1Line is null || _cursor2Line is null)
            {
                return;
            }

            Point position = e.GetPosition(plot_TimeSeries);
            Coordinates coordinates = plot_TimeSeries.Plot.GetCoordinates((float)position.X, (float)position.Y);
            _activeCursorIndex = Math.Abs(coordinates.X - _cursor1Line.X) <= Math.Abs(coordinates.X - _cursor2Line.X) ? 1 : 2;
            plot_TimeSeries.CaptureMouse();
            MoveActiveCursor(coordinates.X);
        }

        private void Plot_TimeSeries_MouseMove(object sender, MouseEventArgs e)
        {
            if (_activeCursorIndex is null || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            Point position = e.GetPosition(plot_TimeSeries);
            Coordinates coordinates = plot_TimeSeries.Plot.GetCoordinates((float)position.X, (float)position.Y);
            MoveActiveCursor(coordinates.X);
        }

        private void Plot_TimeSeries_MouseLeftButtonUp(object? sender, RoutedEventArgs e)
        {
            _activeCursorIndex = null;
            plot_TimeSeries.ReleaseMouseCapture();
        }

        private void MoveActiveCursor(double targetX)
        {
            if (_cursor1Line is null || _cursor2Line is null)
            {
                return;
            }

            double minimumGap = Math.Max((_timeSeriesMaxX - _timeSeriesMinX) * 0.001d, 0.000001d);

            if (_activeCursorIndex == 1)
            {
                _cursor1Line.X = Math.Clamp(targetX, _timeSeriesMinX, _cursor2Line.X - minimumGap);
            }
            else if (_activeCursorIndex == 2)
            {
                _cursor2Line.X = Math.Clamp(targetX, _cursor1Line.X + minimumGap, _timeSeriesMaxX);
            }

            ApplyCursorVisuals();
            plot_TimeSeries.Refresh();
            UpdateCursorInfo();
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
    }
}

