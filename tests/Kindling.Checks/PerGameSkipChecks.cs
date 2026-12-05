using SCSKiller.Core;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>Per-game Skip and When idle for games waiting on a driver-update rebuild: the skip store's merge
/// (<see cref="ScsKiller.SkipOne"/>, <see cref="ScsKiller.Skipped"/>) and the Library row's rules (<see cref="ScsKiller.ShowsLater"/>,
/// <see cref="ScsKiller.SkippedRebuildNote"/>).</summary>
static class PerGameSkipChecks
{
    static GameState Game(GameStatus status, bool unreached = false) => new(new Game("g", "Game", Store.Steam, "", ""), null, AntiCheat.None, status, "",
        null, null, null, null, null, null, null, false, null) { CompileUnreached = unreached };

    public static void Run(Checker c)
    {
        var stored = new Dictionary<string, string> { ["a"] = "driver1|a-build", ["b"] = "driver1|b-build" };
        c.Check("per-game skip: one game's skip is added and the others are kept", () =>
            ScsKiller.SkipOne(stored, "c", "driver1|c-build") is var d && d.Count == 3 && d["a"] == "driver1|a-build" && d["b"] == "driver1|b-build" && d["c"] == "driver1|c-build");
        c.Check("per-game skip: a game skipped again replaces only its own entry", () =>
            ScsKiller.SkipOne(stored, "a", "driver2|a-build") is var d && d.Count == 2 && d["a"] == "driver2|a-build" && d["b"] == "driver1|b-build");
        c.Check("per-game skip: the stored list itself is left as it was", () =>
        {
            ScsKiller.SkipOne(stored, "c", "driver1|c-build");
            return stored.Count == 2 && !stored.ContainsKey("c");
        });
        c.Check("per-game skip: a game counts as skipped for the driver and build it was skipped for", () => ScsKiller.Skipped(stored, "a", "driver1|a-build"));
        c.Check("per-game skip: not after the driver or the game build changed", () => !ScsKiller.Skipped(stored, "a", "driver2|a-build"));
        c.Check("per-game skip: not a game never skipped, which still counts toward the notification", () => !ScsKiller.Skipped(stored, "c", "driver1|c-build"));

        c.Check("library row: Later shows on a game waiting on its rebuild, not in the queue", () => ScsKiller.ShowsLater(Game(GameStatus.Stale), waitsOnRebuild: true, queued: false));
        c.Check("library row: not once it is in the queue", () => !ScsKiller.ShowsLater(Game(GameStatus.Stale), waitsOnRebuild: true, queued: true));
        c.Check("library row: not on a game stale for another reason", () => !ScsKiller.ShowsLater(Game(GameStatus.Stale), waitsOnRebuild: false, queued: false));
        c.Check("library row: not on a game whose compile didn't help", () => !ScsKiller.ShowsLater(Game(GameStatus.Stale, unreached: true), waitsOnRebuild: true, queued: false));
        c.Check("library row: a skipped game waiting on its rebuild says so", () => ScsKiller.SkippedRebuildNote(waitsOnRebuild: true, skipped: true, queued: false) == "Skipped for this driver");
        c.Check("library row: no note when it isn't skipped", () => ScsKiller.SkippedRebuildNote(waitsOnRebuild: true, skipped: false, queued: false) == null);
        c.Check("library row: no note once it no longer waits on a rebuild", () => ScsKiller.SkippedRebuildNote(waitsOnRebuild: false, skipped: true, queued: false) == null);
        c.Check("library row: no note once a skipped game is queued after all", () => ScsKiller.SkippedRebuildNote(waitsOnRebuild: true, skipped: true, queued: true) == null);

        // the skips' file read and written under its gate: two skips one after the other both stay; null leaves it as it is
        c.Check("skip file: a second skip keeps the first, and a change of nothing writes nothing", () =>
        {
            var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var store = new AppStore(dir);
                store.UpdateDismissed(_ => null);
                var none = !File.Exists(Path.Combine(dir, "dismissed.json"));
                store.UpdateDismissed(d => ScsKiller.SkipOne(d, "a", "driver1|a-build"));
                store.UpdateDismissed(d => ScsKiller.SkipOne(d, "b", "driver1|b-build"));
                return none && store.LoadDismissed() is { Count: 2 } d && d["a"] == "driver1|a-build" && d["b"] == "driver1|b-build";
            }
            finally { Directory.Delete(dir, recursive: true); }
        });
    }
}
