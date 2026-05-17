using RunTop.Core.Models;

namespace RunTop.Core.Insights;

public interface IInsightRule
{
    IEnumerable<InsightItem> Evaluate(RunTopState state);
}
