# 03: Ray tracing state objects get driver verdicts too

**What to build:** state object creates, additions to a state object included, get the same per-create **driver verdict** and database miss as pipelines, worked out from the driver's state object totals (kept separate from the pipeline totals), and the counts of state objects ready and compiled use it, with the timing rule (25 ms) wherever there is no verdict. Completes the [spec](../spec.md) for ray tracing.

**Blocked by:** 02 (The counts use the driver verdict for pipelines)

**Status:** needs-info (parked by the owner 2026-12-07: on driver 621.47 the self-test's graphics pipeline read "missed" when, going by its time, the disk cache served it; a bundled Agility SDK 1.618 runtime gives no verdicts and 1.619.1 gives only "unknown"; see [the research note](../research/agility-sdk-device-statistics.md) and ticket 04. Reopen when a driver or runtime reports its own cache hits)

- [ ] State object create and addition lines carry the verdict and the database miss, from the state object totals only.
- [ ] A state object with a verdict counts as ready or compiled by it; without one, by today's 25 ms rule.
- [ ] Pipeline verdicts are unaffected by state object creates on the same device, and the other way round.
- [ ] The self-test's ray tracing run shows a fresh state object as missed and its repeat as hit, or reports "no verdicts" as its own outcome (run only with the owner's OK).
- [ ] Fixture checks cover state objects with, without and with "unknown" verdicts, beside controls; the full check run passes with its count reported.
