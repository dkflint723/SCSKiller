# 04: Keep the failed keys and split "not created by the last compile"

**What to build:** a compile's failed keys survive it. Every failed-keys file the compile gathers (one per warm process, plus the stopped segments' file of a compile that was stopped and resumed) is written into one file in the game's folder before the work folder is deleted, replacing the previous compile's. The `scskiller status` first-launch line then splits "not created by the last compile" into "tried and failed" (its key is in the kept file) and "never tried" (left out of the plan or skipped). Item 3 of the [build spec](../../fewer-play-compiles/spec.md).

Assumption to prove: the session log's key column and the failed file both hold the pipeline's record key; a match on a real game hasn't been seen.

**Blocked by:** 03 (Count the play compiles whose exact pipeline was compiled)

**Status:** ready-for-agent

- [ ] After a fixture compile, its failed keys are in the game's folder, and the next compile replaces them.
- [ ] A resumed fixture compile keeps the stopped segments' keys as well as the last segment's.
- [ ] A play compile whose key is in the kept file counts as "tried and failed"; one of the same shape whose key isn't counts as "never tried".
- [ ] Real check: the first real compile that reports failed pipelines, followed by a first launch, shows a key match; if no compile fails, the match stays recorded as unproven.
