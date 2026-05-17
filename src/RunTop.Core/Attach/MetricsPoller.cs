using System.Diagnostics;
using RunTop.Core.Models;

namespace RunTop.Core.Attach;

/// <summary>
/// 合并 EventCounter 与进程 API：EventPipe 值优先，超时后用进程采样回退。
/// </summary>
public sealed class MetricsPoller
{
    private static readonly TimeSpan EventCounterStaleAfter = TimeSpan.FromSeconds(3);

    private DateTimeOffset _lastSampleAt;
    private TimeSpan _lastCpuTime;
    private bool _hasBaseline;

    public void Refresh(RunTopState state, int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            process.Refresh();

            var now = DateTimeOffset.UtcNow;
            ApplyProcessFallback(state, process, now);
        }
        catch
        {
            // 目标进程可能已退出
        }
    }

    private void ApplyProcessFallback(RunTopState state, Process process, DateTimeOffset now)
    {
        var workingSet = (double)process.WorkingSet64;
        var privateBytes = (double)process.PrivateMemorySize64;

        if (!IsEventCounterFresh(state, "working-set"))
        {
            state.Counters.SetFromPoller("working-set", workingSet);
        }

        if (!IsEventCounterFresh(state, "private-bytes"))
        {
            state.Counters.SetFromPoller("private-bytes", privateBytes);
        }

        var cpu = process.TotalProcessorTime;
        if (_hasBaseline)
        {
            var elapsed = (now - _lastSampleAt).TotalMilliseconds;
            if (elapsed > 100 && !IsEventCounterFresh(state, "cpu-usage"))
            {
                var cpuDeltaMs = (cpu - _lastCpuTime).TotalMilliseconds;
                var cpuPercent = cpuDeltaMs / (elapsed * Environment.ProcessorCount) * 100.0;
                state.Counters.SetFromPoller("cpu-usage", Math.Clamp(cpuPercent, 0, 100));
            }
        }

        _lastSampleAt = now;
        _lastCpuTime = cpu;
        _hasBaseline = true;
    }

    private static bool IsEventCounterFresh(RunTopState state, string name) =>
        state.Counters.IsFresh(name, EventCounterStaleAfter);
}
