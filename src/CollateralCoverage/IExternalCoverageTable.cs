namespace CollateralCoverage;

/// <summary>
/// Destination the coverage events are published to. In production this is the
/// external table; the in-memory implementation stands in for that sink.
/// </summary>
public interface IExternalCoverageTable
{
    void Publish(IReadOnlyList<CoveragePublication> rows);
    IReadOnlyList<CoveragePublication> Rows { get; }
}
