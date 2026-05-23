---
name: runtop
description: >-
  Develop and extend RunTop, a non-invasive .NET 8+ runtime diagnostics TUI
  (EventPipe, DiagnosticsClient, TraceEvent). Use when working in the RunTop
  repository, adding attach/export/insight features, fixing EventPipe parsing,
  or when the user mentions RunTop, runtop CLI, or .NET real-time profiling TUI.
---

# RunTop 开发技能

## 项目是什么

RunTop：独立进程 attach 目标 .NET 应用，TUI 实时显示指标 / GC / CPU 采样栈 / 热路径 / Insights。不修改目标程序。

## 仓库结构

```
src/RunTop.Core/     # 核心库（无 UI）
  Attach/             # RunTopMonitor, ProcessResolver, PocRunner
  Pipeline/           # EventPipePipeline, Channel, StateUpdater
  Sessions/           # EventPipeProviderFactory, TraceEventParser, *Session
  Aggregation/        # HotPathAggregator, GcTimeline, ThreadStackTracker, …
  Insights/Rules/     # IInsightRule 实现
  Export/             # NettraceRecorder, SpeedscopeExporter
  Symbols/            # SymbolResolver
src/RunTop/           # CLI + Spectre TUI（AssemblyName: runtop）
samples/              # SampleCpuBound, RunTop.Sample, SampleWebApp
```

## 技术约束

- 仅 **.NET Core / .NET 5+** 目标；用 `DiagnosticsClient` + `EventPipe`，不要 ICorProfiler。
- EventPipe 会话带栈：`StartEventPipeSessionAsync(EventPipeSessionConfiguration)`，`requestStackwalk: true`。
- 事件解析集中在 `Sessions/TraceEventParser.cs`；状态写入 `Pipeline/StateUpdater.cs`。
- 新 Insights：实现 `IInsightRule`，在 `Insights/InsightEngine.cs` 注册；深度模式专属规则需检查 `state.Options.DeepMode`。
- **不要**承诺调试器级“当前行”；文案写“采样栈 / 热路径”。

## 常用命令

```bash
dotnet build
dotnet run --project src/RunTop -- list
dotnet run --project src/RunTop -- attach -n SampleCpuBound
dotnet run --project src/RunTop -- attach -p <pid> --deep
dotnet run --project src/RunTop -- poc -n SampleCpuBound -d 10
dotnet run --project src/RunTop -- record -p <pid> -o out.nettrace -d 30
dotnet run --project src/RunTop -- export speedscope -p <pid> -o out.json -d 20
```

## 修改检查清单

- [ ] `dotnet build` 通过
- [ ] 新 EventPipe 提供方在 `EventPipeProviderFactory` 与 `TraceEventParser` 同步
- [ ] Channel 消费者不阻塞 `source.Process()` 线程（仅 `TryWrite`）
- [ ] TUI 文案与 README 能力边界一致
- [ ] 未编辑用户附带的 plan 文件（若存在）

## 扩展指南

| 任务 | 改哪里 |
|------|--------|
| 新 CLI 子命令 | `src/RunTop/Program.cs` + 必要时 Core 服务类 |
| 新实时指标 | `TraceEventParser` + `StateUpdater` + `DashboardRenderer` |
| 新 Insight | `Insights/Rules/*.cs` + `InsightEngine` |
| 新导出格式 | `Export/` + `Program.cs` 子命令 |
| 符号/栈质量 | `Symbols/SymbolResolver.cs`，PDB 路径 `MonitorOptions.SymbolPaths` |

## 参考

- 用户文档（中/英）：[README.md](../../../README.md)、[README.en.md](../../../README.en.md)
- 安装：[docs/INSTALL-LINUX.md](../../../docs/INSTALL-LINUX.md)、[docs/INSTALL-WINDOWS.md](../../../docs/INSTALL-WINDOWS.md)
- 架构细节：[reference.md](reference.md)

## 发布（不进入公开仓库）

- 维护者打包脚本与发版说明在 **`maintainer/`**（已加入 `.gitignore`，仅本地保留）。
- 公开仓库保留 [`.github/workflows/release.yml`](../../../.github/workflows/release.yml) 供 tag 触发 CI；**不要**在 `docs/` 或 `README` 中写发版流程。
