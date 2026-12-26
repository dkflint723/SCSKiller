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

    const string Opening = "{\"event\":\"start\",\"total\":10}\n";

    sealed class FakeHost(Func<Task> afterFirst,
        string first = Opening + "{\"event\":\"retry\",\"reason\":\"memory\",\"from\":5,\"done\":5,\"total\":10}\n",
        string second = "{\"event\":\"done\",\"done\":10,\"total\":10}\n", int firstExit = 0) : IWarmHost
    {
        public List<FakeProcess> Processes { get; } = [];
        public List<IReadOnlyList<string>> Args { get; } = [];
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
            Args.Add(args);
            Processes.Add(Processes.Count == 0 ? new(first, Task.FromResult<int?>(firstExit)) : new(Opening + second, SecondExit.Task));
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

    // a whole run over those two processes' lines
    static (WarmResult Result, FakeHost Host) Finished(string first, string second = "{\"event\":\"done\",\"done\":10,\"total\":10}\n",
        int firstExit = 0, long startAt = 0, bool vulkan = false, string[]? extra = null, bool stop = false)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var made = new TaskCompletionSource<WarmRun>(TaskCreationOptions.RunContinuationsAsynchronously);
            var host = new FakeHost(async () => { if (stop) (await made.Task).Stop(); }, first, second, firstExit);
            host.SecondExit.SetResult(0);
            // a Vulkan warm sizes its cache folder: the test's own, never the PC's
            var run = new WarmRun(host, CacheDeleteChecks.FakeGpu.New(), new GpuInfo(GpuVendor.Nvidia, "Test GPU", "1.0", 1, 0), "warm.exe",
                new Game("g", "Game", Store.Steam, "", "Game.exe"), dir, new WarmOptions(1, WarmPriority.Idle, startAt, Vulkan: vulkan), null, TimeSpan.FromSeconds(30), null, 3, 100,
                new Dictionary<string, string> { ["__GL_SHADER_DISK_CACHE_PATH"] = dir }, extra);
            made.SetResult(run);
            return (run.Completion.WaitAsync(TimeSpan.FromSeconds(30)).Result, host);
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

        const string error = "{\"event\":\"error\",\"message\":\"NVIDIA Aftermath: boom\"}\n";
        c.Check("aftermath: a process that ends in an error starting it is run again without it, from the first item", () =>
        {
            var (r, host) = Finished(error, firstExit: 1, startAt: 4, extra: ["--aftermath", "am.dll", "--aftermath-init", "1,0,1,0"]);
            string At(int n) => host.Args[n][host.Args[n].ToList().IndexOf("--start") + 1];
            return host.Args is [var a, var b] && a.Contains("--aftermath") && !b.Contains("--aftermath") && !b.Contains("--aftermath-init")
                && (At(0), At(1)) is ("4", "0") && r is { AftermathDropped: true, Outcome: WarmOutcome.Completed };
        });
        c.Check("aftermath: the same error in a compile without it fails it", () =>
        {
            var (r, host) = Finished(error, firstExit: 1, startAt: 4);
            return host.Args.Count == 1 && r is { AftermathDropped: false, Outcome: WarmOutcome.Failed, Error: "NVIDIA Aftermath: boom" };
        });
        c.Check("aftermath: the same error once a stop came ends it as stopped where it began", () =>
        {
            bool Stops(string first) => Finished(first, firstExit: 1, startAt: 4, extra: ["--aftermath", "am.dll", "--aftermath-init", "1,0,1,0"], stop: true) is var (r, host)
                && host.Args.Count == 1 && r is { AftermathDropped: false, Outcome: WarmOutcome.Stopped, Done: 4, Error: null };
            return Stops(error) && Stops(Opening + error);
        });

        const string retry = Opening + "{\"event\":\"retry\",\"reason\":\"memory\",\"from\":5,\"done\":5,\"total\":10,\"unsupported\":2}\n";
        const string done = "{\"event\":\"done\",\"done\":10,\"total\":10,\"unsupported\":1}\n";
        c.Check("unsupported: a compile of two processes counts both's", () => Finished(retry, done).Result is { Unsupported: 3, Outcome: WarmOutcome.Completed });
        c.Check("unsupported: a process that ends without a last line counts none of its own", () =>
            Finished(retry, "{\"event\":\"progress\",\"done\":7,\"total\":10,\"unsupported\":1}\n").Result is { Unsupported: 2, Outcome: WarmOutcome.Failed });
        c.Check("unsupported: a Vulkan compile's processes each count the whole archive: the last one's", () =>
            Finished(retry, done, vulkan: true).Result is { Unsupported: 1, Outcome: WarmOutcome.Completed });
    }
}
