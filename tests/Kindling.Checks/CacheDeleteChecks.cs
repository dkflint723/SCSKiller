using System.Reflection;
using SCSKiller.Core;
using SCSKiller.Core.App;
using SCSKiller.Core.Vendors;

namespace Kindling.Checks;

/// <summary>What a Cache page delete may take (<see cref="ScsKiller.DeleteCaches"/>), run on a temp folder's stand-in for the
/// driver's cache: its locks, data folder and recorder ledger are the check's own, never this PC's.</summary>
static class CacheDeleteChecks
{
    /// <summary>A vendor with the caps of none in particular: <see cref="ScsKiller"/> and a warm only read these.</summary>
    internal class FakeGpu : DispatchProxy
    {
        public static IGpuVendorBackend New() => Create<IGpuVendorBackend, FakeGpu>();

        protected override object? Invoke(MethodInfo? m, object?[]? args) => m!.Name switch
        {
            "get_Vendor" => GpuVendor.Nvidia,
            "get_Gpu" => new GpuInfo(GpuVendor.Nvidia, "Test GPU", "1.0", 1, 0),
            "get_Caps" => new VendorCaps("test", true, true, false),
            "GetCacheUsage" => new CacheUsage("", 0, false),
            _ => null,
        };
    }

    static GameState Playable(string id, string exe) => new(new Game(id, id, Store.Steam, "", exe), null, AntiCheat.None, GameStatus.Ready, "",
        null, null, null, null, null, null, null, false, null);

    public static void Run(Checker c)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        var (cache, beside) = (Path.Combine(dir, "Local", "NVIDIA", "DXCache"), Path.Combine(dir, "Local", "NVIDIA", "DXCache2"));
        Directory.CreateDirectory(cache);
        Directory.CreateDirectory(beside);
        var scope = Busy.Scope;
        Busy.Scope = ".test-" + Guid.NewGuid().ToString("N");
        ScsKiller.LedgerDir = Path.Combine(dir, "data", "armed");
        try
        {
            var core = new ScsKiller([], FakeGpu.New(), null!, null!, null!, Path.Combine(dir, "data"), null)
            {
                AppCache = new NvidiaAppCache(cache), LocalAppData = Path.Combine(dir, "Local"), CompileRunning = () => false,
            };
            // two games of one exe name: the driver gives both the same key
            typeof(ScsKiller).GetField("_games", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(core,
                new List<GameState> { Playable("a", Path.Combine(dir, "a", "Twin.exe")), Playable("b", Path.Combine(dir, "b", "Twin.exe")) });

            string Made(string folder, string key)
            {
                var path = Path.Combine(folder, $"00000000{key}.nvph");
                File.WriteAllText(path, "cache");
                return path;
            }
            // what the page lists for the file, then what its delete did
            (string Path, CacheDeleteResult Result) Delete(string path, long length = 5) =>
                (path, core.DeleteCaches([new CacheItem("Item", CacheGroupKind.Unattributed, [new CacheFile(path, length, File.GetLastWriteTimeUtc(path))], [], [path])]));

            c.Check("cache delete: a file in the driver's cache folder that nobody else uses goes", () =>
                Delete(Made(cache, "0badcafe")) is var (path, r) && !File.Exists(path) && r is { Files: 1, Bytes: 5, Skipped.Count: 0 });
            c.Check("cache delete: a file in a folder beside it, its name starting the same, stays", () =>
                Delete(Made(beside, "0badcafe")) is var (path, r) && File.Exists(path) && r is { Files: 0, Skipped: [var why] } && why.Contains("is outside the driver's cache folders"));
            c.Check("cache delete: a path that leaves the cache folder through .. stays", () =>
                Delete(Path.Combine(cache, "..", "DXCache2", Path.GetFileName(Made(beside, "0badcaff")))) is var (path, r) && File.Exists(path)
                && r is { Files: 0, Skipped: [var why] } && why.Contains("is outside the driver's cache folders"));
            c.Check("cache delete: a file that changed since the page read it stays", () =>
                Delete(Made(cache, "0badcafd"), length: 4) is var (path, r) && File.Exists(path) && r is { Files: 0, Skipped: [var why] } && why.Contains("changed since the page read it"));
            c.Check("cache delete: a file two games of one exe name share stays", () =>
                Delete(Made(cache, NvidiaAppCache.HintKeys("Twin.exe")[0])) is var (path, r) && File.Exists(path) && r is { Files: 0, Skipped: [var why] } && why.Contains(ScsKiller.NameShared));
        }
        finally
        {
            Busy.Scope = scope;
            Directory.Delete(dir, recursive: true);
        }
    }
}
