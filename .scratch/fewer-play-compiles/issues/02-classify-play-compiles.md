# How a play compile is classified

Type: research
Status: open
Blocked by:

## Question

From Kindling's source, what does the app record about the pipelines a launch still compiled, and can each play compile be classified as one of: in the plan and compiled but missed by the game's lookup (a cache key mismatch), in the plan but not compiled (failed, skipped, left out by a size limit), or not in the plan at all (coverage)? Name the files and fields that hold it (for example `cold.keys`, `CompileUnreached`, the session log `scskiller_creates.csv`), what each one means, and what a diagnosis of one game's first launch would read, step by step. If a category can't be told apart from the data the app keeps, say what is missing.
