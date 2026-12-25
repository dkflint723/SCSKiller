using System.Text;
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
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
