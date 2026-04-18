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
        HantekTestConfiguration HantekConfiguration,
        HpTestConfiguration HpConfiguration,
        IReadOnlyList<AcquisitionAnalysisSample> HantekSamples,
        IReadOnlyList<AcquisitionAnalysisSample> HpSamples);

    public sealed record AcquisitionAnalysisSample(
        InstrumentKind Kind,
        DateTime SampleTimestamp,
        double ElapsedSeconds,
        string RawMeasurement,
        double? NumericValue,
        string? Unit);
}
