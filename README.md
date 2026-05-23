# RunTop

**RunTop** 是面向 .NET 8+ 的**非侵入式**运行时实时诊断工具：独立进程通过 Diagnostic Port attach 目标应用，在终端 TUI 中展示 CPU/内存/线程池指标、GC 活动、CPU 采样栈（热路径）、以及启发式优化建议。

> 名称含义：Runtime + Top，类似 `htop` 之于进程列表。

## 特性

- **零代码改动**：无需修改目标程序或注入 Profiler DLL
- **实时 TUI**：指标、GC 时间线、当前采样栈、热路径 Top N、优化提示
- **EventPipe 官方栈**：基于 `Microsoft.Diagnostics.NETCore.Client` + `TraceEvent`
- **深度模式**：可选锁竞争、分配采样（`--deep`）
- **导出**：`.nettrace` 录制、Speedscope JSON 火焰图数据

## 要求

- .NET 8 SDK
- Windows / Linux / macOS（与 .NET 诊断端口一致）
- 目标为 **.NET Core / .NET 5+** 进程（不支持 .NET Framework）
- attach 需与目标进程**同一用户**（一般无需管理员）

## 快速开始

```bash
# 克隆后进入仓库
cd RunTop

# 构建
dotnet build

# 列出可诊断进程
dotnet run --project src/RunTop -- list

# 附加到进程（按名称或 PID）
dotnet run --project src/RunTop -- attach -n MyApp
dotnet run --project src/RunTop -- attach -p 12345

# 深度模式（锁竞争 + 分配事件 + 更多规则）
dotnet run --project src/RunTop -- attach -n MyApp --deep
```

## 安装

| 环境 | 方式 |
|------|------|
| **Windows** | [Releases](https://github.com/typesbb/RunTop/releases) 下载 `runtop-win-x64-v*.zip`，解压运行 `runtop.exe` |
| **Linux / 容器内** | 在**与目标 .NET 应用相同环境**安装 `runtop`，再 `attach -p <pid>` — 见 [docs/INSTALL-LINUX.md](docs/INSTALL-LINUX.md) |

Linux / 容器内一键安装（示例）：

```bash
curl -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.0
runtop list
runtop attach -p 12345
```

> 不提供单独的 RunTop Docker 镜像；请在应用镜像或目标容器里安装二进制。

维护者发版：[docs/PUBLISHING.md](docs/PUBLISHING.md)（tag `v0.1.0` → GitHub Actions 构建 zip + tar.gz）。

```powershell
# 本地打 Windows 包
.\scripts\publish-windows.ps1
```

## 演示样本

在**两个终端**中运行：

**终端 1 — 启动被观测程序：**

```bash
dotnet run --project samples/SampleCpuBound      # 纯 CPU 热点
dotnet run --project samples/RunTop.Sample       # CPU + GC + sync-over-async
dotnet run --project samples/SampleWebApp        # Web：GET /sync、/gc
```

**终端 2 — 附加 RunTop：**

```bash
dotnet run --project src/RunTop -- attach -n SampleCpuBound
# 或
dotnet run --project src/RunTop -- attach -n RunTop.Sample --deep
```

### TUI 快捷键

| 键 | 作用 |
|----|------|
| `T` | 切换查看的线程采样栈 |
| `Q` / `Esc` | 退出 |

## 命令参考

| 命令 | 说明 |
|------|------|
| `runtop list` | 列出已发布诊断端口的 .NET 进程 |
| `runtop attach -p <pid>` | 附加并打开实时面板 |
| `runtop attach -n <name>` | 按进程名附加 |
| `runtop poc -p <pid> [-d 秒]` | Phase 0 验证：采样数、GC 次数、开销、Top 栈 |
| `runtop record -p <pid> -o trace.nettrace [-d 秒]` | 录制 EventPipe 到 `.nettrace` |
| `runtop export speedscope -p <pid> -o profile.json [-d 秒]` | 采集后导出 Speedscope JSON |

### 常用参数

| 参数 | 说明 |
|------|------|
| `-p <pid>` | 目标进程 ID |
| `-n <name>` | 目标进程名（不含 `.exe` 亦可） |
| `-d <秒>` | `poc` / `record` / `export` 持续时间（默认 10） |
| `-o <path>` | 输出文件路径 |
| `--deep` | 启用 GC 分配采样、锁竞争、LOH/锁相关 Insights |
| `--aspnet` | 额外订阅 `Microsoft.AspNetCore.Hosting` 计数器 |
| `--symbols <path>` | 符号搜索路径（PDB） |

## 架构概览

```
目标进程 (.NET Runtime + Diagnostics Server)
        │ EventPipe / IPC
        ▼
RunTop (独立进程)
  ├── EventPipePipeline      ← 读事件流，写入 Channel
  ├── TraceEventParser       ← 解析 GC / Sample / Counter / …
  ├── StateUpdater           ← 更新 RunTopState
  ├── InsightEngine          ← 启发式规则
  └── Spectre.Console TUI
```

核心项目：

| 路径 | 职责 |
|------|------|
| `src/RunTop.Core` | attach、EventPipe、聚合、规则、导出 |
| `src/RunTop` | CLI + TUI（程序集名 `runtop`） |
| `samples/*` | 演示与手动测试 |

## 能力边界（必读）

1. **「当前代码」是 CPU 采样近似**，不是调试器级单步；显示的是最近采样栈的统计热点。
2. **符号**：Release 无 PDB 时栈可能仅为 `Sample (tid …)`；请提供 PDB 或 `--symbols`。
3. **优化提示为启发式**（如 `SYNC_OVER_ASYNC`），需结合代码审查，非编译器确诊。
4. **深度模式有额外开销**，不建议长期在生产高峰开启。

## Insights 规则

| 代码 | 含义 |
|------|------|
| `SYNC_OVER_ASYNC` | 采样栈含 `Task.Wait` / `.Result` 等 |
| `GEN2_PRESSURE` | Gen2 GC 频繁且堆较大 |
| `THREADPOOL_STARVATION` | 线程池队列积压 |
| `LOCK_CONTENTION` | 锁竞争集中（需 `--deep`） |
| `LOH_ALLOC` | 大对象分配过多（需 `--deep`） |
| `BLOCKING_GC` | 多次长暂停 GC |

扩展规则：实现 `RunTop.Core.Insights.IInsightRule`，并注册到 `InsightEngine`。

## 与官方工具对比

| 工具 | RunTop 差异 |
|------|-------------|
| `dotnet-counters` | 同类指标 + **实时采样栈 + Insights** |
| `dotnet-trace` | 我们**边 attach 边展示**，也可 `record` 出同样格式 |
| `dotnet-stack` | 我们是**连续采样**的热路径视图 |
| PerfView | 离线分析更强；RunTop 侧重**开发时实时 TUI** |

## 开发

```bash
dotnet build
dotnet run --project src/RunTop -- poc -n SampleCpuBound -d 8
```

添加新 Insight：在 `src/RunTop.Core/Insights/Rules/` 新建规则类，并在 `InsightEngine` 中注册。

Agent 协作：仓库内 `.cursor/skills/runtop/SKILL.md` 供 Cursor 在修改本项目时加载。

## 许可证

MIT（如未另行指定，以仓库为准）
