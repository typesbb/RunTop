using System.Diagnostics.Tracing;
using Microsoft.Diagnostics.NETCore.Client;
using Microsoft.Diagnostics.Tracing.Parsers;
using RunTop.Core.Models;

namespace RunTop.Core.Sessions;

public static class EventPipeProviderFactory
{
    public static IEnumerable<EventPipeProvider> Create(MonitorOptions options)
    {
        var clrKeywords = ClrTraceEventParser.Keywords.GC;

        if (options.DeepMode)
        {
            clrKeywords |=
                ClrTraceEventParser.Keywords.Threading |
                ClrTraceEventParser.Keywords.Contention |
                ClrTraceEventParser.Keywords.GCSampledObjectAllocationLow;
        }
        else if (options.TrackAllocations)
        {
            clrKeywords |= ClrTraceEventParser.Keywords.GCSampledObjectAllocationHigh;
        }

        yield return new EventPipeProvider(
            "Microsoft-Windows-DotNETRuntime",
            EventLevel.Informational,
            (long)clrKeywords);

        yield return new EventPipeProvider(
            "Microsoft-DotNETCore-SampleProfiler",
            EventLevel.Informational,
            long.MaxValue);

        yield return new EventPipeProvider(
            "System.Runtime",
            EventLevel.Informational,
            long.MaxValue);

        yield return new EventPipeProvider(
            "System.Net.Sockets",
            EventLevel.Informational,
            long.MaxValue);

        if (options.EnableAspNetCounters)
        {
            yield return new EventPipeProvider(
                "Microsoft.AspNetCore.Hosting",
                EventLevel.Informational,
                long.MaxValue);

            yield return new EventPipeProvider(
                "Microsoft-AspNetCore-Server-Kestrel",
                EventLevel.Informational,
                long.MaxValue);
        }
    }
}
