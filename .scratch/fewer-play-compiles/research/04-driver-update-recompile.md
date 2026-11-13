# 04: What happens after a driver update

## Answer

- **Trigger.** The running app re-detects the GPU, sees driver 621.14 -> 621.24, rescans, and every game compiled for the old driver becomes Stale ("Needs rebuilding"). On this PC `OnDriverUpdate` is `Ask` and `DriverRightAway` is `False`, so the code does not start the compiles itself: it shows a toast with Compile now / When idle / Skip. Whether you clicked Compile now (or queued them in the window) is not in the log; I infer one of those happened, because Ask mode starts nothing on its own.
- **Order.** Alphabetical by game name (case-insensitive), one game at a time. Observed: ACE COMBAT 8, Castlevania, CONTROL Resonant, FINAL FANTASY RESONANCE, Halo, Onimusha, Phantom Blade Zero. There is no ranking by size, play time or last played.
- **A game launched before its turn.** Nothing holds it or warns at launch. By the app's own text the driver "cleared the shader cache", so it starts on an empty cache (inferred: this means play compiles). If its compile is running, the compile stops and resumes after the game exits, so the game compiles as it plays. If its turn has not come, the serial queue stalls on it until it exits and has stayed closed 5 min (my reading of the code; not exercised).
- **Telling you what is not ready.** Yes, before play: the toast lists the stale games and an estimate; the library shows "Needs rebuilding"; the detail page says "Its last compile was for driver 621.14". Nothing appears at launch time.

## Evidence

Code (`src\SCSKiller.Core\App\ScsKiller.cs` unless noted):
- Detection: `:293` `Log?.Report(... $"GPU: {before.Name}, driver {before.DriverVersion} -> ...")` then `GpuChanged?.Invoke()` at `:295`. `Ui\Activation.cs:89-91` `GpuChanged() { if (... GpuRestartNote: null }) NotifyDriverUpdate(...) }` rescans.
- Stale: `:1690` `driverStale = rec.WarmedAt != null && !CurrentDriver(gpuNow, rec.WarmedDriverId, ...)`; `:3228` reason `driver changed: {old} -> {new}`; `:4189-4192` `DriverStaleGames()` returns Stale games flagged driver-stale.
- Modes: `Activation.cs:120` `ShowDriverToast() => RewarmRightAway() > 0 || ... driverNotice.Show(...)`. `:4204` `RewarmRightAway` returns 0 unless `OnDriverUpdate: WhenIdle, DriverRightAway: true`, so in Ask mode only the toast shows (`:4701` `if (Settings.OnDriverUpdate != DriverUpdateMode.Ask) return false;` is the notify gate). `Ui.Models\Toasts.cs:27` buttons `Compile now`, `When idle`, `Skip`.
- Compile now: `Activation.cs:222-225` `foreach (var id in ids) Host.Core.Enqueue(id); Host.Core.StartQueueByUser();`. `ids` come from `Activation.cs:183` `core.DriverStaleGames().Select(...)`.
- Order: `:791` `Visible(found)...OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase)` builds `_games`. `:10852-10853` new items are inserted at the end of the waiting items. `:11318` `next = ... waiting.FirstOrDefault(g => !_whenIdle.Contains(g))` takes the first waiting one.
- One at a time: `:11354` `using (own) await RunItem(id, ct);` inside the `Work` loop.
- Launch during queue: `:12139-12145` comment "The game and its warm must not run together ... The warm waits while the game runs, and stops (resumable) when it starts" then `await WhileGameRuns(exe, ...)`. `:14476-14483` `if (running.Contains(exe)...) { yielded = true; ... run.Stop(); }`. `:14530` note "stopped while {name} is running: continues when it exits". `:14542` waits until closed for `GameClosedFor`.
- Cache gone: `Ui.Models\Toasts.cs:24` "Driver {v} cleared the shader cache. {n} games need rebuilding: {names}, about {time}". `Core\App\Format.cs:240` "Driver {v} cleared its cache". `:4194-4196` "The notification and the library still list it: its cache is gone." The proxy has no stale check (`proxy\proxy.cpp` has only unrelated `stale` hits), so nothing gates a launch.
- UI: `Ui.Models\LibraryVm.cs:97` `GameStatus.Stale => "Needs rebuilding"`; `DetailVm.cs:471` "Its last compile was for driver {WarmedDriverVersion}".

Data (`%LOCALAPPDATA%\SCSKiller\settings.json`, fields read one by one): `OnDriverUpdate = Ask`, `DriverRightAway = False`, `PauseWhileGaming = True`.

Log, measured by script (UTC in log; local = UTC-8). Detected `01:35:57Z` (17:35:57). Start = end minus the logged "done in"; gap = start minus the previous end (read/plan/fold time between compiles).

| Game | Start | End | Compile | Gap before | Pipelines |
|---|---|---|---|---|---|
| ACE COMBAT 8 | 17:41:44 | 17:56:12 | 14m28s | n/a | 180,692 |
| Castlevania | 17:56:32 | 17:56:37 | 5s | 20s | 7,139 |
| CONTROL Resonant | 17:56:40 | 17:57:22 | 42s | 3s | 5,359 |
| FINAL FANTASY RES. | 17:57:40 | 18:01:58 | 4m18s | 18s | 113,595 |
| Halo | 18:02:21 | 18:09:22 | 7m01s | 23s | 118,218 |
| Onimusha | 18:10:36 | 18:17:19 | 6m43s | 1m14s | 192,388 |
| Phantom Blade Zero | 18:18:40 | 18:46:16 | 27m36s | 1m21s | 343,003 |

Sum of compiles 1h00m53s; first start to last end 1h04m32s. ACE's first log line is `01:39:11Z` (17:39:11, "replaying every pipeline"), so first log line to last end is 1h07m05s; detection to last end 1h10m19s. The brief's 17:54-18:45 matches the later compiles; the batch in the log began about 17:39-17:42. Same games on 11/11 (user-driven, other order): 1h08m08s of compiles, 1h20m53s wall.

## Open

- Who started the queue (toast click or window) is not logged. A line naming the trigger would settle it.
- Whether the driver really empties the cache of a not-yet-rebuilt game is the app's claim. Settling it needs a launch of a Stale game with the 1st-launch numbers read (ticket 01's measurement).
- The head-of-line stall and the yield-and-resume behavior are from code reading; neither was seen in the log (no game launched during this batch).

## New questions

- What do `scskiller status` `1st launch` figures show for a game launched while Stale, versus after its compile?
- Should the queue order put the last-played or most-played game first, and can the toast skip or defer a game the user is about to play?
- Should a launch during a driver-stale window raise a warning (for example from the recorder or the app's tray) instead of only the library label?
- Is the 6-minute gap between detection (17:35:57) and the first compile start (17:41:44) plan reading only, and how much of it could be done before the update?
