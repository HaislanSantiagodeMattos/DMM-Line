using DMM_Line.Common.Instruments;

namespace DMM_Line.Common.Tests
{
    public interface IAcquisitionAnalysisService
    {
        Task<AcquisitionAnalysisDocument> LoadAsync(string filePath, CancellationToken cancellationToken = default);
    }

    public sealed record AcquisitionAnalysisDocument(
        string FilePath,
        DateTime LoadedAtUtc,
        string? TestDescription,
        HantekTestConfiguration HantekConfiguration,
        Ty720TestConfiguration Ty720Configuration,
        HpTestConfiguration HpConfiguration,
        IReadOnlyList<AcquisitionAnalysisSample> HantekSamples,
        IReadOnlyList<AcquisitionAnalysisSample> Ty720Samples,
        IReadOnlyList<AcquisitionAnalysisSample> HpSamples);

    public sealed record AcquisitionAnalysisSample(
        InstrumentKind Kind,
        DateTime SampleTimestamp,
        double ElapsedSeconds,
        string RawMeasurement,
        double? NumericValue,
        string? Unit,
        long SequenceNumber = 0,
        int SegmentNumber = 0,
        int SampleIndexInSegment = 0,
        DateTime? EstimatedMeasurementTimestampUtc = null,
        DateTime? ReceivedTimestampUtc = null,
        AcquisitionTimestampSource TimestampSource = AcquisitionTimestampSource.LegacyUnknown,
        double? TimestampUncertaintyMilliseconds = null,
        string? ActiveRange = null);
}
