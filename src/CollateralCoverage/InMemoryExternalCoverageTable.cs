namespace CollateralCoverage;

public sealed class InMemoryExternalCoverageTable : IExternalCoverageTable
{
    private readonly List<CoveragePublication> _rows = [];

    public IReadOnlyList<CoveragePublication> Rows => _rows;

    public void Publish(IReadOnlyList<CoveragePublication> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (rows.Count == 0)
        {
            return;
        }

        _rows.AddRange(rows);
    }
}
