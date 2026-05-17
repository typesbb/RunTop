using RunTop.Core.Localization;
using RunTop.Core.Models;

namespace RunTop.Core.Insights.Rules;

public sealed class LohAllocationRule : IInsightRule
{
    public IEnumerable<InsightItem> Evaluate(RunTopState state)
    {
        var lohMb = state.Allocation.LohBytes / (1024.0 * 1024.0);
        if (lohMb < 10)
        {
            yield break;
        }

        yield return new InsightItem(
            "warn",
            "LOH_ALLOC",
            Loc.T("Insight_LohAlloc", lohMb));
    }
}
