using System.Collections.ObjectModel;
using System.Globalization;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class TestsViewModel : LocalizedViewModelBase
    {
        private AnalysisWindowRow? _selectedWindow;

        public TestsViewModel()
            : this(new LocalizationService())
        {
        }

        public TestsViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
            AnalysisWindows = new ObservableCollection<AnalysisWindowRow>();
            LoadSampleData();
            SelectedWindow = AnalysisWindows.FirstOrDefault();
        }

        public ObservableCollection<AnalysisWindowRow> AnalysisWindows { get; }

        public AnalysisWindowRow? SelectedWindow
        {
            get => _selectedWindow;
            set
            {
                if (SetProperty(ref _selectedWindow, value))
                {
                    OnPropertyChanged(nameof(SelectedWindowTitle));
                    OnPropertyChanged(nameof(SelectedWindowCursorStart));
                    OnPropertyChanged(nameof(SelectedWindowCursorEnd));
                    OnPropertyChanged(nameof(SelectedWindowSamples));
                    OnPropertyChanged(nameof(SelectedWindowAverage));
                    OnPropertyChanged(nameof(SelectedWindowDelta));
                    OnPropertyChanged(nameof(SelectedWindowNotes));
                }
            }
        }

        public string Title => IsPtBr ? "Análise" : "Analysis";

        public string Subtitle => IsPtBr
            ? "Leitura analítica da aquisição com máximos, mínimos, médias e medições entre cursores."
            : "Analytical reading of the acquisition with maxima, minima, averages, and cursor-to-cursor measurements.";

        public string FilterCardTitle => IsPtBr ? "Escopo da análise" : "Analysis scope";

        public string PeriodFilterLabel => IsPtBr ? "Período" : "Period";

        public string InstrumentFilterLabel => IsPtBr ? "Instrumento" : "Instrument";

        public string StatusFilterLabel => IsPtBr ? "Janela ativa" : "Active window";

        public string SearchFilterLabel => IsPtBr ? "Busca rápida" : "Quick search";

        public string SearchFilterPlaceholder => IsPtBr ? "Lote, DUT ou sessão" : "Batch, DUT, or session";

        public string SummaryRunsTitle => IsPtBr ? "Valor máximo" : "Maximum value";

        public string SummaryApprovedTitle => IsPtBr ? "Valor mínimo" : "Minimum value";

        public string SummarySamplesTitle => IsPtBr ? "Valor médio" : "Average value";

        public string GridCardTitle => IsPtBr ? "Janelas de cursores" : "Cursor windows";

        public string GridCardSubtitle => IsPtBr
            ? "Selecione um intervalo para revisar valores médios, delta e dispersão."
            : "Select an interval to review averages, delta, and dispersion.";

        public string ColumnCode => IsPtBr ? "Janela" : "Window";

        public string ColumnStart => IsPtBr ? "Cursor A" : "Cursor A";

        public string ColumnInstrument => IsPtBr ? "Cursor B" : "Cursor B";

        public string ColumnProfile => IsPtBr ? "Faixa analisada" : "Analyzed span";

        public string ColumnDuration => IsPtBr ? "Média" : "Average";

        public string ColumnSamples => IsPtBr ? "Delta" : "Delta";

        public string ColumnStatus => IsPtBr ? "Status" : "Status";

        public string DetailsCardTitle => IsPtBr ? "Resultado da análise" : "Analysis result";

        public string DetailsInstrumentLabel => IsPtBr ? "Cursor inicial" : "Start cursor";

        public string DetailsOperatorLabel => IsPtBr ? "Cursor final" : "End cursor";

        public string DetailsRangeLabel => IsPtBr ? "Amostras no intervalo" : "Samples in interval";

        public string DetailsRateLabel => IsPtBr ? "Valor médio" : "Average value";

        public string DetailsNotesLabel => IsPtBr ? "Observações" : "Notes";

        public string ReuseButton => IsPtBr ? "Aplicar à aquisição" : "Apply to acquisition";

        public string OpenButton => IsPtBr ? "Abrir sessão" : "Open session";

        public string ExportButton => IsPtBr ? "Exportar análise" : "Export analysis";

        public string SummaryRunsValue => $"{AnalysisWindows.Max(x => x.Maximum):0.0000} V";

        public string SummaryApprovedValue => $"{AnalysisWindows.Min(x => x.Minimum):0.0000} V";

        public string SummarySamplesValue => $"{AnalysisWindows.Average(x => x.Average):0.0000} V";

        public string SelectedWindowTitle => SelectedWindow?.Code ?? "-";

        public string SelectedWindowCursorStart => SelectedWindow?.CursorStart ?? "-";

        public string SelectedWindowCursorEnd => SelectedWindow?.CursorEnd ?? "-";

        public string SelectedWindowSamples => SelectedWindow?.SamplesInRange ?? "-";

        public string SelectedWindowAverage => SelectedWindow?.AverageValue ?? "-";

        public string SelectedWindowDelta => SelectedWindow?.DeltaValue ?? "-";

        public string SelectedWindowNotes => SelectedWindow?.Notes ?? "-";

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        protected override void OnLanguageChanged()
        {
            LoadSampleData();
            SelectedWindow = AnalysisWindows.FirstOrDefault();

            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(FilterCardTitle));
            OnPropertyChanged(nameof(PeriodFilterLabel));
            OnPropertyChanged(nameof(InstrumentFilterLabel));
            OnPropertyChanged(nameof(StatusFilterLabel));
            OnPropertyChanged(nameof(SearchFilterLabel));
            OnPropertyChanged(nameof(SearchFilterPlaceholder));
            OnPropertyChanged(nameof(SummaryRunsTitle));
            OnPropertyChanged(nameof(SummaryApprovedTitle));
            OnPropertyChanged(nameof(SummarySamplesTitle));
            OnPropertyChanged(nameof(GridCardTitle));
            OnPropertyChanged(nameof(GridCardSubtitle));
            OnPropertyChanged(nameof(ColumnCode));
            OnPropertyChanged(nameof(ColumnStart));
            OnPropertyChanged(nameof(ColumnInstrument));
            OnPropertyChanged(nameof(ColumnProfile));
            OnPropertyChanged(nameof(ColumnDuration));
            OnPropertyChanged(nameof(ColumnSamples));
            OnPropertyChanged(nameof(ColumnStatus));
            OnPropertyChanged(nameof(DetailsCardTitle));
            OnPropertyChanged(nameof(DetailsInstrumentLabel));
            OnPropertyChanged(nameof(DetailsOperatorLabel));
            OnPropertyChanged(nameof(DetailsRangeLabel));
            OnPropertyChanged(nameof(DetailsRateLabel));
            OnPropertyChanged(nameof(DetailsNotesLabel));
            OnPropertyChanged(nameof(ReuseButton));
            OnPropertyChanged(nameof(OpenButton));
            OnPropertyChanged(nameof(ExportButton));
            OnPropertyChanged(nameof(SummaryRunsValue));
            OnPropertyChanged(nameof(SummaryApprovedValue));
            OnPropertyChanged(nameof(SummarySamplesValue));
        }

        private void LoadSampleData()
        {
            AnalysisWindows.Clear();

            if (IsPtBr)
            {
                AnalysisWindows.Add(new AnalysisWindowRow("CUR-01", "00:02:10.000", "00:05:40.000", "03:30", "4,1264 V", "0,0842 V", "Estável", 4.1682, 4.0840, 4.1264, "Faixa principal da descarga com baixa dispersão."));
                AnalysisWindows.Add(new AnalysisWindowRow("CUR-02", "00:05:40.000", "00:08:00.000", "02:20", "4,0718 V", "0,0584 V", "Estável", 4.1021, 4.0437, 4.0718, "Trecho com menor ripple e menor variação ponto a ponto."));
                AnalysisWindows.Add(new AnalysisWindowRow("CUR-03", "00:08:00.000", "00:10:30.000", "02:30", "3,9986 V", "0,1315 V", "Atenção", 4.0544, 3.9229, 3.9986, "Intervalo contendo pulsos de transmissão do dispositivo IoT."));
                return;
            }

            AnalysisWindows.Add(new AnalysisWindowRow("CUR-01", "00:02:10.000", "00:05:40.000", "03:30", "4.1264 V", "0.0842 V", "Stable", 4.1682, 4.0840, 4.1264, "Main discharge region with low dispersion."));
            AnalysisWindows.Add(new AnalysisWindowRow("CUR-02", "00:05:40.000", "00:08:00.000", "02:20", "4.0718 V", "0.0584 V", "Stable", 4.1021, 4.0437, 4.0718, "Region with lower ripple and smaller point-to-point variation."));
            AnalysisWindows.Add(new AnalysisWindowRow("CUR-03", "00:08:00.000", "00:10:30.000", "02:30", "3.9986 V", "0.1315 V", "Attention", 4.0544, 3.9229, 3.9986, "Interval containing the IoT device transmission pulses."));
        }

        public sealed class AnalysisWindowRow
        {
            public AnalysisWindowRow(
                string code,
                string cursorStart,
                string cursorEnd,
                string samplesInRange,
                string averageValue,
                string deltaValue,
                string status,
                double maximum,
                double minimum,
                double average,
                string notes)
            {
                Code = code;
                CursorStart = cursorStart;
                CursorEnd = cursorEnd;
                SamplesInRange = samplesInRange;
                AverageValue = averageValue;
                DeltaValue = deltaValue;
                Status = status;
                Maximum = maximum;
                Minimum = minimum;
                Average = average;
                Notes = notes;
            }

            public string Code { get; }

            public string CursorStart { get; }

            public string CursorEnd { get; }

            public string SamplesInRange { get; }

            public string AverageValue { get; }

            public string DeltaValue { get; }

            public string Status { get; }

            public double Maximum { get; }

            public double Minimum { get; }

            public double Average { get; }

            public string Notes { get; }
        }
    }
}
