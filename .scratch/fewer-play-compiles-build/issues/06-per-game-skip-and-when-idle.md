# 06: Per-game Skip and When idle in the Library

**What to build:** in the Library of both desktop UIs, each game that needs a **rebuild** after a driver update has its own Skip (no rebuild for this driver) and its own When idle. Skip records that game alone; today's Skip dismisses every stale game at once, though the store already keeps one entry per game. This works from the Library on its own; the driver-update notification's way in is ticket 07. Part of item 5 of the [build spec](../../fewer-play-compiles/spec.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** ready-for-agent

- [ ] Skip on one game records only that game; the other stale games still need rebuilding and still count toward the driver-update notification.
- [ ] When idle on one game queues only that game; the other stale games' state doesn't change.
- [ ] The notification's existing Skip, for all games, still records every stale game.
- [ ] Both UIs build.
