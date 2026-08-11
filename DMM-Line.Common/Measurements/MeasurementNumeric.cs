namespace DMM_Line.Common.Measurements
{
    public static class MeasurementNumeric
    {
        public const double MaximumUsableMagnitude = 1e30d;

        public static bool IsUsable(double value)
        {
            return !double.IsNaN(value) &&
                   !double.IsInfinity(value) &&
                   Math.Abs(value) < MaximumUsableMagnitude;
        }
    }
}
