using RunTop.Core.Models;
using RunTop.Core.Pipeline;

namespace RunTop.Core.Sessions;

/// <summary>CPU 采样会话：SampleProfiler 事件驱动热路径与线程栈跟踪。</summary>
public static class CpuSampleSession
{
    public static void Apply(RunTopState state, SamplePayload payload)
    {
        state.TotalSamples++;
        state.HotPaths.RecordStack(payload.Frames);
        state.Threads.Record(payload.ThreadId, payload.Frames);
    }
}
