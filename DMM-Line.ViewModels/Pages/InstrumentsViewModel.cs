using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class InstrumentsViewModel : LocalizedViewModelBase
    {
        public InstrumentsViewModel()
            : this(new LocalizationService())
        {
        }

        public InstrumentsViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
        }

        public string Title => T("InstrumentsTitle");

        public string Subtitle => T("InstrumentsSubtitle");

        public string CardCommunicationTitle => T("InstrumentsCardCommunicationTitle");

        public string CardConnectionTitle => T("InstrumentsCardConnectionTitle");

        public string ConnectButton => T("InstrumentsCardConnectButton");

        public string DisconnectButton => T("InstrumentsCardDisconnectButton");

        public string DetectButton => T("InstrumentsCardDetectButton");

        public string ApplyButton => T("InstrumentsCardApplyButton");

        public string HantekSummary => T("InstrumentsHantekSummary");

        public string HantekInterfaceLabel => T("InstrumentsHantekInterfaceLabel");

        public string HantekAddressLabel => T("InstrumentsHantekAddressLabel");

        public string HantekInterfaceValue => T("InstrumentsHantekInterfaceValue");

        public string HantekAddressValue => T("InstrumentsHantekAddressValue");

        public string HantekStatus => T("InstrumentsHantekStatus");

        public string HantekAutoReconnect => T("InstrumentsHantekAutoReconnect");

        public string HantekValidateIdn => T("InstrumentsHantekValidateIdn");

        public string HpSummary => T("InstrumentsHpSummary");

        public string HpInterfaceLabel => T("InstrumentsHpInterfaceLabel");

        public string HpAddressLabel => T("InstrumentsHpAddressLabel");

        public string HpInterfaceValue => T("InstrumentsHpInterfaceValue");

        public string HpAddressValue => T("InstrumentsHpAddressValue");

        public string HpStatus => T("InstrumentsHpStatus");

        public string HpRemoteMode => T("InstrumentsHpRemoteMode");

        public string HpReadOnTrigger => T("InstrumentsHpReadOnTrigger");

        public string AcquisitionControlTitle => IsPtBr ? "Controle de aquisição" : "Acquisition control";

        public string AcquisitionControlSubtitle => IsPtBr
            ? "Parâmetros de leitura por multímetro para preparar a coleta antes da tela de aquisição."
            : "Reading parameters per multimeter to prepare the capture before the acquisition screen.";

        public string HantekTabTitle => "HDM3065";

        public string HpTabTitle => "HP 3478A";

        public string HantekNplcLabel => "NPLC";

        public string HantekSampleRateLabel => IsPtBr ? "Sample rate" : "Sample rate";

        public string HantekMeasurementTypeLabel => IsPtBr ? "Tipo de medição" : "Measurement type";

        public string HantekRangeLabel => IsPtBr ? "Range" : "Range";

        public string HpResolutionLabel => IsPtBr ? "Resolução" : "Resolution";

        public string HpSampleRateLabel => IsPtBr ? "Sample rate" : "Sample rate";

        public string HpMeasurementTypeLabel => IsPtBr ? "Tipo de medição" : "Measurement type";

        public string HpRangeLabel => IsPtBr ? "Range" : "Range";

        public string AcquisitionControlNote => IsPtBr
            ? "Ajuste a integração de leitura conforme o aperture desejado. Valor inicial sugerido: 10 PLC."
            : "Adjust the reading integration according to the desired aperture. Suggested initial value: 10 PLC.";

        public string StartAcquisitionButton => IsPtBr ? "Start" : "Start";

        public string PauseAcquisitionButton => IsPtBr ? "Pause" : "Pause";

        public string StopAcquisitionButton => IsPtBr ? "Stop" : "Stop";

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
            OnPropertyChanged(nameof(ApplyButton));
            OnPropertyChanged(nameof(HantekSummary));
            OnPropertyChanged(nameof(HantekInterfaceLabel));
            OnPropertyChanged(nameof(HantekAddressLabel));
            OnPropertyChanged(nameof(HantekInterfaceValue));
            OnPropertyChanged(nameof(HantekAddressValue));
            OnPropertyChanged(nameof(HantekStatus));
            OnPropertyChanged(nameof(HantekAutoReconnect));
            OnPropertyChanged(nameof(HantekValidateIdn));
            OnPropertyChanged(nameof(HpSummary));
            OnPropertyChanged(nameof(HpInterfaceLabel));
            OnPropertyChanged(nameof(HpAddressLabel));
            OnPropertyChanged(nameof(HpInterfaceValue));
            OnPropertyChanged(nameof(HpAddressValue));
            OnPropertyChanged(nameof(HpStatus));
            OnPropertyChanged(nameof(HpRemoteMode));
            OnPropertyChanged(nameof(HpReadOnTrigger));
            OnPropertyChanged(nameof(AcquisitionControlTitle));
            OnPropertyChanged(nameof(AcquisitionControlSubtitle));
            OnPropertyChanged(nameof(HantekTabTitle));
            OnPropertyChanged(nameof(HpTabTitle));
            OnPropertyChanged(nameof(HantekNplcLabel));
            OnPropertyChanged(nameof(HantekSampleRateLabel));
            OnPropertyChanged(nameof(HantekMeasurementTypeLabel));
            OnPropertyChanged(nameof(HantekRangeLabel));
            OnPropertyChanged(nameof(HpResolutionLabel));
            OnPropertyChanged(nameof(HpSampleRateLabel));
            OnPropertyChanged(nameof(HpMeasurementTypeLabel));
            OnPropertyChanged(nameof(HpRangeLabel));
            OnPropertyChanged(nameof(AcquisitionControlNote));
            OnPropertyChanged(nameof(StartAcquisitionButton));
            OnPropertyChanged(nameof(PauseAcquisitionButton));
            OnPropertyChanged(nameof(StopAcquisitionButton));
        }
    }
}
