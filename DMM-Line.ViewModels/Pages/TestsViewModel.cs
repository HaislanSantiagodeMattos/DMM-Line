using System.Collections.ObjectModel;
using System.Globalization;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class TestsViewModel : LocalizedViewModelBase
    {
        private TestRunRow? _selectedTest;

        public TestsViewModel()
            : this(new LocalizationService())
        {
        }

        public TestsViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
            TestRuns = new ObservableCollection<TestRunRow>();
            LoadSampleData();
            SelectedTest = TestRuns.FirstOrDefault();
        }

        public ObservableCollection<TestRunRow> TestRuns { get; }

        public TestRunRow? SelectedTest
        {
            get => _selectedTest;
            set
            {
                if (SetProperty(ref _selectedTest, value))
                {
                    OnPropertyChanged(nameof(SelectedTestTitle));
                    OnPropertyChanged(nameof(SelectedTestInstrument));
                    OnPropertyChanged(nameof(SelectedTestOperator));
                    OnPropertyChanged(nameof(SelectedTestRange));
                    OnPropertyChanged(nameof(SelectedTestRate));
                    OnPropertyChanged(nameof(SelectedTestNotes));
                }
            }
        }

        public string Title => IsPtBr ? "Ensaios" : "Tests";

        public string Subtitle => IsPtBr
            ? "Histórico de execuções, revisão dos dados e reaproveitamento de configurações."
            : "Execution history, data review, and configuration reuse.";

        public string FilterCardTitle => IsPtBr ? "Filtros de busca" : "Search filters";

        public string PeriodFilterLabel => IsPtBr ? "Período" : "Period";

        public string InstrumentFilterLabel => IsPtBr ? "Instrumento" : "Instrument";

        public string StatusFilterLabel => IsPtBr ? "Status" : "Status";

        public string SearchFilterLabel => IsPtBr ? "Busca rápida" : "Quick search";

        public string SearchFilterPlaceholder => IsPtBr ? "Código do ensaio, operador ou lote" : "Test code, operator, or batch";

        public string SummaryRunsTitle => IsPtBr ? "Ensaios no período" : "Runs in period";

        public string SummaryApprovedTitle => IsPtBr ? "Ensaios aprovados" : "Approved runs";

        public string SummarySamplesTitle => IsPtBr ? "Amostras registradas" : "Recorded samples";

        public string GridCardTitle => IsPtBr ? "Histórico de ensaios" : "Test history";

        public string GridCardSubtitle => IsPtBr
            ? "Selecione um ensaio para revisar os parâmetros e a rastreabilidade."
            : "Select a run to review parameters and traceability.";

        public string ColumnCode => IsPtBr ? "Código" : "Code";

        public string ColumnStart => IsPtBr ? "Início" : "Start";

        public string ColumnInstrument => IsPtBr ? "Instrumento" : "Instrument";

        public string ColumnProfile => IsPtBr ? "Perfil" : "Profile";

        public string ColumnDuration => IsPtBr ? "Duração" : "Duration";

        public string ColumnSamples => IsPtBr ? "Amostras" : "Samples";

        public string ColumnStatus => IsPtBr ? "Status" : "Status";

        public string DetailsCardTitle => IsPtBr ? "Detalhes do ensaio" : "Run details";

        public string DetailsInstrumentLabel => IsPtBr ? "Instrumento" : "Instrument";

        public string DetailsOperatorLabel => IsPtBr ? "Operador" : "Operator";

        public string DetailsRangeLabel => IsPtBr ? "Faixa / função" : "Range / function";

        public string DetailsRateLabel => IsPtBr ? "Taxa de aquisição" : "Acquisition rate";

        public string DetailsNotesLabel => IsPtBr ? "Observações" : "Notes";

        public string ReuseButton => IsPtBr ? "Reutilizar configuração" : "Reuse configuration";

        public string OpenButton => IsPtBr ? "Abrir ensaio" : "Open run";

        public string ExportButton => IsPtBr ? "Exportar resumo" : "Export summary";

        public string SummaryRunsValue => $"{TestRuns.Count:00}";

        public string SummaryApprovedValue => $"{TestRuns.Count(x => x.Status == (IsPtBr ? "Aprovado" : "Approved")):00}";

        public string SummarySamplesValue => $"{TestRuns.Sum(x => x.Samples):N0}";

        public string SelectedTestTitle => SelectedTest?.Code ?? "-";

        public string SelectedTestInstrument => SelectedTest?.Instrument ?? "-";

        public string SelectedTestOperator => SelectedTest?.Operator ?? "-";

        public string SelectedTestRange => SelectedTest?.Range ?? "-";

        public string SelectedTestRate => SelectedTest?.SampleRate ?? "-";

        public string SelectedTestNotes => SelectedTest?.Notes ?? "-";

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        protected override void OnLanguageChanged()
        {
            LoadSampleData();
            SelectedTest = TestRuns.FirstOrDefault();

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
            TestRuns.Clear();

            if (IsPtBr)
            {
                TestRuns.Add(new TestRunRow("ENS-240401-001", "01/04/2026 08:30", "Hantek HDM3065", "Ciclo de descarga", "00:42:18", 3842, "Aprovado", "Carla Mendes", "10 VDC / Auto", "5 Sa/s", "Curva estável durante toda a descarga."));
                TestRuns.Add(new TestRunRow("ENS-240401-002", "01/04/2026 10:05", "HP 3478A", "Consumo em standby", "00:17:52", 1280, "Em revisão", "Marcos Luz", "1 VDC / Manual", "2 Sa/s", "Pico curto detectado aos 06 min."));
                TestRuns.Add(new TestRunRow("ENS-240402-003", "02/04/2026 14:22", "Hantek HDM3065", "Burn-in de sensor", "01:12:04", 6520, "Aprovado", "Carla Mendes", "100 Ohm / Auto", "10 Sa/s", "Leituras sem deriva térmica relevante."));
                TestRuns.Add(new TestRunRow("ENS-240403-004", "03/04/2026 09:11", "HP 3478A", "Lote piloto IoT", "00:28:40", 2140, "Reprovado", "Renato Silva", "10 VDC / Manual", "1 Sa/s", "Queda abrupta de tensão em 3 amostras consecutivas."));
                return;
            }

            TestRuns.Add(new TestRunRow("RUN-240401-001", "04/01/2026 08:30", "Hantek HDM3065", "Discharge cycle", "00:42:18", 3842, "Approved", "Carla Mendes", "10 VDC / Auto", "5 Sa/s", "Stable curve across the full discharge cycle."));
            TestRuns.Add(new TestRunRow("RUN-240401-002", "04/01/2026 10:05", "HP 3478A", "Standby consumption", "00:17:52", 1280, "Under review", "Marcos Luz", "1 VDC / Manual", "2 Sa/s", "Short peak detected at minute 06."));
            TestRuns.Add(new TestRunRow("RUN-240402-003", "04/02/2026 14:22", "Hantek HDM3065", "Sensor burn-in", "01:12:04", 6520, "Approved", "Carla Mendes", "100 Ohm / Auto", "10 Sa/s", "No relevant thermal drift observed."));
            TestRuns.Add(new TestRunRow("RUN-240403-004", "04/03/2026 09:11", "HP 3478A", "IoT pilot batch", "00:28:40", 2140, "Rejected", "Renato Silva", "10 VDC / Manual", "1 Sa/s", "Abrupt voltage drop in 3 consecutive samples."));
        }

        public sealed class TestRunRow
        {
            public TestRunRow(
                string code,
                string startAt,
                string instrument,
                string profile,
                string duration,
                int samples,
                string status,
                string @operator,
                string range,
                string sampleRate,
                string notes)
            {
                Code = code;
                StartAt = startAt;
                Instrument = instrument;
                Profile = profile;
                Duration = duration;
                Samples = samples;
                Status = status;
                Operator = @operator;
                Range = range;
                SampleRate = sampleRate;
                Notes = notes;
            }

            public string Code { get; }

            public string StartAt { get; }

            public string Instrument { get; }

            public string Profile { get; }

            public string Duration { get; }

            public int Samples { get; }

            public string Status { get; }

            public string Operator { get; }

            public string Range { get; }

            public string SampleRate { get; }

            public string Notes { get; }
        }
    }
}
