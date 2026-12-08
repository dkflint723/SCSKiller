# 01: The recorder writes a driver verdict for each pipeline, and its cost is measured

**What to build:** in a D3D12 game, after each pipeline create the recorder already logs, it asks the driver's statistics interface for the device's running totals and adds two fields to that create's line in the recording log: the **driver verdict** (missed every cache, hit a cache, or unknown) and whether the precompiled shader database missed it. The driver call comes after the create's timer stops, so the logged duration is unchanged. Whether each device supports the verdicts is logged once. The real-GPU self-test's record run is extended to prove the verdicts mean what they say and to measure the call's cost, which decides the spec's cost gate. Implements the recorder half of the [spec](../spec.md) for pipelines (not ray tracing state objects).

**Blocked by:** None (can start immediately)

**Status:** needs-info (parked by the owner 2026-12-07: on driver 621.47 the self-test's graphics pipeline read "missed" when, going by its time, the disk cache served it; a bundled Agility SDK 1.618 runtime gives no verdicts and 1.619.1 gives only "unknown"; see [the research note](../research/agility-sdk-device-statistics.md) and ticket 04. Reopen when a driver or runtime reports its own cache hits)

**Code:** the recorder and self-test changes these notes measure (commit 5968cb7: `proxy/proxy.cpp`, and `proxy/selftest.cpp` with the self-test's verdicts phase) live only on branch `feat/driver-verdict`, unmerged. They are not on main.

- [ ] Each pipeline create line from a device with verdict support carries the verdict and the database miss, as fields after the existing ones; lines from a device without support carry none.
- [ ] A verdict is "missed" or "hit" only when the device's totals moved by exactly one create for this call; otherwise it is "unknown".
- [ ] Each device keeps its own previous totals.
- [ ] The duration logged for each create is measured as before, without the driver call.
- [ ] Once per device, the log says whether the driver gives verdicts (support check result, or no statistics interface).
- [ ] The self-test creates fresh pipelines and repeats them, and checks that the first is logged as missed and the repeat as hit; on a driver without support it reports "no verdicts" as its own outcome, never as a pass.
- [ ] The self-test prints the driver call's median added time per create.
- [ ] Run on the owner's PC only with their OK; the result (verdicts present or not, the median cost) is recorded in this ticket.
- [ ] Cost gate: if the median is over 0.1 ms, stop here and bring the numbers to the owner before ticket 02 starts.

## Result on the owner's PC (2026-12-06)

RTX 5090, driver 621.47, adapter family NVIDIA_BLACKWELL_GB202, no precompiled shader database registered. Build of commit 5968cb7. All numbers measured.

- **The driver gives verdicts.** All 604 creates of the self-test's verdicts phase got one; none read "unknown".
- **Cost: median 0.0003 ms per create** (500 creates, in each of three processes). This passes the 0.1 ms gate.
- **The self-test fails.** In this self-test run all 604 creates read "missed", including the same-process repeats of the graphics and stream output pipelines. In that phase the compute pipeline is created once per process. The compute "hit" below comes from a separate run, in a second process. In-process repeats took about 0.3 ms against 13 ms for the first create.
- **Second-process diagnostic:** the verdicts child ran twice with the same seed in one folder, dedupe off.
  - Compute pipeline: 4.43 ms "missed" in the first process, then 0.18 ms "hit" in the second. The verdict agrees with the time.
  - Graphics pipeline: 13.1 ms "missed" in the first process, then 1.02 ms in the second, but still **"missed"**. All 1,202 graphics creates across both runs read "missed".
  - Stream output pipeline: "missed" in both processes.

What this means, measured on one driver and one test pipeline of each kind:

- The driver didn't count a same-process repeat of the test's graphics or stream output pipeline as a cache hit, so the self-test's expectation was wrong for them. (A compute repeat on Windows' runtime later read as a hit; see ticket 04.)
- On this driver, a graphics pipeline that its disk cache served (going by its time) is still reported as missed.

So "missed" can't be trusted to mean a compile for graphics pipelines here. That is the premise ticket 02 rests on.

Whether real games' graphics pipelines behave the same is not known. Ticket 04's real-game check would show it, and the recorder at this commit already writes the fields that check needs.
