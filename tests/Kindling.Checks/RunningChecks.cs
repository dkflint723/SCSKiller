using System.Reflection;
using SCSKiller.Core;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>What shows as running: a stored state follows the watcher, a game's exit is handled for each game on its own, and
/// a crash reporter left open isn't the game. Temp folders and made-up process lists only.</summary>
static class RunningChecks
{
    sealed class Lines : List<string>, IProgress<string>
    {
        public void Report(string value) => Add(value);
    }

    static GameState State(string id, string exe, bool playing) =>
        new(new Game(id, id, Store.Other, Path.GetDirectoryName(exe)!, exe), null, AntiCheat.None, GameStatus.Ready, "",
            null, null, null, null, null, null, null, false, null) { Playing = playing };

    static void Set(ScsKiller core, string field, object value) =>
        typeof(ScsKiller).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(core, value);

    static T Call<T>(ScsKiller core, string method, params object[] args) =>
        (T)typeof(ScsKiller).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(core, args)!;

    public static void Run(Checker c)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        var scope = Busy.Scope;
        Busy.Scope = ".test-" + Guid.NewGuid().ToString("N");
        ScsKiller.LedgerDir = Path.Combine(dir, "data", "armed");
        try
        {
            string Exe(string folder, string name)
            {
                var path = Path.Combine(dir, folder, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "");
                return path;
            }
            var log = new Lines();
            ScsKiller Core() => new([], CacheDeleteChecks.FakeGpu.New(), null!, null!, null!, Path.Combine(dir, "data"), null)
            {
                LocalAppData = Path.Combine(dir, "Local"), CompileRunning = () => false, ManageRecorders = false, CheckPlans = false,
                RunningGameExes = () => new HashSet<string>(), Processes = _ => [], ProcessPath = _ => null, Log = log,
            };

            c.Check("running: a stored state shows whether the game plays now, not when it was read", () =>
            {
                var core = Core();
                Set(core, "_playing", new HashSet<string> { "on" });
                return !Call<GameState>(core, "WithVerdict", State("off", Exe("off", "Off.exe"), playing: true)).Playing
                    && Call<GameState>(core, "WithVerdict", State("on", Exe("on", "On.exe"), playing: false)).Playing;
            });

            // two games that just closed; reading a's record fails, or doesn't
            bool Ends(bool locked)
            {
                log.Clear();
                var core = Core();
                Set(core, "_games", new List<GameState> { State("a", Exe("a", "A.exe"), playing: true), State("b", Exe("b", "B.exe"), playing: true) });
                Set(core, "_playing", new HashSet<string> { "a", "b" });
                var changed = new List<GameState>();
                core.GameChanged += changed.Add;
                core.PollGames();
                if (locked) core.Store.LoadingGame = id => { if (id == "a") throw new IOException("state.json is locked"); };
                core.PollGames();
                core.Store.LoadingGame = null;
                return core.Games.All(s => !s.Playing) && changed.Any(s => s.Game.Id == "a" && !s.Playing) && changed.Any(s => s.Game.Id == "b" && !s.Playing)
                    && log.Any(l => l == "a: handling its exit failed: state.json is locked") == locked;
            }
            c.Check("running: two games that closed both show as closed", () => Ends(locked: false));
            c.Check("running: one game's exit that fails still shows it closed and handles the other", () => Ends(locked: true));

            c.Check("running: one game's start that fails still shows it running and the closed one closed", () =>
            {
                log.Clear();
                var core = Core();
                Set(core, "_games", new List<GameState> { State("a", Exe("a", "A.exe"), playing: true), State("new", Exe("new", "New.exe"), playing: false) });
                Set(core, "_playing", new HashSet<string> { "a" });
                core.PollGames();
                core.RunningGameExes = () => new HashSet<string> { "New.exe" };
                core.Store.LoadingGame = id => { if (id == "new") throw new IOException("state.json is locked"); };
                core.PollGames();
                core.Store.LoadingGame = null;
                return core.Games.Single(s => s.Game.Id == "new").Playing && !core.Games.Single(s => s.Game.Id == "a").Playing
                    && log.Contains("new: handling its start failed: state.json is locked");
            });

            bool Plays(string gameExe, string process)
            {
                var core = Core();
                var exe = Exe("p-" + gameExe, gameExe);
                Exe("p-" + gameExe, process);
                core.Processes = _ => [(1, 0, process)];
                return Call<bool>(core, "RunsFromItsFolder", State("p", exe, playing: false).Game, Array.Empty<GameState>().ToLookup(s => s.Game.Id));
            }
            c.Check("running: another exe of the game's folder is the game", () => Plays("Game.exe", "Game-Win64.exe"));
            c.Check("running: a crash reporter left open isn't", () => !Plays("Game.exe", "CrashReportClient.exe"));
            c.Check("running: the game's own exe counts whatever its name", () => Plays("setup.exe", "setup.exe"));
        }
        finally
        {
            Busy.Scope = scope;
            // the app's work after a first poll or a game's exit runs on in the background: it may hold the folder, or make it again
            for (var i = 0; i < 50 && Directory.Exists(dir); i++)
            {
                try { Directory.Delete(dir, recursive: true); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                Thread.Sleep(100);
            }
        }
    }
}
