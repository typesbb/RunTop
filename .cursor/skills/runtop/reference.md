# RunTop 架构参考

## 数据流

```
DiagnosticsClient(pid)
  → EventPipeSession (providers + stackwalk)
  → EventPipeEventSource.Process()  [后台线程]
  → TraceEventParser.TryParse → MonitorEvent
  → Channel<MonitorEvent> (DropOldest 16k)
  → RunConsumerAsync → StateUpdater.Apply(RunTopState)
  → InsightEngine (每秒) → TUI 刷新 (400ms)
```

## EventPipe Providers（默认）

| Provider | 用途 |
|----------|------|
| `Microsoft-Windows-DotNETRuntime` | GC、线程池（deep: Contention、Allocation） |
| `Microsoft-DotNETCore-SampleProfiler` | CPU Sample |
| `System.Runtime` | EventCounters |
| `Microsoft.AspNetCore.Hosting` | 可选 `--aspnet` |

## RunTopState 聚合器

- `CounterSnapshot` — EventCounter 名值
- `GcTimeline` — GC 阶段、历史、Gen2 大小
- `HotPathAggregator` — 栈字符串 → 计数
- `ThreadStackTracker` — 每线程最新采样栈
- `ContentionTracker` / `AllocationTracker` — 仅 deep 模式有数据

## NuGet

- `Microsoft.Diagnostics.NETCore.Client` (≥ 0.2.607501) — `EventPipeSessionConfiguration`
- `Microsoft.Diagnostics.Tracing.TraceEvent` — `EventPipeEventSource`
- `Spectre.Console` — 仅 RunTop 项目

## 已知限制

- `GetPublishedProcesses()` 返回 `IEnumerable<int>`（PID），进程名需 `Process.GetProcessById`
- 实时栈依赖 stackwalk + PDB；无符号时降级为 `Sample (tid n)`
- 同一进程多 EventPipe 会话：record 与 attach 可同时开，注意开销
