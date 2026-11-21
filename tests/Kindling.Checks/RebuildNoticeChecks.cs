using SCSKiller.Core;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>Which games wait on a driver-update rebuild (<see cref="ScsKiller.WaitsOnRebuild"/>), the rule the rebuild list and the
/// notice at a game's start share, and that notice's text.</summary>
static class RebuildNoticeChecks
{
    static GameState Game(GameStatus status, string? noStutter = null) => new(new Game("g", "Game", Store.Steam, "", ""), null, AntiCheat.None, status, "",
        null, null, null, null, null, null, null, false, null) { NoStutter = noStutter };

    public static void Run(Checker c)
    {
        c.Check("rebuild notice: a game stale from a driver update waits on its rebuild", () => ScsKiller.WaitsOnRebuild(Game(GameStatus.Stale), driverStale: true));
        c.Check("rebuild notice: a game stale for another reason doesn't", () => !ScsKiller.WaitsOnRebuild(Game(GameStatus.Stale), driverStale: false));
        c.Check("rebuild notice: a compiled game doesn't, whatever its driver mark says", () => !ScsKiller.WaitsOnRebuild(Game(GameStatus.Warmed), driverStale: true));
        c.Check("rebuild notice: a game listed as not stuttering doesn't", () => !ScsKiller.WaitsOnRebuild(Game(GameStatus.Stale, "no shader stutter"), driverStale: true));
        c.Check("rebuild notice: its text", () => ScsKiller.RebuildNotice("Halo") ==
            ("Halo started before its rebuild.", "The driver update cleared its compiled shaders, so it may stutter until Kindling rebuilds it."));
    }
}
