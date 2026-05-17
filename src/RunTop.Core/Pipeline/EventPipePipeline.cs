using System.Threading.Channels;
using Microsoft.Diagnostics.NETCore.Client;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Etlx;
using Microsoft.Diagnostics.Tracing.EventPipe;
using Microsoft.Diagnostics.Tracing.Parsers.Clr;
using RunTop.Core.Models;
using RunTop.Core.Sessions;
using RunTop.Core.Symbols;
using TraceEventParser = RunTop.Core.Sessions.TraceEventParser;

namespace RunTop.Core.Pipeline;

public sealed class EventPipePipeline : IAsyncDisposable
{
    private readonly int _processId;
    private readonly MonitorOptions _options;
    private readonly SymbolResolver _symbols;
    private readonly Channel<MonitorEvent> _channel;
    private CancellationTokenSource? _cts;
    private Task? _readerTask;
    private EventPipeSession? _session;
    private TraceLogEventSource? _eventSource;
    private long _rawEventsSeen;

    public string? SessionError { get; private set; }

    public long RawEventsSeen => Interlocked.Read(ref _rawEventsSeen);

    public EventPipePipeline(int processId, MonitorOptions? options = null)
    {
        _processId = processId;
        _options = options ?? MonitorOptions.Default;
        _symbols = new SymbolResolver(processId, _options.SymbolPaths);
        _channel = Channel.CreateBounded<MonitorEvent>(new BoundedChannelOptions(65_536)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = true,
        });
    }

    public ChannelReader<MonitorEvent> Events => _channel.Reader;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        var client = new DiagnosticsClient(_processId);
        TryEnablePerfMap(client);

        var providers = EventPipeProviderFactory.Create(_options);
        var config = new EventPipeSessionConfiguration(
            providers,
            circularBufferSizeMB: 256,
            requestRundown: false,
            requestStackwalk: _options.RequestStackwalk);

        _session = await client.StartEventPipeSessionAsync(config, cancellationToken);

        var rundown = TraceLog.EventPipeRundownConfiguration.Enable(client);
        _eventSource = TraceLog.CreateFromEventPipeSession(_session, rundown);
        _symbols.Attach(_eventSource);
        WireClrEvents(_eventSource);
        WireSampleProfiler(_eventSource);

        _readerTask = Task.Run(() =>
        {
            try
            {
                _eventSource.Dynamic.All += traceEvent =>
                {
                    try
                    {
                        Interlocked.Increment(ref _rawEventsSeen);

                        if (IsHandledByClrParser(traceEvent) ||
                            traceEvent.ProviderName.Contains("SampleProfiler", StringComparison.Ordinal))
                        {
                            return;
                        }

                        if (TraceEventParser.TryParse(traceEvent, _symbols, _options, out var monitorEvent) &&
                            monitorEvent is not null)
                        {
                            _channel.Writer.TryWrite(monitorEvent);
                        }
                    }
                    catch
                    {
                        // 单事件失败不影响会话
                    }
                };

                _eventSource.Process();
            }
            catch (Exception ex)
            {
                SessionError = ex.Message;
            }
        }, _cts.Token);

        await Task.CompletedTask;
    }

    private void WireSampleProfiler(TraceEventSource source)
    {
        var sampleParser = new SampleProfilerTraceEventParser(source);
        sampleParser.ThreadSample += data =>
        {
            try
            {
                Interlocked.Increment(ref _rawEventsSeen);
                if (TraceEventParser.TryParseSample(data, _symbols, out var monitorEvent) &&
                    monitorEvent is not null)
                {
                    _channel.Writer.TryWrite(monitorEvent);
                }
            }
            catch
            {
                // ignore
            }
        };
    }

    private void WireClrEvents(TraceEventSource source)
    {
        source.Clr.GCStart += data => Write(new MonitorEvent(
            MonitorEventKind.GcStart,
            DateTimeOffset.UtcNow,
            new GcStartPayload(data.Depth, data.Reason.ToString(), data.Type == GCType.BackgroundGC)));

        source.Clr.GCStop += data => Write(new MonitorEvent(
            MonitorEventKind.GcEnd,
            DateTimeOffset.UtcNow,
            new GcEndPayload(data.Depth)));

        source.Clr.GCHeapStats += data => Write(new MonitorEvent(
            MonitorEventKind.GcHeapStats,
            DateTimeOffset.UtcNow,
            new GcHeapStatsPayload(data.GenerationSize2)));

        if (_options.DeepMode || _options.TrackAllocations)
        {
            source.Clr.GCSampledObjectAllocation += data =>
            {
                var frames = _symbols.ExtractFrames(data);
                Write(new MonitorEvent(
                    MonitorEventKind.Allocation,
                    DateTimeOffset.UtcNow,
                    new AllocationPayload($"TypeId:{data.TypeID}", data.TotalSizeForTypeSample, frames)));
            };
        }
    }

    private static void TryEnablePerfMap(DiagnosticsClient client)
    {
        try
        {
            client.EnablePerfMap(PerfMapType.All);
        }
        catch
        {
            // 旧运行时或权限不足时忽略
        }
    }

    private static bool IsHandledByClrParser(TraceEvent traceEvent)
    {
        if (!traceEvent.ProviderName.Contains("DotNETRuntime", StringComparison.Ordinal))
        {
            return false;
        }

        return traceEvent.EventName is "GCStart_V2" or "GCStart" or "GCStop_V2" or "GCStop" or "GCHeapStats"
            or "GCHeapStats_V1" or "GCHeapStats_V2" or "GCSampledObjectAllocation";
    }

    private void Write(MonitorEvent monitorEvent) => _channel.Writer.TryWrite(monitorEvent);

    public async Task RunConsumerAsync(Action<MonitorEvent> onEvent, CancellationToken cancellationToken)
    {
        await foreach (var monitorEvent in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            onEvent(monitorEvent);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_cts is not null)
        {
            await _cts.CancelAsync();
        }

        _channel.Writer.TryComplete();

        if (_readerTask is not null)
        {
            try
            {
                await _readerTask.WaitAsync(TimeSpan.FromSeconds(3));
            }
            catch
            {
                // ignore
            }
        }

        _eventSource?.Dispose();
        _session?.Stop();
        _session?.Dispose();
        _symbols.Dispose();
    }
}
