using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>The compile's failed keys kept in the game's folder (<see cref="Recordings.KeepFailed"/>), and the first launch's
/// compiles the last compile tried and failed (<see cref="LaunchCheck.Failed"/>).</summary>
static class FailedKeysChecks
{
    static readonly string Csv = Path.Combine(AppContext.BaseDirectory, "Fixtures", "first-launch", "scskiller_creates.csv");
    static readonly DateTimeOffset CutOff = DateTimeOffset.FromUnixTimeMilliseconds(1700000050000);

    static string Key(char c) => new(c, 40);

    static void WriteKeys(string path, params char[] keys)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [.. keys.SelectMany(k => Convert.FromHexString(Key(k)))]);
    }

    static string Sorted(IEnumerable<string>? keys) => keys == null ? "none" : string.Join(",", keys.Order().Select(k => k[..1]));

    static LaunchCheck? First(IReadOnlySet<string>? failed) => SessionLog.Read(Csv, out _, out _, "Game.exe", CutOff, failed: failed).First;

    public static void Run(Checker c)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks", "failed-keys-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var kept = Path.Combine(dir, "game", Recordings.KeptFailedFile);
            // two warm processes' files in the work folder, and the stopped segments' file beside the game's record
            var first = Path.Combine(dir, "work", "a", Recordings.FailedFile);
            var second = Path.Combine(dir, "work", "b", Recordings.FailedFile);
            var stopped = Path.Combine(dir, "game", "stopped-" + Recordings.FailedFile);
            WriteKeys(first, '1');
            WriteKeys(second, '2', '3');
            WriteKeys(stopped, '4');
            c.Check("failed keys: every warm process's and the stopped segments' are kept", () =>
            {
                Recordings.KeepFailed([first, second, stopped], kept);
                return Sorted(Recordings.ReadKeys(kept)) == "1,2,3,4";
            });
            c.Check("failed keys: the next compile's replace them", () =>
            {
                WriteKeys(first, '5');
                Recordings.KeepFailed([first, Path.Combine(dir, "game", "absent")], kept);
                return Sorted(Recordings.ReadKeys(kept)) == "5";
            });
            c.Check("failed keys: a compile with none leaves an empty list, not none", () =>
            {
                Recordings.KeepFailed([Path.Combine(dir, "game", "absent")], kept);
                return Recordings.ReadKeys(kept) is { Count: 0 };
            });
            c.Check("failed keys: none before any compile kept them", () => Recordings.ReadKeys(Path.Combine(dir, "game", "absent")) == null);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }

        // the fixture's first launch: 45 ms (key a) is new, 8 ms (key 9) has a known shader set, 0.4 ms (key 5) is a hit
        c.Check("first launch: a new compile whose key failed in the last compile counts as failed", () =>
            First(new HashSet<string> { Key('a') }) is { Failed: 1 } f
            && f.PipelineGroups == "1 already compiled but missed, 1 with a shader set already known, 1 failed in the last compile, 0 new");
        c.Check("first launch: a failed key the launch didn't create counts nothing", () =>
            First(new HashSet<string> { Key('d') }) is { Failed: 0 } f
            && f.PipelineGroups == "1 already compiled but missed, 1 with a shader set already known, 0 failed in the last compile, 1 new");
        c.Check("first launch: a failed key of a compile with a known shader set, or of a hit, stays out of failed", () =>
            First(new HashSet<string> { Key('9'), Key('5') })?.Failed == 0);
        c.Check("first launch: no failed group without a kept list", () =>
            First(null) is { Failed: null } f && f.PipelineGroups == "1 already compiled but missed, 1 with a shader set already known, 1 new");
    }
}
