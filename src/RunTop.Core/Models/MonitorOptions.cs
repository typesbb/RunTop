namespace RunTop.Core.Models;

public sealed class MonitorOptions
{
    public bool DeepMode { get; init; }
    public bool RequestStackwalk { get; init; } = true;
    public bool EnableAspNetCounters { get; init; }
    public bool TrackAllocations { get; init; } = true;
    public IReadOnlyList<string> SymbolPaths { get; init; } = [];
    public string? InitialNamespaceFilter { get; init; }

    public static MonitorOptions Default { get; } = new();
}
