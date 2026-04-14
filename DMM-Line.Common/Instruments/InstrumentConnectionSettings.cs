namespace DMM_Line.Common.Instruments
{
    public sealed record InstrumentConnectionSettings(
        InstrumentKind Kind,
        string ResourceName,
        int TimeoutMilliseconds = 3000);
}
