using Microsoft.Diagnostics.NETCore.Client;
using RunTop.Core.Models;
using RunTop.Core.Sessions;

namespace RunTop.Core.Export;

public static class NettraceRecorder
{
    public static async Task RecordAsync(
        int processId,
        string outputPath,
        TimeSpan duration,
        MonitorOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        options ??= MonitorOptions.Default;
        var client = new DiagnosticsClient(processId);
        var providers = EventPipeProviderFactory.Create(options);
        var config = new EventPipeSessionConfiguration(
            providers,
            circularBufferSizeMB: 512,
            requestRundown: true,
            requestStackwalk: options.RequestStackwalk);

        using var session = await client.StartEventPipeSessionAsync(config, cancellationToken);
        await using var file = File.Create(outputPath);

        var copyTask = session.EventStream.CopyToAsync(file, cancellationToken);
        try
        {
            await Task.Delay(duration, cancellationToken);
        }
        finally
        {
            session.Stop();
        }

        await copyTask;
    }
}
