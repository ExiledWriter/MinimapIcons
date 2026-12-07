using System.Collections.Generic;

namespace MinimapIcons;

/// <summary>Stable numeric-priority ordering with reusable buckets and output storage.</summary>
internal sealed class StablePriorityBuffer<T>
{
    private readonly Dictionary<int, List<T>> _buckets = new();
    private readonly List<int> _priorities = new();
    private readonly List<T> _items = new();
    internal void Clear()
    {
        foreach (var priority in _priorities) _buckets[priority].Clear();
        _items.Clear();
    }
    internal void Add(T item, int priority)
    {
        if (!_buckets.TryGetValue(priority, out var bucket))
        {
            _buckets[priority] = bucket = new List<T>();
            _priorities.Insert(~_priorities.BinarySearch(priority), priority);
        }
        bucket.Add(item);
    }
    internal List<T> Build()
    {
        _items.Clear();
        foreach (var priority in _priorities) _items.AddRange(_buckets[priority]);
        return _items;
    }
}
