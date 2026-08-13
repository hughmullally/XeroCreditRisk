namespace CollateralCoverage;

/// <summary>
/// One node in the deal → trade → shipment → parcel hierarchy, with enough
/// identifiers to stamp a published coverage row.
/// </summary>
public sealed class BookNode
{
    public required BookKey Key { get; init; }
    public BookKey? Parent { get; init; }
    public required string DealNumber { get; init; }
    public string? TradeId { get; init; }
    public string? ShipmentId { get; init; }
    public string? ParcelId { get; init; }

    public static BookNode Deal(string dealNumber) => new()
    {
        Key = new BookKey(CoverageLevel.DealNumber, dealNumber),
        DealNumber = dealNumber
    };

    public static BookNode Trade(string dealNumber, string tradeId) => new()
    {
        Key = new BookKey(CoverageLevel.Trade, tradeId),
        Parent = new BookKey(CoverageLevel.DealNumber, dealNumber),
        DealNumber = dealNumber,
        TradeId = tradeId
    };

    public static BookNode Shipment(string dealNumber, string tradeId, string shipmentId) => new()
    {
        Key = new BookKey(CoverageLevel.Shipment, shipmentId),
        Parent = new BookKey(CoverageLevel.Trade, tradeId),
        DealNumber = dealNumber,
        TradeId = tradeId,
        ShipmentId = shipmentId
    };

    public static BookNode Parcel(string dealNumber, string tradeId, string shipmentId, string parcelId) => new()
    {
        Key = new BookKey(CoverageLevel.Parcel, parcelId),
        Parent = new BookKey(CoverageLevel.Shipment, shipmentId),
        DealNumber = dealNumber,
        TradeId = tradeId,
        ShipmentId = shipmentId,
        ParcelId = parcelId
    };
}
