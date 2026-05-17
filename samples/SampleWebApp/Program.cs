var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "SampleWebApp — use /sync or /gc");

app.MapGet("/sync", () =>
{
    SlowAsync().GetAwaiter().GetResult();
    return "sync-over-async done";
});

app.MapGet("/gc", () =>
{
    var list = new List<byte[]>();
    for (var i = 0; i < 500; i++)
    {
        list.Add(new byte[100_000]);
    }

    return $"allocated {list.Count} arrays";
});

app.Run();

static async Task SlowAsync()
{
    await Task.Delay(500);
}
