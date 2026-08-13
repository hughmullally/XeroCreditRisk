namespace CollateralCoverage;

internal sealed class CollateralAssignment
{
    public required string CollateralId { get; init; }
    public required BookNode AppliedTo { get; init; }
    public required DateTimeOffset AppliedAt { get; init; }
}
