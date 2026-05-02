using CommunityToolkit.Mvvm.Input;
using DMM_Line.Common.Instruments;
using DMM_Line.ViewModels.Instruments;
using DMM_Line.ViewModels.Localization;
using DMM_Line.ViewModels.Services;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class InstrumentsViewModel : LocalizedViewModelBase
    {
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
        private readonly IAppSettingsService _appSettingsService;
        private string _hantekAddress;
        private string _ty720Address;
        private string _hpAddress;
        private string _hantekStatus;
        private string _ty720Status;
        private string _hpStatus;
        private string _hantekStatusState;
        private string _ty720StatusState;
        private string _hpStatusState;
        private string? _detectedHantekResourceName;
        private string? _detectedTy720ResourceName;
        private string? _detectedHpResourceName;

        public InstrumentsViewModel()
            : this(new LocalizationService(), instrumentConnectionService: null, new AppSettingsService())
        {
        }

        public InstrumentsViewModel(
            LocalizationService localizationService,
            IInstrumentConnectionService? instrumentConnectionService,
            IAppSettingsService appSettingsService)
            : base(localizationService)
        {
            _instrumentConnectionService = instrumentConnectionService;
            _appSettingsService = appSettingsService;
            AppSettings appSettings = _appSettingsService.Load();
            _hantekAddress = T("InstrumentsHantekAddressValue");
            _ty720Address = string.IsNullOrWhiteSpace(appSettings.Ty720SerialPort)
                ? Ty720Functions.DefaultResourceName
                : appSettings.Ty720SerialPort;
            _hpAddress = T("InstrumentsHpAddressValue");
            _hantekStatus = T("InstrumentsHantekStatus");
            _ty720Status = IsPtBr
                ? "Pronto para detectar a porta serial do TY720 e iniciar a comunicação RR."
                : "Ready to detect the TY720 serial port and start RR communication.";
            _hpStatus = T("InstrumentsHpStatus");
            _hantekStatusState = "Neutral";
            _ty720StatusState = "Neutral";
            _hpStatusState = "Neutral";

            DetectHantekCommand = new AsyncRelayCommand(DetectHantekAsync);
            ConnectHantekCommand = new AsyncRelayCommand(ConnectHantekAsync);
            DisconnectHantekCommand = new AsyncRelayCommand(DisconnectHantekAsync);
            DetectTy720Command = new AsyncRelayCommand(DetectTy720Async);
            ConnectTy720Command = new AsyncRelayCommand(ConnectTy720Async);
            DisconnectTy720Command = new AsyncRelayCommand(DisconnectTy720Async);
            DetectHpCommand = new AsyncRelayCommand(DetectHpAsync);
            ConnectHpCommand = new AsyncRelayCommand(ConnectHpAsync);
            DisconnectHpCommand = new AsyncRelayCommand(DisconnectHpAsync);
        }

        public string Title => T("InstrumentsTitle");
        public string Subtitle => T("InstrumentsSubtitle");
        public string CardCommunicationTitle => T("InstrumentsCardCommunicationTitle");
        public string CardConnectionTitle => T("InstrumentsCardConnectionTitle");
        public string ConnectButton => T("InstrumentsCardConnectButton");
        public string DisconnectButton => T("InstrumentsCardDisconnectButton");
        public string DetectButton => T("InstrumentsCardDetectButton");
        public string HantekSummary => T("InstrumentsHantekSummary");
        public string HantekInterfaceLabel => T("InstrumentsHantekInterfaceLabel");
        public string HantekAddressLabel => T("InstrumentsHantekAddressLabel");
        public string HantekInterfaceValue => T("InstrumentsHantekInterfaceValue");
        public string Ty720Summary => IsPtBr
            ? "Multímetro portátil com comunicação serial via adaptador Yokogawa 92015. A função e a faixa são definidas no painel frontal do instrumento."
            : "Handheld multimeter with serial communication through the Yokogawa 92015 adapter. Function and range are defined on the instrument front panel.";
        public string Ty720InterfaceLabel => IsPtBr ? "Interface" : "Interface";
        public string Ty720AddressLabel => IsPtBr ? "Porta serial" : "Serial port";
        public string Ty720InterfaceValue => Ty720Functions.InterfaceName;
        public string Ty720CommunicationValue => Ty720Functions.CommunicationSummary;
        public string HpSummary => T("InstrumentsHpSummary");
        public string HpInterfaceLabel => T("InstrumentsHpInterfaceLabel");
        public string HpAddressLabel => T("InstrumentsHpAddressLabel");
        public string HpInterfaceValue => T("InstrumentsHpInterfaceValue");

        public IAsyncRelayCommand DetectHantekCommand { get; }
        public IAsyncRelayCommand ConnectHantekCommand { get; }
        public IAsyncRelayCommand DisconnectHantekCommand { get; }
        public IAsyncRelayCommand DetectTy720Command { get; }
        public IAsyncRelayCommand ConnectTy720Command { get; }
        public IAsyncRelayCommand DisconnectTy720Command { get; }
        public IAsyncRelayCommand DetectHpCommand { get; }
        public IAsyncRelayCommand ConnectHpCommand { get; }
        public IAsyncRelayCommand DisconnectHpCommand { get; }

        public string HantekAddressValue
        {
            get => _hantekAddress;
            set => SetProperty(ref _hantekAddress, value);
        }

        public string HpAddressValue
        {
            get => _hpAddress;
            set => SetProperty(ref _hpAddress, value);
        }

        public string Ty720AddressValue
        {
            get => _ty720Address;
            set
            {
                if (SetProperty(ref _ty720Address, value))
                {
                    SaveTy720SerialPort(value);
                }
            }
        }

        public string HantekStatus
        {
            get => _hantekStatus;
            private set => SetProperty(ref _hantekStatus, value);
        }

        public string HpStatus
        {
            get => _hpStatus;
            private set => SetProperty(ref _hpStatus, value);
        }

        public string Ty720Status
        {
            get => _ty720Status;
            private set => SetProperty(ref _ty720Status, value);
        }

        public string HantekStatusState
        {
            get => _hantekStatusState;
            private set => SetProperty(ref _hantekStatusState, value);
        }

        public string HpStatusState
        {
            get => _hpStatusState;
            private set => SetProperty(ref _hpStatusState, value);
        }

        public string Ty720StatusState
        {
            get => _ty720StatusState;
            private set => SetProperty(ref _ty720StatusState, value);
        }

        private async Task DetectHantekAsync()
        {
            HantekStatusState = "Neutral";
            HantekStatus = IsPtBr ? "Detectando o HDM3065..." : "Detecting the HDM3065...";
            HantekStatus = await ExecuteAsync(InstrumentKind.HantekHdm3065, HantekAddressValue, detectOnly: true);
        }

        private async Task ConnectHantekAsync()
        {
            HantekStatusState = "Neutral";
            HantekStatus = IsPtBr ? "Conectando ao HDM3065..." : "Connecting to the HDM3065...";
            HantekStatus = await ExecuteAsync(InstrumentKind.HantekHdm3065, HantekAddressValue, detectOnly: false);
            HantekStatusState = _instrumentConnectionService?.IsConnected(InstrumentKind.HantekHdm3065) == true
                ? "Success"
                : "Failure";
        }

        private async Task DisconnectHantekAsync()
        {
            HantekStatus = await DisconnectAsync(
                InstrumentKind.HantekHdm3065,
                IsPtBr ? "HDM3065 desconectado." : "HDM3065 disconnected.");
            HantekStatusState = _instrumentConnectionService?.IsConnected(InstrumentKind.HantekHdm3065) == true
                ? "Failure"
                : "Neutral";
        }

        private async Task DetectHpAsync()
        {
            HpStatusState = "Neutral";
            HpStatus = IsPtBr ? "Detectando o HP 3478A..." : "Detecting the HP 3478A...";
            HpStatus = await ExecuteAsync(InstrumentKind.Hp3478A, HpAddressValue, detectOnly: true);
        }

        private async Task DetectTy720Async()
        {
            Ty720StatusState = "Neutral";
            Ty720Status = IsPtBr ? "Detectando o TY720..." : "Detecting the TY720...";
            Ty720Status = await ExecuteAsync(InstrumentKind.YokogawaTy720, Ty720AddressValue, detectOnly: true);
        }

        private async Task ConnectTy720Async()
        {
            Ty720StatusState = "Neutral";
            Ty720Status = IsPtBr ? "Conectando ao TY720..." : "Connecting to the TY720...";
            Ty720Status = await ExecuteAsync(InstrumentKind.YokogawaTy720, Ty720AddressValue, detectOnly: false);
            Ty720StatusState = _instrumentConnectionService?.IsConnected(InstrumentKind.YokogawaTy720) == true
                ? "Success"
                : "Failure";
        }

        private async Task DisconnectTy720Async()
        {
            Ty720Status = await DisconnectAsync(
                InstrumentKind.YokogawaTy720,
                IsPtBr ? "TY720 desconectado." : "TY720 disconnected.");
            Ty720StatusState = _instrumentConnectionService?.IsConnected(InstrumentKind.YokogawaTy720) == true
                ? "Failure"
                : "Neutral";
        }

        private async Task ConnectHpAsync()
        {
            HpStatusState = "Neutral";
            HpStatus = IsPtBr ? "Conectando ao HP 3478A..." : "Connecting to the HP 3478A...";
            HpStatus = await ExecuteAsync(InstrumentKind.Hp3478A, HpAddressValue, detectOnly: false);
            HpStatusState = _instrumentConnectionService?.IsConnected(InstrumentKind.Hp3478A) == true
                ? "Success"
                : "Failure";
        }

        private async Task DisconnectHpAsync()
        {
            HpStatus = await DisconnectAsync(
                InstrumentKind.Hp3478A,
                IsPtBr ? "HP 3478A desconectado." : "HP 3478A disconnected.");
            HpStatusState = _instrumentConnectionService?.IsConnected(InstrumentKind.Hp3478A) == true
                ? "Failure"
                : "Neutral";
        }

        private async Task<string> ExecuteAsync(InstrumentKind kind, string address, bool detectOnly)
        {
            if (_instrumentConnectionService is null)
            {
                return IsPtBr
                    ? "O serviço de comunicação não foi inicializado."
                    : "Communication service not initialized.";
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                return IsPtBr
                    ? kind == InstrumentKind.YokogawaTy720
                        ? "Informe uma porta serial válida, por exemplo COM3."
                        : "Informe um recurso VISA ou um endereço GPIB válido."
                    : kind == InstrumentKind.YokogawaTy720
                        ? "Provide a valid serial port such as COM3."
                        : "Provide a valid VISA resource or GPIB address.";
            }

            try
            {
                string effectiveAddress = detectOnly
                    ? address.Trim()
                    : kind == InstrumentKind.HantekHdm3065
                        ? _detectedHantekResourceName ?? address.Trim()
                        : kind == InstrumentKind.YokogawaTy720
                            ? _detectedTy720ResourceName ?? address.Trim()
                        : _detectedHpResourceName ?? address.Trim();

                InstrumentConnectionSettings settings = new(kind, effectiveAddress);
                InstrumentConnectionResult result = detectOnly
                    ? await _instrumentConnectionService.DetectAsync(settings).ConfigureAwait(false)
                    : await _instrumentConnectionService.ConnectAsync(settings).ConfigureAwait(false);

                if (result.Success && !string.IsNullOrWhiteSpace(result.ResolvedResourceName))
                {
                    if (kind == InstrumentKind.HantekHdm3065)
                    {
                        _detectedHantekResourceName = result.ResolvedResourceName;
                        HantekAddressValue = result.ResolvedResourceName;
                    }
                    else if (kind == InstrumentKind.YokogawaTy720)
                    {
                        _detectedTy720ResourceName = result.ResolvedResourceName;
                        Ty720AddressValue = result.ResolvedResourceName;
                    }
                    else
                    {
                        _detectedHpResourceName = result.ResolvedResourceName;
                        HpAddressValue = result.ResolvedResourceName;
                    }
                }

                if (!detectOnly)
                {
                    if (kind == InstrumentKind.HantekHdm3065)
                    {
                        _detectedHantekResourceName = result.ResolvedResourceName ?? _detectedHantekResourceName;
                    }
                    else if (kind == InstrumentKind.YokogawaTy720)
                    {
                        _detectedTy720ResourceName = result.ResolvedResourceName ?? _detectedTy720ResourceName;
                    }
                    else
                    {
                        _detectedHpResourceName = result.ResolvedResourceName ?? _detectedHpResourceName;
                    }
                }

                return result.Message;
            }
            catch (DllNotFoundException)
            {
                return IsPtBr
                    ? "Biblioteca VISA não encontrada. Instale um runtime VISA compatível para usar USB e GPIB."
                    : "VISA library not found. Install a compatible VISA runtime to use USB and GPIB.";
            }
            catch (BadImageFormatException)
            {
                return IsPtBr
                    ? "A biblioteca VISA instalada não é compatível com a arquitetura do aplicativo."
                    : "The installed VISA library is not compatible with the application's architecture.";
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private async Task<string> DisconnectAsync(InstrumentKind kind, string successMessage)
        {
            if (_instrumentConnectionService is null)
            {
                return IsPtBr
                    ? "O serviço de comunicação não foi inicializado."
                    : "Communication service not initialized.";
            }

            try
            {
                await _instrumentConnectionService.DisconnectAsync(kind).ConfigureAwait(false);
                return successMessage;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private void SaveTy720SerialPort(string? serialPort)
        {
            AppSettings currentSettings = _appSettingsService.Load();
            string normalizedSerialPort = string.IsNullOrWhiteSpace(serialPort)
                ? Ty720Functions.DefaultResourceName
                : serialPort.Trim();

            if (string.Equals(currentSettings.Ty720SerialPort, normalizedSerialPort, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _appSettingsService.Save(
                new AppSettings(
                    currentSettings.Language,
                    currentSettings.Theme,
                    currentSettings.Hp3478APowerLineFrequency,
                    currentSettings.SimulationModeEnabled,
                    normalizedSerialPort));
        }

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(CardCommunicationTitle));
            OnPropertyChanged(nameof(CardConnectionTitle));
            OnPropertyChanged(nameof(ConnectButton));
            OnPropertyChanged(nameof(DisconnectButton));
            OnPropertyChanged(nameof(DetectButton));
            OnPropertyChanged(nameof(HantekSummary));
            OnPropertyChanged(nameof(HantekInterfaceLabel));
            OnPropertyChanged(nameof(HantekAddressLabel));
            OnPropertyChanged(nameof(HantekInterfaceValue));
            OnPropertyChanged(nameof(Ty720Summary));
            OnPropertyChanged(nameof(Ty720InterfaceLabel));
            OnPropertyChanged(nameof(Ty720AddressLabel));
            OnPropertyChanged(nameof(Ty720InterfaceValue));
            OnPropertyChanged(nameof(Ty720CommunicationValue));
            OnPropertyChanged(nameof(HpSummary));
            OnPropertyChanged(nameof(HpInterfaceLabel));
            OnPropertyChanged(nameof(HpAddressLabel));
            OnPropertyChanged(nameof(HpInterfaceValue));
        }
    }
}
