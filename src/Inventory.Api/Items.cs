using System.Collections.Concurrent;

namespace Inventory.Api;

/// <summary>An item in stock.</summary>
public sealed record Item(int Id, string Name, int Quantity);

/// <summary>What a client sends to add an item.</summary>
public sealed record NewItem(string Name, int Quantity);

/// <summary>An in-memory store: enough to exercise the pipeline without a database.</summary>
public sealed class ItemStore
{
    private readonly ConcurrentDictionary<int, Item> _items = new();
    private int _nextId;

    public IReadOnlyList<Item> All() => [.. _items.Values.OrderBy(item => item.Id)];

    public Item? Find(int id) => _items.TryGetValue(id, out var item) ? item : null;

    public Item Add(string name, int quantity)
    {
        var item = new Item(Interlocked.Increment(ref _nextId), name, quantity);
        _items[item.Id] = item;
        return item;
    }
}
