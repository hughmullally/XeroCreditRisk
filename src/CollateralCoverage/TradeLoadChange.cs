namespace CollateralCoverage;

public enum TradeLoadAction
{
    Added,
    Removed
}

/// <summary>One add or remove from a trade-load batch.</summary>
public sealed record TradeLoadChange(TradeLoadAction Action, BookNode Entity);
