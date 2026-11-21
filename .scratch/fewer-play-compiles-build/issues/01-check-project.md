# 01: Check project for Kindling

**What to build:** a tracked check project, `tests/Kindling.Checks`, that any later session can build and run with one command, and whose run prints its exit code and how many checks ran. Its first check pins today's first-launch figures read from a fixture session log. That way every later ticket of the [build spec](../../fewer-play-compiles/spec.md) starts from a working harness and a known-good starting point. The repo tracks no C# test source today; the audit's git-ignored harness under `.superpowers/checks` shows a working shape: a console project that references the built Core and sees Core's internals because its assembly is named `SCSKiller.Tests`, the only name Core grants them to. The new project needs that assembly name, or Core a second grant.

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] The project is tracked by git and builds against the current Core.
- [ ] One command runs it; the run prints its exit code and the number of checks run, and a run of 0 checks fails.
- [ ] The first check pins today's first-launch figures from a fixture session log, and fails when an expected figure is changed (shown once by breaking it).
