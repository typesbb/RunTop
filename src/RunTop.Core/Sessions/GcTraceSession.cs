using RunTop.Core.Models;
using RunTop.Core.Pipeline;

namespace RunTop.Core.Sessions;

/// <summary>GC 跟踪会话：GCStart/GCEnd/GCHeapStats 事件聚合到 <see cref="Aggregation.GcTimeline"/>。</summary>
public static class GcTraceSession
{
    public static void ApplyGcStart(RunTopState state, GcStartPayload payload) =>
        state.Gc.OnGcStart(payload.Depth, payload.Reason, payload.IsBackground);

    public static void ApplyGcEnd(RunTopState state, GcEndPayload payload) =>
        state.Gc.OnGcEnd(payload.Depth);

    public static void ApplyHeapStats(RunTopState state, GcHeapStatsPayload payload) =>
        state.Gc.OnHeapStats(payload.Gen2Bytes);
}
