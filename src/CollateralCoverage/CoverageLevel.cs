namespace CollateralCoverage;

/// <summary>
/// Grain at which collateral can cover a trade. Coarser levels cover every
/// descendant currently on the book (deal → trade → shipment → parcel).
/// </summary>
public enum CoverageLevel
{
    DealNumber = 1,
    Trade = 2,
    Shipment = 3,
    Parcel = 4
}
