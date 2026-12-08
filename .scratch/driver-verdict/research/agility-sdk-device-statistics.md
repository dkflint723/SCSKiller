# Which D3D12 runtimes give driver verdicts, and what "missed" means

Researched 2026-12-07 from web sources. A sub-agent did the reading; the claims marked **checked** were re-read by hand against the source the same day. Nothing was downloaded.

**Code:** the recorder and self-test changes these notes measure (commit 5968cb7: `proxy/proxy.cpp`, and `proxy/selftest.cpp` with the self-test's verdicts phase) live only on branch `feat/driver-verdict`, unmerged. They are not on main.

## Short answer

- **The interface first ships in Agility SDK 1.619.0**, a retail release (dated 2026-02-24 on NuGet; see Open). It is in every later release: 1.620.x and 1.621.0 (2026-12-01). **Checked:** the DirectX-Headers `d3d12.h` at tag v1.619.0 names `ID3D12DeviceStatistics` 24 times, and at v1.618.2 not once. The header shows the API, not a runtime that implements it; CONTROL's 1.619.1 runtime was measured to have it.
  - So a bundled runtime older than 1.619 has no verdicts when Windows loads it. On this PC, Windows loads only a bundled 1.618.x over its own runtime (see the scan below); Onimusha's 1.618.1 answered E_NOINTERFACE.
- **Windows' own runtime:** no source names the Windows build that first has it. On the owner's PC it is there: build 26300, `D3D12Core.dll` 10.0.26100.10068, measured.
- **"Missed" does not mean "compiled."** **Checked**, the spec's own words: "Future revisions will enable the driver to inform the runtime of in-memory object re-use, as well as use of driver internal caches that the runtime doesn't otherwise observe." A driver's own disk cache hit can therefore be reported as missed today. That matches the self-test: a graphics pipeline read missed at 1 ms in a second process, against 13 ms the first time.

## Findings

### When the interface ships
- Header evidence: as above (raw `include/directx/d3d12.h` at tags v1.618.2 and v1.619.0, https://github.com/microsoft/DirectX-Headers).
- The Agility SDK downloads page lists 1.619.0 as retail. Its description is "Advanced Shader Delivery supplemental APIs for developer workflow and statistics". 1.619.5 and 1.619.6 list an "ASD cache hit-rate stats fix". (https://devblogs.microsoft.com/directx/directx12agility; the agent read it through a summarizing fetch, so it is not checked.)
- NuGet dates for Microsoft.Direct3D.D3D12 1.619.0 to .6: 2026-02-24 to 2026-09-14 (https://www.nuget.org/packages/Microsoft.Direct3D.D3D12; not checked).
- The GDC 2026 post says the statistics API arrived in 1.619 (https://devblogs.microsoft.com/directx/advanced-shader-delivery-whats-new-at-gdc-2026/; not checked).

### What the counters mean (spec: https://microsoft.github.io/DirectX-Specs/d3d/D3D12DeviceCacheStatistics.html)
- `NumPSDBCacheMissed`: a created object that wasn't in a precompiled shader database (PSDB). **Checked:** "A PSDB miss may still be locally cached by driver from a previous creation."
- `NumTotalCacheMissed`: not found in any cache the runtime observes, "precompiled or driver-local", per the agent's reading of the spec; not checked word for word.
- `NumCacheUnknown`: **checked**, "the driver did not try to lookup the created object in the D3D12 runtimes caches". This is expected from drivers without the ASD driver interface, and it says nothing about whether the object was cached. The local SDK header 10.0.26100.0 names the field `NumCacheUnknown`, checked. The agent saw `NumPSDBCacheUnknown` in one place on the spec page; the header is what the code compiles against.
- Same-process repeats and the driver's internal caches: **checked**, not reported yet (the quote above).
- Support check: `CheckFeatureSupport(D3D12_FEATURE_SHADER_CACHE_ABI_SUPPORT)` returns E_FAIL when the driver lacks the feature, **checked**.

### NVIDIA
- No NVIDIA developer document or release note on these counters was found.
- Driver 621.01 (2026-10-21) added Advanced Shader Delivery support, according to press coverage only (https://www.thefpsreview.com/2026/10/23/advanced-shader-delivery-reaches-every-rtx-gpu-with-geforce-621-01-and-snapdragon-x2-joins-the-party/). NVIDIA's own notes weren't read.
- On the owner's PC (driver 621.47) with Windows' runtime, the counters never read "unknown" in the self-test or the probe. So there the driver does look up the runtime's caches. Going by the self-test's timing, it doesn't report hits in its own disk cache. With CONTROL's 1.619.1 runtime every create read "unknown" (ticket 04).

## The owner's games (scanned 2026-12-07, measured)

Windows loads a game's bundled runtime only when the game asks for a newer SDK version than Windows' own runtime has. Small probe programs settled where that line falls on this PC (Windows 11 build 26300, its own `D3D12Core.dll` 10.0.26100.10068, which has the interface). Each probe exported one SDK version the way a game does and sat beside a copy of that game's own `D3D12Core.dll`; each printed which runtime Windows chose and whether the device had the interface.

| SDK version the probe asked for | Runtime Windows chose | Interface |
|---|---|---|
| 610, 611, 614, 616 | Windows' own | yes |
| 618 | the bundled 1.618.1 | **no** |
| 619 | the bundled 1.619.1 | yes |

So Windows' own runtime counts as SDK 616 or 617, and **only a bundled 1.618.x runtime takes the interface away** on this PC. A bundled 1.619.1 runtime has it, but there every verdict was "unknown" (ticket 04).

Kindling's game list, with each game's bundled runtime taken from its install folder:

| Game | API | Bundled runtime | Verdicts |
|---|---|---|---|
| Onimusha: Way of the Sword | D3D12 | 1.618.1 | **none** (also seen in the real game, ticket 04) |
| CONTROL Resonant | D3D12 | 1.619.1 | interface yes, every verdict **"unknown"** (in game and in the probe, ticket 04) |
| ACE COMBAT 8 | D3D12 | 1.611.2 | yes (Windows' runtime) |
| FINAL FANTASY RESONANCE | D3D12 | 1.614.0 | yes (Windows' runtime) |
| Phantom Blade Zero | D3D12 | 1.616.1 | yes (Windows' runtime) |
| Resident Evil Requiem | D3D12 | 1.616.0 | yes (Windows' runtime) |
| Ready or Not | D3D12 | 1.610.4 | yes (Windows' runtime) |
| FINAL FANTASY IX | D3D11 or D3D12 | none | yes, when it runs D3D12 |
| Castlevania: Belmont's Curse, FINAL FANTASY X/X-2 HD | D3D11 | none | not applicable (D3D12 only) |
| FINAL FANTASY VII (2013) | not detected | none | not applicable |

Two entries in the list have no exe on disk and were skipped.

Assumed, not checked: each game asks for the SDK version of the runtime it bundles. Their exes weren't read. The "yes" rows also assume that no mod wraps the device and hides the interface; only Onimusha and CONTROL were run in game, and neither is a "yes" row.

**The meaning problem stays.** Where verdicts do arrive, the self-test's graphics pipeline still read "missed" when, going by its time, NVIDIA's own disk cache served it, as the spec allows. Having verdicts in more games doesn't make "missed" mean "compiled".

## Open / not found
- Which Windows builds, or which updates, put the interface in Windows' own runtime.
- Whether a future NVIDIA driver will report its own disk cache hits (the spec's "future revisions").
- The 1.619.0 release date: 2026-02-24 on NuGet, 2026-02-26 on the downloads page. The gap is not reconciled.
