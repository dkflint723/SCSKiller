# Ticket 02: classifying play compiles

## Answer

The recorder's `scskiller_creates.csv` holds one row per create. Each row says whether the last compile created that exact pipeline (`known`) and whether it created a pipeline with the same shaders and root signature (`tuple_known`). The app saves only aggregates: `FirstLaunch` in state.json, `UnreachedWarm`, and `cold.keys` (NVIDIA only). Every play compile can be put in one of three buckets: **compiled, and the lookup missed** (`known=1`); **same shaders, other state** (`known=0, tuple_known=1`); and **not compiled by the last compile** (`0,0`). The last bucket can't be split into "in the plan but failed or skipped" and "not in the plan" from kept data. The compile's per-key failure list is deleted with `work\`, skipped items are only counted, and the app never reads `known`. On a cache-full warm (Linux path), `known=1` may also cover items that were never reached (inferred).

## Evidence

**The csv (game exe folder, `SessionDir`).**
- Columns: proxy.cpp:14 `(t_ms,kind,known,tuple_known,ms,key,proxy_ms,tid,presents)`.
- Meaning once `scskiller.warmed` is present: proxy.cpp:1360-1361 `the csv's known / tuple_known ... mean "the last compile created this"`. proxy.cpp:1530-1531: `known = std::binary_search(g_warmed...)` and `tknown = known || (... tuple_hash(w.rsh, w.tup))`.
- An unrecordable create writes no row: proxy.cpp:1537-1539 `if (!w.ok) { ... return; }`.
- The app parses `tuple_known` (`f[3]`) but never `known` (`f[2]`): SessionLog.cs:251-252 `cur.Creates.Add((t, f[1][0], ms2, ... f[3] == "1"))`. The row tuple has no Known field (SessionLog.cs:194).
- Compile: SessionLog.cs:29-31 `ms > CompileMs` (3 ms; RayQuery and state objects have their own floors). Play vs startup: SessionLog.cs:50 `FrameLog.InStartup(t, startup) || ... InLoad`. SessionLog.cs:69-70 `the miss is its state's ... TupleKnownCompiles++`.

**What the compile leaves.**
- `scskiller.warmed` = the work dbs minus failed keys: Recordings.cs:29-30 `What the materialize skipped isn't in the dbs; an item one of failed ... names ... counts for nothing`; written at ScsKiller.cs:12686.
- `scskiller_failed.keys`: proxy.cpp:3056-3060 `what this process didn't create (failed, abandoned, skipped as a crash)`. It lives in `work\`, which is deleted after every compile: ScsKiller.cs:12822 `Directory.Delete(work, true)`.
- `skipped.txt` (also in `work\`) holds counts only: Planner.cs:692 `$"{skipped} {needsRecording}"`.
- `compiled.keys` takes nothing new from a full warm, because ScsKiller.cs:12691-12692 says `A full one's work dbs hold items it never reached`. `scskiller.warmed` (12686) has no such guard, which is why I infer `known=1` can name unreached items.
- `warm-*.keys` = every input the warm took, not what it created: ScsKiller.cs:12710 `var warmKeys = inputs.Select(WarmInputs.Token)`. On NVIDIA these are per-stage units (WarmInputs.cs:16-21). `plan-*.keys` = only the planner-made records (ScsKiller.cs:5932-5937).
- Counts in state.json, from AppStore.cs:101-113: `LastWarmFailed` (`PSOs the driver rejected`), `LastWarmSkipped` (`a shader not in this install`), `LastWarmCrashed`, `WarmedRoomLeft`. Plan coverage counts: Contracts.cs:261, 266, 275 (`Uncovered`, `LeftOut`, `CacheBudgetLeftOut`).

**What the launch check stores.**
- `FirstLaunch` covers the whole launch, startup included: SessionLog.cs:153 `the whole launch, startup included`. Fields: AppStore.cs:287-290 (`Hits, Compiles, Warmed, WarmedCold, TupleKnown`). It is reset by every compile: ScsKiller.cs:12720 `(rec.WarmedCareful, rec.FirstLaunch) = (..., null)`.
- `cold.keys` is written only on the NVIDIA branch (ScsKiller.cs:1639-1649). It lists "warmed" keys whose slowest create was 20 ms or more: ScsKiller.cs:3767 `cold?.UnionWith(seen.Where(x => x.Ms >= UnreachedMedianMs)...)`, where `UnreachedMedianMs = 20` (3699). That leaves out 3-20 ms play compiles, and startup is not split out.
- The "warmed" set excludes only crash inputs, not failed ones: ScsKiller.cs:3744 `WarmInputs.Taken(baseline, i, crash.Contains) && !crash.Contains(...)`. An input that is missing a blob still counts as taken: WarmInputs.cs:226 `missing && baseline.Contains(Token(key + "!"))`. So `cold.keys` can name pipelines the compile failed or skipped (inferred from these lines).
- `UnreachedWarm`: 100 or more warmed creates with a median of 20 ms or more (ScsKiller.cs:3703, 2519).

**Live data (field reads, 11/12).** No game has a `FirstLaunch` (reset by the recompile). All 12 games with a `WarmKeysFile` have `scskiller.warmed`, `warm-*.keys` and `plan-*.keys`. Only steam_3669870 has a `cold.keys`, a leftover from before. `CacheBudgetLeftOut` is null, `WarmedRoomLeft` is 0 or null, and `LastWarmFailed` is 1-4 for four games.

**Diagnosing one game's first launch, step by step.**
1. In state.json, read `WarmedAt`, `FirstLaunch.At/Hits/Compiles/TupleKnown/Warmed/WarmedCold`, `UnreachedWarm`, `LastWarmFailed/Skipped/Crashed`, `WarmedRoomLeft`, and `Plan.Stats.LeftOut/Uncovered`.
2. In the csv, take the launch whose `#session` stamp is `FirstLaunch.At` (SessionLog.cs:156-158).
3. Keep the uppercase-kind rows that pass `IsCompile`, and drop those in startup or a load (the `FrameLog` rules) to get the play compiles.
4. Bucket each play compile by `known`/`tuple_known`.
5. For `0,0` rows: a key in `cold.keys`, or in the app's `WarmedRecords` set, means it was a plan input that the compile didn't create, or (on NVIDIA) compiled stage by stage. Otherwise it is coverage, most likely.
6. Failure reasons: the `warm-last.log` tail (`WhyFailed`, ScsKiller.cs:14397-14404), as counts, not keys.

## Open

- Whether a full warm's `scskiller.warmed` names unreached items: a test of `Recordings.Warmed` on a Full work folder settles it (minor here: `WarmedRoomLeft` 0/null).
- Whether `warm-last.log` names failed or skipped keys: the proxy's failure log lines settle it.
- Step 5's `WarmedRecords` set needs `InputsNow` (recording, plan, packs), which no kept file holds: app code or a new output.
- Creates with no row (`!w.ok`) can't be classified; they are counted only in `scskiller.log` (`unsupported=`).

## New questions

- Should the compile keep its not-created keys (failed, skipped, crashed, unreached) as a file in the game folder, so that bucket 3 splits?
- Should the first-launch check save a per-key play-compile list, with the three buckets, instead of `cold.keys` (20 ms threshold, startup included, NVIDIA only)?
- Should the app read the csv's `known` column, the only exact "compiled and missed" signal?
- Does `scskiller.warmed` need the same Full-warm guard as `compiled.keys`?
