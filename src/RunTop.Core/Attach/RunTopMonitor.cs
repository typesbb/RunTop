using RunTop.Core.Insights;
using RunTop.Core.Localization;
using RunTop.Core.Models;
using RunTop.Core.Pipeline;

namespace RunTop.Core.Attach;

public sealed class RunTopMonitor : IAsyncDisposable
{
    private readonly EventPipePipeline _pipeline;
    private readonly RunTopState _state;
    private readonly MetricsPoller _metrics = new();
    private CancellationTokenSource? _cts;
    private Task? _consumerTask;
    private Task? _insightTask;

    private readonly int _processId;

    public RunTopMonitor(int processId, MonitorOptions? options = null)
    {
        _processId = processId;
        var resolvedOptions = ResolveOptions(processId, options ?? MonitorOptions.Default);
        _state = new RunTopState
        {
            TargetProcessId = processId,
            TargetProcessName = ProcessResolver.GetProcessName(processId),
            Options = resolvedOptions,
            NamespaceFilter = resolvedOptions.InitialNamespaceFilter,
        };
        _pipeline = new EventPipePipeline(processId, resolvedOptions);
    }

    public RunTopState State => _state;

    public void FocusNextThread() => _state.Threads.FocusNext();

    public void BeginNamespaceFilterEdit()
    {
        _state.IsEditingNamespaceFilter = true;
        _state.NamespaceInputBuffer = _state.NamespaceFilter ?? "";
    }

    public void AppendNamespaceFilterChar(char ch)
    {
        if (!char.IsControl(ch) && ch != '\0')
        {
            _state.NamespaceInputBuffer += ch;
        }
    }

    public void NamespaceFilterBackspace()
    {
        if (_state.NamespaceInputBuffer.Length > 0)
        {
            _state.NamespaceInputBuffer = _state.NamespaceInputBuffer[..^1];
        }
    }

    public void CommitNamespaceFilter()
    {
        _state.NamespaceFilter = string.IsNullOrWhiteSpace(_state.NamespaceInputBuffer)
            ? null
            : _state.NamespaceInputBuffer.Trim();
        _state.IsEditingNamespaceFilter = false;
        _state.NamespaceInputBuffer = "";
    }

    public void ClearNamespaceFilter()
    {
        _state.NamespaceFilter = null;
        _state.NamespaceInputBuffer = "";
        _state.IsEditingNamespaceFilter = false;
    }

    public void CycleNamespaceFilter()
    {
        var candidates = _state.HotPaths.TopNamespaces(12, null)
            .Select(n => n.Namespace)
            .Where(n => !string.Equals(n, "(global)", StringComparison.Ordinal))
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        if (string.IsNullOrEmpty(_state.NamespaceFilter))
        {
            _state.NamespaceFilter = candidates[0];
            return;
        }

        var idx = candidates.FindIndex(n =>
            n.Equals(_state.NamespaceFilter, StringComparison.OrdinalIgnoreCase));
        _state.NamespaceFilter = candidates[(idx + 1) % candidates.Count];
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        await _pipeline.StartAsync(_cts.Token);
        _state.IsConnected = true;
        _state.Error = _pipeline.SessionError;

        if (_processId == Environment.ProcessId)
        {
            _state.Warning = Loc.T("Warn_SelfAttach");
        }

        _consumerTask = _pipeline.RunConsumerAsync(
            monitorEvent => StateUpdater.Apply(_state, monitorEvent),
            _cts.Token);

        _insightTask = Task.Run(async () =>
        {
            while (!_cts.Token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(1000, _cts.Token);
                    _state.RawEventsSeen = _pipeline.RawEventsSeen;
                    _metrics.Refresh(_state, _processId);
                    _state.Insights.Replace(InsightEngine.Evaluate(_state));
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }, _cts.Token);
    }

    private static MonitorOptions ResolveOptions(int processId, MonitorOptions options)
    {
        var enableAspNet = options.EnableAspNetCounters || AspNetDetector.IsLikelyAspNetProcess(processId);
        if (enableAspNet == options.EnableAspNetCounters)
        {
            return options;
        }

        return new MonitorOptions
        {
            DeepMode = options.DeepMode,
            RequestStackwalk = options.RequestStackwalk,
            EnableAspNetCounters = enableAspNet,
            TrackAllocations = options.TrackAllocations,
            SymbolPaths = options.SymbolPaths,
            InitialNamespaceFilter = options.InitialNamespaceFilter,
        };
    }

    public async ValueTask DisposeAsync()
    {
        if (_cts is not null)
        {
            await _cts.CancelAsync();
        }

        foreach (var task in new[] { _consumerTask, _insightTask })
        {
            if (task is not null)
            {
                try
                {
                    await task.WaitAsync(TimeSpan.FromSeconds(3));
                }
                catch
                {
                    // ignore
                }
            }
        }

        await _pipeline.DisposeAsync();
    }
}
