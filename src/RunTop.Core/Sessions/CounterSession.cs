using RunTop.Core.Models;
using RunTop.Core.Pipeline;

namespace RunTop.Core.Sessions;

/// <summary>EventCounter 会话：由 <see cref="TraceEventParser"/> 解析后经 Pipeline 写入 <see cref="CounterSnapshot"/>。</summary>
public static class CounterSession
{
    public static void Apply(RunTopState state, CounterPayload payload) =>
        state.Counters.Set(payload.Name, payload.Value);
}
