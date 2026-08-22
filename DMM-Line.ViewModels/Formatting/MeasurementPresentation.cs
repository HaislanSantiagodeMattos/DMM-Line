using System.Globalization;

namespace DMM_Line.ViewModels.Formatting
{
    public static class MeasurementPresentation
    {
        public const string DcSymbol = "\u2393";
        public const string AcSymbol = "\u223F";
        public const string OhmSymbol = "\u03A9";
        public const string GreekMu = "\u03BC";

        private const string FrequencySymbol = "\u0192";
        private const string CapacitanceSymbol = "\u2225";
        private const string ContinuitySymbol = "\u2022";
        private const string DiodeSymbol = "\u25B6";
        private const string DegreeSymbol = "\u00B0";

        public static string GetDisplayMode(string? measurementType)
        {
            string normalized = NormalizeMeasurementType(measurementType);

            if (normalized.Contains("4W Resistance", StringComparison.OrdinalIgnoreCase)) return $"{OhmSymbol} 4W";
            if (normalized.Contains("2W Resistance", StringComparison.OrdinalIgnoreCase)) return $"{OhmSymbol} 2W";
            if (normalized.Contains("Low Power Resistance", StringComparison.OrdinalIgnoreCase)) return $"{OhmSymbol} LP";
            if (normalized.Contains("Resistance", StringComparison.OrdinalIgnoreCase)) return OhmSymbol;
            if (normalized.Contains("Frequency", StringComparison.OrdinalIgnoreCase)) return FrequencySymbol;
            if (normalized.Contains("Capacitance", StringComparison.OrdinalIgnoreCase)) return CapacitanceSymbol;
            if (normalized.Contains("Duty", StringComparison.OrdinalIgnoreCase)) return "%";
            if (normalized.Contains("Continuity", StringComparison.OrdinalIgnoreCase)) return $"{ContinuitySymbol})))";
            if (normalized.Contains("Diode", StringComparison.OrdinalIgnoreCase)) return $"{DiodeSymbol}|";
            if (normalized.Contains("Temperature", StringComparison.OrdinalIgnoreCase)) return $"{DegreeSymbol}C";
            if (normalized.Contains("Decibel", StringComparison.OrdinalIgnoreCase)) return "dB";

            return normalized;
        }

        public static string FormatDisplayNumber(double value)
        {
            // SCPI instruments commonly use a value around 9.9E+37 as an over-range sentinel.
            if (!double.IsFinite(value) || Math.Abs(value) >= 9E+36)
            {
                return "OL";
            }

            // G7 limits the result to seven significant digits: six full digits plus the
            // leading half digit of a 6.5-digit display. Sign and decimal point are not digits.
            string formatted = value.ToString("G7", CultureInfo.InvariantCulture);
            int exponentMarker = formatted.IndexOf('E');
            if (exponentMarker < 0 ||
                !int.TryParse(formatted[(exponentMarker + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int exponent))
            {
                return formatted;
            }

            // Remove the redundant '+' and exponent leading zero so scientific notation
            // remains compact on the seven-segment display (for example, 1E-05 -> 1E-5).
            return $"{formatted[..exponentMarker]}E{exponent.ToString(CultureInfo.InvariantCulture)}";
        }

        public static string NormalizeMeasurementType(string? measurementType)
        {
            if (string.IsNullOrWhiteSpace(measurementType))
            {
                return string.Empty;
            }

            string normalized = measurementType
                .Trim()
                .Replace("μ", GreekMu, StringComparison.Ordinal)
                .Replace("µ", GreekMu, StringComparison.Ordinal);

            normalized = NormalizeExactType(normalized, "mV DC", $"{DcSymbol} mV DC");
            normalized = NormalizeExactType(normalized, "mV AC", $"{AcSymbol} mV AC");
            normalized = NormalizeExactType(normalized, $"{GreekMu}A DC", $"{DcSymbol} {GreekMu}A DC");
            normalized = NormalizeExactType(normalized, "uA DC", $"{DcSymbol} {GreekMu}A DC");
            normalized = NormalizeExactType(normalized, "mA DC", $"{DcSymbol} mA DC");
            normalized = NormalizeExactType(normalized, $"{GreekMu}A AC", $"{AcSymbol} {GreekMu}A AC");
            normalized = NormalizeExactType(normalized, "uA AC", $"{AcSymbol} {GreekMu}A AC");
            normalized = NormalizeExactType(normalized, "mA AC", $"{AcSymbol} mA AC");
            normalized = NormalizePrefixedType(normalized, "V DC", $"{DcSymbol} V DC", "mV");
            normalized = NormalizePrefixedType(normalized, "V AC", $"{AcSymbol} V AC", "mV");
            normalized = NormalizePrefixedType(normalized, "V DC+AC", $"{DcSymbol}{AcSymbol} V DC+AC");
            normalized = NormalizePrefixedType(normalized, "A DC", $"{DcSymbol} A DC", "mA", $"{GreekMu}A");
            normalized = NormalizePrefixedType(normalized, "A AC", $"{AcSymbol} A AC", "mA", $"{GreekMu}A");
            normalized = NormalizePrefixedType(normalized, "A DC+AC", $"{DcSymbol}{AcSymbol} A DC+AC");
            normalized = NormalizePrefixedType(normalized, "2W Resistance", $"{OhmSymbol} 2W Resistance");
            normalized = NormalizePrefixedType(normalized, "4W Resistance", $"{OhmSymbol} 4W Resistance");
            normalized = NormalizePrefixedType(normalized, "Low Power Resistance", $"{OhmSymbol} Low Power Resistance");
            normalized = NormalizePrefixedType(normalized, "Resistance", $"{OhmSymbol} Resistance", "2W Resistance", "4W Resistance", "Low Power Resistance");
            normalized = NormalizePrefixedType(normalized, "Frequency", $"{FrequencySymbol} Frequency");
            normalized = NormalizePrefixedType(normalized, "Capacitance", $"{CapacitanceSymbol} Capacitance");
            normalized = NormalizePrefixedType(normalized, "Continuity", $"{ContinuitySymbol}))) Continuity");
            normalized = NormalizePrefixedType(normalized, "Diode Test", $"{DiodeSymbol}| Diode Test");
            normalized = NormalizePrefixedType(normalized, "Temperature", $"{DegreeSymbol}C Temperature");

            return normalized;
        }

        public static string DecorateDisplayedUnit(string? measurementType, string? unit)
        {
            if (string.IsNullOrWhiteSpace(unit))
            {
                return string.Empty;
            }

            string normalizedType = NormalizeMeasurementType(measurementType);
            string normalizedUnit = NormalizeUnit(unit);

            if (normalizedUnit.StartsWith($"{DcSymbol}{AcSymbol} ", StringComparison.Ordinal) ||
                normalizedUnit.StartsWith($"{DcSymbol} ", StringComparison.Ordinal) ||
                normalizedUnit.StartsWith($"{AcSymbol} ", StringComparison.Ordinal))
            {
                return normalizedUnit;
            }

            if (normalizedType.Contains("V DC+AC", StringComparison.OrdinalIgnoreCase) ||
                normalizedType.Contains("A DC+AC", StringComparison.OrdinalIgnoreCase))
            {
                return $"{DcSymbol}{AcSymbol} {normalizedUnit}";
            }

            if (normalizedType.Contains("V DC", StringComparison.OrdinalIgnoreCase) ||
                normalizedType.Contains("A DC", StringComparison.OrdinalIgnoreCase))
            {
                return $"{DcSymbol} {normalizedUnit}";
            }

            if (normalizedType.Contains("V AC", StringComparison.OrdinalIgnoreCase) ||
                normalizedType.Contains("A AC", StringComparison.OrdinalIgnoreCase))
            {
                return $"{AcSymbol} {normalizedUnit}";
            }

            return normalizedUnit;
        }

        public static string NormalizeUnit(string? unit)
        {
            if (string.IsNullOrWhiteSpace(unit))
            {
                return string.Empty;
            }

            return unit
                .Trim()
                .Replace("Î¼", GreekMu, StringComparison.Ordinal)
                .Replace("Âµ", GreekMu, StringComparison.Ordinal)
                .Replace("µ", GreekMu, StringComparison.Ordinal)
                .Replace("uV", $"{GreekMu}V", StringComparison.Ordinal)
                .Replace("uA", $"{GreekMu}A", StringComparison.Ordinal)
                .Replace("uF", $"{GreekMu}F", StringComparison.Ordinal)
                .Replace("ohm", OhmSymbol, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePrefixedType(string value, string fragment, string canonical, params string[] blockers)
        {
            if (blockers.Any(blocker => value.Contains(blocker, StringComparison.OrdinalIgnoreCase)))
            {
                return value;
            }

            return value.Contains(fragment, StringComparison.OrdinalIgnoreCase) ? canonical : value;
        }

        private static string NormalizeExactType(string value, string fragment, string canonical)
        {
            return value.Equals(fragment, StringComparison.OrdinalIgnoreCase) ||
                   value.EndsWith($" {fragment}", StringComparison.OrdinalIgnoreCase)
                ? canonical
                : value;
        }
    }
}
