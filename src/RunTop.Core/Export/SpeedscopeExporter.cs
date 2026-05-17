using System.Text.Json;
using RunTop.Core.Aggregation;

namespace RunTop.Core.Export;

public static class SpeedscopeExporter
{
    public static async Task WriteAsync(string outputPath, HotPathAggregator hotPaths, CancellationToken cancellationToken = default)
    {
        var entries = hotPaths.Top(50);
        var frameIndex = new Dictionary<string, int>();
        var frames = new List<object>();
        var samples = new List<int[]>();
        var weights = new List<int>();

        int FrameId(string name)
        {
            if (frameIndex.TryGetValue(name, out var id))
            {
                return id;
            }

            id = frames.Count;
            frameIndex[name] = id;
            frames.Add(new { name });
            return id;
        }

        foreach (var entry in entries)
        {
            var parts = entry.Stack.Split(" <- ", StringSplitOptions.RemoveEmptyEntries);
            var stack = new int[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                stack[i] = FrameId(parts[i].Trim());
            }

            samples.Add(stack);
            weights.Add(entry.Samples);
        }

        var document = new
        {
            schema = "https://www.speedscope.app/file-format/v1.json",
            shared = new { frames },
            profiles = new[]
            {
                new
                {
                    type = "sample",
                    name = "RunTop CPU",
                    unit = "count",
                    samples,
                    weights,
                },
            },
        };

        await using var stream = File.Create(outputPath);
        await JsonSerializer.SerializeAsync(stream, document, new JsonSerializerOptions
        {
            WriteIndented = true,
        }, cancellationToken);
    }
}
