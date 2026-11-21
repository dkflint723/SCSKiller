# 03: Count the play compiles whose exact pipeline was compiled

**What to build:** `scskiller status` shows a game's **first launch** **play compiles** in three groups: the exact pipeline was compiled and the game's lookup still missed it (the session log's `known` column, which the app doesn't read today), the same shaders were compiled under another pipeline state, and not created by the last compile. The app's detail page stays as it is. Item 2 of the [build spec](../../fewer-play-compiles/spec.md); background in [How a play compile is classified](../../fewer-play-compiles/issues/02-classify-play-compiles.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** ready-for-agent

- [ ] A fixture session log with play compiles in each of the three groups gives each count in the status line.
- [ ] A fixture of the same shape with no exact-pipeline rows shows 0 for that group.
- [ ] Real check: the next first launch of a compiled game shows the split in `scskiller status`.
