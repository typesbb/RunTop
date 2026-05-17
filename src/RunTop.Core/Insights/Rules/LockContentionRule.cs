using RunTop.Core.Localization;
using RunTop.Core.Models;

namespace RunTop.Core.Insights.Rules;

public sealed class LockContentionRule : IInsightRule
{
    public IEnumerable<InsightItem> Evaluate(RunTopState state)
    {
        if (state.Contention.Total < 5)
        {
            yield break;
        }

        var top = state.Contention.Top(1).FirstOrDefault();
        if (top.Stack is null)
        {
            yield break;
        }

        var hint = top.Stack.Length > 80 ? top.Stack[..77] + "..." : top.Stack;
        yield return new InsightItem(
            "warn",
            "LOCK_CONTENTION",
            Loc.T("Insight_LockContention", state.Contention.Total, state.Contention.MaxDurationMs, hint));
    }
}
