using System.Net;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>This unofficial build's sharing opt-in: fork.json off unless ticked (<see cref="AppStore.LoadFork"/>), and a launch
/// report (<see cref="Sharing.ReportAsync"/>) sent only while sharing is on, counted at a fake server.</summary>
static class SharingGateChecks
{
    sealed class Counting : HttpMessageHandler
    {
        public int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    static readonly OutcomeReport Report = new("hash", "nvidia", null, null, "0.0.0-dkfork.1", null, 1);

    // requests the fake server got for one launch report; enabled is asked at each check
    static int Sent(Func<bool> enabled, Func<OutcomeReport?>? report = null)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var server = new Counting();
            var sharing = new Sharing(dir, enabled, new RouteFailover(server, [new Uri("http://127.0.0.1:9/")]));
            sharing.ReportAsync(Path.Combine(dir, "game"), "warm1", report ?? (() => Report)).Wait();
            return server.Requests;
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    static ForkSettings Fork(string? json)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            if (json != null) File.WriteAllText(Path.Combine(dir, ForkBuild.SettingsFile), json);
            return new AppStore(dir).LoadFork();
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    // the daily check's sharing switch in an app's startup source (read as text: it is wired there, not in Core)
    static bool DailyCheckNeedsOptIn(string app, [System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        File.ReadLines(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", app))
            .Where(l => l.Contains("new ActiveCheck(")).ToList() is [var line] && line.Contains("&& real.ForkSettings.ShareRecordings");

    public static void Run(Checker c)
    {
        c.Check("sharing gate: the daily check needs the fork opt-in (Avalonia app)", () => DailyCheckNeedsOptIn(Path.Combine("SCSKiller.Ui", "App.axaml.cs")));
        c.Check("sharing gate: the daily check needs the fork opt-in (WinUI app)", () => DailyCheckNeedsOptIn(Path.Combine("SCSKiller.App", "App.xaml.cs")));
        c.Check("sharing gate: no fork.json is off", () => !Fork(null).ShareRecordings);
        c.Check("sharing gate: a damaged fork.json is off", () => !Fork("{ not json").ShareRecordings);
        c.Check("sharing gate: a ticked fork.json is on", () => Fork("""{"ShareRecordings":true}""").ShareRecordings);
        c.Check("sharing gate: a launch report goes while sharing is on", () => Sent(() => true) > 0);
        c.Check("sharing gate: no launch report while sharing is off", () => Sent(() => false) == 0);
        var on = true;
        c.Check("sharing gate: sharing turned off while the report is read sends nothing", () =>
            Sent(() => on, () => { on = false; return Report; }) == 0);
        c.Check("sharing gate: turned back on, the report goes at once (no wait from the stop)", () =>
        {
            var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var server = new Counting();
                var share = true;
                var sharing = new Sharing(dir, () => share, new RouteFailover(server, [new Uri("http://127.0.0.1:9/")]));
                var stopped = sharing.ReportAsync(Path.Combine(dir, "game"), "warm1", () => { share = false; return Report; }).Result;
                share = true;
                return !stopped && server.Requests == 0 && sharing.ReportAsync(Path.Combine(dir, "game"), "warm1", () => Report).Result && server.Requests > 0;
            }
            finally { Directory.Delete(dir, recursive: true); }
        });
    }
}
