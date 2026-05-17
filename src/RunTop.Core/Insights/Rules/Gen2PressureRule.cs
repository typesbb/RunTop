using RunTop.Core.Localization;
using RunTop.Core.Models;

namespace RunTop.Core.Insights.Rules;

public sealed class Gen2PressureRule : IInsightRule
{
    public IEnumerable<InsightItem> Evaluate(RunTopState state)
    {
        var gen2Mb = state.Counters.Get("gc-heap-size") / (1024 * 1024);
        if (gen2Mb <= 0)
        {
            gen2Mb = state.Gc.Gen2SizeKb / 1024.0;
        }

        var gen2Collections = state.Counters.Get("gen-2-gc-count");
        if (gen2Collections > 10 && gen2Mb > 100)
        {
            yield return new InsightItem(
                "warn",
                "GEN2_PRESSURE",
                Loc.T("Insight_Gen2Pressure", gen2Collections, gen2Mb));
        }
    }
}
