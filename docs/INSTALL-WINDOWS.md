# Windows 安装 RunTop

[English](INSTALL-WINDOWS.en.md) | **简体中文**

## 从 Release 安装（推荐）

1. 打开 [GitHub Releases](https://github.com/typesbb/RunTop/releases)。
2. 下载 `runtop-win-x64-v*.zip`（版本号与 Release 一致）。
3. 解压到任意目录，例如 `C:\Tools\RunTop\`。
4. 在 PowerShell 或命令提示符中运行：

```powershell
.\runtop.exe list
.\runtop.exe attach -p 12345
.\runtop.exe attach -n MyApp
```

可将解压目录加入系统 **PATH**，以便任意位置执行 `runtop`。

## 从源码运行（开发）

需安装 [.NET 8 SDK](https://dotnet.microsoft.com/download)。

```powershell
git clone https://github.com/typesbb/RunTop.git
cd RunTop
dotnet build
dotnet run --project src/RunTop -- list
dotnet run --project src/RunTop -- attach -n MyApp
```

## 使用注意

| 场景 | 说明 |
|------|------|
| **权限** | attach 通常需与目标 .NET 进程**同一用户** |
| **目标运行时** | 仅支持 **.NET Core / .NET 5+**（不支持 .NET Framework） |
| **语言** | `--lang zh` / `--lang en` / `--lang auto`；TUI 中按 **`L`** 切换 |
| **深度模式** | `attach --deep` 开销更大，不宜长期在生产高峰使用 |

Linux / 容器安装见 [INSTALL-LINUX.md](INSTALL-LINUX.md)。
