using System.Diagnostics;
using Microsoft.Diagnostics.NETCore.Client;
using RunTop.Core.Localization;

namespace RunTop.Core.Attach;

public sealed record LaunchedProcess(Process Process, bool DisposeOnExit);

public static class ProcessLauncher
{
    public static async Task<LaunchedProcess> LaunchAsync(
        string? projectPath,
        string? executablePath,
        string? arguments,
        string? workingDirectory,
        bool noWait,
        CancellationToken cancellationToken = default)
    {
        var startInfo = BuildStartInfo(projectPath, executablePath, arguments, workingDirectory);
        var process = Process.Start(startInfo) ??
                      throw new InvalidOperationException(Loc.T("Launch_StartFailed"));

        if (!noWait)
        {
            await WaitForDiagnosticsAsync(process.Id, cancellationToken);
        }

        return new LaunchedProcess(process, DisposeOnExit: true);
    }

    private static ProcessStartInfo BuildStartInfo(
        string? projectPath,
        string? executablePath,
        string? arguments,
        string? workingDirectory)
    {
        if (!string.IsNullOrWhiteSpace(projectPath))
        {
            var fullProject = Path.GetFullPath(projectPath);
            var workDir = workingDirectory ?? Path.GetDirectoryName(fullProject) ?? Environment.CurrentDirectory;
            return new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{fullProject}\" {arguments}".Trim(),
                WorkingDirectory = workDir,
                UseShellExecute = false,
            };
        }

        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new ArgumentException(Loc.T("Launch_NeedTarget"));
        }

        return new ProcessStartInfo
        {
            FileName = executablePath,
            Arguments = arguments ?? "",
            WorkingDirectory = workingDirectory ?? Path.GetDirectoryName(executablePath) ?? Environment.CurrentDirectory,
            UseShellExecute = false,
        };
    }

    private static async Task WaitForDiagnosticsAsync(int processId, CancellationToken cancellationToken)
    {
        for (var i = 0; i < 120; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (DiagnosticsClient.GetPublishedProcesses().Contains(processId))
            {
                return;
            }

            try
            {
                using var process = Process.GetProcessById(processId);
                if (process.HasExited)
                {
                    throw new InvalidOperationException(Loc.T("Launch_ExitedEarly", process.ExitCode));
                }
            }
            catch (ArgumentException)
            {
                throw new InvalidOperationException(Loc.T("Launch_ProcessGone"));
            }

            await Task.Delay(250, cancellationToken);
        }

        throw new TimeoutException(Loc.T("Launch_DiagTimeout", processId));
    }
}
