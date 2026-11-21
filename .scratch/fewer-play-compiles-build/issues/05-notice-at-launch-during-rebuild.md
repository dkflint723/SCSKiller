# 05: Notice when a game waiting on its driver-update rebuild starts

**What to build:** when a game that is stale from a GPU driver update starts before its **rebuild**, Kindling says the game is still waiting on its rebuild, in the manner of its existing notice for a game that starts before its compile's cache files are merged. Not for games stale for other reasons, such as "can now compile more pipelines". Item 4 of the [build spec](../../fewer-play-compiles/spec.md); decided in [What a launch during a driver-update rebuild should do](../../fewer-play-compiles/issues/12-launch-during-rebuild.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** ready-for-agent

- [ ] A driver-stale game starting raises the notice.
- [ ] A game stale for another reason starting raises none; a ready game starting raises none.
- [ ] Real check: at the next driver update, a game launched before its turn shows the notice.
