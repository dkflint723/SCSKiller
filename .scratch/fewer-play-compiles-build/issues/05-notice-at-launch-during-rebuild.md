# 05: Notice when a game waiting on its driver-update rebuild starts

**What to build:** when a game that is stale from a GPU driver update starts before its **rebuild**, Kindling says the game is still waiting on its rebuild, in the manner of its existing notice for a game that starts before its compile's cache files are merged. Not for games stale for other reasons, such as "can now compile more pipelines". Item 4 of the [build spec](../../fewer-play-compiles/spec.md); decided in [What a launch during a driver-update rebuild should do](../../fewer-play-compiles/issues/12-launch-during-rebuild.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** resolved (commit 5e6aa5e; its real check stays open)

- [x] A driver-stale game starting raises the notice.
- [x] A game stale for another reason starting raises none; a ready game starting raises none.
- [ ] Real check: at the next driver update, a game launched before its turn shows the notice.

## Comments

Built on 2026-11-21. Seam agreed with the user: the rule for a game waiting on a driver-update rebuild (`WaitsOnRebuild`), now shared by the rebuild list (`DriverStaleGames`) and the notice, plus the notice text; that the game poll raises it only for a start it saw (not a game already running at the app's first poll), once per start, was checked by reading. Wording chosen by the user: "<game> started before its rebuild." / "The driver update cleared its compiled shaders, so it may stutter until Kindling rebuilds it." Both apps show it as they show the core's other notices (the Windows app only while its notifications are on).

Not handed over from the command line: the CLI watches games only in its before/after mode, where nothing passes notices to the app, so no `--notice rebuild` is ever sent.

Unchecked: a game that starts while its own rebuild runs probably still counts as waiting, so it gets this notice; if that rebuild's cache files are then still being merged, the existing "started before its compile was in the game's cache" notice may also show for the same start. Confirming it needs reading when the stale mark clears during a rebuild.
