using System.Diagnostics;
using RunTop.Core.Models;

namespace RunTop.Core.Attach;

public sealed record PocResult(
    int ProcessId,
    TimeSpan Duration,
    long TotalSamples,
    int GcEvents,
    double AnalyzerCpuPercent,
    IReadOnlyList<(string Stack, int Count, double Percent)> TopStacks);

public static class PocRunner
{
    public static async Task<PocResult> RunAsync(
        int processId,
        TimeSpan duration,
        MonitorOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= MonitorOptions.Default;
        var analyzer = Process.GetCurrentProcess();
        var cpuBefore = analyzer.TotalProcessorTime;

        await using var monitor = new RunTopMonitor(processId, options);
        await monitor.StartAsync(cancellationToken);

        await Task.Delay(duration, cancellationToken);

        var cpuAfter = analyzer.TotalProcessorTime;
        var cpuUsedMs = (cpuAfter - cpuBefore).TotalMilliseconds;
        var analyzerCpuPercent = duration.TotalMilliseconds > 0
            ? cpuUsedMs / (Environment.ProcessorCount * duration.TotalMilliseconds) * 100.0
            : 0;

        var state = monitor.State;
        var top = state.HotPaths.Top(5)
            .Select(h => (h.Stack, h.Samples, h.Percent))
            .ToList();

        return new PocResult(
            processId,
            duration,
            state.TotalSamples,
            state.Gc.Snapshot().Count,
            analyzerCpuPercent,
            top);
    }
}
