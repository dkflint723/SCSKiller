# Real-game check

How to try a recorder you built (`proxy\build\Release\<name>.dll`) inside an installed game, then put the release one back. Ask the owner before each game launch: they play it.

## Steps

1. Close Kindling (process `SCSKiller`) and the game. Keep Kindling closed and don't reboot until step 6: while Kindling runs, including when it starts at sign-in, its recorder pass puts its own recorder back over any of its recorders in a game folder whose file version is the same as its own or older, while recording is on for that game (`Reconcile` in `ScsKiller.cs`). A dev build's version is 0.0.0.0, so it is replaced.
2. In the game folder, check the recorder there is the release one (its file version), then copy it to a backup folder outside the repo and note its SHA-256.
3. Note the current sizes of `scskiller.log` and `scskiller_creates.csv` in the game folder, so you read only this launch's part of them.
4. Copy the dev build over the recorder and confirm its hash matches the build output.
5. The owner plays. Before reading, confirm the recorder's hash still matches the dev build. Read the logs only after the game's process has exited: read while it ran, they came back stale.
6. Copy the backup back and confirm the hash matches the one from step 2. Kindling can be opened again.
