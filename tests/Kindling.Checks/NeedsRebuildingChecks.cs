using SCSKiller.Core;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>The Library's Needs rebuilding view (<see cref="LibraryShow.NeedsRebuilding"/>), which the driver-update notification's
/// Choose per game opens: the games whose row says Needs rebuilding.</summary>
static class NeedsRebuildingChecks
{
    static GameState Game(GameStatus status) => new(new Game("g", "Game", Store.Steam, "", ""), null, AntiCheat.None, status, "",
        null, null, null, null, null, null, null, false, null);

    public static void Run(Checker c)
    {
        c.Check("needs rebuilding view: a game that needs a rebuild shows", () => Library.Shows(Game(GameStatus.Stale), LibraryShow.NeedsRebuilding));
        c.Check("needs rebuilding view: a game ready for its first compile doesn't", () => !Library.Shows(Game(GameStatus.Ready), LibraryShow.NeedsRebuilding));
        c.Check("needs rebuilding view: a compiled game doesn't", () => !Library.Shows(Game(GameStatus.Warmed), LibraryShow.NeedsRebuilding));
        c.Check("needs rebuilding view: an unsupported game doesn't", () => !Library.Shows(Game(GameStatus.Unsupported), LibraryShow.NeedsRebuilding));
        c.Check("needs rebuilding view: Ready to compile still lists both", () =>
            Library.Shows(Game(GameStatus.Stale), LibraryShow.ReadyToCompile) && Library.Shows(Game(GameStatus.Ready), LibraryShow.ReadyToCompile));
    }
}
