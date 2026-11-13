# 03: "the compiled pipelines aren't in the game's cache yet"

## Answer

`D3DSCachePending` is true when the compile's Windows runtime cache dbs (the staged `D3DSCache` folders) are not all in the game's own `%LOCALAPPDATA%\D3DSCache\<exe folder>` yet. Two conditions set it: (a) `D3DSCacheSince` is set and no warm is running, meaning staged folders are not folded yet; or (b) the game's `d3dscache` waiting folder (under the app's per-game dir) still holds a folder.

In all six games' live data, only (b) holds. `D3DSCacheSince` is empty. Each game has 1 to 4 waiting folders, and each has a recorded refusal: "the game's db names another compiler: <old id>, the compile's <new id>". The game's existing cache db was written under another driver build than this compile, so the merge refuses.

What clears it: a fold (`MergeD3DSCache`) that merges every waiting folder and then deletes it. The fold runs when the app starts, when the game exits, and after a compile. It never runs while the game runs. A refusal marked "lasting" is not retried until a db changes. A game run rewrites the game's compiler row and keeps its keys (the code comment says "measured on NVIDIA"). After that run's exit the fold merges. The UI says so with "Launch the game once and close it to check the compile worked" (`LaunchCheckNote`).

First launch while it is set: from the source, yes, the first launch gets no cache hits from this compile in the runtime cache. The dbs are not in the folder the runtime opens, and the app's own text says so: "started before its compile was in the game's cache". Inferred, not measured: hits then come only from what the game already had, plus the driver-side cache. A launch after the clear should hit. The source cannot give a hit-rate number. `HitCheck.Added` counts misses after a fold, but only for a fold that happened.

Castlevania differs. It is DirectX 11 (`PlanApi=11`), and its compile never produced runtime cache dbs: `WarmedD3DSCacheBytes` is empty, `D3DSCacheSince` is empty, and there is no waiting folder. Nothing is pending, so it reaches the default arm, "warmed for driver 621.24". The runtime D3DSCache is a D3D12-oriented path (inferred, see Open).

## Evidence

- The pending test: `ScsKiller.cs:13297-13298`: `bool D3DSCachePending(...) => OperatingSystem.IsWindows() && (r.D3DSCacheSince != null && !Warming(gameId) || Holds(Path.Combine(Store.GameDir(gameId), D3DSCacheWaiting), "*", dirs: true) == true);`
- The status arms: `ScsKiller.cs:1878`: `D3DSCachePending(g.Id, rec) || MovedD3DSCache(g, rec) != null => (GameStatus.Warmed, D3DSCachePendingReason)`. The default arm is `ScsKiller.cs:1880-1882`: `$"warmed for driver {rec.WarmedDriverVersion}"`. A damaged cache gets Stale instead (`:1875`).
- Display: `ScsKiller.cs:13385`: `ShownNotReached(s) => s is { StatusReason: D3DSCachePendingReason, LaunchChecks: false, Playing: false }`. `LaunchChecks` (`:1908`) is `RunRewrites(g, rec)`, which needs `D3DSCacheSince: null`, a recorded refusal, no play since the warm (`r.LastPlay?.To > r.WarmedAt` returns false), and every waiting folder refused as another-compiler where `D3DSCache.RunRewrites(why, own)` holds (`:13395-13403`).
- The run-rewrites rule is `GameCaches.cs:416-419`: "a run of the game rewrites that db's compiler row and keeps its keys (measured on NVIDIA)". It needs the refusal to end with ", the compile's " + own.
- `D3DSCacheSince` is set when a warm starts (`:12367`: `r.D3DSCacheSince ??= started;`). It is cleared by a successful `FoldStaged` (`:12970-12975`). `FoldStaged` merges into the game's folder, creating it if absent via `NewGameD3DSCache` (`:13103`, `:13616-13629`), else the folders wait.
- The waiting-folder merge is in `FoldD3DSCache` (`:12996-13026`). A folder is deleted only when `Merge(...)` succeeds. A refusal is logged ("still wait in ...") and the folder stays.
- Fold triggers: `MergeD3DSCacheSoon` at app start for pending, non-running games (`:15805-15806`), at game exit (`:15918`), and for disk-room retries (`:15821`). The fold stops when the game starts (`CacheInUse` check, `:12868-12876`, `:13045`) with `StartedNotice` "started before its compile was in the game's cache. The rest goes in when the game closes." (`:12918`).
- CHANGELOG.md:1394-1400: "Compiled shaders that couldn't go into the game's Windows shader cache yet ... go in when the game exits or SCSKiller starts. Until then the game shows Not reached yet."
- Live state (`games\*\state.json`; `Since` empty everywhere, waiting dirs = refusal count):

| Game id | Waiting dirs | Refusal |
|---|---|---|
| steam_2288340 | 2 | another compiler |
| steam_2638890 | 3 | another compiler |
| steam_3259780 | 1 | another compiler |
| steam_3669870 | 1 | another compiler |
| steam_4115450 | 4 | another compiler |
| xbox_Microsoft.198377053870B_8wekyb3d8bbwe | 1 | another compiler |

Every row's `WarmedD3DSCache` is True and its `WarmedDriverVersion` is 621.24.
- Log lines for FINAL FANTASY RESONANCE, Halo, Onimusha and Phantom Blade (2026-11-13 02:01Z to 02:46Z) read "the compile's D3DSCache dbs wait in ... the game's db names another compiler: <id>, the compile's <id>".
- Castlevania (`games\steam_4231820`, GameName matches): `PlanApi=11`, `WarmedD3DSCacheBytes` empty, `D3DSCacheFolder` empty, no `d3dscache` dir, `Refused=0`. Log: "the D3DSCache fold not counted" and no "went into" or "wait in" line.

## Open

- The count of games: the live data has six waiting games (listed above), not a separate seventh, so the "six of seven" matches. I did not read the UI.
- Which of the six show the launch-check wording versus "Not reached yet" depends on `OwnCompiler()`, which I did not read. By inference, a game whose refusals all end with the newest compiler id (`1128475981512704`) and that has not been played since its warm (steam_2288340) gets `LaunchChecks` true. Onimusha and Phantom Blade hold refusals ending in an older compile id, so they would not.
- Hit counts: no measurement of hits or misses for a first launch while pending versus after. A hit-rate would need `HitCheck` data or a profiled run, and `FoldKeys` is empty for all of these games. Whether the driver-side NVIDIA cache fills the gap on that first launch is unverified.
- Why Castlevania makes no runtime cache dbs: inferred from DX11 plus empty bytes. The code that sets `WarmedD3DSCache` and `WarmedD3DSCacheBytes` was not read; reading it would settle this.

## New questions

- After a first launch rewrites the compiler row, does the fold actually merge and clear the status? A before/after of one game, with the app log, would show it.
- Should a compile on a newer driver build wait for the old compiler's db to be refreshed, or write a compile that does not conflict? That decides whether a refused merge can be avoided before the first launch.
- Why do some games hold several waiting folders from compiles under different compiler ids (Onimusha has three, Phantom Blade four)? Are the older folders still worth merging?
