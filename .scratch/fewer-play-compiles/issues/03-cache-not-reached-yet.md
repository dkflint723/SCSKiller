# What "the compiled pipelines aren't in the game's cache yet" means

Type: research
Status: resolved
Blocked by:

## Question

Six of the seven compiled games show Status Warmed with the reason "the compiled pipelines aren't in the game's cache yet" (`D3DSCachePendingReason` in `src/SCSKiller.Core/App/ScsKiller.cs`). From the source: what condition sets it (`D3DSCachePending`), what clears it (the game's next launch, a fold the app runs, something else), and does a first launch while it is set get fewer cache hits than a launch after it clears? If so, do the misses land as play compiles or only as startup compiles? Castlevania: Belmont's Curse shows "warmed for driver 621.24" instead: say why it differs.

## Answer

The reason is set while the compile's Windows shader-cache databases (the D3DSCache files) wait outside the folder the game opens (`D3DSCachePending`, `src/SCSKiller.Core/App/ScsKiller.cs:13297`). For all six games, each has 1 to 4 waiting folders and the same recorded refusal: "the game's db names another compiler" (`GameCaches.cs:355`). The game's existing database was written under the old driver build, so the merge refuses until the game itself runs and rewrites that row. The merge (the "fold") runs at app start, when the game exits, and after a compile; never while the game runs.

So the first launch after this compile starts without the compile's D3DSCache databases. That much is read from the code. That it therefore gets fewer hits than a later launch is inferred, not measured: hits can still come from the driver's own cache, which the compile also filled. The fold after that first launch should then merge them.

Castlevania differs because it is DirectX 11: its compile wrote no D3DSCache databases, so nothing waits.

Findings: [research/03-cache-not-reached-yet.md](../research/03-cache-not-reached-yet.md)
