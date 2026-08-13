namespace CollateralCoverage;

/// <summary>In-process picture of the deal / trade / shipment / parcel book.</summary>
public sealed class TradeBook
{
    private readonly Dictionary<BookKey, BookNode> _nodes = [];
    private readonly Dictionary<BookKey, List<BookKey>> _children = [];

    public IReadOnlyCollection<BookNode> Nodes => _nodes.Values;

    public bool TryGet(BookKey key, out BookNode node) => _nodes.TryGetValue(key, out node!);

    public BookNode Get(BookKey key) =>
        _nodes.TryGetValue(key, out var node)
            ? node
            : throw new InvalidOperationException($"Book entity {key} is not on the book.");

    public void Add(BookNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        _nodes[node.Key] = node;

        if (node.Parent is { } parent)
        {
            if (!_children.TryGetValue(parent, out var siblings))
            {
                siblings = [];
                _children[parent] = siblings;
            }

            if (!siblings.Contains(node.Key))
            {
                siblings.Add(node.Key);
            }
        }
    }

    public bool Remove(BookKey key)
    {
        if (!_nodes.TryGetValue(key, out var node))
        {
            return false;
        }

        foreach (var descendant in GetDescendants(key).Reverse())
        {
            RemoveOne(descendant.Key);
        }

        RemoveOne(key);
        return true;
    }

    public IReadOnlyList<BookNode> GetDescendants(BookKey key)
    {
        var result = new List<BookNode>();
        CollectDescendants(key, result);
        return result;
    }

    public bool IsUnder(BookNode entity, BookKey ancestor)
    {
        if (entity.Key == ancestor)
        {
            return true;
        }

        var parent = entity.Parent;
        while (parent is not null)
        {
            if (parent == ancestor)
            {
                return true;
            }

            if (!_nodes.TryGetValue(parent.Value, out var parentNode))
            {
                return false;
            }

            parent = parentNode.Parent;
        }

        return false;
    }

    private void CollectDescendants(BookKey key, List<BookNode> result)
    {
        if (!_children.TryGetValue(key, out var children))
        {
            return;
        }

        foreach (var childKey in children.ToArray())
        {
            if (_nodes.TryGetValue(childKey, out var child))
            {
                result.Add(child);
                CollectDescendants(childKey, result);
            }
        }
    }

    private void RemoveOne(BookKey key)
    {
        if (!_nodes.Remove(key, out var node))
        {
            return;
        }

        _children.Remove(key);

        if (node.Parent is { } parent && _children.TryGetValue(parent, out var siblings))
        {
            siblings.Remove(key);
        }
    }
}
