# 04: Real-game check

**What to build:** one D3D12 game on the owner's PC is played for a few minutes with the new recorder (by the owner, or launched with their OK), and its launch is read back to confirm that real **driver verdicts** arrive in a real game and how they compare with the timing rule. This checks the spec's hypothesis that threads creating at the same moment are rare enough that "unknown" verdicts stay few. A ray tracing game also covers ticket 03, if it is done.

**Blocked by:** 02 (The counts use the driver verdict for pipelines)

**Status:** needs-info (parked by the owner 2026-12-07: on driver 621.47 the self-test's graphics pipeline read "missed" when, going by its time, the disk cache served it; a bundled Agility SDK 1.618 runtime gives no verdicts and 1.619.1 gives only "unknown"; see [the research note](../research/agility-sdk-device-statistics.md) and the results below. Reopen when a driver or runtime reports its own cache hits)

**Code:** the recorder and self-test changes these notes measure (commit 5968cb7: `proxy/proxy.cpp`, and `proxy/selftest.cpp` with the self-test's verdicts phase) live only on branch `feat/driver-verdict`, unmerged. They are not on main.

- [ ] The game, the date, the driver version and the launch are recorded here.
- [ ] Recorded: how many creates got a verdict, how many "unknown", how many none.
- [ ] Recorded: play compiles by the driver beside play compiles the timing rule would have counted for the same launch.
- [ ] If "unknown" verdicts are a large share of creates, the threading hypothesis is disproved: stop and bring the numbers to the owner.

## Early run, before ticket 02 (2026-12-07)

Run early, on the owner's call, with only ticket 01's recorder: the ticket 01 self-test had found that graphics pipelines read "missed" even when the cache served them, and this run was to show whether a real game does the same. All numbers measured.

- **Setup:** Onimusha: Way of the Sword (Steam), RTX 5090, driver 621.47. The `feat/driver-verdict` recorder (commit 5968cb7) was copied over the release recorder by hand, with Kindling closed, and played for about 13 minutes from 7:19 PM. The release recorder was put back afterwards, and its hash matches.
- **First try lost:** the PC restarted at 6:34 PM, and Kindling, started at sign-in, put its release recorder back before that play. That session (86,769 creates) has no verdict fields.
- **Result: no verdicts at all.** The log says `verdicts: none from this driver (no device statistics; adapter family NVIDIA_BLACKWELL_GB202)`. All 27,450 rows carry the two new fields, empty.
  - 26,687 of the rows are pipeline library loads, which get no verdict by design. 755 are compute creates and 8 are graphics creates.
  - After the first present, 71 creates: the timing rule counts 60 hits and 11 compiles.
- **Why the statistics interface was missing is unknown.** Two candidates:
  1. The game ships its own D3D12 runtime (Agility SDK `D3D12Core.dll` 1.618.1), while the self-test ran on Windows' runtime (10.0.26100.10068). That SDK version may not have the statistics interface.
  2. ReShade (as `dxgi.dll`), RenoDX and REFramework are loaded in this game, and one of them may wrap the device without passing that interface through.

  A test that separates the two: the self-test's verdicts child run with the 1.618.1 runtime and no mods.
- **Settled the same day: candidate 1, the runtime.** A standalone probe in its own process, with no recorder and no mods, made one device on each runtime and asked it for the interface:
  - Windows' runtime: the interface is there, `GetStateObjectStatistics` returns S_OK.
  - The game's `D3D12Core.dll` 1.618.1, loaded through `ID3D12SDKConfiguration1::CreateDeviceFactory(618, ...)`: E_NOINTERFACE (0x80004002). The probe confirmed that D3D12Core.dll loaded from the copied runtime's folder.

  So with Agility SDK 1.618.1 the runtime alone removes the interface. Whether a mod could also hide it wasn't tested. The first SDK whose header has the interface is 1.619.0 ([research note](../research/agility-sdk-device-statistics.md)).
- The game exited cleanly; RenoDX's log shows `shutdown:end` for both launches.

Not counted, since there were no verdicts: driver play compiles beside timing play compiles, and the "unknown" share.

## Second game: CONTROL Resonant (2026-12-07)

Same method: the branch recorder (commit 5968cb7) was copied in by hand with Kindling closed, then the release recorder was put back, and its hash matches. RTX 5090, driver 621.47; the launch's session began at 7:44 PM. All numbers measured.

- The game bundles Agility SDK 1.619.1. The recorder logged `verdicts: the driver gives them`. Reading the counters cost a median of 0.0030 ms per create. That is the last cost line the log holds, written at the 1,000th create, 997 of them judged.
- **Every judged create read "unknown":** 605 compute creates and 803 desc-stream creates, 1,408 in all. No create got "missed" or "hit". 6 ray tracing state objects got none, by design.
- Driver play compiles beside timing play compiles: not counted, since there was no firm verdict.
- **Threads are not the cause.** The creates came from 31 threads, with up to 30 at once. But 187 creates had no other thread's create overlapping them, and all 187 still read "unknown". (Each create's span came from the recording's return time minus its duration and the recorder's own time.)
- **The runtime is the cause.** A standalone probe, single-threaded with no mods, created one fresh compute pipeline and then its repeat, and printed the raw counter changes:

  | Runtime | Fresh create | Repeat |
  |---|---|---|
  | Windows' own | total missed +1, unknown 0 | total missed 0 (a hit), unknown 0 |
  | CONTROL's 1.619.1 | unknown +1 | unknown +1 |

  Both runtimes pass the ABI support check (S_OK). The spec says "unknown" means the driver did not look the object up in the runtime's caches. With 1.619.1, NVIDIA 621.47 doesn't. Whether a later 1.619.x runtime changes that (its release notes list an "ASD cache hit-rate stats fix") is a hypothesis.
- The stop criterion applies: "unknown" is 100% of judged creates. These "unknown"s came from the driver, as the probe shows, not from threads, so they neither prove nor disprove the threading hypothesis. The numbers went to the owner on 2026-12-07, who parked the work.
- Side notes:
  - On Windows' runtime, the fresh create counted PSDB missed +0 but total missed +1, and the repeat PSDB missed +1 but total missed 0. That ordering looks backwards and is unexplained.
  - A compute repeat in the same process read as a hit, while the self-test's graphics repeats read "missed".

**What this leaves:** on this PC with driver 621.47, firm verdicts come only from games on Windows' own runtime. No such game was run. On that runtime, the self-test's graphics pipeline read "missed" when, going by its time, NVIDIA's disk cache served it.
