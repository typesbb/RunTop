namespace RunTop.Core.Aggregation;

public sealed class ThreadStackTracker
{
    private readonly object _lock = new();
    private readonly Dictionary<int, ThreadStackInfo> _threads = new();
    private int _focusedThreadId;

    public void Record(int threadId, IReadOnlyList<string> frames)
    {
        if (frames.Count == 0)
        {
            return;
        }

        lock (_lock)
        {
            _threads[threadId] = new ThreadStackInfo(threadId, frames, DateTimeOffset.UtcNow);
            if (_focusedThreadId == 0)
            {
                _focusedThreadId = threadId;
            }
        }
    }

    public void FocusNext()
    {
        lock (_lock)
        {
            if (_threads.Count == 0)
            {
                return;
            }

            var ids = _threads.Keys.OrderBy(id => id).ToList();
            var idx = ids.IndexOf(_focusedThreadId);
            _focusedThreadId = ids[(idx + 1) % ids.Count];
        }
    }

    public ThreadStackInfo? Focused()
    {
        lock (_lock)
        {
            return _threads.TryGetValue(_focusedThreadId, out var info) ? info : _threads.Values.FirstOrDefault();
        }
    }

    public int ActiveThreadCount
    {
        get
        {
            lock (_lock)
            {
                return _threads.Count;
            }
        }
    }
}

public sealed record ThreadStackInfo(int ThreadId, IReadOnlyList<string> Frames, DateTimeOffset UpdatedAt);
