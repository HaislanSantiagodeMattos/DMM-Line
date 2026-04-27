using DMM_Line.Common.Theming;
using CommunityToolkit.Mvvm.Input;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Configuration;
using DMM_Line.ViewModels.Localization;
using DMM_Line.ViewModels.Services;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class SettingsViewModel : LocalizedViewModelBase
    {
        private readonly IAppThemeService _appThemeService;
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
        private readonly IHp3478ASettingsService _hp3478ASettingsService;
        private readonly IAppSettingsService _appSettingsService;
        private readonly ISimulationModeService _simulationModeService;
        private IReadOnlyList<ThemeOptionItem> _availableThemes;
        private IReadOnlyList<HpPowerLineFrequencyOption> _availableHpPowerLineFrequencies;
        private string _hpCalibrationStatus;

        public SettingsViewModel(
            LocalizationService localizationService,
            IAppThemeService appThemeService,
            IInstrumentConnectionService? instrumentConnectionService,
            IHp3478ASettingsService hp3478ASettingsService,
            IAppSettingsService appSettingsService,
            ISimulationModeService simulationModeService)
            : base(localizationService)
        {
            _appThemeService = appThemeService;
            _instrumentConnectionService = instrumentConnectionService;
            _hp3478ASettingsService = hp3478ASettingsService;
            _appSettingsService = appSettingsService;
            _simulationModeService = simulationModeService;

            AvailableLanguages =
            [
                new LanguageOption(AppLanguage.PortugueseBrazil, "Português (Brasil)"),
                new LanguageOption(AppLanguage.English, "English")
            ];

            _availableThemes =
            [
                new ThemeOptionItem(AppThemeOption.Light, T("ThemeLight")),
                new ThemeOptionItem(AppThemeOption.Dark, T("ThemeDark"))
            ];

            _availableHpPowerLineFrequencies = BuildHpPowerLineFrequencyOptions();
            _hpCalibrationStatus = IsPtBr
                ? "A frequência configurada deve corresponder à chave interna de 50/60 Hz do instrumento."
                : "The configured frequency must match the instrument internal 50/60 Hz setting.";

            ExecuteHpCalibrationCommand = new AsyncRelayCommand(ExecuteHpCalibrationAsync, () => IsHpConnected);

            if (_instrumentConnectionService is not null)
            {
                _instrumentConnectionService.ConnectionStateChanged += HandleConnectionStateChanged;
            }
        }

        public IReadOnlyList<LanguageOption> AvailableLanguages { get; }

        public IReadOnlyList<ThemeOptionItem> AvailableThemes
        {
            get => _availableThemes;
            private set => SetProperty(ref _availableThemes, value);
        }

        public IReadOnlyList<HpPowerLineFrequencyOption> AvailableHpPowerLineFrequencies
        {
            get => _availableHpPowerLineFrequencies;
            private set => SetProperty(ref _availableHpPowerLineFrequencies, value);
        }

        public IAsyncRelayCommand ExecuteHpCalibrationCommand { get; }

        public AppLanguage SelectedLanguage
        {
            get => LocalizationService.CurrentLanguage;
            set
            {
                if (LocalizationService.CurrentLanguage == value)
                {
                    return;
                }

                LocalizationService.CurrentLanguage = value;
                SaveSettings();
                OnPropertyChanged(nameof(SelectedLanguage));
            }
        }

        public AppThemeOption SelectedTheme
        {
            get => _appThemeService.CurrentTheme;
            set
            {
                if (_appThemeService.CurrentTheme == value)
                {
                    return;
                }

                _appThemeService.SetTheme(value);
                SaveSettings();
                OnPropertyChanged(nameof(SelectedTheme));
            }
        }

        public HpPowerLineFrequency SelectedHpPowerLineFrequency
        {
            get => _hp3478ASettingsService.PowerLineFrequency;
            set
            {
                if (_hp3478ASettingsService.PowerLineFrequency == value)
                {
                    return;
                }

                _hp3478ASettingsService.PowerLineFrequency = value;
                SaveSettings();
                OnPropertyChanged(nameof(SelectedHpPowerLineFrequency));
                HpCalibrationStatus = IsPtBr
                    ? "A nova frequência será usada para limitar a taxa do HP 3478A na aquisição."
                    : "The new frequency will be used to limit the HP 3478A sample rate in acquisition.";
            }
        }

        public bool IsSimulationModeEnabled
        {
            get => _simulationModeService.IsEnabled;
            set
            {
                if (_simulationModeService.IsEnabled == value)
                {
                    return;
                }

                _simulationModeService.IsEnabled = value;
                SaveSettings();
                OnPropertyChanged(nameof(IsSimulationModeEnabled));
                OnPropertyChanged(nameof(SimulationModeStatus));
            }
        }

        public bool IsHpConnected => _instrumentConnectionService?.IsConnected(InstrumentKind.Hp3478A) == true;

        public string Title => T("SettingsTitle");

        public string Subtitle => T("SettingsSubtitle");

        public string LanguageTitle => T("LanguageTitle");

        public string LanguageDescription => T("LanguageDescription");

        public string LanguageRestartWarning => T("LanguageRestartWarning");

        public string ThemeTitle => T("ThemeTitle");

        public string ThemeDescription => T("ThemeDescription");

        public string Hp3478ASettingsTitle => IsPtBr ? "HP 3478A" : "HP 3478A";

        public string Hp3478ASettingsDescription => IsPtBr
            ? "Defina a frequência da rede elétrica usada pelo instrumento e execute a calibração remota quando o procedimento de bancada estiver preparado."
            : "Set the mains frequency used by the instrument and execute remote calibration when the bench procedure is prepared.";

        public string HpPowerLineFrequencyTitle => IsPtBr ? "Frequência da rede elétrica" : "Power line frequency";

        public string HpPowerLineFrequencyDescription => IsPtBr
            ? "Esse valor deve corresponder à seleção física de 50/60 Hz do HP 3478A."
            : "This value must match the HP 3478A physical 50/60 Hz selection.";

        public string HpCalibrationButtonText => IsPtBr ? "Executar calibração" : "Run calibration";

        public string SimulationModeTitle => IsPtBr ? "Modo de simulação" : "Simulation mode";

        public string SimulationModeDescription => IsPtBr
            ? "Ative para operar a aplicação sem instrumentos físicos, usando leituras simuladas."
            : "Enable to operate the application without physical instruments, using simulated readings.";

        public string SimulationModeStatus => IsSimulationModeEnabled
            ? (IsPtBr ? "Simulação ativa." : "Simulation enabled.")
            : (IsPtBr ? "Simulação desativada." : "Simulation disabled.");

        public string HpCalibrationStatus
        {
            get => _hpCalibrationStatus;
            private set => SetProperty(ref _hpCalibrationStatus, value);
        }

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        protected override void OnLanguageChanged()
        {
            AvailableThemes =
            [
                new ThemeOptionItem(AppThemeOption.Light, T("ThemeLight")),
                new ThemeOptionItem(AppThemeOption.Dark, T("ThemeDark"))
            ];
            AvailableHpPowerLineFrequencies = BuildHpPowerLineFrequencyOptions();

            OnPropertyChanged(nameof(SelectedLanguage));
            OnPropertyChanged(nameof(SelectedTheme));
            OnPropertyChanged(nameof(SelectedHpPowerLineFrequency));
            OnPropertyChanged(nameof(IsSimulationModeEnabled));
            OnPropertyChanged(nameof(IsHpConnected));
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(LanguageTitle));
            OnPropertyChanged(nameof(LanguageDescription));
            OnPropertyChanged(nameof(LanguageRestartWarning));
            OnPropertyChanged(nameof(ThemeTitle));
            OnPropertyChanged(nameof(ThemeDescription));
            OnPropertyChanged(nameof(Hp3478ASettingsTitle));
            OnPropertyChanged(nameof(Hp3478ASettingsDescription));
            OnPropertyChanged(nameof(HpPowerLineFrequencyTitle));
            OnPropertyChanged(nameof(HpPowerLineFrequencyDescription));
            OnPropertyChanged(nameof(HpCalibrationButtonText));
            OnPropertyChanged(nameof(SimulationModeTitle));
            OnPropertyChanged(nameof(SimulationModeDescription));
            OnPropertyChanged(nameof(SimulationModeStatus));
            ExecuteHpCalibrationCommand.NotifyCanExecuteChanged();
        }

        private IReadOnlyList<HpPowerLineFrequencyOption> BuildHpPowerLineFrequencyOptions()
        {
            return
            [
                new HpPowerLineFrequencyOption(HpPowerLineFrequency.Hz60, "60 Hz"),
                new HpPowerLineFrequencyOption(HpPowerLineFrequency.Hz50, "50 Hz")
            ];
        }

        private async Task ExecuteHpCalibrationAsync()
        {
            if (_instrumentConnectionService is null || !IsHpConnected)
            {
                HpCalibrationStatus = IsPtBr
                    ? "Conecte o HP 3478A antes de iniciar a calibração."
                    : "Connect the HP 3478A before starting calibration.";
                return;
            }

            try
            {
                HpCalibrationStatus = IsPtBr
                    ? "Enviando comando de calibração ao HP 3478A..."
                    : "Sending calibration command to the HP 3478A...";
                await _instrumentConnectionService.WriteAsync(InstrumentKind.Hp3478A, "C");
                HpCalibrationStatus = IsPtBr
                    ? "Comando de calibração enviado. Confirme o procedimento no instrumento e nas fontes padrão."
                    : "Calibration command sent. Confirm the procedure on the instrument and reference sources.";
            }
            catch (Exception ex)
            {
                HpCalibrationStatus = ex.Message;
            }
        }

        private void HandleConnectionStateChanged(object? sender, InstrumentConnectionStateChangedEventArgs e)
        {
            if (e.Kind != InstrumentKind.Hp3478A)
            {
                return;
            }

            DispatchToUi(() =>
            {
                OnPropertyChanged(nameof(IsHpConnected));
                ExecuteHpCalibrationCommand.NotifyCanExecuteChanged();
            });
        }

        private void SaveSettings()
        {
            _appSettingsService.Save(
                new AppSettings(
                    LocalizationService.CurrentLanguage,
                    _appThemeService.CurrentTheme,
                    _hp3478ASettingsService.PowerLineFrequency,
                    _simulationModeService.IsEnabled));
        }
    }

    public sealed record HpPowerLineFrequencyOption(HpPowerLineFrequency Value, string DisplayName);
}
