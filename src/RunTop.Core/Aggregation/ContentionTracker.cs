namespace RunTop.Core.Aggregation;

public sealed class ContentionTracker
{
    private readonly object _lock = new();
    private readonly Dictionary<string, int> _byStack = new();
    private int _total;
    private double _maxDurationMs;

    public void Record(double durationMs, string? stackHint)
    {
        var key = string.IsNullOrWhiteSpace(stackHint) ? "(unknown)" : stackHint;
        lock (_lock)
        {
            _total++;
            _maxDurationMs = Math.Max(_maxDurationMs, durationMs);
            _byStack.TryGetValue(key, out var c);
            _byStack[key] = c + 1;
        }
    }

    public int Total
    {
        get
        {
            lock (_lock)
            {
                return _total;
            }
        }
    }

    public double MaxDurationMs
    {
        get
        {
            lock (_lock)
            {
                return _maxDurationMs;
            }
        }
    }

    public IReadOnlyList<(string Stack, int Count)> Top(int n = 3)
    {
        lock (_lock)
        {
            return _byStack
                .OrderByDescending(kv => kv.Value)
                .Take(n)
                .Select(kv => (kv.Key, kv.Value))
                .ToList();
        }
    }
}
