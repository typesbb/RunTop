using System.Text;
using Microsoft.Diagnostics.Symbols;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Etlx;
using Microsoft.Diagnostics.Tracing.EventPipe;
using RunTop.Core.Localization;

namespace RunTop.Core.Symbols;

public sealed class SymbolResolver : IDisposable
{
    private readonly SymbolReader _reader;
    private readonly object _warmupLock = new();
    private TraceLog? _traceLog;
    private bool _symbolsWarmed;

    public SymbolResolver(int processId, IEnumerable<string>? userPaths)
    {
        var paths = SymbolPathBuilder.Build(processId, userPaths);
        _reader = new SymbolReader(TextWriter.Null)
        {
            SymbolPath = paths.Count > 0 ? string.Join(";", paths) : SymbolPath.SymbolPathFromEnvironment,
        };
    }

    public void Attach(TraceLogEventSource source)
    {
        _traceLog = source.TraceLog;
        WarmupAllModules();
    }

    public IReadOnlyList<string> ExtractFrames(TraceEvent traceEvent)
    {
        WarmupAllModules();

        var frames = new List<string>();
        var stack = traceEvent.CallStack();
        if (stack is not null)
        {
            for (var frame = stack; frame is not null; frame = frame.Caller)
            {
                frames.Add(FormatCodeAddress(frame.CodeAddress, frame.CallStackIndex));
            }
        }
        else if (traceEvent is ClrThreadStackWalkTraceData walk)
        {
            for (var i = 0; i < walk.FrameCount; i++)
            {
                frames.Add(ResolveInstructionPointer(walk.InstructionPointer(i), traceEvent));
            }
        }

        if (frames.Count == 0)
        {
            frames.Add(Loc.T("Sample_NoStack", traceEvent.ThreadID));
        }

        return frames;
    }

    private string FormatCodeAddress(TraceCodeAddress codeAddress, CallStackIndex callStackIndex)
    {
        var name = codeAddress.FullMethodName;
        if (!string.IsNullOrWhiteSpace(name) && !IsBareAddress(name))
        {
            return name;
        }

        if (_traceLog is not null)
        {
            try
            {
                var module = codeAddress.ModuleFile;
                if (module is not null)
                {
                    _traceLog.CallStacks.CodeAddresses.LookupSymbolsForModule(_reader, module);
                    name = codeAddress.FullMethodName;
                    if (!string.IsNullOrWhiteSpace(name) && !IsBareAddress(name))
                    {
                        return name;
                    }

                    var codeIndex = _traceLog.CallStacks.CodeAddressIndex(callStackIndex);
                    var shortName = _traceLog.CallStacks.CodeAddresses.Name(codeIndex);
                    if (!string.IsNullOrWhiteSpace(shortName) && !IsBareAddress(shortName))
                    {
                        return shortName;
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        return $"0x{codeAddress.Address:x}";
    }

    private string ResolveInstructionPointer(ulong address, TraceEvent traceEvent)
    {
        if (_traceLog is null || address == 0)
        {
            return $"0x{address:x}";
        }

        try
        {
            var codeIndex = _traceLog.GetCodeAddressIndexAtEvent(address, traceEvent);
            if (codeIndex != CodeAddressIndex.Invalid)
            {
                var codeAddress = _traceLog.CallStacks.CodeAddresses[codeIndex];
                var name = codeAddress.FullMethodName;
                if (!string.IsNullOrWhiteSpace(name) && !IsBareAddress(name))
                {
                    return name;
                }

                var shortName = _traceLog.CallStacks.CodeAddresses.Name(codeIndex);
                if (!string.IsNullOrWhiteSpace(shortName) && !IsBareAddress(shortName))
                {
                    return shortName;
                }
            }
        }
        catch
        {
            // ignore
        }

        return $"0x{address:x}";
    }

    private void WarmupAllModules()
    {
        if (_traceLog is null)
        {
            return;
        }

        lock (_warmupLock)
        {
            if (_symbolsWarmed)
            {
                return;
            }

            foreach (var module in _traceLog.ModuleFiles)
            {
                try
                {
                    _traceLog.CallStacks.CodeAddresses.LookupSymbolsForModule(_reader, module);
                }
                catch
                {
                    // ignore per-module failures
                }
            }

            _symbolsWarmed = true;
        }
    }

    private static bool IsBareAddress(string name) =>
        name.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
        name.Length > 2 &&
        name[2..].All(c => char.IsAsciiHexDigit(c));

    public void Dispose() => _reader.Dispose();
}
