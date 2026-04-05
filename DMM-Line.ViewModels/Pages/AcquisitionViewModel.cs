using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class AcquisitionViewModel : LocalizedViewModelBase
    {
        public AcquisitionViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
        }

        public string Title => T("AcquisitionTitle");

        public string Subtitle => T("AcquisitionSubtitle");

        public string DisplayTitle => T("AcquisitionDisplayTitle");

        public string DisplayMode => T("AcquisitionDisplayMode");

        public string DisplayRange => T("AcquisitionDisplayRange");

        public string DisplayStatus => T("AcquisitionDisplayStatus");

        public string DisplayUnit => T("AcquisitionDisplayUnit");

        public string MeterConfigTitle => T("AcquisitionMeterConfigTitle");

        public string FunctionLabel => T("AcquisitionFunctionLabel");

        public string RangeLabel => T("AcquisitionRangeLabel");

        public string NplcLabel => T("AcquisitionNplcLabel");

        public string TriggerLabel => T("AcquisitionTriggerLabel");

        public string AutoZeroLabel => T("AcquisitionAutoZeroLabel");

        public string ApplyConfigButton => T("AcquisitionApplyConfigButton");

        public string SingleReadButton => T("AcquisitionSingleReadButton");

        public string StartButton => T("AcquisitionStartButton");

        public string FunctionVoltageDc => T("AcquisitionFunctionVoltageDc");

        public string FunctionVoltageAc => T("AcquisitionFunctionVoltageAc");

        public string FunctionResistance => T("AcquisitionFunctionResistance");

        public string FunctionCurrentDc => T("AcquisitionFunctionCurrentDc");

        public string RangeAuto => T("AcquisitionRangeAuto");

        public string NplcDefault => T("AcquisitionNplcDefault");

        public string TriggerImmediate => T("AcquisitionTriggerImmediate");

        public string TriggerExternal => T("AcquisitionTriggerExternal");

        public string ControlTitle => T("AcquisitionControlTitle");

        public string PeriodLabel => T("AcquisitionPeriodLabel");

        public string SamplingLabel => T("AcquisitionSamplingLabel");

        public string ElapsedLabel => T("AcquisitionElapsedLabel");

        public string SamplesLabel => T("AcquisitionSamplesLabel");

        public string SaveRawLabel => T("AcquisitionSaveRawLabel");

        public string HistogramLabel => T("AcquisitionHistogramLabel");

        public string PauseButton => T("AcquisitionPauseButton");

        public string StopButton => T("AcquisitionStopButton");

        public string ChartTitle => T("AcquisitionChartTitle");

        public string ChartSubtitle => T("AcquisitionChartSubtitle");

        public string SignalTab => T("AcquisitionSignalTab");

        public string HistogramTab => T("AcquisitionHistogramTab");

        public string PlotPlaceholder => T("AcquisitionPlotPlaceholder");

        public string HistogramPlaceholder => T("AcquisitionHistogramPlaceholder");

        public string DisplayValue => "100.086";

        public string PeriodValue => "00:30:00";

        public string SamplingValue => "5 Sa/s";

        public string ElapsedValue => "00:12:43";

        public string SamplesValue => "003842";

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(DisplayTitle));
            OnPropertyChanged(nameof(DisplayMode));
            OnPropertyChanged(nameof(DisplayRange));
            OnPropertyChanged(nameof(DisplayStatus));
            OnPropertyChanged(nameof(DisplayUnit));
            OnPropertyChanged(nameof(MeterConfigTitle));
            OnPropertyChanged(nameof(FunctionLabel));
            OnPropertyChanged(nameof(RangeLabel));
            OnPropertyChanged(nameof(NplcLabel));
            OnPropertyChanged(nameof(TriggerLabel));
            OnPropertyChanged(nameof(AutoZeroLabel));
            OnPropertyChanged(nameof(ApplyConfigButton));
            OnPropertyChanged(nameof(SingleReadButton));
            OnPropertyChanged(nameof(StartButton));
            OnPropertyChanged(nameof(FunctionVoltageDc));
            OnPropertyChanged(nameof(FunctionVoltageAc));
            OnPropertyChanged(nameof(FunctionResistance));
            OnPropertyChanged(nameof(FunctionCurrentDc));
            OnPropertyChanged(nameof(RangeAuto));
            OnPropertyChanged(nameof(NplcDefault));
            OnPropertyChanged(nameof(TriggerImmediate));
            OnPropertyChanged(nameof(TriggerExternal));
            OnPropertyChanged(nameof(ControlTitle));
            OnPropertyChanged(nameof(PeriodLabel));
            OnPropertyChanged(nameof(SamplingLabel));
            OnPropertyChanged(nameof(ElapsedLabel));
            OnPropertyChanged(nameof(SamplesLabel));
            OnPropertyChanged(nameof(SaveRawLabel));
            OnPropertyChanged(nameof(HistogramLabel));
            OnPropertyChanged(nameof(PauseButton));
            OnPropertyChanged(nameof(StopButton));
            OnPropertyChanged(nameof(ChartTitle));
            OnPropertyChanged(nameof(ChartSubtitle));
            OnPropertyChanged(nameof(SignalTab));
            OnPropertyChanged(nameof(HistogramTab));
            OnPropertyChanged(nameof(PlotPlaceholder));
            OnPropertyChanged(nameof(HistogramPlaceholder));
        }
    }
}
