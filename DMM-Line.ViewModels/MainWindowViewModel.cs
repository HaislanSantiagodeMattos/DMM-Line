using CommunityToolkit.Mvvm.Input;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Theming;
using DMM_Line.Common.Configuration;
using DMM_Line.Common.Tests;
using DMM_Line.ViewModels.Localization;
using DMM_Line.ViewModels.Pages;
using DMM_Line.ViewModels.Services;
using DMM_Line.Common.Workspace;

namespace DMM_Line.ViewModels
{
    public sealed class MainWindowViewModel : LocalizedViewModelBase
    {
        private readonly HomeViewModel _homeViewModel;
        private readonly InstrumentsViewModel _instrumentsViewModel;
        private readonly AcquisitionViewModel _acquisitionViewModel;
        private readonly AnalysisViewModel _analysisViewModel;
        private readonly SettingsViewModel _settingsViewModel;
        private readonly IAppThemeService _appThemeService;
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
        private ViewModelBase _currentPage;

        public MainWindowViewModel()
            : this(
                new LocalizationService(),
                new FallbackThemeService(),
                instrumentConnectionService: null,
                new Hp3478ASettingsService(),
                new AppSettingsService(),
                new SimulationModeService(),
                acquisitionTestFileService: null,
                acquisitionAnalysisService: null,
                workspaceFileService: null,
                userDialogService: null,
                shellLauncherService: null)
        {
        }

        public MainWindowViewModel(
            LocalizationService localizationService,
            IAppThemeService appThemeService,
            IInstrumentConnectionService? instrumentConnectionService,
            IHp3478ASettingsService hp3478ASettingsService,
            IAppSettingsService appSettingsService,
            ISimulationModeService simulationModeService,
            IAcquisitionTestFileService? acquisitionTestFileService,
            IAcquisitionAnalysisService? acquisitionAnalysisService,
            IWorkspaceFileService? workspaceFileService,
            IUserDialogService? userDialogService,
            IShellLauncherService? shellLauncherService)
            : base(localizationService)
        {
            _appThemeService = appThemeService;
            _instrumentConnectionService = instrumentConnectionService;
            _instrumentsViewModel = new InstrumentsViewModel(localizationService, instrumentConnectionService, appSettingsService);
            _acquisitionViewModel = new AcquisitionViewModel(localizationService, instrumentConnectionService, hp3478ASettingsService, acquisitionTestFileService, workspaceFileService, userDialogService);
            _analysisViewModel = new AnalysisViewModel(localizationService, acquisitionAnalysisService, _acquisitionViewModel, workspaceFileService, userDialogService, shellLauncherService);
            _homeViewModel = new HomeViewModel(localizationService, instrumentConnectionService, simulationModeService, _acquisitionViewModel, _analysisViewModel, workspaceFileService);
            _settingsViewModel = new SettingsViewModel(localizationService, appThemeService, instrumentConnectionService, hp3478ASettingsService, appSettingsService, simulationModeService);
            _currentPage = _homeViewModel;

            ShowHomeCommand = new RelayCommand(() =>
            {
                _homeViewModel.RefreshWorkspaceInfo();
                CurrentPage = _homeViewModel;
            });
            ShowInstrumentsCommand = new RelayCommand(() => CurrentPage = _instrumentsViewModel);
            ShowAcquisitionCommand = new RelayCommand(() => CurrentPage = _acquisitionViewModel);
            ShowAnalysisCommand = new RelayCommand(() => CurrentPage = _analysisViewModel);
            ShowSettingsCommand = new RelayCommand(() => CurrentPage = _settingsViewModel);

            if (_instrumentConnectionService is not null)
            {
                _instrumentConnectionService.ConnectionStateChanged += HandleConnectionStateChanged;
            }
        }

        public IRelayCommand ShowHomeCommand { get; }

        public IRelayCommand ShowInstrumentsCommand { get; }

        public IRelayCommand ShowAcquisitionCommand { get; }

        public IRelayCommand ShowAnalysisCommand { get; }

        public IRelayCommand ShowSettingsCommand { get; }

        public ViewModelBase CurrentPage
        {
            get => _currentPage;
            private set => SetProperty(ref _currentPage, value);
        }

        public IAppThemeService AppThemeService => _appThemeService;

        public string WindowTitle => "DMM-Line";

        public string ShellSubtitle => T("ShellSubtitle");

        public string NavHome => T("NavHome");

        public string NavInstruments => T("NavInstruments");

        public string NavAcquisition => T("NavAcquisition");

        public bool IsAcquisitionEnabled =>
            _instrumentConnectionService?.IsConnected(InstrumentKind.HantekHdm3065) == true ||
            _instrumentConnectionService?.IsConnected(InstrumentKind.YokogawaTy720) == true ||
            _instrumentConnectionService?.IsConnected(InstrumentKind.Hp3478A) == true;

        public string NavAnalysis => T("NavAnalysis");

        public string NavSettings => T("NavSettings");

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(ShellSubtitle));
            OnPropertyChanged(nameof(NavHome));
            OnPropertyChanged(nameof(NavInstruments));
            OnPropertyChanged(nameof(NavAcquisition));
            OnPropertyChanged(nameof(NavAnalysis));
            OnPropertyChanged(nameof(NavSettings));
        }

        private void HandleConnectionStateChanged(object? sender, InstrumentConnectionStateChangedEventArgs e)
        {
            DispatchToUi(() =>
            {
                OnPropertyChanged(nameof(IsAcquisitionEnabled));

                if (!IsAcquisitionEnabled && ReferenceEquals(CurrentPage, _acquisitionViewModel))
                {
                    CurrentPage = _homeViewModel;
                }
            });
        }

        private sealed class FallbackThemeService : IAppThemeService
        {
            private AppThemeOption _currentTheme = AppThemeOption.Dark;

            public event EventHandler<AppThemeOption>? ThemeChanged;

            public AppThemeOption CurrentTheme => _currentTheme;

            public void SetTheme(AppThemeOption theme)
            {
                _currentTheme = theme;
                ThemeChanged?.Invoke(this, theme);
            }
        }
    }
}

