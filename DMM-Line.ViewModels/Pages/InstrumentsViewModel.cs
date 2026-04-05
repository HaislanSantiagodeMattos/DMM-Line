using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class InstrumentsViewModel : LocalizedViewModelBase
    {
        public InstrumentsViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
        }

        public string Title => T("InstrumentsTitle");

        public string Subtitle => T("InstrumentsSubtitle");

        public string CardCommunicationTitle => T("InstrumentsCardCommunicationTitle");

        public string CardConnectionTitle => T("InstrumentsCardConnectionTitle");

        public string CardConfigurationTitle => T("InstrumentsCardConfigurationTitle");

        public string ConnectButton => T("InstrumentsCardConnectButton");

        public string DisconnectButton => T("InstrumentsCardDisconnectButton");

        public string DetectButton => T("InstrumentsCardDetectButton");

        public string ApplyButton => T("InstrumentsCardApplyButton");

        public string HantekSummary => T("InstrumentsHantekSummary");

        public string HantekInterfaceLabel => T("InstrumentsHantekInterfaceLabel");

        public string HantekAddressLabel => T("InstrumentsHantekAddressLabel");

        public string HantekRateLabel => T("InstrumentsHantekRateLabel");

        public string HantekInterfaceValue => T("InstrumentsHantekInterfaceValue");

        public string HantekAddressValue => T("InstrumentsHantekAddressValue");

        public string HantekRateValue => T("InstrumentsHantekRateValue");

        public string HantekStatus => T("InstrumentsHantekStatus");

        public string HantekAutoReconnect => T("InstrumentsHantekAutoReconnect");

        public string HantekValidateIdn => T("InstrumentsHantekValidateIdn");

        public string HpSummary => T("InstrumentsHpSummary");

        public string HpInterfaceLabel => T("InstrumentsHpInterfaceLabel");

        public string HpAddressLabel => T("InstrumentsHpAddressLabel");

        public string HpRateLabel => T("InstrumentsHpRateLabel");

        public string HpInterfaceValue => T("InstrumentsHpInterfaceValue");

        public string HpAddressValue => T("InstrumentsHpAddressValue");

        public string HpRateValue => T("InstrumentsHpRateValue");

        public string HpStatus => T("InstrumentsHpStatus");

        public string HpRemoteMode => T("InstrumentsHpRemoteMode");

        public string HpReadOnTrigger => T("InstrumentsHpReadOnTrigger");

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(CardCommunicationTitle));
            OnPropertyChanged(nameof(CardConnectionTitle));
            OnPropertyChanged(nameof(CardConfigurationTitle));
            OnPropertyChanged(nameof(ConnectButton));
            OnPropertyChanged(nameof(DisconnectButton));
            OnPropertyChanged(nameof(DetectButton));
            OnPropertyChanged(nameof(ApplyButton));
            OnPropertyChanged(nameof(HantekSummary));
            OnPropertyChanged(nameof(HantekInterfaceLabel));
            OnPropertyChanged(nameof(HantekAddressLabel));
            OnPropertyChanged(nameof(HantekRateLabel));
            OnPropertyChanged(nameof(HantekInterfaceValue));
            OnPropertyChanged(nameof(HantekAddressValue));
            OnPropertyChanged(nameof(HantekRateValue));
            OnPropertyChanged(nameof(HantekStatus));
            OnPropertyChanged(nameof(HantekAutoReconnect));
            OnPropertyChanged(nameof(HantekValidateIdn));
            OnPropertyChanged(nameof(HpSummary));
            OnPropertyChanged(nameof(HpInterfaceLabel));
            OnPropertyChanged(nameof(HpAddressLabel));
            OnPropertyChanged(nameof(HpRateLabel));
            OnPropertyChanged(nameof(HpInterfaceValue));
            OnPropertyChanged(nameof(HpAddressValue));
            OnPropertyChanged(nameof(HpRateValue));
            OnPropertyChanged(nameof(HpStatus));
            OnPropertyChanged(nameof(HpRemoteMode));
            OnPropertyChanged(nameof(HpReadOnTrigger));
        }
    }
}
