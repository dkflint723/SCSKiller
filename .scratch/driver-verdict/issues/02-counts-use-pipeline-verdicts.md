# 02: The counts use the driver verdict for pipelines

**What to build:** when Kindling counts a launch's creates (the game page's "still had to compile" count, the share ready in play, the before/after report), a pipeline create with a **driver verdict** is a hit or a **play compile** (or **startup compile**) by that verdict, not by its time. Creates without one (old recordings, "unknown" verdicts, drivers without support, D3D11 and Vulkan) are judged by the timing rule exactly as today. The launch's counts carry which source decided (driver, timing, or both), and the problem report and app log name it. No screen changes. Implements the counting half of the [spec](../spec.md) for pipelines.

**Blocked by:** 01 (The recorder writes a driver verdict for each pipeline), including its cost gate passing

**Status:** needs-info (parked by the owner 2026-12-07: on driver 621.47 the self-test's graphics pipeline read "missed" when, going by its time, the disk cache served it; a bundled Agility SDK 1.618 runtime gives no verdicts and 1.619.1 gives only "unknown"; see [the research note](../research/agility-sdk-device-statistics.md) and ticket 04. Reopen when a driver or runtime reports its own cache hits)

- [ ] A slow create (over 3 ms) the driver says hit counts as a hit; a fast create the driver says missed counts as a compile.
- [ ] A create with an "unknown" verdict or no verdict is counted by today's timing rule, the RayQuery floor rule included.
- [ ] The startup/play split, library loads, failed-compile matching and the worst-compile figure are unchanged.
- [ ] A recording log written before this change gives the same counts as before.
- [ ] The counts' source reads "driver", "timing" or "both", and the problem report and app log show it.
- [ ] Fixture checks in the Kindling checks project cover each case above, each beside a control row of the same shape that shouldn't change.
- [ ] The full check run passes, with its executed-check count reported.
