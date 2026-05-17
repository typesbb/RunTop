namespace RunTop.Core.Pipeline;

public enum MonitorEventKind
{
    Raw,
    Sample,
    GcStart,
    GcEnd,
    GcHeapStats,
    Counter,
    Contention,
    Allocation,
}

public sealed record MonitorEvent(
    MonitorEventKind Kind,
    DateTimeOffset Timestamp,
    object Payload);

public sealed record SamplePayload(int ThreadId, IReadOnlyList<string> Frames);

public sealed record GcStartPayload(int Depth, string Reason, bool IsBackground);

public sealed record GcEndPayload(int Depth);

public sealed record GcHeapStatsPayload(long Gen2Bytes);

public sealed record CounterPayload(string Name, double Value);

public sealed record ContentionPayload(double DurationMs, string? StackHint);

public sealed record AllocationPayload(string TypeName, long Size, IReadOnlyList<string>? Frames = null);
