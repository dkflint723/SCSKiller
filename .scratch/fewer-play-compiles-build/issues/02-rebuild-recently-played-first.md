# 02: Rebuild the most recently played games first

**What to build:** after a GPU driver update, every path that starts a **rebuild** queues the games stale from that update by the time of their last run, most recent first, so the game you play next waits behind fewer games. Games never played follow, in today's order. The time comes from the game record's own last-run times, not the shown "played" time, which is blanked when the game was updated since its last compile. The paths are the driver-update notification's buttons (both UIs), When idle, Right away, and the CLI's run after a driver change. Item 1 of the [build spec](../../fewer-play-compiles/spec.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** resolved (commit a23ac7c; real check passed 2026-12-05)

- [x] For each rebuild path, driver-stale games queue most recent first.
- [x] A game updated since its compile (its shown played time blank) still sorts by its record's last-run time.
- [x] Games never played come last, in today's order; a set with no never-played games is unchanged by that rule.
- [x] Whether each queue keeps the order it's given is checked, not assumed.
- [x] Real check, at the next driver update: the rebuild order matches the games' last-played order (app.log, or for the CLI pass, which writes none, each game's warm-last.log write time).

## Comments

Built on 2026-11-21. Seam agreed with the user: one ordering function (`RecentFirst`), checked with sample games and records (recency, an updated game counted by its record, the later of a watched run and a first launch, never-run games last in list order, and every game run). The per-path and queue-order criteria were checked by reading the code, not by a check: every rebuild path takes its list from `DriverStaleGames` (both notification UIs, When idle, Right away through `IdleRewarmGames`, the CLI after a driver change), the queue adds a new game at the end of the waiting items, and the worker takes the first waiting one of its kind (games to compile now before when-idle and right-away ones). A game already waiting in the queue (from an earlier path) keeps its place: the queue never moves a queued game.

`DriverStaleGames` now reads each stale game's record to order them; this PC's records are 2 to 13 KB each (111 KB for all 21, measured 2026-11-21), and nothing is read while no game is stale.

Real check, 2026-12-05 driver update (CLI pass, 17:37 to 20:12 local). The CLI writes no app.log, so the order came from each game's warm-last.log write time; the last run is `LastRun` read from state.json. Games rebuilt, in order: steam_2638890 (last run 11-29), steam_3669870 (11-10), steam_2288340 (10-10), then never-run steam_4231820, steam_3259780, steam_4115450. The played games went most recent first, then the never-run ones, as specified. Not checked: which games the pass found stale (three played games had no rebuild), and that the never-run tail kept the library's order.
