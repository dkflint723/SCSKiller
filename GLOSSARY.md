# Kindling

An unofficial fork of SCSKiller: it compiles PC games' shader pipelines into the GPU driver's cache ahead of play so games stutter less.

## Language

**Compile**:
Kindling building a game's pipelines ahead of play so the driver's cache already holds them when the game asks.
_Avoid_: warm, precompile, cache build

**Driver verdict**:
The GPU driver's own answer, for one pipeline the game created, of whether any cache already held it; where it has none, the create's time decides. A parked design term: Kindling doesn't use it yet (see `.scratch/driver-verdict/spec.md`).
_Avoid_: cache count, driver stats

**First launch**:
The game's first launch after a complete compile; the launch a compile's coverage is judged on.
_Avoid_: first run, test launch

**Play compile**:
A pipeline the game compiles after it has finished starting up or loading; this is what counts as a stutter.
_Avoid_: stutter (on its own), hitch, cache miss

**Rebuild**:
A compile done again because the game's last one was made for a different GPU driver.
_Avoid_: re-warm, recompile, driver refresh

**Startup compile**:
A pipeline the game compiles while it starts up or shows a loading screen; tracked, but not counted as a stutter.
_Avoid_: load compile, loading stutter
