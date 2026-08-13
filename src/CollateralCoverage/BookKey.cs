namespace CollateralCoverage;

/// <summary>Identity of a deal, trade, shipment, or parcel on the book.</summary>
public readonly record struct BookKey(CoverageLevel Level, string Id)
{
    public override string ToString() => $"{Level}:{Id}";
}
