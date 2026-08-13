namespace CollateralCoverage;

/// <summary>
/// Publishes collateral coverage to an external table.
///
/// Collateral can sit at deal-number, trade, shipment, or parcel level and
/// covers that node plus every descendant on the book. Rows are written when
/// collateral is applied or unapplied, and again when a trade-load batch
/// adds or removes deals, trades, shipments, or parcels under that coverage.
/// </summary>
public sealed class CollateralCoveragePublisher
{
    private readonly IExternalCoverageTable _table;
    private readonly TimeProvider _clock;
    private readonly Dictionary<string, CollateralAssignment> _assignments = new(StringComparer.Ordinal);

    public CollateralCoveragePublisher(IExternalCoverageTable table, TimeProvider? clock = null)
    {
        _table = table ?? throw new ArgumentNullException(nameof(table));
        _clock = clock ?? TimeProvider.System;
        Book = new TradeBook();
    }

    public TradeBook Book { get; }

    public IReadOnlyCollection<string> AssignedCollateralIds => _assignments.Keys;

    public void ApplyCollateral(string collateralId, BookNode appliedTo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(collateralId);
        ArgumentNullException.ThrowIfNull(appliedTo);

        if (_assignments.ContainsKey(collateralId))
        {
            throw new InvalidOperationException($"Collateral '{collateralId}' is already applied.");
        }

        var assignment = new CollateralAssignment
        {
            CollateralId = collateralId,
            AppliedTo = appliedTo,
            AppliedAt = _clock.GetUtcNow()
        };
        _assignments[collateralId] = assignment;

        var rows = new List<CoveragePublication>
        {
            ToPublication(assignment, appliedTo, CoverageEventType.CollateralApplied, batchId: null)
        };

        if (Book.TryGet(appliedTo.Key, out _))
        {
            foreach (var descendant in Book.GetDescendants(appliedTo.Key))
            {
                rows.Add(ToPublication(assignment, descendant, CoverageEventType.CoveredEntityAdded, batchId: null));
            }
        }

        _table.Publish(rows);
    }

    public void UnapplyCollateral(string collateralId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(collateralId);

        if (!_assignments.Remove(collateralId, out var assignment))
        {
            throw new InvalidOperationException($"Collateral '{collateralId}' is not applied.");
        }

        var rows = new List<CoveragePublication>
        {
            ToPublication(assignment, assignment.AppliedTo, CoverageEventType.CollateralUnapplied, batchId: null)
        };

        if (Book.TryGet(assignment.AppliedTo.Key, out _))
        {
            foreach (var descendant in Book.GetDescendants(assignment.AppliedTo.Key))
            {
                rows.Add(ToPublication(assignment, descendant, CoverageEventType.CoveredEntityRemoved, batchId: null));
            }
        }

        _table.Publish(rows);
    }

    /// <summary>
    /// Applies a trade-load batch: persist adds/removes on the book, and publish
    /// a coverage row for every added or removed entity that sits under currently
    /// applied collateral. Removals cascade to descendants still on the book.
    /// </summary>
    public void ApplyTradeLoad(string batchId, IEnumerable<TradeLoadChange> changes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(batchId);
        ArgumentNullException.ThrowIfNull(changes);

        var list = changes as IList<TradeLoadChange> ?? changes.ToList();
        var rows = new List<CoveragePublication>();
        var published = new HashSet<(string CollateralId, BookKey Entity, CoverageEventType EventType)>();

        foreach (var change in list.Where(c => c.Action == TradeLoadAction.Removed))
        {
            var nodes = new List<BookNode> { change.Entity };
            if (Book.TryGet(change.Entity.Key, out _))
            {
                nodes.AddRange(Book.GetDescendants(change.Entity.Key));
            }

            foreach (var node in nodes)
            {
                foreach (var assignment in Covering(node))
                {
                    if (!published.Add((assignment.CollateralId, node.Key, CoverageEventType.CoveredEntityRemoved)))
                    {
                        continue;
                    }

                    rows.Add(ToPublication(assignment, node, CoverageEventType.CoveredEntityRemoved, batchId));
                }
            }

            Book.Remove(change.Entity.Key);
        }

        foreach (var change in list
                     .Where(c => c.Action == TradeLoadAction.Added)
                     .OrderBy(c => c.Entity.Key.Level))
        {
            Book.Add(change.Entity);

            foreach (var assignment in Covering(change.Entity))
            {
                rows.Add(ToPublication(assignment, change.Entity, CoverageEventType.CoveredEntityAdded, batchId));
            }
        }

        _table.Publish(rows);
    }

    private IEnumerable<CollateralAssignment> Covering(BookNode entity) =>
        _assignments.Values.Where(assignment => Book.IsUnder(entity, assignment.AppliedTo.Key));

    private CoveragePublication ToPublication(
        CollateralAssignment assignment,
        BookNode entity,
        CoverageEventType eventType,
        string? batchId) => new()
    {
        PublishedAt = _clock.GetUtcNow(),
        EventType = eventType,
        BatchId = batchId,
        CollateralId = assignment.CollateralId,
        CollateralLevel = assignment.AppliedTo.Key.Level,
        CoveredLevel = entity.Key.Level,
        CoveredEntityId = entity.Key.Id,
        DealNumber = entity.DealNumber,
        TradeId = entity.TradeId,
        ShipmentId = entity.ShipmentId,
        ParcelId = entity.ParcelId
    };
}
