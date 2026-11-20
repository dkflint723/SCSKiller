# What a launch during a driver-update rebuild should do

Type: grilling
Status: resolved
Blocked by:

## Question

After a driver update the app rebuilds games one at a time in alphabetical order (70 minutes here for 7 games), and a game launched before its turn starts on an empty cache with no warning at launch. Which change, if any, belongs in the spec: compile the last-played games first, warn at launch, let the toast skip or defer a game you're about to play, or leave it as is?

## Answer

Decided in the grilling session on 2026-11-20 (user confirmed). Three items go into the build spec for driver-update rebuilds:

1. **Rebuild order**: the most recently played games first, then games never played, in today's order. Each game's record already holds the time of its last run (`LastPlay`, `FirstLaunch`); the shown `PlayedAt` (`src/SCSKiller.Core/Contracts.cs:470`) is blanked when the game was updated since its last compile (`src/SCSKiller.Core/App/ScsKiller.cs:1932`), so the order should use the record's own time, or an updated game would sort as never played. Today the order is the app's game list, which ran alphabetically on 11/12.
2. **Notice at launch**: when a game waiting on a driver-update rebuild starts, Kindling says so, in the manner of its existing notice for a game that starts before its compile's cache files are merged (`StartedNotice`, `src/SCSKiller.Core/App/ScsKiller.cs:12874, 12918`). Only for games stale from a driver update (`DriverStaleGames`, `ScsKiller.cs:4189`), not for games stale for other reasons such as "can now compile more pipelines". The running-game check and the notice exist; the trigger for a stale game is new.
3. **Per-game choices in the driver-update toast**: Skip (no rebuild for this driver) and When idle for single games, beside Compile now for the rest. The core already records a skip per game (`DismissStale`, `ScsKiller.cs:4695`) and tracks when-idle per game (`_whenIdle`).

Not included: moving a game to the front of the queue. The queue has no such operation today (its "promote" only changes a when-idle entry to a compile now).

Build costs of all three were not estimated; the ranking ticket weighs them.
