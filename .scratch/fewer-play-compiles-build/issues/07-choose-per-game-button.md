# 07: Choose per game in the driver-update notification

**What to build:** the driver-update notification gets a fourth button, **Choose per game**, beside Compile now, When idle and Skip. It opens the Library filtered to games that need a **rebuild**, where ticket 06's per-game Skip and When idle are. The notification is built in two places (the Windows app's own builder and the shared one the other UI uses), and each has its own click handler; all four are covered. One notification per game was rejected: seven at once after a driver update. Part of item 5 of the [build spec](../../fewer-play-compiles/spec.md).

**Blocked by:** 06 (Per-game Skip and When idle in the Library)

**Status:** ready-for-agent

- [ ] Both notification builders show Choose per game as the fourth button.
- [ ] Its click, through each handler, opens the Library filtered to games that need rebuilding; the other three buttons behave as before.
- [ ] Real check: at the next driver update, use Choose per game once.
