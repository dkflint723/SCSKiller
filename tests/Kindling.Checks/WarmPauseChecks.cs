using SCSKiller.Core;
using SCSKiller.Core.Warming;

namespace Kindling.Checks;

/// <summary>A compile runs as several processes in a row: a pause that comes after one ended holds the next one
/// (<see cref="WarmRun.Pause"/>). The processes are stand-ins that print a warm's lines.</summary>
static class WarmPauseChecks
{
    sealed class FakeProcess(string output, Task<int?> exited) : IWarmProcess
    {
        public List<bool> Suspends { get; } = [];
        public TextReader Output { get; } = new StringReader(output);
        public Task<int?> Exited => exited;
        public bool HasExited => exited.IsCompleted;
        public void Suspend(bool suspend) => Suspends.Add(suspend);
        public void Kill() { }
    }

    sealed class FakeHost(Func<Task> afterFirst) : IWarmHost
    {
        public List<FakeProcess> Processes { get; } = [];
        public TaskCompletionSource SecondStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<int?> SecondExit { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string WarmPath(string host) => host;
        public string HostPath(string warm) => warm;
        public IReadOnlyList<string> StopArgs => [];
        public IReadOnlyList<string> AdapterArgs(GpuInfo gpu) => [];
        public void Stop() { }
        public void Dispose() { }

        public IWarmProcess Start(string exe, IReadOnlyList<string> args, IReadOnlyDictionary<string, string> env, Action<string> errorLine)
        {
            const string start = "{\"event\":\"start\",\"total\":10}\n";
            Processes.Add(Processes.Count == 0
                ? new(start + "{\"event\":\"retry\",\"reason\":\"memory\",\"from\":5,\"done\":5,\"total\":10}\n", Task.FromResult<int?>(0))
                : new(start + "{\"event\":\"done\",\"done\":10,\"total\":10}\n", SecondExit.Task));
            if (Processes.Count == 2) SecondStarted.TrySetResult();
            return Processes[^1];
        }

        // between the two processes: the first has exited, the second hasn't started
        public async Task<ProcessEnd> AfterProcess(Action<string> note)
        {
            if (Processes.Count == 1) await afterFirst();
            return ProcessEnd.None;
        }
    }

    // what the second process was told (true: suspend), and how the run ended
    static (List<bool> Suspends, WarmOutcome Outcome) Ran(Action<WarmRun> between, Action<WarmRun> during)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var made = new TaskCompletionSource<WarmRun>(TaskCreationOptions.RunContinuationsAsynchronously);
            var host = new FakeHost(async () => between(await made.Task));
            var run = new WarmRun(host, CacheDeleteChecks.FakeGpu.New(), new GpuInfo(GpuVendor.Nvidia, "Test GPU", "1.0", 1, 0), "warm.exe",
                new Game("g", "Game", Store.Steam, "", "Game.exe"), dir, new WarmOptions(1, WarmPriority.Idle), null, TimeSpan.FromSeconds(30), null, 3, 100, null);
            made.SetResult(run);
            host.SecondStarted.Task.WaitAsync(TimeSpan.FromSeconds(30)).Wait();
            during(run);
            host.SecondExit.SetResult(0);
            return (host.Processes[1].Suspends, run.Completion.WaitAsync(TimeSpan.FromSeconds(30)).Result.Outcome);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    public static void Run(Checker c)
    {
        c.Check("pause: between two compile processes it holds the next one, and Resume lets it go on", () =>
            Ran(r => r.Pause(), r => r.Resume()) is ([true, false], WarmOutcome.Completed));
        c.Check("pause: one resumed before the next process starts doesn't hold it", () =>
            Ran(r => { r.Pause(); r.Resume(); }, _ => { }) is ([], WarmOutcome.Completed));
        c.Check("pause: a compile never paused is never held", () => Ran(_ => { }, _ => { }) is ([], WarmOutcome.Completed));
    }
}
