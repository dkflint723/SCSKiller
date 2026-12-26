using SCSKiller.Core;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>What the coverage ring and the before and after report claim: never more than was compiled or measured.</summary>
static class CoverageChecks
{
    static GameState Game(PlanStats plan) =>
        new GameState(new Game("g", "Game", Store.Steam, "", "Game.exe"), null, AntiCheat.None, GameStatus.Warmed, "",
            null, null, null, null, null, null, null, false, null) with { Plan = plan };

    static bool Smooth(int before, int after)
    {
        SessionSnapshot Run(int stutters) => new(SessionSnapshot.Version, 0, 400_000, 8_000, 27_000, 41, 300, 92,
            [.. Enumerable.Range(0, stutters).Select(i => new Hitch(TimeSpan.FromSeconds(20 + i), 96, HitchCause.Shader))], [], null, null, null, null, null, null);
        return BeforeAfter.Compare(Run(before), Run(after)).AlreadySmooth;
    }

    public static void Run(Checker c)
    {
        var full = new PlanStats(994, 76_203, 180, 994, true, StageSets: 117_411);
        c.Check("coverage: a plan with nothing left out is 100%", () => ScsKiller.ShownPercent(Game(full)) == 100 && !ScsKiller.OnlyRecorded(Game(full)));
        c.Check("coverage: pipelines left out for the size limit count as not covered", () => ScsKiller.ShownPercent(Game(full with { CacheBudgetLeftOut = 40_214 })) == 65);
        c.Check("coverage: a single one left out keeps it below 100%", () => ScsKiller.ShownPercent(Game(full with { CacheBudgetLeftOut = 1 })) == 99);
        c.Check("coverage: copies at other texture filtering settings don't raise it", () =>
            ScsKiller.ShownPercent(Game(full with { CacheBudgetLeftOut = 40_214, Variants = 77_197 })) == 65);
        c.Check("coverage: a plan over its budget, of recorded pipelines only, has no percent", () =>
            Game(full with { Generated = 0, RecordedOnly = true }) is var s && ScsKiller.ShownPercent(s) == null && ScsKiller.OnlyRecorded(s));
        c.Check("coverage: one that also compiles DirectX 11 shaders from the game files isn't recorded only", () =>
            !ScsKiller.OnlyRecorded(Game(full with { Generated = 0, RecordedOnly = true, D3D11Shaders = 40_000 })));

        c.Check("before and after: few stutters in both runs is already smooth", () => Smooth(2, 0) && Smooth(2, 2));
        c.Check("before and after: a worse second run isn't", () => !Smooth(2, 40) && !Smooth(2, 3));
        c.Check("before and after: a stuttering first run isn't", () => !Smooth(40, 2));
    }
}
