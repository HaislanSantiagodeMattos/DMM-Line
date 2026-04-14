using CommunityToolkit.Mvvm.Input;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Theming;
using DMM_Line.ViewModels.Localization;
using DMM_Line.ViewModels.Pages;

namespace DMM_Line.ViewModels
{
    public sealed class MainWindowViewModel : LocalizedViewModelBase
    {
        private readonly HomeViewModel _homeViewModel;
        private readonly InstrumentsViewModel _instrumentsViewModel;
        private readonly AcquisitionViewModel _acquisitionViewModel;
        private readonly TestsViewModel _testsViewModel;
        private readonly ReportViewModel _reportViewModel;
        private readonly SettingsViewModel _settingsViewModel;
        private readonly IAppThemeService _appThemeService;
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
        private ViewModelBase _currentPage;

        public MainWindowViewModel()
            : this(new LocalizationService(), new FallbackThemeService(), instrumentConnectionService: null)
        {
        }

        public MainWindowViewModel(
            LocalizationService localizationService,
            IAppThemeService appThemeService,
            IInstrumentConnectionService? instrumentConnectionService)
            : base(localizationService)
        {
            _appThemeService = appThemeService;
            _instrumentConnectionService = instrumentConnectionService;
            _homeViewModel = new HomeViewModel(localizationService);
            _instrumentsViewModel = new InstrumentsViewModel(localizationService, instrumentConnectionService);
            _acquisitionViewModel = new AcquisitionViewModel(localizationService, instrumentConnectionService);
            _testsViewModel = new TestsViewModel(localizationService);
            _reportViewModel = new ReportViewModel(localizationService);
            _settingsViewModel = new SettingsViewModel(localizationService, appThemeService);
            _currentPage = _homeViewModel;

            ShowHomeCommand = new RelayCommand(() => CurrentPage = _homeViewModel);
            ShowInstrumentsCommand = new RelayCommand(() => CurrentPage = _instrumentsViewModel);
            ShowAcquisitionCommand = new RelayCommand(() => CurrentPage = _acquisitionViewModel);
            ShowTestsCommand = new RelayCommand(() => CurrentPage = _testsViewModel);
            ShowReportsCommand = new RelayCommand(() => CurrentPage = _reportViewModel);
            ShowSettingsCommand = new RelayCommand(() => CurrentPage = _settingsViewModel);

            if (_instrumentConnectionService is not null)
            {
                _instrumentConnectionService.ConnectionStateChanged += HandleConnectionStateChanged;
            }
        }

        public IRelayCommand ShowHomeCommand { get; }

        public IRelayCommand ShowInstrumentsCommand { get; }

        public IRelayCommand ShowAcquisitionCommand { get; }

        public IRelayCommand ShowTestsCommand { get; }

        public IRelayCommand ShowReportsCommand { get; }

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
            _instrumentConnectionService?.IsConnected(InstrumentKind.Hp3478A) == true;

        public string NavTests => T("NavTests");

        public string NavReports => T("NavReports");

        public string NavSettings => T("NavSettings");

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(ShellSubtitle));
            OnPropertyChanged(nameof(NavHome));
            OnPropertyChanged(nameof(NavInstruments));
            OnPropertyChanged(nameof(NavAcquisition));
            OnPropertyChanged(nameof(NavTests));
            OnPropertyChanged(nameof(NavReports));
            OnPropertyChanged(nameof(NavSettings));
        }

        private void HandleConnectionStateChanged(object? sender, InstrumentConnectionStateChangedEventArgs e)
        {
            OnPropertyChanged(nameof(IsAcquisitionEnabled));

            if (!IsAcquisitionEnabled && ReferenceEquals(CurrentPage, _acquisitionViewModel))
            {
                CurrentPage = _homeViewModel;
            }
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
