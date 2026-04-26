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

        public static string NormalizeMeasurementType(string? measurementType)
        {
            if (string.IsNullOrWhiteSpace(measurementType))
            {
                return string.Empty;
            }

            string normalized = measurementType.Trim();

            normalized = NormalizePrefixedType(normalized, "V DC", $"{DcSymbol} V DC");
            normalized = NormalizePrefixedType(normalized, "V AC", $"{AcSymbol} V AC");
            normalized = NormalizePrefixedType(normalized, "A DC", $"{DcSymbol} A DC");
            normalized = NormalizePrefixedType(normalized, "A AC", $"{AcSymbol} A AC");
            normalized = NormalizePrefixedType(normalized, "2W Resistance", $"{OhmSymbol} 2W Resistance");
            normalized = NormalizePrefixedType(normalized, "4W Resistance", $"{OhmSymbol} 4W Resistance");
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

            if (normalizedUnit.StartsWith($"{DcSymbol} ", StringComparison.Ordinal) ||
                normalizedUnit.StartsWith($"{AcSymbol} ", StringComparison.Ordinal))
            {
                return normalizedUnit;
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

        private static string NormalizePrefixedType(string value, string fragment, string canonical)
        {
            return value.Contains(fragment, StringComparison.OrdinalIgnoreCase) ? canonical : value;
        }
    }
}
