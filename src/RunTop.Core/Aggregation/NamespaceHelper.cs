namespace RunTop.Core.Aggregation;

public static class NamespaceHelper
{
    public static bool StackMatchesFilter(string stack, string? namespaceFilter)
    {
        if (string.IsNullOrWhiteSpace(namespaceFilter))
        {
            return true;
        }

        return stack.Contains(namespaceFilter.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static bool FramesMatchFilter(IReadOnlyList<string> frames, string? namespaceFilter)
    {
        if (string.IsNullOrWhiteSpace(namespaceFilter))
        {
            return true;
        }

        return frames.Any(f => f.Contains(namespaceFilter.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>从栈帧签名提取命名空间（如 System.Threading.Thread.Sleep → System.Threading）。</summary>
    public static string? ExtractNamespace(string frame)
    {
        var signature = frame;
        var paren = frame.IndexOf('(');
        if (paren > 0)
        {
            signature = frame[..paren];
        }

        var lastDot = signature.LastIndexOf('.');
        if (lastDot <= 0)
        {
            return null;
        }

        var typePart = signature[..lastDot];
        var typeDot = typePart.LastIndexOf('.');
        return typeDot > 0 ? typePart[..typeDot] : typePart;
    }

    public static string ExtractNamespaceKey(IReadOnlyList<string> frames)
    {
        if (frames.Count == 0)
        {
            return "(unknown)";
        }

        return ExtractNamespace(frames[0]) ?? frames[0].Split('(')[0];
    }
}
