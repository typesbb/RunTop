using System.Diagnostics;
using Microsoft.Diagnostics.NETCore.Client;
using RunTop.Core.Localization;

namespace RunTop.Core.Attach;

public static class ProcessResolver
{
    public static int ResolveProcessId(int? pid, string? name)
    {
        if (pid is > 0)
        {
            return pid.Value;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(Loc.T("Resolve_NeedTarget"));
        }

        var normalized = name.Trim();
        var withExe = normalized.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? normalized
            : normalized + ".exe";
        var withoutExe = Path.GetFileNameWithoutExtension(normalized);

        foreach (var publishedPid in DiagnosticsClient.GetPublishedProcesses())
        {
            var processName = GetProcessName(publishedPid);
            if (processName.Equals(normalized, StringComparison.OrdinalIgnoreCase) ||
                processName.Equals(withoutExe, StringComparison.OrdinalIgnoreCase) ||
                processName.Equals(withExe, StringComparison.OrdinalIgnoreCase))
            {
                return publishedPid;
            }
        }

        var match = Process.GetProcesses()
            .FirstOrDefault(p =>
            {
                try
                {
                    return p.ProcessName.Equals(normalized, StringComparison.OrdinalIgnoreCase) ||
                           p.ProcessName.Equals(withoutExe, StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                    return false;
                }
            });

        if (match is null)
        {
            throw new InvalidOperationException(Loc.T("Resolve_NotFound", name));
        }

        return match.Id;
    }

    public static string GetProcessName(int pid)
    {
        try
        {
            return Process.GetProcessById(pid).ProcessName;
        }
        catch
        {
            return $"pid-{pid}";
        }
    }
}
