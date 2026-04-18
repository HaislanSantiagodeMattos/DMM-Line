using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using DMM_Line.ViewModels.Pages;
using Microsoft.Win32;
using ScottPlot;
using Wpf.Ui.Appearance;

namespace DMM_Line.Views
{
    public partial class TestsView : UserControl
    {
        private TestsViewModel? _viewModel;

        public TestsView()
        {
            InitializeComponent();
            Loaded += HandleLoaded;
            Unloaded += HandleUnloaded;
            DataContextChanged += HandleDataContextChanged;
            SizeChanged += HandleSizeChanged;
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
                nameof(TestsViewModel.SelectedPeriodFilter) or
                nameof(TestsViewModel.SelectedInstrumentFilter) or
                nameof(TestsViewModel.SelectedStatusFilter) or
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
            ConfigureTimeSeriesPlot();
            ConfigureHistogramPlot();
        }

        private void ConfigureTimeSeriesPlot()
        {
            plot_TimeSeries.Plot.Clear();
            ConfigurePlotSurface(plot_TimeSeries, _viewModel?.PlotCardTitle ?? "Time series");

            if (_viewModel is null)
            {
                plot_TimeSeries.Refresh();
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
            }
            else
            {
                AddEmptyState(plot_TimeSeries, _viewModel.PlotEmptyMessage);
            }

            plot_TimeSeries.Refresh();
        }

        private void ConfigureHistogramPlot()
        {
            plot_Histogram.Plot.Clear();
            ConfigurePlotSurface(plot_Histogram, _viewModel?.HistogramCardTitle ?? "Histogram");

            if (_viewModel is null)
            {
                plot_Histogram.Refresh();
                return;
            }

            TestsViewModel.HistogramDefinition histogram = _viewModel.GetHistogram();
            if (histogram.Centers.Length > 0)
            {
                var scatter = plot_Histogram.Plot.Add.Scatter(histogram.Centers, histogram.Counts, color: ScottPlot.Colors.MediumPurple);
                scatter.LineWidth = 2f;
                scatter.MarkerSize = 3;
                plot_Histogram.Plot.XLabel(histogram.Unit);
                plot_Histogram.Plot.YLabel("Contagem");
                plot_Histogram.Plot.Axes.AutoScale();
            }
            else
            {
                AddEmptyState(plot_Histogram, _viewModel.PlotEmptyMessage);
            }

            plot_Histogram.Refresh();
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
    }
}
