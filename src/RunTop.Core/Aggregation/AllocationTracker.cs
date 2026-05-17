namespace RunTop.Core.Aggregation;

public sealed class AllocationTracker
{
    private readonly object _lock = new();
    private readonly Dictionary<string, long> _bytesByType = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, long> _bytesByStack = new();
    private long _lohBytes;
    private long _totalBytes;

    public void Record(string typeName, long size, IReadOnlyList<string>? frames = null)
    {
        lock (_lock)
        {
            _bytesByType.TryGetValue(typeName, out var existing);
            _bytesByType[typeName] = existing + size;
            _totalBytes += size;

            if (frames is { Count: > 0 })
            {
                var stackKey = string.Join(" <- ", frames.Take(8));
                _bytesByStack.TryGetValue(stackKey, out var stackBytes);
                _bytesByStack[stackKey] = stackBytes + size;
            }

            if (size >= 85_000)
            {
                _lohBytes += size;
            }
        }
    }

    public long LohBytes
    {
        get
        {
            lock (_lock)
            {
                return _lohBytes;
            }
        }
    }

    public bool HasData
    {
        get
        {
            lock (_lock)
            {
                return _totalBytes > 0;
            }
        }
    }

    public IReadOnlyList<AllocRankEntry> TopTypes(int n = 5, string? namespaceFilter = null)
    {
        lock (_lock)
        {
            var filtered = _bytesByType
                .Where(kv => NamespaceHelper.StackMatchesFilter(kv.Key, namespaceFilter))
                .ToList();
            var total = Math.Max(1, filtered.Sum(kv => kv.Value));
            return filtered
                .OrderByDescending(kv => kv.Value)
                .Take(n)
                .Select(kv => new AllocRankEntry(kv.Key, kv.Value, kv.Value * 100.0 / total))
                .ToList();
        }
    }

    public IReadOnlyList<AllocRankEntry> TopStacks(int n = 5, string? namespaceFilter = null)
    {
        lock (_lock)
        {
            var filtered = _bytesByStack
                .Where(kv => NamespaceHelper.StackMatchesFilter(kv.Key, namespaceFilter))
                .ToList();
            var total = Math.Max(1, filtered.Sum(kv => kv.Value));
            return filtered
                .OrderByDescending(kv => kv.Value)
                .Take(n)
                .Select(kv => new AllocRankEntry(kv.Key, kv.Value, kv.Value * 100.0 / total))
                .ToList();
        }
    }
}

public sealed record AllocRankEntry(string Label, long Bytes, double Percent);
