using System.Windows;
using DMM_Line.Common.Configuration;
using DMM_Line.Infrastructure.Instruments;
using DMM_Line.Infrastructure.Tests;
using DMM_Line.Services;
using DMM_Line.ViewModels;
using DMM_Line.ViewModels.Localization;
using DMM_Line.ViewModels.Services;

namespace DMM_Line
{
    public partial class App : Application
    {
        private async void Application_Startup(object sender, StartupEventArgs e)
        {
            AppSettingsService appSettingsService = new();
            AppSettings appSettings = appSettingsService.Load();
            LocalizationService localizationService = new();
            localizationService.CurrentLanguage = appSettings.Language;

            AppThemeService themeService = new();
            themeService.SetTheme(appSettings.Theme);

            Hp3478ASettingsService hp3478ASettingsService = new()
            {
                PowerLineFrequency = appSettings.Hp3478APowerLineFrequency
            };
            SimulationModeService simulationModeService = new()
            {
                IsEnabled = appSettings.SimulationModeEnabled
            };
            HybridInstrumentConnectionService instrumentConnectionService = new(simulationModeService);
            SqliteAcquisitionTestFileService acquisitionTestFileService = new();
            SqliteAcquisitionAnalysisService acquisitionAnalysisService = new();
            WorkspaceFileService workspaceFileService = new();
            UserDialogService userDialogService = new();
            ShellLauncherService shellLauncherService = new();
            MainWindowViewModel mainWindowViewModel = new(
                localizationService,
                themeService,
                instrumentConnectionService,
                hp3478ASettingsService,
                appSettingsService,
                simulationModeService,
                acquisitionTestFileService,
                acquisitionAnalysisService,
                workspaceFileService,
                userDialogService,
                shellLauncherService);

            SplashScreenWindow splashScreenWindow = new();
            splashScreenWindow.Show();

            await Task.Delay(1800);

            MainWindow mainWindow = new(mainWindowViewModel);
            MainWindow = mainWindow;
            mainWindow.Show();

            splashScreenWindow.Close();
        }
    }
}
