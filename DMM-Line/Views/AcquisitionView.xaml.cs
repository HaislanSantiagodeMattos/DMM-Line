using System;
using System.Linq;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Threading;
using DMM_Line.Common.Theming;
using ScottPlot;
using ScottPlot.Statistics;
using Wpf.Ui.Appearance;

namespace DMM_Line.Views
{
    public partial class AcquisitionView : UserControl
    {
        private bool _plotsInitialized;
        private readonly double[] _batterySeries = Enumerable.Range(0, 600)
            .Select(i =>
            {
                double baseline = 4.18 - (i * 0.00145);
                double telemetryPulse = (i % 90) switch
                {
                    < 8 => -0.09,
                    < 16 => -0.05,
                    _ => 0
                };
                double standbyRipple = Math.Sin(i * 0.08) * 0.008;
                double regulatorNoise = Math.Cos(i * 0.19) * 0.004;
                return baseline + telemetryPulse + standbyRipple + regulatorNoise;
            })
            .ToArray();

        public AcquisitionView()
        {
            InitializeComponent();
            Loaded += AcquisitionView_Loaded;
            Unloaded += AcquisitionView_Unloaded;
        }

        private async void AcquisitionView_Loaded(object sender, RoutedEventArgs e)
        {
            if (_plotsInitialized)
            {
                return;
            }

            await Dispatcher.InvokeAsync(
                () => { },
                DispatcherPriority.Loaded);

            ConfigurePlots();
            SubscribeThemeService();
            _plotsInitialized = true;
        }

        private void AcquisitionView_Unloaded(object sender, RoutedEventArgs e)
        {
            Loaded -= AcquisitionView_Loaded;
            Unloaded -= AcquisitionView_Unloaded;

            if (TryGetThemeService(out IAppThemeService? themeService))
            {
                themeService.ThemeChanged -= ThemeService_ThemeChanged;
            }
        }

        private void ThemeService_ThemeChanged(object? sender, AppThemeOption theme)
        {
            Dispatcher.Invoke(ConfigurePlots);
        }

        private void SubscribeThemeService()
        {
            if (TryGetThemeService(out IAppThemeService? themeService))
            {
                themeService.ThemeChanged -= ThemeService_ThemeChanged;
                themeService.ThemeChanged += ThemeService_ThemeChanged;
            }
        }

        private bool TryGetThemeService(out IAppThemeService? themeService)
        {
            themeService = Application.Current.MainWindow?.DataContext switch
            {
                DMM_Line.ViewModels.MainWindowViewModel vm => vm.AppThemeService,
                _ => null
            };

            return themeService is not null;
        }

        private void ConfigurePlots()
        {
            ConfigureSignalPlot();
            ConfigureHistogramPlot();
        }

        private void ConfigureSignalPlot()
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var seriesColor = isDark ? Color.FromHex("#7CC7FF") : Colors.DodgerBlue;
            var figureColor = isDark ? Color.FromHex("#1B2230") : Colors.White;
            var dataColor = isDark ? Color.FromHex("#151B26") : Color.FromHex("#F8FAFD");
            var gridColor = isDark ? Color.FromHex("#344051") : Color.FromHex("#D6E0EA");
            var textColor = isDark ? Color.FromHex("#E8ECF4") : Color.FromHex("#1A237E");

            plot_Signal.Plot.Clear();
            var signal = plot_Signal.Plot.Add.Signal(_batterySeries);
            signal.Color = seriesColor;
            signal.LineWidth = 2;
            plot_Signal.Plot.FigureBackground.Color = figureColor;
            plot_Signal.Plot.DataBackground.Color = dataColor;
            plot_Signal.Plot.Title("Consumo de bateria do dispositivo IoT");
            plot_Signal.Plot.XLabel("Tempo (s)");
            plot_Signal.Plot.YLabel("Tensão da bateria (V)");
            plot_Signal.Plot.Axes.Color(textColor);
            plot_Signal.Plot.Axes.Margins(left: 0.08, right: 0.02, bottom: 0.12, top: 0.08);
            plot_Signal.Plot.Grid.MajorLineColor = gridColor;
            plot_Signal.Refresh();
        }

        private void ConfigureHistogramPlot()
        {
            bool isDark = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
            var fillColor = isDark ? Color.FromHex("#7CC7FF") : Colors.DodgerBlue;
            var lineColor = isDark ? Color.FromHex("#4E9BD4") : Colors.SteelBlue;
            var figureColor = isDark ? Color.FromHex("#1B2230") : Colors.White;
            var dataColor = isDark ? Color.FromHex("#151B26") : Color.FromHex("#F8FAFD");
            var gridColor = isDark ? Color.FromHex("#344051") : Color.FromHex("#D6E0EA");
            var textColor = isDark ? Color.FromHex("#E8ECF4") : Color.FromHex("#1A237E");

            var histogram = Histogram.WithBinSize(0.01, _batterySeries);

            plot_Histogram.Plot.Clear();
            var bars = plot_Histogram.Plot.Add.Bars(histogram.Bins, histogram.Counts);
            plot_Histogram.Plot.FigureBackground.Color = figureColor;
            plot_Histogram.Plot.DataBackground.Color = dataColor;

            foreach (var bar in bars.Bars)
            {
                bar.Size = histogram.FirstBinSize * 0.85;
                bar.FillColor = fillColor;
                bar.LineColor = lineColor;
            }

            plot_Histogram.Plot.Title("Distribuição da tensão da bateria");
            plot_Histogram.Plot.XLabel("Tensão da bateria (V)");
            plot_Histogram.Plot.YLabel("Frequência");
            plot_Histogram.Plot.Axes.Color(textColor);
            plot_Histogram.Plot.Axes.Margins(left: 0.08, right: 0.02, bottom: 0.12, top: 0.08);
            plot_Histogram.Plot.Grid.MajorLineColor = gridColor;
            plot_Histogram.Refresh();
        }
    }
}
