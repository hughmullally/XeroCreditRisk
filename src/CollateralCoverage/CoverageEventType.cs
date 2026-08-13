namespace CollateralCoverage;

public enum CoverageEventType
{
    /// <summary>Collateral was attached at a deal / trade / shipment / parcel.</summary>
    CollateralApplied,

    /// <summary>Collateral was detached from its attachment point.</summary>
    CollateralUnapplied,

    /// <summary>
    /// A book entity was added during trade load and is now covered by existing
    /// collateral (including descendants exploded when collateral is first applied).
    /// </summary>
    CoveredEntityAdded,

    /// <summary>
    /// A book entity was removed during trade load (or unapplied) and is no
    /// longer covered by that collateral.
    /// </summary>
    CoveredEntityRemoved
}
