using RunTop.Core.Localization;
using RunTop.Core.Models;

namespace RunTop.Core.Insights.Rules;

public sealed class BlockingGcRule : IInsightRule
{
    public IEnumerable<InsightItem> Evaluate(RunTopState state)
    {
        var history = state.Gc.Snapshot();
        var blocking = history.Where(h => h.PauseMs > 50).ToList();
        if (blocking.Count < 3)
        {
            yield break;
        }

        var avgPause = blocking.Average(h => h.PauseMs);
        yield return new InsightItem(
            "warn",
            "BLOCKING_GC",
            Loc.T("Insight_BlockingGc", blocking.Count, avgPause));
    }
}
