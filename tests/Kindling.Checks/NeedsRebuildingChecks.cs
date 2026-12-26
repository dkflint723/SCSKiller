using SCSKiller.Core;
using SCSKiller.Core.App;
using SCSKiller.Core.Games;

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

        // a layer of ReShade and one add-on, compiled through, then changed by one thing: whether it still matches
        bool StillMatches(string reShade = "d3d12.dll", string reShadeText = "reshade", string addon = "mod.addon64")
        {
            var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
            var written = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            ReShadeInstall Layer(string folder, string name, string text, string addonName)
            {
                var at = Directory.CreateDirectory(Path.Combine(dir, folder)).FullName;
                foreach (var (file, content) in new[] { (name, text), (addonName, "addon") })
                {
                    File.WriteAllText(Path.Combine(at, file), content);
                    File.SetLastWriteTimeUtc(Path.Combine(at, file), written);
                }
                return new(Path.Combine(at, name), true, null, null, [new(Path.Combine(at, addonName), null, AddonKind.ReplacesShaders)]);
            }
            try
            {
                var was = Layer("was", "d3d12.dll", "reshade", "mod.addon64");
                var now = Layer("now", reShade, reShadeText, addon);
                string?[] kept = [was.Fingerprint, was.ByteFingerprint, was.WriteTimeFingerprint];
                return kept.All(now.Matches) || (kept.Any(now.Matches) ? throw new InvalidOperationException("only some forms match") : false);
            }
            finally { Directory.Delete(dir, recursive: true); }
        }
        c.Check("needs rebuilding: ReShade's DLL renamed is the same HDR mod", () => StillMatches(reShade: "dxgi.dll"));
        c.Check("needs rebuilding: ReShade's DLL changed isn't", () => StillMatches() && !StillMatches(reShadeText: "reshade, updated"));
        c.Check("needs rebuilding: an add-on renamed isn't", () => StillMatches() && !StillMatches(addon: "other.addon64"));
    }
}
