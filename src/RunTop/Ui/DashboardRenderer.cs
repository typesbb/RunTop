using RunTop.Core.Aggregation;
using RunTop.Core.Attach;
using RunTop.Core.Localization;
using RunTop.Core.Models;
using Spectre.Console;

namespace RunTop.Ui;

public static class DashboardRenderer
{
    public static Table Build(RunTopMonitor monitor)
    {
        var state = monitor.State;
        var table = new Table().Border(TableBorder.Rounded).Expand();
        table.AddColumn(new TableColumn("").NoWrap());

        var mode = state.Options.DeepMode ? Loc.T("Ui_ModeDeep") : Loc.T("Ui_ModeStandard");
        AddSafeRow(table, Loc.T("Ui_Title", Markup.Escape(mode)));
        AddSafeRow(table, RenderHeader(state));
        AddSafeRow(table, RenderNamespaceBar(state));
        AddSafeRow(table, RenderMetrics(state));
        if (ShouldShowAspNet(state))
        {
            AddSafeRow(table, RenderAspNet(state));
        }

        AddSafeRow(table, RenderGc(state));
        AddSafeRow(table, RenderLiveStack(state));
        AddSafeRow(table, RenderHotPaths(state));
        AddSafeRow(table, RenderAllocTop(state));
        AddSafeRow(table, RenderIoTop(state));
        AddSafeRow(table, RenderInsights(state));
        AddSafeRow(table, Loc.T("Help_Keys"));

        if (!string.IsNullOrEmpty(state.Warning))
        {
            AddSafeRow(table, $"[yellow]{Markup.Escape(state.Warning)}[/]");
        }

        if (state.IsConnected && state.RawEventsSeen == 0 && string.IsNullOrEmpty(state.Error))
        {
            AddSafeRow(table, Loc.T("Ui_Hint_NoEvents"));
        }
        else if (state.RawEventsSeen > 1000 && state.ParsedEvents == 0)
        {
            AddSafeRow(table, Loc.T("Ui_Hint_ParseEmpty"));
        }
        else if (state.RawEventsSeen > 0 && state.TotalSamples == 0 && !state.Counters.HasAnyEventPipeCounter && state.ParsedEvents == 0)
        {
            AddSafeRow(table, Loc.T("Ui_Hint_NoParsed"));
        }

        if (!string.IsNullOrEmpty(state.Error))
        {
            AddSafeRow(table, Loc.T("Ui_Error", Markup.Escape(state.Error)));
        }

        return table;
    }

    /// <summary>Parse markup eagerly; on failure show escaped plain text so Live UI does not crash.</summary>
    private static void AddSafeRow(Table table, string markup)
    {
        try
        {
            table.AddRow(new Markup(markup));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            table.AddRow(new Text(markup));
        }
    }

    private static string RenderNamespaceBar(RunTopState state)
    {
        if (state.IsEditingNamespaceFilter)
        {
            return Loc.T("Ui_NsEditing", Markup.Escape(state.NamespaceInputBuffer + "_"));
        }

        if (string.IsNullOrEmpty(state.NamespaceFilter))
        {
            return Loc.T("Ui_NsNone");
        }

        return Loc.T("Ui_NsActive", Markup.Escape(state.NamespaceFilter));
    }

    private static string RenderHeader(RunTopState state)
    {
        var status = state.IsConnected ? Loc.T("Ui_Connected") : Loc.T("Ui_Connecting");
        var diag = state.RawEventsSeen > 0
            ? Loc.T("Ui_Events", state.RawEventsSeen)
            : Loc.T("Ui_NoEvents");
        return Loc.T(
            "Ui_Target",
            Markup.Escape(state.TargetProcessName ?? ""),
            state.TargetProcessId,
            status,
            state.TotalSamples,
            diag);
    }

    private static string RenderMetrics(RunTopState state)
    {
        var cpu = state.Counters.Get("cpu-usage");
        var heapMb = state.Counters.Get("gc-heap-size") / (1024 * 1024);
        if (heapMb <= 0)
        {
            heapMb = state.Gc.Gen2SizeKb / 1024.0;
        }

        var workingSetMb = state.Counters.Get("working-set") / (1024 * 1024);
        var threads = state.Counters.Get("threadpool-thread-count");
        var queue = state.Counters.Get("threadpool-queue-length");
        var gen2 = state.Counters.Get("gen-2-gc-count");
        var allocRate = state.Counters.Get("alloc-rate");

        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_Metrics"));
        sb.AppendLine(Loc.T("Ui_MetricsLine", cpu, workingSetMb, heapMb));
        sb.AppendLine(Loc.T("Ui_MetricsTp", threads, queue, gen2, state.Threads.ActiveThreadCount));
        if (allocRate > 0)
        {
            sb.AppendLine(Loc.T("Ui_AllocRate", allocRate / 1024.0 / 1024.0));
        }

        if (state.Options.DeepMode && state.Contention.Total > 0)
        {
            sb.AppendLine(Loc.T("Ui_Contention", state.Contention.Total, state.Contention.MaxDurationMs));
        }

        return sb.ToString().TrimEnd();
    }

    private static bool ShouldShowAspNet(RunTopState state) =>
        state.Options.EnableAspNetCounters ||
        FindCounter(state.Counters, "current-requests", "requests-per-second", "total-requests") > 0;

    private static string RenderAspNet(RunTopState state)
    {
        var current = FindCounter(state.Counters, "current-requests");
        var rps = FindCounter(state.Counters, "requests-per-second");
        var total = FindCounter(state.Counters, "total-requests");
        var connections = FindCounter(state.Counters, "current-connections", "connections-per-second");

        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_AspNet"));
        sb.AppendLine(Loc.T("Ui_AspNetLine", current, rps, total, connections));
        return sb.ToString().TrimEnd();
    }

    private static double FindCounter(CounterSnapshot counters, params string[] nameFragments)
    {
        foreach (var (name, value) in counters.All)
        {
            foreach (var fragment in nameFragments)
            {
                if (name.Contains(fragment, StringComparison.OrdinalIgnoreCase))
                {
                    return value;
                }
            }
        }

        return 0;
    }

    private static string RenderGc(RunTopState state)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_Gc"));
        sb.AppendLine(Loc.T(
            "Ui_GcLine",
            Markup.Escape(state.Gc.Phase ?? "-"),
            state.Gc.LastPauseMs,
            Markup.Escape(state.Gc.LastReason ?? "-")));

        var history = state.Gc.Snapshot();
        if (history.Count > 0)
        {
            var recent = string.Join(" ", history.TakeLast(12).Select(h => $"G{h.Generation}:{h.PauseMs:0}ms"));
            sb.AppendLine(Loc.T("Ui_GcRecent", recent));
        }

        return sb.ToString().TrimEnd();
    }

    private static string RenderLiveStack(RunTopState state)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_Stack"));

        var focused = state.Threads.Focused();
        if (focused is null)
        {
            sb.AppendLine(Loc.T("Ui_WaitingSamples"));
            return sb.ToString().TrimEnd();
        }

        if (!NamespaceHelper.FramesMatchFilter(focused.Frames, state.NamespaceFilter))
        {
            sb.AppendLine(Loc.T("Ui_StackFilteredOut"));
            return sb.ToString().TrimEnd();
        }

        sb.AppendLine(Loc.T("Ui_Thread", focused.ThreadId, focused.UpdatedAt.LocalDateTime.ToString("HH:mm:ss")));
        foreach (var frame in focused.Frames.Take(8))
        {
            sb.AppendLine($"  [cyan]→[/] {Markup.Escape(FormatHelper.NormalizeSymbolName(frame))}");
        }

        return sb.ToString().TrimEnd();
    }

    private static string RenderHotPaths(RunTopState state)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_HotPaths"));

        var hot = state.HotPaths.Top(5, state.NamespaceFilter);
        if (hot.Count == 0)
        {
            sb.AppendLine(string.IsNullOrEmpty(state.NamespaceFilter)
                ? Loc.T("Ui_NoSamples")
                : Loc.T("Ui_NoMatch"));
            return sb.ToString().TrimEnd();
        }

        foreach (var entry in hot)
        {
            var line = entry.Stack.Length > 90 ? entry.Stack[..87] + "..." : entry.Stack;
            sb.AppendLine($"[yellow]{entry.Percent,5:0.0}%[/] ({entry.Samples}) {Markup.Escape(FormatHelper.NormalizeSymbolName(line))}");
        }

        return sb.ToString().TrimEnd();
    }

    private static string RenderAllocTop(RunTopState state)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_AllocTop"));

        var rendered = false;

        if (state.Allocation.HasData)
        {
            var byStack = state.Allocation.TopStacks(5, state.NamespaceFilter);
            var entries = byStack.Count > 0
                ? byStack
                : state.Allocation.TopTypes(5, state.NamespaceFilter);

            foreach (var entry in entries)
            {
                var line = entry.Label.Length > 80 ? entry.Label[..77] + "..." : entry.Label;
                sb.AppendLine(
                    $"[yellow]{entry.Percent,5:0.0}%[/] [green]{FormatHelper.FormatBytes(entry.Bytes)}[/] {Markup.Escape(line)}");
            }

            rendered = entries.Count > 0;
        }

        if (!rendered && state.AllocSamples.HasData)
        {
            sb.AppendLine($"[grey]{Loc.T("Ui_AllocSampleHint")}[/]");
            foreach (var entry in state.AllocSamples.Top(5, state.NamespaceFilter))
            {
                var line = entry.Label.Length > 80 ? entry.Label[..77] + "..." : entry.Label;
                sb.AppendLine(
                    $"[yellow]{entry.Percent,5:0.0}%[/] ({entry.Bytes}) {Markup.Escape(line)}");
            }

            rendered = true;
        }

        if (!rendered)
        {
            sb.AppendLine(Loc.T("Ui_AllocNeedData"));
        }

        return sb.ToString().TrimEnd();
    }

    private static string RenderIoTop(RunTopState state)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_IoTop"));

        var rendered = false;
        var counterTop = state.Io.Top(5);
        if (counterTop.Count > 0)
        {
            foreach (var entry in counterTop)
            {
                var amount = FormatHelper.FormatIoAmount(entry.Total, entry.IsRate);
                var peak = entry.PeakRate > 0
                    ? Loc.T("Ui_IoPeak", FormatHelper.FormatIoAmount(entry.PeakRate, entry.IsRate))
                    : "";
                sb.AppendLine(
                    $"[yellow]{entry.Percent,5:0.0}%[/] [cyan]{amount}[/] {Markup.Escape(entry.Name)} {peak}");
            }

            rendered = true;
        }

        if (!rendered && state.IoSamples.HasData)
        {
            sb.AppendLine($"[grey]{Loc.T("Ui_IoSampleHint")}[/]");
            foreach (var entry in state.IoSamples.Top(5, state.NamespaceFilter))
            {
                var line = entry.Name.Length > 80 ? entry.Name[..77] + "..." : entry.Name;
                sb.AppendLine(
                    $"[yellow]{entry.Percent,5:0.0}%[/] ({entry.Total:0}) {Markup.Escape(line)}");
            }

            rendered = true;
        }

        if (!rendered)
        {
            sb.AppendLine(Loc.T("Ui_IoNeedData"));
        }

        return sb.ToString().TrimEnd();
    }

    private static string RenderInsights(RunTopState state)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("Ui_Insights"));

        var items = state.Insights.Snapshot();
        if (items.Count == 0)
        {
            sb.AppendLine(Loc.T("Ui_None"));
            return sb.ToString().TrimEnd();
        }

        foreach (var item in items)
        {
            var color = item.Severity switch
            {
                "error" => "red",
                "warn" => "yellow",
                _ => "grey",
            };
            sb.AppendLine($"[{color}]{item.Code}[/] {Markup.Escape(item.Message)}");
        }

        return sb.ToString().TrimEnd();
    }
}
