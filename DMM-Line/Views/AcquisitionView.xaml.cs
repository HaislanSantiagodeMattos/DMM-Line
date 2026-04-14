using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DMM_Line.Common.Theming;
using ScottPlot;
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

            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);

            ConfigureSignalPlot();
            SubscribeThemeService();
            _plotsInitialized = true;
        }

        private void AcquisitionView_Unloaded(object sender, RoutedEventArgs e)
        {
            Loaded -= AcquisitionView_Loaded;
            Unloaded -= AcquisitionView_Unloaded;

            if (TryGetThemeService(out IAppThemeService? themeService) && themeService is not null)
            {
                themeService.ThemeChanged -= ThemeService_ThemeChanged;
            }
        }

        private void ThemeService_ThemeChanged(object? sender, AppThemeOption theme)
        {
            Dispatcher.Invoke(ConfigureSignalPlot);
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
    }
}
