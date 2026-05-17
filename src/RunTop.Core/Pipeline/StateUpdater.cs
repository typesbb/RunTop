using RunTop.Core.Models;

namespace RunTop.Core.Pipeline;

public static class StateUpdater
{
    public static void Apply(RunTopState state, MonitorEvent monitorEvent)
    {
        switch (monitorEvent.Kind)
        {
            case MonitorEventKind.Sample when monitorEvent.Payload is SamplePayload sample:
                state.ParsedEvents++;
                state.TotalSamples++;
                state.HotPaths.RecordStack(sample.Frames);
                state.Threads.Record(sample.ThreadId, sample.Frames);
                state.IoSamples.RecordStack(sample.Frames);
                state.AllocSamples.RecordStack(sample.Frames);
                break;

            case MonitorEventKind.GcStart when monitorEvent.Payload is GcStartPayload gcStart:
                state.ParsedEvents++;
                state.Gc.OnGcStart(gcStart.Depth, gcStart.Reason, gcStart.IsBackground);
                break;

            case MonitorEventKind.GcEnd when monitorEvent.Payload is GcEndPayload gcEnd:
                state.ParsedEvents++;
                state.Gc.OnGcEnd(gcEnd.Depth);
                break;

            case MonitorEventKind.GcHeapStats when monitorEvent.Payload is GcHeapStatsPayload heap:
                state.ParsedEvents++;
                state.Gc.OnHeapStats(heap.Gen2Bytes);
                break;

            case MonitorEventKind.Counter when monitorEvent.Payload is CounterPayload counter:
                state.ParsedEvents++;
                state.Counters.SetFromEventPipe(counter.Name, counter.Value);
                state.Io.Record(counter.Name, counter.Value);
                if (counter.Name.Contains("alloc", StringComparison.OrdinalIgnoreCase))
                {
                    state.Allocation.Record($"counter:{counter.Name}", (long)Math.Max(0, counter.Value));
                }

                break;

            case MonitorEventKind.Contention when monitorEvent.Payload is ContentionPayload contention:
                state.ParsedEvents++;
                state.Contention.Record(contention.DurationMs, contention.StackHint);
                break;

            case MonitorEventKind.Allocation when monitorEvent.Payload is AllocationPayload alloc:
                state.ParsedEvents++;
                state.Allocation.Record(alloc.TypeName, alloc.Size, alloc.Frames);
                break;
        }

        state.LastUpdate = monitorEvent.Timestamp;
    }
}
