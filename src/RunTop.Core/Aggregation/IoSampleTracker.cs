namespace RunTop.Core.Aggregation;

/// <summary>从 CPU 采样栈中统计 I/O 相关热点（无 EventCounter 时的回退）。</summary>
public sealed class IoSampleTracker
{
    private static readonly string[] IoMarkers =
    [
        "System.IO",
        "System.Net",
        "Socket",
        "FileStream",
        "NetworkStream",
        "PipeStream",
        "Stream.",
        "ReadAsync",
        "WriteAsync",
        "SendAsync",
        "ReceiveAsync",
    ];

    private readonly object _lock = new();
    private readonly Dictionary<string, int> _counts = new();
    private long _total;

    public void RecordStack(IReadOnlyList<string> frames)
    {
        if (!frames.Any(ContainsIoMarker))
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

    public IReadOnlyList<IoRankEntry> Top(int n = 5, string? namespaceFilter = null)
    {
        lock (_lock)
        {
            var filtered = _counts.Where(kv => NamespaceHelper.StackMatchesFilter(kv.Key, namespaceFilter));
            var total = Math.Max(1, filtered.Sum(kv => kv.Value));
            return filtered
                .OrderByDescending(kv => kv.Value)
                .Take(n)
                .Select(kv => new IoRankEntry(
                    kv.Key,
                    kv.Value,
                    kv.Value * 100.0 / total,
                    0,
                    IsRate: false))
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

    private static bool ContainsIoMarker(string frame) =>
        IoMarkers.Any(m => frame.Contains(m, StringComparison.Ordinal));
}
