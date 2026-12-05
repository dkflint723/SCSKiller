# 06: Per-game Skip and When idle in the Library

**What to build:** in the Library of both desktop UIs, each game that needs a **rebuild** after a driver update has its own Skip (no rebuild for this driver) and its own When idle. Skip records that game alone; today's Skip dismisses every stale game at once, though the store already keeps one entry per game. This works from the Library on its own; the driver-update notification's way in is ticket 07. Part of item 5 of the [build spec](../../fewer-play-compiles/spec.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** resolved (commit 6669b32)

- [x] Skip on one game records only that game; the other stale games still need rebuilding and still count toward the driver-update notification.
- [x] When idle on one game queues only that game; the other stale games' state doesn't change.
- [x] The notification's existing Skip, for all games, still records every stale game.
- [x] Both UIs build.

## Comments

Built on 2026-11-21. Decided with the user: a labelled **Later** dropdown beside Add to queue, on rows of games waiting on their driver-update rebuild that aren't queued, with "Compile when idle" and "Skip for this driver"; a skipped game's row says "Skipped for this driver" until it is queued after all; the checks test the skip store's merge (`SkipOne`, `Skipped`) and the row rules (`ShowsLater`, `SkippedRebuildNote`), which both apps' rows share from the core (the Windows app keeps its own row class). When idle calls the existing one-game `EnqueueWhenIdle`, and the notification's all-games Skip (`DismissStale()`) is unchanged; both by reading.

Skip means what the notification's Skip means today: the game isn't offered again for this driver and game build. It doesn't keep the game out of the when-idle or right-away rebuilds, which don't read the skip list, so "no rebuild for this driver" above holds only in the Ask mode, where nothing rebuilds by itself. Making Skip also stop those rebuilds would change the notification's Skip in those modes and the command line's counts; it waits on the user's decision.

Decided 2026-12-05: Skip also stops the automatic rebuilds. The when-idle and right-away rebuilds queue only games not skipped for this driver and game build (`IdleRewarmGames` reads `OfferedStaleGames`); the scheduled `rewarm-stale --if-driver-changed` leaves skipped games out of its count too. A plain `rewarm-stale`, typed by the user, still rebuilds every stale game, as Add to queue does.

Not seen in a running app: no game waits on a rebuild on this PC now, so the menu can't show on real data, and the app's design mode with sample games would open a window here. Both menus find their row through the flyout's target button when they open; that this works, in the Windows app and in the Avalonia (Linux) one, is unverified until a run.
