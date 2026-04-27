using System.Collections.ObjectModel;
using System.Globalization;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Tests;
using DMM_Line.Common.Workspace;
using DMM_Line.ViewModels.Formatting;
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
        private string? _selectedHantekSampleRate;
        private string? _selectedHantekMeasurementType;
        private string? _selectedHantekRange;
        private string? _selectedHpResolution;
        private string? _selectedHpSampleRate;
        private string? _selectedHpMeasurementType;
        private string? _selectedHpRange;
        private string _hantekDisplayMode = string.Empty;
        private string _hpDisplayMode = string.Empty;
        private string _hantekDisplayRange = string.Empty;
        private string _hpDisplayRange = string.Empty;
        private string _hantekDisplayStatus = string.Empty;
        private string _hpDisplayStatus = string.Empty;
        private string _hantekDisplayUnit = string.Empty;
        private string _hpDisplayUnit = string.Empty;
        private string _hantekDisplayValue = string.Empty;
        private string _hpDisplayValue = string.Empty;
        private string _elapsedValue = "00:00:00";
        private string _selectedPeriodHours = "00";
        private string _selectedPeriodMinutes = "00";
        private string _selectedPeriodSeconds = "00";
        private string? _lastAppliedHantekFunction;
        private string? _lastConfirmedHantekRange;
        private string? _lastConfirmedHpRange;
        private bool _isAcquisitionRunning;
        private bool _isAcquisitionPaused;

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
            HpSampleRows = new ObservableCollection<AcquisitionSampleRow>();

            HantekNplcOptions = new ObservableCollection<string>(["0.02 PLC", "0.2 PLC", "1 PLC", "10 PLC", "100 PLC"]);
            HantekSampleRateOptions = new ObservableCollection<string>();
            HantekMeasurementTypeOptions = new ObservableCollection<string>(
            [
                "⎓ V DC",
                "∿ V AC",
                "⎓ A DC",
                "∿ A AC",
                "Ω 2W Resistance",
                "Ω 4W Resistance",
                "ƒ Frequency",
                "∥ Capacitance",
                "•))) Continuity",
                "▶| Diode Test",
                "°C Temperature"
            ]);
            HantekRangeOptions = new ObservableCollection<string>();

            HpResolutionOptions = new ObservableCollection<string>(["3.5 digits", "4.5 digits", "5.5 digits"]);
            HpSampleRateOptions = new ObservableCollection<string>();
            HpMeasurementTypeOptions = new ObservableCollection<string>(
            [
                "⎓ V DC",
                "∿ V AC",
                "⎓ A DC",
                "∿ A AC",
                "Ω 2W Resistance",
                "Ω 4W Resistance"
            ]);
            HpRangeOptions = new ObservableCollection<string>();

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
        public string ChartTitle => IsPtBr ? "Gráfico de aquisição" : "Acquisition chart";
        public string TimeAxisLabel => IsPtBr ? "Tempo (s)" : "Time (s)";
        public string MeasuredValueAxisLabel => IsPtBr ? "Valor medido" : "Measured value";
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
        public string HantekMeasurementTypeLabel => IsPtBr ? "Função de medição" : "Measurement function";
        public string HantekRangeLabel => "Range";
        public string HantekSampleRateInfo => BuildHantekSampleRateInfo(SelectedHantekNplc);
        public string HpResolutionLabel => IsPtBr ? "Resolução" : "Resolution";
        public string HpSampleRateLabel => "Sample rate";
        public string HpMeasurementTypeLabel => IsPtBr ? "Função de medição" : "Measurement function";
        public string HpRangeLabel => "Range";
        public string HpSampleRateInfo => BuildHpSampleRateInfo(SelectedHpResolution, SelectedHpMeasurementType, SelectedHpRange);

        public ObservableCollection<string> HantekNplcOptions { get; }
        public ObservableCollection<string> HantekSampleRateOptions { get; }
        public ObservableCollection<string> HantekMeasurementTypeOptions { get; }
        public ObservableCollection<string> HantekRangeOptions { get; }
        public ObservableCollection<string> HpResolutionOptions { get; }
        public ObservableCollection<string> HpSampleRateOptions { get; }
        public ObservableCollection<string> HpMeasurementTypeOptions { get; }
        public ObservableCollection<string> HpRangeOptions { get; }

        public string? SelectedHantekNplc
        {
            get => _selectedHantekNplc;
            set
            {
                if (SetProperty(ref _selectedHantekNplc, value))
                {
                    UpdateHantekSampleRateOptions(value);
                    OnPropertyChanged(nameof(HantekSampleRateInfo));
                }
            }
        }

        public string? SelectedHantekSampleRate
        {
            get => _selectedHantekSampleRate;
            set => SetProperty(ref _selectedHantekSampleRate, value);
        }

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

        public bool IsHantekSampleRateEnabled => HantekSampleRateOptions.Count > 0;
        public bool IsHantekRangeEnabled => HantekRangeOptions.Count > 0;

        public string? SelectedHpResolution
        {
            get => _selectedHpResolution;
            set
            {
                if (SetProperty(ref _selectedHpResolution, value))
                {
                    UpdateHpSampleRateOptions(value, SelectedHpMeasurementType, SelectedHpRange);
                    OnPropertyChanged(nameof(HpSampleRateInfo));
                }
            }
        }

        public string? SelectedHpSampleRate
        {
            get => _selectedHpSampleRate;
            set => SetProperty(ref _selectedHpSampleRate, value);
        }

        public string? SelectedHpMeasurementType
        {
            get => _selectedHpMeasurementType;
            set
            {
                value = MeasurementPresentation.NormalizeMeasurementType(value);
                if (SetProperty(ref _selectedHpMeasurementType, value))
                {
                    UpdateHpRangeOptions(value);
                    UpdateHpSampleRateOptions(SelectedHpResolution, value, SelectedHpRange);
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
                    UpdateHpSampleRateOptions(SelectedHpResolution, SelectedHpMeasurementType, value);
                    OnPropertyChanged(nameof(HpSampleRateInfo));
                }
            }
        }

        public bool IsHpSampleRateEnabled => HpSampleRateOptions.Count > 0;
        public bool IsHpRangeEnabled => HpRangeOptions.Count > 0;

        public string HantekDisplayValue
        {
            get => _hantekDisplayValue;
            private set => SetProperty(ref _hantekDisplayValue, value);
        }

        public string HpDisplayValue
        {
            get => _hpDisplayValue;
            private set => SetProperty(ref _hpDisplayValue, value);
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

        public ObservableCollection<AcquisitionSampleRow> HantekSampleRows { get; }
        public ObservableCollection<AcquisitionSampleRow> HpSampleRows { get; }

        public bool IsHantekConnected => _instrumentConnectionService?.IsConnected(InstrumentKind.HantekHdm3065) == true;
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

        public bool CanStartAcquisition => (IsHantekConnected || IsHpConnected) && (!IsAcquisitionRunning || IsAcquisitionPaused);
        public bool CanPauseAcquisition => IsAcquisitionRunning && !IsAcquisitionPaused;
        public bool CanStopAcquisition => IsAcquisitionRunning || IsAcquisitionPaused;
        public IAcquisitionTestFileService? AcquisitionTestFileService => _acquisitionTestFileService;
        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

        public HantekTestConfiguration CreateHantekTestConfiguration()
        {
            return new HantekTestConfiguration(
                IsHantekConnected,
                MeasurementPresentation.NormalizeMeasurementType(SelectedHantekMeasurementType),
                SelectedHantekNplc,
                SelectedHantekSampleRate,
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
                SelectedHpSampleRate,
                SelectedHpRange,
                _lastConfirmedHpRange,
                powerLineFrequency);
        }

        public string GetMeasurementUnit(InstrumentKind kind)
        {
            string? measurementType = kind == InstrumentKind.HantekHdm3065
                ? SelectedHantekMeasurementType
                : SelectedHpMeasurementType;

            return MeasurementPresentation.DecorateDisplayedUnit(measurementType, ResolveMeasurementUnit(measurementType));
        }

        public async Task ApplyHantekConfigurationAsync(string? nplc, string? sampleRate, string? measurementType, string? range)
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

            string function = MapHantekFunction(measurementType);
            bool functionChanged = !string.Equals(_lastAppliedHantekFunction, function, StringComparison.OrdinalIgnoreCase);
            if (functionChanged)
            {
                string configureCommand = BuildHantekConfigureCommand(function);
                await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, configureCommand);
                _lastAppliedHantekFunction = function;
            }

            if (functionChanged && SupportsNplc(function) && !string.IsNullOrWhiteSpace(nplc))
            {
                string nplcValue = nplc.Replace(" PLC", string.Empty, StringComparison.OrdinalIgnoreCase);
                await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, $"SENS:{function}:NPLC {nplcValue}");
                _ = await _instrumentConnectionService.QueryAsync(InstrumentKind.HantekHdm3065, $"SENS:{function}:NPLC?");
            }

            await ApplyRangeAsync(InstrumentKind.HantekHdm3065, function, range);
            if (functionChanged)
            {
                await ApplyHantekSpeedOptimizationsAsync(function);
            }
            UpdateDisplay(InstrumentKind.HantekHdm3065, measurementType, range, nplc, sampleRate);
        }

        public async Task ApplyHpConfigurationAsync(string? resolution, string? sampleRate, string? measurementType, string? range)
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

            string functionCode = measurementType switch
            {
                var text when text.Contains("V DC", StringComparison.OrdinalIgnoreCase) => "F1",
                var text when text.Contains("V AC", StringComparison.OrdinalIgnoreCase) => "F2",
                var text when text.Contains("2W", StringComparison.OrdinalIgnoreCase) => "F3",
                var text when text.Contains("4W", StringComparison.OrdinalIgnoreCase) => "F4",
                var text when text.Contains("A DC", StringComparison.OrdinalIgnoreCase) => "F5",
                var text when text.Contains("A AC", StringComparison.OrdinalIgnoreCase) => "F6",
                _ => "F1"
            };

            string digitsCode = resolution switch
            {
                "3.5 digits" => "N3",
                "4.5 digits" => "N4",
                "5.5 digits" => "N5",
                _ => "N4"
            };

            string rangeCode = range switch
            {
                null or "" => "RA",
                "Auto" => "RA",
                "30 mV" => "R-2",
                "300 mV" => "R-1",
                "3 V" => "R0",
                "30 V" => "R1",
                "300 V" => "R2",
                "300 mA" => "R-1",
                "3 A" => "R0",
                "30 Ω" => "R1",
                "300 Ω" => "R2",
                "3 kΩ" => "R3",
                "30 kΩ" => "R4",
                "300 kΩ" => "R5",
                "3 MΩ" => "R6",
                "30 MΩ" => "R7",
                _ => "RA"
            };

            string triggerCode = ShouldUseHpFastTrigger(measurementType, range) ? "T5" : "T3";
            await _instrumentConnectionService.WriteAsync(InstrumentKind.Hp3478A, $"{functionCode}{rangeCode}{digitsCode}{triggerCode}");
            _lastConfirmedHpRange = null;
            UpdateDisplay(InstrumentKind.Hp3478A, measurementType, range, resolution, sampleRate);
        }

        public async Task<string> ReadHantekMeasurementAsync(CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            return await _instrumentConnectionService.QueryAsync(InstrumentKind.HantekHdm3065, "READ?", cancellationToken);
        }

        public bool TryGetConfiguredHantekSampleRate(out double samplesPerSecond)
        {
            return TryParseConfiguredSampleRate(SelectedHantekSampleRate, out samplesPerSecond);
        }

        public async Task<IReadOnlyList<string>> ReadHantekMeasurementBatchAsync(int sampleCount, CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            int effectiveCount = Math.Max(sampleCount, 1);
            int fetchTimeoutMilliseconds = CalculateHantekFetchTimeoutMilliseconds(effectiveCount);
            string response = await _instrumentConnectionService.QueryWithTimeoutAsync(
                InstrumentKind.HantekHdm3065,
                $"ABOR;:TRIG:SOUR IMM;COUN 1;:SAMP:COUN {effectiveCount};:INIT;:FETC?",
                fetchTimeoutMilliseconds,
                cancellationToken);
            return ParseHantekBatchResponse(response);
        }

        public async Task StartHantekBufferedAcquisitionAsync(int sampleCount, CancellationToken cancellationToken = default)
        {
            if (!IsHantekConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HDM3065 não conectado.");
            }

            int effectiveCount = Math.Max(sampleCount, 1);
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

        protected override void OnLanguageChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(Subtitle));
            OnPropertyChanged(nameof(DisplayTitle));
            OnPropertyChanged(nameof(HantekDisplayHeader));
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
            OnPropertyChanged(nameof(CanStartAcquisition));
            OnPropertyChanged(nameof(CanPauseAcquisition));
            OnPropertyChanged(nameof(CanStopAcquisition));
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
            OnPropertyChanged(nameof(HantekSampleRateInfo));
            OnPropertyChanged(nameof(HpResolutionLabel));
            OnPropertyChanged(nameof(HpSampleRateLabel));
            OnPropertyChanged(nameof(HpMeasurementTypeLabel));
            OnPropertyChanged(nameof(HpRangeLabel));
            OnPropertyChanged(nameof(HpSampleRateInfo));
        }

        public void ResetAcquisitionData()
        {
            HantekSampleRows.Clear();
            HpSampleRows.Clear();
            HantekDisplayValue = string.Empty;
            HpDisplayValue = string.Empty;
            ElapsedValue = "00:00:00";
            OnPropertyChanged(nameof(DisplayValue));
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

        public async Task<(bool ShouldStart, IAcquisitionTestSession? Session)> PrepareTestSessionAsync(CancellationToken cancellationToken = default)
        {
            bool? decision = _userDialogService?.ShowYesNoCancel(
                IsPtBr ? "Deseja salvar o ensaio?" : "Do you want to save the test?",
                IsPtBr ? "Salvar ensaio" : "Save test");

            if (decision is null)
            {
                return (false, null);
            }

            if (decision == false)
            {
                return (true, null);
            }

            if (_acquisitionTestFileService is null)
            {
                _userDialogService?.ShowError(
                    IsPtBr
                        ? "O serviço de salvamento do ensaio não está disponível."
                        : "The test save service is not available.",
                    IsPtBr ? "Salvar ensaio" : "Save test");
                return (false, null);
            }

            string initialDirectory = _workspaceFileService?.GetTestsDirectory()
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DMM-Line", "Test");
            _workspaceFileService?.EnsureDirectoryExists(initialDirectory);

            string? filePath = _userDialogService?.ShowSaveFileDialog(new FileDialogRequest(
                Title: IsPtBr ? "Salvar ensaio" : "Save test",
                Filter: "DMM-Line Test (*.dmm)|*.dmm",
                DefaultExtension: ".dmm",
                InitialDirectory: initialDirectory,
                FileName: $"Ensaio_{DateTime.Now:yyyyMMdd_HHmmss}.dmm",
                AddExtension: true,
                OverwritePrompt: true));

            if (string.IsNullOrWhiteSpace(filePath))
            {
                return (false, null);
            }

            try
            {
                IAcquisitionTestSession session = await _acquisitionTestFileService.CreateSessionAsync(
                    filePath,
                    CreateHantekTestConfiguration(),
                    CreateHpTestConfiguration());
                return (true, session);
            }
            catch (Exception ex)
            {
                _userDialogService?.ShowError(
                    IsPtBr
                        ? $"Falha ao criar o arquivo do ensaio: {ex.Message}"
                        : $"Failed to create the test file: {ex.Message}",
                    IsPtBr ? "Salvar ensaio" : "Save test");
                return (false, null);
            }
        }

        public string? GetMeasurementType(InstrumentKind kind)
        {
            return MeasurementPresentation.NormalizeMeasurementType(kind == InstrumentKind.HantekHdm3065
                ? SelectedHantekMeasurementType
                : SelectedHpMeasurementType);
        }

        public string? GetSampleRate(InstrumentKind kind)
        {
            return kind == InstrumentKind.HantekHdm3065
                ? SelectedHantekSampleRate
                : SelectedHpSampleRate;
        }

        public string GetUnitForInstrument(InstrumentKind kind)
        {
            return kind == InstrumentKind.HantekHdm3065 ? HantekDisplayUnit : HpDisplayUnit;
        }

        public double? RegisterMeasurement(InstrumentKind kind, string rawMeasurement, DateTime sampleTime)
        {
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

            string displayValue = numericValue.ToString("0.000###", CultureInfo.InvariantCulture);
            string unit = GetUnitForInstrument(kind);
            AcquisitionSampleRow row = new(
                displayValue,
                unit,
                sampleTime.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));

            if (kind == InstrumentKind.HantekHdm3065)
            {
                HantekDisplayValue = displayValue;
                HantekSampleRows.Add(row);
                OnPropertyChanged(nameof(DisplayValue));
            }
            else
            {
                HpDisplayValue = displayValue;
                HpSampleRows.Add(row);
            }

            return numericValue;
        }

        private void UpdateHantekSampleRateOptions(string? nplc)
        {
            string[] options = nplc switch
            {
                "0.02 PLC" => ["50 Sa/s", "10 Sa/s", "5 Sa/s", "2 Sa/s", "1 Sa/s"],
                "0.2 PLC" => ["10 Sa/s", "5 Sa/s", "2 Sa/s", "1 Sa/s"],
                "1 PLC" => ["5 Sa/s", "2 Sa/s", "1 Sa/s"],
                "10 PLC" => ["2 Sa/s", "1 Sa/s"],
                "100 PLC" => ["1 Sa/s"],
                _ => []
            };

            ReplaceOptions(HantekSampleRateOptions, options);
            if (SelectedHantekSampleRate is null || !HantekSampleRateOptions.Contains(SelectedHantekSampleRate))
            {
                SelectedHantekSampleRate = HantekSampleRateOptions.FirstOrDefault();
            }

            OnPropertyChanged(nameof(IsHantekSampleRateEnabled));
        }

        private string BuildHantekSampleRateInfo(string? nplc)
        {
            if (string.IsNullOrWhiteSpace(nplc))
            {
                return IsPtBr
                    ? "Selecione o NPLC para ver as taxas suportadas no modo estável atual."
                    : "Select the NPLC to view the supported rates for the current stable mode.";
            }

            return IsPtBr
                ? "Taxas acima de 5 Sa/s usam aquisição rápida em lote via memória interna. Para aumentar a chance de atingir a taxa configurada, prefira faixa fixa em vez de Auto."
                : "Rates above 5 Sa/s use fast batch acquisition through the instrument memory. To improve the chance of reaching the configured rate, prefer a fixed range instead of Auto.";
        }

        private void UpdateHpSampleRateOptions(string? resolution, string? measurementType, string? range)
        {
            string[] options = GetHpSupportedSampleRates(resolution, measurementType, range);

            ReplaceOptions(HpSampleRateOptions, options);
            if (SelectedHpSampleRate is null || !HpSampleRateOptions.Contains(SelectedHpSampleRate))
            {
                SelectedHpSampleRate = HpSampleRateOptions.FirstOrDefault();
            }

            OnPropertyChanged(nameof(IsHpSampleRateEnabled));
        }

        private void UpdateHantekRangeOptions(string? measurementType)
        {
            string[] correctedOptions = GetHantekRangeOptionsV2(measurementType);
            ReplaceOptions(HantekRangeOptions, correctedOptions);
            if (SelectedHantekRange is null || !HantekRangeOptions.Contains(SelectedHantekRange))
            {
                SelectedHantekRange = HantekRangeOptions.FirstOrDefault();
            }

            OnPropertyChanged(nameof(IsHantekRangeEnabled));

#if false
            string[] options = measurementType switch
            {
                var text when IsText(text, "V DC") => ["100 mV", "1 V", "10 V", "100 V", "1000 V"],
                var text when IsText(text, "V AC") => ["100 mV", "1 V", "10 V", "100 V", "750 V"],
                var text when IsText(text, "A DC") || IsText(text, "A AC") => ["Auto", "100 μA", "1 mA", "10 mA", "100 mA", "1 A", "3 A"],
                var text when IsText(text, "2W Resistance") || IsText(text, "4W Resistance") => ["Auto", "100 Ω", "1 kΩ", "10 kΩ", "100 kΩ", "1 MΩ", "10 MΩ", "100 MΩ"],
                var text when IsText(text, "Frequency") => ["Auto", "100 Hz", "1 kHz", "10 kHz", "100 kHz", "1 MHz"],
                var text when IsText(text, "Capacitance") => ["Auto", "1 nF", "10 nF", "100 nF", "1 μF", "10 μF", "100 μF"],
                var text when IsText(text, "Continuity") => ["Auto"],
                var text when IsText(text, "Diode Test") => ["Auto"],
                var text when IsText(text, "Temperature") => ["Auto"],
                _ => []
            };

            ReplaceOptions(HantekRangeOptions, options);
            if (SelectedHantekRange is null || !HantekRangeOptions.Contains(SelectedHantekRange))
            {
                SelectedHantekRange = null;
            }

            OnPropertyChanged(nameof(IsHantekRangeEnabled));
#endif
        }

        private void UpdateHpRangeOptions(string? measurementType)
        {
            string[] options = measurementType switch
            {
                var text when IsText(text, "V DC") => ["Auto", "30 mV", "300 mV", "3 V", "30 V", "300 V"],
                var text when IsText(text, "V AC") => ["Auto", "300 mV", "3 V", "30 V", "300 V"],
                var text when IsText(text, "A DC") || IsText(text, "A AC") => ["Auto", "300 mA", "3 A"],
                var text when IsText(text, "2W Resistance") || IsText(text, "4W Resistance") => ["Auto", "30 Ω", "300 Ω", "3 kΩ", "30 kΩ", "300 kΩ", "3 MΩ", "30 MΩ"],
                _ => []
            };

            ReplaceOptions(HpRangeOptions, options);
            if (SelectedHpRange is null || !HpRangeOptions.Contains(SelectedHpRange))
            {
                SelectedHpRange = null;
            }

            OnPropertyChanged(nameof(IsHpRangeEnabled));
        }

        private static string[] GetHantekRangeOptionsV2(string? measurementType)
        {
            return measurementType switch
            {
                var text when IsText(text, "V DC") => ["100 mV", "1 V", "10 V", "100 V", "1000 V"],
                var text when IsText(text, "V AC") => ["100 mV", "1 V", "10 V", "100 V", "750 V"],
                var text when IsText(text, "A DC") || IsText(text, "A AC") => ["100 μA", "1 mA", "10 mA", "100 mA", "1 A", "3 A", "10 A"],
                var text when IsText(text, "2W Resistance") || IsText(text, "4W Resistance") => ["100 Ω", "1 kΩ", "10 kΩ", "100 kΩ", "1 MΩ", "10 MΩ", "100 MΩ"],
                var text when IsText(text, "Frequency") => ["100 mV", "1 V", "10 V", "100 V", "750 V"],
                var text when IsText(text, "Capacitance") => ["1 nF", "10 nF", "100 nF", "1 μF", "10 μF", "100 μF"],
                var text when IsText(text, "Continuity") => [],
                var text when IsText(text, "Diode Test") => [],
                var text when IsText(text, "Temperature") => [],
                _ => []
            };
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
                var text when IsText(text, "V ") => "V",
                var text when IsText(text, "A ") => "A",
                var text when IsText(text, "Resistance") || IsText(text, "Ω") => "Ω",
                var text when IsText(text, "Frequency") => "Hz",
                var text when IsText(text, "Capacitance") => "F",
                var text when IsText(text, "Temperature") => "°C",
                _ => string.Empty
            };
        }

        private string[] GetHpSupportedSampleRates(string? resolution, string? measurementType, string? range)
        {
            double theoreticalMax = GetHpTheoreticalMaxRate(resolution);
            string[] baseOptions = ["48 rdg/s", "16 rdg/s", "5 rdg/s", "2 rdg/s", "1 rdg/s"];

            if (theoreticalMax <= 0)
            {
                return [];
            }

            bool isAcMeasurement = IsText(measurementType, "V AC") || IsText(measurementType, "A AC");
            bool isHighOhmsRange =
                IsText(measurementType, "Resistance") &&
                (string.Equals(range, "3 MΩ", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(range, "30 MΩ", StringComparison.OrdinalIgnoreCase));

            // Single Trigger on AC and high-ohms is slower because the 3478A inserts extra delays.
            // If the app later chooses Fast Trigger (T5), these delays are omitted again.
            if (isAcMeasurement || isHighOhmsRange)
            {
                return baseOptions.Where(option => ParseRateValue(option) <= theoreticalMax).ToArray();
            }

            return baseOptions.Where(option => ParseRateValue(option) <= theoreticalMax).ToArray();
        }

        private static bool ShouldUseHpFastTrigger(string measurementType, string? range)
        {
            return IsText(measurementType, "V AC") ||
                   IsText(measurementType, "A AC") ||
                   IsText(measurementType, "Resistance") ||
                   (IsText(measurementType, "Resistance") &&
                    (string.Equals(range, "3 MΩ", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(range, "30 MΩ", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(range, "Auto", StringComparison.OrdinalIgnoreCase)));
        }

        private string BuildHpSampleRateInfo(string? resolution, string? measurementType, string? range)
        {
            if (string.IsNullOrWhiteSpace(resolution) || string.IsNullOrWhiteSpace(measurementType))
            {
                return IsPtBr
                    ? "Selecione a resolução e a função de medição para ver a taxa máxima teórica."
                    : "Select the resolution and measurement function to view the theoretical maximum rate.";
            }

            string[] options = GetHpSupportedSampleRates(resolution, measurementType, range);
            if (options.Length == 0)
            {
                return IsPtBr
                    ? "Nenhuma taxa de aquisição disponível para esta combinação."
                    : "No acquisition rate available for this combination.";
            }

            double theoreticalMax = GetHpTheoreticalMaxRate(resolution);
            string maxRate = theoreticalMax.ToString(theoreticalMax % 1 == 0 ? "0" : "0.0", CultureInfo.InvariantCulture);
            string mainsText = _hp3478ASettingsService.PowerLineFrequency == HpPowerLineFrequency.Hz60 ? "60 Hz" : "50 Hz";
            string triggerInfo = ShouldUseHpFastTrigger(measurementType, range)
                ? (IsPtBr ? "com Fast Trigger (T5)" : "with Fast Trigger (T5)")
                : (IsPtBr ? "com Single Trigger (T3)" : "with Single Trigger (T3)");

            return IsPtBr
                ? $"Taxa máxima teórica: {maxRate} {triggerInfo}. A taxa real também depende da controladora GPIB."
                : $"Theoretical maximum rate: {maxRate} {triggerInfo}. Actual throughput also depends on the GPIB controller.";
        }

        private double GetHpTheoreticalMaxRate(string? resolution)
        {
            return (_hp3478ASettingsService.PowerLineFrequency, resolution) switch
            {
                (HpPowerLineFrequency.Hz60, "3.5 digits") => 60.0,
                (HpPowerLineFrequency.Hz60, "4.5 digits") => 20.0,
                (HpPowerLineFrequency.Hz60, "5.5 digits") => 2.3,
                (HpPowerLineFrequency.Hz50, "3.5 digits") => 50.0,
                (HpPowerLineFrequency.Hz50, "4.5 digits") => 17.0,
                (HpPowerLineFrequency.Hz50, "5.5 digits") => 1.9,
                _ => 0.0
            };
        }

        private static double ParseRateValue(string option)
        {
            string numericText = option.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            return double.Parse(numericText, CultureInfo.InvariantCulture);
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
                string command = function switch
                {
                    "VOLT:DC" => "SENS:VOLT:DC:RANG?",
                    "VOLT:AC" => "SENS:VOLT:AC:RANG?",
                    "CURR:DC" => "SENS:CURR:DC:RANG?",
                    "CURR:AC" => "SENS:CURR:AC:RANG?",
                    "RES" => "SENS:RES:RANG?",
                    "FRES" => "SENS:FRES:RANG?",
                    "CAP" => "SENS:CAP:RANG?",
                    "FREQ" => "SENS:FREQ:VOLT:RANG?",
                    _ => string.Empty
                };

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

        private async Task ValidateHantekConfiguredRangeAsync(string function, string? requestedRange)
        {
            if (string.IsNullOrWhiteSpace(requestedRange))
            {
                return;
            }

            if (!TryConvertHantekRangeToScpiValue(requestedRange, out string requestedValue) ||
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
            _lastConfirmedHantekRange = TryFormatHantekConfirmedRange(function, confirmedNumericValue.Value) ?? confirmedConfiguration;

            if (Math.Abs(confirmedNumericValue.Value - requestedNumericValue) <= Math.Max(1e-9, Math.Abs(requestedNumericValue) * 1e-6))
            {
                return;
            }

            throw new InvalidOperationException(
                IsPtBr
                    ? $"O HDM3065 não confirmou a faixa solicitada. Solicitação: {requestedRange}. Retorno do instrumento: {confirmedConfiguration}"
                    : $"The HDM3065 did not confirm the requested range. Requested: {requestedRange}. Instrument response: {confirmedConfiguration}");
        }

        private static string BuildHantekConfigureCommand(string function)
        {
            return function switch
            {
                "VOLT:DC" => "CONF:VOLT:DC",
                "VOLT:AC" => "CONF:VOLT:AC",
                "CURR:DC" => "CONF:CURR:DC",
                "CURR:AC" => "CONF:CURR:AC",
                "RES" => "CONF:RES",
                "FRES" => "CONF:FRES",
                "CAP" => "CONF:CAP",
                "FREQ" => "CONF:FREQ",
                "CONT" => "CONF:CONT",
                "DIOD" => "CONF:DIOD",
                "TEMP" => "CONF:TEMP",
                _ => "CONF:VOLT:DC"
            };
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

            if (!TryConvertHantekRangeToScpiLiteral(range, out string rangeLiteral))
            {
                throw new InvalidOperationException($"Range invalido para o HDM3065: {range}");
            }

            string rangeCommand = function == "FREQ"
                ? $"SENS:FREQ:VOLT:RANG {rangeLiteral}"
                : $"SENS:{function}:RANG {rangeLiteral}";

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

        private int CalculateHantekFetchTimeoutMilliseconds(int sampleCount)
        {
            if (!TryParseConfiguredSampleRate(SelectedHantekSampleRate, out double samplesPerSecond) || samplesPerSecond <= 0)
            {
                return 5000;
            }

            double expectedDurationMilliseconds = (sampleCount / samplesPerSecond) * 1000d;
            double timeoutWithMargin = expectedDurationMilliseconds + Math.Max(4000d, expectedDurationMilliseconds);
            return (int)Math.Clamp(Math.Ceiling(timeoutWithMargin), 5000d, 60000d);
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

        private static bool TryConvertHantekRangeToScpiValue(string range, out string numericRange)
        {
            numericRange = string.Empty;

            string[] tokens = range.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
            {
                return false;
            }

            if (!double.TryParse(tokens[0].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                return false;
            }

            double multiplier = tokens.Length > 1 ? tokens[1].ToLowerInvariant() switch
            {
                "uv" => 1e-6,
                "μv" => 1e-6,
                "mv" => 1e-3,
                "v" => 1d,
                "ua" => 1e-6,
                "μa" => 1e-6,
                "ma" => 1e-3,
                "a" => 1d,
                "ohm" => 1d,
                "ω" => 1d,
                "kohm" => 1e3,
                "kω" => 1e3,
                "mohm" => 1e6,
                "mω" => 1e6,
                "nf" => 1e-9,
                "uf" => 1e-6,
                "μf" => 1e-6,
                _ => 1d
            } : 1d;

            double effectiveValue = value * multiplier;
            numericRange = effectiveValue.ToString("0.############################", CultureInfo.InvariantCulture);
            return true;
        }

        private static bool TryConvertHantekRangeToScpiLiteral(string range, out string rangeLiteral)
        {
            rangeLiteral = range switch
            {
                "100 mV" => "100 mV",
                "1 V" => "1 V",
                "10 V" => "10 V",
                "100 V" => "100 V",
                "750 V" => "750 V",
                "1000 V" => "1000 V",
                "100 μA" => "100 uA",
                "1 mA" => "1 mA",
                "10 mA" => "10 mA",
                "100 mA" => "100 mA",
                "1 A" => "1 A",
                "3 A" => "3 A",
                "10 A" => "10 A",
                "100 Ω" => "100 OHM",
                "1 kΩ" => "1 KOHM",
                "10 kΩ" => "10 KOHM",
                "100 kΩ" => "100 KOHM",
                "1 MΩ" => "1 MOHM",
                "10 MΩ" => "10 MOHM",
                "100 MΩ" => "100 MOHM",
                "1 nF" => "1 nF",
                "10 nF" => "10 nF",
                "100 nF" => "100 nF",
                "1 μF" => "1 uF",
                "10 μF" => "10 uF",
                "100 μF" => "100 uF",
                _ => string.Empty
            };

            return !string.IsNullOrWhiteSpace(rangeLiteral);
        }

        private static string? TryFormatHantekConfirmedRange(string function, double confirmedRange)
        {
            return function switch
            {
                "VOLT:DC" => MatchConfirmedRange(confirmedRange, ["100 mV", "1 V", "10 V", "100 V", "1000 V"]),
                "VOLT:AC" => MatchConfirmedRange(confirmedRange, ["100 mV", "1 V", "10 V", "100 V", "750 V"]),
                "CURR:DC" or "CURR:AC" => MatchConfirmedRange(confirmedRange, ["100 μA", "1 mA", "10 mA", "100 mA", "1 A", "3 A", "10 A"]),
                "RES" or "FRES" => MatchConfirmedRange(confirmedRange, ["100 Ω", "1 kΩ", "10 kΩ", "100 kΩ", "1 MΩ", "10 MΩ", "100 MΩ"]),
                "CAP" => MatchConfirmedRange(confirmedRange, ["1 nF", "10 nF", "100 nF", "1 μF", "10 μF", "100 μF"]),
                "FREQ" => MatchConfirmedRange(confirmedRange, ["100 mV", "1 V", "10 V", "100 V", "750 V"]),
                _ => null
            };
        }

        private static string? MatchConfirmedRange(double confirmedRange, IReadOnlyList<string> candidates)
        {
            foreach (string candidate in candidates)
            {
                if (!TryConvertHantekRangeToScpiValue(candidate, out string scpiValue) ||
                    !double.TryParse(scpiValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double candidateValue))
                {
                    continue;
                }

                if (Math.Abs(candidateValue - confirmedRange) <= Math.Max(1e-9, Math.Abs(candidateValue) * 1e-6))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static string MapHantekFunction(string measurementType)
        {
            if (measurementType.Contains("V DC", StringComparison.OrdinalIgnoreCase)) return "VOLT:DC";
            if (measurementType.Contains("V AC", StringComparison.OrdinalIgnoreCase)) return "VOLT:AC";
            if (measurementType.Contains("A DC", StringComparison.OrdinalIgnoreCase)) return "CURR:DC";
            if (measurementType.Contains("A AC", StringComparison.OrdinalIgnoreCase)) return "CURR:AC";
            if (measurementType.Contains("4W", StringComparison.OrdinalIgnoreCase)) return "FRES";
            if (measurementType.Contains("Resistance", StringComparison.OrdinalIgnoreCase) || measurementType.Contains("Ω", StringComparison.OrdinalIgnoreCase)) return "RES";
            if (measurementType.Contains("Frequency", StringComparison.OrdinalIgnoreCase)) return "FREQ";
            if (measurementType.Contains("Capacitance", StringComparison.OrdinalIgnoreCase)) return "CAP";
            if (measurementType.Contains("Continuity", StringComparison.OrdinalIgnoreCase)) return "CONT";
            if (measurementType.Contains("Diode", StringComparison.OrdinalIgnoreCase)) return "DIOD";
            if (measurementType.Contains("Temperature", StringComparison.OrdinalIgnoreCase)) return "TEMP";
            return "VOLT:DC";
        }

        private static bool SupportsNplc(string function)
        {
            return function is "VOLT:DC" or "CURR:DC" or "RES" or "FRES" or "TEMP";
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
            OnPropertyChanged(nameof(IsHantekConnected));
            OnPropertyChanged(nameof(IsHpConnected));
            OnPropertyChanged(nameof(CanStartAcquisition));
            OnPropertyChanged(nameof(CanPauseAcquisition));
            OnPropertyChanged(nameof(CanStopAcquisition));

            if (!IsHantekConnected)
            {
                _lastAppliedHantekFunction = null;
                _lastConfirmedHantekRange = null;
                ClearDisplay(InstrumentKind.HantekHdm3065);
                HantekSampleRows.Clear();
            }

            if (!IsHpConnected)
            {
                _lastConfirmedHpRange = null;
                ClearDisplay(InstrumentKind.Hp3478A);
                HpSampleRows.Clear();
            }
        }

        private void HandleHp3478ASettingsChanged(object? sender, EventArgs e)
        {
            UpdateHpSampleRateOptions(SelectedHpResolution, SelectedHpMeasurementType, SelectedHpRange);
            OnPropertyChanged(nameof(HpSampleRateInfo));
        }

        private void UpdateDisplay(InstrumentKind kind, string measurementType, string? range, string? precisionSetting, string? sampleRate)
        {
            string normalizedMeasurementType = MeasurementPresentation.NormalizeMeasurementType(measurementType);
            string normalizedRange = string.IsNullOrWhiteSpace(range) ? string.Empty : range;
            string unit = MeasurementPresentation.DecorateDisplayedUnit(normalizedMeasurementType, ResolveMeasurementUnit(normalizedMeasurementType));

            if (kind == InstrumentKind.HantekHdm3065)
            {
                HantekDisplayMode = normalizedMeasurementType;
                HantekDisplayRange = normalizedRange;
                HantekDisplayUnit = unit;
                HantekDisplayStatus = BuildStatusText(normalizedMeasurementType, normalizedRange, precisionSetting, sampleRate);
                OnPropertyChanged(nameof(DisplayMode));
                OnPropertyChanged(nameof(DisplayRange));
                OnPropertyChanged(nameof(DisplayUnit));
                OnPropertyChanged(nameof(DisplayStatus));
            }
            else
            {
                HpDisplayMode = normalizedMeasurementType;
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
    }
}


