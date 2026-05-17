namespace RunTop.Core.Aggregation;

/// <summary>从 CPU 采样栈推断分配相关热点（GC 分配事件稀疏时的回退）。</summary>
public sealed class AllocSampleTracker
{
    private static readonly string[] AllocMarkers =
    [
        "GC.",
        "Alloc",
        "newarr",
        "newobj",
        "RhAlloc",
        "Allocate",
        "byte[]",
        "List<",
        "List`1",
        "Dictionary<",
        "Resize",
        "Buffer",
        "GcPressure",
        "Collect(",
        "WKS::",
        "GCHeap",
    ];

    private readonly object _lock = new();
    private readonly Dictionary<string, int> _counts = new();
    private long _total;

    public void RecordStack(IReadOnlyList<string> frames)
    {
        if (!frames.Any(ContainsAllocMarker))
        {
            return;
        }

        var key = string.Join(" <- ", frames.Take(10));
        lock (_lock)
        {
            _counts.TryGetValue(key, out var c);
            _counts[key] = c + 1;
            _total++;
        }
    }

    public IReadOnlyList<AllocRankEntry> Top(int n = 5, string? namespaceFilter = null)
    {
        lock (_lock)
        {
            var filtered = _counts.Where(kv => NamespaceHelper.StackMatchesFilter(kv.Key, namespaceFilter));
            var total = Math.Max(1, filtered.Sum(kv => kv.Value));
            return filtered
                .OrderByDescending(kv => kv.Value)
                .Take(n)
                .Select(kv => new AllocRankEntry(
                    kv.Key,
                    kv.Value,
                    kv.Value * 100.0 / total))
                .ToList();
        }
    }

    public bool HasData
    {
        get
        {
            lock (_lock)
            {
                return _total > 0;
            }
        }
    }

    private static bool ContainsAllocMarker(string frame) =>
        AllocMarkers.Any(m => frame.Contains(m, StringComparison.Ordinal));
}
