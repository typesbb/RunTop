namespace RunTop.Core.Aggregation;

public sealed class IoTracker
{
    private readonly object _lock = new();
    private readonly Dictionary<string, IoCounterState> _counters = new(StringComparer.OrdinalIgnoreCase);

    public void Record(string counterName, double value)
    {
        if (!IoCounterClassifier.IsIoCounter(counterName))
        {
            return;
        }

        var key = IoCounterClassifier.Normalize(counterName);
        lock (_lock)
        {
            if (!_counters.TryGetValue(key, out var state))
            {
                _counters[key] = new IoCounterState(value, DateTimeOffset.UtcNow, 0, value);
                return;
            }

            var now = DateTimeOffset.UtcNow;
            var delta = IoCounterClassifier.IsRateCounter(counterName)
                ? value
                : value >= state.LastValue
                    ? value - state.LastValue
                    : value;

            if (delta > 0)
            {
                state.Accumulated += delta;
            }

            state.LastValue = value;
            state.LastAt = now;
            state.PeakRate = Math.Max(state.PeakRate, IoCounterClassifier.IsRateCounter(counterName) ? value : 0);
        }
    }

    public IReadOnlyList<IoRankEntry> Top(int n = 5)
    {
        lock (_lock)
        {
            var total = _counters.Values.Sum(c => c.Accumulated);
            var denom = Math.Max(1, total);

            return _counters
                .OrderByDescending(kv => kv.Value.Accumulated)
                .ThenByDescending(kv => kv.Value.PeakRate)
                .Take(n)
                .Select(kv => new IoRankEntry(
                    kv.Key,
                    kv.Value.Accumulated,
                    kv.Value.Accumulated * 100.0 / denom,
                    kv.Value.PeakRate,
                    IoCounterClassifier.IsRateCounter(kv.Key)))
                .ToList();
        }
    }

    public bool HasData
    {
        get
        {
            lock (_lock)
            {
                return _counters.Count > 0;
            }
        }
    }

    private sealed class IoCounterState(double lastValue, DateTimeOffset lastAt, double accumulated, double peakRate)
    {
        public double LastValue { get; set; } = lastValue;
        public DateTimeOffset LastAt { get; set; } = lastAt;
        public double Accumulated { get; set; } = accumulated;
        public double PeakRate { get; set; } = peakRate;
    }
}

public sealed record IoRankEntry(string Name, double Total, double Percent, double PeakRate, bool IsRate);

internal static class IoCounterClassifier
{
    private static readonly string[] IoFragments =
    [
        "bytes-read",
        "bytes-written",
        "bytes-read-per-second",
        "bytes-written-per-second",
        "read-bytes",
        "write-bytes",
        "io-bytes",
        "network-byte",
        "http-requests-queue",
        "requests-queue",
        "current-up",
        "total-bytes",
        "bytes-sent",
        "bytes-received",
        "bytes-transferred",
    ];

    public static bool IsIoCounter(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        if (name.Contains("alloc", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("gc-", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("cpu", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("threadpool", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (name.Contains("request", StringComparison.OrdinalIgnoreCase) &&
            !name.Contains("byte", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return IoFragments.Any(f => name.Contains(f, StringComparison.OrdinalIgnoreCase)) ||
               (name.Contains("byte", StringComparison.OrdinalIgnoreCase) &&
                (name.Contains("read", StringComparison.OrdinalIgnoreCase) ||
                 name.Contains("write", StringComparison.OrdinalIgnoreCase)));
    }

    public static bool IsRateCounter(string name) =>
        name.Contains("per-second", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("rate", StringComparison.OrdinalIgnoreCase) ||
        name.Contains("rps", StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string name)
    {
        var slash = name.LastIndexOf('/');
        if (slash >= 0 && slash < name.Length - 1)
        {
            name = name[(slash + 1)..];
        }

        return name;
    }
}
