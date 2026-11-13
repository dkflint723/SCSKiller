# How a play compile is classified

Type: research
Status: resolved
Blocked by:

## Question

From Kindling's source, what does the app record about the pipelines a launch still compiled, and can each play compile be classified as one of: in the plan and compiled but missed by the game's lookup (a cache key mismatch), in the plan but not compiled (failed, skipped, left out by a size limit), or not in the plan at all (coverage)? Name the files and fields that hold it (for example `cold.keys`, `CompileUnreached`, the session log `scskiller_creates.csv`), what each one means, and what a diagnosis of one game's first launch would read, step by step. If a category can't be told apart from the data the app keeps, say what is missing.

## Answer

Partly. The recorder writes one row per pipeline the game creates to `scskiller_creates.csv`, with the columns `t_ms,kind,known,tuple_known,ms,key,proxy_ms,tid,presents` (`proxy/proxy.cpp:1561`). For a play compile (a row over 3 ms after loading):
- `known=1`: the last compile created this exact pipeline and the game's lookup still missed it. This is the cache-key mismatch case. The app never reads this column: it reads `tuple_known` (column 3) and `presents` (column 8) only (`src/SCSKiller.Core/App/SessionLog.cs:251-252`).
- `known=0, tuple_known=1`: the same shaders and root signature were compiled, but under another pipeline state.
- `known=0, tuple_known=0`: the last compile didn't create it.

The last bucket can't be split into "in the plan but failed, skipped or left out" and "not in the plan at all" from what the app keeps. The compile's `scskiller_failed.keys` and `skipped.txt` live in its work folder, which is deleted after every compile (`src/SCSKiller.Core/App/ScsKiller.cs:12822`); only counts survive in `state.json`. `cold.keys` and the first-launch figures cover the whole launch, startup included, and `cold.keys` exists on NVIDIA only with a 20 ms threshold, not 3 ms.

So a first-launch diagnosis today reads the session log's rows after loading, splits them by `known`/`tuple_known`, and stops at "not created by the last compile" for the rest. Keeping the failed and skipped keys, and reading the `known` column, are candidate spec items for the ranking.

Findings: [research/02-classify-play-compiles.md](../research/02-classify-play-compiles.md)
