using DMM_Line.Common.Instruments;

namespace DMM_Line.Common.Tests
{
    public enum AcquisitionTimestampSource
    {
        LegacyUnknown,
        Instrument,
        NominalCadence,
        HostTrigger,
        HostQueryWindow,
        HostReception
    }

    public interface IAcquisitionTestFileService
    {
        Task<IAcquisitionTestSession> CreateSessionAsync(
            string filePath,
            string? testDescription,
            HantekTestConfiguration hantekConfiguration,
            Ty720TestConfiguration ty720Configuration,
            HpTestConfiguration hpConfiguration,
            CancellationToken cancellationToken = default);
    }

    public interface IAcquisitionTestSession : IAsyncDisposable
    {
        string FilePath { get; }

        ValueTask AppendMeasurementAsync(
            InstrumentKind kind,
            AcquisitionTestMeasurement measurement,
            CancellationToken cancellationToken = default);

        Task CompleteAsync(CancellationToken cancellationToken = default);
    }

    public sealed record HantekTestConfiguration(
        bool IsConnected,
        string? MeasurementType,
        string? Nplc,
        string? SampleRate,
        string? Range,
        string? ConfirmedRange);

    public sealed record Ty720TestConfiguration(
        bool IsConnected,
        string? MeasurementType,
        string? SampleRate,
        string? ConnectionMode,
        string? ResourceName);

    public sealed record HpTestConfiguration(
        bool IsConnected,
        string? MeasurementType,
        string? Resolution,
        string? SampleRate,
        string? Range,
        string? ConfirmedRange,
        string? PowerLineFrequency);

    public sealed record AcquisitionTestMeasurement(
        DateTime SampleTimestamp,
        double ElapsedSeconds,
        string RawMeasurement,
        double? NumericValue,
        string Unit,
        long SequenceNumber = 0,
        int SegmentNumber = 0,
        int SampleIndexInSegment = 0,
        DateTime? EstimatedMeasurementTimestampUtc = null,
        DateTime? ReceivedTimestampUtc = null,
        AcquisitionTimestampSource TimestampSource = AcquisitionTimestampSource.LegacyUnknown,
        double? TimestampUncertaintyMilliseconds = null,
        string? ActiveRange = null);
}
