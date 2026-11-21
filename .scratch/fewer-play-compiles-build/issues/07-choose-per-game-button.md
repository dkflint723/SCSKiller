# 07: Choose per game in the driver-update notification

**What to build:** the driver-update notification gets a fourth button, **Choose per game**, beside Compile now, When idle and Skip. It opens the Library filtered to games that need a **rebuild**, where ticket 06's per-game Skip and When idle are. The notification is built in two places (the Windows app's own builder and the shared one the other UI uses), and each has its own click handler; all four are covered. One notification per game was rejected: seven at once after a driver update. Part of item 5 of the [build spec](../../fewer-play-compiles/spec.md).

**Blocked by:** 06 (Per-game Skip and When idle in the Library)

**Status:** resolved (commit ba0a079; its real check stays open)

- [x] Both notification builders show Choose per game as the fourth button.
- [x] Its click, through each handler, opens the Library filtered to games that need rebuilding; the other three buttons behave as before.
- [ ] Real check: at the next driver update, use Choose per game once.

## Comments

Built on 2026-11-21. Decided with the user: the filter is a new "Needs rebuilding" option in both apps' Library Show list (every game whose row says Needs rebuilding: `LibraryShow.NeedsRebuilding`, Stale), which the button selects and the user can also pick; the checks test that filter rule only. The fourth button in both builders, the "choose" case in both click handlers (it opens the Library with that view and shows the window), and both pages taking the view as their navigation argument were checked by building both apps and reading; the other three buttons' cases are unchanged. The Settings note on the Ask mode, in both apps, now names the fourth button too. Not seen in a running app or a real notification.

Unverified until a run: going back to that Library entry re-applies Needs rebuilding (both apps keep the argument in their history); whether a second Choose per game click on the Windows app, already on that entry, re-applies the view; and whether the Windows app's first navigation to the Library at a cold start can replace the view the click chose.
