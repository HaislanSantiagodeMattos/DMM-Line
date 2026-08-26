using System.Collections.Concurrent;
using System.Globalization;
using DMM_Line.Common.Instruments;

namespace DMM_Line.Infrastructure.Instruments
{
    public sealed class SimulatedInstrumentConnectionService : IInstrumentConnectionService
    {
        private readonly ConcurrentDictionary<InstrumentKind, SimulatedInstrumentState> _states = new();

        public event EventHandler<InstrumentConnectionStateChangedEventArgs>? ConnectionStateChanged;

        public Task<InstrumentConnectionResult> DetectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            InstrumentConnectionResult result = settings.Kind switch
            {
                InstrumentKind.HantekHdm3065 => new(
                    true,
                    "HDM3065 simulado detectado.",
                    "Hantek,HDM3065,SIM,1.0",
                    "SIM::HDM3065"),
                InstrumentKind.YokogawaTy720 => new(
                    true,
                    "TY720 simulado detectado.",
                    "Yokogawa,TY720,SIM,1.0",
                    "SIM::TY720"),
                InstrumentKind.Hp3478A => new(
                    true,
                    "HP 3478A simulado detectado.",
                    "HP3478A,SIM,1.0",
                    "SIM::HP3478A"),
                _ => new(false, "Instrumento não suportado.")
            };

            return Task.FromResult(result);
        }

        public Task<InstrumentConnectionResult> ConnectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SimulatedInstrumentState state = _states.AddOrUpdate(
                settings.Kind,
                kind => new SimulatedInstrumentState(kind),
                (_, existing) =>
                {
                    existing.Reset();
                    return existing;
                });

            state.ResourceName = settings.Kind switch
            {
                InstrumentKind.HantekHdm3065 => "SIM::HDM3065",
                InstrumentKind.YokogawaTy720 => "SIM::TY720",
                _ => "SIM::HP3478A"
            };
            state.IsConnected = true;

            string identity = settings.Kind switch
            {
                InstrumentKind.HantekHdm3065 => "Hantek,HDM3065,SIM,1.0",
                InstrumentKind.YokogawaTy720 => "Yokogawa,TY720,SIM,1.0",
                _ => "HP3478A,SIM,1.0"
            };

            ConnectionStateChanged?.Invoke(
                this,
                new InstrumentConnectionStateChangedEventArgs(settings.Kind, true, state.ResourceName, identity));

            return Task.FromResult(
                new InstrumentConnectionResult(
                    true,
                    settings.Kind switch
                    {
                        InstrumentKind.HantekHdm3065 => "HDM3065 simulado conectado.",
                        InstrumentKind.YokogawaTy720 => "TY720 simulado conectado.",
                        _ => "HP 3478A simulado conectado."
                    },
                    identity,
                    state.ResourceName));
        }

        public Task DisconnectAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_states.TryGetValue(kind, out SimulatedInstrumentState? state) && state.IsConnected)
            {
                state.IsConnected = false;
                ConnectionStateChanged?.Invoke(this, new InstrumentConnectionStateChangedEventArgs(kind, false));
            }

            return Task.CompletedTask;
        }

        public Task<string> QueryAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(ExecuteQuery(GetState(kind), command));
        }

        public Task<string> QueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(ExecuteQuery(GetState(kind), command));
        }

        public Task<string?> TryQueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<string?>(ExecuteQuery(GetState(kind), command));
        }

        public Task<string> QueryBinaryBlockAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(ExecuteQuery(GetState(kind), command));
        }

        public async Task<string> ReadAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SimulatedInstrumentState state = GetState(kind);
            if (kind == InstrumentKind.YokogawaTy720 && state.Ty720ConsecutiveAcquisitionActive)
            {
                await Task.Delay(200, cancellationToken);
                return GenerateTy720RealtimeResponse(state);
            }

            return GenerateReading(state);
        }

        public Task TriggerAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        public Task WriteAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ExecuteWrite(GetState(kind), command);
            return Task.CompletedTask;
        }

        public bool IsConnected(InstrumentKind kind)
        {
            return _states.TryGetValue(kind, out SimulatedInstrumentState? state) && state.IsConnected;
        }

        public void DisconnectAll()
        {
            foreach ((InstrumentKind kind, SimulatedInstrumentState state) in _states)
            {
                if (!state.IsConnected)
                {
                    continue;
                }

                state.IsConnected = false;
                ConnectionStateChanged?.Invoke(this, new InstrumentConnectionStateChangedEventArgs(kind, false));
            }
        }

        private static string ExecuteQuery(SimulatedInstrumentState state, string command)
        {
            string normalized = command.Trim().ToUpperInvariant();

            if (normalized == "*IDN?")
            {
                return state.Kind == InstrumentKind.HantekHdm3065
                    ? "Hantek,HDM3065,SIM,1.0"
                    : state.Kind == InstrumentKind.YokogawaTy720
                        ? "Yokogawa,TY720,SIM,1.0"
                    : "HP3478A,SIM,1.0";
            }

            if (normalized.EndsWith(":NPLC?"))
            {
                return state.HantekNplc.ToString("0.##", CultureInfo.InvariantCulture);
            }

            if (state.Kind == InstrumentKind.HantekHdm3065 && normalized == "SENS:FUNC?")
            {
                return $"\"{state.MeasurementFunction}\"";
            }

            if (state.Kind == InstrumentKind.HantekHdm3065 && normalized.EndsWith(":RANG:AUTO?", StringComparison.Ordinal))
            {
                return state.HantekAutoRangeEnabled ? "1" : "0";
            }

            if (state.Kind == InstrumentKind.HantekHdm3065 && normalized.EndsWith(":RANG?", StringComparison.Ordinal))
            {
                double activeRange = state.HantekAutoRangeEnabled
                    ? ResolveSimulatedAutoRange(state.MeasurementFunction, Math.Abs(state.LastValue))
                    : ParseSimulatedFixedRange(state.Range);
                return activeRange.ToString("G", CultureInfo.InvariantCulture);
            }

            if (state.Kind == InstrumentKind.HantekHdm3065 && normalized.EndsWith(":TERM?", StringComparison.Ordinal))
            {
                return state.HantekCurrentTerminal.ToString(CultureInfo.InvariantCulture);
            }

            if (state.Kind == InstrumentKind.HantekHdm3065 && normalized.StartsWith("R?", StringComparison.Ordinal))
            {
                lock (state.SyncRoot)
                {
                    if (!state.HantekBufferedAcquisitionActive || state.HantekBufferedReadingsRemaining <= 0)
                    {
                        return string.Empty;
                    }

                    string countToken = normalized.Length > 2 ? normalized[2..].Trim() : "1";
                    int requestedCount = int.TryParse(countToken, out int parsedCount)
                        ? Math.Max(parsedCount, 1)
                        : 1;
                    int returnedCount = Math.Min(requestedCount, state.HantekBufferedReadingsRemaining);
                    string[] readings = new string[returnedCount];
                    for (int index = 0; index < returnedCount; index++)
                    {
                        readings[index] = GenerateReading(state);
                    }

                    state.HantekBufferedReadingsRemaining -= returnedCount;
                    if (state.HantekBufferedReadingsRemaining == 0)
                    {
                        state.HantekBufferedAcquisitionActive = false;
                    }

                    return string.Join(',', readings);
                }
            }

            if (normalized is "READ?" or "FETC?")
            {
                if (state.Kind == InstrumentKind.HantekHdm3065)
                {
                    int readingCount = Math.Max(state.HantekBufferedReadingsRemaining, 1);
                    string[] readings = new string[readingCount];
                    for (int index = 0; index < readingCount; index++)
                    {
                        readings[index] = GenerateReading(state);
                    }

                    state.HantekBufferedReadingsRemaining = 0;
                    state.HantekBufferedAcquisitionActive = false;
                    return string.Join(',', readings);
                }

                return GenerateReading(state);
            }

            if (state.Kind == InstrumentKind.YokogawaTy720 && normalized == "RR,1")
            {
                return GenerateTy720RealtimeResponse(state);
            }

            return string.Empty;
        }

        private static void ExecuteWrite(SimulatedInstrumentState state, string command)
        {
            string trimmed = command.Trim();
            string upper = trimmed.ToUpperInvariant();

            if (state.Kind == InstrumentKind.HantekHdm3065)
            {
                if (upper.StartsWith("SENS:FUNC"))
                {
                    int firstQuote = trimmed.IndexOf('"');
                    int lastQuote = trimmed.LastIndexOf('"');
                    if (firstQuote >= 0 && lastQuote > firstQuote)
                    {
                        state.MeasurementFunction = trimmed.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
                    }
                }
                else if (upper.Contains(":NPLC "))
                {
                    string token = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "1";
                    if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                    {
                        state.HantekNplc = value;
                    }
                }
                else if (upper.Contains(":RANG:AUTO "))
                {
                    string token = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "OFF";
                    state.HantekAutoRangeEnabled = token.Equals("ON", StringComparison.OrdinalIgnoreCase) || token == "1";
                    if (state.HantekAutoRangeEnabled)
                    {
                        state.Range = "AUTO";
                    }
                }
                else if (upper.Contains(":TERM "))
                {
                    string token = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "3";
                    if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int terminal))
                    {
                        state.HantekCurrentTerminal = terminal;
                    }
                }
                else if (upper.Contains(":RANG "))
                {
                    int rangeValueIndex = upper.IndexOf(":RANG ", StringComparison.Ordinal) + ":RANG ".Length;
                    state.Range = trimmed[rangeValueIndex..].Trim();
                    state.HantekAutoRangeEnabled = false;
                }
                else if (upper.StartsWith("SAMP:COUN ", StringComparison.Ordinal))
                {
                    string token = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "1";
                    state.HantekBufferedReadingsRemaining = int.TryParse(token, out int sampleCount)
                        ? Math.Max(sampleCount, 1)
                        : 1;
                }
                else if (upper == "INIT")
                {
                    state.HantekBufferedAcquisitionActive = state.HantekBufferedReadingsRemaining > 0;
                }
                else if (upper == "ABOR")
                {
                    state.HantekBufferedAcquisitionActive = false;
                }

                return;
            }

            if (state.Kind == InstrumentKind.YokogawaTy720)
            {
                state.LastTy720Command = upper;

                if (upper.StartsWith("SIM:FUNC ", StringComparison.Ordinal))
                {
                    state.MeasurementFunction = upper.Substring("SIM:FUNC ".Length).Trim();
                    return;
                }

                if (upper == "RR,0")
                {
                    state.Ty720ConsecutiveAcquisitionActive = false;
                    return;
                }

                if (upper == "RR,2")
                {
                    state.Ty720ConsecutiveAcquisitionActive = true;
                    return;
                }

                return;
            }

            if (state.Kind == InstrumentKind.Hp3478A)
            {
                state.LastHpCommand = upper;

                if (upper.Contains("F1")) state.MeasurementFunction = "VDC";
                else if (upper.Contains("F2")) state.MeasurementFunction = "VAC";
                else if (upper.Contains("F3")) state.MeasurementFunction = "OHM2W";
                else if (upper.Contains("F4")) state.MeasurementFunction = "OHM4W";
                else if (upper.Contains("F5")) state.MeasurementFunction = "IDC";
                else if (upper.Contains("F6")) state.MeasurementFunction = "IAC";
            }
        }

        private static string GenerateReading(SimulatedInstrumentState state)
        {
            lock (state.SyncRoot)
            {
                state.SampleIndex++;
                double t = state.SampleIndex / 12d;
                double value = state.Kind == InstrumentKind.HantekHdm3065
                    ? GenerateHantekValue(state, t)
                    : state.Kind == InstrumentKind.YokogawaTy720
                        ? GenerateTy720Value(state, t)
                    : GenerateHpValue(state, t);

                state.LastValue = value;
                return value.ToString("0.000000", CultureInfo.InvariantCulture);
            }
        }

        private static string GenerateTy720RealtimeResponse(SimulatedInstrumentState state)
        {
            lock (state.SyncRoot)
            {
                state.SampleIndex++;
                double t = state.SampleIndex / 10d;
                double value = GenerateTy720Value(state, t);
                state.LastValue = value;
                return state.MeasurementFunction switch
                {
                    "VDC" => BuildTy720RealtimeResponse("N", value, "VDCF"),
                    "MVDC" => BuildTy720RealtimeResponse("N", value * 1_000d, "mVDCF"),
                    "VAC" => BuildTy720RealtimeResponse("B", value, "VAC9"),
                    "MVAC" => BuildTy720RealtimeResponse("N", value * 1_000d, "mVAC9"),
                    "VDCAC" => BuildTy720RealtimeResponse("N", value, "VDCACF"),
                    "DCA" => BuildTy720RealtimeResponse("N", value, "ADCF"),
                    "UDCA" => BuildTy720RealtimeResponse("N", value * 1_000_000d, "uADCF"),
                    "MDCA" => BuildTy720RealtimeResponse("N", value * 1_000d, "mADCF"),
                    "ACA" => BuildTy720RealtimeResponse("B", value, "AAC9"),
                    "UACA" => BuildTy720RealtimeResponse("N", value * 1_000_000d, "uAAC9"),
                    "MACA" => BuildTy720RealtimeResponse("N", value * 1_000d, "mAAC9"),
                    "ADCAC" => BuildTy720RealtimeResponse("N", value, "ADCACF"),
                    "OHM" => BuildTy720RealtimeResponse("N", value / 1_000_000d, "MOHM6"),
                    "LPR" => BuildTy720RealtimeResponse("N", value / 1_000d, "kOHM6"),
                    "FRQ" => BuildTy720RealtimeResponse("N", value, "Hz"),
                    "CAP" => BuildTy720RealtimeResponse("O", value * 1_000_000_000d, "nF 8"),
                    "DUT" => BuildTy720RealtimeResponse("N", value, "%"),
                    "CONT" => BuildTy720RealtimeResponse("N", value, "OHM"),
                    "DIODE" => BuildTy720RealtimeResponse("N", value, "V D"),
                    "TEMP" => BuildTy720RealtimeResponse("N", value, "C D"),
                    "DB" => BuildTy720RealtimeResponse("N", value, "dB"),
                    _ => BuildTy720RealtimeResponse("N", value, "VDCF")
                };
            }
        }

        private static string BuildTy720RealtimeResponse(string status, double value, string suffix)
        {
            string sign = value < 0 ? "-" : "+";
            string digits = Math.Abs(value).ToString("000.0000", CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.');
            return $"RR,{status},{sign}{digits}{suffix}";
        }

        private static double GenerateHantekValue(SimulatedInstrumentState state, double t)
        {
            return state.MeasurementFunction switch
            {
                "VOLT:AC" => 127.0 + (Math.Sin(t) * 0.45),
                "CURR:DC" => 0.125 + (Math.Sin(t * 0.8) * 0.01),
                "CURR:AC" => 0.087 + (Math.Sin(t) * 0.015),
                "RES" => 998.0 + (Math.Sin(t * 0.35) * 3.5),
                "FRES" => 1000.0 + (Math.Sin(t * 0.35) * 1.2),
                "FREQ" => 60.0 + (Math.Sin(t * 0.2) * 0.03),
                "CAP" => 0.0000012 + (Math.Sin(t * 0.25) * 0.00000005),
                "TEMP" => 25.0 + (Math.Sin(t * 0.1) * 0.6),
                _ => 4.15 - (t * 0.0025) + (Math.Sin(t) * 0.01)
            };
        }

        private static double ResolveSimulatedAutoRange(string function, double absoluteValue)
        {
            double[] ranges = function switch
            {
                "CURR:DC" or "CURR:AC" => [1e-4, 1e-3, 1e-2, 1e-1, 1d, 3d],
                "VOLT:DC" => [1e-1, 1d, 10d, 100d, 1000d],
                "VOLT:AC" => [1e-1, 1d, 10d, 100d, 750d],
                "RES" or "FRES" => [100d, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8],
                "CAP" => [1e-9, 1e-8, 1e-7, 1e-6, 1e-5, 1e-4],
                _ => [1d]
            };

            return ranges.FirstOrDefault(range => absoluteValue <= range * 1.2d, ranges[^1]);
        }

        private static double ParseSimulatedFixedRange(string? range)
        {
            return double.TryParse(range, NumberStyles.Float, CultureInfo.InvariantCulture, out double numericRange)
                ? numericRange
                : 1d;
        }

        private static double GenerateHpValue(SimulatedInstrumentState state, double t)
        {
            return state.MeasurementFunction switch
            {
                "VAC" => 126.8 + (Math.Sin(t) * 0.6),
                "IDC" => 0.118 + (Math.Sin(t * 0.75) * 0.009),
                "IAC" => 0.084 + (Math.Sin(t) * 0.014),
                "OHM2W" => 1004.0 + (Math.Sin(t * 0.2) * 4.2),
                "OHM4W" => 1001.0 + (Math.Sin(t * 0.2) * 1.5),
                _ => 4.10 - (t * 0.0022) + (Math.Sin(t * 0.9) * 0.012)
            };
        }

        private static double GenerateTy720Value(SimulatedInstrumentState state, double t)
        {
            return state.MeasurementFunction switch
            {
                "VAC" => 127.1 + (Math.Sin(t) * 0.4),
                "MVAC" => 0.082 + (Math.Sin(t) * 0.004),
                "VDCAC" => 12.1 + (Math.Sin(t * 0.4) * 0.08),
                "VDC" => 5.02 + (Math.Sin(t * 0.9) * 0.015),
                "MVDC" => 0.093 + (Math.Sin(t * 0.9) * 0.002),
                "DCA" => 0.084 + (Math.Sin(t * 0.8) * 0.006),
                "UDCA" => 0.000084 + (Math.Sin(t * 0.8) * 0.000006),
                "MDCA" => 0.084 + (Math.Sin(t * 0.8) * 0.006),
                "ACA" => 0.091 + (Math.Sin(t * 0.7) * 0.007),
                "UACA" => 0.000091 + (Math.Sin(t * 0.7) * 0.000007),
                "MACA" => 0.091 + (Math.Sin(t * 0.7) * 0.007),
                "ADCAC" => 0.102 + (Math.Sin(t * 0.55) * 0.006),
                "OHM" => 999.0 + (Math.Sin(t * 0.25) * 2.8),
                "LPR" => 1200.0 + (Math.Sin(t * 0.2) * 3.4),
                "CAP" => 0.0000011 + (Math.Sin(t * 0.22) * 0.00000004),
                "FRQ" => 60.0 + (Math.Sin(t * 0.15) * 0.02),
                "DUT" => 49.8 + (Math.Sin(t * 0.12) * 0.6),
                "CONT" => 8.2 + (Math.Sin(t * 0.18) * 0.3),
                "DIODE" => 0.612 + (Math.Sin(t * 0.16) * 0.01),
                "TEMP" => 25.0 + (Math.Sin(t * 0.1) * 0.5),
                "DB" => -3.2 + (Math.Sin(t * 0.14) * 0.4),
                _ => 5.02 + (Math.Sin(t * 0.9) * 0.015)
            };
        }

        private SimulatedInstrumentState GetState(InstrumentKind kind)
        {
            if (_states.TryGetValue(kind, out SimulatedInstrumentState? state) && state.IsConnected)
            {
                return state;
            }

            throw new InvalidOperationException($"O instrumento '{kind}' não está conectado.");
        }

        private sealed class SimulatedInstrumentState
        {
            public SimulatedInstrumentState(InstrumentKind kind)
            {
                Kind = kind;
                Reset();
            }

            public InstrumentKind Kind { get; }

            public object SyncRoot { get; } = new();

            public bool IsConnected { get; set; }

            public string ResourceName { get; set; } = string.Empty;

            public string MeasurementFunction { get; set; } = "VOLT:DC";

            public double HantekNplc { get; set; } = 10d;

            public bool HantekAutoRangeEnabled { get; set; } = true;

            public int HantekCurrentTerminal { get; set; } = 3;

            public bool HantekBufferedAcquisitionActive { get; set; }

            public int HantekBufferedReadingsRemaining { get; set; }

            public string Range { get; set; } = "AUTO";

            public string LastHpCommand { get; set; } = string.Empty;

            public string LastTy720Command { get; set; } = string.Empty;

            public bool Ty720ConsecutiveAcquisitionActive { get; set; }

            public int SampleIndex { get; set; }

            public double LastValue { get; set; }

            public void Reset()
            {
                MeasurementFunction = Kind == InstrumentKind.Hp3478A ? "VDC" : "VOLT:DC";
                if (Kind == InstrumentKind.YokogawaTy720)
                {
                    MeasurementFunction = "VDC";
                }
                HantekNplc = 10d;
                HantekAutoRangeEnabled = true;
                HantekCurrentTerminal = 3;
                HantekBufferedAcquisitionActive = false;
                HantekBufferedReadingsRemaining = 0;
                Range = "AUTO";
                LastHpCommand = string.Empty;
                LastTy720Command = string.Empty;
                Ty720ConsecutiveAcquisitionActive = false;
                SampleIndex = 0;
                LastValue = 0d;
            }
        }
    }
}
