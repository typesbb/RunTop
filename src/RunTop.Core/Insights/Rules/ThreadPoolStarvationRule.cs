using RunTop.Core.Localization;
using RunTop.Core.Models;

namespace RunTop.Core.Insights.Rules;

public sealed class ThreadPoolStarvationRule : IInsightRule
{
    public IEnumerable<InsightItem> Evaluate(RunTopState state)
    {
        var queue = state.Counters.Get("threadpool-queue-length");
        var completed = state.Counters.Get("threadpool-completed-items-count");
        var threads = state.Counters.Get("threadpool-thread-count");

        if (queue > 0 && threads >= 8 && state.Threads.ActiveThreadCount >= threads * 0.9)
        {
            yield return new InsightItem(
                "warn",
                "THREADPOOL_STARVATION",
                Loc.T("Insight_ThreadPool", queue, threads, completed));
        }
    }
}
