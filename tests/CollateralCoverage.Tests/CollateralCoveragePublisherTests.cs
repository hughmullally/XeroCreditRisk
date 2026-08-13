using CollateralCoverage;
using Xunit;

namespace CollateralCoverage.Tests;

public class CollateralCoveragePublisherTests
{
    private readonly InMemoryExternalCoverageTable _table = new();
    private readonly CollateralCoveragePublisher _publisher;

    public CollateralCoveragePublisherTests()
    {
        _publisher = new CollateralCoveragePublisher(_table, new FrozenClock());
    }

    [Fact]
    public void ApplyCollateral_AtDeal_PublishesAppliedRowAtDealLevel()
    {
        var deal = BookNode.Deal("D-100");
        _publisher.Book.Add(deal);

        _publisher.ApplyCollateral("COL-1", deal);

        var row = Assert.Single(_table.Rows);
        Assert.Equal(CoverageEventType.CollateralApplied, row.EventType);
        Assert.Equal("COL-1", row.CollateralId);
        Assert.Equal(CoverageLevel.DealNumber, row.CollateralLevel);
        Assert.Equal(CoverageLevel.DealNumber, row.CoveredLevel);
        Assert.Equal("D-100", row.CoveredEntityId);
        Assert.Equal("D-100", row.DealNumber);
        Assert.Null(row.BatchId);
    }

    [Fact]
    public void ApplyCollateral_AtDeal_ExplodesExistingDescendantsAsAdded()
    {
        SeedFullTree();

        _publisher.ApplyCollateral("COL-1", BookNode.Deal("D-100"));

        Assert.Collection(
            _table.Rows,
            r => Assert.Equal(CoverageEventType.CollateralApplied, r.EventType),
            r => AssertEvent(r, CoverageEventType.CoveredEntityAdded, CoverageLevel.Trade, "T-1"),
            r => AssertEvent(r, CoverageEventType.CoveredEntityAdded, CoverageLevel.Shipment, "S-1"),
            r => AssertEvent(r, CoverageEventType.CoveredEntityAdded, CoverageLevel.Parcel, "P-1"));
    }

    [Fact]
    public void ApplyCollateral_AtParcel_DoesNotCoverSiblingParcel()
    {
        SeedFullTree();
        _publisher.ApplyCollateral("COL-P1", BookNode.Parcel("D-100", "T-1", "S-1", "P-1"));

        var sibling = BookNode.Parcel("D-100", "T-1", "S-1", "P-2");
        _publisher.ApplyTradeLoad("BATCH-1", [new TradeLoadChange(TradeLoadAction.Added, sibling)]);

        Assert.DoesNotContain(_table.Rows, r => r.CoveredEntityId == "P-2");
        Assert.Contains(_table.Rows, r => r.CoveredEntityId == "P-1");
    }

    [Fact]
    public void TradeLoad_AddParcelUnderCoveredDeal_PublishesAddedWithCollateral()
    {
        _publisher.Book.Add(BookNode.Deal("D-100"));
        _publisher.Book.Add(BookNode.Trade("D-100", "T-1"));
        _publisher.Book.Add(BookNode.Shipment("D-100", "T-1", "S-1"));
        _publisher.ApplyCollateral("COL-1", BookNode.Deal("D-100"));
        var before = _table.Rows.Count;

        var parcel = BookNode.Parcel("D-100", "T-1", "S-1", "P-9");
        _publisher.ApplyTradeLoad("BATCH-42", [new TradeLoadChange(TradeLoadAction.Added, parcel)]);

        var added = Assert.Single(_table.Rows.Skip(before));
        Assert.Equal(CoverageEventType.CoveredEntityAdded, added.EventType);
        Assert.Equal("BATCH-42", added.BatchId);
        Assert.Equal("COL-1", added.CollateralId);
        Assert.Equal(CoverageLevel.DealNumber, added.CollateralLevel);
        Assert.Equal(CoverageLevel.Parcel, added.CoveredLevel);
        Assert.Equal("P-9", added.CoveredEntityId);
        Assert.Equal("T-1", added.TradeId);
        Assert.Equal("S-1", added.ShipmentId);
        Assert.Equal("P-9", added.ParcelId);
    }

    [Fact]
    public void TradeLoad_RemoveTrade_PublishesRemovedForTradeAndCascadedChildren()
    {
        SeedFullTree();
        _publisher.ApplyCollateral("COL-1", BookNode.Deal("D-100"));
        var before = _table.Rows.Count;

        _publisher.ApplyTradeLoad("BATCH-7", [
            new TradeLoadChange(TradeLoadAction.Removed, BookNode.Trade("D-100", "T-1"))
        ]);

        var removed = _table.Rows.Skip(before).ToList();
        Assert.Equal(3, removed.Count);
        Assert.All(removed, r =>
        {
            Assert.Equal(CoverageEventType.CoveredEntityRemoved, r.EventType);
            Assert.Equal("BATCH-7", r.BatchId);
            Assert.Equal("COL-1", r.CollateralId);
        });
        Assert.Equal(["T-1", "S-1", "P-1"], removed.Select(r => r.CoveredEntityId).ToArray());
        Assert.False(_publisher.Book.TryGet(new BookKey(CoverageLevel.Parcel, "P-1"), out _));
    }

    [Fact]
    public void TradeLoad_UncoveredEntity_PublishesNothing()
    {
        _publisher.Book.Add(BookNode.Deal("D-100"));
        _publisher.ApplyCollateral("COL-1", BookNode.Deal("D-100"));
        var before = _table.Rows.Count;

        _publisher.ApplyTradeLoad("BATCH-9", [
            new TradeLoadChange(TradeLoadAction.Added, BookNode.Deal("D-200")),
            new TradeLoadChange(TradeLoadAction.Added, BookNode.Trade("D-200", "T-9"))
        ]);

        Assert.Equal(before, _table.Rows.Count);
    }

    [Fact]
    public void TwoCollaterals_OnDealAndParcel_PublishARowPerCollateral()
    {
        SeedFullTree();
        _publisher.ApplyCollateral("COL-DEAL", BookNode.Deal("D-100"));
        _publisher.ApplyCollateral("COL-PARCEL", BookNode.Parcel("D-100", "T-1", "S-1", "P-1"));

        var extra = BookNode.Parcel("D-100", "T-1", "S-1", "P-1");
        _publisher.ApplyTradeLoad("BATCH-2", [
            new TradeLoadChange(TradeLoadAction.Removed, extra)
        ]);

        var removed = _table.Rows
            .Where(r => r.EventType == CoverageEventType.CoveredEntityRemoved && r.BatchId == "BATCH-2")
            .ToList();

        Assert.Equal(2, removed.Count);
        Assert.Contains(removed, r => r.CollateralId == "COL-DEAL");
        Assert.Contains(removed, r => r.CollateralId == "COL-PARCEL");
    }

    [Fact]
    public void ApplyCollateral_AtShipment_CoversOnlyThatShipmentsParcels()
    {
        SeedFullTree();
        var otherShipment = BookNode.Shipment("D-100", "T-1", "S-2");
        var otherParcel = BookNode.Parcel("D-100", "T-1", "S-2", "P-2");
        _publisher.Book.Add(otherShipment);
        _publisher.Book.Add(otherParcel);

        _publisher.ApplyCollateral("COL-S1", BookNode.Shipment("D-100", "T-1", "S-1"));

        Assert.DoesNotContain(_table.Rows, r => r.CoveredEntityId is "S-2" or "P-2");
        Assert.Contains(_table.Rows, r => r.CoveredEntityId == "P-1");

        _publisher.ApplyTradeLoad("BATCH-3", [
            new TradeLoadChange(TradeLoadAction.Added, BookNode.Parcel("D-100", "T-1", "S-2", "P-3"))
        ]);

        Assert.DoesNotContain(_table.Rows, r => r.CoveredEntityId == "P-3");
    }

    [Fact]
    public void UnapplyCollateral_PublishesUnappliedAndRemovesDescendants()
    {
        SeedFullTree();
        _publisher.ApplyCollateral("COL-1", BookNode.Deal("D-100"));
        var before = _table.Rows.Count;

        _publisher.UnapplyCollateral("COL-1");

        var after = _table.Rows.Skip(before).ToList();
        Assert.Equal(CoverageEventType.CollateralUnapplied, after[0].EventType);
        Assert.Equal("D-100", after[0].CoveredEntityId);
        Assert.Equal(
            ["T-1", "S-1", "P-1"],
            after.Skip(1).Select(r => r.CoveredEntityId).ToArray());
        Assert.All(after.Skip(1), r => Assert.Equal(CoverageEventType.CoveredEntityRemoved, r.EventType));
    }

    private void SeedFullTree()
    {
        _publisher.Book.Add(BookNode.Deal("D-100"));
        _publisher.Book.Add(BookNode.Trade("D-100", "T-1"));
        _publisher.Book.Add(BookNode.Shipment("D-100", "T-1", "S-1"));
        _publisher.Book.Add(BookNode.Parcel("D-100", "T-1", "S-1", "P-1"));
    }

    private static void AssertEvent(
        CoveragePublication row,
        CoverageEventType eventType,
        CoverageLevel coveredLevel,
        string coveredEntityId)
    {
        Assert.Equal(eventType, row.EventType);
        Assert.Equal(coveredLevel, row.CoveredLevel);
        Assert.Equal(coveredEntityId, row.CoveredEntityId);
        Assert.Equal("COL-1", row.CollateralId);
    }

    private sealed class FrozenClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() =>
            new(2026, 8, 13, 12, 0, 0, TimeSpan.Zero);
    }
}
