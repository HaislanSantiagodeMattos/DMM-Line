using System.Collections.ObjectModel;
using System.Globalization;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Measurements;
using DMM_Line.Common.Tests;
using DMM_Line.Common.Workspace;
using DMM_Line.ViewModels.Formatting;
using DMM_Line.ViewModels.Instruments;
using DMM_Line.ViewModels.Localization;
using DMM_Line.ViewModels.Services;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class AcquisitionViewModel : LocalizedViewModelBase
    {
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
        private readonly IHp3478ASettingsService _hp3478ASettingsService;
        private readonly IAcquisitionTestFileService? _acquisitionTestFileService;
        private readonly IWorkspaceFileService? _workspaceFileService;
        private readonly IUserDialogService? _userDialogService;
        private string? _selectedHantekNplc;
        private string? _selectedHantekMeasurementType;
        private string? _selectedHantekRange;
        private string? _selectedTy720MeasurementType;
        private string? _selectedHpResolution;
        private string? _selectedHpMeasurementType;
        private string? _selectedHpRange;
        private string _hantekDisplayMode = string.Empty;
        private string _ty720DisplayMode = string.Empty;
        private string _hpDisplayMode = string.Empty;
        private string _hantekDisplayRange = string.Empty;
        private string _ty720DisplayRange = string.Empty;
        private string _hpDisplayRange = string.Empty;
        private string _hantekDisplayStatus = string.Empty;
        private string _ty720DisplayStatus = string.Empty;
        private string _hpDisplayStatus = string.Empty;
        private string _hantekDisplayUnit = string.Empty;
        private string _ty720DisplayUnit = string.Empty;
        private string _hpDisplayUnit = string.Empty;
        private string _hantekDisplayValue = string.Empty;
        private string _hantekAcquisitionPerformance = string.Empty;
        private string _ty720DisplayValue = string.Empty;
        private string _hpDisplayValue = string.Empty;
        private string _elapsedValue = "00:00:00";
        private string _selectedPeriodHours = "00";
        private string _selectedPeriodMinutes = "00";
        private string _selectedPeriodSeconds = "00";
        private string _testDescription = string.Empty;
        private string _testSaveStatus = string.Empty;
        private string? _lastAppliedHantekFunction;
        private string? _lastAppliedHantekNplc;
        private string? _lastConfirmedHantekRange;
        private string? _lastConfirmedHpRange;
        private bool _isAcquisitionRunning;
        private bool _isAcquisitionPaused;
        private bool _canSaveAcquisition;

        public AcquisitionViewModel()
            : this(new LocalizationService(), instrumentConnectionService: null, new Hp3478ASettingsService(), acquisitionTestFileService: null, workspaceFileService: null, userDialogService: null)
        {
        }

        public AcquisitionViewModel(
            LocalizationService localizationService,
            IInstrumentConnectionService? instrumentConnectionService,
            IHp3478ASettingsService hp3478ASettingsService,
            IAcquisitionTestFileService? acquisitionTestFileService,
            IWorkspaceFileService? workspaceFileService,
            IUserDialogService? userDialogService)
            : base(localizationService)
        {
            _instrumentConnectionService = instrumentConnectionService;
            _hp3478ASettingsService = hp3478ASettingsService;
            _acquisitionTestFileService = acquisitionTestFileService;
            _workspaceFileService = workspaceFileService;
            _userDialogService = userDialogService;

            HantekSampleRows = new ObservableCollection<AcquisitionSampleRow>();
            Ty720SampleRows = new ObservableCollection<AcquisitionSampleRow>();
            HpSampleRows = new ObservableCollection<AcquisitionSampleRow>();

            HantekNplcOptions = new ObservableCollection<string>(HantekHdm3065Functions.NplcOptions);
            HantekMeasurementTypeOptions = new ObservableCollection<string>(HantekHdm3065Functions.MeasurementTypeOptions);
            HantekRangeOptions = new ObservableCollection<string>();

            Ty720MeasurementTypeOptions = new ObservableCollection<string>(Ty720Functions.MeasurementTypeOptions);

            HpResolutionOptions = new ObservableCollection<string>(Hp3478AFunctions.ResolutionOptions);
            HpMeasurementTypeOptions = new ObservableCollection<string>(Hp3478AFunctions.MeasurementTypeOptions);
            HpRangeOptions = new ObservableCollection<string>();

            SelectedTy720MeasurementType = Ty720MeasurementTypeOptions.FirstOrDefault();

            if (_instrumentConnectionService is not null)
            {
                _instrumentConnectionService.ConnectionStateChanged += HandleConnectionStateChanged;
            }

            _hp3478ASettingsService.SettingsChanged += HandleHp3478ASettingsChanged;
        }

        public string Title => T("AcquisitionTitle");
        public string Subtitle => T("AcquisitionSubtitle");
        public string DisplayTitle => T("AcquisitionDisplayTitle");
        public string HantekDisplayHeader => "HDM3065";
        public string Ty720DisplayHeader => "TY720";
        public string HpDisplayHeader => "HP 3478A";

        public string HantekDisplayMode
        {
            get => _hantekDisplayMode;
            private set => SetProperty(ref _hantekDisplayMode, value);
        }

        public string HpDisplayMode
        {
            get => _hpDisplayMode;
            private set => SetProperty(ref _hpDisplayMode, value);
        }

        public string Ty720DisplayMode
        {
            get => _ty720DisplayMode;
            private set => SetProperty(ref _ty720DisplayMode, value);
        }

        public string HantekDisplayRange
        {
            get => _hantekDisplayRange;
            private set => SetProperty(ref _hantekDisplayRange, value);
        }

        public string HpDisplayRange
        {
            get => _hpDisplayRange;
            private set => SetProperty(ref _hpDisplayRange, value);
        }

        public string Ty720DisplayRange
        {
            get => _ty720DisplayRange;
            private set => SetProperty(ref _ty720DisplayRange, value);
        }

        public string HantekDisplayStatus
        {
            get => _hantekDisplayStatus;
            private set => SetProperty(ref _hantekDisplayStatus, value);
        }

        public string HpDisplayStatus
        {
            get => _hpDisplayStatus;
            private set => SetProperty(ref _hpDisplayStatus, value);
        }

        public string Ty720DisplayStatus
        {
            get => _ty720DisplayStatus;
            private set => SetProperty(ref _ty720DisplayStatus, value);
        }

        public string HantekDisplayUnit
        {
            get => _hantekDisplayUnit;
            private set => SetProperty(ref _hantekDisplayUnit, value);
        }

        public string HpDisplayUnit
        {
            get => _hpDisplayUnit;
            private set => SetProperty(ref _hpDisplayUnit, value);
        }

        public string Ty720DisplayUnit
        {
            get => _ty720DisplayUnit;
            private set => SetProperty(ref _ty720DisplayUnit, value);
        }

        public string DisplayMode => HantekDisplayMode;
        public string DisplayRange => HantekDisplayRange;
        public string DisplayStatus => HantekDisplayStatus;
        public string DisplayUnit => HantekDisplayUnit;
        public string ControlTitle => T("AcquisitionControlTitle");
        public string PeriodLabel => T("AcquisitionPeriodLabel");
        public string ElapsedLabel => T("AcquisitionElapsedLabel");
        public string SaveRawLabel => T("AcquisitionSaveRawLabel");
        public string StartButton => IsPtBr ? "Iniciar" : "Start";
        public string PauseButton => T("AcquisitionPauseButton");
        public string StopButton => IsPtBr ? "Parar" : "Stop";
        public string SaveButton => IsPtBr ? "Salvar" : "Save";
        public string TestDescriptionLabel => IsPtBr ? "Descrição do teste" : "Test description";
        public string TestDescriptionPlaceholder => IsPtBr
            ? "Insira uma breve descrição do teste"
            : "Enter a brief test description";
        public string ChartTitle => IsPtBr ? "Gráfico da aquisição" : "Acquisition chart";
        public string TimeAxisLabel => IsPtBr ? "Tempo (s)" : "Time (s)";
        public string MeasuredValueAxisLabel => IsPtBr ? "Valor medido" : "Measured value";
        public string SignalTab => T("AcquisitionSignalTab");
        public string SamplesGridTitle => IsPtBr ? "Medições coletadas" : "Collected measurements";
        public string HantekSamplesTab => "HDM3065";
        public string Ty720SamplesTab => "TY720";
        public string HpSamplesTab => "HP 3478A";
        public string SampleMeasurementColumn => IsPtBr ? "Medição" : "Measurement";
        public string SampleUnitColumn => IsPtBr ? "Unidade" : "Unit";
        public string SampleDateTimeColumn => IsPtBr ? "Data e hora" : "Date and time";
        public string HantekTabTitle => "HDM3065";
        public string Ty720TabTitle => "TY720";
        public string HpTabTitle => "HP 3478A";
        public string HantekNplcLabel => "NPLC";
        public string HantekMeasurementTypeLabel => IsPtBr ? "Função de medição" : "Measurement function";
        public string HantekRangeLabel => IsPtBr ? "Faixa" : "Range";
        public string HantekSampleRateInfo => BuildHantekSampleRateInfo(SelectedHantekNplc);
        public string HpResolutionLabel => IsPtBr ? "Resolução" : "Resolution";
        public string HpMeasurementTypeLabel => IsPtBr ? "Função de medição" : "Measurement function";
        public string HpRangeLabel => IsPtBr ? "Faixa" : "Range";
        public string HpSampleRateInfo => BuildHpSampleRateInfo(SelectedHpResolution, SelectedHpMeasurementType, SelectedHpRange);
        public string Ty720FrontPanelLabel => IsPtBr ? "Controle do instrumento" : "Instrument control";
        public string Ty720FrontPanelInfo => Ty720Functions.DescribeOperatingMode(IsPtBr);
        public string Ty720MeasurementTypeLabel => IsPtBr ? "Função monitorada" : "Monitored function";
        public string Ty720SampleRateInfo => IsPtBr
            ? "A comunicação do TY720 é fixa em 9600 bps. Esta taxa de amostragem é uma limitação operacional do software para leitura estável por RR, não uma reconfiguração do multímetro."
            : "The TY720 communication is fixed at 9600 bps. This sample rate is an application-side limit for stable RR polling, not a reconfiguration of the multimeter.";

        public ObservableCollection<string> HantekNplcOptions { get; }
        public ObservableCollection<string> HantekMeasurementTypeOptions { get; }
        public ObservableCollection<string> HantekRangeOptions { get; }
        public ObservableCollection<string> Ty720MeasurementTypeOptions { get; }
        public ObservableCollection<string> HpResolutionOptions { get; }
        public ObservableCollection<string> HpMeasurementTypeOptions { get; }
        public ObservableCollection<string> HpRangeOptions { get; }

        public string? SelectedHantekNplc
        {
            get => _selectedHantekNplc;
            set
            {
                if (SetProperty(ref _selectedHantekNplc, value))
                {
                    OnPropertyChanged(nameof(HantekAcquisitionSampleRate));
                    OnPropertyChanged(nameof(HantekSampleRateInfo));
                }
            }
        }

        public string? HantekAcquisitionSampleRate => HantekHdm3065Functions.GetMaximumSampleRate(SelectedHantekNplc);

        public string? SelectedHantekMeasurementType
        {
            get => _selectedHantekMeasurementType;
            set
            {
                value = MeasurementPresentation.NormalizeMeasurementType(value);
                if (SetProperty(ref _selectedHantekMeasurementType, value))
                {
                    UpdateHantekRangeOptions(value);
                }
            }
        }

        public string? SelectedHantekRange
        {
            get => _selectedHantekRange;
            set => SetProperty(ref _selectedHantekRange, value);
        }

        public bool IsHantekRangeEnabled => HantekRangeOptions.Count > 0;

        public string? Ty720AcquisitionSampleRate => IsTy720CapacitanceMeasurement
            ? Ty720Functions.ConsecutiveAcquisitionMode
            : Ty720Functions.GetMaximumSampleRate(SelectedTy720MeasurementType);

        public bool IsTy720CapacitanceMeasurement =>
            Ty720Functions.IsCapacitanceMeasurement(SelectedTy720MeasurementType);

        public string? SelectedTy720MeasurementType
        {
            get => _selectedTy720MeasurementType;
            set
            {
                value = MeasurementPresentation.NormalizeMeasurementType(value);
                if (SetProperty(ref _selectedTy720MeasurementType, value))
                {
                    OnPropertyChanged(nameof(Ty720AcquisitionSampleRate));
                    OnPropertyChanged(nameof(IsTy720CapacitanceMeasurement));
                }
            }
        }

        public string? SelectedHpResolution
        {
            get => _selectedHpResolution;
            set
            {
                if (SetProperty(ref _selectedHpResolution, value))
                {
                    OnPropertyChanged(nameof(HpAcquisitionSampleRate));
                    OnPropertyChanged(nameof(HpSampleRateInfo));
                }
            }
        }

        public string? HpAcquisitionSampleRate => Hp3478AFunctions.GetMaximumSampleRate(
            SelectedHpResolution,
            _hp3478ASettingsService.PowerLineFrequency);

        public string? SelectedHpMeasurementType
        {
            get => _selectedHpMeasurementType;
            set
            {
                value = MeasurementPresentation.NormalizeMeasurementType(value);
                if (SetProperty(ref _selectedHpMeasurementType, value))
                {
                    UpdateHpRangeOptions(value);
                    OnPropertyChanged(nameof(HpAcquisitionSampleRate));
                    OnPropertyChanged(nameof(HpSampleRateInfo));
                }
            }
        }

        public string? SelectedHpRange
        {
            get => _selectedHpRange;
            set
            {
                if (SetProperty(ref _selectedHpRange, value))
                {
                    OnPropertyChanged(nameof(HpAcquisitionSampleRate));
                    OnPropertyChanged(nameof(HpSampleRateInfo));
                }
            }
        }

        public bool IsHpRangeEnabled => HpRangeOptions.Count > 0;

        public string HantekDisplayValue
        {
            get => _hantekDisplayValue;
            private set => SetProperty(ref _hantekDisplayValue, value);
        }

        public string HantekAcquisitionPerformance
        {
            get => _hantekAcquisitionPerformance;
            private set => SetProperty(ref _hantekAcquisitionPerformance, value);
        }

        public string HpDisplayValue
        {
            get => _hpDisplayValue;
            private set => SetProperty(ref _hpDisplayValue, value);
        }

        public string Ty720DisplayValue
        {
            get => _ty720DisplayValue;
            private set => SetProperty(ref _ty720DisplayValue, value);
        }

        public string DisplayValue => HantekDisplayValue;
        public string PeriodValue => string.Empty;

        public string SelectedPeriodHours
        {
            get => _selectedPeriodHours;
            set => SetProperty(ref _selectedPeriodHours, value);
        }

        public string SelectedPeriodMinutes
        {
            get => _selectedPeriodMinutes;
            set => SetProperty(ref _selectedPeriodMinutes, value);
        }

        public string SelectedPeriodSeconds
        {
            get => _selectedPeriodSeconds;
            set => SetProperty(ref _selectedPeriodSeconds, value);
        }

        public string ElapsedValue
        {
            get => _elapsedValue;
            private set => SetProperty(ref _elapsedValue, value);
        }

        public string TestDescription
        {
            get => _testDescription;
            set => SetProperty(ref _testDescription, value);
        }

        public string TestSaveStatus
        {
            get => _testSaveStatus;
            private set => SetProperty(ref _testSaveStatus, value);
        }

        public ObservableCollection<AcquisitionSampleRow> HantekSampleRows { get; }
        public ObservableCollection<AcquisitionSampleRow> Ty720SampleRows { get; }
        public ObservableCollection<AcquisitionSampleRow> HpSampleRows { get; }

        public bool IsHantekConnected => _instrumentConnectionService?.IsConnected(InstrumentKind.HantekHdm3065) == true;
        public bool IsTy720Connected => _instrumentConnectionService?.IsConnected(InstrumentKind.YokogawaTy720) == true;
        public bool IsHpConnected => _instrumentConnectionService?.IsConnected(InstrumentKind.Hp3478A) == true;
        public bool IsAcquisitionRunning
        {
            get => _isAcquisitionRunning;
            private set
            {
                if (SetProperty(ref _isAcquisitionRunning, value))
                {
                    OnPropertyChanged(nameof(CanStartAcquisition));
                    OnPropertyChanged(nameof(CanPauseAcquisition));
                    OnPropertyChanged(nameof(CanStopAcquisition));
                }
            }
        }

        public bool IsAcquisitionPaused
        {
            get => _isAcquisitionPaused;
            private set
            {
                if (SetProperty(ref _isAcquisitionPaused, value))
                {
                    OnPropertyChanged(nameof(CanStartAcquisition));
                    OnPropertyChanged(nameof(CanPauseAcquisition));
                    OnPropertyChanged(nameof(CanStopAcquisition));
                }
            }
        }

        public bool CanStartAcquisition => (IsHantekConnected || IsTy720Connected || IsHpConnected) && (!IsAcquisitionRunning || IsAcquisitionPaused);
        public bool CanPauseAcquisition => IsAcquisitionRunning && !IsAcquisitionPaused;
        public bool CanStopAcquisition => IsAcquisitionRunning || IsAcquisitionPaused;
        public bool CanSaveAcquisition
        {
            get => _canSaveAcquisition;
            private set => SetProperty(ref _canSaveAcquisition, value);
        }
        public IAcquisitionTestFileService? AcquisitionTestFileService => _acquisitionTestFileService;
        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        public HantekTestConfiguration CreateHantekTestConfiguration()
        {
            return new HantekTestConfiguration(
                IsHantekConnected,
                MeasurementPresentation.NormalizeMeasurementType(SelectedHantekMeasurementType),
                SelectedHantekNplc,
                HantekAcquisitionSampleRate,
                SelectedHantekRange,
                _lastConfirmedHantekRange);
        }

        public HpTestConfiguration CreateHpTestConfiguration()
        {
            string powerLineFrequency = _hp3478ASettingsService.PowerLineFrequency == HpPowerLineFrequency.Hz50
                ? "50 Hz"
                : "60 Hz";

            return new HpTestConfiguration(
                IsHpConnected,
                MeasurementPresentation.NormalizeMeasurementType(SelectedHpMeasurementType),
                SelectedHpResolution,
                HpAcquisitionSampleRate,
                SelectedHpRange,
                _lastConfirmedHpRange,
                powerLineFrequency);
        }

        public Ty720TestConfiguration CreateTy720TestConfiguration()
        {
            return new Ty720TestConfiguration(
                IsTy720Connected,
                MeasurementPresentation.NormalizeMeasurementType(SelectedTy720MeasurementType),
                Ty720AcquisitionSampleRate,
                Ty720Functions.DefaultConnectionMode,
                "Auto/COM");
        }

        public string GetMeasurementUnit(InstrumentKind kind)
        {
            string? measurementType = kind == InstrumentKind.HantekHdm3065
                ? SelectedHantekMeasurementType
                : kind == InstrumentKind.YokogawaTy720
                    ? SelectedTy720MeasurementType
                : SelectedHpMeasurementType;

            return ResolveStorageUnit(measurementType);
        }

        public bool TryGetPlotValue(
            InstrumentKind kind,
            string rawMeasurement,
            double numericValue,
            out double plotValue)
        {
            plotValue = 0d;
            if (!MeasurementNumeric.IsUsable(numericValue))
            {
                return false;
            }

            if (kind == InstrumentKind.YokogawaTy720 &&
                Ty720Functions.TryParseRealtimeReading(rawMeasurement, out Ty720RealtimeReading tyReading))
            {
                if (string.Equals(tyReading.StatusCode, "O", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                plotValue = Ty720Functions.GetDisplayValue(
                    tyReading,
                    SelectedTy720MeasurementType,
                    out _);
                return MeasurementNumeric.IsUsable(plotValue);
            }

            plotValue = numericValue;
            return MeasurementNumeric.IsUsable(plotValue);
        }

        public (string DisplayUnit, double Multiplier) GetPlotDisplayScale(
            InstrumentKind kind,
            double maximumAbsoluteValue)
        {
            string baseUnit = ResolveStorageUnit(GetMeasurementType(kind));
            string? configuredRange = GetConfiguredRangeForInstrument(kind);
            DisplayScale scale = ResolveDisplayScale(baseUnit, maximumAbsoluteValue, configuredRange);
            return (scale.DisplayUnit, scale.Multiplier);
        }

        public async Task ApplyHantekConfigurationAsync(string? nplc, string? measurementType, string? range)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(measurementType))
            {
                SetInstrumentConfigurationError(
                    InstrumentKind.HantekHdm3065,
                    IsPtBr ? "Selecione a função de medição antes de aplicar o NPLC." : "Select the measurement function before applying the NPLC.");
                return;
            }

            string function = HantekHdm3065Functions.MapFunction(measurementType);
            bool functionChanged = !string.Equals(_lastAppliedHantekFunction, function, StringComparison.OrdinalIgnoreCase);
            if (functionChanged)
            {
                await EnsureHantekFunctionAsync(function);
                _lastAppliedHantekFunction = function;
            }

            string? nplcValue = string.IsNullOrWhiteSpace(nplc)
                ? null
                : nplc.Replace(" PLC", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
            bool nplcChanged = !string.Equals(_lastAppliedHantekNplc, nplcValue, StringComparison.OrdinalIgnoreCase);

            if (HantekHdm3065Functions.SupportsNplc(function) && !string.IsNullOrWhiteSpace(nplcValue))
            {
                if (functionChanged || nplcChanged)
                {
                    await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, $"SENS:{function}:NPLC {nplcValue}");
                    string confirmedNplc = await _instrumentConnectionService.QueryAsync(
                        InstrumentKind.HantekHdm3065,
                        $"SENS:{function}:NPLC?");
                    ValidateHantekNplc(nplcValue, confirmedNplc);
                    _lastAppliedHantekNplc = nplcValue;
                }
            }
            else
            {
                _lastAppliedHantekNplc = null;
            }

            await ApplyRangeAsync(InstrumentKind.HantekHdm3065, function, range);
            if (functionChanged || nplcChanged)
            {
                await ApplyHantekSpeedOptimizationsAsync(function);
            }
            UpdateDisplay(InstrumentKind.HantekHdm3065, measurementType, range, nplc, HantekAcquisitionSampleRate);
        }

        public async Task ApplyHpConfigurationAsync(string? resolution, string? measurementType, string? range)
        {
            if (!IsHpConnected || _instrumentConnectionService is null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(measurementType))
            {
                SetInstrumentConfigurationError(
                    InstrumentKind.Hp3478A,
                    IsPtBr ? "Selecione a função de medição antes de aplicar a resolução." : "Select the measurement function before applying the resolution.");
                return;
            }

            string functionCode = Hp3478AFunctions.GetFunctionCode(measurementType);
            string digitsCode = Hp3478AFunctions.GetDigitsCode(resolution);
            string rangeCode = Hp3478AFunctions.GetRangeCode(range);
            string triggerCode = Hp3478AFunctions.ShouldUseFastTrigger(measurementType, range) ? "T5" : "T3";
            await _instrumentConnectionService.WriteAsync(InstrumentKind.Hp3478A, $"{functionCode}{rangeCode}{digitsCode}{triggerCode}");
            _lastConfirmedHpRange = null;
            UpdateDisplay(InstrumentKind.Hp3478A, measurementType, range, resolution, HpAcquisitionSampleRate);
        }

        public Task ApplyTy720ConfigurationAsync(string? measurementType)
        {
            return ApplyTy720ConfigurationCoreAsync(measurementType);
        }

        private async Task ApplyTy720ConfigurationCoreAsync(string? measurementType)
        {
            if (!IsTy720Connected)
            {
                return;
            }

            string normalizedMeasurementType = MeasurementPresentation.NormalizeMeasurementType(measurementType);
            string unit = MeasurementPresentation.DecorateDisplayedUnit(
                normalizedMeasurementType,
                Ty720Functions.GetUnitForMeasurementType(normalizedMeasurementType));

            Ty720DisplayMode = MeasurementPresentation.GetDisplayMode(normalizedMeasurementType);
            Ty720DisplayRange = IsPtBr ? "Painel frontal" : "Front panel";
            Ty720DisplayUnit = unit;
            Ty720DisplayStatus = Ty720Functions.DescribeOperatingMode(IsPtBr);

            if (_instrumentConnectionService is null)
            {
                return;
            }

            try
            {
                string identity = await _instrumentConnectionService.QueryAsync(InstrumentKind.YokogawaTy720, "*IDN?");
                if (identity.Contains("SIM", StringComparison.OrdinalIgnoreCase))
                {
                    string simulationFunction = Ty720Functions.GetSimulationFunctionCode(normalizedMeasurementType);
                    await _instrumentConnectionService.WriteAsync(InstrumentKind.YokogawaTy720, $"SIM:FUNC {simulationFunction}");
                }
            }
            catch
            {
            }
        }

        public async Task<string> ReadHantekMeasurementAsync(CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            string? response = await _instrumentConnectionService.TryQueryWithTimeoutAsync(
                InstrumentKind.HantekHdm3065,
                "READ?",
                CalculateHantekReadTimeoutMilliseconds(),
                cancellationToken);
            return response ?? string.Empty;
        }

        public async Task PrepareHantekSingleReadAsync(CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            await _instrumentConnectionService.WriteAsync(
                InstrumentKind.HantekHdm3065,
                "ABOR;:TRIG:SOUR IMM;COUN 1;:SAMP:COUN 1",
                cancellationToken);
        }

        public bool TryGetConfiguredHantekSampleRate(out double samplesPerSecond)
        {
            return TryParseConfiguredSampleRate(HantekAcquisitionSampleRate, out samplesPerSecond);
        }

        public bool IsHantekAutoRangeSelected => HantekHdm3065Functions.IsAutoRange(
            _lastConfirmedHantekRange ?? SelectedHantekRange);

        public async Task<IReadOnlyList<string>> ReadHantekAutoRangeBatchAsync(
            int sampleCount,
            int timeoutMilliseconds,
            CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            int effectiveCount = Math.Max(sampleCount, 1);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "ABOR", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "TRIG:SOUR IMM", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "TRIG:COUN 1", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, $"SAMP:COUN {effectiveCount}", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "INIT", cancellationToken);

            string? response = await _instrumentConnectionService.TryQueryWithTimeoutAsync(
                InstrumentKind.HantekHdm3065,
                "FETC?",
                Math.Max(timeoutMilliseconds, 3000),
                cancellationToken);
            return ParseHantekBatchResponse(response ?? string.Empty);
        }

        public async Task<string?> QueryHantekActiveRangeAsync(CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                return null;
            }

            string function = HantekHdm3065Functions.MapFunction(SelectedHantekMeasurementType ?? string.Empty);
            string command = HantekHdm3065Functions.GetRangeQueryCommand(function);
            if (string.IsNullOrWhiteSpace(command))
            {
                return null;
            }

            try
            {
                string response = await _instrumentConnectionService.QueryAsync(
                    InstrumentKind.HantekHdm3065,
                    command,
                    cancellationToken);
                if (!double.TryParse(response, NumberStyles.Float, CultureInfo.InvariantCulture, out double activeRange))
                {
                    return null;
                }

                return HantekHdm3065Functions.TryFormatConfirmedRange(function, activeRange) ??
                       activeRange.ToString("G", CultureInfo.InvariantCulture);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                return null;
            }
        }

        public async Task StartHantekBufferedAcquisitionAsync(int sampleCount, CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            int effectiveCount = Math.Max(sampleCount, 1);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "ABOR", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "TRIG:SOUR IMM", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "TRIG:COUN 1", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, $"SAMP:COUN {effectiveCount}", cancellationToken);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "INIT", cancellationToken);
        }

        public async Task<IReadOnlyList<string>> RemoveHantekMeasurementsAsync(int maxReadings, int timeoutMilliseconds, CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            int effectiveCount = Math.Max(maxReadings, 1);
            string? response = await _instrumentConnectionService.TryQueryWithTimeoutAsync(
                InstrumentKind.HantekHdm3065,
                $"R? {effectiveCount}",
                timeoutMilliseconds,
                cancellationToken);
            return string.IsNullOrWhiteSpace(response)
                ? []
                : ParseHantekBatchResponse(response);
        }

        public async Task AbortHantekAcquisitionAsync(CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                return;
            }

            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, "ABOR", cancellationToken);
        }

        public async Task<string> ReadHpMeasurementAsync(CancellationToken cancellationToken = default)
        {
            if (!IsHpConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HP 3478A não conectado.");
            }

            await _instrumentConnectionService.TriggerAsync(InstrumentKind.Hp3478A, cancellationToken);
            return await _instrumentConnectionService.ReadAsync(InstrumentKind.Hp3478A, cancellationToken);
        }

        public async Task<string> ReadTy720MeasurementAsync(CancellationToken cancellationToken = default)
        {
            if (!IsTy720Connected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("TY720 não conectado.");
            }

            return await _instrumentConnectionService.QueryAsync(InstrumentKind.YokogawaTy720, "RR,1", cancellationToken);
        }

        public async Task StartTy720ConsecutiveAcquisitionAsync(CancellationToken cancellationToken = default)
        {
            if (!IsTy720Connected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("TY720 não conectado.");
            }

            await _instrumentConnectionService.WriteAsync(InstrumentKind.YokogawaTy720, "RR,2", cancellationToken);
        }

        public async Task<string> ReadTy720ConsecutiveMeasurementAsync(CancellationToken cancellationToken = default)
        {
            if (!IsTy720Connected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("TY720 não conectado.");
            }

            return await _instrumentConnectionService.ReadAsync(InstrumentKind.YokogawaTy720, cancellationToken);
        }

        public async Task StopTy720ConsecutiveAcquisitionAsync(CancellationToken cancellationToken = default)
        {
            if (!IsTy720Connected || _instrumentConnectionService is null)
            {
                return;
            }

            await _instrumentConnectionService.WriteAsync(InstrumentKind.YokogawaTy720, "RR,0", cancellationToken);
        }

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(DisplayTitle));
            OnPropertyChanged(nameof(HantekDisplayHeader));
            OnPropertyChanged(nameof(Ty720DisplayHeader));
            OnPropertyChanged(nameof(HpDisplayHeader));
            OnPropertyChanged(nameof(DisplayMode));
            OnPropertyChanged(nameof(DisplayRange));
            OnPropertyChanged(nameof(DisplayStatus));
            OnPropertyChanged(nameof(DisplayUnit));
            OnPropertyChanged(nameof(ControlTitle));
            OnPropertyChanged(nameof(PeriodLabel));
            OnPropertyChanged(nameof(ElapsedLabel));
            OnPropertyChanged(nameof(SaveRawLabel));
            OnPropertyChanged(nameof(StartButton));
            OnPropertyChanged(nameof(PauseButton));
            OnPropertyChanged(nameof(StopButton));
            OnPropertyChanged(nameof(SaveButton));
            OnPropertyChanged(nameof(TestDescriptionLabel));
            OnPropertyChanged(nameof(TestDescriptionPlaceholder));
            OnPropertyChanged(nameof(CanStartAcquisition));
            OnPropertyChanged(nameof(CanPauseAcquisition));
            OnPropertyChanged(nameof(CanStopAcquisition));
            OnPropertyChanged(nameof(ChartTitle));
            OnPropertyChanged(nameof(SignalTab));
            OnPropertyChanged(nameof(SamplesGridTitle));
            OnPropertyChanged(nameof(HantekSamplesTab));
            OnPropertyChanged(nameof(Ty720SamplesTab));
            OnPropertyChanged(nameof(HpSamplesTab));
            OnPropertyChanged(nameof(SampleMeasurementColumn));
            OnPropertyChanged(nameof(SampleUnitColumn));
            OnPropertyChanged(nameof(SampleDateTimeColumn));
            OnPropertyChanged(nameof(HantekTabTitle));
            OnPropertyChanged(nameof(Ty720TabTitle));
            OnPropertyChanged(nameof(HpTabTitle));
            OnPropertyChanged(nameof(HantekNplcLabel));
            OnPropertyChanged(nameof(HantekMeasurementTypeLabel));
            OnPropertyChanged(nameof(HantekRangeLabel));
            OnPropertyChanged(nameof(HantekSampleRateInfo));
            OnPropertyChanged(nameof(Ty720FrontPanelLabel));
            OnPropertyChanged(nameof(Ty720FrontPanelInfo));
            OnPropertyChanged(nameof(Ty720MeasurementTypeLabel));
            OnPropertyChanged(nameof(Ty720SampleRateInfo));
            OnPropertyChanged(nameof(HpResolutionLabel));
            OnPropertyChanged(nameof(HpMeasurementTypeLabel));
            OnPropertyChanged(nameof(HpRangeLabel));
            OnPropertyChanged(nameof(HpSampleRateInfo));
        }

        public void ResetAcquisitionData()
        {
            HantekSampleRows.Clear();
            Ty720SampleRows.Clear();
            HpSampleRows.Clear();
            HantekDisplayValue = string.Empty;
            Ty720DisplayValue = string.Empty;
            HpDisplayValue = string.Empty;
            HantekAcquisitionPerformance = string.Empty;
            ElapsedValue = "00:00:00";
            OnPropertyChanged(nameof(DisplayValue));
        }

        public void UpdateHantekAcquisitionPerformance(
            double effectiveSamplesPerSecond,
            double targetSamplesPerSecond,
            int gapCount,
            double largestGapSeconds)
        {
            DispatchToUi(() =>
            {
                string effective = effectiveSamplesPerSecond.ToString("0.##", CultureInfo.CurrentCulture);
                string target = targetSamplesPerSecond.ToString("0.##", CultureInfo.CurrentCulture);
                string gapText = gapCount <= 0
                    ? IsPtBr ? "sem lacunas" : "no gaps"
                    : IsPtBr
                        ? $"{gapCount} lacuna(s), maior {largestGapSeconds.ToString("0.###", CultureInfo.CurrentCulture)} s"
                        : $"{gapCount} gap(s), largest {largestGapSeconds.ToString("0.###", CultureInfo.CurrentCulture)} s";

                HantekAcquisitionPerformance = IsPtBr
                    ? $"Taxa efetiva: {effective} Sa/s (alvo: {target} Sa/s) - {gapText}"
                    : $"Effective rate: {effective} Sa/s (target: {target} Sa/s) - {gapText}";
            });
        }

        public void BeginAcquisition()
        {
            IsAcquisitionRunning = true;
            IsAcquisitionPaused = false;
            ElapsedValue = "00:00:00";
            UpdateRuntimeStatus(IsPtBr ? "Aquisição em andamento" : "Acquisition running");
        }

        public void PauseAcquisition()
        {
            if (!IsAcquisitionRunning)
            {
                return;
            }

            IsAcquisitionPaused = true;
            UpdateRuntimeStatus(IsPtBr ? "Aquisição pausada" : "Acquisition paused");
        }

        public void ResumeAcquisition()
        {
            if (!IsAcquisitionRunning)
            {
                return;
            }

            IsAcquisitionPaused = false;
            UpdateRuntimeStatus(IsPtBr ? "Aquisição em andamento" : "Acquisition running");
        }

        public void CompleteAcquisition()
        {
            IsAcquisitionRunning = false;
            IsAcquisitionPaused = false;
            UpdateRuntimeStatus(IsPtBr ? "Aquisição concluída" : "Acquisition completed");
        }

        public void StopAcquisition()
        {
            IsAcquisitionRunning = false;
            IsAcquisitionPaused = false;
            UpdateRuntimeStatus(IsPtBr ? "Aquisição interrompida" : "Acquisition stopped");
        }

        public void UpdateElapsed(TimeSpan elapsed)
        {
            ElapsedValue = elapsed.ToString(@"hh\:mm\:ss");
        }

        public TimeSpan GetConfiguredDuration()
        {
            int hours = ParsePeriodComponent(SelectedPeriodHours);
            int minutes = ParsePeriodComponent(SelectedPeriodMinutes);
            int seconds = ParsePeriodComponent(SelectedPeriodSeconds);
            return new TimeSpan(hours, minutes, seconds);
        }

        public async Task<IAcquisitionTestSession?> PrepareTemporaryTestSessionAsync(CancellationToken cancellationToken = default)
        {
            if (_acquisitionTestFileService is null)
            {
                _userDialogService?.ShowError(
                    IsPtBr
                        ? "O serviço de armazenamento temporário do ensaio não está disponível."
                        : "The temporary test storage service is unavailable.",
                    IsPtBr ? "Iniciar aquisição" : "Start acquisition");
                return null;
            }

            try
            {
                string temporaryDirectory = Path.Combine(Path.GetTempPath(), "DMM-Line", "Acquisition");
                Directory.CreateDirectory(temporaryDirectory);
                string temporaryFilePath = Path.Combine(
                    temporaryDirectory,
                    $"Acquisition_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.dmm.tmp");

                IAcquisitionTestSession session = await _acquisitionTestFileService.CreateSessionAsync(
                    temporaryFilePath,
                    TestDescription,
                    CreateHantekTestConfiguration(),
                    CreateTy720TestConfiguration(),
                    CreateHpTestConfiguration(),
                    cancellationToken);
                return session;
            }
            catch (Exception ex)
            {
                _userDialogService?.ShowError(
                    IsPtBr
                        ? $"Falha ao criar o arquivo temporário do ensaio: {ex.Message}"
                        : $"Failed to create the temporary test file: {ex.Message}",
                    IsPtBr ? "Iniciar aquisição" : "Start acquisition");
                return null;
            }
        }

        public string? RequestTestSavePath()
        {
            string initialDirectory = _workspaceFileService?.GetTestsDirectory()
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DMM-Line", "Test");
            _workspaceFileService?.EnsureDirectoryExists(initialDirectory);

            return _userDialogService?.ShowSaveFileDialog(new FileDialogRequest(
                Title: IsPtBr ? "Salvar ensaio" : "Save test",
                Filter: "DMM-Line Test (*.dmm)|*.dmm",
                DefaultExtension: ".dmm",
                InitialDirectory: initialDirectory,
                FileName: $"Ensaio_{DateTime.Now:yyyyMMdd_HHmmss}.dmm",
                AddExtension: true,
                OverwritePrompt: true));
        }

        public void SetTemporaryTestReadyToSave()
        {
            CanSaveAcquisition = true;
            TestSaveStatus = IsPtBr
                ? "As medições estão protegidas em um arquivo temporário."
                : "Measurements are protected in a temporary file.";
        }

        public void SetTestSaveScheduled(string filePath)
        {
            CanSaveAcquisition = false;
            TestSaveStatus = IsPtBr
                ? $"O ensaio será finalizado em {Path.GetFileName(filePath)} ao encerrar a aquisição."
                : $"The test will be finalized as {Path.GetFileName(filePath)} when acquisition ends.";
        }

        public void SetTestSaved(string filePath)
        {
            CanSaveAcquisition = false;
            TestSaveStatus = IsPtBr
                ? $"Ensaio salvo em {filePath}."
                : $"Test saved to {filePath}.";
            TestDescription = string.Empty;
        }

        public void SetTestSaveFailed(string message)
        {
            CanSaveAcquisition = true;
            TestSaveStatus = IsPtBr
                ? $"Falha ao salvar o ensaio: {message}"
                : $"Failed to save the test: {message}";
            _userDialogService?.ShowError(
                TestSaveStatus,
                IsPtBr ? "Salvar ensaio" : "Save test");
        }

        public string? GetMeasurementType(InstrumentKind kind)
        {
            return MeasurementPresentation.NormalizeMeasurementType(kind == InstrumentKind.HantekHdm3065
                ? SelectedHantekMeasurementType
                : kind == InstrumentKind.YokogawaTy720
                    ? SelectedTy720MeasurementType
                : SelectedHpMeasurementType);
        }

        public string? GetSampleRate(InstrumentKind kind)
        {
            return kind == InstrumentKind.HantekHdm3065
                ? HantekAcquisitionSampleRate
                : kind == InstrumentKind.YokogawaTy720
                    ? Ty720AcquisitionSampleRate
                : HpAcquisitionSampleRate;
        }

        public string GetUnitForInstrument(InstrumentKind kind)
        {
            return kind == InstrumentKind.HantekHdm3065
                ? HantekDisplayUnit
                : kind == InstrumentKind.YokogawaTy720
                    ? Ty720DisplayUnit
                    : HpDisplayUnit;
        }

        public string? GetConfiguredRangeForInstrument(InstrumentKind kind)
        {
            return kind switch
            {
                InstrumentKind.HantekHdm3065 => _lastConfirmedHantekRange ?? SelectedHantekRange,
                InstrumentKind.Hp3478A => _lastConfirmedHpRange ?? SelectedHpRange,
                _ => null
            };
        }

        public double? RegisterMeasurement(InstrumentKind kind, string rawMeasurement, DateTime sampleTime)
        {
            if (kind == InstrumentKind.YokogawaTy720 &&
                Ty720Functions.TryParseRealtimeReading(rawMeasurement, out Ty720RealtimeReading tyReading))
            {
                string tyDisplayValue = Ty720Functions.FormatDisplayValue(
                    tyReading,
                    SelectedTy720MeasurementType,
                    out string tyDisplayUnit);

                Ty720DisplayUnit = tyDisplayUnit;
                Ty720DisplayMode = MeasurementPresentation.GetDisplayMode(
                    Ty720Functions.GetMeasurementLabel(SelectedTy720MeasurementType, tyReading));
                Ty720DisplayRange = IsPtBr ? "Painel frontal" : "Front panel";
                Ty720DisplayStatus = Ty720Functions.BuildStatusMessage(tyReading.StatusCode, IsPtBr);
                Ty720DisplayValue = tyDisplayValue;
                Ty720SampleRows.Insert(0, new AcquisitionSampleRow(
                    tyDisplayValue,
                    tyDisplayUnit,
                    sampleTime.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)));
                return tyReading.NumericValue;
            }

            string normalized = NormalizeMeasurement(rawMeasurement);
            if (!double.TryParse(
                    normalized,
                    NumberStyles.Float | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture,
                    out double numericValue))
            {
                SetInstrumentConfigurationError(
                    kind,
                    IsPtBr ? $"Leitura inválida: {rawMeasurement}" : $"Invalid reading: {rawMeasurement}");
                return null;
            }

            (string displayValue, string unit) = FormatDisplayMeasurement(kind, numericValue);

            AcquisitionSampleRow row = new(
                displayValue,
                unit,
                sampleTime.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));

            if (kind == InstrumentKind.HantekHdm3065)
            {
                HantekDisplayUnit = unit;
                HantekDisplayValue = displayValue;
                HantekSampleRows.Insert(0, row);
                OnPropertyChanged(nameof(DisplayValue));
            }
            else
            {
                HpDisplayUnit = unit;
                HpDisplayValue = displayValue;
                HpSampleRows.Insert(0, row);
            }

            return numericValue;
        }

        private (string DisplayValue, string DisplayUnit) FormatDisplayMeasurement(InstrumentKind kind, double numericValue)
        {
            string measurementType = GetMeasurementType(kind) ?? string.Empty;
            string baseUnit = ResolveStorageUnit(measurementType);
            string? configuredRange = GetConfiguredRangeForInstrument(kind);
            DisplayScale scale = ResolveDisplayScale(baseUnit, numericValue, configuredRange);
            string displayValue = MeasurementPresentation.FormatDisplayNumber(numericValue * scale.Multiplier);
            string displayUnit = MeasurementPresentation.DecorateDisplayedUnit(measurementType, scale.DisplayUnit);
            return (displayValue, displayUnit);
        }

        private string BuildHantekSampleRateInfo(string? nplc)
        {
            if (string.IsNullOrWhiteSpace(nplc))
            {
                return IsPtBr
                    ? "Selecione o NPLC para ver as taxas de amostragem compatíveis no modo atual."
                    : "Select the NPLC to view the supported sample rates for the current operating mode.";
            }

            return IsPtBr
                ? "A taxa indicada é um alvo teórico para o NPLC. A taxa efetiva é exibida durante a aquisição e pode ser menor, especialmente no Auto Range durante trocas de faixa."
                : "The indicated rate is a theoretical target for the NPLC. The effective rate is displayed during acquisition and may be lower, especially while Auto Range is changing ranges.";
        }

        private void UpdateHantekRangeOptions(string? measurementType)
        {
            ReplaceOptions(HantekRangeOptions, HantekHdm3065Functions.GetRangeOptions(measurementType));
            if (SelectedHantekRange is null || !HantekRangeOptions.Contains(SelectedHantekRange))
            {
                SelectedHantekRange = HantekRangeOptions.FirstOrDefault();
            }

            OnPropertyChanged(nameof(IsHantekRangeEnabled));
        }

        private void UpdateHpRangeOptions(string? measurementType)
        {
            ReplaceOptions(HpRangeOptions, Hp3478AFunctions.GetRangeOptions(measurementType));
            if (SelectedHpRange is null || !HpRangeOptions.Contains(SelectedHpRange))
            {
                SelectedHpRange = null;
            }

            OnPropertyChanged(nameof(IsHpRangeEnabled));
        }

        private static bool IsText(string? source, string fragment)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.Contains(fragment, StringComparison.OrdinalIgnoreCase);
        }

        private static string ResolveMeasurementUnit(string? measurementType)
        {
            return measurementType switch
            {
                var text when IsText(text, "mV") => "mV",
                var text when IsText(text, "μA") || IsText(text, "µA") => "µA",
                var text when IsText(text, "mA") => "mA",
                var text when IsText(text, "V ") => "V",
                var text when IsText(text, "A ") => "A",
                var text when IsText(text, "Resistance") || IsText(text, "Ω") => "Ω",
                var text when IsText(text, "Frequency") => "Hz",
                var text when IsText(text, "Capacitance") => "F",
                var text when IsText(text, "Duty") => "%",
                var text when IsText(text, "Continuity") => "Ω",
                var text when IsText(text, "Diode") => "V",
                var text when IsText(text, "Temperature") => "°C",
                var text when IsText(text, "Decibel") => "dB",
                _ => string.Empty
            };
        }

        private static string ResolveStorageUnit(string? measurementType)
        {
            return measurementType switch
            {
                var text when IsText(text, "V ") => "V",
                var text when IsText(text, "A ") => "A",
                var text when IsText(text, "Resistance") || IsText(text, "Ω") => "Ω",
                var text when IsText(text, "Frequency") => "Hz",
                var text when IsText(text, "Capacitance") => "F",
                var text when IsText(text, "Duty") => "%",
                var text when IsText(text, "Continuity") => "Ω",
                var text when IsText(text, "Diode") => "V",
                var text when IsText(text, "Temperature") => "°C",
                var text when IsText(text, "Decibel") => "dB",
                _ => string.Empty
            };
        }

        private static DisplayScale ResolveDisplayScale(string? unit, double value, string? configuredRange)
        {
            double? preferredReference = TryParseEngineeringValue(configuredRange, out double parsedRange)
                ? Math.Abs(parsedRange)
                : null;
            return ResolveDisplayScale(unit, [value], preferredReference);
        }

        private static DisplayScale ResolveDisplayScale(string? unit, IEnumerable<double> values, double? preferredReference)
        {
            string normalizedUnit = NormalizeBaseUnit(unit);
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
                _ => new DisplayScale(normalizedUnit, 1d)
            };
        }

        private static string NormalizeBaseUnit(string? unit)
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

        private string BuildHpSampleRateInfo(string? resolution, string? measurementType, string? range)
        {
            if (string.IsNullOrWhiteSpace(resolution) || string.IsNullOrWhiteSpace(measurementType))
            {
                return IsPtBr
                    ? "Selecione a resolução e a função de medição para ver a taxa máxima teórica."
                    : "Select the resolution and measurement function to view the theoretical maximum sample rate.";
            }

            string[] options = Hp3478AFunctions.GetSupportedSampleRates(
                resolution,
                measurementType,
                range,
                _hp3478ASettingsService.PowerLineFrequency);
            if (options.Length == 0)
            {
                return IsPtBr
                    ? "Nenhuma taxa de amostragem disponível para esta combinação."
                    : "No sample rate is available for this combination.";
            }

            double theoreticalMax = Hp3478AFunctions.GetTheoreticalMaxRate(
                resolution,
                _hp3478ASettingsService.PowerLineFrequency);
            string maxRate = theoreticalMax.ToString(theoreticalMax % 1 == 0 ? "0" : "0.0", CultureInfo.InvariantCulture);
            string triggerInfo = Hp3478AFunctions.ShouldUseFastTrigger(measurementType, range)
                ? (IsPtBr ? "com Fast Trigger (T5)" : "with Fast Trigger (T5)")
                : (IsPtBr ? "com Single Trigger (T3)" : "with Single Trigger (T3)");

            return IsPtBr
                ? $"Taxa máxima teórica: {maxRate} {triggerInfo}. A taxa real também depende da controladora GPIB."
                : $"Theoretical maximum sample rate: {maxRate} {triggerInfo}. Actual throughput also depends on the GPIB controller.";
        }

        private static void ReplaceOptions(ObservableCollection<string> target, IEnumerable<string> values)
        {
            target.Clear();
            foreach (string value in values)
            {
                target.Add(value);
            }
        }

        private async Task<double?> QueryHantekRangeAsync(string function)
        {
            if (_instrumentConnectionService is null || !IsHantekConnected)
            {
                return null;
            }

            try
            {
                string command = HantekHdm3065Functions.GetRangeQueryCommand(function);

                if (string.IsNullOrWhiteSpace(command))
                {
                    return null;
                }

                string response = await _instrumentConnectionService.QueryAsync(InstrumentKind.HantekHdm3065, command);
                return double.TryParse(response, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                    ? value
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private async Task<string?> QueryHantekFunctionAsync()
        {
            if (_instrumentConnectionService is null || !IsHantekConnected)
            {
                return null;
            }

            try
            {
                return await _instrumentConnectionService.QueryAsync(InstrumentKind.HantekHdm3065, "SENS:FUNC?");
            }
            catch
            {
                return null;
            }
        }

        private async Task EnsureHantekFunctionAsync(string function)
        {
            if (_instrumentConnectionService is null)
            {
                return;
            }

            await _instrumentConnectionService.WriteAsync(
                InstrumentKind.HantekHdm3065,
                HantekHdm3065Functions.BuildConfigureCommand(function));
            await _instrumentConnectionService.WriteAsync(
                InstrumentKind.HantekHdm3065,
                HantekHdm3065Functions.BuildFunctionSelectCommand(function));

            string? reportedFunction = await QueryHantekFunctionAsync();
            if (reportedFunction is null)
            {
                return;
            }

            if (!HantekHdm3065Functions.IsReportedFunctionMatch(function, reportedFunction))
            {
                throw new InvalidOperationException(
                    IsPtBr
                        ? $"O HDM3065 não confirmou a função solicitada. Solicitação: {function}. Retorno do instrumento: {reportedFunction}"
                        : $"The HDM3065 did not confirm the requested function. Requested: {function}. Instrument response: {reportedFunction}");
            }
        }

        private async Task<int?> QueryHantekCurrentTerminalAsync(string function)
        {
            if (_instrumentConnectionService is null ||
                !IsHantekConnected ||
                !HantekHdm3065Functions.IsCurrentFunction(function))
            {
                return null;
            }

            try
            {
                string response = await _instrumentConnectionService.QueryAsync(
                    InstrumentKind.HantekHdm3065,
                    HantekHdm3065Functions.GetCurrentTerminalQueryCommand(function));

                return int.TryParse(response, NumberStyles.Integer, CultureInfo.InvariantCulture, out int terminal)
                    ? terminal
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private async Task<bool?> QueryHantekAutoRangeAsync(string function)
        {
            if (_instrumentConnectionService is null || !IsHantekConnected)
            {
                return null;
            }

            try
            {
                string command = HantekHdm3065Functions.GetAutoRangeQueryCommand(function);
                if (string.IsNullOrWhiteSpace(command))
                {
                    return null;
                }

                string response = await _instrumentConnectionService.QueryAsync(
                    InstrumentKind.HantekHdm3065,
                    command);
                return HantekHdm3065Functions.TryParseAutoRangeState(response, out bool enabled)
                    ? enabled
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private async Task ValidateHantekAutoRangeAsync(string function)
        {
            bool? autoRangeEnabled = await QueryHantekAutoRangeAsync(function);
            if (!autoRangeEnabled.HasValue)
            {
                return;
            }

            if (autoRangeEnabled.Value)
            {
                _lastConfirmedHantekRange = HantekHdm3065Functions.AutoRange;
                return;
            }

            throw new InvalidOperationException(
                IsPtBr
                    ? "O HDM3065 não confirmou a ativação da faixa automática."
                    : "The HDM3065 did not confirm that automatic ranging was enabled.");
        }

        private async Task ValidateHantekConfiguredRangeAsync(string function, string? requestedRange)
        {
            if (string.IsNullOrWhiteSpace(requestedRange))
            {
                return;
            }

            if (HantekHdm3065Functions.UsesDedicatedCurrentTerminal(function, requestedRange))
            {
                int? confirmedTerminal = await QueryHantekCurrentTerminalAsync(function);
                if (!confirmedTerminal.HasValue)
                {
                    return;
                }

                _lastConfirmedHantekRange = confirmedTerminal.Value == 10 ? "10 A" : $"{confirmedTerminal.Value} A";
                if (confirmedTerminal.Value == 10)
                {
                    return;
                }

                throw new InvalidOperationException(
                    IsPtBr
                        ? $"O HDM3065 não confirmou o terminal de 10 A. Solicitação: {requestedRange}. Retorno do instrumento: terminal {confirmedTerminal.Value} A"
                        : $"The HDM3065 did not confirm the 10 A terminal. Requested: {requestedRange}. Instrument response: terminal {confirmedTerminal.Value} A");
            }

            if (!HantekHdm3065Functions.TryConvertRangeToScpiValue(requestedRange, out string requestedValue) ||
                !double.TryParse(requestedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double requestedNumericValue))
            {
                return;
            }

            double? confirmedNumericValue = await QueryHantekRangeAsync(function);
            if (!confirmedNumericValue.HasValue)
            {
                return;
            }

            string confirmedConfiguration = confirmedNumericValue.Value.ToString("G", CultureInfo.InvariantCulture);
            _lastConfirmedHantekRange = HantekHdm3065Functions.TryFormatConfirmedRange(function, confirmedNumericValue.Value) ?? confirmedConfiguration;

            if (Math.Abs(confirmedNumericValue.Value - requestedNumericValue) <= Math.Max(1e-9, Math.Abs(requestedNumericValue) * 1e-6))
            {
                return;
            }

            throw new InvalidOperationException(
                IsPtBr
                    ? $"O HDM3065 não confirmou a faixa solicitada. Solicitação: {requestedRange}. Retorno do instrumento: {confirmedConfiguration}"
                    : $"The HDM3065 did not confirm the requested range. Requested: {requestedRange}. Instrument response: {confirmedConfiguration}");
        }

        private async Task ApplyRangeAsync(InstrumentKind kind, string function, string? range)
        {
            if (_instrumentConnectionService is null || string.IsNullOrWhiteSpace(function))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(range))
            {
                return;
            }

            _lastConfirmedHantekRange = null;

            if (HantekHdm3065Functions.IsCurrentFunction(function))
            {
                int targetTerminal = HantekHdm3065Functions.UsesDedicatedCurrentTerminal(function, range) ? 10 : 3;
                string terminalCommand = HantekHdm3065Functions.BuildCurrentTerminalCommand(function, targetTerminal);

                await _instrumentConnectionService.WriteAsync(kind, terminalCommand);

                if (targetTerminal == 10)
                {
                    await ValidateHantekConfiguredRangeAsync(function, range);
                    return;
                }
            }

            if (HantekHdm3065Functions.IsAutoRange(range))
            {
                string autoRangeCommand = HantekHdm3065Functions.BuildAutoRangeCommand(function);
                if (string.IsNullOrWhiteSpace(autoRangeCommand))
                {
                    throw new InvalidOperationException(IsPtBr
                        ? $"A função {function} não aceita faixa automática pelo aplicativo."
                        : $"The {function} function does not support automatic ranging in the application.");
                }

                try
                {
                    await _instrumentConnectionService.WriteAsync(kind, autoRangeCommand);
                    await ValidateHantekAutoRangeAsync(function);
                }
                catch
                {
                    await _instrumentConnectionService.WriteAsync(kind, autoRangeCommand);
                    await ValidateHantekAutoRangeAsync(function);
                }

                return;
            }

            if (!HantekHdm3065Functions.TryConvertRangeToScpiLiteral(range, out string rangeLiteral))
            {
                throw new InvalidOperationException(IsPtBr
                    ? $"Faixa inválida para o HDM3065: {range}"
                    : $"Invalid range for the HDM3065: {range}");
            }

            string rangeCommand = HantekHdm3065Functions.BuildRangeCommand(function, rangeLiteral);
            if (string.IsNullOrWhiteSpace(rangeCommand))
            {
                throw new InvalidOperationException(IsPtBr
                    ? $"A função {function} não aceita configuração de faixa pelo aplicativo."
                    : $"The {function} function does not support range configuration in the application.");
            }

            try
            {
                await _instrumentConnectionService.WriteAsync(kind, rangeCommand);
                await ValidateHantekConfiguredRangeAsync(function, range);
            }
            catch
            {
                await _instrumentConnectionService.WriteAsync(kind, rangeCommand);
                await ValidateHantekConfiguredRangeAsync(function, range);
            }
        }

        private async Task ApplyHantekSpeedOptimizationsAsync(string function)
        {
            if (_instrumentConnectionService is null)
            {
                return;
            }

            string? autoZeroCommand = function switch
            {
                "VOLT:DC" => "SENS:VOLT:DC:ZERO:AUTO ONCE",
                "CURR:DC" => "SENS:CURR:DC:ZERO:AUTO ONCE",
                "RES" => "SENS:RES:ZERO:AUTO ONCE",
                "TEMP" => "SENS:TEMP:ZERO:AUTO ONCE",
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(autoZeroCommand))
            {
                await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, autoZeroCommand);
            }
        }

        private static void ValidateHantekNplc(string requestedNplc, string confirmedNplc)
        {
            if (!double.TryParse(requestedNplc, NumberStyles.Float, CultureInfo.InvariantCulture, out double requested) ||
                !double.TryParse(confirmedNplc.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double confirmed) ||
                Math.Abs(requested - confirmed) > Math.Max(1e-9, Math.Abs(requested) * 1e-6))
            {
                throw new InvalidOperationException(
                    $"O HDM3065 não confirmou o NPLC solicitado. Solicitado: {requestedNplc}; retornado: {confirmedNplc.Trim()}.");
            }
        }

        private int CalculateHantekReadTimeoutMilliseconds()
        {
            string measurementType = MeasurementPresentation.NormalizeMeasurementType(SelectedHantekMeasurementType);
            string? range = _lastConfirmedHantekRange ?? SelectedHantekRange;

            if (measurementType.Contains("Capacitance", StringComparison.OrdinalIgnoreCase))
            {
                return range switch
                {
                    "100 μF" or "100 µF" => 30000,
                    "10 μF" or "10 µF" => 15000,
                    "1 μF" or "1 µF" => 8000,
                    "100 nF" => 5000,
                    _ => 4000
                };
            }

            if (TryParseConfiguredSampleRate(HantekAcquisitionSampleRate, out double samplesPerSecond) && samplesPerSecond > 0d)
            {
                double expectedIntervalMilliseconds = 1000d / samplesPerSecond;
                return (int)Math.Clamp(Math.Ceiling(expectedIntervalMilliseconds * 4d + 2000d), 3000d, 15000d);
            }

            return 3000;
        }

        private static bool TryParseConfiguredSampleRate(string? sampleRate, out double samplesPerSecond)
        {
            if (string.IsNullOrWhiteSpace(sampleRate))
            {
                samplesPerSecond = 0d;
                return false;
            }

            string token = sampleRate.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            return double.TryParse(token.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out samplesPerSecond);
        }

        private static IReadOnlyList<string> ParseHantekBatchResponse(string response)
        {
            if (string.IsNullOrWhiteSpace(response))
            {
                return [];
            }

            string payload = response.Trim();
            if (payload.StartsWith('#') && payload.Length >= 2 && char.IsDigit(payload[1]))
            {
                int digitCount = payload[1] - '0';
                if (payload.Length >= 2 + digitCount)
                {
                    string lengthToken = payload.Substring(2, digitCount);
                    if (int.TryParse(lengthToken, out int blockLength))
                    {
                        int payloadStart = 2 + digitCount;
                        int availableLength = Math.Min(blockLength, payload.Length - payloadStart);
                        payload = payload.Substring(payloadStart, Math.Max(availableLength, 0));
                    }
                }
            }

            return payload
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .ToArray();
        }

        private void HandleConnectionStateChanged(object? sender, InstrumentConnectionStateChangedEventArgs e)
        {
            DispatchToUi(() =>
            {
                OnPropertyChanged(nameof(IsHantekConnected));
                OnPropertyChanged(nameof(IsTy720Connected));
                OnPropertyChanged(nameof(IsHpConnected));
                OnPropertyChanged(nameof(CanStartAcquisition));
                OnPropertyChanged(nameof(CanPauseAcquisition));
                OnPropertyChanged(nameof(CanStopAcquisition));

                if (!IsHantekConnected)
                {
                    _lastAppliedHantekFunction = null;
                    _lastAppliedHantekNplc = null;
                    _lastConfirmedHantekRange = null;
                    ClearDisplay(InstrumentKind.HantekHdm3065);
                    HantekSampleRows.Clear();
                }

                if (!IsTy720Connected)
                {
                    ClearDisplay(InstrumentKind.YokogawaTy720);
                    Ty720SampleRows.Clear();
                }

                if (!IsHpConnected)
                {
                    _lastConfirmedHpRange = null;
                    ClearDisplay(InstrumentKind.Hp3478A);
                    HpSampleRows.Clear();
                }
            });
        }

        private void HandleHp3478ASettingsChanged(object? sender, EventArgs e)
        {
            OnPropertyChanged(nameof(HpAcquisitionSampleRate));
            OnPropertyChanged(nameof(HpSampleRateInfo));
        }

        private void UpdateDisplay(InstrumentKind kind, string measurementType, string? range, string? precisionSetting, string? sampleRate)
        {
            string normalizedMeasurementType = MeasurementPresentation.NormalizeMeasurementType(measurementType);
            string displayMode = MeasurementPresentation.GetDisplayMode(normalizedMeasurementType);
            string normalizedRange = string.IsNullOrWhiteSpace(range) ? string.Empty : range;
            string unit = MeasurementPresentation.DecorateDisplayedUnit(normalizedMeasurementType, ResolveMeasurementUnit(normalizedMeasurementType));

            if (kind == InstrumentKind.HantekHdm3065)
            {
                HantekDisplayMode = displayMode;
                HantekDisplayRange = normalizedRange;
                HantekDisplayUnit = unit;
                HantekDisplayStatus = BuildStatusText(normalizedMeasurementType, normalizedRange, precisionSetting, sampleRate);
                OnPropertyChanged(nameof(DisplayMode));
                OnPropertyChanged(nameof(DisplayRange));
                OnPropertyChanged(nameof(DisplayUnit));
                OnPropertyChanged(nameof(DisplayStatus));
            }
            else if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720DisplayMode = displayMode;
                Ty720DisplayRange = string.IsNullOrWhiteSpace(normalizedRange)
                    ? (IsPtBr ? "Painel frontal" : "Front panel")
                    : normalizedRange;
                Ty720DisplayUnit = unit;
                Ty720DisplayStatus = BuildStatusText(normalizedMeasurementType, Ty720DisplayRange, precisionSetting, sampleRate);
            }
            else
            {
                HpDisplayMode = displayMode;
                HpDisplayRange = normalizedRange;
                HpDisplayUnit = unit;
                HpDisplayStatus = BuildStatusText(normalizedMeasurementType, normalizedRange, precisionSetting, sampleRate);
            }
        }

        private string BuildStatusText(string measurementType, string? range, string? precisionSetting, string? sampleRate)
        {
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

            return parts.Count == 0
                ? (IsPtBr ? "Configurado" : "Configured")
                : string.Join(" | ", parts);
        }

        private void ClearDisplay(InstrumentKind kind)
        {
            if (kind == InstrumentKind.HantekHdm3065)
            {
                HantekDisplayMode = string.Empty;
                HantekDisplayRange = string.Empty;
                HantekDisplayStatus = string.Empty;
                HantekDisplayUnit = string.Empty;
                HantekDisplayValue = string.Empty;
                OnPropertyChanged(nameof(DisplayMode));
                OnPropertyChanged(nameof(DisplayRange));
                OnPropertyChanged(nameof(DisplayStatus));
                OnPropertyChanged(nameof(DisplayUnit));
                OnPropertyChanged(nameof(DisplayValue));
            }
            else if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720DisplayMode = string.Empty;
                Ty720DisplayRange = string.Empty;
                Ty720DisplayStatus = string.Empty;
                Ty720DisplayUnit = string.Empty;
                Ty720DisplayValue = string.Empty;
            }
            else
            {
                HpDisplayMode = string.Empty;
                HpDisplayRange = string.Empty;
                HpDisplayStatus = string.Empty;
                HpDisplayUnit = string.Empty;
                HpDisplayValue = string.Empty;
            }
        }

        private void UpdateRuntimeStatus(string status)
        {
            if (IsHantekConnected)
            {
                HantekDisplayStatus = status;
                OnPropertyChanged(nameof(DisplayStatus));
            }

            if (IsTy720Connected)
            {
                Ty720DisplayStatus = status;
            }

            if (IsHpConnected)
            {
                HpDisplayStatus = status;
            }
        }

        private static string NormalizeMeasurement(string rawMeasurement)
        {
            return rawMeasurement
                .Trim()
                .Replace(",", ".", StringComparison.Ordinal)
                .Replace(" ", string.Empty, StringComparison.Ordinal);
        }

        private static int ParsePeriodComponent(string? value)
        {
            return int.TryParse(value, out int parsedValue)
                ? parsedValue
                : 0;
        }

        public void SetInstrumentConfigurationError(InstrumentKind kind, string message)
        {
            if (kind == InstrumentKind.HantekHdm3065)
            {
                HantekDisplayStatus = message;
                OnPropertyChanged(nameof(DisplayStatus));
            }
            else if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720DisplayStatus = message;
            }
            else
            {
                HpDisplayStatus = message;
            }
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

        private sealed record DisplayScale(string DisplayUnit, double Multiplier);
    }
}


