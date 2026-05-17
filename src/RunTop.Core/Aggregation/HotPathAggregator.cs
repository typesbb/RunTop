namespace RunTop.Core.Aggregation;

public sealed class HotPathAggregator
{
    private readonly object _lock = new();
    private readonly Dictionary<string, int> _counts = new();
    private long _total;

    public void RecordStack(IReadOnlyList<string> frames)
    {
        if (frames.Count == 0)
        {
            return;
        }

        var key = string.Join(" <- ", frames.Take(12));
        lock (_lock)
        {
            _counts.TryGetValue(key, out var c);
            _counts[key] = c + 1;
            _total++;
        }
    }

    public IReadOnlyList<HotPathEntry> Top(int n = 10, string? namespaceFilter = null)
    {
        lock (_lock)
        {
            var filtered = FilterEntries(namespaceFilter);
            var total = Math.Max(1, filtered.Sum(kv => kv.Value));
            return filtered
                .OrderByDescending(kv => kv.Value)
                .Take(n)
                .Select(kv => new HotPathEntry(kv.Key, kv.Value, kv.Value * 100.0 / total))
                .ToList();
        }
    }

    public IReadOnlyList<NamespaceRankEntry> TopNamespaces(int n = 5, string? namespaceFilter = null)
    {
        lock (_lock)
        {
            var byNs = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var (stack, count) in FilterEntries(namespaceFilter))
            {
                var leaf = stack.Split(" <- ", 2, StringSplitOptions.None)[0];
                var ns = NamespaceHelper.ExtractNamespace(leaf) ?? "(global)";
                byNs.TryGetValue(ns, out var c);
                byNs[ns] = c + count;
            }

            var total = Math.Max(1, byNs.Values.Sum());
            return byNs
                .OrderByDescending(kv => kv.Value)
                .Take(n)
                .Select(kv => new NamespaceRankEntry(kv.Key, kv.Value, kv.Value * 100.0 / total))
                .ToList();
        }
    }

    public long TotalSamples
    {
        get
        {
            lock (_lock)
            {
                return _total;
            }
        }
    }

    private IEnumerable<KeyValuePair<string, int>> FilterEntries(string? namespaceFilter)
    {
        foreach (var kv in _counts)
        {
            if (NamespaceHelper.StackMatchesFilter(kv.Key, namespaceFilter))
            {
                yield return kv;
            }
        }
    }
}

public sealed record HotPathEntry(string Stack, int Samples, double Percent);

public sealed record NamespaceRankEntry(string Namespace, int Samples, double Percent);
