using DMM_Line.Common.Instruments;

namespace DMM_Line.Common.Tests
{
    public interface IAcquisitionTestFileService
    {
        Task<IAcquisitionTestSession> CreateSessionAsync(
            string filePath,
            HantekTestConfiguration hantekConfiguration,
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
        string Unit);
}
