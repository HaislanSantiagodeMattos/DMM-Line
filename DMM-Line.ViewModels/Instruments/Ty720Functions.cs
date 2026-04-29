using System.Globalization;
using System.Text.RegularExpressions;

namespace DMM_Line.ViewModels.Instruments
{
    public static partial class Ty720Functions
    {
        public static IReadOnlyList<string> MeasurementTypeOptions { get; } =
        [
            "\u2393 V DC",
            "\u223F V AC",
            "\u2393\u223F V DC+AC",
            "\u2393 A DC",
            "\u223F A AC",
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

        public static string DefaultConnectionMode => "RR";
        public static string DefaultResourceName => "COM3";
        public static string InterfaceName => "USB (Virtual COM)";
        public static string CommunicationSummary =>
            "9600 bps | 8 data bits | No parity | 2 stop bits | No handshake | CRLF";

        public static string GetUnitForMeasurementType(string? measurementType)
        {
            return measurementType switch
            {
                var text when IsText(text, "V ") => "V",
                var text when IsText(text, "A ") => "A",
                var text when IsText(text, "Resistance") || IsText(text, "\u03A9") => "\u03A9",
                var text when IsText(text, "Frequency") => "Hz",
                var text when IsText(text, "Capacitance") => "F",
                var text when IsText(text, "Duty") => "%",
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

        public static bool TryParseRealtimeResponse(
            string rawResponse,
            out double numericValue,
            out string displayUnit,
            out string measurementCode,
            out string statusCode)
        {
            numericValue = 0d;
            displayUnit = string.Empty;
            measurementCode = string.Empty;
            statusCode = string.Empty;

            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                return false;
            }

            Match match = Ty720RealtimeRegex().Match(rawResponse.Trim());
            if (!match.Success)
            {
                return false;
            }

            statusCode = match.Groups["status"].Value.ToUpperInvariant();
            measurementCode = match.Groups["function"].Value.ToUpperInvariant();

            string sign = match.Groups["sign"].Value;
            string valueToken = $"{sign}{match.Groups["value"].Value}";
            if (!double.TryParse(valueToken, NumberStyles.Float, CultureInfo.InvariantCulture, out double baseValue))
            {
                return false;
            }

            string engineeringPrefix = match.Groups["prefix"].Value;
            string unit = match.Groups["unit"].Value;
            double multiplier = engineeringPrefix switch
            {
                "n" or "N" => 1e-9,
                "u" or "U" => 1e-6,
                "m" => 1e-3,
                "k" or "K" => 1e3,
                "M" => 1e6,
                _ => 1d
            };

            numericValue = baseValue * multiplier;
            displayUnit = NormalizeDisplayUnit(unit);
            return true;
        }

        public static string GetMeasurementLabel(string? configuredMeasurementType, string measurementCode)
        {
            return measurementCode switch
            {
                "DC" when !string.IsNullOrWhiteSpace(configuredMeasurementType) &&
                           configuredMeasurementType.Contains("A", StringComparison.OrdinalIgnoreCase) => "\u2393 A DC",
                "AC" when !string.IsNullOrWhiteSpace(configuredMeasurementType) &&
                           configuredMeasurementType.Contains("A", StringComparison.OrdinalIgnoreCase) => "\u223F A AC",
                "DC" => "\u2393 V DC",
                "AC" => "\u223F V AC",
                "DCA" => "\u2393 A DC",
                "ACA" => "\u223F A AC",
                "OHM" => "\u03A9 Resistance",
                "LPR" => "\u03A9 Low Power Resistance",
                "FRQ" => "\u0192 Frequency",
                "CAP" => "\u2225 Capacitance",
                "DUT" => "% Duty Cycle",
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
                "B" => isPtBr ? "TY720 com indicacao de bateria baixa." : "TY720 reports low battery.",
                _ => isPtBr ? "Leitura recebida do TY720." : "Reading received from the TY720."
            };
        }

        private static string NormalizeDisplayUnit(string unit)
        {
            return unit.ToUpperInvariant() switch
            {
                "OHM" => "\u03A9",
                "C" => "\u00B0C",
                _ => unit
            };
        }

        private static bool IsText(string? source, string fragment)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.Contains(fragment, StringComparison.OrdinalIgnoreCase);
        }

        [GeneratedRegex(
            @"^RR,\s*(?<status>[NOB]),\s*(?<sign>[+-])(?<value>\d+(?:\.\d+)?)(?<prefix>n|u|m|k|M)?(?<unit>V|A|OHM|Hz|F|C|%|dB)(?<function>[A-Za-z]{2,4}).?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex Ty720RealtimeRegex();
    }
}
