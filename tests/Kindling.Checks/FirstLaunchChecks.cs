using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>The first-launch figures `scskiller status` prints on its "1st launch" line, as the session log reader gives them today.</summary>
static class FirstLaunchChecks
{
    static readonly string Csv = Path.Combine(AppContext.BaseDirectory, "Fixtures", "first-launch", "scskiller_creates.csv");

    // the fixture's third launch: Game.exe's first after the cut-off (the first is before it, the second another exe's)
    static readonly DateTimeOffset CutOff = DateTimeOffset.FromUnixTimeMilliseconds(1700000050000);

    public static void Run(Checker c)
    {
        c.Check("first launch: Game.exe's first launch after the cut-off, not an earlier one or another exe's", () =>
        {
            var (_, _, first) = SessionLog.Read(Csv, "Game.exe", CutOff);
            return first?.At == DateTimeOffset.FromUnixTimeMilliseconds(1700000100000);
        });
        // worked by hand: 0.4, 3.0 and 1.0 ms are hits (3 ms or less); 15, 8 and 45 ms are compiles, the first two of known
        // shaders and root signature; the library row (lowercase g) and the state object (R) are in neither
        c.Check("first launch: 3 cache hits", () => SessionLog.Read(Csv, "Game.exe", CutOff).First?.Hits == 3);
        c.Check("first launch: 3 compiles", () => SessionLog.Read(Csv, "Game.exe", CutOff).First?.Compiles == 3);
        c.Check("first launch: 2 compiles with the compiled shaders and root signature", () => SessionLog.Read(Csv, "Game.exe", CutOff).First?.TupleKnown == 2);
        c.Check("first launch: none when no launch of the game started after the cut-off", () =>
            SessionLog.Read(Csv, "Game.exe", DateTimeOffset.FromUnixTimeMilliseconds(1700000100000)).First == null);
    }
}
