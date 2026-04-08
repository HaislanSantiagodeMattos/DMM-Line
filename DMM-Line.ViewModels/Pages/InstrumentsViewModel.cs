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

        public string ConnectionTab => IsPtBr ? "Conexão" : "Connection";

        public string MeasurementsTab => IsPtBr ? "Medições" : "Measurements";

        public string MeasurementProfilesTitle => IsPtBr ? "Perfis de medição" : "Measurement profiles";

        public string MeasurementProfilesSubtitle => IsPtBr
            ? "Ajustes base por função para preparação do instrumento antes da aquisição."
            : "Base settings by function to prepare the instrument before acquisition.";

        public string MeasurementRangeLabel => IsPtBr ? "Faixa" : "Range";

        public string MeasurementRateLabel => IsPtBr ? "Velocidade" : "Speed";

        public string MeasurementFilterLabel => IsPtBr ? "Filtro" : "Filter";

        public string MeasurementThresholdLabel => IsPtBr ? "Limiar" : "Threshold";

        public string MeasurementGateLabel => IsPtBr ? "Janela" : "Gate";

        public string MeasurementSensorLabel => IsPtBr ? "Sensor" : "Sensor";

        public string MeasurementUnitLabel => IsPtBr ? "Unidade" : "Unit";

        public string MeasurementTerminalLabel => IsPtBr ? "Terminal" : "Terminal";

        public string MeasurementVoltageDcTitle => IsPtBr ? "Tensão DC" : "DC Voltage";

        public string MeasurementVoltageAcTitle => IsPtBr ? "Tensão AC" : "AC Voltage";

        public string MeasurementCurrentDcTitle => IsPtBr ? "Corrente DC" : "DC Current";

        public string MeasurementCurrentAcTitle => IsPtBr ? "Corrente AC" : "AC Current";

        public string MeasurementResistanceTitle => IsPtBr ? "Resistência" : "Resistance";

        public string MeasurementFrequencyTitle => IsPtBr ? "Frequência" : "Frequency";

        public string MeasurementContinuityTitle => IsPtBr ? "Continuidade" : "Continuity";

        public string MeasurementTemperatureTitle => IsPtBr ? "Temperatura" : "Temperature";

        public string OptionAuto => IsPtBr ? "Auto" : "Auto";

        public string OptionFast => IsPtBr ? "Rápida" : "Fast";

        public string OptionMedium => IsPtBr ? "Média" : "Medium";

        public string OptionSlow => IsPtBr ? "Lenta" : "Slow";

        public string OptionEnabled => IsPtBr ? "Habilitado" : "Enabled";

        public string OptionDisabled => IsPtBr ? "Desabilitado" : "Disabled";

        public string OptionFront => IsPtBr ? "Frontal" : "Front";

        public string OptionRear => IsPtBr ? "Traseiro" : "Rear";

        public string OptionTypeK => "K";

        public string OptionTypeT => "T";

        public string OptionCelsius => IsPtBr ? "°C" : "°C";

        public string OptionFahrenheit => IsPtBr ? "°F" : "°F";

        public string ApplyProfilesButton => IsPtBr ? "Aplicar perfis" : "Apply profiles";

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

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
            OnPropertyChanged(nameof(ConnectionTab));
            OnPropertyChanged(nameof(MeasurementsTab));
            OnPropertyChanged(nameof(MeasurementProfilesTitle));
            OnPropertyChanged(nameof(MeasurementProfilesSubtitle));
            OnPropertyChanged(nameof(MeasurementRangeLabel));
            OnPropertyChanged(nameof(MeasurementRateLabel));
            OnPropertyChanged(nameof(MeasurementFilterLabel));
            OnPropertyChanged(nameof(MeasurementThresholdLabel));
            OnPropertyChanged(nameof(MeasurementGateLabel));
            OnPropertyChanged(nameof(MeasurementSensorLabel));
            OnPropertyChanged(nameof(MeasurementUnitLabel));
            OnPropertyChanged(nameof(MeasurementTerminalLabel));
            OnPropertyChanged(nameof(MeasurementVoltageDcTitle));
            OnPropertyChanged(nameof(MeasurementVoltageAcTitle));
            OnPropertyChanged(nameof(MeasurementCurrentDcTitle));
            OnPropertyChanged(nameof(MeasurementCurrentAcTitle));
            OnPropertyChanged(nameof(MeasurementResistanceTitle));
            OnPropertyChanged(nameof(MeasurementFrequencyTitle));
            OnPropertyChanged(nameof(MeasurementContinuityTitle));
            OnPropertyChanged(nameof(MeasurementTemperatureTitle));
            OnPropertyChanged(nameof(OptionAuto));
            OnPropertyChanged(nameof(OptionFast));
            OnPropertyChanged(nameof(OptionMedium));
            OnPropertyChanged(nameof(OptionSlow));
            OnPropertyChanged(nameof(OptionEnabled));
            OnPropertyChanged(nameof(OptionDisabled));
            OnPropertyChanged(nameof(OptionFront));
            OnPropertyChanged(nameof(OptionRear));
            OnPropertyChanged(nameof(OptionTypeK));
            OnPropertyChanged(nameof(OptionTypeT));
            OnPropertyChanged(nameof(OptionCelsius));
            OnPropertyChanged(nameof(OptionFahrenheit));
            OnPropertyChanged(nameof(ApplyProfilesButton));
        }
    }
}
