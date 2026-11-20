# Baseline first launches of the seven compiled games

Type: task
Status: resolved
Blocked by:

## Question

How many play compiles and startup compiles does each compiled game's first launch after the 11/12 compile produce on this PC, with Record while I play on?

HITL: the user plays; the agent reads the results.

Games: CONTROL Resonant, Onimusha: Way of the Sword, FINAL FANTASY RESONANCE, Halo: Campaign Evolved, Phantom Blade Zero, ACE COMBAT 8 (turn Record while I play on first: it is off), Castlevania: Belmont's Curse.

Checklist for the user, per game: no compile running in Kindling; start the game from its launcher with Kindling open; play a few minutes past the first loading screen; quit from the game's own menu.

For the six DirectX 12 games, a second short launch afterwards, played the same way, shows whether the first launch was hurt by the compile's databases still waiting to merge: the merge runs when the game exits (see [What "the compiled pipelines aren't in the game's cache yet" means](03-cache-not-reached-yet.md)). Castlevania needs only one launch.

Done when every game has a first-launch reading (hits, play compiles, startup compiles, worst compile time) or a stated reason it has none. If a driver update or recompile happens before a game is played, its reading is taken on the next first launch instead.

## Answer

Skipped by the user's decision on 2026-11-20, with no measurements. When checked that day, none of the seven games had a first-launch reading: Steam's last-played dates for the six Steam games were all 11/10 or earlier (CONTROL Resonant 11/10, FINAL FANTASY RESONANCE 11/06, Onimusha 11/03, Castlevania 10/31, Phantom Blade Zero 10/30, ACE COMBAT 8 10/10), Halo (Xbox app) had no play on record in Kindling, the recorder files beside the games hadn't been written since 11/12, and the games had been recompiled again on 11/15 (Halo then showed as needing a rebuild for 89,315 more pipelines).

The only play-compile figures on record are two sessions against older compiles: CONTROL Resonant on 11/10 (971 pipelines: 729 cache hits, 0 play compiles, 184 startup compiles, 55 ray-query recompiles, 3 ray tracing state objects compiled) and Onimusha on 10/18 (64,836 pipelines: 2,422 play compiles, the worst 771 ms). The ranking proceeds without a measured baseline; any spec item's acceptance test still names a first-launch measurement.
