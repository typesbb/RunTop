# Install RunTop on Windows

**English** | [简体中文](INSTALL-WINDOWS.md)

## Install from Release (recommended)

1. Open [GitHub Releases](https://github.com/typesbb/RunTop/releases).
2. Download `runtop-win-x64-v*.zip` for the version you need.
3. Extract to a folder, e.g. `C:\Tools\RunTop\`.
4. Run in PowerShell or Command Prompt:

```powershell
.\runtop.exe list
.\runtop.exe attach -p 12345
.\runtop.exe attach -n MyApp
```

Add the folder to your **PATH** if you want `runtop` available everywhere.

## Run from source (development)

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/typesbb/RunTop.git
cd RunTop
dotnet build
dotnet run --project src/RunTop -- list
dotnet run --project src/RunTop -- attach -n MyApp
```

## Notes

| Topic | Notes |
|-------|--------|
| **Permissions** | attach usually requires the **same user** as the target .NET process |
| **Runtime** | **.NET Core / .NET 5+** only (not .NET Framework) |
| **Language** | `--lang zh` / `--lang en` / `--lang auto`; press **`L`** in the TUI to toggle |
| **Deep mode** | `attach --deep` adds overhead; avoid leaving it on in production peaks |

For Linux / containers see [INSTALL-LINUX.en.md](INSTALL-LINUX.en.md).
