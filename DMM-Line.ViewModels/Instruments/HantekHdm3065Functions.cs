using System.Globalization;

namespace DMM_Line.ViewModels.Instruments
{
    internal static class HantekHdm3065Functions
    {
        public const string AutoRange = "Auto";

        public static IReadOnlyList<string> NplcOptions { get; } =
        [
            "0.02 PLC",
            "0.2 PLC",
            "1 PLC",
            "10 PLC",
            "100 PLC"
        ];

        public static IReadOnlyList<string> MeasurementTypeOptions { get; } =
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
        ];

        public static string[] GetSampleRateOptions(string? nplc)
        {
            return nplc switch
            {
                "0.02 PLC" => ["50 Sa/s", "10 Sa/s", "5 Sa/s", "2 Sa/s", "1 Sa/s"],
                "0.2 PLC" => ["10 Sa/s", "5 Sa/s", "2 Sa/s", "1 Sa/s"],
                "1 PLC" => ["5 Sa/s", "2 Sa/s", "1 Sa/s"],
                "10 PLC" => ["2 Sa/s", "1 Sa/s"],
                "100 PLC" => ["1 Sa/s"],
                _ => []
            };
        }

        public static string? GetMaximumSampleRate(string? nplc)
        {
            return GetSampleRateOptions(nplc).FirstOrDefault();
        }

        public static string[] GetRangeOptions(string? measurementType)
        {
            return measurementType switch
            {
                var text when IsText(text, "V DC") => [AutoRange, "100 mV", "1 V", "10 V", "100 V", "1000 V"],
                var text when IsText(text, "V AC") => [AutoRange, "100 mV", "1 V", "10 V", "100 V", "750 V"],
                var text when IsText(text, "A DC") || IsText(text, "A AC") => [AutoRange, "100 μA", "1 mA", "10 mA", "100 mA", "1 A", "3 A", "10 A"],
                var text when IsText(text, "2W Resistance") || IsText(text, "4W Resistance") => [AutoRange, "100 Ω", "1 kΩ", "10 kΩ", "100 kΩ", "1 MΩ", "10 MΩ", "100 MΩ"],
                var text when IsText(text, "Frequency") => [AutoRange, "100 mV", "1 V", "10 V", "100 V", "750 V"],
                var text when IsText(text, "Capacitance") => [AutoRange, "1 nF", "10 nF", "100 nF", "1 μF", "10 μF", "100 μF"],
                var text when IsText(text, "Continuity") => [],
                var text when IsText(text, "Diode Test") => [],
                var text when IsText(text, "Temperature") => [],
                _ => []
            };
        }

        public static string MapFunction(string measurementType)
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

        public static string BuildConfigureCommand(string function)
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

        public static string BuildFunctionSelectCommand(string function)
        {
            return $"SENS:FUNC \"{function}\"";
        }

        public static bool IsReportedFunctionMatch(string expectedFunction, string? reportedFunction)
        {
            if (string.IsNullOrWhiteSpace(expectedFunction) || string.IsNullOrWhiteSpace(reportedFunction))
            {
                return false;
            }

            string normalizedExpected = NormalizeFunctionToken(expectedFunction);
            string normalizedReported = NormalizeFunctionToken(reportedFunction);
            return string.Equals(normalizedExpected, normalizedReported, StringComparison.OrdinalIgnoreCase);
        }

        public static bool SupportsNplc(string function)
        {
            return function is "VOLT:DC" or "CURR:DC" or "RES" or "FRES" or "TEMP";
        }

        public static string GetRangeQueryCommand(string function)
        {
            return function switch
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
        }

        public static string BuildRangeCommand(string function, string rangeLiteral)
        {
            return function switch
            {
                "VOLT:DC" => $"SENS:VOLT:DC:RANG {rangeLiteral}",
                "VOLT:AC" => $"SENS:VOLT:AC:RANG {rangeLiteral}",
                "CURR:DC" => $"SENS:CURR:DC:RANG {rangeLiteral}",
                "CURR:AC" => $"SENS:CURR:AC:RANG {rangeLiteral}",
                "RES" => $"SENS:RES:RANG {rangeLiteral}",
                "FRES" => $"SENS:FRES:RANG {rangeLiteral}",
                "CAP" => $"SENS:CAP:RANG {rangeLiteral}",
                "FREQ" => $"SENS:FREQ:VOLT:RANG {rangeLiteral}",
                _ => string.Empty
            };
        }

        public static bool IsAutoRange(string? range)
        {
            return string.Equals(range?.Trim(), AutoRange, StringComparison.OrdinalIgnoreCase);
        }

        public static string BuildAutoRangeCommand(string function)
        {
            return function switch
            {
                "VOLT:DC" => "SENS:VOLT:DC:RANG:AUTO ON",
                "VOLT:AC" => "SENS:VOLT:AC:RANG:AUTO ON",
                "CURR:DC" => "SENS:CURR:DC:RANG:AUTO ON",
                "CURR:AC" => "SENS:CURR:AC:RANG:AUTO ON",
                "RES" => "SENS:RES:RANG:AUTO ON",
                "FRES" => "SENS:FRES:RANG:AUTO ON",
                "CAP" => "SENS:CAP:RANG:AUTO ON",
                "FREQ" => "SENS:FREQ:VOLT:RANG:AUTO ON",
                _ => string.Empty
            };
        }

        public static string GetAutoRangeQueryCommand(string function)
        {
            return function switch
            {
                "VOLT:DC" => "SENS:VOLT:DC:RANG:AUTO?",
                "VOLT:AC" => "SENS:VOLT:AC:RANG:AUTO?",
                "CURR:DC" => "SENS:CURR:DC:RANG:AUTO?",
                "CURR:AC" => "SENS:CURR:AC:RANG:AUTO?",
                "RES" => "SENS:RES:RANG:AUTO?",
                "FRES" => "SENS:FRES:RANG:AUTO?",
                "CAP" => "SENS:CAP:RANG:AUTO?",
                "FREQ" => "SENS:FREQ:VOLT:RANG:AUTO?",
                _ => string.Empty
            };
        }

        public static bool TryParseAutoRangeState(string? response, out bool enabled)
        {
            enabled = false;
            string normalized = response?.Trim().Trim('"') ?? string.Empty;

            if (string.Equals(normalized, "ON", StringComparison.OrdinalIgnoreCase))
            {
                enabled = true;
                return true;
            }

            if (string.Equals(normalized, "OFF", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double numericState))
            {
                return false;
            }

            enabled = Math.Abs(numericState) > double.Epsilon;
            return true;
        }

        public static bool UsesDedicatedCurrentTerminal(string function, string? range)
        {
            return IsCurrentFunction(function) &&
                   string.Equals(range, "10 A", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsCurrentFunction(string function)
        {
            return function is "CURR:DC" or "CURR:AC";
        }

        public static string BuildCurrentTerminalCommand(string function, int terminal)
        {
            return $"SENS:{function}:TERM {terminal}";
        }

        public static string GetCurrentTerminalQueryCommand(string function)
        {
            return $"SENS:{function}:TERM?";
        }

        public static bool TryConvertRangeToScpiValue(string range, out string numericRange)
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

        public static bool TryConvertRangeToScpiLiteral(string range, out string rangeLiteral)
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

        public static string? TryFormatConfirmedRange(string function, double confirmedRange)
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
                if (!TryConvertRangeToScpiValue(candidate, out string scpiValue) ||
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

        private static bool IsText(string? source, string fragment)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.Contains(fragment, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeFunctionToken(string function)
        {
            string normalized = function
                .Trim()
                .Trim('"')
                .Replace("[:DC]", ":DC", StringComparison.OrdinalIgnoreCase)
                .Replace("VOLTAGE", "VOLT", StringComparison.OrdinalIgnoreCase)
                .Replace("CURRENT", "CURR", StringComparison.OrdinalIgnoreCase)
                .Replace("RESISTANCE", "RES", StringComparison.OrdinalIgnoreCase)
                .Replace("FRESISTANCE", "FRES", StringComparison.OrdinalIgnoreCase)
                .Replace("FREQUENCY", "FREQ", StringComparison.OrdinalIgnoreCase)
                .Replace("CAPACITANCE", "CAP", StringComparison.OrdinalIgnoreCase)
                .Replace("CONTINUITY", "CONT", StringComparison.OrdinalIgnoreCase)
                .Replace("DIODE", "DIOD", StringComparison.OrdinalIgnoreCase)
                .Replace("TEMPERATURE", "TEMP", StringComparison.OrdinalIgnoreCase)
                .Replace(" ", string.Empty, StringComparison.Ordinal);

            return normalized.ToUpperInvariant() switch
            {
                "VOLT" => "VOLT:DC",
                "CURR" => "CURR:DC",
                _ => normalized
            };
        }
    }
}
