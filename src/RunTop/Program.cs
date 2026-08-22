using RunTop.Core.Attach;
using RunTop.Core.Aggregation;
using RunTop.Core.Export;
using RunTop.Core.Localization;
using RunTop.Core.Models;
using RunTop.Ui;
using Spectre.Console;

ApplyCultureFromArgs(args);

if (args.Length > 0 && args[0] is "-V" or "--version" or "version")
{
    var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
    var display = version is null ? "0.0.0" : $"{version.Major}.{version.Minor}.{version.Build}";
    AnsiConsole.WriteLine($"runtop {display}");
    return 0;
}

if (args.Length == 0 || args[0] is "-h" or "--help" or "help")
{
    PrintHelp();
    return 0;
}

try
{
    return args[0].ToLowerInvariant() switch
    {
        "attach" => await RunAttachAsync(args[1..]),
        "launch" => await RunLaunchAsync(args[1..]),
        "list" => RunList(),
        "poc" => await RunPocAsync(args[1..]),
        "record" => await RunRecordAsync(args[1..]),
        "export" => await RunExportAsync(args[1..]),
        _ => Unknown(args[0]),
    };
}
catch (Exception ex)
{
    AnsiConsole.MarkupLine($"[red]{Markup.Escape(Loc.T("Error_Generic", ex.Message))}[/]");
    return 1;
}

static void ApplyCultureFromArgs(string[] args)
{
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (args[i] is "--lang" or "-l")
        {
            Loc.ApplyLanguage(args[i + 1]);
            return;
        }
    }

    Loc.ApplyLanguage(null);
}

static int Unknown(string cmd)
{
    AnsiConsole.MarkupLine($"[red]{Markup.Escape(Loc.T("Error_UnknownCommand", cmd))}[/]");
    PrintHelp();
    return 1;
}

static void PrintHelp()
{
    AnsiConsole.Write(new FigletText("RunTop").Color(Color.Cyan1));
    AnsiConsole.MarkupLine($"[grey]{Loc.T("Help_Tagline")}[/]");
    AnsiConsole.WriteLine();
    AnsiConsole.MarkupLine($"[bold]{Loc.T("Help_Usage")}[/]");
    AnsiConsole.MarkupLine("  [cyan]runtop list[/]");
    AnsiConsole.MarkupLine(
        "  [cyan]runtop attach -p <pid>[/] " +
        Markup.Escape("[-n name] [--ns filter] [--deep] [--no-alloc] [--aspnet] [--symbols path] [--lang zh|en]"));
    AnsiConsole.MarkupLine(Loc.T("Help_Launch"));
    AnsiConsole.MarkupLine("  [cyan]runtop poc -p <pid>[/] " + Markup.Escape("[-d sec] [--deep]"));
    AnsiConsole.MarkupLine("  [cyan]runtop record -p <pid> -o file.nettrace[/] " + Markup.Escape("[-d sec]"));
    AnsiConsole.MarkupLine("  [cyan]runtop export speedscope -p <pid> -o out.json[/] " + Markup.Escape("[-d sec]"));
    AnsiConsole.MarkupLine("");
    AnsiConsole.MarkupLine(Loc.T("Help_Keys"));
}

static int RunList()
{
    AnsiConsole.MarkupLine($"[bold]{Loc.T("List_Title")}[/]");
    var table = new Table();
    table.AddColumn(Loc.T("List_Pid"));
    table.AddColumn(Loc.T("List_Name"));

    foreach (var pid in Microsoft.Diagnostics.NETCore.Client.DiagnosticsClient.GetPublishedProcesses().OrderBy(x => x))
    {
        table.AddRow(pid.ToString(), Markup.Escape(ProcessResolver.GetProcessName(pid)));
    }

    AnsiConsole.Write(table);
    return 0;
}

static async Task<int> RunLaunchAsync(string[] args)
{
    var parsed = ParseTargetArgs(args);
    if (string.IsNullOrWhiteSpace(parsed.ProjectPath) && string.IsNullOrWhiteSpace(parsed.ExecutablePath))
    {
        throw new ArgumentException(Loc.T("Launch_NeedTarget"));
    }

    var options = BuildOptions(parsed);
    AnsiConsole.MarkupLine($"[grey]{Loc.T("Launch_Starting")}[/]");

    var launched = await ProcessLauncher.LaunchAsync(
        parsed.ProjectPath,
        parsed.ExecutablePath,
        parsed.AppArguments,
        parsed.WorkingDirectory,
        noWait: false);

    return await RunAttachSessionAsync(launched.Process.Id, options, disposeLaunched: true, launched);
}

static async Task<int> RunAttachAsync(string[] args)
{
    var parsed = ParseTargetArgs(args);
    var processId = ProcessResolver.ResolveProcessId(parsed.Pid, parsed.Name);
    var options = BuildOptions(parsed);

    if (processId == Environment.ProcessId)
    {
        AnsiConsole.MarkupLine($"[yellow]{Loc.T("Warn_SelfAttachShort")}[/]");
    }

    return await RunAttachSessionAsync(processId, options, disposeLaunched: false, launched: null);
}

static async Task<int> RunAttachSessionAsync(
    int processId,
    MonitorOptions options,
    bool disposeLaunched,
    LaunchedProcess? launched)
{
    var deepSuffix = options.DeepMode ? Loc.T("Attach_DeepMode") : "";
    AnsiConsole.MarkupLine($"[grey]{Loc.T("Attach_Connecting", processId)}[/]{deepSuffix}");

    await using var monitor = new RunTopMonitor(processId, options);
    await monitor.StartAsync();

    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    try
    {
        await AnsiConsole.Live(DashboardRenderer.Build(monitor))
            .AutoClear(false)
            .Overflow(VerticalOverflow.Crop)
            .StartAsync(async ctx =>
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    ctx.UpdateTarget(DashboardRenderer.Build(monitor));
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(intercept: true);
                        if (key.Key is ConsoleKey.Q or ConsoleKey.Escape)
                        {
                            cts.Cancel();
                            break;
                        }

                        if (key.Key == ConsoleKey.T)
                        {
                            monitor.FocusNextThread();
                        }

                        if (key.Key == ConsoleKey.L)
                        {
                            Loc.ToggleLanguage();
                        }

                        HandleNamespaceKeys(monitor, key);
                    }

                    await Task.Delay(400, cts.Token);
                }
            });
    }
    finally
    {
        if (disposeLaunched && launched is not null)
        {
            try
            {
                if (!launched.Process.HasExited)
                {
                    launched.Process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // ignore
            }
        }
    }

    return 0;
}

static void HandleNamespaceKeys(RunTopMonitor monitor, ConsoleKeyInfo key)
{
    var state = monitor.State;
    if (state.IsEditingNamespaceFilter)
    {
        switch (key.Key)
        {
            case ConsoleKey.Enter:
                monitor.CommitNamespaceFilter();
                break;
            case ConsoleKey.Backspace:
                monitor.NamespaceFilterBackspace();
                break;
            case ConsoleKey.Escape:
                monitor.ClearNamespaceFilter();
                break;
            default:
                monitor.AppendNamespaceFilterChar(key.KeyChar);
                break;
        }

        return;
    }

    switch (key.Key)
    {
        case ConsoleKey.N:
            monitor.BeginNamespaceFilterEdit();
            break;
        case ConsoleKey.F when key.Modifiers.HasFlag(ConsoleModifiers.Control):
            monitor.CycleNamespaceFilter();
            break;
    }
}

static async Task<int> RunPocAsync(string[] args)
{
    var parsed = ParseTargetArgs(args);
    var processId = ProcessResolver.ResolveProcessId(parsed.Pid, parsed.Name);
    var duration = TimeSpan.FromSeconds(parsed.DurationSeconds);
    var options = BuildOptions(parsed);

    AnsiConsole.MarkupLine($"[bold]{Loc.T("Poc_Title")}[/] pid={processId} {Loc.T("Poc_Duration")}={duration.TotalSeconds:0}s");

    var result = await PocRunner.RunAsync(processId, duration, options);

    var table = new Table().Border(TableBorder.Rounded);
    table.AddColumn(Loc.T("Poc_ColItem"));
    table.AddColumn(Loc.T("Poc_ColValue"));
    table.AddRow(Loc.T("Poc_Samples"), result.TotalSamples.ToString());
    table.AddRow(Loc.T("Poc_GcEvents"), result.GcEvents.ToString());
    table.AddRow(Loc.T("Poc_Overhead"), $"{result.AnalyzerCpuPercent:0.1}%");

    AnsiConsole.Write(table);
    AnsiConsole.MarkupLine($"[bold]{Loc.T("Poc_TopStacks")}[/]");
    foreach (var (stack, count, pct) in result.TopStacks)
    {
        var line = stack.Length > 100 ? stack[..97] + "..." : stack;
        AnsiConsole.MarkupLine($"[yellow]{pct,5:0.0}%[/] ({count}) {Markup.Escape(FormatHelper.NormalizeSymbolName(line))}");
    }

    return 0;
}

static async Task<int> RunRecordAsync(string[] args)
{
    var parsed = ParseTargetArgs(args);
    if (string.IsNullOrWhiteSpace(parsed.OutputPath))
    {
        throw new ArgumentException(Loc.T("Record_NeedOutput"));
    }

    var processId = ProcessResolver.ResolveProcessId(parsed.Pid, parsed.Name);
    var duration = TimeSpan.FromSeconds(parsed.DurationSeconds);
    var options = BuildOptions(parsed);

    AnsiConsole.MarkupLine($"[grey]{Loc.T("Record_Starting", parsed.OutputPath, parsed.DurationSeconds)}[/]");
    await NettraceRecorder.RecordAsync(processId, parsed.OutputPath, duration, options);
    AnsiConsole.MarkupLine($"[green]{Loc.T("Done")}[/]");
    return 0;
}

static async Task<int> RunExportAsync(string[] args)
{
    if (args.Length == 0 || !args[0].Equals("speedscope", StringComparison.OrdinalIgnoreCase))
    {
        throw new ArgumentException(Loc.T("Export_Usage"));
    }

    var parsed = ParseTargetArgs(args[1..]);
    if (string.IsNullOrWhiteSpace(parsed.OutputPath))
    {
        throw new ArgumentException(Loc.T("Export_NeedOutput"));
    }

    var processId = ProcessResolver.ResolveProcessId(parsed.Pid, parsed.Name);
    var duration = TimeSpan.FromSeconds(parsed.DurationSeconds);
    var options = BuildOptions(parsed);

    AnsiConsole.MarkupLine($"[grey]{Loc.T("Export_Starting", duration.TotalSeconds)}[/]");

    await using var monitor = new RunTopMonitor(processId, options);
    await monitor.StartAsync();
    await Task.Delay(duration);
    await SpeedscopeExporter.WriteAsync(parsed.OutputPath, monitor.State.HotPaths);
    AnsiConsole.MarkupLine($"[green]{Loc.T("Written", parsed.OutputPath)}[/]");
    return 0;
}

static MonitorOptions BuildOptions(ParsedArgs parsed)
{
    var enableAspNet = parsed.AspNetCounters;
    if (!enableAspNet && parsed.Pid is int pid)
    {
        enableAspNet = AspNetDetector.IsLikelyAspNetProcess(pid, parsed.Name);
    }

    return new MonitorOptions
    {
        DeepMode = parsed.DeepMode,
        RequestStackwalk = true,
        SymbolPaths = parsed.SymbolPaths,
        EnableAspNetCounters = enableAspNet,
        TrackAllocations = parsed.TrackAllocations,
        InitialNamespaceFilter = parsed.NamespaceFilter,
    };
}

static ParsedArgs ParseTargetArgs(string[] args)
{
    int? pid = null;
    string? name = null;
    string? output = null;
    string? project = null;
    string? exe = null;
    string? workDir = null;
    string? appArgs = null;
    var duration = 10;
    var deep = false;
    var aspnet = false;
    var trackAlloc = true;
    var symbols = new List<string>();
    string? lang = null;
    string? nsFilter = null;

    for (var i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-p" when i + 1 < args.Length:
                pid = int.Parse(args[++i]);
                break;
            case "-n" when i + 1 < args.Length:
                name = args[++i];
                break;
            case "-o" when i + 1 < args.Length:
                output = args[++i];
                break;
            case "-d" when i + 1 < args.Length:
                duration = int.Parse(args[++i]);
                break;
            case "--project" when i + 1 < args.Length:
                project = args[++i];
                break;
            case "--exe" when i + 1 < args.Length:
                exe = args[++i];
                break;
            case "--cwd" when i + 1 < args.Length:
                workDir = args[++i];
                break;
            case "--lang" or "-l" when i + 1 < args.Length:
                lang = args[++i];
                break;
            case "--deep":
                deep = true;
                break;
            case "--aspnet":
                aspnet = true;
                break;
            case "--no-alloc":
                trackAlloc = false;
                break;
            case "--ns" or "-f" when i + 1 < args.Length:
                nsFilter = args[++i];
                break;
            case "--symbols" when i + 1 < args.Length:
                symbols.Add(args[++i]);
                break;
            case "--":
                appArgs = string.Join(' ', args[(i + 1)..]);
                i = args.Length;
                break;
        }
    }

    return new ParsedArgs(pid, name, output, duration, deep, aspnet, trackAlloc, symbols, lang, nsFilter, project, exe, workDir, appArgs);
}

record ParsedArgs(
    int? Pid,
    string? Name,
    string? OutputPath,
    int DurationSeconds,
    bool DeepMode,
    bool AspNetCounters,
    bool TrackAllocations,
    IReadOnlyList<string> SymbolPaths,
    string? Language,
    string? NamespaceFilter,
    string? ProjectPath,
    string? ExecutablePath,
    string? WorkingDirectory,
    string? AppArguments);
