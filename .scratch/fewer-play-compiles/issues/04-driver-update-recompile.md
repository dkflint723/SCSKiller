# What happens after a driver update

Type: research
Status: resolved
Blocked by:

## Question

After the driver went from 621.14 to 621.24, the app recompiled all seven compiled games by itself on 11/12 between 17:54 and 18:45. From the source and the app's own log (`%LOCALAPPDATA%\SCSKiller\app.log`, read only the lines needed): what triggers the recompile, in what order games are taken, how long each took here, and what a game launched before its turn gets: does it run on an empty cache (compiling what it misses, at startup or during play), is it held, or does Kindling compile alongside it? Say whether anything tells the user which games are not ready yet.

## Answer

On a driver change the app marks every game compiled for the old driver as needing a rebuild. On this PC the setting is Ask, so it shows a toast (Compile now / When idle / Skip) and starts nothing by itself; the log doesn't say which button started the 11/12 queue.

Games compile one at a time in alphabetical order, with no weighting by size or last play. Measured from app.log (script): 14m28s, 5s, 42s, 4m18s, 7m01s, 6m43s, 27m36s; 1h10m from detection (17:35:57) to the last one done (18:46:16).

A game launched before its turn is neither held nor warned at launch. By the app's own text the driver cleared its cache, so it starts empty: inferred, not measured. If its own compile is running, the compile yields and resumes after the game exits. If its turn hasn't come, the queue stalls on it (read from code, not exercised). Before play, the toast, the library's "Needs rebuilding" and the detail page say which games aren't ready; nothing does at launch.

Findings: [research/04-driver-update-recompile.md](../research/04-driver-update-recompile.md)
