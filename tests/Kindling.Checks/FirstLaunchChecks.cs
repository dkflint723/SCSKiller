using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>The first-launch figures `scskiller status` prints on its "1st launch" line, as the session log reader gives them today.</summary>
static class FirstLaunchChecks
{
    static readonly string Csv = Path.Combine(AppContext.BaseDirectory, "Fixtures", "first-launch", "scskiller_creates.csv");
    static readonly string NoExact = Path.Combine(AppContext.BaseDirectory, "Fixtures", "first-launch-no-exact", "scskiller_creates.csv");
    static readonly string KnownNotTuple = Path.Combine(AppContext.BaseDirectory, "Fixtures", "first-launch-known-not-tuple", "scskiller_creates.csv");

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

        // the three groups of the compiles: the 15 ms row is an exact pipeline already compiled (known), the 8 ms row only its
        // shaders and root signature (tuple_known), the 45 ms row neither; the 0.4 ms exact row is a hit, in no group
        c.Check("first launch: 1 compile of a pipeline already compiled", () => SessionLog.Read(Csv, "Game.exe", CutOff).First?.Known == 1);
        c.Check("first launch: the status line's three groups", () =>
            SessionLog.Read(Csv, "Game.exe", CutOff).First?.PipelineGroups == "1 already compiled but missed, 1 with a shader set already known, 1 new");
        // the same launch with the 15 ms row's exact match gone (known 0, tuple_known 1)
        c.Check("first launch: 0 compiles of a pipeline already compiled, without one", () => SessionLog.Read(NoExact, "Game.exe", CutOff).First?.Known == 0);
        c.Check("first launch: the status line's three groups, without one", () =>
            SessionLog.Read(NoExact, "Game.exe", CutOff).First?.PipelineGroups == "0 already compiled but missed, 2 with a shader set already known, 1 new");
        // the same launch with the 15 ms row known but not tuple_known, which this proxy never writes: no negative group
        c.Check("first launch: a known row without its tuple counts as new, not as already compiled", () =>
            SessionLog.Read(KnownNotTuple, "Game.exe", CutOff).First?.PipelineGroups == "0 already compiled but missed, 1 with a shader set already known, 2 new");
        c.Check("first launch: no three groups for a record from before they were counted", () =>
            new LaunchCheck(CutOff, 3, 3, TupleKnown: 2).PipelineGroups == null);
    }
}
