namespace CollateralCoverage;

/// <summary>
/// One row in the external published coverage table. Each row names the
/// collateral and the book entity it covers (or covered, for removals).
/// </summary>
public sealed class CoveragePublication
{
    public Guid PublicationId { get; init; } = Guid.NewGuid();
    public required DateTimeOffset PublishedAt { get; init; }
    public required CoverageEventType EventType { get; init; }

    /// <summary>Trade-load batch id. Null for collateral apply / unapply.</summary>
    public string? BatchId { get; init; }

    public required string CollateralId { get; init; }

    /// <summary>Level the collateral itself is attached at.</summary>
    public required CoverageLevel CollateralLevel { get; init; }

    /// <summary>Level of the book entity this row refers to.</summary>
    public required CoverageLevel CoveredLevel { get; init; }

    public required string CoveredEntityId { get; init; }
    public required string DealNumber { get; init; }
    public string? TradeId { get; init; }
    public string? ShipmentId { get; init; }
    public string? ParcelId { get; init; }
}
