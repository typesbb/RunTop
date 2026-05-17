using System.Diagnostics;
using Microsoft.Diagnostics.Symbols;

namespace RunTop.Core.Symbols;

public static class SymbolPathBuilder
{
    public static IReadOnlyList<string> Build(int processId, IEnumerable<string>? userPaths, bool includeSymbolServer = true)
    {
        var paths = new List<string>();

        if (userPaths is not null)
        {
            foreach (var path in userPaths)
            {
                AddIfExists(paths, path);
            }
        }

        TryAddProcessSymbolPaths(paths, processId);

        if (paths.Count == 0)
        {
            AddIfExists(paths, SymbolPath.SymbolPathFromEnvironment);
        }

        if (includeSymbolServer)
        {
            var server = SymbolPath.MicrosoftSymbolServerPath;
            if (!string.IsNullOrWhiteSpace(server) &&
                !paths.Any(p => p.Contains("msdl.microsoft.com", StringComparison.OrdinalIgnoreCase)))
            {
                paths.Add(server);
            }
        }

        return paths;
    }

    private static void TryAddProcessSymbolPaths(List<string> paths, int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            if (process.MainModule?.FileName is { } mainPath)
            {
                AddIfExists(paths, Path.GetDirectoryName(mainPath));
                AddIfExists(paths, mainPath + ".pdb");
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void AddIfExists(List<string> paths, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var trimmed = path.Trim().TrimEnd(';');
        if (trimmed.Length == 0)
        {
            return;
        }

        if (File.Exists(trimmed) || Directory.Exists(trimmed))
        {
            if (!paths.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
            {
                paths.Add(trimmed);
            }

            return;
        }

        foreach (var part in trimmed.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if ((File.Exists(part) || Directory.Exists(part)) &&
                !paths.Contains(part, StringComparer.OrdinalIgnoreCase))
            {
                paths.Add(part);
            }
        }
    }
}
