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
    public partial class MainWindow : Window
    {
        public MainWindow(MainWindowViewModel? viewModel = null)
        {
            InitializeComponent();

            if (viewModel is not null)
            {
                DataContext = viewModel;
                return;
            }

            LocalizationService localizationService = new();
            AppThemeService themeService = new();
            SimulationModeService simulationModeService = new();
            HybridInstrumentConnectionService instrumentConnectionService = new(simulationModeService);
            Hp3478ASettingsService hp3478ASettingsService = new();
            AppSettingsService appSettingsService = new();
            SqliteAcquisitionTestFileService acquisitionTestFileService = new();
            SqliteAcquisitionAnalysisService acquisitionAnalysisService = new();
            WorkspaceFileService workspaceFileService = new();
            UserDialogService userDialogService = new();
            ShellLauncherService shellLauncherService = new();
            DataContext = new MainWindowViewModel(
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
        }
    }
}
