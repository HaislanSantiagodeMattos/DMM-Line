using System.Globalization;
using System.Text.RegularExpressions;
using DMM_Line.ViewModels.Formatting;

namespace DMM_Line.ViewModels.Instruments
{
    public static partial class Ty720Functions
    {
        private const string MicroSymbol = "\u03BC";

        public const string ConsecutiveAcquisitionMode = "RR,2";

        public static IReadOnlyList<string> MeasurementTypeOptions { get; } =
        [
            "\u2393 V DC",
            "\u2393 mV DC",
            "\u223F V AC",
            "\u223F mV AC",
            "\u2393\u223F V DC+AC",
            "\u2393 A DC",
            "\u2393 \u03BCA DC",
            "\u2393 mA DC",
            "\u223F A AC",
            "\u223F \u03BCA AC",
            "\u223F mA AC",
            "\u2393\u223F A DC+AC",
            "\u03A9 Resistance",
            "\u03A9 Low Power Resistance",
            "\u0192 Frequency",
            "\u2225 Capacitance",
            "% Duty Cycle",
            "\u2022))) Continuity",
            "\u25B6| Diode Test",
            "\u00B0C Temperature",
            "dB Decibel"
        ];

        public static IReadOnlyList<string> SampleRateOptions { get; } =
        [
            "5 Sa/s",
            "2 Sa/s",
            "1 Sa/s",
            "0.5 Sa/s"
        ];

        public static IReadOnlyList<string> GetSampleRateOptions(string? measurementType)
        {
            string normalized = measurementType?.Trim() ?? string.Empty;

            if (IsCapacitanceMeasurement(normalized))
            {
                // The slowest (50 mF) range is specified at up to 0.03 measurement/s.
                return ["0.03 Sa/s"];
            }

            if (IsText(normalized, "Frequency"))
            {
                return ["1 Sa/s", "0.5 Sa/s"];
            }

            if (IsText(normalized, "Resistance") || IsText(normalized, "Ω"))
            {
                return ["4 Sa/s", "2 Sa/s", "1 Sa/s", "0.5 Sa/s"];
            }

            return SampleRateOptions;
        }

        public static string? GetMaximumSampleRate(string? measurementType)
        {
            return GetSampleRateOptions(measurementType).FirstOrDefault();
        }

        public static bool IsCapacitanceMeasurement(string? measurementType)
        {
            return IsText(measurementType, "Capacitance");
        }

        public static string DefaultConnectionMode => "RR";
        public static string DefaultResourceName => "COM3";
        public static string InterfaceName => "USB (Virtual COM)";
        public static string CommunicationSummary =>
            "9600 bps | 8 data bits | No parity | 2 stop bits | No handshake | CRLF";

        public static string GetUnitForMeasurementType(string? measurementType)
        {
            string normalized = measurementType?.Trim() ?? string.Empty;

            return normalized switch
            {
                var text when IsText(text, "mV") => "mV",
                var text when IsText(text, $"{MicroSymbol}A") => $"{MicroSymbol}A",
                var text when IsText(text, "mA") => "mA",
                var text when IsText(text, "V ") => "V",
                var text when IsText(text, "A ") => "A",
                var text when IsText(text, "Resistance") || IsText(text, "\u03A9") => "\u03A9",
                var text when IsText(text, "Frequency") => "Hz",
                var text when IsText(text, "Capacitance") => "F",
                var text when IsText(text, "Duty") => "%",
                var text when IsText(text, "Continuity") => "\u03A9",
                var text when IsText(text, "Diode") => "V",
                var text when IsText(text, "Temperature") => "\u00B0C",
                var text when IsText(text, "Decibel") => "dB",
                _ => string.Empty
            };
        }

        public static string DescribeOperatingMode(bool isPtBr)
        {
            return isPtBr
                ? "A funcao e a faixa sao definidas no painel frontal do TY720."
                : "The function and range are defined on the TY720 front panel.";
        }

        public static string GetSimulationFunctionCode(string? measurementType)
        {
            string normalized = measurementType?.Trim() ?? string.Empty;

            return normalized switch
            {
                var text when IsText(text, "mV DC") => "MVDC",
                var text when IsText(text, "V DC+AC") => "VDCAC",
                var text when IsText(text, "V DC") => "VDC",
                var text when IsText(text, "mV AC") => "MVAC",
                var text when IsText(text, "V AC") => "VAC",
                var text when IsText(text, $"{MicroSymbol}A DC") => "UDCA",
                var text when IsText(text, "mA DC") => "MDCA",
                var text when IsText(text, "A DC+AC") => "ADCAC",
                var text when IsText(text, "A DC") => "DCA",
                var text when IsText(text, $"{MicroSymbol}A AC") => "UACA",
                var text when IsText(text, "mA AC") => "MACA",
                var text when IsText(text, "A AC") => "ACA",
                var text when IsText(text, "Low Power Resistance") => "LPR",
                var text when IsText(text, "Resistance") => "OHM",
                var text when IsText(text, "Frequency") => "FRQ",
                var text when IsText(text, "Capacitance") => "CAP",
                var text when IsText(text, "Duty") => "DUT",
                var text when IsText(text, "Continuity") => "CONT",
                var text when IsText(text, "Diode") => "DIODE",
                var text when IsText(text, "Temperature") => "TEMP",
                var text when IsText(text, "Decibel") => "DB",
                _ => "VDC"
            };
        }

        public static bool TryParseRealtimeResponse(
            string rawResponse,
            out double numericValue,
            out string displayUnit,
            out string measurementCode,
            out string statusCode)
        {
            if (!TryParseRealtimeReading(rawResponse, out Ty720RealtimeReading reading))
            {
                numericValue = 0d;
                displayUnit = string.Empty;
                measurementCode = string.Empty;
                statusCode = string.Empty;
                return false;
            }

            numericValue = reading.NumericValue;
            displayUnit = reading.BaseUnit;
            measurementCode = reading.MeasurementCode;
            statusCode = reading.StatusCode;
            return true;
        }

        public static bool TryParseRealtimeReading(string rawResponse, out Ty720RealtimeReading reading)
        {
            reading = default;

            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                return false;
            }

            Match match = Ty720RealtimeRegex().Match(rawResponse.Trim());
            if (!match.Success)
            {
                return false;
            }

            string suffix = match.Groups["suffix"].Value.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
            if (!TryParseSuffix(suffix, out string engineeringPrefix, out string unitToken, out string functionToken))
            {
                return false;
            }

            string sign = match.Groups["sign"].Value;
            string rawValueToken = $"{sign}{match.Groups["value"].Value}";
            if (!double.TryParse(rawValueToken, NumberStyles.Float, CultureInfo.InvariantCulture, out double rawDisplayValue))
            {
                return false;
            }

            double multiplier = engineeringPrefix switch
            {
                "N" => 1e-9,
                "U" or "\u00B5" or "\u039C" or "\u03BC" => 1e-6,
                "M" when unitToken != "OHM" => 1e-3,
                "K" => 1e3,
                "M" => 1e6,
                _ => 1d
            };

            string baseUnit = NormalizeBaseUnit(unitToken);
            string rawDisplayUnit = NormalizeDisplayUnit(engineeringPrefix, unitToken);
            string measurementCode = NormalizeMeasurementCode(functionToken, unitToken);
            string statusCode = match.Groups["status"].Value.ToUpperInvariant();

            reading = new Ty720RealtimeReading(
                rawResponse.Trim(),
                rawDisplayValue * multiplier,
                rawDisplayValue,
                baseUnit,
                rawDisplayUnit,
                measurementCode,
                statusCode);
            return true;
        }

        public static string FormatDisplayValue(
            Ty720RealtimeReading reading,
            string? configuredMeasurementType,
            out string displayUnit)
        {
            double value = GetDisplayValue(reading, configuredMeasurementType, out displayUnit);
            return string.Equals(reading.StatusCode, "O", StringComparison.OrdinalIgnoreCase)
                ? "OL"
                : MeasurementPresentation.FormatDisplayNumber(value);
        }

        public static double GetDisplayValue(
            Ty720RealtimeReading reading,
            string? configuredMeasurementType,
            out string displayUnit)
        {
            (double value, string unit) = ResolveDisplayQuantity(reading, configuredMeasurementType);
            displayUnit = unit;
            return value;
        }

        public static string GetMeasurementLabel(string? configuredMeasurementType, Ty720RealtimeReading reading)
        {
            string measurementCode = reading.MeasurementCode;

            if (!string.IsNullOrWhiteSpace(configuredMeasurementType) &&
                ShouldPreserveConfiguredMeasurementType(configuredMeasurementType, reading))
            {
                string configured = configuredMeasurementType.Trim();
                return configured;
            }

            return measurementCode switch
            {
                "DC" when reading.BaseUnit == "A" => "\u2393 A DC",
                "DC" => "\u2393 V DC",
                "AC" when reading.BaseUnit == "A" => "\u223F A AC",
                "AC" => "\u223F V AC",
                "DCAC" when reading.BaseUnit == "A" => "\u2393\u223F A DC+AC",
                "DCAC" => "\u2393\u223F V DC+AC",
                "OHM" => "\u03A9 Resistance",
                "LPR" => "\u03A9 Low Power Resistance",
                "FRQ" => "\u0192 Frequency",
                "CAP" => "\u2225 Capacitance",
                "DUT" => "% Duty Cycle",
                "CONT" => "\u2022))) Continuity",
                "DIODE" => "\u25B6| Diode Test",
                "TEMP" => "\u00B0C Temperature",
                "DB" => "dB Decibel",
                _ => configuredMeasurementType ?? string.Empty
            };
        }

        public static string BuildStatusMessage(string statusCode, bool isPtBr)
        {
            return statusCode switch
            {
                "N" => isPtBr ? "Leitura recebida do TY720." : "Reading received from the TY720.",
                "O" => isPtBr ? "TY720 em sobrecarga (OL)." : "TY720 is over range (OL).",
                "B" => isPtBr ? "Leitura recebida do TY720. Verifique a bateria do instrumento." : "Reading received from the TY720. Check the instrument battery.",
                _ => isPtBr ? "Leitura recebida do TY720." : "Reading received from the TY720."
            };
        }

        private static (double Value, string Unit) ResolveDisplayQuantity(
            Ty720RealtimeReading reading,
            string? configuredMeasurementType)
        {
            string preferredUnit = GetUnitForMeasurementType(configuredMeasurementType);
            if (!string.IsNullOrWhiteSpace(preferredUnit))
            {
                return preferredUnit switch
                {
                    "mV" when IsElectricalMeasurement(configuredMeasurementType, "V") => (reading.NumericValue * 1e3, "mV"),
                    $"{MicroSymbol}A" when IsElectricalMeasurement(configuredMeasurementType, "A") => (reading.NumericValue * 1e6, $"{MicroSymbol}A"),
                    "mA" when IsElectricalMeasurement(configuredMeasurementType, "A") => (reading.NumericValue * 1e3, "mA"),
                    "V" when IsElectricalMeasurement(configuredMeasurementType, "V") => (reading.NumericValue, "V"),
                    "A" when IsElectricalMeasurement(configuredMeasurementType, "A") => (reading.NumericValue, "A"),
                    _ => (reading.RawDisplayValue, reading.RawDisplayUnit)
                };
            }

            return (reading.RawDisplayValue, reading.RawDisplayUnit);
        }

        private static bool TryParseSuffix(string suffix, out string engineeringPrefix, out string unitToken, out string functionToken)
        {
            engineeringPrefix = string.Empty;
            unitToken = string.Empty;
            functionToken = string.Empty;

            string normalized = suffix.Trim().ToUpperInvariant();
            while (normalized.Length > 0 && char.IsDigit(normalized[^1]))
            {
                normalized = normalized[..^1];
            }

            string[] unitCandidates = ["OHM", "HZ", "DB", "%", "V", "A", "F", "C"];
            string[] prefixCandidates = ["N", "U", "µ", "Μ", "M", "K"];

            foreach (string unitCandidate in unitCandidates)
            {
                int unitIndex = normalized.IndexOf(unitCandidate, StringComparison.Ordinal);
                if (unitIndex < 0)
                {
                    continue;
                }

                string candidatePrefix = normalized.Substring(0, unitIndex);
                if (candidatePrefix.Length > 1 || (candidatePrefix.Length == 1 && !prefixCandidates.Contains(candidatePrefix, StringComparer.Ordinal)))
                {
                    continue;
                }

                engineeringPrefix = candidatePrefix;
                unitToken = unitCandidate;
                functionToken = normalized.Substring(unitIndex + unitCandidate.Length);
                return true;
            }

            return false;
        }

        private static string NormalizeMeasurementCode(string functionToken, string unitToken)
        {
            string compact = functionToken.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();
            string normalizedUnit = unitToken.ToUpperInvariant();

            if (normalizedUnit == "C")
            {
                return "TEMP";
            }

            if (compact.StartsWith("DCAC", StringComparison.Ordinal))
            {
                return "DCAC";
            }

            if (compact.StartsWith("DCF", StringComparison.Ordinal) || compact == "DC")
            {
                return "DC";
            }

            if (compact.StartsWith("ACF", StringComparison.Ordinal) || compact == "AC")
            {
                return "AC";
            }

            return normalizedUnit switch
            {
                "OHM" => "OHM",
                "F" => "CAP",
                "HZ" => "FRQ",
                "%" => "DUT",
                "DB" => "DB",
                _ => compact
            };
        }

        private static string NormalizeBaseUnit(string unitToken)
        {
            return unitToken.ToUpperInvariant() switch
            {
                "OHM" => "\u03A9",
                "C" => "\u00B0C",
                "HZ" => "Hz",
                _ => unitToken
            };
        }

        private static string NormalizeDisplayUnit(string engineeringPrefix, string unitToken)
        {
            string baseUnit = NormalizeBaseUnit(unitToken);
            return engineeringPrefix.ToUpperInvariant() switch
            {
                "N" => $"n{baseUnit}",
                "U" or "\u00B5" or "\u039C" or "\u03BC" => $"{MicroSymbol}{baseUnit}",
                "M" when unitToken != "OHM" => $"m{baseUnit}",
                "K" => $"k{baseUnit}",
                "M" => $"M{baseUnit}",
                _ => baseUnit
            };
        }

        private static bool IsText(string? source, string fragment)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.Contains(fragment, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ShouldPreserveConfiguredMeasurementType(string configuredMeasurementType, Ty720RealtimeReading reading)
        {
            string configuredUnit = GetUnitForMeasurementType(configuredMeasurementType);
            string normalizedConfiguredBaseUnit = configuredUnit switch
            {
                "mV" => "V",
                $"{MicroSymbol}A" or "mA" => "A",
                _ => configuredUnit
            };

            return reading.MeasurementCode switch
            {
                "DC" => (normalizedConfiguredBaseUnit == "V" || normalizedConfiguredBaseUnit == "A") && configuredMeasurementType.Contains("DC", StringComparison.OrdinalIgnoreCase),
                "AC" => (normalizedConfiguredBaseUnit == "V" || normalizedConfiguredBaseUnit == "A") && configuredMeasurementType.Contains("AC", StringComparison.OrdinalIgnoreCase) && !configuredMeasurementType.Contains("DC+AC", StringComparison.OrdinalIgnoreCase),
                "DCAC" => (normalizedConfiguredBaseUnit == "V" || normalizedConfiguredBaseUnit == "A") && configuredMeasurementType.Contains("DC+AC", StringComparison.OrdinalIgnoreCase),
                "OHM" => configuredMeasurementType.Contains("Resistance", StringComparison.OrdinalIgnoreCase),
                "FRQ" => configuredMeasurementType.Contains("Frequency", StringComparison.OrdinalIgnoreCase),
                "CAP" => configuredMeasurementType.Contains("Capacitance", StringComparison.OrdinalIgnoreCase),
                "DUT" => configuredMeasurementType.Contains("Duty", StringComparison.OrdinalIgnoreCase),
                "CONT" => configuredMeasurementType.Contains("Continuity", StringComparison.OrdinalIgnoreCase),
                "DIODE" => configuredMeasurementType.Contains("Diode", StringComparison.OrdinalIgnoreCase),
                "TEMP" => configuredMeasurementType.Contains("Temperature", StringComparison.OrdinalIgnoreCase),
                "DB" => configuredMeasurementType.Contains("Decibel", StringComparison.OrdinalIgnoreCase),
                _ => false
            };
        }

        private static bool IsElectricalMeasurement(string? configuredMeasurementType, string baseUnit)
        {
            string configuredUnit = GetUnitForMeasurementType(configuredMeasurementType);
            return configuredUnit switch
            {
                "mV" when baseUnit == "V" => true,
                "V" when baseUnit == "V" => true,
                $"{MicroSymbol}A" when baseUnit == "A" => true,
                "mA" when baseUnit == "A" => true,
                "A" when baseUnit == "A" => true,
                _ => false
            };
        }

        [GeneratedRegex(
            @"^RR,\s*(?<status>[A-Z]),\s*(?<sign>[+-])(?<value>\d+(?:\.\d+)?)(?<suffix>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex Ty720RealtimeRegex();

        [GeneratedRegex(
            @"^(?<prefix>N|U|M|K|µ)?(?<unit>OHM|HZ|DB|%|V|A|F|C)(?<function>[A-Z]*)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex Ty720SuffixRegex();
    }

    public readonly record struct Ty720RealtimeReading(
        string RawResponse,
        double NumericValue,
        double RawDisplayValue,
        string BaseUnit,
        string RawDisplayUnit,
        string MeasurementCode,
        string StatusCode);
}
