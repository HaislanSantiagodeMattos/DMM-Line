using System.Collections.ObjectModel;
using System.Globalization;
using DMM_Line.Common.Instruments;
using DMM_Line.ViewModels.Localization;

namespace DMM_Line.ViewModels.Pages
{
    public sealed class AcquisitionViewModel : LocalizedViewModelBase
    {
        private readonly IInstrumentConnectionService? _instrumentConnectionService;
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
        private bool _isAcquisitionRunning;
        private bool _isAcquisitionPaused;

        public AcquisitionViewModel()
            : this(new LocalizationService(), instrumentConnectionService: null)
        {
        }

        public AcquisitionViewModel(
            LocalizationService localizationService,
            IInstrumentConnectionService? instrumentConnectionService)
            : base(localizationService)
        {
            _instrumentConnectionService = instrumentConnectionService;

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
        public string ChartTitle => IsPtBr ? "Grafico de aquisicao" : "Acquisition chart";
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
                    UpdateHpSampleRateOptions(value);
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
                if (SetProperty(ref _selectedHpMeasurementType, value))
                {
                    UpdateHpRangeOptions(value);
                }
            }
        }

        public string? SelectedHpRange
        {
            get => _selectedHpRange;
            set => SetProperty(ref _selectedHpRange, value);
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
        private bool IsPtBr => LocalizationService.CurrentLanguage == AppLanguage.PortugueseBrazil;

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
                    IsPtBr ? "Selecione o tipo de medicao antes de aplicar o NPLC." : "Select the measurement type before applying the NPLC.");
                return;
            }

            string function = MapHantekFunction(measurementType);
            await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, $"SENS:FUNC \"{function}\"");

            if (SupportsNplc(function) && !string.IsNullOrWhiteSpace(nplc))
            {
                string nplcValue = nplc.Replace(" PLC", string.Empty, StringComparison.OrdinalIgnoreCase);
                await _instrumentConnectionService.WriteAsync(InstrumentKind.HantekHdm3065, $"SENS:{function}:NPLC {nplcValue}");
                _ = await _instrumentConnectionService.QueryAsync(InstrumentKind.HantekHdm3065, $"SENS:{function}:NPLC?");
            }

            await ApplyRangeAsync(InstrumentKind.HantekHdm3065, function, range);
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
                    IsPtBr ? "Selecione o tipo de medicao antes de aplicar a resolucao." : "Select the measurement type before applying the resolution.");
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

            await _instrumentConnectionService.WriteAsync(InstrumentKind.Hp3478A, $"{functionCode}{rangeCode}{digitsCode}");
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

        public async Task<string> ReadHpMeasurementAsync(CancellationToken cancellationToken = default)
        {
            if (!IsHpConnected || _instrumentConnectionService is null)
            {
                throw new InvalidOperationException("HP 3478A não conectado.");
            }

            await _instrumentConnectionService.WriteAsync(InstrumentKind.Hp3478A, "T3", cancellationToken);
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
            OnPropertyChanged(nameof(HpResolutionLabel));
            OnPropertyChanged(nameof(HpSampleRateLabel));
            OnPropertyChanged(nameof(HpMeasurementTypeLabel));
            OnPropertyChanged(nameof(HpRangeLabel));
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

        public string? GetMeasurementType(InstrumentKind kind)
        {
            return kind == InstrumentKind.HantekHdm3065
                ? SelectedHantekMeasurementType
                : SelectedHpMeasurementType;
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
                "0.02 PLC" => ["50 Sa/s"],
                "0.2 PLC" => ["10 Sa/s"],
                "1 PLC" => ["5 Sa/s", "2 Sa/s", "1 Sa/s"],
                "10 PLC" => ["2 Sa/s", "1 Sa/s"],
                "100 PLC" => ["1 Sa/s"],
                _ => []
            };

            ReplaceOptions(HantekSampleRateOptions, options);
            if (SelectedHantekSampleRate is null || !HantekSampleRateOptions.Contains(SelectedHantekSampleRate))
            {
                SelectedHantekSampleRate = null;
            }

            OnPropertyChanged(nameof(IsHantekSampleRateEnabled));
        }

        private void UpdateHpSampleRateOptions(string? resolution)
        {
            string[] options = resolution switch
            {
                "3.5 digits" => ["48 rdg/s", "16 rdg/s", "5 rdg/s", "2 rdg/s", "1 rdg/s"],
                "4.5 digits" => ["16 rdg/s", "5 rdg/s", "2 rdg/s", "1 rdg/s"],
                "5.5 digits" => ["5 rdg/s", "2 rdg/s", "1 rdg/s"],
                _ => []
            };

            ReplaceOptions(HpSampleRateOptions, options);
            if (SelectedHpSampleRate is null || !HpSampleRateOptions.Contains(SelectedHpSampleRate))
            {
                SelectedHpSampleRate = null;
            }

            OnPropertyChanged(nameof(IsHpSampleRateEnabled));
        }

        private void UpdateHantekRangeOptions(string? measurementType)
        {
            string[] options = measurementType switch
            {
                var text when IsText(text, "V DC") || IsText(text, "V AC") => ["Auto", "100 mV", "1 V", "10 V", "100 V", "1000 V"],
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

        private static bool IsText(string? source, string fragment)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.Contains(fragment, StringComparison.OrdinalIgnoreCase);
        }

        private static void ReplaceOptions(ObservableCollection<string> target, IEnumerable<string> values)
        {
            target.Clear();
            foreach (string value in values)
            {
                target.Add(value);
            }
        }

        private async Task ApplyRangeAsync(InstrumentKind kind, string function, string? range)
        {
            if (_instrumentConnectionService is null || string.IsNullOrWhiteSpace(function))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(range) || range.Equals("Auto", StringComparison.OrdinalIgnoreCase))
            {
                await _instrumentConnectionService.WriteAsync(kind, $"SENS:{function}:RANG:AUTO ON");
                return;
            }

            string numericRange = range.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            await _instrumentConnectionService.WriteAsync(kind, $"SENS:{function}:RANG:AUTO OFF");
            await _instrumentConnectionService.WriteAsync(kind, $"SENS:{function}:RANG {numericRange}");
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

        private void HandleConnectionStateChanged(object? sender, InstrumentConnectionStateChangedEventArgs e)
        {
            OnPropertyChanged(nameof(IsHantekConnected));
            OnPropertyChanged(nameof(IsHpConnected));
            OnPropertyChanged(nameof(CanStartAcquisition));
            OnPropertyChanged(nameof(CanPauseAcquisition));
            OnPropertyChanged(nameof(CanStopAcquisition));

            if (!IsHantekConnected)
            {
                ClearDisplay(InstrumentKind.HantekHdm3065);
                HantekSampleRows.Clear();
            }

            if (!IsHpConnected)
            {
                ClearDisplay(InstrumentKind.Hp3478A);
                HpSampleRows.Clear();
            }
        }

        private void UpdateDisplay(InstrumentKind kind, string measurementType, string? range, string? precisionSetting, string? sampleRate)
        {
            string normalizedRange = string.IsNullOrWhiteSpace(range) ? string.Empty : range;
            string unit = measurementType switch
            {
                var text when text.Contains("V ", StringComparison.OrdinalIgnoreCase) => "V",
                var text when text.Contains("A ", StringComparison.OrdinalIgnoreCase) => "A",
                var text when text.Contains("Ω", StringComparison.OrdinalIgnoreCase) => "Ω",
                var text when text.Contains("Frequency", StringComparison.OrdinalIgnoreCase) => "Hz",
                var text when text.Contains("Capacitance", StringComparison.OrdinalIgnoreCase) => "F",
                var text when text.Contains("Temperature", StringComparison.OrdinalIgnoreCase) => "°C",
                _ => string.Empty
            };

            if (kind == InstrumentKind.HantekHdm3065)
            {
                HantekDisplayMode = measurementType;
                HantekDisplayRange = normalizedRange;
                HantekDisplayUnit = unit;
                HantekDisplayStatus = BuildStatusText(measurementType, normalizedRange, precisionSetting, sampleRate);
                OnPropertyChanged(nameof(DisplayMode));
                OnPropertyChanged(nameof(DisplayRange));
                OnPropertyChanged(nameof(DisplayUnit));
                OnPropertyChanged(nameof(DisplayStatus));
            }
            else
            {
                HpDisplayMode = measurementType;
                HpDisplayRange = normalizedRange;
                HpDisplayUnit = unit;
                HpDisplayStatus = BuildStatusText(measurementType, normalizedRange, precisionSetting, sampleRate);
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
