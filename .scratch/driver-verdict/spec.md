# Spec: driver verdict for play compiles

**Status:** needs-info (parked by the owner 2026-12-07: on driver 621.47 the self-test's graphics pipeline read "missed" when, going by its time, the disk cache served it; a bundled Agility SDK 1.618 runtime gives no verdicts and 1.619.1 gives only "unknown"; see [the research note](research/agility-sdk-device-statistics.md) and ticket 04. Reopen when a driver or runtime reports its own cache hits)

**Code:** the recorder and self-test changes these notes measure (commit 5968cb7: `proxy/proxy.cpp`, and `proxy/selftest.cpp` with the self-test's verdicts phase) live only on branch `feat/driver-verdict`, unmerged. They are not on main.

Decided in the design session of 2026-12-06, from the research note [new shader tech and features](../shader-tech-research/research/01-new-shader-tech-and-features.md). Vocabulary is in `GLOSSARY.md` (**driver verdict**, **play compile**, **startup compile**, **first launch**).

## Problem Statement

When I play a game after Kindling compiled it, Kindling tells me how many pipelines "still had to compile" and how much was ready. Those numbers are guesses from timing: a pipeline create that took 3 ms or less counts as a cache hit, a slower one as a compile (25 ms for ray tracing state objects). A slow hit counts as a play compile, and a fast compile counts as a hit, so I can't fully trust the count I judge a compile by, or the before/after report I'd share.

## Solution

In D3D12 games, the recorder asks the GPU driver, after each pipeline or state object the game creates, whether any cache already held it. That answer, the **driver verdict**, decides hit or compile wherever the driver gives one. Where it doesn't (an "unknown" answer, a driver without the feature, a recording made before this change, D3D11 and Vulkan games), the timing rule decides, exactly as today. What I see on the game page and in the before/after report keeps its wording; the numbers become exact where the driver answered. The recorder log and the problem report say which one decided.

The recorder also writes down whether the precompiled shader database (Advanced Shader Delivery) missed each create. Nothing shows it yet; it is kept for the local ASD prototype that follows.

## User Stories

1. As a player, I want the "still had to compile" count on the game page to come from the driver, so that I can trust it as a measure of what stuttered.
2. As a player, I want the share of pipelines that were ready in play to come from the driver, so that a slow cache hit isn't shown as a play compile.
3. As a player, I want a fast compile to be counted as a compile, so that a small, quick play compile isn't hidden as a hit.
4. As a player, I want the before/after report to use the driver's verdicts, so that the comparison I share is exact.
5. As a player on a driver without this feature, I want the counts to work exactly as before, so that nothing breaks or goes blank.
6. As a player, I want creates the driver answers "unknown" for to be judged by timing, so that every create is still counted once.
7. As a player with older launches on record, I want their counts to stay as they were, so that past launches stay comparable.
8. As a player of D3D11 or Vulkan games, I want their counts unchanged, so that only D3D12 games are affected.
9. As a player, I want startup compiles and play compiles split exactly as today, so that the meaning of a play compile doesn't change.
10. As a player, I want loads from the game's own pipeline library classified exactly as today, so that they aren't miscounted (the driver doesn't count them).
11. As a player of ray tracing games, I want ray tracing state objects to get a driver verdict too, so that their ready and compiled counts are exact.
12. As a player, I want the extra driver call kept out of each create's measured time, so that it doesn't slow creates past the timing threshold or skew the hitch report.
13. As a player, I want the recorder's extra work per create to stay small, so that recording doesn't add stutter of its own.
14. As a player whose game makes more than one D3D12 device, I want each device's verdicts worked out from that device's own totals, so that one device's creates aren't charged to another.
15. As a player filing a problem report, I want the report to say whether the counts came from the driver or from timing, so that whoever reads it knows how exact they are.
16. As a maintainer reading a recorder log, I want each create's line to carry its verdict, so that I can check a count by hand.
17. As a maintainer, I want the recorder to log once per device whether the driver supports the verdicts, so that a session without them is explained.
18. As a maintainer planning local ASD, I want each create's line to record whether the precompiled database missed it, so that the prototype can tell whether its database was used.
19. As a maintainer, I want an old app reading a new recorder log to keep working, so that mixed versions during an update don't fail.
20. As a maintainer, I want the real-GPU self-test to show a fresh pipeline as a miss and its repeat as a hit, so that I know the verdicts mean what they say on this driver.
21. As a maintainer, I want the self-test to report the driver call's median cost per create, so that the 0.1 ms cost gate is decided by a measurement.

## Implementation Decisions

- **Scope:** D3D12 only. The driver statistics interface (`ID3D12DeviceStatistics::GetStateObjectStatistics`, from the D3D12 device cache statistics spec) exists only there.
- **Support check:** per device, `CheckFeatureSupport(D3D12_FEATURE_SHADER_CACHE_ABI_SUPPORT)`; `E_FAIL`, or no statistics interface from `QueryInterface`, means no verdicts for that device. The result is logged once per device.
- **Per-create verdict:** the recorder reads the device's running totals before and after each create it already records (pipeline creates and state object creates, including additions to a state object). From the change it works out, for that one create: missed every cache, hit a cache, or unknown (the driver's unknown counter moved, or the totals moved by other than one). The PSO totals and the state object totals are read separately.
- **Concurrency:** creates on several threads of one device can overlap, so a before/after difference may include another thread's create. When the totals moved by more than one, the verdict is "unknown" and timing decides. (Hypothesis: overlaps are rare enough not to matter; the self-test and the real-game check show how often "unknown" comes up.)
- **Timing untouched:** the driver call is made after the create's timer stops. The timed duration written for each create stays what it is today.
- **Precompiled database miss:** recorded the same way from the PSDB counter, beside the verdict. No reader uses it yet.
- **Recording log:** each create line gains the verdict and the database miss as fields added after the existing ones, so a reader that doesn't know them ignores them. Lines without them (older recorders, D3D11, Vulkan, no support) mean "no verdict".
- **Counting:** the module that turns a launch's create lines into counts (play hits, play compiles, startup compiles, library loads, state objects ready and compiled) takes the driver verdict over the timing rule wherever one is present, for pipelines and state objects alike. Library loads, the startup/play split, the RayQuery floor rule for creates without a verdict, failed-compile matching and the worst-compile figure stay as they are.
- **Source label:** the launch's counts carry which source decided: driver, timing, or both (some creates each way). The problem report and the app log name it. No screen changes.
- **Several devices:** each device keeps its own previous totals.
- **Cost gate:** the first build step measures the call's median added time per create on the real GPU. Above 0.1 ms, the build stops and the numbers go back to the owner before anything else is built.

## Testing Decisions

- A good test checks behavior from outside: recording log lines in, counts out; a pipeline created on the GPU, its logged verdict out. No test reaches into the recorder's internals or the counting loop.
- **Seam 1, recording log to counts (C# checks):** fixture recording logs with verdict rows, "unknown" rows, rows with no verdict (an old recorder), mixed sessions, state objects, library loads, and a create on each side of the startup boundary. Each check asserts the exact counts and the source label, and every case that should differ from the timing rule sits beside a control row of the same shape that shouldn't. Prior art: the first-launch and failed-keys checks in `tests/Kindling.Checks`, which read fixture logs under its `Fixtures` folder and count sessions.
- **Seam 2, the recorder's real-GPU self-test:** the existing record run through the recorder d3d12.dll, extended. It creates fresh pipelines (seeded shaders, so nothing is cached) and repeats them, and checks that the first create's row is a miss and the repeat's a hit, or that every row is "no verdict" on a driver without support, reported as such rather than as a pass. It reports the driver call's median cost per create for the cost gate. Prior art: `selftest` record and warm phases.
- The self-test opens no windows of its own but uses the GPU; it runs only with the owner's OK. A real-game check (one DX12 game, launched by the owner or with their OK) confirms that real verdicts arrive and how often "unknown" comes up.

## Out of Scope

- D3D11 and Vulkan games.
- Any change to the game page, Settings or any other screen.
- Using the precompiled database miss for anything (it is for the local ASD prototype).
- Local ASD itself.
- Changing the timing thresholds.
- Statistics for loads from the game's own pipeline library.

## Further Notes

- The owner's PC: RTX 5090, driver 621.47. Microsoft's ASD announcement lists NVIDIA support from 621.01, so verdicts are expected there; that is unconfirmed until the self-test runs.
- The spec page doesn't say which D3D12 runtime or Agility SDK version introduced the statistics interface; its absence is handled the same way as no driver support.
