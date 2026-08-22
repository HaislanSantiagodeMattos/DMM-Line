using DMM_Line.Common.Configuration;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Workspace;
using DMM_Line.ViewModels.Formatting;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class HomeViewModel : LocalizedViewModelBase
    {
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
        private readonly ISimulationModeService? _simulationModeService;
        private readonly AcquisitionViewModel? _acquisitionViewModel;
        private readonly AnalysisViewModel? _analysisViewModel;
        private readonly IWorkspaceFileService? _workspaceFileService;

        public HomeViewModel()
            : this(new LocalizationService(), instrumentConnectionService: null, simulationModeService: null, acquisitionViewModel: null, analysisViewModel: null, workspaceFileService: null)
        {
        }

        public HomeViewModel(LocalizationService localizationService)
            : this(localizationService, instrumentConnectionService: null, simulationModeService: null, acquisitionViewModel: null, analysisViewModel: null, workspaceFileService: null)
        {
        }

        public HomeViewModel(
            LocalizationService localizationService,
            IInstrumentConnectionService? instrumentConnectionService,
            ISimulationModeService? simulationModeService,
            AcquisitionViewModel? acquisitionViewModel,
            AnalysisViewModel? analysisViewModel,
            IWorkspaceFileService? workspaceFileService)
            : base(localizationService)
        {
            _instrumentConnectionService = instrumentConnectionService;
            _simulationModeService = simulationModeService;
            _acquisitionViewModel = acquisitionViewModel;
            _analysisViewModel = analysisViewModel;
            _workspaceFileService = workspaceFileService;

            if (_instrumentConnectionService is not null)
            {
                _instrumentConnectionService.ConnectionStateChanged += HandleConnectionStateChanged;
            }

            if (_simulationModeService is not null)
            {
                _simulationModeService.SimulationModeChanged += HandleSimulationModeChanged;
            }

            RefreshWorkspaceInfo();
        }

        public string Title => T("HomeTitle");
        public string Subtitle => IsPtBr
            ? "Resumo operacional da bancada, da aquisição e dos arquivos recentes."
            : "Operational summary of the bench, the acquisition, and recent files.";

        public string HantekTitle => "HDM3065";
        public string Ty720Title => "Yokogawa TY720";
        public string HpTitle => "HP 3478A";
        public string HantekStatus => FormatConnectionStatus(InstrumentKind.HantekHdm3065);
        public string Ty720Status => FormatConnectionStatus(InstrumentKind.YokogawaTy720);
        public string HpStatus => FormatConnectionStatus(InstrumentKind.Hp3478A);
        public string HantekStatusState => IsConnected(InstrumentKind.HantekHdm3065) ? "Success" : "Neutral";
        public string Ty720StatusState => IsConnected(InstrumentKind.YokogawaTy720) ? "Success" : "Neutral";
        public string HpStatusState => IsConnected(InstrumentKind.Hp3478A) ? "Success" : "Neutral";
        public string HantekConfigurationLabel => IsPtBr ? "Configuração ativa" : "Active configuration";
        public string Ty720ConfigurationLabel => IsPtBr ? "Modo monitorado" : "Monitored mode";
        public string HpConfigurationLabel => IsPtBr ? "Configuração ativa" : "Active configuration";
        public string HantekConfigurationSummary => BuildHantekConfigurationSummary();
        public string Ty720ConfigurationSummary => BuildTy720ConfigurationSummary();
        public string HpConfigurationSummary => BuildHpConfigurationSummary();

        public string AcquisitionTitle => IsPtBr ? "Estado operacional" : "Operational state";
        public string AcquisitionStatus => BuildAcquisitionStatus();
        public string AcquisitionStatusState => BuildAcquisitionStatusState();
        public string SimulationLabel => IsPtBr ? "Simulação" : "Simulation";
        public string SimulationStatus => _simulationModeService?.IsEnabled == true
            ? (IsPtBr ? "Ativo" : "Enabled")
            : (IsPtBr ? "Inativo" : "Disabled");
        public string SimulationStatusState => _simulationModeService?.IsEnabled == true ? "Warning" : "Neutral";

        public string LastSessionTitle => IsPtBr ? "Último arquivo .dmm" : "Most recent .dmm file";
        public string LastSessionName { get; private set; } = "-";
        public string LastSessionDate { get; private set; } = "-";
        public string LastAnalysisTitle => IsPtBr ? "Última análise aberta" : "Most recently opened analysis";
        public string LastAnalysisName { get; private set; } = "-";
        public string LastAnalysisDate { get; private set; } = "-";

        public string TestsFolderTitle => IsPtBr ? "Ensaios salvos" : "Saved tests";
        public string TestsFolderCount { get; private set; } = "0";
        public string TestsFolderPath => GetTestsDirectory();

        public string LastReportTitle => IsPtBr ? "Último PDF exportado" : "Most recently exported PDF";
        public string LastReportName { get; private set; } = "-";
        public string LastReportDate { get; private set; } = "-";
        public string ReportsFolderTitle => IsPtBr ? "PDFs exportados" : "Exported PDFs";
        public string ReportsFolderCount { get; private set; } = "0";
        public string ReportsFolderPath => GetReportsDirectory();

        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        public void RefreshWorkspaceInfo()
        {
            WorkspaceFileInfo? latestSession = _workspaceFileService?.GetLatestFile(GetTestsDirectory(), "*.dmm");
            LastSessionName = latestSession?.Name ?? "-";
            LastSessionDate = latestSession?.LastWriteTime.ToString("dd/MM/yyyy HH:mm:ss") ?? "-";
            TestsFolderCount = (_workspaceFileService?.CountFiles(GetTestsDirectory(), "*.dmm") ?? 0).ToString("0");

            LastAnalysisName = string.IsNullOrWhiteSpace(_analysisViewModel?.LoadedSessionName)
                ? "-"
                : _analysisViewModel.LoadedSessionName;
            LastAnalysisDate = string.IsNullOrWhiteSpace(_analysisViewModel?.SummaryTestDateValue)
                ? "-"
                : _analysisViewModel.SummaryTestDateValue;

            WorkspaceFileInfo? latestReport = _workspaceFileService?.GetLatestFile(GetReportsDirectory(), "*.pdf");
            LastReportName = latestReport?.Name ?? "-";
            LastReportDate = latestReport?.LastWriteTime.ToString("dd/MM/yyyy HH:mm:ss") ?? "-";
            ReportsFolderCount = (_workspaceFileService?.CountFiles(GetReportsDirectory(), "*.pdf") ?? 0).ToString("0");

            OnPropertyChanged(nameof(LastSessionName));
            OnPropertyChanged(nameof(LastSessionDate));
            OnPropertyChanged(nameof(LastAnalysisName));
            OnPropertyChanged(nameof(LastAnalysisDate));
            OnPropertyChanged(nameof(TestsFolderCount));
            OnPropertyChanged(nameof(LastReportName));
            OnPropertyChanged(nameof(LastReportDate));
            OnPropertyChanged(nameof(ReportsFolderCount));
            OnPropertyChanged(nameof(HantekConfigurationSummary));
            OnPropertyChanged(nameof(Ty720ConfigurationSummary));
            OnPropertyChanged(nameof(HpConfigurationSummary));
            OnPropertyChanged(nameof(AcquisitionStatus));
            OnPropertyChanged(nameof(AcquisitionStatusState));
            OnPropertyChanged(nameof(SimulationStatus));
            OnPropertyChanged(nameof(SimulationStatusState));
        }

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(HantekStatus));
            OnPropertyChanged(nameof(Ty720Status));
            OnPropertyChanged(nameof(HpStatus));
            OnPropertyChanged(nameof(HantekConfigurationLabel));
            OnPropertyChanged(nameof(Ty720ConfigurationLabel));
            OnPropertyChanged(nameof(HpConfigurationLabel));
            OnPropertyChanged(nameof(HantekConfigurationSummary));
            OnPropertyChanged(nameof(Ty720ConfigurationSummary));
            OnPropertyChanged(nameof(HpConfigurationSummary));
            OnPropertyChanged(nameof(AcquisitionTitle));
            OnPropertyChanged(nameof(AcquisitionStatus));
            OnPropertyChanged(nameof(SimulationLabel));
            OnPropertyChanged(nameof(SimulationStatus));
            OnPropertyChanged(nameof(LastSessionTitle));
            OnPropertyChanged(nameof(LastAnalysisTitle));
            OnPropertyChanged(nameof(TestsFolderTitle));
            OnPropertyChanged(nameof(LastReportTitle));
            OnPropertyChanged(nameof(ReportsFolderTitle));
            RefreshWorkspaceInfo();
        }

        private string BuildHantekConfigurationSummary()
        {
            return BuildConfigurationSummary(
                InstrumentKind.HantekHdm3065,
                _acquisitionViewModel?.HantekDisplayStatus,
                MeasurementPresentation.NormalizeMeasurementType(_acquisitionViewModel?.SelectedHantekMeasurementType),
                _acquisitionViewModel?.SelectedHantekNplc,
                _acquisitionViewModel?.HantekAcquisitionSampleRate,
                _acquisitionViewModel?.SelectedHantekRange);
        }

        private string BuildHpConfigurationSummary()
        {
            return BuildConfigurationSummary(
                InstrumentKind.Hp3478A,
                _acquisitionViewModel?.HpDisplayStatus,
                MeasurementPresentation.NormalizeMeasurementType(_acquisitionViewModel?.SelectedHpMeasurementType),
                _acquisitionViewModel?.SelectedHpResolution,
                _acquisitionViewModel?.HpAcquisitionSampleRate,
                _acquisitionViewModel?.SelectedHpRange);
        }

        private string BuildTy720ConfigurationSummary()
        {
            return BuildConfigurationSummary(
                InstrumentKind.YokogawaTy720,
                _acquisitionViewModel?.Ty720DisplayStatus,
                MeasurementPresentation.NormalizeMeasurementType(_acquisitionViewModel?.SelectedTy720MeasurementType),
                IsPtBr ? "Painel frontal" : "Front panel",
                _acquisitionViewModel?.Ty720AcquisitionSampleRate,
                range: null);
        }

        private string BuildConfigurationSummary(
            InstrumentKind kind,
            string? displayStatus,
            string? measurementType,
            string? precisionSetting,
            string? sampleRate,
            string? range)
        {
            if (!IsConnected(kind))
            {
                return IsPtBr ? "Sem instrumento conectado." : "No instrument connected.";
            }

            if (!string.IsNullOrWhiteSpace(displayStatus))
            {
                return displayStatus;
            }

            List<string> parts = new();

            if (!string.IsNullOrWhiteSpace(measurementType))
            {
                parts.Add(measurementType);
            }

            if (!string.IsNullOrWhiteSpace(precisionSetting))
            {
                parts.Add(precisionSetting);
            }

            if (!string.IsNullOrWhiteSpace(sampleRate))
            {
                parts.Add(sampleRate);
            }

            if (!string.IsNullOrWhiteSpace(range))
            {
                parts.Add(range);
            }

            return parts.Count > 0
                ? string.Join(" | ", parts)
                : (IsPtBr ? "Aguardando configuração." : "Waiting for configuration.");
        }

        private string BuildAcquisitionStatus()
        {
            if (_acquisitionViewModel?.IsAcquisitionRunning == true && _acquisitionViewModel.IsAcquisitionPaused)
            {
                return IsPtBr ? "Aquisição pausada" : "Acquisition paused";
            }

            if (_acquisitionViewModel?.IsAcquisitionRunning == true)
            {
                return IsPtBr ? "Aquisição em andamento" : "Acquisition running";
            }

            if (IsConnected(InstrumentKind.HantekHdm3065) || IsConnected(InstrumentKind.YokogawaTy720) || IsConnected(InstrumentKind.Hp3478A))
            {
                return IsPtBr ? "Pronto para iniciar a aquisição" : "Ready to start acquisition";
            }

            return IsPtBr ? "Aguardando instrumentos" : "Waiting for instruments";
        }

        private string BuildAcquisitionStatusState()
        {
            if (_acquisitionViewModel?.IsAcquisitionRunning == true && _acquisitionViewModel.IsAcquisitionPaused)
            {
                return "Warning";
            }

            if (_acquisitionViewModel?.IsAcquisitionRunning == true)
            {
                return "Success";
            }

            return "Neutral";
        }

        private string FormatConnectionStatus(InstrumentKind kind)
        {
            return IsConnected(kind)
                ? (IsPtBr ? "Conectado" : "Connected")
                : (IsPtBr ? "Desconectado" : "Disconnected");
        }

        private bool IsConnected(InstrumentKind kind)
            => _instrumentConnectionService?.IsConnected(kind) == true;

        private void HandleConnectionStateChanged(object? sender, InstrumentConnectionStateChangedEventArgs e)
        {
            DispatchToUi(() =>
            {
                OnPropertyChanged(nameof(HantekStatus));
                OnPropertyChanged(nameof(Ty720Status));
                OnPropertyChanged(nameof(HpStatus));
                OnPropertyChanged(nameof(HantekStatusState));
                OnPropertyChanged(nameof(Ty720StatusState));
                OnPropertyChanged(nameof(HpStatusState));
                OnPropertyChanged(nameof(HantekConfigurationSummary));
                OnPropertyChanged(nameof(Ty720ConfigurationSummary));
                OnPropertyChanged(nameof(HpConfigurationSummary));
                OnPropertyChanged(nameof(AcquisitionStatus));
                OnPropertyChanged(nameof(AcquisitionStatusState));
            });
        }

        private void HandleSimulationModeChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(SimulationStatus));
            OnPropertyChanged(nameof(SimulationStatusState));
        }

        private string GetTestsDirectory()
            => _workspaceFileService?.GetTestsDirectory() ?? "-";

        private string GetReportsDirectory()
            => _workspaceFileService?.GetReportsDirectory() ?? "-";
    }
}

