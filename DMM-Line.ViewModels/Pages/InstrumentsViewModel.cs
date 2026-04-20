using CommunityToolkit.Mvvm.Input;
using DMM_Line.Common.Instruments;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class InstrumentsViewModel : LocalizedViewModelBase
    {
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
        private string _hantekAddress;
        private string _hpAddress;
        private string _hantekStatus;
        private string _hpStatus;
        private string _hantekStatusState;
        private string _hpStatusState;
        private string? _detectedHantekResourceName;
        private string? _detectedHpResourceName;

        public InstrumentsViewModel()
            : this(new LocalizationService(), instrumentConnectionService: null)
        {
        }

        public InstrumentsViewModel(
            LocalizationService localizationService,
            IInstrumentConnectionService? instrumentConnectionService)
            : base(localizationService)
        {
            _instrumentConnectionService = instrumentConnectionService;
            _hantekAddress = T("InstrumentsHantekAddressValue");
            _hpAddress = T("InstrumentsHpAddressValue");
            _hantekStatus = T("InstrumentsHantekStatus");
            _hpStatus = T("InstrumentsHpStatus");
            _hantekStatusState = "Neutral";
            _hpStatusState = "Neutral";

            DetectHantekCommand = new AsyncRelayCommand(DetectHantekAsync);
            ConnectHantekCommand = new AsyncRelayCommand(ConnectHantekAsync);
            DisconnectHantekCommand = new AsyncRelayCommand(DisconnectHantekAsync);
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
        public string HpSummary => T("InstrumentsHpSummary");
        public string HpInterfaceLabel => T("InstrumentsHpInterfaceLabel");
        public string HpAddressLabel => T("InstrumentsHpAddressLabel");
        public string HpInterfaceValue => T("InstrumentsHpInterfaceValue");

        public IAsyncRelayCommand DetectHantekCommand { get; }
        public IAsyncRelayCommand ConnectHantekCommand { get; }
        public IAsyncRelayCommand DisconnectHantekCommand { get; }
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
                    ? "Serviço de comunicação não inicializado."
                    : "Communication service not initialized.";
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                return IsPtBr
                    ? "Informe um recurso VISA ou endereço GPIB válido."
                    : "Provide a valid VISA resource or GPIB address.";
            }

            try
            {
                string effectiveAddress = detectOnly
                    ? address.Trim()
                    : kind == InstrumentKind.HantekHdm3065
                        ? _detectedHantekResourceName ?? address.Trim()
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
                    ? "A biblioteca VISA instalada não é compatível com a arquitetura da aplicação."
                    : "The installed VISA library is not compatible with the application architecture.";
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
                    ? "Serviço de comunicação não inicializado."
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
            OnPropertyChanged(nameof(HpSummary));
            OnPropertyChanged(nameof(HpInterfaceLabel));
            OnPropertyChanged(nameof(HpAddressLabel));
            OnPropertyChanged(nameof(HpInterfaceValue));
        }
    }
}
