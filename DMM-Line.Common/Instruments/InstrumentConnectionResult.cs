namespace DMM_Line.Common.Instruments
{
    public sealed record InstrumentConnectionResult(
        bool Success,
        string Message,
        string? Identity = null,
        string? ResolvedResourceName = null);
}
