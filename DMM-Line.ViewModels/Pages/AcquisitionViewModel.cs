using System.Collections.ObjectModel;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class AcquisitionViewModel : LocalizedViewModelBase
    {
        public AcquisitionViewModel()
            : this(new LocalizationService())
        {
        }

        public AcquisitionViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
            HantekSampleRows = new ObservableCollection<AcquisitionSampleRow>();
            HpSampleRows = new ObservableCollection<AcquisitionSampleRow>();
            LoadSampleRows();
        }

        public string Title => T("AcquisitionTitle");

        public string Subtitle => T("AcquisitionSubtitle");

        public string DisplayTitle => T("AcquisitionDisplayTitle");

        public string HantekDisplayHeader => "HDM3065";

        public string HpDisplayHeader => "HP 3478A";

        public string HantekDisplayMode => T("AcquisitionDisplayMode");

        public string HpDisplayMode => "VDC";

        public string HantekDisplayRange => T("AcquisitionDisplayRange");

        public string HpDisplayRange => IsPtBr ? "30 V Range" : "30 V Range";

        public string HantekDisplayStatus => T("AcquisitionDisplayStatus");

        public string HpDisplayStatus => IsPtBr ? "Instrumento pronto" : "Instrument ready";

        public string HantekDisplayUnit => T("AcquisitionDisplayUnit");

        public string HpDisplayUnit => "V";

        public string DisplayMode => HantekDisplayMode;

        public string DisplayRange => HantekDisplayRange;

        public string DisplayStatus => HantekDisplayStatus;

        public string DisplayUnit => HantekDisplayUnit;

        public string ControlTitle => T("AcquisitionControlTitle");

        public string PeriodLabel => T("AcquisitionPeriodLabel");

        public string ElapsedLabel => T("AcquisitionElapsedLabel");

        public string SaveRawLabel => T("AcquisitionSaveRawLabel");

        public string StartButton => "Start";

        public string PauseButton => T("AcquisitionPauseButton");

        public string StopButton => "Stop";

        public string ChartTitle => T("AcquisitionChartTitle");

        public string SignalTab => T("AcquisitionSignalTab");

        public string SamplesGridTitle => IsPtBr ? "Medições coletadas" : "Collected measurements";

        public string HantekSamplesTab => "HDM3065";

        public string HpSamplesTab => "HP 3478A";

        public string SampleMeasurementColumn => IsPtBr ? "Medição" : "Measurement";

        public string SampleUnitColumn => IsPtBr ? "Unidade de medida" : "Unit";

        public string SampleDateTimeColumn => IsPtBr ? "Data e hora" : "Date and time";

        public string HantekTabTitle => "HDM3065";

        public string HpTabTitle => "HP 3478A";

        public string HantekNplcLabel => "NPLC";

        public string HantekSampleRateLabel => "Sample rate";

        public string HantekMeasurementTypeLabel => IsPtBr ? "Tipo de medição" : "Measurement type";

        public string HantekRangeLabel => "Range";

        public string HpResolutionLabel => IsPtBr ? "Resolução" : "Resolution";

        public string HpSampleRateLabel => "Sample rate";

        public string HpMeasurementTypeLabel => IsPtBr ? "Tipo de medição" : "Measurement type";

        public string HpRangeLabel => "Range";

        public string AcquisitionControlNote => IsPtBr
            ? "Ajuste a integração de leitura conforme o aperture desejado. Valor inicial sugerido: 10 PLC."
            : "Adjust the reading integration according to the desired aperture. Suggested initial value: 10 PLC.";

        public string HantekDisplayValue => "100.086";

        public string HpDisplayValue => "100.214";

        public string DisplayValue => HantekDisplayValue;

        public string PeriodValue => "00:30:00";

        public string ElapsedValue => "00:12:43";

        public ObservableCollection<AcquisitionSampleRow> HantekSampleRows { get; }

        public ObservableCollection<AcquisitionSampleRow> HpSampleRows { get; }

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(DisplayTitle));
            OnPropertyChanged(nameof(HantekDisplayHeader));
            OnPropertyChanged(nameof(HpDisplayHeader));
            OnPropertyChanged(nameof(HantekDisplayMode));
            OnPropertyChanged(nameof(HpDisplayMode));
            OnPropertyChanged(nameof(HantekDisplayRange));
            OnPropertyChanged(nameof(HpDisplayRange));
            OnPropertyChanged(nameof(HantekDisplayStatus));
            OnPropertyChanged(nameof(HpDisplayStatus));
            OnPropertyChanged(nameof(HantekDisplayUnit));
            OnPropertyChanged(nameof(HpDisplayUnit));
            OnPropertyChanged(nameof(ControlTitle));
            OnPropertyChanged(nameof(PeriodLabel));
            OnPropertyChanged(nameof(ElapsedLabel));
            OnPropertyChanged(nameof(SaveRawLabel));
            OnPropertyChanged(nameof(StartButton));
            OnPropertyChanged(nameof(PauseButton));
            OnPropertyChanged(nameof(StopButton));
            OnPropertyChanged(nameof(ChartTitle));
            OnPropertyChanged(nameof(SignalTab));
            OnPropertyChanged(nameof(SamplesGridTitle));
            OnPropertyChanged(nameof(HantekSamplesTab));
            OnPropertyChanged(nameof(HpSamplesTab));
            OnPropertyChanged(nameof(SampleMeasurementColumn));
            OnPropertyChanged(nameof(SampleUnitColumn));
            OnPropertyChanged(nameof(SampleDateTimeColumn));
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
            OnPropertyChanged(nameof(HantekDisplayValue));
            OnPropertyChanged(nameof(HpDisplayValue));

            LoadSampleRows();
        }

        private void LoadSampleRows()
        {
            HantekSampleRows.Clear();
            HpSampleRows.Clear();

            HantekSampleRows.Add(new AcquisitionSampleRow("4.1982", "V", "2026-04-05 14:12:31.140"));
            HantekSampleRows.Add(new AcquisitionSampleRow("4.1978", "V", "2026-04-05 14:12:31.340"));
            HantekSampleRows.Add(new AcquisitionSampleRow("4.1969", "V", "2026-04-05 14:12:31.540"));
            HantekSampleRows.Add(new AcquisitionSampleRow("4.1951", "V", "2026-04-05 14:12:31.740"));
            HantekSampleRows.Add(new AcquisitionSampleRow("4.1948", "V", "2026-04-05 14:12:31.940"));

            HpSampleRows.Add(new AcquisitionSampleRow("4.2041", "V", "2026-04-05 14:12:31.220"));
            HpSampleRows.Add(new AcquisitionSampleRow("4.2035", "V", "2026-04-05 14:12:31.620"));
            HpSampleRows.Add(new AcquisitionSampleRow("4.2028", "V", "2026-04-05 14:12:32.020"));
            HpSampleRows.Add(new AcquisitionSampleRow("4.2019", "V", "2026-04-05 14:12:32.420"));
            HpSampleRows.Add(new AcquisitionSampleRow("4.2011", "V", "2026-04-05 14:12:32.820"));
        }

        public sealed class AcquisitionSampleRow
        {
            public AcquisitionSampleRow(string measurement, string unit, string sampleDateTime)
            {
                Measurement = measurement;
                Unit = unit;
                SampleDateTime = sampleDateTime;
            }

            public string Measurement { get; }

            public string Unit { get; }

            public string SampleDateTime { get; }
        }
    }
}
