# Baseline first launches of the seven compiled games

Type: task
Status: open
Blocked by:

## Question

How many play compiles and startup compiles does each compiled game's first launch after the 11/12 compile produce on this PC, with Record while I play on?

HITL: the user plays; the agent reads the results.

Games: CONTROL Resonant, Onimusha: Way of the Sword, FINAL FANTASY RESONANCE, Halo: Campaign Evolved, Phantom Blade Zero, ACE COMBAT 8 (turn Record while I play on first: it is off), Castlevania: Belmont's Curse.

Checklist for the user, per game: no compile running in Kindling; start the game from its launcher with Kindling open; play a few minutes past the first loading screen; quit from the game's own menu.

For the six DirectX 12 games, a second short launch afterwards, played the same way, shows whether the first launch was hurt by the compile's databases still waiting to merge: the merge runs when the game exits (see [What "the compiled pipelines aren't in the game's cache yet" means](03-cache-not-reached-yet.md)). Castlevania needs only one launch.

Done when every game has a first-launch reading (hits, play compiles, startup compiles, worst compile time) or a stated reason it has none. If a driver update or recompile happens before a game is played, its reading is taken on the next first launch instead.
