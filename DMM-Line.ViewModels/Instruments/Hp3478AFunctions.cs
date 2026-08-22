using System.Globalization;
using DMM_Line.ViewModels.Services;

namespace DMM_Line.ViewModels.Instruments
{
    internal static class Hp3478AFunctions
    {
        public static IReadOnlyList<string> ResolutionOptions { get; } =
        [
            "3.5 digits",
            "4.5 digits",
            "5.5 digits"
        ];

        public static IReadOnlyList<string> MeasurementTypeOptions { get; } =
        [
            "⎓ V DC",
            "∿ V AC",
            "⎓ A DC",
            "∿ A AC",
            "Ω 2W Resistance",
            "Ω 4W Resistance"
        ];

        public static string[] GetRangeOptions(string? measurementType)
        {
            return measurementType switch
            {
                var text when IsText(text, "V DC") => ["Auto", "30 mV", "300 mV", "3 V", "30 V", "300 V"],
                var text when IsText(text, "V AC") => ["Auto", "300 mV", "3 V", "30 V", "300 V"],
                var text when IsText(text, "A DC") || IsText(text, "A AC") => ["Auto", "300 mA", "3 A"],
                var text when IsText(text, "2W Resistance") || IsText(text, "4W Resistance") => ["Auto", "30 Ω", "300 Ω", "3 kΩ", "30 kΩ", "300 kΩ", "3 MΩ", "30 MΩ"],
                _ => []
            };
        }

        public static string[] GetSupportedSampleRates(
            string? resolution,
            string? measurementType,
            string? range,
            HpPowerLineFrequency powerLineFrequency)
        {
            double theoreticalMax = GetTheoreticalMaxRate(resolution, powerLineFrequency);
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

        public static string GetFunctionCode(string measurementType)
        {
            return measurementType switch
            {
                var text when text.Contains("V DC", StringComparison.OrdinalIgnoreCase) => "F1",
                var text when text.Contains("V AC", StringComparison.OrdinalIgnoreCase) => "F2",
                var text when text.Contains("2W", StringComparison.OrdinalIgnoreCase) => "F3",
                var text when text.Contains("4W", StringComparison.OrdinalIgnoreCase) => "F4",
                var text when text.Contains("A DC", StringComparison.OrdinalIgnoreCase) => "F5",
                var text when text.Contains("A AC", StringComparison.OrdinalIgnoreCase) => "F6",
                _ => "F1"
            };
        }

        public static string GetDigitsCode(string? resolution)
        {
            return resolution switch
            {
                "3.5 digits" => "N3",
                "4.5 digits" => "N4",
                "5.5 digits" => "N5",
                _ => "N4"
            };
        }

        public static string GetRangeCode(string? range)
        {
            return range switch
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
        }

        public static bool ShouldUseFastTrigger(string measurementType, string? range)
        {
            return IsText(measurementType, "V AC") ||
                   IsText(measurementType, "A AC") ||
                   IsText(measurementType, "Resistance") ||
                   (IsText(measurementType, "Resistance") &&
                    (string.Equals(range, "3 MΩ", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(range, "30 MΩ", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(range, "Auto", StringComparison.OrdinalIgnoreCase)));
        }

        public static double GetTheoreticalMaxRate(string? resolution, HpPowerLineFrequency powerLineFrequency)
        {
            return (powerLineFrequency, resolution) switch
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

        public static string? GetMaximumSampleRate(string? resolution, HpPowerLineFrequency powerLineFrequency)
        {
            double rate = GetTheoreticalMaxRate(resolution, powerLineFrequency);
            return rate > 0d
                ? $"{rate.ToString("0.###", CultureInfo.InvariantCulture)} rdg/s"
                : null;
        }

        private static double ParseRateValue(string option)
        {
            string numericText = option.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            return double.Parse(numericText, CultureInfo.InvariantCulture);
        }

        private static bool IsText(string? source, string fragment)
        {
            return !string.IsNullOrWhiteSpace(source) &&
                   source.Contains(fragment, StringComparison.OrdinalIgnoreCase);
        }
    }
}
