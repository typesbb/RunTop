# RunTop

**English** | [简体中文](README.md) · [Documentation languages](docs/LANGUAGES.md)

**RunTop** is a **non-invasive** real-time diagnostics tool for **.NET 8+**: a standalone process attaches to your app via the Diagnostic Port and shows CPU/memory/thread-pool metrics, GC activity, CPU sample stacks (hot paths), and heuristic optimization hints in a terminal TUI.

> Name: **Runtime** + **Top**, like `htop` for processes.

## Features

- **No code changes** — no profiler DLL injection
- **Live TUI** — metrics, GC timeline, current sample stack, hot-path Top N, insights
- **Official EventPipe stack** — `Microsoft.Diagnostics.NETCore.Client` + TraceEvent
- **Deep mode** — optional lock contention and allocation sampling (`--deep`)
- **Export** — `.nettrace` recording, Speedscope JSON flame graph data

## Requirements

- .NET 8 SDK (to build from source)
- Windows / Linux / macOS (same Diagnostic Port support as .NET)
- Target: **.NET Core / .NET 5+** (not .NET Framework)
- attach: same user as the target process (admin usually not required)

## Quick start

```bash
git clone https://github.com/typesbb/RunTop.git
cd RunTop
dotnet build

dotnet run --project src/RunTop -- list
dotnet run --project src/RunTop -- attach -n MyApp
dotnet run --project src/RunTop -- attach -p 12345
dotnet run --project src/RunTop -- attach -n MyApp --deep
```

## Install

| Platform | Guide |
|----------|--------|
| **Windows** | [docs/INSTALL-WINDOWS.en.md](docs/INSTALL-WINDOWS.en.md) |
| **Linux / containers** | [docs/INSTALL-LINUX.en.md](docs/INSTALL-LINUX.en.md) |

Linux one-liner (example):

```bash
curl --http1.1 -fsSL https://raw.githubusercontent.com/typesbb/RunTop/master/scripts/install.sh | bash -s -- -v 0.1.3
runtop list
runtop attach -p 12345
```

> There is no standalone RunTop Docker image — install the binary in your app image or on the host where the target process runs.

**UI language**: `--lang zh` / `--lang en` / `--lang auto`; press **`L`** in the TUI to toggle.

## Samples

**Terminal 1 — target app:**

```bash
dotnet run --project samples/SampleCpuBound
dotnet run --project samples/RunTop.Sample
dotnet run --project samples/SampleWebApp
```

**Terminal 2 — RunTop:**

```bash
dotnet run --project src/RunTop -- attach -n SampleCpuBound
dotnet run --project src/RunTop -- attach -n RunTop.Sample --deep
```

### TUI keys

| Key | Action |
|-----|--------|
| `T` | Cycle thread sample stack |
| `L` | Toggle UI language (zh / en) |
| `Q` / `Esc` | Quit |

## Commands

| Command | Description |
|---------|-------------|
| `runtop list` | List .NET processes with a diagnostic port |
| `runtop attach -p <pid>` | Attach and open live dashboard |
| `runtop attach -n <name>` | Attach by process name |
| `runtop poc -p <pid> [-d sec]` | Quick validation: samples, GC count, overhead, top stack |
| `runtop record -p <pid> -o trace.nettrace [-d sec]` | Record EventPipe to `.nettrace` |
| `runtop export speedscope -p <pid> -o profile.json [-d sec]` | Export Speedscope JSON |

### Common options

| Option | Description |
|--------|-------------|
| `-p <pid>` | Target process ID |
| `-n <name>` | Target process name |
| `-d <sec>` | Duration for `poc` / `record` / `export` (default 10) |
| `-o <path>` | Output file path |
| `--deep` | Allocation sampling, lock contention, extra insights |
| `--aspnet` | Subscribe to `Microsoft.AspNetCore.Hosting` counters |
| `--symbols <path>` | Symbol search path (PDB) |
| `--lang <auto\|zh\|en>` | UI language (default `auto`) |

## Architecture

```
Target (.NET Runtime + Diagnostics Server)
        │ EventPipe / IPC
        ▼
RunTop
  ├── EventPipePipeline
  ├── TraceEventParser
  ├── StateUpdater
  ├── InsightEngine
  └── Spectre.Console TUI
```

| Path | Role |
|------|------|
| `src/RunTop.Core` | attach, EventPipe, aggregation, rules, export |
| `src/RunTop` | CLI + TUI (`runtop` assembly) |
| `samples/*` | demos and manual tests |

## Limitations

1. **“Current code”** is approximate from CPU sampling, not debugger single-stepping.
2. **Symbols**: without PDB, stacks may show only `Sample (tid …)`; use PDB or `--symbols`.
3. **Insights are heuristic** (e.g. `SYNC_OVER_ASYNC`) — verify in code review.
4. **Deep mode** adds overhead — avoid long production peaks.

## Insight codes

| Code | Meaning |
|------|---------|
| `SYNC_OVER_ASYNC` | Stack includes `Task.Wait` / `.Result` |
| `GEN2_PRESSURE` | Frequent Gen2 GC with large heap |
| `THREADPOOL_STARVATION` | Thread pool queue backlog |
| `LOCK_CONTENTION` | Lock contention (needs `--deep`) |
| `LOH_ALLOC` | Large object allocations (needs `--deep`) |
| `BLOCKING_GC` | Repeated long GC pauses |

Extend: implement `RunTop.Core.Insights.IInsightRule` and register in `InsightEngine`.

## Compared to official tools

| Tool | RunTop |
|------|--------|
| `dotnet-counters` | Similar metrics + **live stacks + insights** |
| `dotnet-trace` | **Live attach + display**, plus `record` |
| `dotnet-stack` | **Continuous sampling** hot-path view |
| PerfView | Stronger offline analysis; RunTop focuses on **live dev TUI** |

## Development

```bash
dotnet build
dotnet run --project src/RunTop -- poc -n SampleCpuBound -d 8
```

## License

MIT (see repository if not specified otherwise).
