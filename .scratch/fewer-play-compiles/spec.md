# Build spec: fewer play compiles

The destination of the map [fewer play compiles](map.md), decided in the ranking session on 2026-11-21 ([Rank the gaps into the build spec](issues/08-rank-gaps-into-spec.md)). Vocabulary is in `GLOSSARY.md`.

## What this spec does and doesn't reach

The map's target is zero **play compiles** on a game's **first launch**. This spec doesn't reach it, and none of its items is measured to cut play compiles: the baseline was skipped, and the only figures on record are CONTROL Resonant on 11/10 (0 play compiles) and Onimusha on 10/18 (2,422 play compiles, the worst 771 ms). Item 1 is the only one meant to cut play compiles: items 2 and 3 only count them, which makes the next first launch explainable; item 4 only warns; item 5 only lets you skip or defer a game's rebuild.

Next step after building: measure first launches with items 2 and 3 in place, then start a new effort from whatever those measurements show.

Costs below are inferred from reading the code, not measured or estimated in hours.

## Items, in build order

### 1. Rebuild the most recently played games first

- **Gap**: after a driver update, games **rebuild** one at a time in the app's list order (alphabetical on 11/12, 70 minutes for 7 games), so a game you play next may wait behind games you don't ([What happens after a driver update](issues/04-driver-update-recompile.md)).
- **Change**: queue the games stale from a driver update by the time of their last run, most recent first, from the game record's own `LastPlay` / `FirstLaunch`; games never played follow in today's order. Not the shown `PlayedAt` (`src/SCSKiller.Core/Contracts.cs:470`): it is blanked when the game was updated since its last compile (`src/SCSKiller.Core/App/ScsKiller.cs:1932`), which would sort that game as never played. Decided in [What a launch during a driver-update rebuild should do](issues/12-launch-during-rebuild.md).
- **Cost**: small if `DriverStaleGames` (`ScsKiller.cs:4189`) returns the games in this order, since every rebuild path takes its list from it: the notification's buttons (`src/SCSKiller.App/App.xaml.cs:799`, `src/SCSKiller.Ui/Activation.cs:183`), the CLI's `--if-driver-changed` (`src/SCSKiller.Cli/Program.cs:607, 638`) and the When idle and Right away lists (`IdleRewarmGames`, `ScsKiller.cs:4197`). Whether each queue keeps the order it's given is unchecked.
- **Automated check**: for each of those paths, driver-stale games queue most recent first; a game updated since its compile (blank `PlayedAt`) still sorts by its record's time; games never played come last, in list order.
- **Real check**: at the next driver update, app.log's rebuild order matches the games' last-played order.

### 2. Count the "exact pipeline was compiled" play compiles

- **Gap**: a play compile whose exact pipeline the last compile created (the cache-key mismatch case) is written to the session log as `known=1`, but the app never reads that column (`src/SCSKiller.Core/App/SessionLog.cs:251-252` reads `tuple_known` and `presents` only), so the first-launch figures can't tell it apart ([How a play compile is classified](issues/02-classify-play-compiles.md)).
- **Change**: read `known` (column 2 of `scskiller_creates.csv`) and show the play compiles split three ways in the `scskiller status` first-launch line: exact pipeline compiled (`known=1`), same shaders under another state (`known=0, tuple_known=1`), not created by the last compile (both 0). The app's detail page stays as it is.
- **Cost**: small; the session-log parser, the first-launch figures and the status line.
- **Automated check**: a fixture session log with play compiles in each of the three groups gives each count in the status line; a fixture of the same shape with no `known=1` rows shows 0 for that group.
- **Real check**: the next first launch of a compiled game shows the split in `scskiller status`.

### 3. Keep the failed keys and split "not created by the last compile"

- **Gap**: the compile's `scskiller_failed.keys` (the 20-byte record keys of every pipeline it failed, abandoned or skipped as a crash, `proxy/proxy.cpp:3055-3061`) is deleted with its work folder after every compile (`ScsKiller.cs:12822`), so "not created by the last compile" can't be split further ([How a play compile is classified](issues/02-classify-play-compiles.md)). `skipped.txt` holds two counts, not keys (`src/SCSKiller.Core/Planning/Planner.cs:726-727`), so it isn't kept.
- **Change**: before the work folder is deleted, write every failed-keys file the compile gathers for its warmed list into one file in the game's folder, replacing the previous compile's: one per warm process plus the stopped segments' `stopped-scskiller_failed.keys` (`ScsKiller.cs:12044-12052, 12682`). The first-launch figures then split item 2's "not created by the last compile" into "tried and failed" (its key is in the kept file) and "never tried" (left out of the plan or skipped).
- **Cost**: small to medium; the compile's cleanup and the first-launch split.
- **Assumption**: the session log's `key` column and the failed file are both described as the pipeline's record key (`proxy/proxy.cpp:1559`, `:3055`); a match on a real game is not yet seen.
- **Automated check**: after a fixture compile, its failed file is in the game's folder, and the next compile replaces it; a play compile whose key is in the file counts as "tried and failed", one of the same shape whose key isn't counts as "never tried".
- **Real check**: the first real compile that reports failed pipelines, followed by a first launch, shows a key match. If no compile fails, the match stays recorded as unproven.

### 4. A notice when a game still waiting on its driver-update rebuild starts

- **Gap**: a game launched before its turn starts without its cache and with no warning at launch ([What happens after a driver update](issues/04-driver-update-recompile.md)).
- **Change**: when a game stale from a driver update (`DriverStaleGames`) starts, Kindling says so, in the manner of its existing notice for a game that starts before its compile's cache files are merged (`StartedNotice`, `ScsKiller.cs:12874, 12918`). Not for games stale for other reasons, such as "can now compile more pipelines". Decided in [What a launch during a driver-update rebuild should do](issues/12-launch-during-rebuild.md).
- **Cost**: small to medium; a new trigger beside the existing started notice.
- **Automated check**: a driver-stale game starting raises the notice; a game stale for another reason, and a ready game, starting raise none.
- **Real check**: at the next driver update, a game launched before its turn shows the notice.

### 5. Choose per game in the driver-update notification

- **Gap**: the driver-update notification offers Compile now, When idle and Skip for all games together (`src/SCSKiller.App/App.xaml.cs:728-730`, `src/SCSKiller.Ui.Models/Toasts.cs:27`), and Skip dismisses every stale game (`DismissStale`, `ScsKiller.cs:4695`, though the store keeps one entry per game). Neither the Library nor the detail page offers a per-game Skip or When idle.
- **Change**: a fourth button, **Choose per game**, opens the Library filtered to games that need rebuilding, with Skip (no rebuild for this driver) and When idle on each game. Skip records that game alone. One notification per game was rejected: seven at once after a driver update. Decided in [What a launch during a driver-update rebuild should do](issues/12-launch-during-rebuild.md) and the ranking session.
- **Cost**: medium, the largest item; the notification, built twice (`src/SCSKiller.App/App.xaml.cs:719-732` and `src/SCSKiller.Ui.Models/Toasts.cs:19-28`), its click handlers (`App.xaml.cs:799-830`, `src/SCSKiller.Ui/Activation.cs:183-212`), the Library filter and per-game controls, and a per-game skip in the core.
- **Automated check**: the button opens the Library filtered to games that need rebuilding; Skip on one game records only that game; When idle on one game queues only that game; the other games' state doesn't change.
- **Real check**: at the next driver update, use Choose per game once.

## Checks

Every item's automated check goes into a new tracked test project, `tests/Kindling.Checks`, so it survives a cleanup and later sessions can run it (the repo tracks no C# test source today; `.superpowers/checks` is ignored). Setting up the project is a one-time cost on the first item built.

## Left out, with reasons

- **A DirectX 11 recording route for FINAL FANTASY X/X-2 HD**: three changes, none prototyped (the recorder capturing DirectX 11 shader creation, the planner building a shader list from recorded bytes, opening the Unsupported and recorder gates), for one game ([Whether a recording helps a packed DirectX 11 game](issues/09-recording-for-packed-dx11.md)).
- **Merging the compile's waiting cache databases before the first launch after a driver update**: a run of the game rewrites its database's compiler row and keeps its keys (measured on NVIDIA, per `src/SCSKiller.Core/App/GameCaches.cs:416`), so the merge happens after that launch anyway; an earlier merge would need Kindling to rewrite the driver's compiler row, which nobody has tested, and the first launch's loss is inferred, not measured ([What "the compiled pipelines aren't in the game's cache yet" means](issues/03-cache-not-reached-yet.md)).
- **A planner rule for Resident Evil Requiem (`re9`)**: none is shown safe; the test needs a recording, and none was made ([Test a candidate Requiem rule against a short recording](issues/13-test-re9-rule.md)).
- **A change for PEAK**: the spec won't suggest DirectX 11 to skip recording, and no route was chosen ([Whether PEAK should run on DirectX 11](issues/11-peak-directx-11-route.md)).
- **Learning which `.asi` files an ASI loader loads (Ready or Not)**, instead of asking for a rename: not sharp until a loader is identified ([Ready or Not's ReShade rename, and Castlevania's empty DirectX 11 plan](issues/06-ready-or-not-and-castlevania.md)).
