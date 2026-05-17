using System.Diagnostics;

namespace RunTop.Core.Attach;

public static class AspNetDetector
{
    public static bool IsLikelyAspNetProcess(int processId, string? processName = null)
    {
        processName ??= ProcessResolver.GetProcessName(processId);
        if (processName.Contains("web", StringComparison.OrdinalIgnoreCase) ||
            processName.Contains("kestrel", StringComparison.OrdinalIgnoreCase) ||
            processName.Contains("iisexpress", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        try
        {
            using var process = Process.GetProcessById(processId);
            if (process.MainModule?.FileName is { } path &&
                path.Contains("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (ProcessModule module in process.Modules)
            {
                if (module.ModuleName.StartsWith("Microsoft.AspNetCore.", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        catch
        {
            // 权限不足时仅依赖进程名
        }

        return false;
    }
}
