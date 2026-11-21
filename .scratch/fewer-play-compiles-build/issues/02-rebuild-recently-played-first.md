# 02: Rebuild the most recently played games first

**What to build:** after a GPU driver update, every path that starts a **rebuild** queues the games stale from that update by the time of their last run, most recent first, so the game you play next waits behind fewer games. Games never played follow, in today's order. The time comes from the game record's own last-run times, not the shown "played" time, which is blanked when the game was updated since its last compile. The paths are the driver-update notification's buttons (both UIs), When idle, Right away, and the CLI's run after a driver change. Item 1 of the [build spec](../../fewer-play-compiles/spec.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** ready-for-agent

- [ ] For each rebuild path, driver-stale games queue most recent first.
- [ ] A game updated since its compile (its shown played time blank) still sorts by its record's last-run time.
- [ ] Games never played come last, in today's order; a set with no never-played games is unchanged by that rule.
- [ ] Whether each queue keeps the order it's given is checked, not assumed.
- [ ] Real check, at the next driver update: app.log's rebuild order matches the games' last-played order.
