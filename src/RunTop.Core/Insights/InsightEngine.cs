using RunTop.Core.Insights.Rules;
using RunTop.Core.Models;

namespace RunTop.Core.Insights;

public static class InsightEngine
{
    private static readonly IInsightRule[] Rules =
    [
        new SyncOverAsyncRule(),
        new Gen2PressureRule(),
        new ThreadPoolStarvationRule(),
        new LockContentionRule(),
        new LohAllocationRule(),
        new BlockingGcRule(),
    ];

    public static IReadOnlyList<InsightItem> Evaluate(RunTopState state)
    {
        var items = new List<InsightItem>();
        foreach (var rule in Rules)
        {
            if (rule is LohAllocationRule or LockContentionRule && !state.Options.DeepMode)
            {
                continue;
            }

            items.AddRange(rule.Evaluate(state));
        }

        return items
            .OrderByDescending(i => i.Severity == "error")
            .ThenByDescending(i => i.Severity == "warn")
            .Take(8)
            .ToList();
    }
}
