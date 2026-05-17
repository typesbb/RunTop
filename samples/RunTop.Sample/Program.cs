// 用于演示 RunTop：CPU 热点、GC 压力、sync-over-async
// 运行: dotnet run --project samples/RunTop.Sample
// 另开终端: dotnet run --project src/RunTop -- attach -n RunTop.Sample

var mode = args.FirstOrDefault("mixed") ?? "mixed";

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

Console.WriteLine($"RunTop.Sample 模式={mode}  pid={Environment.ProcessId}");
Console.WriteLine("在另一终端: dotnet run --project src/RunTop -- attach -n RunTop.Sample");

var tasks = new List<Task>
{
    Task.Run(() => CpuLoop(cts.Token), cts.Token),
    Task.Run(() => GcPressureLoop(cts.Token), cts.Token),
};

if (mode is "sync" or "mixed")
{
    tasks.Add(Task.Run(() => SyncOverAsyncLoop(cts.Token), cts.Token));
}

await Task.WhenAll(tasks);

static void CpuLoop(CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        HotWork();
        Thread.Sleep(10);
    }
}

static void HotWork()
{
    var sum = 0.0;
    for (var i = 0; i < 500_000; i++)
    {
        sum += Math.Sqrt(i);
    }

    Thread.Sleep(0);
}

static void GcPressureLoop(CancellationToken token)
{
    var bag = new List<byte[]>();
    while (!token.IsCancellationRequested)
    {
        bag.Add(new byte[50_000]);
        if (bag.Count > 2000)
        {
            bag.Clear();
            GC.Collect(2, GCCollectionMode.Forced);
        }

        Thread.Sleep(50);
    }
}

static async Task SyncOverAsyncLoop(CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        await Task.Run(() =>
        {
            // 在线程池线程上同步等待 async — RunTop 应提示 SYNC_OVER_ASYNC
            SlowAsync().GetAwaiter().GetResult();
        }, token);
        await Task.Delay(200, token);
    }
}

static async Task SlowAsync()
{
    await Task.Delay(300);
}
