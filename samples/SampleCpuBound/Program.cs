Console.WriteLine($"SampleCpuBound pid={Environment.ProcessId}");
Console.WriteLine("runtop attach -n SampleCpuBound");

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

while (!cts.Token.IsCancellationRequested)
{
    var sum = 0.0;
    for (var i = 0; i < 2_000_000; i++)
    {
        sum += Math.Sqrt(i);
    }

    Thread.Sleep(20);
}
