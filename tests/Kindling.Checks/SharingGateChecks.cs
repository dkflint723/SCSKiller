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

    // requests one daily check makes at the fake server, turned on, for a build of this version
    static int DailyCheckRequests(string version)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        try
        {
            var server = new Counting();
            new ActiveCheck(dir, () => true, SCSKiller.Core.GpuVendor.Nvidia, AppVersion.Parse(version), new RouteFailover(server, [new Uri("http://127.0.0.1:9/")])).SendAsync().Wait();
            return server.Requests;
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true); }
    }

    // the Avalonia app's start flow, dialogs and Settings, read as text: they never name the daily-check setting, so none
    // writes an answer to the shared settings.json however it is spelled
    static bool WritesNoDailyCheck([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        new[] { Path.Combine("SCSKiller.Ui.Models", "StartFlow.cs"), Path.Combine("SCSKiller.Ui.Models", "SettingsVm.cs"), Path.Combine("SCSKiller.Ui", "StartDialogs.cs"),
                Path.Combine("SCSKiller.Ui", "Pages", "SettingsPage.axaml"), Path.Combine("SCSKiller.Ui", "Pages", "SettingsPage.axaml.cs") }
            .All(f => !File.ReadAllText(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", f)).Contains("ActiveCheck"));

    static bool HasNoSupportPopup([System.Runtime.CompilerServices.CallerFilePath] string here = "")
    {
        var src = Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src");
        return !File.Exists(Path.Combine(src, "SCSKiller.Ui.Models", "SupportPopup.cs"))
            && Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
                // Contracts.cs declares the fields, kept for an official install's settings.json
                .Where(f => Path.GetFileName(f) != "Contracts.cs" && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .All(f => File.ReadAllText(f) is var t && !t.Contains("SupportFirstUse") && !t.Contains("SupportAsks") && !t.Contains("SupportAskedAt"));
    }

    sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    // requests a send path made at the fake server, with sharing on or off, in a game folder holding the files it reads
    static int Requests(bool on, Func<Sharing, string, Task> send)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        var game = Path.Combine(dir, "game");
        Directory.CreateDirectory(game);
        try
        {
            File.WriteAllBytes(Path.Combine(game, "recording.db"), new byte[4096]);
            File.WriteAllBytes(Path.Combine(game, "recording.foz"), new byte[4096]);
            var server = new Counting();
            send(new Sharing(dir, () => on, new RouteFailover(server, [new Uri("http://127.0.0.1:9/")])), game).Wait();
            return server.Requests;
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    public static void Run(Checker c)
    {
        c.Check("sharing gate: asking the server what it takes goes while sharing is on", () => Requests(true, (s, _) => s.AcceptsAsync("identity")) > 0);
        c.Check("sharing gate: not while it is off", () => Requests(false, (s, _) => s.AcceptsAsync("identity")) == 0);
        var meta = () => new UploadMeta("steam:1@2", new string('a', 40));
        // ShareAsync and SharePacksAsync need a real recording or pack to send at all, so only the Vulkan path is checked here
        c.Check("sharing gate: a Vulkan recording upload goes while sharing is on", () => Requests(true, (s, g) => s.ShareVulkanAsync(g, "steam:1@2", meta)) > 0);
        c.Check("sharing gate: no Vulkan recording upload while sharing is off", () => Requests(false, (s, g) => s.ShareVulkanAsync(g, "steam:1@2", meta)) == 0);
        c.Check("sharing gate: a report the server took isn't sent again when its stamp can't be written", () =>
        {
            var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
            var game = Path.Combine(dir, "game");
            Directory.CreateDirectory(Path.Combine(game, Sharing.ReportedFile));   // a folder where the stamp goes: writing it fails
            try
            {
                var server = new Counting();
                var clock = new Clock();
                var sharing = new Sharing(dir, () => true, new RouteFailover(server, [new Uri("http://127.0.0.1:9/")]), clock);
                var sent = sharing.ReportAsync(game, "warm1", () => Report).Result;
                clock.Now += TimeSpan.FromMinutes(10);   // past any back-off
                sharing.ReportAsync(game, "warm1", () => Report).Wait();
                return sent && server.Requests == 1;
            }
            finally { Directory.Delete(dir, recursive: true); }
        });
        c.Check("sharing gate: the daily check needs the fork opt-in (Avalonia app)", () => DailyCheckNeedsOptIn(Path.Combine("SCSKiller.Ui", "App.axaml.cs")));
        c.Check("sharing gate: the daily check needs the fork opt-in (WinUI app)", () => DailyCheckNeedsOptIn(Path.Combine("SCSKiller.App", "App.xaml.cs")));
        c.Check("daily check: an official release's version sends it when on", () => DailyCheckRequests("1.4.9") == 1);
        c.Check("daily check: a Kindling (-dkfork) version never sends it, even when on", () => DailyCheckRequests("1.4.9-dkfork.1") == 0);
        c.Check("daily check: Kindling's welcome, start questions and Settings leave the shared answer alone", () => WritesNoDailyCheck());
        c.Check("support popup: Kindling has none and leaves the shared state alone", () => HasNoSupportPopup());
        c.Check("support popup: settings.json keeps an official install's state", () =>
            new[] { "SupportFirstUse", "SupportAsks", "SupportAskedAt" }.All(p => typeof(SCSKiller.Core.Settings).GetProperty(p) != null));
        c.Check("sharing gate: no fork.json is off", () => !Fork(null).ShareRecordings);
        c.Check("sharing gate: a damaged fork.json is off", () => !Fork("{ not json").ShareRecordings);
        c.Check("sharing gate: a ticked fork.json is on", () => Fork("""{"ShareRecordings":true}""").ShareRecordings);
        // an official build saving settings.json drops keys it doesn't know: this build's own settings live in fork.json
        c.Check("fork settings: hide unsupported and key lookups are read from fork.json, not settings.json", () =>
            Fork("""{"HideUnsupported":true,"LookUpKeysOnline":true}""") is { HideUnsupported: true, LookUpKeysOnline: true }
            && Fork(null) is { HideUnsupported: false, LookUpKeysOnline: false }
            && typeof(SCSKiller.Core.Settings).GetProperty("HideUnsupported") == null && typeof(SCSKiller.Core.Settings).GetProperty("LookUpKeysOnline") == null);
        var old = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, System.Text.Json.JsonElement>>("""{"HideUnsupported":true,"LookUpKeysOnline":false,"Other":1}""");
        c.Check("fork settings: an earlier build's values in settings.json are carried over once", () =>
            ScsKiller.CarriedOver(new(), old) is { HideUnsupported: true, LookUpKeysOnline: false, SettingsMoved: true }
            && ScsKiller.CarriedOver(new(), null) is { HideUnsupported: false, LookUpKeysOnline: false, SettingsMoved: true });
        c.Check("fork settings: once carried over, the old keys leave settings.json; others stay", () =>
            ScsKiller.WithoutMoved(old) is { Count: 1 } rest && rest.ContainsKey("Other")
            && ScsKiller.WithoutMoved(rest) == null && ScsKiller.WithoutMoved(null) == null);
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
