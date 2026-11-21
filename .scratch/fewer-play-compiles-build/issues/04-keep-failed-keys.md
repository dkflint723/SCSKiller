# 04: Keep the failed keys and split "not created by the last compile"

**What to build:** a compile's failed keys survive it. Every failed-keys file the compile gathers (one per warm process, plus the stopped segments' file of a compile that was stopped and resumed) is written into one file in the game's folder before the work folder is deleted, replacing the previous compile's. The `scskiller status` first-launch line then splits "not created by the last compile" into "tried and failed" (its key is in the kept file) and "never tried" (left out of the plan or skipped). Item 3 of the [build spec](../../fewer-play-compiles/spec.md).

Assumption to prove: the session log's key column and the failed file both hold the pipeline's record key; a match on a real game hasn't been seen.

**Blocked by:** 03 (Count the play compiles whose exact pipeline was compiled)

**Status:** resolved (commit eba2edc; its real check stays open)

- [x] After a fixture compile, its failed keys are in the game's folder, and the next compile replaces them.
- [x] A resumed fixture compile keeps the stopped segments' keys as well as the last segment's.
- [x] A play compile whose key is in the kept file counts as "tried and failed"; one of the same shape whose key isn't counts as "never tried".
- [ ] Real check: the first real compile that reports failed pipelines, followed by a first launch, shows a key match; if no compile fails, the match stays recorded as unproven.

## Comments

Built on 2026-11-21. Changed with the user's decision: a plan item's failed key is its 'P' record's key, which no create of the game's matches, so only recorded pipelines' failures can be matched. The status line therefore says "N failed in the last compile" for those, and the rest, planner-made failures included, stay "new"; it never says "never tried" (criterion 3 holds with that wording). On this PC on 2026-11-21, the last compiles failed 0 pipelines for most games, 1 to 4 for three, and 471 for Onimusha: Way of the Sword, whose plan mixes 52,093 recorded pipelines and 140,112 planner-made ones.

Seams agreed with the user: the keep function (`Recordings.KeepFailed`) with sample files in a temp folder, and the session log reader's count from a sample kept set; no real compile ran. That the compile hands the keep function its stopped segments' file was checked by reading: the list it passes is the work folder's failed files plus the stopped segments' file, the same list the warmed list is built from. The kept file is written in the completed case only, where the compile's time (`WarmedAt`) is set, so a first launch is judged with the failures of the same compile; a ray-tracing-only, stopped or failed compile changes neither. The kept file is written as soon as the failed files are listed, before the warmed list, in its own try: if its write fails, it is removed rather than left from an earlier compile, and the compiled-items record is kept. If listing the work folder's failed files fails, nothing after it runs (the warmed list isn't written either) and the earlier compile's kept file stays.

The key match is unproven on a real game: the failed file and the session log's key column both hold the 20-byte record key as lowercase hex once read, but no real first launch has been read against a kept file. A Vulkan compile's failed keys are kept too; whether they ever match its session log's keys is unchecked.
