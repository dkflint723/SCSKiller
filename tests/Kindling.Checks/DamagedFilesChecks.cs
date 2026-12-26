using System.Reflection;
using System.Text;
using SCSKiller.Core;
using SCSKiller.Core.App;
using SCSKiller.Core.Games;
using SCSKiller.Core.Unreal;

namespace Kindling.Checks;

/// <summary>Files saved oddly, in part or damaged: Steam's manifests (<see cref="SteamManifests.Parse"/>, as the proxy's vdf_root
/// reads them) and app list (<see cref="SteamSource.Apps(string, IReadOnlySet{uint}?)"/>), a .utoc header
/// (<see cref="UnrealReader.Sane"/>) and settings.json (<see cref="AppStore.LeftOutKnown"/>).</summary>
static class DamagedFilesChecks
{
    const string Bom = "\uFEFF", Manifest = "\"AppState\"\n{\n\t\"appid\"\t\t\"10\"\n\t\"installdir\"\t\t\"Game\"\n}\n";

    // a shard of Steam's app list as SteamSource.Shards describes it, listing app (0: none) with the one key name = "x"
    static byte[] Shard(int i, uint app)
    {
        byte[] index = app == 0 ? [] : [.. BitConverter.GetBytes(app), 0, 0, 0, 0, 28, .. new byte[71]];
        byte[] keys = app == 0 ? [] : "name\0"u8.ToArray();
        byte[] data = app == 0 ? [] : [.. new byte[20], 1, 0, 0, 0, 0, (byte)'x', 0, 8];
        uint[] head = [0x0756442A, 1, (uint)i, 256, app == 0 ? 0u : 1, (uint)index.Length, app == 0 ? 0u : 1, (uint)keys.Length, (uint)data.Length, 0, 0];
        return [.. head.SelectMany(BitConverter.GetBytes), .. index, .. keys, .. data];
    }

    sealed class Source(Func<IReadOnlyList<Game>> list) : IGameSource
    {
        public Store Store => Store.Other;
        public IReadOnlyList<Game> Discover() => list();
    }

    // what a scan finds with these sources, the last list holding before
    static (List<Game> Found, Dictionary<string, Exception> Unresolved, bool Failed) Discovered(string dir, Game before, params IGameSource[] sources)
    {
        ScsKiller.LedgerDir = Path.Combine(dir, "data", "armed");
        var core = new ScsKiller(sources, CacheDeleteChecks.FakeGpu.New(), null!, null!, null!, Path.Combine(dir, "data"), null)
        {
            LocalAppData = Path.Combine(dir, "Local"), CompileRunning = () => false,
        };
        Func<IGameSource, IReadOnlyList<Game>> list = s => s.Discover();
        return ((List<Game>, Dictionary<string, Exception>, bool))typeof(ScsKiller).GetMethod("Discover", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(core, [new List<Game> { before }, list, false])!;
    }

    static void StoreUnread(Checker c, string dir)
    {
        var install = Directory.CreateDirectory(Path.Combine(dir, "Held")).FullName;
        var exe = Path.Combine(install, "Held.exe");
        File.WriteAllText(exe, "");
        var held = new Game("x:held", "Held", Store.Other, install, exe, "1");
        var throws = new Source(() => throw new IOException("locked"));
        Source Lists(params Game[] games) => new(() => games);

        c.Check("damaged files: a store that can't be read keeps its games", () =>
            Discovered(dir, held, throws) is (var found, _, true) && found is [{ Id: "x:held" }]);
        c.Check("damaged files: a store that lists nothing drops the game", () =>
            Discovered(dir, held, Lists()) is (var found, _, false) && found is []);
        c.Check("damaged files: a game another source of the store lists is listed once, as that one has it", () =>
            Discovered(dir, held, throws, Lists(held with { Version = "2" })) is (var after, _, true) && after is [{ Version: "2" }]
            && Discovered(dir, held, Lists(held with { Version = "2" }), throws) is (var first, _, true) && first is [{ Version: "2" }]
            && Discovered(dir, held, throws, throws) is (var twice, _, true) && twice is [{ Version: "1" }]);
        c.Check("damaged files: a store that can't be read doesn't bring back a game whose exe is gone", () =>
        {
            File.Delete(exe);
            return Discovered(dir, held, throws) is (var found, _, true) && found is [];
        });
    }

    static void ManifestLocked(Checker c, string dir)
    {
        var root = Path.Combine(dir, "Steam");
        var install = Directory.CreateDirectory(Path.Combine(root, "steamapps", "common", "Game")).FullName;
        var acf = Path.Combine(root, "steamapps", "appmanifest_10.acf");
        File.WriteAllText(acf, Manifest);   // no StateFlags: read, it isn't an installed game
        var exe = Path.Combine(install, "Game.exe");
        File.WriteAllText(exe, "");
        var known = new Game("steam:10", "Game", Store.Steam, install, exe, "1");
        var source = new SteamSource(root);

        c.Check("damaged files: a Steam manifest that reads as not installed drops the game", () => Discovered(dir, known, source) is (var found, _, false) && found is []);
        c.Check("damaged files: a scan keeps the game of a Steam manifest that can't be read now, a look at the store alone doesn't list it", () =>
        {
            using (File.Open(acf, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                return Discovered(dir, known, source) is (var found, _, _) && found is [{ Id: "steam:10", Version: "1" }] && source.Discover().Count == 0;
        });
    }

    public static void Run(Checker c)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            bool Reads(string text)
            {
                var acf = Path.Combine(dir, "appmanifest_10.acf");
                File.WriteAllBytes(acf, Encoding.UTF8.GetBytes(text));
                return SteamManifests.Parse(acf, out _) is (10, "Game", 0);
            }
            c.Check("damaged files: a Steam manifest reads with one BOM and NULs at its end", () =>
                Reads(Manifest) && Reads(Bom + Manifest) && Reads(Manifest + "\0\0\0") && Reads(Bom + Manifest + "\0"));
            c.Check("damaged files: a Steam manifest with any other BOM or NUL doesn't", () =>
                Reads(Manifest) && !Reads(Bom + Bom + Manifest) && !Reads("\0" + Manifest) && !Reads("\0\0") && !Reads(Bom)
                && !Reads(Manifest.Replace("Game", "\0ame")) && !Reads(Manifest + "\0x"));

            Dictionary<uint, Dictionary<string, object>>? AppsWithout(string name, int absent)
            {
                var appinfo = Path.Combine(dir, name, "appinfo.vdf");
                var shards = Directory.CreateDirectory(SteamSource.ShardDir(appinfo)).FullName;
                for (var i = 0; i < 256; i++)
                    if (i != absent) File.WriteAllBytes(SteamSource.ShardPath(shards, i), Shard(i, i == SteamSource.ShardOf(10) ? 10u : 0));
                return SteamSource.Apps(appinfo, new HashSet<uint> { 10 });
            }
            var own = SteamSource.ShardOf(10);
            c.Check("damaged files: Steam's app list gives an app with all its files there", () => AppsWithout("whole", -1)?[10]["name"] is "x");
            c.Check("damaged files: Steam's app list gives an app when another app's file isn't there", () => AppsWithout("other", own ^ 1)?[10]["name"] is "x");
            c.Check("damaged files: Steam's app list leaves out an app whose own file isn't there", () => AppsWithout("own", own) is { Count: 0 });

            bool Sane(uint headerSize)
            {
                var toc = new byte[200];
                toc[16] = 5;
                BitConverter.TryWriteBytes(toc.AsSpan(20), headerSize);
                var utoc = Path.Combine(dir, "global.utoc");
                File.WriteAllBytes(utoc, toc);
                return UnrealReader.Sane(utoc);
            }
            c.Check("damaged files: a .utoc whose header is longer than the file isn't read", () => Sane(144) && !Sane(201) && !Sane(0x80000090));

            c.Check("damaged files: after a damaged settings.json the left-out folders are known again once a save succeeds", () =>
            {
                var path = Path.Combine(dir, "settings.json");
                File.WriteAllText(path, "{\"LeftOutFolders\":[\"C:\\\\Games\",");
                var store = new AppStore(dir);
                var settings = store.LoadSettings();
                var before = store.LeftOutKnown;
                var refused = false;
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    try { store.SaveSettings(settings); }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { refused = true; }
                var after = store.LeftOutKnown;
                store.SaveSettings(settings);
                return !before && refused && !after && store.LeftOutKnown && settings.LeftOutFolders is ["C:\\Games"];
            });

            StoreUnread(c, dir);
            ManifestLocked(c, dir);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
