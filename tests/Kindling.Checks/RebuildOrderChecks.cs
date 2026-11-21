using SCSKiller.Core;
using SCSKiller.Core.App;

namespace Kindling.Checks;

/// <summary>The order games stale from a driver update rebuild in (<see cref="ScsKiller.RecentFirst"/>).</summary>
static class RebuildOrderChecks
{
    static readonly DateTimeOffset Day = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);

    static GameState Stale(string id) => new(new Game(id, id, Store.Steam, "", ""), null, AntiCheat.None, GameStatus.Stale, "",
        null, null, null, null, null, null, null, false, null);

    static string Order(IEnumerable<GameState> games, Dictionary<string, GameRecord> records) =>
        string.Join(",", ScsKiller.RecentFirst(games, id => records.TryGetValue(id, out var r) ? r : new GameRecord()).Select(s => s.Game.Id));

    public static void Run(Checker c)
    {
        // listed alphabetically, as the library lists them; last runs: c 3 days ago, a 1 day ago, b never, d 2 days ago
        var listed = new[] { Stale("a"), Stale("b"), Stale("c"), Stale("d"), Stale("e") };
        var records = new Dictionary<string, GameRecord>
        {
            ["a"] = new() { LastPlay = new PlayWindow(Day.AddDays(-1), Day.AddDays(-1).AddHours(2)) },
            ["c"] = new() { LastPlay = new PlayWindow(Day.AddDays(-3), Day.AddDays(-3).AddHours(1)) },
            // a game updated since its compile: its shown played time is blanked, its record keeps the run
            ["d"] = new() { FirstLaunch = new LaunchCheck(Day.AddDays(-2), 100, 5), WarmedGameVersion = "older build" },
        };
        c.Check("rebuild order: most recently run first, then games never run in list order", () => Order(listed, records) == "a,d,c,b,e");
        c.Check("rebuild order: the later of a game's last watched run and its first launch counts", () =>
        {
            var both = new Dictionary<string, GameRecord>(records)
            {
                // c's first launch after its compile is later than every other run
                ["c"] = new() { LastPlay = new PlayWindow(Day.AddDays(-3), Day.AddDays(-3).AddHours(1)), FirstLaunch = new LaunchCheck(Day, 100, 5) },
            };
            return Order(listed, both) == "c,a,d,b,e";
        });
        c.Check("rebuild order: games never run keep their list order", () => Order(listed, []) == "a,b,c,d,e");
        c.Check("rebuild order: with every game run, the order is by last run alone", () =>
        {
            var all = new Dictionary<string, GameRecord>(records)
            {
                ["b"] = new() { LastPlay = new PlayWindow(Day.AddDays(-5), Day.AddDays(-5).AddHours(1)) },
                ["e"] = new() { LastPlay = new PlayWindow(Day.AddDays(-4), Day.AddDays(-4).AddHours(1)) },
            };
            return Order(listed, all) == "a,d,c,e,b";
        });
    }
}
