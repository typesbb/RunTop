using RunTop.Core.Localization;
using RunTop.Core.Models;

namespace RunTop.Core.Insights.Rules;

public sealed class SyncOverAsyncRule : IInsightRule
{
    private static readonly string[] SyncMarkers =
    [
        "Task.Wait",
        "Task.get_Result",
        "GetAwaiter",
        "WaitHandle.WaitOne",
        ".Result",
    ];

    public IEnumerable<InsightItem> Evaluate(RunTopState state)
    {
        var focused = state.Threads.Focused();
        if (focused is null)
        {
            yield break;
        }

        var stack = string.Join(" ", focused.Frames);
        if (SyncMarkers.Any(m => stack.Contains(m, StringComparison.Ordinal)))
        {
            yield return new InsightItem(
                "warn",
                "SYNC_OVER_ASYNC",
                Loc.T("Insight_SyncOverAsync", focused.ThreadId));
        }
    }
}
