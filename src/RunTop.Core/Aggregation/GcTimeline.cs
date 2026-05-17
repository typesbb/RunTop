namespace RunTop.Core.Aggregation;

public sealed class GcTimeline
{
    private readonly object _lock = new();
    private readonly Queue<GcRecord> _history = new();
    private const int MaxHistory = 40;

    public string Phase { get; private set; } = "Idle";
    public int CollectionCount { get; private set; }
    public double LastPauseMs { get; private set; }
    public string? LastReason { get; private set; }
    public int Gen2SizeKb { get; private set; }

    public void OnGcStart(int generation, string reason, bool isBackground)
    {
        lock (_lock)
        {
            Phase = isBackground ? $"BG Gen{generation}" : $"Blocking Gen{generation}";
            LastReason = reason;
            _pendingStart = DateTimeOffset.UtcNow;
            _pendingGen = generation;
        }
    }

    private DateTimeOffset? _pendingStart;
    private int _pendingGen;

    public void OnGcEnd(int generation)
    {
        lock (_lock)
        {
            var pause = _pendingStart.HasValue
                ? (DateTimeOffset.UtcNow - _pendingStart.Value).TotalMilliseconds
                : 0;
            LastPauseMs = pause;
            Phase = "Idle";
            CollectionCount++;
            _history.Enqueue(new GcRecord(DateTimeOffset.UtcNow, generation, pause, LastReason ?? ""));
            while (_history.Count > MaxHistory)
            {
                _history.Dequeue();
            }
        }
    }

    public void OnHeapStats(long gen2Bytes)
    {
        lock (_lock)
        {
            Gen2SizeKb = (int)(gen2Bytes / 1024);
        }
    }

    public IReadOnlyList<GcRecord> Snapshot()
    {
        lock (_lock)
        {
            return _history.ToList();
        }
    }
}

public sealed record GcRecord(DateTimeOffset At, int Generation, double PauseMs, string Reason);
