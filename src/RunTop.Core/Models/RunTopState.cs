using RunTop.Core.Aggregation;

namespace RunTop.Core.Models;

public sealed class RunTopState
{
    public int TargetProcessId { get; init; }
    public string TargetProcessName { get; set; } = "";
    public DateTimeOffset AttachedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastUpdate { get; set; } = DateTimeOffset.UtcNow;

    public CounterSnapshot Counters { get; } = new();
    public GcTimeline Gc { get; } = new();
    public HotPathAggregator HotPaths { get; } = new();
    public ThreadStackTracker Threads { get; } = new();
    public ContentionTracker Contention { get; } = new();
    public AllocationTracker Allocation { get; } = new();
    public IoTracker Io { get; } = new();
    public IoSampleTracker IoSamples { get; } = new();
    public AllocSampleTracker AllocSamples { get; } = new();
    public InsightList Insights { get; } = new();

    public MonitorOptions Options { get; init; } = MonitorOptions.Default;

    /// <summary>命名空间过滤（匹配栈帧/类型名，不区分大小写）。</summary>
    public string? NamespaceFilter { get; set; }

    /// <summary>按 N 进入编辑时的输入缓冲。</summary>
    public string NamespaceInputBuffer { get; set; } = "";

    public bool IsEditingNamespaceFilter { get; set; }

    public long TotalSamples { get; set; }
    public long RawEventsSeen { get; set; }
    public long ParsedEvents { get; set; }
    public string? Error { get; set; }
    public string? Warning { get; set; }
    public bool IsConnected { get; set; }
}

public sealed class CounterSnapshot
{
    private readonly Dictionary<string, double> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> _eventPipeUpdatedAt = new(StringComparer.OrdinalIgnoreCase);

    public void SetFromEventPipe(string name, double value)
    {
        _values[name] = value;
        _eventPipeUpdatedAt[name] = DateTimeOffset.UtcNow;
    }

    public void SetFromPoller(string name, double value)
    {
        _values[name] = value;
    }

    public void Set(string name, double value) => SetFromEventPipe(name, value);

    public double Get(string name, double defaultValue = 0) =>
        _values.TryGetValue(name, out var v) ? v : defaultValue;

    public bool IsFresh(string name, TimeSpan maxAge)
    {
        if (!_eventPipeUpdatedAt.TryGetValue(name, out var at))
        {
            return false;
        }

        return DateTimeOffset.UtcNow - at <= maxAge;
    }

    public bool HasAnyEventPipeCounter => _eventPipeUpdatedAt.Count > 0;

    public IReadOnlyDictionary<string, double> All => _values;
}

public sealed class InsightList
{
    private readonly List<InsightItem> _items = [];
    private readonly object _lock = new();

    public void Replace(IEnumerable<InsightItem> items)
    {
        lock (_lock)
        {
            _items.Clear();
            _items.AddRange(items);
        }
    }

    public IReadOnlyList<InsightItem> Snapshot()
    {
        lock (_lock)
        {
            return _items.ToList();
        }
    }
}

public sealed record InsightItem(string Severity, string Code, string Message);
