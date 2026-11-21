# 03: Count the play compiles whose exact pipeline was compiled

**What to build:** `scskiller status` shows a game's **first launch** **play compiles** in three groups: the exact pipeline was compiled and the game's lookup still missed it (the session log's `known` column, which the app doesn't read today), the same shaders were compiled under another pipeline state, and not created by the last compile. The app's detail page stays as it is. Item 2 of the [build spec](../../fewer-play-compiles/spec.md); background in [How a play compile is classified](../../fewer-play-compiles/issues/02-classify-play-compiles.md).

**Blocked by:** 01 (Check project for Kindling)

**Status:** resolved (commit 6f5da59; its real check stays open)

- [x] A fixture session log with play compiles in each of the three groups gives each count in the status line.
- [x] A fixture of the same shape with no exact-pipeline rows shows 0 for that group.
- [ ] Real check: the next first launch of a compiled game shows the split in `scskiller status`.

## Comments

Built on 2026-11-21. Decided with the user: the three groups split the compiles the "1st launch" line already counts, which cover the whole launch, startup included (the first-launch reader doesn't split out startup), so they add up to that line's compile count; and the checks test the session log reader's count and the status line's text, not the CLI command. The two-way text the problem report uses stays as it is, and a first launch recorded before this change keeps it on the status line too.

The status label is "already compiled but missed". It holds on a first launch after a complete compile, whose warmed list makes `known` mean the last compile created it. Without that list, `known` also counts keys the recorder had imported without compiling them on this PC, which the label overstates. An exact compile counts only within the tuple-known ones, so the groups can't go negative; a check covers a row known but not tuple-known, which today's proxy never writes. Before that check existed, the reader taking `known` from the wrong column failed all four count and text checks; with exact compiles counted outside the tuple-known ones, the nesting check fails. The real check waits for a first launch after the next compile, under a build that has this change.
