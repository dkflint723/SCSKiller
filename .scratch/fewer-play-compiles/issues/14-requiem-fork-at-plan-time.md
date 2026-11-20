# Whether Resident Evil Requiem's engine carries its fork at plan time

Type: research
Status: resolved
Blocked by:

## Question

The RE Engine reader builds a game's fork from its exe name (`ReEngineReader.Fork`, `src/SCSKiller.Core/ReEngine/ReEngineReader.cs:102-103`; Requiem's exe is `re9.exe`), and every `Detect` path passes it (lines 112, 125, 128). Yet on 2026-11-20 the app's scan cache (`scan.json`) and `games.json` both held Requiem's and Onimusha's engine with an empty fork. From the source and the app's own stored fields (read field by field): why is the stored fork empty (a cached engine from an older reader version, a path that drops it, something else), which engine the planner uses when it picks a rule (`RulesFile.RuleFor`, matched by `Matches` at `src/SCSKiller.Core/Planning/RulesFile.cs:262-267`), and therefore whether a rule matched on fork `re9` would apply to Requiem today. If it wouldn't, say what makes the engine carry the fork (a rescan, a reader-version bump) and whether that happens on its own.

## Answer

The fork is empty because an old Kindling build wrote the cache. The scan cache's entries for Requiem and Onimusha, and `games.json`, carry the build `0.0.0-dkfork.0+7630a32…` (the fork's 10/08 commit, before upstream v1.3.0). That build's RE Engine reader passes no fork; the fork from the exe name arrived with upstream v1.3.0 (`f8c8b43`). Checked on 2026-11-20: Windows starts that build at sign-in, from the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` value "SCSKiller" pointing at `dist\SCSKiller\SCSKiller.exe --tray` (file written 2026-10-08, product version `…+7630a32…`). Current builds only ran when started by hand.

The planner takes its engine from the scan cache (`Evaluated(..., force: false)`, `src/SCSKiller.Core/App/ScsKiller.cs:11618, 11647, 11881`), so **as the cache stands, a rule matched on fork `re9` would not apply to Requiem**. A current build fills the fork when it detects the game again: at once if the cache key differs in more than the build, otherwise in a background re-detect after its scan (`ScsKiller.cs:2827-2831, 2971-2982`). A reader-version bump doesn't help, because the reader version isn't part of the cache key. While the old build keeps starting at sign-in, the two builds keep overwriting each other's cache. A plan built without the fork goes stale once the fork appears (`OtherEngine`, `ScsKiller.cs:3265-3267`).

Checked on 2026-11-20 at 13:54, after `dist\SCSKiller` was republished from `acfe446` and started: the new build rewrote Onimusha's scan-cache entry (its key now names `acfe446`) with fork `OnimushaWotS`. Requiem's entry still carried the 10/08 build's key and no fork; by the mechanism above, the background re-detect is expected to rewrite it (not yet observed).

Consequence for the effort: results gathered while the 10/08 build runs (the 11/12 and 11/15 compiles included, inferred) reflect that build, not the current code. Not settled: whether a current build's first compile after an old-build scan plans once without the fork before re-planning (an inferred risk: the cache key's other fields may differ between the builds, which would make it detect at once).