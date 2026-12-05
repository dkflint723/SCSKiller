using CUE4Parse.Encryption.Aes;
using CUE4Parse.UE4.Objects.Core.Misc;
using SCSKiller.Core;
using SCSKiller.Core.App;
using SCSKiller.Core.Unreal;

namespace Kindling.Checks;

/// <summary>The game page's key lookup: which games "Set AES key" and "Change AES key" may look up
/// (<see cref="ScsKiller.CanLookUpKey"/>), and Change's lookup replacing the stored keys (<see cref="UnrealKeys.Set"/>).</summary>
static class KeyLookupChecks
{
    static readonly Game Sample = new("sample:1", "Sample", Store.Steam, "", "");

    static GameState State(EngineInfo? engine) => new(Sample, engine, AntiCheat.None, GameStatus.Ready, "",
        null, null, null, null, null, null, null, false, null);

    static EngineInfo Unreal(bool encrypted = false, bool keyMissing = false, bool keyOptional = false) =>
        new("Unreal", "5.4", null, "D3D12", encrypted, null, KeyMissing: keyMissing, KeyOptional: keyOptional);

    static readonly string KeyA = "0x" + new string('A', 32) + new string('1', 32), KeyB = "0x" + new string('B', 32) + new string('2', 32);
    static readonly FGuid First = new(1, 2, 3, 4), Second = new(5, 6, 7, 8);
    static readonly IReadOnlyCollection<FGuid> Containers = [First, Second];

    // KeyA is stored, then KeyB is given; each opens the containers named here (the check is about what is kept, not
    // about AES). Stored: whether KeyB was kept; Keys: aes.key's lines after it.
    static (bool Stored, IReadOnlyList<string> Keys) Give(bool replace, FGuid[] aOpens, FGuid[] bOpens)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        try
        {
            var keys = new UnrealKeys(dir);
            Func<FAesKey, IReadOnlyCollection<FGuid>> opened = k => k.KeyString.Equals(KeyA, StringComparison.OrdinalIgnoreCase) ? aOpens : bOpens;
            if (!keys.Set(Sample, KeyA, opened, Containers).Stored) throw new InvalidOperationException("the first key wasn't stored");
            var stored = keys.Set(Sample, KeyB, opened, Containers, replace).Stored;
            return (stored, [.. keys.Stored(Sample).Select(k => k.Line)]);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true); }
    }

    public static void Run(Checker c)
    {
        c.Check("key lookup: an encrypted game may be looked up", () => ScsKiller.CanLookUpKey(State(Unreal(encrypted: true)), hasKey: false, replace: false));
        c.Check("key lookup: a game missing a key for some files may be looked up", () => ScsKiller.CanLookUpKey(State(Unreal(keyMissing: true)), hasKey: false, replace: false));
        c.Check("key lookup: a game whose other files stay encrypted may be looked up", () => ScsKiller.CanLookUpKey(State(Unreal(keyOptional: true)), hasKey: false, replace: false));
        c.Check("key lookup: Change looks up a game whose stored key works", () => ScsKiller.CanLookUpKey(State(Unreal()), hasKey: true, replace: true));
        c.Check("key lookup: an unlocked game isn't looked up without Change", () => !ScsKiller.CanLookUpKey(State(Unreal()), hasKey: true, replace: false));
        c.Check("key lookup: Change doesn't look up a game with no key and nothing encrypted", () => !ScsKiller.CanLookUpKey(State(Unreal()), hasKey: false, replace: true));
        c.Check("key lookup: a game that isn't Unreal isn't looked up", () =>
            !ScsKiller.CanLookUpKey(State(new EngineInfo("Unity", "2022", null, "D3D12", true, null)), hasKey: true, replace: true));
        c.Check("key lookup: a game not read yet isn't looked up", () => !ScsKiller.CanLookUpKey(State(null), hasKey: false, replace: false));

        c.Check("key lookup: Change's key replaces the stored one for the same files", () =>
            Give(replace: true, [First], [First]) is (true, [var only]) && only == KeyB);
        c.Check("key lookup: Set's key goes after the stored one", () =>
            Give(replace: false, [First], [First]) is (true, [var first, var second]) && first == KeyA && second == KeyB);
        c.Check("key lookup: Change keeps a stored key for files the new key doesn't open", () =>
            Give(replace: true, [Second], [First]) is (true, [var first, var second]) && first == KeyA && second == KeyB);
        c.Check("key lookup: Change replaces a stored key whose files the new key opens and more", () =>
            Give(replace: true, [First], [First, Second]) is (true, [var only]) && only == KeyB);
        c.Check("key lookup: Change that finds no working key leaves the stored one", () =>
            Give(replace: true, [First], []) is (false, [var only]) && only == KeyA);
        c.Check("key lookup: a key already stored isn't stored again, so a lookup goes on", () =>
            InTemp(dir =>
            {
                var keys = new UnrealKeys(dir);
                IReadOnlyCollection<FGuid> opened(FAesKey _) => [First];
                return keys.Set(Sample, KeyA, opened, Containers).Stored
                    && keys.Set(Sample, KeyA, opened, Containers) is (false, ["it's already stored"]) && keys.Stored(Sample).Count == 1;
            }));

        ParseChecks(c);
        c.Check("key lookup: Remove AES key drops the memo of candidates tried, so they are tried again", () => InTemp(dir =>
        {
            var gameDir = new AppStore(dir).GameDir(Sample.Id);
            Directory.CreateDirectory(gameDir);
            File.WriteAllText(Path.Combine(gameDir, "aes.lookup"), "memo");
            new UnrealKeys(dir).Remove(Sample);
            return !File.Exists(Path.Combine(gameDir, "aes.lookup"));
        }));

        // a saved page with two keys listed for the game: the second opens it
        var page = $"<html><body><p>Other Game: {KeyA}<br>Sample: {KeyA}<br>Sample: {KeyB}</p></body></html>";
        bool OnlyB(string key) => key.Contains(KeyB[2..], StringComparison.OrdinalIgnoreCase);
        c.Check("key lookup: a saved page's second key for the game unlocks it", () => InTemp(dir =>
            new KeyCollection(dir).LookUpAsync(KeyCollection.DefaultUrl, ["Sample"], OnlyB, userRequested: true, savedPage: page).Result
                is { Outcome: KeyLookupOutcome.Unlocked, Tried: 2 }));
        c.Check("key lookup: a background lookup doesn't try the same keys twice", () => InTemp(dir =>
        {
            var list = new KeyCollection(dir);
            var tried = (Path.Combine(dir, "aes.lookup"), "stamp1");
            var first = list.LookUpAsync(KeyCollection.DefaultUrl, ["Sample"], _ => false, userRequested: false, tried, savedPage: page).Result;
            var again = list.LookUpAsync(KeyCollection.DefaultUrl, ["Sample"], _ => false, userRequested: false, tried, savedPage: page).Result;
            return first is { Outcome: KeyLookupOutcome.NoWorkingKey, Tried: 2 } && again.Outcome == KeyLookupOutcome.AlreadyTried;
        }));
    }

    // the forum page's parser on a page of the shape it reads: names and keys line by line, entities decoded, other lines dropped
    static void ParseChecks(Checker c)
    {
        string K(char d) => new(d, 64);
        var page = $"<html><body><div>Game One: 0x{K('A')}<br>Game Two = {K('B')}</div><p>Tom &amp; Jerry - {K('C')}</p>"
            + $"<p>Short 0x1234</p><p>no key here at all, just a line of text long enough to be looked at by the parser</p></body></html>";
        c.Check("key page: each name and key line is read, entities decoded, others dropped", () =>
            KeyCollection.Parse(page) is [var one, var two, var three] && one == new KeyEntry("Game One", K('A'))
            && two == new KeyEntry("Game Two", K('B')) && three == new KeyEntry("Tom & Jerry", K('C')));
        // a line far longer than any key line: skipped at once (the backtracking Line regex took seconds on it)
        var flood = $"<p>X{new string('-', 400_000)}{K('D')}</p><p>Game Three: {K('E')}</p>";
        c.Check("key page: a line far longer than a key line is skipped at once", () =>
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var got = KeyCollection.Parse(flood);
            return got is [var only] && only == new KeyEntry("Game Three", K('E')) && clock.ElapsedMilliseconds < 500;
        });
        c.Check("key file: a JSON name loses its bidi and zero-width characters", () =>
            KeyCollection.ParseFile($"{{\"Game‮ Four​\": \"{K('F')}\"}}").Named is [var e] && e == new KeyEntry("Game Four", K('F')));
    }

    static bool InTemp(Func<string, bool> check)
    {
        var dir = Path.Combine(Path.GetTempPath(), "kindling-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try { return check(dir); }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
