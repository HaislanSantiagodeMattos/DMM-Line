using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.Input;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Measurements;
using DMM_Line.Common.Tests;
using DMM_Line.Common.Workspace;
using DMM_Line.ViewModels.Formatting;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed partial class AnalysisViewModel : LocalizedViewModelBase
    {
        private readonly IAcquisitionAnalysisService? _analysisService;
        private readonly AcquisitionViewModel? _acquisitionViewModel;
        private readonly IWorkspaceFileService? _workspaceFileService;
        private readonly IUserDialogService? _userDialogService;
        private readonly IShellLauncherService? _shellLauncherService;
        private AcquisitionAnalysisDocument? _document;
        private AnalysisWindowRow? _selectedWindow;
        private string? _selectedPeriodFilter;
        private string? _selectedInstrumentFilter;
        private string? _selectedStatusFilter;
        private string _searchFilterText = string.Empty;
        private string _loadedSessionName = string.Empty;
        private string _loadedSessionDetails = string.Empty;
        private string _statusMessage = string.Empty;
        private string _summaryMaximumValue = "-";
        private string _summaryMinimumValue = "-";
        private string _summaryAverageValue = "-";
        private string _summaryStdDevValue = "-";
        private string _summaryOutlierValue = "-";
        private string _summaryExtraTitle = string.Empty;
        private string _summaryExtraValue = "-";
        private string _sessionDescription = string.Empty;
        private bool _isExporting;
        private bool _hasJointAnalysis;
        private DerivedQuantityOption? _selectedDerivedQuantity;
        private double? _manualScopeStart;
        private double? _manualScopeEnd;
        private MeasurementSelectionResult? _hantekMeasurementSelection;
        private MeasurementSelectionResult? _ty720MeasurementSelection;
        private MeasurementSelectionResult? _hpMeasurementSelection;

        public AnalysisViewModel()
            : this(new LocalizationService(), analysisService: null, acquisitionViewModel: null, workspaceFileService: null, userDialogService: null, shellLauncherService: null)
        {
        }

        public AnalysisViewModel(
            LocalizationService localizationService,
            IAcquisitionAnalysisService? analysisService,
            AcquisitionViewModel? acquisitionViewModel,
            IWorkspaceFileService? workspaceFileService,
            IUserDialogService? userDialogService,
            IShellLauncherService? shellLauncherService)
            : base(localizationService)
        {
            _analysisService = analysisService;
            _acquisitionViewModel = acquisitionViewModel;
            _workspaceFileService = workspaceFileService;
            _userDialogService = userDialogService;
            _shellLauncherService = shellLauncherService;

            AnalysisWindows = [];
            StageSummaries = [];
            JointMetrics = [];
            HantekMeasurementRows = [];
            Ty720MeasurementRows = [];
            HpMeasurementRows = [];
            DerivedQuantityOptions = [];
            PeriodFilterOptions = [];
            InstrumentFilterOptions = [];
            StatusFilterOptions = [];

            RebuildFilterOptions();
            SetEmptyState();
            OpenSessionCommand = new AsyncRelayCommand(OpenSessionAsync);
        }

        public event EventHandler? SessionLoaded;

        public ObservableCollection<AnalysisWindowRow> AnalysisWindows { get; }
        public ObservableCollection<StageSummaryRow> StageSummaries { get; }
        public ObservableCollection<MetricRow> JointMetrics { get; }
        public ObservableCollection<MeasurementGridRow> HantekMeasurementRows { get; }
        public ObservableCollection<MeasurementGridRow> Ty720MeasurementRows { get; }
        public ObservableCollection<MeasurementGridRow> HpMeasurementRows { get; }
        public ObservableCollection<DerivedQuantityOption> DerivedQuantityOptions { get; }
        public ObservableCollection<string> PeriodFilterOptions { get; }
        public ObservableCollection<string> InstrumentFilterOptions { get; }
        public ObservableCollection<string> StatusFilterOptions { get; }
        public IAsyncRelayCommand OpenSessionCommand { get; }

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

        public string? SelectedPeriodFilter
        {
            get => _selectedPeriodFilter;
            set
            {
                if (SetProperty(ref _selectedPeriodFilter, value))
                {
                    RefreshAnalysis();
                }
            }
        }

        public string? SelectedInstrumentFilter
        {
            get => _selectedInstrumentFilter;
            set
            {
                if (SetProperty(ref _selectedInstrumentFilter, value))
                {
                    _manualScopeStart = null;
                    _manualScopeEnd = null;
                    RefreshAnalysis();
                }
            }
        }

        public string? SelectedStatusFilter
        {
            get => _selectedStatusFilter;
            set
            {
                if (SetProperty(ref _selectedStatusFilter, value))
                {
                    RefreshAnalysis();
                }
            }
        }

        public string SearchFilterText
        {
            get => _searchFilterText;
            set
            {
                if (SetProperty(ref _searchFilterText, value))
                {
                    RefreshAnalysis();
                }
            }
        }

        public string SessionDescription
        {
            get => _sessionDescription;
            set
            {
                if (SetProperty(ref _sessionDescription, value))
                {
                    OnPropertyChanged(nameof(SessionDescriptionDisplay));
                }
            }
        }

        public string SessionDescriptionDisplay => string.IsNullOrWhiteSpace(SessionDescription)
            ? "-"
            : SessionDescription;

        public DerivedQuantityOption? SelectedDerivedQuantity
        {
            get => _selectedDerivedQuantity;
            set
            {
                if (SetProperty(ref _selectedDerivedQuantity, value))
                {
                    SummaryExtraTitle = DerivedQuantityLabel;
                    SummaryExtraValue = value?.Label ?? "-";
                    OnPropertyChanged(nameof(HasSelectedDerivedQuantity));
                }
            }
        }

        public string Title => IsPtBr ? "Análise" : "Analysis";
        public string Subtitle => IsPtBr
            ? "Análise do ensaio com estatísticas, cursores, histogramas, etapas e correlação entre instrumentos."
            : "Analytical review of the test with statistics, cursor windows, histograms, stages, and cross-instrument correlation.";
        public string FilterCardTitle => IsPtBr ? "Escopo da análise" : "Analysis scope";
        public string PeriodFilterLabel => IsPtBr ? "Período" : "Period";
        public string InstrumentFilterLabel => IsPtBr ? "Instrumento" : "Instrument";
        public string StatusFilterLabel => IsPtBr ? "Status da janela" : "Window status";
        public string SearchFilterLabel => IsPtBr ? "Pesquisa rápida" : "Quick filter";
        public string SearchFilterPlaceholder => IsPtBr ? "Filtre por observação, função ou instrumento" : "Filter by notes, function, or instrument";
        public string SummaryMaximumTitle => IsPtBr ? "Valor máximo" : "Maximum value";
        public string SummaryMinimumTitle => IsPtBr ? "Valor mínimo" : "Minimum value";
        public string SummaryAverageTitle => IsPtBr ? "Valor médio" : "Average value";
        public string SummaryStdDevTitle => IsPtBr ? "Desvio padrão" : "Standard deviation";
        public string SummaryMaximumToolTip => IsPtBr
            ? "Maior valor numérico encontrado no intervalo analisado."
            : "Highest numeric value found in the analyzed interval.";
        public string SummaryMinimumToolTip => IsPtBr
            ? "Menor valor numérico encontrado no intervalo analisado."
            : "Lowest numeric value found in the analyzed interval.";
        public string SummaryAverageToolTip => IsPtBr
            ? "Média aritmética dos valores no intervalo analisado."
            : "Arithmetic mean of values in the analyzed interval.";
        public string SummaryStdDevToolTip => IsPtBr
            ? "Medida de dispersão dos valores em torno da média."
            : "Measure of how values spread around the mean.";
        public string DerivedQuantityToolTip => IsPtBr
            ? "Seleciona a grandeza calculada a partir das medições conjuntas dos dois multímetros."
            : "Selects the quantity calculated from the joint measurements of both multimeters.";
        public string SummaryTestDateToolTip => IsPtBr
            ? "Data e hora da primeira amostra registrada no ensaio."
            : "Date and time of the first sample recorded in the test.";
        public string SummaryOutlierTitle => IsPtBr ? "Pontos rejeitados" : "Rejected points";
        public string GridCardTitle => IsPtBr ? "Janelas de cursores" : "Cursor windows";
        public string GridCardSubtitle => IsPtBr
            ? "Janelas calculadas automaticamente a partir do período filtrado."
            : "Windows calculated automatically from the filtered period.";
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
        public string LoadedSessionTitle => IsPtBr ? "Ensaio carregado" : "Loaded test";
        public string LoadedSessionName => FormatLoadedSessionName(_loadedSessionName);
        public string LoadedSessionFileName => _loadedSessionName;
        public string LoadedSessionDetails => _loadedSessionDetails;
        public string LoadedSessionNameTitle => IsPtBr ? "Arquivo .dmm" : ".dmm file";
        public string SummaryTestDateTitle => IsPtBr ? "Data e hora do teste" : "Test date and time";
        public string SummaryTestDateValue => BuildTestDateValue();
        public string DerivedQuantityLabel => IsPtBr ? "Grandeza derivada" : "Derived quantity";
        public string TestDescriptionTabTitle => IsPtBr ? "Descrição do ensaio" : "Test description";
        public string TestDescriptionSubtitle => IsPtBr ? "Descreva o ensaio realizado" : "Describe the test performed";
        public string OverviewTabTitle => IsPtBr ? "Visão geral" : "Overview";
        public string StagesTabTitle => IsPtBr ? "Etapas" : "Stages";
        public string JointTabTitle => IsPtBr ? "Análise conjunta" : "Joint analysis";
        public string PlotCardTitle => IsPtBr ? "Série temporal" : "Time series";
        public string HistogramCardTitle => IsPtBr ? "Histograma" : "Histogram";
        public string PlotEmptyMessage => IsPtBr ? "Abra um arquivo .dmm para exibir a série temporal." : "Open a .dmm file to display the time series.";
        public string StageGridTitle => IsPtBr ? "Resumo por etapa" : "Stage summary";
        public string JointGridTitle => IsPtBr ? "Métricas sincronizadas e derivadas" : "Synchronized and derived metrics";
        public string SessionStatusLabel => IsPtBr ? "Resumo" : "Summary";
        public string ReuseButton => IsPtBr ? "Aplicar à aquisição" : "Apply to acquisition";
        public string OpenButton => IsPtBr ? "Abrir ensaio" : "Open test";
        public string ExportButton => IsPtBr ? "Exportar análise" : "Export analysis";
        public string StatusMessage => _statusMessage;
        public string TimeSeriesTabTitle => IsPtBr ? "Série temporal" : "Time series";
        public string DerivedTimeSeriesTabTitle => IsPtBr ? "Série derivada" : "Derived time series";
        public string DerivedStatisticsTabTitle => IsPtBr ? "Estatísticas derivadas" : "Derived statistics";
        public string HantekHistogramTabTitle => IsPtBr ? "Estatísticas HDM3065" : "HDM3065 statistics";
        public string Ty720HistogramTabTitle => IsPtBr ? "Estatísticas TY720" : "TY720 statistics";
        public string HpHistogramTabTitle => IsPtBr ? "Estatísticas HP 3478A" : "HP 3478A statistics";
        public string HantekMeasurementsTabTitle => IsPtBr ? "Medições HDM3065" : "HDM3065 measurements";
        public string Ty720MeasurementsTabTitle => IsPtBr ? "Medições TY720" : "TY720 measurements";
        public string HpMeasurementsTabTitle => IsPtBr ? "Medições HP 3478A" : "HP 3478A measurements";
        public string MeasurementsGridTitle => IsPtBr ? "Medições carregadas" : "Loaded measurements";
        public string MeasurementsColumnElapsed => IsPtBr ? "Tempo (s)" : "Time (s)";
        public string MeasurementsColumnMeasurement => IsPtBr ? "Medição" : "Measurement";
        public string MeasurementsColumnUnit => IsPtBr ? "Unidade" : "Unit";
        public string MeasurementsColumnTimestamp => IsPtBr ? "Data e hora" : "Date and time";
        public string MeasurementsColumnRaw => IsPtBr ? "Leitura bruta" : "Raw reading";
        public string CalculateSelectedMeasurementsButton => IsPtBr ? "Calcular seleção" : "Calculate selection";
        public string RefreshCursorAnalysisButton => IsPtBr ? "Atualizar" : "Refresh";
        public string HantekMeasurementSelectionSummary => FormatMeasurementSelectionSummary(_hantekMeasurementSelection);
        public string Ty720MeasurementSelectionSummary => FormatMeasurementSelectionSummary(_ty720MeasurementSelection);
        public string HpMeasurementSelectionSummary => FormatMeasurementSelectionSummary(_hpMeasurementSelection);

        public string SummaryMaximumValue
        {
            get => _summaryMaximumValue;
            private set => SetProperty(ref _summaryMaximumValue, value);
        }

        public string SummaryMinimumValue
        {
            get => _summaryMinimumValue;
            private set => SetProperty(ref _summaryMinimumValue, value);
        }

        public string SummaryAverageValue
        {
            get => _summaryAverageValue;
            private set => SetProperty(ref _summaryAverageValue, value);
        }

        public string SummaryStdDevValue
        {
            get => _summaryStdDevValue;
            private set => SetProperty(ref _summaryStdDevValue, value);
        }

        public string SummaryOutlierValue
        {
            get => _summaryOutlierValue;
            private set => SetProperty(ref _summaryOutlierValue, value);
        }

        public string SummaryExtraTitle
        {
            get => _summaryExtraTitle;
            private set => SetProperty(ref _summaryExtraTitle, value);
        }

        public string SummaryExtraValue
        {
            get => _summaryExtraValue;
            private set => SetProperty(ref _summaryExtraValue, value);
        }

        public string SelectedWindowTitle => SelectedWindow?.Code ?? "-";
        public string SelectedWindowCursorStart => SelectedWindow?.CursorStart ?? "-";
        public string SelectedWindowCursorEnd => SelectedWindow?.CursorEnd ?? "-";
        public string SelectedWindowSamples => SelectedWindow?.SamplesInRange ?? "-";
        public string SelectedWindowAverage => SelectedWindow?.AverageValue ?? "-";
        public string SelectedWindowDelta => SelectedWindow?.DeltaValue ?? "-";
        public string SelectedWindowNotes => SelectedWindow?.Notes ?? "-";
        public bool HasDocumentLoaded => _document is not null;

        public bool HasJointAnalysis
        {
            get => _hasJointAnalysis;
            private set => SetProperty(ref _hasJointAnalysis, value);
        }

        public bool HasHantekMeasurements => HantekMeasurementRows.Count > 0;
        public bool HasTy720Measurements => Ty720MeasurementRows.Count > 0;
        public bool HasHpMeasurements => HpMeasurementRows.Count > 0;
        public bool HasDerivedQuantities => DerivedQuantityOptions.Count > 0;
        public bool HasSelectedDerivedQuantity => SelectedDerivedQuantity is not null;
        public bool IsExporting
        {
            get => _isExporting;
            private set
            {
                if (SetProperty(ref _isExporting, value))
                {
                    OnPropertyChanged(nameof(CanExportAnalysis));
                }
            }
        }

        public bool CanApplyLoadedConfiguration => HasDocumentLoaded && _acquisitionViewModel is not null;
        public bool CanExportAnalysis => HasDocumentLoaded && !IsExporting;
        public bool IsPortugueseBrazil => IsPtBr;

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        public async Task OpenSessionAsync()
        {
            string initialDirectory = _workspaceFileService?.GetTestsDirectory()
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DMM-Line", "Test");
            _workspaceFileService?.EnsureDirectoryExists(initialDirectory);

            string? filePath = _userDialogService?.ShowOpenFileDialog(new FileDialogRequest(
                Title: IsPtBr ? "Abrir ensaio" : "Open test",
                Filter: "DMM-Line Test (*.dmm)|*.dmm",
                DefaultExtension: ".dmm",
                InitialDirectory: initialDirectory,
                CheckFileExists: true));

            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            try
            {
                await LoadSessionAsync(filePath);
                SessionLoaded?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                _userDialogService?.ShowError(ex.Message, IsPtBr ? "Abrir ensaio" : "Open test");
            }
        }

        public async Task LoadSessionAsync(string filePath, CancellationToken cancellationToken = default)
        {
            if (_analysisService is null)
            {
                throw new InvalidOperationException("O serviço de análise do ensaio não está disponível.");
            }

            _document = await _analysisService.LoadAsync(filePath, cancellationToken);
            _manualScopeStart = null;
            _manualScopeEnd = null;
            _loadedSessionName = Path.GetFileName(filePath);
            _loadedSessionDetails = BuildSessionDetails(_document);
            SessionDescription = _document.TestDescription ?? string.Empty;
            RebuildFilterOptions();
            RebuildDerivedQuantityOptions();
            RefreshAnalysis();
            OnPropertyChanged(nameof(LoadedSessionName));
            OnPropertyChanged(nameof(LoadedSessionDetails));
            OnPropertyChanged(nameof(SummaryTestDateValue));
            OnPropertyChanged(nameof(HasDocumentLoaded));
            OnPropertyChanged(nameof(CanApplyLoadedConfiguration));
            OnPropertyChanged(nameof(CanExportAnalysis));
        }

        public void CalculateSelectedMeasurements(
            IEnumerable<MeasurementGridRow> hantekRows,
            IEnumerable<MeasurementGridRow> ty720Rows,
            IEnumerable<MeasurementGridRow> hpRows)
        {
            _hantekMeasurementSelection = CalculateMeasurementSelection(hantekRows);
            _ty720MeasurementSelection = CalculateMeasurementSelection(ty720Rows);
            _hpMeasurementSelection = CalculateMeasurementSelection(hpRows);

            OnPropertyChanged(nameof(HantekMeasurementSelectionSummary));
            OnPropertyChanged(nameof(Ty720MeasurementSelectionSummary));
            OnPropertyChanged(nameof(HpMeasurementSelectionSummary));
        }

        public void ApplyCursorWindow(double start, double end)
        {
            if (_document is null)
            {
                return;
            }

            _manualScopeStart = Math.Min(start, end);
            _manualScopeEnd = Math.Max(start, end);
            RefreshAnalysis();
        }

        public void ApplyLoadedConfiguration()
        {
            if (_document is null || _acquisitionViewModel is null)
            {
                return;
            }

            _acquisitionViewModel.SelectedHantekMeasurementType = _document.HantekConfiguration.MeasurementType;
            _acquisitionViewModel.SelectedHantekNplc = _document.HantekConfiguration.Nplc;
            _acquisitionViewModel.SelectedHantekRange = _document.HantekConfiguration.Range;
            _acquisitionViewModel.SelectedTy720MeasurementType = _document.Ty720Configuration.MeasurementType;
            _acquisitionViewModel.SelectedHpMeasurementType = _document.HpConfiguration.MeasurementType;
            _acquisitionViewModel.SelectedHpResolution = _document.HpConfiguration.Resolution;
            _acquisitionViewModel.SelectedHpRange = _document.HpConfiguration.Range;

            _statusMessage = IsPtBr
                ? "Configuração do ensaio aplicada à tela de aquisição."
                : "Test configuration applied to the acquisition screen.";
            OnPropertyChanged(nameof(StatusMessage));
        }

        public async Task ExportAnalysisAsync(string filePath, CancellationToken cancellationToken = default)
        {
            if (_document is null)
            {
                throw new InvalidOperationException("Nenhum ensaio foi carregado.");
            }

            StringBuilder builder = new();
            builder.AppendLine("Section,Label,Value");
            AppendCsvLine(builder, "Session", "File", _loadedSessionName);
            AppendCsvLine(builder, "Session", "Details", _loadedSessionDetails);
            AppendCsvLine(builder, "Summary", SummaryMaximumTitle, SummaryMaximumValue);
            AppendCsvLine(builder, "Summary", SummaryMinimumTitle, SummaryMinimumValue);
            AppendCsvLine(builder, "Summary", SummaryAverageTitle, SummaryAverageValue);
            AppendCsvLine(builder, "Summary", SummaryStdDevTitle, SummaryStdDevValue);
            AppendCsvLine(builder, "Summary", SummaryOutlierTitle, SummaryOutlierValue);
            AppendCsvLine(builder, "Summary", SummaryExtraTitle, SummaryExtraValue);

            foreach (AnalysisWindowRow row in AnalysisWindows)
            {
                AppendCsvLine(builder, "Window", row.Code, $"{row.CursorStart} | {row.CursorEnd} | {row.AverageValue} | {row.DeltaValue} | {row.Status}");
            }

            foreach (StageSummaryRow row in StageSummaries)
            {
                AppendCsvLine(builder, "Stage", row.Name, $"{row.SampleCount} | {row.AverageValue} | {row.MinimumValue} | {row.MaximumValue} | {row.StdDevValue} | {row.OutlierCount}");
            }

            foreach (MetricRow row in JointMetrics)
            {
                AppendCsvLine(builder, "Joint", row.Label, row.Value);
            }

            await File.WriteAllTextAsync(filePath, builder.ToString(), cancellationToken);
            _statusMessage = IsPtBr
                ? $"Análise exportada para {Path.GetFileName(filePath)}."
                : $"Analysis exported to {Path.GetFileName(filePath)}.";
            OnPropertyChanged(nameof(StatusMessage));
        }

        public void NotifyPdfReportExported(string filePath)
        {
            IsExporting = false;
            _statusMessage = IsPtBr
                ? $"Relatório exportado para {Path.GetFileName(filePath)}."
                : $"Report exported to {Path.GetFileName(filePath)}.";
            OnPropertyChanged(nameof(StatusMessage));
        }

        public async Task<string?> BeginPdfExportAsync()
        {
            if (_document is null)
            {
                throw new InvalidOperationException("Nenhum ensaio foi carregado.");
            }

            string initialDirectory = _workspaceFileService?.GetReportsDirectory()
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DMM-Line", "Report");
            _workspaceFileService?.EnsureDirectoryExists(initialDirectory);

            string? filePath = _userDialogService?.ShowSaveFileDialog(new FileDialogRequest(
                Title: ExportButton,
                Filter: "PDF (*.pdf)|*.pdf",
                DefaultExtension: ".pdf",
                InitialDirectory: initialDirectory,
                FileName: BuildDefaultReportFileName(),
                AddExtension: true,
                OverwritePrompt: true));

            if (string.IsNullOrWhiteSpace(filePath))
            {
                return null;
            }

            EnsureReportFileIsWritable(filePath);
            IsExporting = true;
            return filePath;
        }

        public void CompletePdfReportExport(string filePath)
        {
            NotifyPdfReportExported(filePath);
            _shellLauncherService?.OpenFile(filePath);
        }

        public void FailPdfReportExport(Exception ex)
        {
            IsExporting = false;
            _userDialogService?.ShowError(ex.Message, ExportButton);
        }

        public IReadOnlyList<PlotSeriesDefinition> GetVisiblePlotSeries()
        {
            if (_document is null)
            {
                return [];
            }

            List<ChannelSeries> scopedSeries = GetScopedSeries(applyManualScope: false);
            return scopedSeries
                .Select(series =>
                {
                    DisplayScale scale = ResolveDisplayScale(series);
                    return new PlotSeriesDefinition(
                        series.Kind,
                        $"{series.DisplayName} | {series.MeasurementType}",
                        [.. series.NumericSamples.Select(sample => sample.ElapsedSeconds)],
                        [.. series.NumericSamples.Select(sample => sample.NumericValue * scale.Multiplier)],
                        MeasurementPresentation.DecorateDisplayedUnit(series.MeasurementType, scale.DisplayUnit));
                })
                .Where(series => series.Xs.Length > 0)
                .ToArray();
        }

        public DerivedSeriesDefinition? GetDerivedPlotSeries()
        {
            if (SelectedDerivedQuantity is null)
            {
                return null;
            }

            List<ChannelSeries> jointSeries = GetJointScopedSeries(applyManualScope: true);
            if (jointSeries.Count < 2)
            {
                return null;
            }

            List<DerivedSample> samples = BuildDerivedSamples(SelectedDerivedQuantity.Key, jointSeries[0], jointSeries[1]);
            if (samples.Count == 0)
            {
                return null;
            }

            DisplayScale scale = ResolveDisplayScale(SelectedDerivedQuantity.Unit, samples.Select(sample => sample.NumericValue), preferredReference: null);
            return new DerivedSeriesDefinition(
                SelectedDerivedQuantity.Label,
                [.. samples.Select(sample => sample.ElapsedSeconds)],
                [.. samples.Select(sample => sample.NumericValue * scale.Multiplier)],
                scale.DisplayUnit);
        }

        public HistogramDefinition GetHistogram(InstrumentKind kind)
        {
            ChannelSeries? primary = GetScopedSeries(applyManualScope: true)
                .FirstOrDefault(series => series.Kind == kind);
            if (primary is null || primary.NumericSamples.Count == 0)
            {
                return new HistogramDefinition(Array.Empty<double>(), string.Empty);
            }

            DisplayScale scale = ResolveDisplayScale(primary);
            double[] values = [.. primary.NumericSamples.Select(sample => sample.NumericValue * scale.Multiplier)];
            return new HistogramDefinition(values, MeasurementPresentation.DecorateDisplayedUnit(primary.MeasurementType, scale.DisplayUnit));
        }

        public HistogramDefinition GetDerivedHistogram()
        {
            DerivedSeriesDefinition? series = GetDerivedPlotSeries();
            return series is null
                ? new HistogramDefinition(Array.Empty<double>(), string.Empty)
                : new HistogramDefinition(series.Ys, series.Unit);
        }

        public bool HasSeriesForInstrument(InstrumentKind kind)
        {
            return GetSeries(kind)?.NumericSamples.Count > 0;
        }

        public string GetCursorAverageDisplay(InstrumentKind kind, double start, double end)
        {
            ChannelSeries? series = GetSeries(kind);
            if (series is null || series.NumericSamples.Count == 0)
            {
                return "-";
            }

            double rangeStart = Math.Min(start, end);
            double rangeEnd = Math.Max(start, end);
            List<double> valuesInRange = series.NumericSamples
                .Where(sample => sample.ElapsedSeconds >= rangeStart && sample.ElapsedSeconds <= rangeEnd)
                .Select(sample => sample.NumericValue)
                .ToList();

            if (valuesInRange.Count == 0)
            {
                return "-";
            }

            DisplayScale scale = ResolveDisplayScale(series);
            CultureInfo culture = IsPtBr ? new CultureInfo("pt-BR") : CultureInfo.InvariantCulture;
            return (valuesInRange.Average() * scale.Multiplier).ToString("0.###", culture);
        }

        public string GetCursorAverageLabel(InstrumentKind kind)
        {
            ChannelSeries? series = GetSeries(kind);
            if (series is null || series.NumericSamples.Count == 0)
            {
                return kind switch
                {
                    InstrumentKind.HantekHdm3065 => "HDM3065",
                    InstrumentKind.YokogawaTy720 => "TY720",
                    _ => "HP 3478A"
                };
            }

            DisplayScale scale = ResolveDisplayScale(series);
            string metricLabel = "AVG";
            string unit = CompactDecoratedUnit(MeasurementPresentation.DecorateDisplayedUnit(series.MeasurementType, scale.DisplayUnit));
            string instrumentName = kind switch
            {
                InstrumentKind.HantekHdm3065 => "HDM3065",
                InstrumentKind.YokogawaTy720 => "TY720",
                _ => "HP 3478A"
            };

            return string.IsNullOrWhiteSpace(unit)
                ? $"{instrumentName}-{metricLabel}"
                : $"{instrumentName}-{metricLabel} {unit}";
        }

        public HistogramSpecificationDefinition? GetHistogramSpecification(InstrumentKind kind)
        {
            if (_document is null)
            {
                return null;
            }

            string? measurementType;
            string? range;
            ChannelSeries? primarySeries;

            if (kind == InstrumentKind.HantekHdm3065)
            {
                measurementType = _document.HantekConfiguration.MeasurementType;
                range = _document.HantekConfiguration.ConfirmedRange ?? _document.HantekConfiguration.Range;
                primarySeries = GetScopedSeries(applyManualScope: true).FirstOrDefault(series => series.Kind == InstrumentKind.HantekHdm3065);
            }
            else
            {
                measurementType = _document.HpConfiguration.MeasurementType;
                range = _document.HpConfiguration.ConfirmedRange ?? _document.HpConfiguration.Range;
                primarySeries = GetScopedSeries(applyManualScope: true).FirstOrDefault(series => series.Kind == InstrumentKind.Hp3478A);
            }

            if (string.IsNullOrWhiteSpace(measurementType) ||
                string.IsNullOrWhiteSpace(range) ||
                primarySeries is null ||
                !TryParseEngineeringValue(range, out double parsedRange))
            {
                return null;
            }

            DisplayScale scale = ResolveDisplayScale(primarySeries);
            parsedRange *= scale.Multiplier;

            if (IsBipolarMeasurement(measurementType))
            {
                return new HistogramSpecificationDefinition(-parsedRange, parsedRange);
            }

            if (IsNonNegativeMeasurement(measurementType))
            {
                return new HistogramSpecificationDefinition(0d, parsedRange);
            }

            return null;
        }

        public DateTime? GetTimeSeriesStartTimestamp()
        {
            if (_document is null)
            {
                return null;
            }

            return _document.HantekSamples
                .Concat(_document.Ty720Samples)
                .Concat(_document.HpSamples)
                .OrderBy(sample => sample.SampleTimestamp)
                .Select(sample => (DateTime?)sample.SampleTimestamp)
                .FirstOrDefault();
        }

        protected override void OnLanguageChanged()
        {
            string? previousPeriod = _selectedPeriodFilter;
            string? previousInstrument = _selectedInstrumentFilter;
            string? previousStatus = _selectedStatusFilter;
            RebuildFilterOptions(previousPeriod, previousInstrument, previousStatus);

            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(FilterCardTitle));
            OnPropertyChanged(nameof(PeriodFilterLabel));
            OnPropertyChanged(nameof(InstrumentFilterLabel));
            OnPropertyChanged(nameof(StatusFilterLabel));
            OnPropertyChanged(nameof(SearchFilterLabel));
            OnPropertyChanged(nameof(SearchFilterPlaceholder));
            OnPropertyChanged(nameof(SummaryMaximumTitle));
            OnPropertyChanged(nameof(SummaryMinimumTitle));
            OnPropertyChanged(nameof(SummaryAverageTitle));
            OnPropertyChanged(nameof(SummaryStdDevTitle));
            OnPropertyChanged(nameof(SummaryMaximumToolTip));
            OnPropertyChanged(nameof(SummaryMinimumToolTip));
            OnPropertyChanged(nameof(SummaryAverageToolTip));
            OnPropertyChanged(nameof(SummaryStdDevToolTip));
            OnPropertyChanged(nameof(DerivedQuantityToolTip));
            OnPropertyChanged(nameof(SummaryTestDateToolTip));
            OnPropertyChanged(nameof(SummaryOutlierTitle));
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
            OnPropertyChanged(nameof(LoadedSessionTitle));
            OnPropertyChanged(nameof(LoadedSessionNameTitle));
            OnPropertyChanged(nameof(SummaryTestDateTitle));
            OnPropertyChanged(nameof(SummaryTestDateValue));
            OnPropertyChanged(nameof(TestDescriptionTabTitle));
            OnPropertyChanged(nameof(TestDescriptionSubtitle));
            OnPropertyChanged(nameof(RefreshCursorAnalysisButton));
            OnPropertyChanged(nameof(OverviewTabTitle));
            OnPropertyChanged(nameof(StagesTabTitle));
            OnPropertyChanged(nameof(JointTabTitle));
            OnPropertyChanged(nameof(PlotCardTitle));
            OnPropertyChanged(nameof(HistogramCardTitle));
            OnPropertyChanged(nameof(TimeSeriesTabTitle));
            OnPropertyChanged(nameof(DerivedQuantityLabel));
            OnPropertyChanged(nameof(DerivedTimeSeriesTabTitle));
            OnPropertyChanged(nameof(DerivedStatisticsTabTitle));
            OnPropertyChanged(nameof(HantekHistogramTabTitle));
            OnPropertyChanged(nameof(Ty720HistogramTabTitle));
            OnPropertyChanged(nameof(HpHistogramTabTitle));
            OnPropertyChanged(nameof(HantekMeasurementsTabTitle));
            OnPropertyChanged(nameof(Ty720MeasurementsTabTitle));
            OnPropertyChanged(nameof(HpMeasurementsTabTitle));
            OnPropertyChanged(nameof(MeasurementsGridTitle));
            OnPropertyChanged(nameof(MeasurementsColumnElapsed));
            OnPropertyChanged(nameof(MeasurementsColumnMeasurement));
            OnPropertyChanged(nameof(MeasurementsColumnUnit));
            OnPropertyChanged(nameof(MeasurementsColumnTimestamp));
            OnPropertyChanged(nameof(MeasurementsColumnRaw));
            OnPropertyChanged(nameof(CalculateSelectedMeasurementsButton));
            OnPropertyChanged(nameof(HantekMeasurementSelectionSummary));
            OnPropertyChanged(nameof(Ty720MeasurementSelectionSummary));
            OnPropertyChanged(nameof(HpMeasurementSelectionSummary));
            OnPropertyChanged(nameof(PlotEmptyMessage));
            OnPropertyChanged(nameof(StageGridTitle));
            OnPropertyChanged(nameof(JointGridTitle));
            OnPropertyChanged(nameof(SessionStatusLabel));
            OnPropertyChanged(nameof(ReuseButton));
            OnPropertyChanged(nameof(OpenButton));
            OnPropertyChanged(nameof(ExportButton));
            string? previousDerivedKey = SelectedDerivedQuantity?.Key;
            RebuildDerivedQuantityOptions(previousDerivedKey);
            RefreshAnalysis();
        }

        private void RebuildDerivedQuantityOptions(string? previousKey = null)
        {
            List<DerivedQuantityOption> options = [];
            List<ChannelSeries> jointSeries = GetJointScopedSeries(applyManualScope: false);
            if (jointSeries.Count >= 2)
            {
                options = BuildDerivedQuantityOptions(jointSeries[0], jointSeries[1]);
            }

            ReplaceOptions(DerivedQuantityOptions, options);

            SelectedDerivedQuantity = options.FirstOrDefault(option => string.Equals(option.Key, previousKey, StringComparison.OrdinalIgnoreCase))
                ?? options.FirstOrDefault();

            OnPropertyChanged(nameof(HasDerivedQuantities));
            OnPropertyChanged(nameof(HasSelectedDerivedQuantity));
        }

        private void RebuildFilterOptions(
            string? previousPeriod = null,
            string? previousInstrument = null,
            string? previousStatus = null)
        {
            string[] periodOptions = IsPtBr
                ? ["Ensaio completo", "Primeira metade", "Segunda metade", "Último quarto"]
                : ["Full test", "First half", "Second half", "Last quarter"];
            ReplaceOptions(PeriodFilterOptions, periodOptions);

            List<string> instrumentOptions = [];
            if (_document is null)
            {
                instrumentOptions.Add(IsPtBr ? "Canal principal" : "Primary channel");
            }
            else
            {
                if (_document.HantekSamples.Count > 0)
                {
                    instrumentOptions.Add("Hantek HDM3065");
                }

                if (_document.Ty720Samples.Count > 0)
                {
                    instrumentOptions.Add("Yokogawa TY720");
                }

                if (_document.HpSamples.Count > 0)
                {
                    instrumentOptions.Add("HP 3478A");
                }

                if (instrumentOptions.Count > 1)
                {
                    instrumentOptions.Insert(0, IsPtBr ? "Todos os canais" : "All channels");
                }
            }

            ReplaceOptions(InstrumentFilterOptions, instrumentOptions);

            string[] statusOptions = IsPtBr
                ? ["Todos", "Estável", "Atenção", "Crítico"]
                : ["All", "Stable", "Warning", "Critical"];
            ReplaceOptions(StatusFilterOptions, statusOptions);

            SelectedPeriodFilter = ResolveOption(PeriodFilterOptions, previousPeriod);
            SelectedInstrumentFilter = ResolveOption(InstrumentFilterOptions, previousInstrument);
            SelectedStatusFilter = ResolveOption(StatusFilterOptions, previousStatus);
        }

        private string BuildTestDateValue()
        {
            if (_document is null)
            {
                return "-";
            }

            DateTime? sampleTimestamp = _document.HantekSamples
                .Concat(_document.Ty720Samples)
                .Concat(_document.HpSamples)
                .OrderBy(sample => sample.SampleTimestamp)
                .Select(sample => (DateTime?)sample.SampleTimestamp)
                .FirstOrDefault();

            return sampleTimestamp.HasValue
                ? sampleTimestamp.Value.ToString("dd/MM/yyyy HH:mm:ss")
                : "-";
        }

        private string BuildDefaultReportFileName()
        {
            string sessionStem = Path.GetFileNameWithoutExtension(_loadedSessionName);
            if (string.IsNullOrWhiteSpace(sessionStem))
            {
                sessionStem = $"analysis_{DateTime.Now:yyyyMMdd_HHmmss}";
            }

            char[] invalidChars = Path.GetInvalidFileNameChars();
            string sanitized = string.Concat(sessionStem.Select(ch => invalidChars.Contains(ch) ? '_' : ch));
            return $"{sanitized}_analysis.pdf";
        }

        private void EnsureReportFileIsWritable(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return;
            }

            try
            {
                using FileStream stream = new(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException(
                    IsPtBr
                        ? "O arquivo PDF selecionado está aberto ou bloqueado por outro processo. Feche o arquivo e tente novamente."
                        : "The selected PDF file is open or locked by another process. Close the file and try again.",
                    ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new InvalidOperationException(
                    IsPtBr
                        ? "O arquivo PDF selecionado não pode ser sobrescrito no momento. Feche o arquivo e tente novamente."
                        : "The selected PDF file cannot be overwritten right now. Close the file and try again.",
                    ex);
            }
        }

        private void RefreshAnalysis()
        {
            if (_document is null)
            {
                SetEmptyState();
                return;
            }

            PopulateMeasurementRows();

            List<ChannelSeries> scopedSeries = GetScopedSeries(applyManualScope: true);
            ChannelSeries? primarySeries = GetPrimarySeries(scopedSeries);

            HasJointAnalysis = scopedSeries.Count >= 2;
            SummaryMaximumValue = FormatPrimaryMetric(primarySeries, series => series.NumericSamples.Max(sample => sample.NumericValue));
            SummaryMinimumValue = FormatPrimaryMetric(primarySeries, series => series.NumericSamples.Min(sample => sample.NumericValue));
            SummaryAverageValue = FormatPrimaryMetric(primarySeries, series => Average(series.NumericSamples.Select(sample => sample.NumericValue)));
            SummaryStdDevValue = FormatPrimaryMetric(primarySeries, series => StandardDeviation(series.NumericSamples.Select(sample => sample.NumericValue)));
            SummaryOutlierValue = primarySeries is null
                ? "-"
                : $"{CountOutliers(primarySeries.NumericSamples.Select(sample => sample.NumericValue))}/{primarySeries.NumericSamples.Count}";

            SummaryExtraTitle = DerivedQuantityLabel;
            SummaryExtraValue = SelectedDerivedQuantity?.Label ?? "-";

            PopulateWindows(primarySeries);
            PopulateStages(primarySeries);
            PopulateJointMetrics(scopedSeries);

            _statusMessage = primarySeries is null
                ? (IsPtBr ? "Nenhuma amostra numérica disponível para o filtro selecionado." : "No numeric samples available for the selected filter.")
                : BuildStatus(primarySeries, scopedSeries.Count);
            OnPropertyChanged(nameof(StatusMessage));
            OnPropertyChanged(nameof(HasDocumentLoaded));
            OnPropertyChanged(nameof(CanApplyLoadedConfiguration));
        }

        private void SetEmptyState()
        {
            AnalysisWindows.Clear();
            StageSummaries.Clear();
            JointMetrics.Clear();
            HantekMeasurementRows.Clear();
            Ty720MeasurementRows.Clear();
            HpMeasurementRows.Clear();
            ResetMeasurementSelections();
            SummaryMaximumValue = "-";
            SummaryMinimumValue = "-";
            SummaryAverageValue = "-";
            SummaryStdDevValue = "-";
            SummaryOutlierValue = "-";
            SummaryExtraTitle = DerivedQuantityLabel;
            SummaryExtraValue = "-";
            _loadedSessionName = IsPtBr ? "Nenhum ensaio carregado" : "No test loaded";
            _loadedSessionDetails = IsPtBr
                ? "Abra um arquivo .dmm para calcular a análise."
                : "Open a .dmm file to calculate the analysis.";
            _statusMessage = _loadedSessionDetails;
            SessionDescription = string.Empty;
            SelectedWindow = null;
            HasJointAnalysis = false;
            IsExporting = false;
            DerivedQuantityOptions.Clear();
            SelectedDerivedQuantity = null;
            _manualScopeStart = null;
            _manualScopeEnd = null;
            OnPropertyChanged(nameof(HasHantekMeasurements));
            OnPropertyChanged(nameof(HasTy720Measurements));
            OnPropertyChanged(nameof(HasHpMeasurements));
            OnPropertyChanged(nameof(HasDerivedQuantities));
            OnPropertyChanged(nameof(HasSelectedDerivedQuantity));
            OnPropertyChanged(nameof(LoadedSessionName));
            OnPropertyChanged(nameof(LoadedSessionDetails));
            OnPropertyChanged(nameof(StatusMessage));
        }

        private ChannelSeries? GetSeries(InstrumentKind kind)
        {
            if (_document is null)
            {
                return null;
            }

            DateTime globalStartTimestamp = GetGlobalStartTimestamp();

            return kind == InstrumentKind.HantekHdm3065
                ? BuildSeries("Hantek HDM3065", _document.HantekConfiguration.MeasurementType, _document.HantekConfiguration.ConfirmedRange ?? _document.HantekConfiguration.Range, _document.HantekSamples, globalStartTimestamp)
                : kind == InstrumentKind.YokogawaTy720
                    ? BuildSeries("Yokogawa TY720", _document.Ty720Configuration.MeasurementType, configuredRange: string.Empty, _document.Ty720Samples, globalStartTimestamp)
                : BuildSeries("HP 3478A", _document.HpConfiguration.MeasurementType, _document.HpConfiguration.ConfirmedRange ?? _document.HpConfiguration.Range, _document.HpSamples, globalStartTimestamp);
        }

        private void PopulateMeasurementRows()
        {
            HantekMeasurementRows.Clear();
            Ty720MeasurementRows.Clear();
            HpMeasurementRows.Clear();
            ResetMeasurementSelections();

            if (_document is null)
            {
                OnPropertyChanged(nameof(HasHantekMeasurements));
                OnPropertyChanged(nameof(HasTy720Measurements));
                OnPropertyChanged(nameof(HasHpMeasurements));
                return;
            }

            ChannelSeries? hantekSeries = GetSeries(InstrumentKind.HantekHdm3065);
            DisplayScale hantekScale = hantekSeries is null
                ? new DisplayScale(string.Empty, 1d)
                : ResolveGridDisplayScale(hantekSeries);

            foreach (AcquisitionAnalysisSample sample in OrderByAcquisitionSequence(_document.HantekSamples))
            {
                HantekMeasurementRows.Add(BuildMeasurementGridRow(sample, hantekScale, hantekSeries?.MeasurementType));
            }

            ChannelSeries? ty720Series = GetSeries(InstrumentKind.YokogawaTy720);
            DisplayScale ty720Scale = ty720Series is null
                ? new DisplayScale(string.Empty, 1d)
                : ResolveGridDisplayScale(ty720Series);

            foreach (AcquisitionAnalysisSample sample in OrderByAcquisitionSequence(_document.Ty720Samples))
            {
                Ty720MeasurementRows.Add(BuildMeasurementGridRow(sample, ty720Scale, ty720Series?.MeasurementType));
            }

            ChannelSeries? hpSeries = GetSeries(InstrumentKind.Hp3478A);
            DisplayScale hpScale = hpSeries is null
                ? new DisplayScale(string.Empty, 1d)
                : ResolveGridDisplayScale(hpSeries);

            foreach (AcquisitionAnalysisSample sample in OrderByAcquisitionSequence(_document.HpSamples))
            {
                HpMeasurementRows.Add(BuildMeasurementGridRow(sample, hpScale, hpSeries?.MeasurementType));
            }

            OnPropertyChanged(nameof(HasHantekMeasurements));
            OnPropertyChanged(nameof(HasTy720Measurements));
            OnPropertyChanged(nameof(HasHpMeasurements));
        }

        private static MeasurementGridRow BuildMeasurementGridRow(AcquisitionAnalysisSample sample, DisplayScale scale, string? measurementType)
        {
            double? displayedNumericValue = sample.NumericValue.HasValue && MeasurementNumeric.IsUsable(sample.NumericValue.Value)
                ? sample.NumericValue.Value * scale.Multiplier
                : null;
            string measurement = sample.NumericValue.HasValue
                ? (sample.NumericValue.Value * scale.Multiplier).ToString("0.######", CultureInfo.InvariantCulture)
                : sample.RawMeasurement;
            string unit = MeasurementPresentation.DecorateDisplayedUnit(
                measurementType,
                string.IsNullOrWhiteSpace(scale.DisplayUnit) ? NormalizeUnit(sample.Unit) : scale.DisplayUnit);

            return new MeasurementGridRow(
                sample.ElapsedSeconds.ToString("0.000", CultureInfo.InvariantCulture),
                measurement,
                unit,
                sample.SampleTimestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
                sample.RawMeasurement,
                sample.ElapsedSeconds,
                displayedNumericValue,
                sample.SampleTimestamp);
        }

        private void ResetMeasurementSelections()
        {
            _hantekMeasurementSelection = null;
            _ty720MeasurementSelection = null;
            _hpMeasurementSelection = null;
            OnPropertyChanged(nameof(HantekMeasurementSelectionSummary));
            OnPropertyChanged(nameof(Ty720MeasurementSelectionSummary));
            OnPropertyChanged(nameof(HpMeasurementSelectionSummary));
        }

        private static MeasurementSelectionResult? CalculateMeasurementSelection(IEnumerable<MeasurementGridRow> rows)
        {
            List<MeasurementGridRow> selectedRows = rows.ToList();
            if (selectedRows.Count == 0)
            {
                return null;
            }

            double minimumElapsed = selectedRows.Min(row => row.ElapsedSecondsValue);
            double maximumElapsed = selectedRows.Max(row => row.ElapsedSecondsValue);
            DateTime minimumTimestamp = selectedRows.Min(row => row.SampleTimestampValue);
            DateTime maximumTimestamp = selectedRows.Max(row => row.SampleTimestampValue);
            double[] measurements = selectedRows
                .Where(row => row.MeasurementValue.HasValue)
                .Select(row => row.MeasurementValue!.Value)
                .ToArray();
            string unit = selectedRows
                .Where(row => row.MeasurementValue.HasValue && !string.IsNullOrWhiteSpace(row.Unit))
                .Select(row => row.Unit)
                .FirstOrDefault() ?? string.Empty;

            return new MeasurementSelectionResult(
                Math.Max(0d, maximumElapsed - minimumElapsed),
                measurements.Length == 0 ? null : measurements.Average(),
                unit,
                maximumTimestamp - minimumTimestamp);
        }

        private string FormatMeasurementSelectionSummary(MeasurementSelectionResult? result)
        {
            if (result is null)
            {
                return IsPtBr
                    ? "Selecione as linhas e clique em Calcular seleção."
                    : "Select the rows and click Calculate selection.";
            }

            string average = result.AverageMeasurement.HasValue
                ? result.AverageMeasurement.Value.ToString("0.######", CultureInfo.CurrentCulture)
                : "-";
            if (result.AverageMeasurement.HasValue && !string.IsNullOrWhiteSpace(result.Unit))
            {
                average = $"{average} {result.Unit}";
            }

            string timeSeriesLabel = IsPtBr ? "Diferença de Time series" : "Time series difference";
            string averageLabel = IsPtBr ? "Média de Measurement" : "Measurement average";
            string timestampLabel = IsPtBr ? "Diferença de Date and Time" : "Date and Time difference";

            return $"{timeSeriesLabel}: {result.ElapsedDifference.ToString("0.000", CultureInfo.CurrentCulture)} s   |   " +
                   $"{averageLabel}: {average}   |   " +
                   $"{timestampLabel}: {FormatDuration(result.TimestampDifference)}";
        }

        private static string FormatDuration(TimeSpan duration)
        {
            TimeSpan absoluteDuration = duration.Duration();
            string clock = absoluteDuration.ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);
            return absoluteDuration.Days > 0
                ? $"{absoluteDuration.Days}.{clock}"
                : clock;
        }

        private List<ChannelSeries> GetScopedSeries(bool applyManualScope)
        {
            if (_document is null)
            {
                return [];
            }

            List<ChannelSeries> allSeries = [];
            DateTime globalStartTimestamp = GetGlobalStartTimestamp();

            ChannelSeries? hantek = BuildSeries("Hantek HDM3065", _document.HantekConfiguration.MeasurementType, _document.HantekConfiguration.ConfirmedRange ?? _document.HantekConfiguration.Range, _document.HantekSamples, globalStartTimestamp);
            if (hantek is not null)
            {
                allSeries.Add(hantek);
            }

            ChannelSeries? ty720 = BuildSeries("Yokogawa TY720", _document.Ty720Configuration.MeasurementType, string.Empty, _document.Ty720Samples, globalStartTimestamp);
            if (ty720 is not null)
            {
                allSeries.Add(ty720);
            }

            ChannelSeries? hp = BuildSeries("HP 3478A", _document.HpConfiguration.MeasurementType, _document.HpConfiguration.ConfirmedRange ?? _document.HpConfiguration.Range, _document.HpSamples, globalStartTimestamp);
            if (hp is not null)
            {
                allSeries.Add(hp);
            }

            if (string.Equals(SelectedInstrumentFilter, "Hantek HDM3065", StringComparison.OrdinalIgnoreCase))
            {
                allSeries = allSeries.Where(series => series.Kind == InstrumentKind.HantekHdm3065).ToList();
            }
            else if (string.Equals(SelectedInstrumentFilter, "HP 3478A", StringComparison.OrdinalIgnoreCase))
            {
                allSeries = allSeries.Where(series => series.Kind == InstrumentKind.Hp3478A).ToList();
            }
            else if (string.Equals(SelectedInstrumentFilter, "Yokogawa TY720", StringComparison.OrdinalIgnoreCase))
            {
                allSeries = allSeries.Where(series => series.Kind == InstrumentKind.YokogawaTy720).ToList();
            }

            (double start, double end) = ResolveScope(allSeries, applyManualScope);
            allSeries = allSeries
                .Select(series => series with
                {
                    NumericSamples = series.NumericSamples
                        .Where(sample => sample.ElapsedSeconds >= start && sample.ElapsedSeconds <= end)
                        .ToArray()
                })
                .Where(series => series.NumericSamples.Count > 0)
                .ToList();

            return allSeries;
        }

        private List<ChannelSeries> GetJointScopedSeries(bool applyManualScope)
        {
            if (_document is null)
            {
                return [];
            }

            List<ChannelSeries> jointSeries = [];
            DateTime globalStartTimestamp = GetGlobalStartTimestamp();

            ChannelSeries? hantek = BuildSeries("Hantek HDM3065", _document.HantekConfiguration.MeasurementType, _document.HantekConfiguration.ConfirmedRange ?? _document.HantekConfiguration.Range, _document.HantekSamples, globalStartTimestamp);
            ChannelSeries? hp = BuildSeries("HP 3478A", _document.HpConfiguration.MeasurementType, _document.HpConfiguration.ConfirmedRange ?? _document.HpConfiguration.Range, _document.HpSamples, globalStartTimestamp);

            if (hantek is not null)
            {
                jointSeries.Add(hantek);
            }

            if (hp is not null)
            {
                jointSeries.Add(hp);
            }

            (double start, double end) = ResolveScope(jointSeries, applyManualScope);
            return jointSeries
                .Select(series => series with
                {
                    NumericSamples = series.NumericSamples
                        .Where(sample => sample.ElapsedSeconds >= start && sample.ElapsedSeconds <= end)
                        .ToArray()
                })
                .Where(series => series.NumericSamples.Count > 0)
                .ToList();
        }

        private ChannelSeries? GetPrimarySeries(List<ChannelSeries>? scopedSeries = null)
        {
            scopedSeries ??= GetScopedSeries(applyManualScope: true);
            return scopedSeries.Count == 0 ? null : scopedSeries[0];
        }

        private void PopulateWindows(ChannelSeries? primarySeries)
        {
            AnalysisWindows.Clear();
            if (primarySeries is null || primarySeries.NumericSamples.Count == 0)
            {
                SelectedWindow = null;
                return;
            }

            List<AnalysisWindowRow> windows = BuildWindows(primarySeries);
            string selectedStatus = SelectedStatusFilter ?? string.Empty;
            string search = SearchFilterText.Trim();

            IEnumerable<AnalysisWindowRow> filtered = windows.Where(window =>
                (selectedStatus.Length == 0 || selectedStatus == AllStatusLabel || window.Status.Equals(selectedStatus, StringComparison.OrdinalIgnoreCase)) &&
                (search.Length == 0 || window.SearchIndex.Contains(search, StringComparison.OrdinalIgnoreCase)));

            foreach (AnalysisWindowRow row in filtered)
            {
                AnalysisWindows.Add(row);
            }

            SelectedWindow = AnalysisWindows.FirstOrDefault();
        }

        private void PopulateStages(ChannelSeries? primarySeries)
        {
            StageSummaries.Clear();
            if (primarySeries is null || primarySeries.NumericSamples.Count == 0)
            {
                return;
            }

            List<NumericSample> samples = primarySeries.NumericSamples.ToList();
            int stageCount = Math.Min(4, samples.Count);
            int chunkSize = Math.Max(1, samples.Count / stageCount);
            for (int stageIndex = 0; stageIndex < stageCount; stageIndex++)
            {
                List<NumericSample> chunk = samples
                    .Skip(stageIndex * chunkSize)
                    .Take(stageIndex == stageCount - 1 ? int.MaxValue : chunkSize)
                    .ToList();
                if (chunk.Count == 0)
                {
                    continue;
                }

                string stageName = IsPtBr ? $"Etapa {stageIndex + 1}" : $"Stage {stageIndex + 1}";
                DisplayScale scale = ResolveDisplayScale(primarySeries);
                StageSummaries.Add(new StageSummaryRow(
                    stageName,
                    chunk.Count.ToString(CultureInfo.InvariantCulture),
                    FormatValue(Average(chunk.Select(sample => sample.NumericValue)), scale, primarySeries.MeasurementType),
                    FormatValue(chunk.Min(sample => sample.NumericValue), scale, primarySeries.MeasurementType),
                    FormatValue(chunk.Max(sample => sample.NumericValue), scale, primarySeries.MeasurementType),
                    FormatValue(StandardDeviation(chunk.Select(sample => sample.NumericValue)), scale, primarySeries.MeasurementType),
                    CountOutliers(chunk.Select(sample => sample.NumericValue)).ToString(CultureInfo.InvariantCulture)));
            }
        }

        private void PopulateJointMetrics(List<ChannelSeries> scopedSeries)
        {
            JointMetrics.Clear();
            if (scopedSeries.Count == 0)
            {
                return;
            }

            ChannelSeries primary = scopedSeries[0];
            JointMetrics.Add(new MetricRow(IsPtBr ? "Canal principal" : "Primary channel", $"{primary.DisplayName} | {primary.MeasurementType}"));
            JointMetrics.Add(new MetricRow(IsPtBr ? "Amostras numéricas" : "Numeric samples", primary.NumericSamples.Count.ToString(CultureInfo.InvariantCulture)));
            JointMetrics.Add(new MetricRow(IsPtBr ? "Duração útil" : "Usable duration", FormatDuration(primary.DurationSeconds)));
            JointMetrics.Add(new MetricRow(IsPtBr ? "Taxa média estimada" : "Estimated average rate", $"{EstimateSampleRate(primary.NumericSamples):0.###} Sa/s"));
            JointMetrics.Add(new MetricRow(IsPtBr ? "Dispersão relativa" : "Relative dispersion", $"{ComputeRelativeDispersion(primary.NumericSamples.Select(sample => sample.NumericValue)):0.###}%"));

            if (scopedSeries.Count < 2)
            {
                return;
            }

            List<SynchronizedPair> pairs = Synchronize(scopedSeries[0], scopedSeries[1]);
            if (pairs.Count == 0)
            {
                JointMetrics.Add(new MetricRow(
                    IsPtBr ? "Sincronização" : "Synchronization",
                    IsPtBr ? "Sem pares válidos no período filtrado." : "No valid synchronized pairs in the filtered period."));
                return;
            }

            JointMetrics.Add(new MetricRow(IsPtBr ? "Pares sincronizados" : "Synchronized pairs", pairs.Count.ToString(CultureInfo.InvariantCulture)));
            JointMetrics.Add(new MetricRow(IsPtBr ? "Desvio médio de tempo" : "Mean time offset", $"{pairs.Average(pair => Math.Abs(pair.DeltaSeconds)):0.000}s"));
            JointMetrics.Add(new MetricRow(IsPtBr ? "Correlação linear" : "Linear correlation", FormatNullable(Correlation(pairs.Select(pair => pair.LeftValue), pairs.Select(pair => pair.RightValue)), "0.000")));

            if (string.Equals(scopedSeries[0].Unit, scopedSeries[1].Unit, StringComparison.OrdinalIgnoreCase))
            {
                JointMetrics.Add(new MetricRow(
                    IsPtBr ? "Diferença média entre canais" : "Mean difference between channels",
                    FormatValue(pairs.Average(pair => pair.LeftValue - pair.RightValue), ResolveDisplayScale(scopedSeries[0]), scopedSeries[0].MeasurementType)));
            }

            MetricRow? powerMetric = BuildPowerMetric(scopedSeries[0], scopedSeries[1], pairs);
            if (powerMetric is not null)
            {
                JointMetrics.Add(powerMetric);
            }

            MetricRow? resistanceMetric = BuildResistanceMetric(scopedSeries[0], scopedSeries[1], pairs);
            if (resistanceMetric is not null)
            {
                JointMetrics.Add(resistanceMetric);
            }

            MetricRow? driftMetric = BuildThermalDriftMetric(scopedSeries[0], scopedSeries[1], pairs);
            if (driftMetric is not null)
            {
                JointMetrics.Add(driftMetric);
            }
        }

        private static void AppendCsvLine(StringBuilder builder, string section, string label, string value)
        {
            builder.AppendLine($"{EscapeCsv(section)},{EscapeCsv(label)},{EscapeCsv(value)}");
        }

        private static string EscapeCsv(string value)
        {
            string sanitized = value.Replace("\"", "\"\"");
            return $"\"{sanitized}\"";
        }

        private string BuildSessionDetails(AcquisitionAnalysisDocument document)
        {
            List<string> parts = [];
            if (document.HantekSamples.Count > 0)
            {
                parts.Add($"Hantek: {MeasurementPresentation.NormalizeMeasurementType(document.HantekConfiguration.MeasurementType) ?? "-"} ({document.HantekSamples.Count})");
            }

            if (document.Ty720Samples.Count > 0)
            {
                parts.Add($"TY720: {MeasurementPresentation.NormalizeMeasurementType(document.Ty720Configuration.MeasurementType) ?? "-"} ({document.Ty720Samples.Count})");
            }

            if (document.HpSamples.Count > 0)
            {
                parts.Add($"HP: {MeasurementPresentation.NormalizeMeasurementType(document.HpConfiguration.MeasurementType) ?? "-"} ({document.HpSamples.Count})");
            }

            parts.Add(IsPtBr
                ? $"Carregado em {document.LoadedAtUtc.ToLocalTime():dd/MM/yyyy HH:mm:ss}"
                : $"Loaded at {document.LoadedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}");

            return string.Join(" | ", parts);
        }

        private static string FormatLoadedSessionName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            if (value.StartsWith("Ensaio", StringComparison.OrdinalIgnoreCase) &&
                value.Length > "Ensaio".Length &&
                !char.IsWhiteSpace(value["Ensaio".Length]) &&
                value["Ensaio".Length] != '_')
            {
                return value.Insert("Ensaio".Length, " ");
            }

            return value;
        }

        private string BuildStatus(ChannelSeries primarySeries, int visibleSeriesCount)
        {
            string displayUnit = MeasurementPresentation.DecorateDisplayedUnit(primarySeries.MeasurementType, NormalizeUnit(primarySeries.Unit));
            string unit = string.IsNullOrWhiteSpace(displayUnit) ? "-" : displayUnit;
            return IsPtBr
                ? visibleSeriesCount > 1
                    ? $"{primarySeries.DisplayName}: {primarySeries.NumericSamples.Count} amostras numéricas. Unidade base: {unit}. Comparação conjunta habilitada."
                    : $"{primarySeries.DisplayName}: {primarySeries.NumericSamples.Count} amostras numéricas. Unidade base: {unit}."
                : visibleSeriesCount > 1
                    ? $"{primarySeries.DisplayName}: {primarySeries.NumericSamples.Count} numeric samples. Base unit: {unit}. Joint comparison enabled."
                    : $"{primarySeries.DisplayName}: {primarySeries.NumericSamples.Count} numeric samples. Base unit: {unit}.";
        }

        private string BuildJointCorrelationValue(List<ChannelSeries> scopedSeries)
        {
            if (scopedSeries.Count < 2)
            {
                return "-";
            }

            List<SynchronizedPair> pairs = Synchronize(scopedSeries[0], scopedSeries[1]);
            if (pairs.Count == 0)
            {
                return "-";
            }

            double? correlation = Correlation(pairs.Select(pair => pair.LeftValue), pairs.Select(pair => pair.RightValue));
            return FormatNullable(correlation, "0.000");
        }

        private DateTime GetGlobalStartTimestamp()
        {
            if (_document is null)
            {
                return DateTime.MinValue;
            }

            return _document.HantekSamples
                .Concat(_document.Ty720Samples)
                .Concat(_document.HpSamples)
                .OrderBy(sample => sample.SampleTimestamp)
                .Select(sample => (DateTime?)sample.SampleTimestamp)
                .FirstOrDefault() ?? DateTime.MinValue;
        }

        private static ChannelSeries? BuildSeries(
            string displayName,
            string? measurementType,
            string? configuredRange,
            IReadOnlyList<AcquisitionAnalysisSample> sourceSamples,
            DateTime globalStartTimestamp)
        {
            List<NumericSample> numericSamples = sourceSamples
                .Where(sample => sample.NumericValue.HasValue)
                .OrderBy(sample => sample.ElapsedSeconds)
                .ThenBy(sample => sample.SequenceNumber)
                .Select(sample => new NumericSample(
                    double.IsFinite(sample.ElapsedSeconds) && sample.ElapsedSeconds >= 0d
                        ? sample.ElapsedSeconds
                        : Math.Max(0d, (sample.SampleTimestamp - globalStartTimestamp).TotalSeconds),
                    sample.SampleTimestamp,
                    sample.NumericValue!.Value))
                .ToList();

            if (numericSamples.Count == 0)
            {
                return null;
            }

            return new ChannelSeries(
                sourceSamples[0].Kind,
                displayName,
                MeasurementPresentation.NormalizeMeasurementType(measurementType),
                configuredRange ?? string.Empty,
                sourceSamples.FirstOrDefault(sample => !string.IsNullOrWhiteSpace(sample.Unit))?.Unit ?? string.Empty,
                numericSamples);
        }

        private static IOrderedEnumerable<AcquisitionAnalysisSample> OrderByAcquisitionSequence(
            IEnumerable<AcquisitionAnalysisSample> samples)
        {
            return samples
                .OrderBy(sample => sample.SequenceNumber)
                .ThenBy(sample => sample.SampleTimestamp);
        }

        private static bool TryParseEngineeringValue(string? text, out double value)
        {
            value = 0d;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string normalized = text
                .Trim()
                .Replace("Î¼", "µ", StringComparison.Ordinal)
                .Replace("Âµ", "µ", StringComparison.Ordinal)
                .Replace("μ", "µ", StringComparison.Ordinal)
                .Replace("Ω", "ohm", StringComparison.Ordinal)
                .Replace("Ω", "ohm", StringComparison.Ordinal)
                .Replace(" ", string.Empty, StringComparison.Ordinal);

            int splitIndex = 0;
            while (splitIndex < normalized.Length &&
                   (char.IsDigit(normalized[splitIndex]) ||
                    normalized[splitIndex] is '+' or '-' or '.' or ','))
            {
                splitIndex++;
            }

            if (splitIndex == 0)
            {
                return false;
            }

            string numberToken = normalized[..splitIndex].Replace(',', '.');
            string suffix = normalized[splitIndex..].ToLowerInvariant();

            if (!double.TryParse(numberToken, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            {
                return false;
            }

            double multiplier = suffix switch
            {
                "uv" or "ua" or "uf" => 1e-6,
                "µv" or "µa" or "µf" => 1e-6,
                "mv" or "ma" => 1e-3,
                "kv" or "ka" or "khz" or "kohm" => 1e3,
                "mhz" or "mohm" => 1e6,
                "nf" => 1e-9,
                "pf" => 1e-12,
                "v" or "a" or "f" or "hz" or "ohm" or "" => 1d,
                _ => 1d
            };

            value = parsed * multiplier;
            return true;
        }

        private static bool IsBipolarMeasurement(string measurementType)
        {
            return measurementType.Contains("V DC", StringComparison.OrdinalIgnoreCase) ||
                   measurementType.Contains("V AC", StringComparison.OrdinalIgnoreCase) ||
                   measurementType.Contains("A DC", StringComparison.OrdinalIgnoreCase) ||
                   measurementType.Contains("A AC", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNonNegativeMeasurement(string measurementType)
        {
            return measurementType.Contains("Resistance", StringComparison.OrdinalIgnoreCase) ||
                   measurementType.Contains("Capacitance", StringComparison.OrdinalIgnoreCase) ||
                   measurementType.Contains("Frequency", StringComparison.OrdinalIgnoreCase);
        }

        private (double Start, double End) ResolveScope(List<ChannelSeries> series, bool applyManualScope)
        {
            if (series.Count == 0)
            {
                return (0d, 0d);
            }

            double globalStart = series.Min(item => item.NumericSamples.Min(sample => sample.ElapsedSeconds));
            double globalEnd = series.Max(item => item.NumericSamples.Max(sample => sample.ElapsedSeconds));
            double duration = Math.Max(0d, globalEnd - globalStart);

            (double start, double end) = SelectedPeriodFilter switch
            {
                var option when option == FirstHalfLabel => (globalStart, globalStart + (duration * 0.5d)),
                var option when option == SecondHalfLabel => (globalStart + (duration * 0.5d), globalEnd),
                var option when option == LastQuarterLabel => (globalStart + (duration * 0.75d), globalEnd),
                _ => (globalStart, globalEnd)
            };

            if (applyManualScope && _manualScopeStart.HasValue && _manualScopeEnd.HasValue)
            {
                start = Math.Max(start, _manualScopeStart.Value);
                end = Math.Min(end, _manualScopeEnd.Value);
            }

            if (end < start)
            {
                end = start;
            }

            return (start, end);
        }

        private List<AnalysisWindowRow> BuildWindows(ChannelSeries series)
        {
            List<AnalysisWindowRow> rows = [];
            int windowCount = Math.Clamp(series.NumericSamples.Count / 100, 4, 8);
            int chunkSize = Math.Max(1, series.NumericSamples.Count / windowCount);

            for (int index = 0; index < windowCount; index++)
            {
                List<NumericSample> chunk = series.NumericSamples
                    .Skip(index * chunkSize)
                    .Take(index == windowCount - 1 ? int.MaxValue : chunkSize)
                    .ToList();
                if (chunk.Count == 0)
                {
                    continue;
                }

                double average = Average(chunk.Select(sample => sample.NumericValue));
                double delta = chunk.Max(sample => sample.NumericValue) - chunk.Min(sample => sample.NumericValue);
                int outlierCount = CountOutliers(chunk.Select(sample => sample.NumericValue));
                double stdDev = StandardDeviation(chunk.Select(sample => sample.NumericValue));
                DisplayScale scale = ResolveDisplayScale(series);
                string status = ResolveWindowStatus(stdDev, average, outlierCount, chunk.Count);
                string note = BuildWindowNote(series, average, delta, outlierCount);
                rows.Add(new AnalysisWindowRow(
                    $"CUR-{index + 1:00}",
                    FormatTime(chunk.First().ElapsedSeconds),
                    FormatTime(chunk.Last().ElapsedSeconds),
                    IsPtBr ? $"{chunk.Count} amostras" : $"{chunk.Count} samples",
                    FormatValue(average, scale, series.MeasurementType),
                    FormatValue(delta, scale, series.MeasurementType),
                    status,
                    chunk.Max(sample => sample.NumericValue),
                    chunk.Min(sample => sample.NumericValue),
                    average,
                    note,
                    $"{series.DisplayName} {series.MeasurementType} {status} {note}"));
            }

            return rows;
        }

        private string BuildWindowNote(ChannelSeries series, double average, double delta, int outlierCount)
        {
            double relativeDelta = average == 0d ? 0d : Math.Abs(delta / average) * 100d;
            return IsPtBr
                ? $"{series.DisplayName} em {series.MeasurementType}. Variação relativa de {relativeDelta:0.###}% e {outlierCount} ponto(s) fora do padrão estatístico."
                : $"{series.DisplayName} on {series.MeasurementType}. Relative variation of {relativeDelta:0.###}% and {outlierCount} point(s) outside the expected statistical pattern.";
        }

        private string ResolveWindowStatus(double stdDev, double average, int outlierCount, int sampleCount)
        {
            double relativeStdDev = average == 0d ? 0d : Math.Abs(stdDev / average) * 100d;
            double outlierRate = sampleCount == 0 ? 0d : (outlierCount / (double)sampleCount) * 100d;

            if (relativeStdDev > 5d || outlierRate > 10d)
            {
                return IsPtBr ? "Crítico" : "Critical";
            }

            if (relativeStdDev > 1.5d || outlierRate > 3d)
            {
                return IsPtBr ? "Atenção" : "Warning";
            }

            return IsPtBr ? "Estável" : "Stable";
        }

        private List<SynchronizedPair> Synchronize(ChannelSeries left, ChannelSeries right)
        {
            List<SynchronizedPair> pairs = [];
            int leftIndex = 0;
            int rightIndex = 0;
            double tolerance = ResolveSynchronizationTolerance(left.NumericSamples, right.NumericSamples);

            while (leftIndex < left.NumericSamples.Count && rightIndex < right.NumericSamples.Count)
            {
                NumericSample leftSample = left.NumericSamples[leftIndex];
                NumericSample rightSample = right.NumericSamples[rightIndex];
                double delta = leftSample.ElapsedSeconds - rightSample.ElapsedSeconds;

                if (Math.Abs(delta) <= tolerance)
                {
                    pairs.Add(new SynchronizedPair(leftSample, rightSample, delta));
                    leftIndex++;
                    rightIndex++;
                    continue;
                }

                if (delta < 0)
                {
                    leftIndex++;
                }
                else
                {
                    rightIndex++;
                }
            }

            return pairs;
        }

        private static double ResolveSynchronizationTolerance(
            IReadOnlyList<NumericSample> left,
            IReadOnlyList<NumericSample> right)
        {
            double leftRate = EstimateSampleRate(left);
            double rightRate = EstimateSampleRate(right);
            double leftInterval = leftRate <= 0 ? 0.25d : 1d / leftRate;
            double rightInterval = rightRate <= 0 ? 0.25d : 1d / rightRate;
            return Math.Max(0.05d, Math.Max(leftInterval, rightInterval) * 1.5d);
        }

        private static MetricRow? BuildPowerMetric(ChannelSeries left, ChannelSeries right, IReadOnlyList<SynchronizedPair> pairs)
        {
            bool leftVoltage = string.Equals(left.Unit, "V", StringComparison.OrdinalIgnoreCase);
            bool rightVoltage = string.Equals(right.Unit, "V", StringComparison.OrdinalIgnoreCase);
            bool leftCurrent = string.Equals(left.Unit, "A", StringComparison.OrdinalIgnoreCase);
            bool rightCurrent = string.Equals(right.Unit, "A", StringComparison.OrdinalIgnoreCase);
            if ((!leftVoltage || !rightCurrent) && (!rightVoltage || !leftCurrent))
            {
                return null;
            }

            IEnumerable<double> values = pairs.Select(pair =>
                (leftVoltage ? pair.LeftValue : pair.RightValue) *
                (leftCurrent ? pair.LeftValue : pair.RightValue));
            DisplayScale scale = ResolveDisplayScale("W", values, preferredReference: null);
            return new MetricRow("Power", $"{values.Average() * scale.Multiplier:0.####} {scale.DisplayUnit}");
        }

        private static MetricRow? BuildResistanceMetric(ChannelSeries left, ChannelSeries right, IReadOnlyList<SynchronizedPair> pairs)
        {
            bool leftVoltage = string.Equals(left.Unit, "V", StringComparison.OrdinalIgnoreCase);
            bool rightVoltage = string.Equals(right.Unit, "V", StringComparison.OrdinalIgnoreCase);
            bool leftCurrent = string.Equals(left.Unit, "A", StringComparison.OrdinalIgnoreCase);
            bool rightCurrent = string.Equals(right.Unit, "A", StringComparison.OrdinalIgnoreCase);
            if ((!leftVoltage || !rightCurrent) && (!rightVoltage || !leftCurrent))
            {
                return null;
            }

            List<double> resistanceValues = pairs
                .Select(pair =>
                {
                    double voltage = leftVoltage ? pair.LeftValue : pair.RightValue;
                    double current = leftCurrent ? pair.LeftValue : pair.RightValue;
                    return Math.Abs(current) < 1e-9 ? double.NaN : voltage / current;
                })
                .Where(value => !double.IsNaN(value) && !double.IsInfinity(value))
                .ToList();

            if (resistanceValues.Count == 0)
            {
                return null;
            }

            DisplayScale scale = ResolveDisplayScale("O", resistanceValues, preferredReference: null);
            return new MetricRow("Resistance", $"{resistanceValues.Average() * scale.Multiplier:0.####} {scale.DisplayUnit}");
        }

        private static MetricRow? BuildThermalDriftMetric(ChannelSeries left, ChannelSeries right, IReadOnlyList<SynchronizedPair> pairs)
        {
            bool leftTemperature = string.Equals(left.Unit, "°C", StringComparison.OrdinalIgnoreCase) || string.Equals(left.Unit, "Â°C", StringComparison.OrdinalIgnoreCase);
            bool rightTemperature = string.Equals(right.Unit, "°C", StringComparison.OrdinalIgnoreCase) || string.Equals(right.Unit, "Â°C", StringComparison.OrdinalIgnoreCase);
            if (leftTemperature == rightTemperature)
            {
                return null;
            }

            IEnumerable<double> temperatures = pairs.Select(pair => leftTemperature ? pair.LeftValue : pair.RightValue);
            IEnumerable<double> measuredValues = pairs.Select(pair => leftTemperature ? pair.RightValue : pair.LeftValue);
            double? slope = RegressionSlope(temperatures, measuredValues);
            if (!slope.HasValue)
            {
                return null;
            }

            string unit = leftTemperature ? right.Unit : left.Unit;
            DisplayScale scale = ResolveDisplayScale(unit, measuredValues, preferredReference: null);
            return new MetricRow("Thermal drift", $"{slope.Value * scale.Multiplier:0.####} {scale.DisplayUnit}/°C");
        }

        private string FormatPrimaryMetric(ChannelSeries? series, Func<ChannelSeries, double> selector)
        {
            if (series is null || series.NumericSamples.Count == 0)
            {
                return "-";
            }

            return FormatValue(selector(series), ResolveDisplayScale(series), series.MeasurementType);
        }

        private string FormatValue(double value, DisplayScale scale, string? measurementType = null)
        {
            string number = (value * scale.Multiplier).ToString("0.####", CultureInfo.InvariantCulture);
            string unit = MeasurementPresentation.DecorateDisplayedUnit(measurementType, scale.DisplayUnit);
            return string.IsNullOrWhiteSpace(unit) ? number : $"{number} {unit}";
        }

        private static string NormalizeUnit(string? unit)
        {
            if (string.IsNullOrWhiteSpace(unit))
            {
                return string.Empty;
            }

            string normalized = MeasurementPresentation.NormalizeUnit(unit)
                .Replace(MeasurementPresentation.DcSymbol, string.Empty, StringComparison.Ordinal)
                .Replace(MeasurementPresentation.AcSymbol, string.Empty, StringComparison.Ordinal)
                .Trim();

            return normalized switch
            {
                "µV" or "mV" => "V",
                "µA" or "mA" => "A",
                "pF" or "nF" or "µF" => "F",
                "kHz" or "MHz" => "Hz",
                "kΩ" or "MΩ" or "kO" or "MO" or "ohm" or "O" => "Ω",
                _ => normalized
            };
        }

        private static string CompactDecoratedUnit(string? unit)
        {
            if (string.IsNullOrWhiteSpace(unit))
            {
                return string.Empty;
            }

            return unit.Replace(" ", string.Empty, StringComparison.Ordinal);
        }

        private static string FormatNullable(double? value, string format)
        {
            return value.HasValue ? value.Value.ToString(format, CultureInfo.InvariantCulture) : "-";
        }

        private static string FormatDuration(double seconds)
        {
            return TimeSpan.FromSeconds(Math.Max(seconds, 0d)).ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);
        }

        private static string FormatTime(double seconds)
        {
            return TimeSpan.FromSeconds(Math.Max(seconds, 0d)).ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);
        }

        private string ResolveOption(ObservableCollection<string> options, string? preferredValue)
        {
            if (!string.IsNullOrWhiteSpace(preferredValue))
            {
                string? match = options.FirstOrDefault(option => string.Equals(option, preferredValue, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    return match;
                }
            }

            return options.FirstOrDefault() ?? string.Empty;
        }

        private string AllStatusLabel => StatusFilterOptions.FirstOrDefault() ?? string.Empty;
        private string FirstHalfLabel => PeriodFilterOptions.ElementAtOrDefault(1) ?? string.Empty;
        private string SecondHalfLabel => PeriodFilterOptions.ElementAtOrDefault(2) ?? string.Empty;
        private string LastQuarterLabel => PeriodFilterOptions.ElementAtOrDefault(3) ?? string.Empty;

        private static void ReplaceOptions<T>(ObservableCollection<T> target, IEnumerable<T> values)
        {
            target.Clear();
            foreach (T value in values)
            {
                target.Add(value);
            }
        }

        private static double Average(IEnumerable<double> values)
        {
            List<double> materialized = values.ToList();
            return materialized.Count == 0 ? 0d : materialized.Average();
        }

        private static double StandardDeviation(IEnumerable<double> values)
        {
            List<double> materialized = values.ToList();
            if (materialized.Count <= 1)
            {
                return 0d;
            }

            double mean = materialized.Average();
            double variance = materialized.Sum(value => Math.Pow(value - mean, 2d)) / materialized.Count;
            return Math.Sqrt(variance);
        }

        private static int CountOutliers(IEnumerable<double> values)
        {
            List<double> materialized = values.ToList();
            if (materialized.Count < 3)
            {
                return 0;
            }

            double mean = materialized.Average();
            double stdDev = StandardDeviation(materialized);
            if (stdDev <= double.Epsilon)
            {
                return 0;
            }

            return materialized.Count(value => Math.Abs(value - mean) > stdDev * 3d);
        }

        private static double? Correlation(IEnumerable<double> leftValues, IEnumerable<double> rightValues)
        {
            List<double> left = leftValues.ToList();
            List<double> right = rightValues.ToList();
            if (left.Count != right.Count || left.Count < 2)
            {
                return null;
            }

            double leftMean = left.Average();
            double rightMean = right.Average();
            double numerator = 0d;
            double leftDenominator = 0d;
            double rightDenominator = 0d;

            for (int index = 0; index < left.Count; index++)
            {
                double leftDelta = left[index] - leftMean;
                double rightDelta = right[index] - rightMean;
                numerator += leftDelta * rightDelta;
                leftDenominator += leftDelta * leftDelta;
                rightDenominator += rightDelta * rightDelta;
            }

            if (leftDenominator <= double.Epsilon || rightDenominator <= double.Epsilon)
            {
                return null;
            }

            return numerator / Math.Sqrt(leftDenominator * rightDenominator);
        }

        private static double? RegressionSlope(IEnumerable<double> xs, IEnumerable<double> ys)
        {
            List<double> xValues = xs.ToList();
            List<double> yValues = ys.ToList();
            if (xValues.Count != yValues.Count || xValues.Count < 2)
            {
                return null;
            }

            double meanX = xValues.Average();
            double meanY = yValues.Average();
            double numerator = 0d;
            double denominator = 0d;

            for (int index = 0; index < xValues.Count; index++)
            {
                double dx = xValues[index] - meanX;
                numerator += dx * (yValues[index] - meanY);
                denominator += dx * dx;
            }

            return denominator <= double.Epsilon ? null : numerator / denominator;
        }

        private static double EstimateSampleRate(IReadOnlyList<NumericSample> samples)
        {
            if (samples.Count < 2)
            {
                return 0d;
            }

            double duration = samples.Last().ElapsedSeconds - samples.First().ElapsedSeconds;
            return duration <= 0d ? 0d : (samples.Count - 1) / duration;
        }

        private static double ComputeRelativeDispersion(IEnumerable<double> values)
        {
            List<double> materialized = values.ToList();
            if (materialized.Count == 0)
            {
                return 0d;
            }

            double mean = materialized.Average();
            if (Math.Abs(mean) <= double.Epsilon)
            {
                return 0d;
            }

            return (StandardDeviation(materialized) / Math.Abs(mean)) * 100d;
        }

        private static DisplayScale ResolveDisplayScale(ChannelSeries series)
        {
            double? preferredReference = TryParseEngineeringValue(series.ConfiguredRange, out double parsedRange)
                ? Math.Abs(parsedRange)
                : null;
            return ResolveDisplayScale(series.Unit, series.NumericSamples.Select(sample => sample.NumericValue), preferredReference);
        }

        private static DisplayScale ResolveGridDisplayScale(ChannelSeries series)
        {
            return ResolveDisplayScale(series.Unit, series.NumericSamples.Select(sample => sample.NumericValue), preferredReference: null);
        }

        private static DisplayScale ResolveDisplayScale(string? unit, IEnumerable<double> values, double? preferredReference)
        {
            string normalizedUnit = NormalizeUnit(unit);
            if (string.IsNullOrWhiteSpace(normalizedUnit))
            {
                return new DisplayScale(string.Empty, 1d);
            }

            double reference = preferredReference.GetValueOrDefault();
            if (reference <= 0d)
            {
                reference = values.Select(Math.Abs).DefaultIfEmpty(0d).Max();
            }

            if (reference <= 0d)
            {
                return new DisplayScale(normalizedUnit, 1d);
            }

            return normalizedUnit switch
            {
                "V" => reference < 1e-3 ? new DisplayScale("µV", 1e6) :
                       reference < 1d ? new DisplayScale("mV", 1e3) :
                       new DisplayScale("V", 1d),
                "A" => reference < 1e-3 ? new DisplayScale("µA", 1e6) :
                       reference < 1d ? new DisplayScale("mA", 1e3) :
                       new DisplayScale("A", 1d),
                "Ω" => reference >= 1e6 ? new DisplayScale("MΩ", 1e-6) :
                       reference >= 1e3 ? new DisplayScale("kΩ", 1e-3) :
                       new DisplayScale("Ω", 1d),
                "F" => reference < 1e-9 ? new DisplayScale("pF", 1e12) :
                       reference < 1e-6 ? new DisplayScale("nF", 1e9) :
                       reference < 1e-3 ? new DisplayScale("µF", 1e6) :
                       new DisplayScale("F", 1d),
                "Hz" => reference >= 1e6 ? new DisplayScale("MHz", 1e-6) :
                        reference >= 1e3 ? new DisplayScale("kHz", 1e-3) :
                        new DisplayScale("Hz", 1d),
                "W" => reference < 1e-6 ? new DisplayScale("µW", 1e6) :
                       reference < 1e-3 ? new DisplayScale("mW", 1e3) :
                       new DisplayScale("W", 1d),
                "Wh" => reference < 1e-6 ? new DisplayScale("µWh", 1e6) :
                        reference < 1e-3 ? new DisplayScale("mWh", 1e3) :
                        reference >= 1e3 ? new DisplayScale("kWh", 1e-3) :
                        new DisplayScale("Wh", 1d),
                _ => new DisplayScale(normalizedUnit, 1d)
            };
        }

        private List<DerivedQuantityOption> BuildDerivedQuantityOptions(ChannelSeries left, ChannelSeries right)
        {
            List<DerivedQuantityOption> options = [];
            bool hasVoltage = IsVoltage(left) || IsVoltage(right);
            bool hasCurrent = IsCurrent(left) || IsCurrent(right);
            bool hasResistance = IsResistance(left) || IsResistance(right);

            if (hasVoltage && hasCurrent)
            {
                options.Add(new DerivedQuantityOption("power", IsPtBr ? "Potência" : "Power", "W"));
                options.Add(new DerivedQuantityOption("resistance", IsPtBr ? "Resistência calculada" : "Calculated resistance", "O"));
                options.Add(new DerivedQuantityOption("energy", IsPtBr ? "Energia acumulada" : "Accumulated energy", "Wh"));
            }

            if (hasVoltage && hasResistance)
            {
                options.Add(new DerivedQuantityOption("current", IsPtBr ? "Corrente calculada" : "Calculated current", "A"));
            }

            if (hasCurrent && hasResistance)
            {
                options.Add(new DerivedQuantityOption("voltage", IsPtBr ? "Tensão calculada" : "Calculated voltage", "V"));
            }

            return options;
        }

        private List<DerivedSample> BuildDerivedSamples(string derivedKey, ChannelSeries left, ChannelSeries right)
        {
            List<DerivedSample> samples = [];
            double accumulatedEnergy = 0d;
            double? previousElapsed = null;

            foreach (SynchronizedPair pair in Synchronize(left, right))
            {
                double elapsed = (pair.Left.ElapsedSeconds + pair.Right.ElapsedSeconds) * 0.5d;
                DateTime timestamp = pair.Left.SampleTimestamp <= pair.Right.SampleTimestamp
                    ? pair.Left.SampleTimestamp
                    : pair.Right.SampleTimestamp;

                if (!TryResolveElectricalValues(left, right, pair, out double? voltage, out double? current, out double? resistance))
                {
                    continue;
                }

                double? power = voltage.HasValue && current.HasValue
                    ? voltage.Value * current.Value
                    : null;

                if (string.Equals(derivedKey, "energy", StringComparison.OrdinalIgnoreCase) && power.HasValue)
                {
                    double deltaSeconds = previousElapsed.HasValue
                        ? Math.Max(elapsed - previousElapsed.Value, 0d)
                        : 0d;

                    accumulatedEnergy += (power.Value * deltaSeconds) / 3600d;
                    previousElapsed = elapsed;
                }

                double? numericValue = derivedKey switch
                {
                    "power" when power.HasValue => power.Value,
                    "resistance" when voltage.HasValue && current.HasValue && Math.Abs(current.Value) >= 1e-12 => voltage.Value / current.Value,
                    "current" when voltage.HasValue && resistance.HasValue && Math.Abs(resistance.Value) >= 1e-12 => voltage.Value / resistance.Value,
                    "voltage" when current.HasValue && resistance.HasValue => current.Value * resistance.Value,
                    "energy" when power.HasValue => accumulatedEnergy,
                    _ => null
                };

                if (!numericValue.HasValue || double.IsNaN(numericValue.Value) || double.IsInfinity(numericValue.Value))
                {
                    continue;
                }

                samples.Add(new DerivedSample(elapsed, timestamp, numericValue.Value));
            }

            return samples;
        }

        private static bool TryResolveElectricalValues(
            ChannelSeries left,
            ChannelSeries right,
            SynchronizedPair pair,
            out double? voltage,
            out double? current,
            out double? resistance)
        {
            voltage = null;
            current = null;
            resistance = null;

            if (IsVoltage(left))
            {
                voltage = pair.LeftValue;
            }
            else if (IsVoltage(right))
            {
                voltage = pair.RightValue;
            }

            if (IsCurrent(left))
            {
                current = pair.LeftValue;
            }
            else if (IsCurrent(right))
            {
                current = pair.RightValue;
            }

            if (IsResistance(left))
            {
                resistance = pair.LeftValue;
            }
            else if (IsResistance(right))
            {
                resistance = pair.RightValue;
            }

            return voltage.HasValue || current.HasValue || resistance.HasValue;
        }

        private static bool IsVoltage(ChannelSeries series) => string.Equals(NormalizeUnit(series.Unit), "V", StringComparison.OrdinalIgnoreCase);
        private static bool IsCurrent(ChannelSeries series) => string.Equals(NormalizeUnit(series.Unit), "A", StringComparison.OrdinalIgnoreCase);
        private static bool IsResistance(ChannelSeries series)
        {
            string unit = NormalizeUnit(series.Unit);
            return string.Equals(unit, "O", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(unit, "ohm", StringComparison.OrdinalIgnoreCase) ||
                   series.MeasurementType.Contains("Resistance", StringComparison.OrdinalIgnoreCase);
        }

        private sealed record ChannelSeries(
            InstrumentKind Kind,
            string DisplayName,
            string MeasurementType,
            string ConfiguredRange,
            string Unit,
            IReadOnlyList<NumericSample> NumericSamples)
        {
            public double DurationSeconds => NumericSamples.Count == 0
                ? 0d
                : NumericSamples.Last().ElapsedSeconds - NumericSamples.First().ElapsedSeconds;
        }

        private sealed record NumericSample(double ElapsedSeconds, DateTime SampleTimestamp, double NumericValue);
        private sealed record DerivedSample(double ElapsedSeconds, DateTime SampleTimestamp, double NumericValue);
        private sealed record DisplayScale(string DisplayUnit, double Multiplier);
        private sealed record MeasurementSelectionResult(
            double ElapsedDifference,
            double? AverageMeasurement,
            string Unit,
            TimeSpan TimestampDifference);

        private sealed record SynchronizedPair(NumericSample Left, NumericSample Right, double DeltaSeconds)
        {
            public double LeftValue => Left.NumericValue;
            public double RightValue => Right.NumericValue;
        }

        public sealed record PlotSeriesDefinition(InstrumentKind Kind, string Label, double[] Xs, double[] Ys, string Unit);
        public sealed record DerivedSeriesDefinition(string Label, double[] Xs, double[] Ys, string Unit);
        public sealed record HistogramDefinition(double[] Values, string Unit);
        public sealed record MeasurementGridRow(
            string ElapsedSeconds,
            string Measurement,
            string Unit,
            string SampleTimestamp,
            string RawMeasurement,
            double ElapsedSecondsValue,
            double? MeasurementValue,
            DateTime SampleTimestampValue);
        public sealed record DerivedQuantityOption(string Key, string Label, string Unit);

        public sealed class AnalysisWindowRow
        {
            public AnalysisWindowRow(string code, string cursorStart, string cursorEnd, string samplesInRange, string averageValue, string deltaValue, string status, double maximum, double minimum, double average, string notes, string searchIndex)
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
                SearchIndex = searchIndex;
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
            public string SearchIndex { get; }
        }

        public sealed record StageSummaryRow(string Name, string SampleCount, string AverageValue, string MinimumValue, string MaximumValue, string StdDevValue, string OutlierCount);
        public sealed record MetricRow(string Label, string Value);
        public sealed record HistogramSpecificationDefinition(double LowerSpecLimit, double UpperSpecLimit);
    }
}



