using System.Text;
using System.Text.Json;
using Microsoft.Diagnostics.Tracing;
using RunTop.Core.Models;
using RunTop.Core.Pipeline;
using RunTop.Core.Symbols;

namespace RunTop.Core.Sessions;

public static class TraceEventParser
{
    public static bool TryParse(TraceEvent traceEvent, SymbolResolver symbols, MonitorOptions options, out MonitorEvent? monitorEvent)
    {
        monitorEvent = null;

        if (traceEvent.EventName.Contains("EventCounter", StringComparison.OrdinalIgnoreCase))
        {
            if (TryParseCounter(traceEvent, out var name, out var value))
            {
                monitorEvent = new MonitorEvent(
                    MonitorEventKind.Counter,
                    DateTimeOffset.UtcNow,
                    new CounterPayload(name, value));
                return true;
            }

            return false;
        }

        if (!traceEvent.ProviderName.Contains("DotNETRuntime", StringComparison.Ordinal))
        {
            return false;
        }

        switch (traceEvent.EventName)
        {
            case "Contention":
            case "ContentionStart":
                if (!options.DeepMode)
                {
                    return false;
                }

                monitorEvent = new MonitorEvent(
                    MonitorEventKind.Contention,
                    DateTimeOffset.UtcNow,
                    new ContentionPayload(
                        TryGetDouble(traceEvent, "DurationNs") / 1_000_000.0,
                        traceEvent.PayloadByName("ContentionStack")?.ToString()));
                return true;
        }

        return false;
    }

    public static bool TryParseSample(TraceEvent traceEvent, SymbolResolver symbols, out MonitorEvent? monitorEvent)
    {
        monitorEvent = new MonitorEvent(
            MonitorEventKind.Sample,
            DateTimeOffset.UtcNow,
            new SamplePayload(traceEvent.ThreadID, symbols.ExtractFrames(traceEvent)));
        return true;
    }

    private static bool TryParseCounter(TraceEvent traceEvent, out string name, out double value)
    {
        name = "";
        value = 0;

        try
        {
            var flatName = traceEvent.PayloadByName("Name")?.ToString();
            if (!string.IsNullOrEmpty(flatName))
            {
                name = flatName;
                value = ReadNumericPayload(traceEvent, "Mean", "Increment", "Value", "Last");
                return true;
            }

            var names = traceEvent.PayloadNames;
            if (names is { Length: > 0 })
            {
                for (var i = 0; i < names.Length; i++)
                {
                    var text = PayloadValueToString(traceEvent, i);
                    if (TryParseCounterJson(text, out name, out value))
                    {
                        return true;
                    }
                }
            }

            var payloadText = ExtractPayloadText(traceEvent);
            return TryParseCounterJson(payloadText, out name, out value);
        }
        catch
        {
            return false;
        }
    }

    private static bool TryParseCounterJson(string? payloadText, out string name, out double value)
    {
        name = "";
        value = 0;

        if (string.IsNullOrWhiteSpace(payloadText))
        {
            return false;
        }

        var trimmed = payloadText.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return false;
        }

        using var doc = JsonDocument.Parse(trimmed);
        if (!doc.RootElement.TryGetProperty("Name", out var nameEl))
        {
            return false;
        }

        name = nameEl.GetString() ?? "";
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        if (doc.RootElement.TryGetProperty("Mean", out var mean) && mean.ValueKind == JsonValueKind.Number)
        {
            value = mean.GetDouble();
        }
        else if (doc.RootElement.TryGetProperty("Increment", out var increment) &&
                 increment.ValueKind == JsonValueKind.Number)
        {
            value = increment.GetDouble();
        }
        else if (doc.RootElement.TryGetProperty("Last", out var last) && last.ValueKind == JsonValueKind.Number)
        {
            value = last.GetDouble();
        }
        else
        {
            return false;
        }

        return true;
    }

    private static string? PayloadValueToString(TraceEvent traceEvent, int index)
    {
        try
        {
            return traceEvent.PayloadValue(index) switch
            {
                string text => text,
                byte[] raw => Encoding.UTF8.GetString(raw),
                _ => traceEvent.PayloadValue(index)?.ToString(),
            };
        }
        catch
        {
            return null;
        }
    }

    private static string? ExtractPayloadText(TraceEvent traceEvent)
    {
        try
        {
            var payloadString = traceEvent.PayloadStringByName("Payload", null);
            if (!string.IsNullOrWhiteSpace(payloadString))
            {
                return payloadString;
            }
        }
        catch
        {
            // ignore
        }

        var payload = traceEvent.PayloadByName("Payload");
        if (payload is string s)
        {
            return s;
        }

        if (payload is byte[] payloadBytes)
        {
            return Encoding.UTF8.GetString(payloadBytes);
        }

        try
        {
            var eventData = traceEvent.EventData();
            if (eventData.Length > 0)
            {
                var text = Encoding.UTF8.GetString(eventData);
                if (text.Contains('{') && text.Contains("Name"))
                {
                    return text;
                }
            }
        }
        catch
        {
            // ignore
        }

        return PayloadValueToString(traceEvent, 0);
    }

    private static double ReadNumericPayload(TraceEvent traceEvent, params string[] names)
    {
        foreach (var field in names)
        {
            var v = traceEvent.PayloadByName(field);
            if (v is double d)
            {
                return d;
            }

            if (v is float f)
            {
                return f;
            }

            if (v is long l)
            {
                return l;
            }

            if (v is int i)
            {
                return i;
            }
        }

        return 0;
    }

    private static double TryGetDouble(TraceEvent data, string name) =>
        data.PayloadByName(name) switch
        {
            double d => d,
            float f => f,
            long l => l,
            int i => i,
            _ => 0,
        };
}
