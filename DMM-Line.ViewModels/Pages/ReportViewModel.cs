using System.Collections.ObjectModel;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class ReportViewModel : LocalizedViewModelBase
    {
        private ReportRow? _selectedReport;

        public ReportViewModel()
            : this(new LocalizationService())
        {
        }

        public ReportViewModel(LocalizationService localizationService)
            : base(localizationService)
        {
            Reports = new ObservableCollection<ReportRow>();
            LoadSampleData();
            SelectedReport = Reports.FirstOrDefault();
        }

        public ObservableCollection<ReportRow> Reports { get; }

        public ReportRow? SelectedReport
        {
            get => _selectedReport;
            set
            {
                if (SetProperty(ref _selectedReport, value))
                {
                    OnPropertyChanged(nameof(SelectedReportTitle));
                    OnPropertyChanged(nameof(SelectedReportInstrument));
                    OnPropertyChanged(nameof(SelectedReportPeriod));
                    OnPropertyChanged(nameof(SelectedReportFormat));
                    OnPropertyChanged(nameof(SelectedReportDestination));
                    OnPropertyChanged(nameof(SelectedReportNotes));
                    OnPropertyChanged(nameof(PreviewBody));
                }
            }
        }

        public string Title => IsPtBr ? "Relatórios" : "Reports";

        public string Subtitle => IsPtBr
            ? "Emissão, revisão e exportação de relatórios consolidados dos ensaios realizados."
            : "Generate, review, and export consolidated reports from completed runs.";

        public string FilterCardTitle => IsPtBr ? "Filtros de emissão" : "Report filters";

        public string PeriodFilterLabel => IsPtBr ? "Período" : "Period";

        public string InstrumentFilterLabel => IsPtBr ? "Instrumento" : "Instrument";

        public string TemplateFilterLabel => IsPtBr ? "Modelo" : "Template";

        public string DestinationFilterLabel => IsPtBr ? "Destino" : "Destination";

        public string SummaryPendingTitle => IsPtBr ? "Pendentes de emissão" : "Pending generation";

        public string SummaryGeneratedTitle => IsPtBr ? "Gerados hoje" : "Generated today";

        public string SummaryExportsTitle => IsPtBr ? "Exportações no período" : "Exports in period";

        public string SummaryPendingValue => $"{Reports.Count(x => x.Status == (IsPtBr ? "Pendente" : "Pending")):00}";

        public string SummaryGeneratedValue => $"{Reports.Count(x => x.Status == (IsPtBr ? "Emitido" : "Generated")):00}";

        public string SummaryExportsValue => $"{Reports.Sum(x => x.Exports):00}";

        public string GridCardTitle => IsPtBr ? "Fila de relatórios" : "Report queue";

        public string GridCardSubtitle => IsPtBr
            ? "Selecione um relatório para revisar o escopo, o destino e o formato de saída."
            : "Select a report to review scope, destination, and output format.";

        public string ColumnCode => IsPtBr ? "Código" : "Code";

        public string ColumnReference => IsPtBr ? "Referência" : "Reference";

        public string ColumnInstrument => IsPtBr ? "Instrumento" : "Instrument";

        public string ColumnTemplate => IsPtBr ? "Modelo" : "Template";

        public string ColumnFormat => IsPtBr ? "Formato" : "Format";

        public string ColumnStatus => IsPtBr ? "Status" : "Status";

        public string ColumnExports => IsPtBr ? "Envios" : "Exports";

        public string DetailCardTitle => IsPtBr ? "Composição do relatório" : "Report composition";

        public string DetailInstrumentLabel => IsPtBr ? "Instrumento" : "Instrument";

        public string DetailPeriodLabel => IsPtBr ? "Período" : "Period";

        public string DetailFormatLabel => IsPtBr ? "Formato" : "Format";

        public string DetailDestinationLabel => IsPtBr ? "Destino" : "Destination";

        public string DetailNotesLabel => IsPtBr ? "Conteúdo previsto" : "Planned content";

        public string PreviewCardTitle => IsPtBr ? "Pré-visualização textual" : "Text preview";

        public string PreviewCardSubtitle => IsPtBr
            ? "Resumo do que será consolidado na emissão atual."
            : "Summary of what will be consolidated in the current output.";

        public string GenerateButton => IsPtBr ? "Gerar relatório" : "Generate report";

        public string ExportPdfButton => IsPtBr ? "Exportar PDF" : "Export PDF";

        public string ExportCsvButton => IsPtBr ? "Exportar CSV" : "Export CSV";

        public string OpenFolderButton => IsPtBr ? "Abrir pasta" : "Open folder";

        public string SelectedReportTitle => SelectedReport?.Code ?? "-";

        public string SelectedReportInstrument => SelectedReport?.Instrument ?? "-";

        public string SelectedReportPeriod => SelectedReport?.ReferencePeriod ?? "-";

        public string SelectedReportFormat => SelectedReport?.Format ?? "-";

        public string SelectedReportDestination => SelectedReport?.Destination ?? "-";

        public string SelectedReportNotes => SelectedReport?.Notes ?? "-";

        public string PreviewBody => SelectedReport?.Preview ?? "-";

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        protected override void OnLanguageChanged()
        {
            LoadSampleData();
            SelectedReport = Reports.FirstOrDefault();

            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(FilterCardTitle));
            OnPropertyChanged(nameof(PeriodFilterLabel));
            OnPropertyChanged(nameof(InstrumentFilterLabel));
            OnPropertyChanged(nameof(TemplateFilterLabel));
            OnPropertyChanged(nameof(DestinationFilterLabel));
            OnPropertyChanged(nameof(SummaryPendingTitle));
            OnPropertyChanged(nameof(SummaryGeneratedTitle));
            OnPropertyChanged(nameof(SummaryExportsTitle));
            OnPropertyChanged(nameof(SummaryPendingValue));
            OnPropertyChanged(nameof(SummaryGeneratedValue));
            OnPropertyChanged(nameof(SummaryExportsValue));
            OnPropertyChanged(nameof(GridCardTitle));
            OnPropertyChanged(nameof(GridCardSubtitle));
            OnPropertyChanged(nameof(ColumnCode));
            OnPropertyChanged(nameof(ColumnReference));
            OnPropertyChanged(nameof(ColumnInstrument));
            OnPropertyChanged(nameof(ColumnTemplate));
            OnPropertyChanged(nameof(ColumnFormat));
            OnPropertyChanged(nameof(ColumnStatus));
            OnPropertyChanged(nameof(ColumnExports));
            OnPropertyChanged(nameof(DetailCardTitle));
            OnPropertyChanged(nameof(DetailInstrumentLabel));
            OnPropertyChanged(nameof(DetailPeriodLabel));
            OnPropertyChanged(nameof(DetailFormatLabel));
            OnPropertyChanged(nameof(DetailDestinationLabel));
            OnPropertyChanged(nameof(DetailNotesLabel));
            OnPropertyChanged(nameof(PreviewCardTitle));
            OnPropertyChanged(nameof(PreviewCardSubtitle));
            OnPropertyChanged(nameof(GenerateButton));
            OnPropertyChanged(nameof(ExportPdfButton));
            OnPropertyChanged(nameof(ExportCsvButton));
            OnPropertyChanged(nameof(OpenFolderButton));
        }

        private void LoadSampleData()
        {
            Reports.Clear();

            if (IsPtBr)
            {
                Reports.Add(new ReportRow("REL-240401-001", "ENS-240401-001", "Hantek HDM3065", "Resumo de descarga", "PDF", "Pendente", 0, "01/04/2026", @"C:\DMM-Line\Relatorios\Abril", "Curvas, estatísticas e rastreabilidade do lote A17.", "Inclui gráficos de tensão, tabela de máximos e mínimos, carimbo de data, identificação do operador e observações de aprovação."));
                Reports.Add(new ReportRow("REL-240401-002", "ENS-240401-002", "HP 3478A", "Consumo em standby", "PDF + CSV", "Emitido", 2, "01/04/2026", @"C:\DMM-Line\Relatorios\Abril", "Resumo técnico do ensaio de baixo consumo e anexo de amostras.", "Inclui resumo executivo, série temporal completa, histograma e exportação CSV para análise externa."));
                Reports.Add(new ReportRow("REL-240402-003", "ENS-240402-003", "Hantek HDM3065", "Burn-in de sensor", "PDF", "Pendente", 0, "02/04/2026", @"C:\DMM-Line\Relatorios\Abril", "Relatório de estabilidade térmica durante o burn-in.", "Inclui janela do ensaio, consolidação estatística por etapa e critérios de aprovação do laboratório."));
                Reports.Add(new ReportRow("REL-240403-004", "ENS-240403-004", "HP 3478A", "Lote piloto IoT", "CSV", "Emitido", 1, "03/04/2026", @"C:\DMM-Line\Relatorios\Abril", "Exportação direta dos dados do lote piloto para análise comparativa.", "Inclui planilha com amostras, marcação dos pontos reprovados e referências cruzadas com o identificador do lote."));
                return;
            }

            Reports.Add(new ReportRow("REP-240401-001", "RUN-240401-001", "Hantek HDM3065", "Discharge summary", "PDF", "Pending", 0, "04/01/2026", @"C:\DMM-Line\Reports\April", "Curves, statistics, and traceability for batch A17.", "Includes voltage charts, min/max table, timestamp, operator identification, and approval notes."));
            Reports.Add(new ReportRow("REP-240401-002", "RUN-240401-002", "HP 3478A", "Standby consumption", "PDF + CSV", "Generated", 2, "04/01/2026", @"C:\DMM-Line\Reports\April", "Technical summary of the low-power run plus sample attachment.", "Includes executive summary, full time series, histogram, and CSV export for external analysis."));
            Reports.Add(new ReportRow("REP-240402-003", "RUN-240402-003", "Hantek HDM3065", "Sensor burn-in", "PDF", "Pending", 0, "04/02/2026", @"C:\DMM-Line\Reports\April", "Thermal stability report during burn-in.", "Includes run window, step-by-step statistics, and lab approval criteria."));
            Reports.Add(new ReportRow("REP-240403-004", "RUN-240403-004", "HP 3478A", "IoT pilot batch", "CSV", "Generated", 1, "04/03/2026", @"C:\DMM-Line\Reports\April", "Direct export of pilot batch data for comparative analysis.", "Includes sample spreadsheet, rejected-point tagging, and cross-reference with the batch identifier."));
        }

        public sealed class ReportRow
        {
            public ReportRow(
                string code,
                string reference,
                string instrument,
                string template,
                string format,
                string status,
                int exports,
                string referencePeriod,
                string destination,
                string notes,
                string preview)
            {
                Code = code;
                Reference = reference;
                Instrument = instrument;
                Template = template;
                Format = format;
                Status = status;
                Exports = exports;
                ReferencePeriod = referencePeriod;
                Destination = destination;
                Notes = notes;
                Preview = preview;
            }

            public string Code { get; }

            public string Reference { get; }

            public string Instrument { get; }

            public string Template { get; }

            public string Format { get; }

            public string Status { get; }

            public int Exports { get; }

            public string ReferencePeriod { get; }

            public string Destination { get; }

            public string Notes { get; }

            public string Preview { get; }
        }
    }
}
