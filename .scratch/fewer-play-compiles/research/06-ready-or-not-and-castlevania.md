# 06: Ready or Not's ReShade rename, and Castlevania's empty DirectX 11 plan

Paths below are under `src\SCSKiller.Core` unless noted. App data was read field by field.

## Answer

**1. Ready or Not.** The rule is Kindling's, not RenoDX's. Kindling compiles a RenoDX game by copying ReShade next to its compile process as `dxgi.dll`. That copy only matches the game's pipelines if the game loads the same ReShade under a name Windows loads by itself. Ready or Not's ReShade is `Reshade64.asi`, so Kindling can't tell whether an ASI loader loads it. The "rename to dxgi.dll" text is the catch-all line for that case. The `ue-extended` add-on is on the layout-injecting list, so it adds a constant to every root signature. A compile without the layer would match nothing if the game loads RenoDX, and a compile with it would match nothing if the game doesn't. The code blocks rather than guess.

The 10/10 compile ran with no layer (`WarmedLayer = null`). It compiled 239,953 pipelines as the game's stock set. Whether the game ever used them depends on whether RenoDX loads. Unknown.

The code can lift the block, in two ways. Kindling could learn that the `.asi` loads (the loader is not identified). Or the user renames to `dxgi.dll`. The block is not a fact about how RenoDX loads. It comes from Kindling being unable to see how the game loads ReShade.

**2. Castlevania.** The plan holds only DirectX 11 shaders: 7,139 D3D11 shaders, 0 recorded, 0 generated, 0 middleware. The compile created all 7,139 (`done in 5s, 7,139 of 7,139 created, 0 failed`). On NVIDIA (`nvidia-1`) a DirectX 11 game gets no pipelines and no stage-set count. Each shader is created and drawn once to fill the driver's per-shader cache. So "coverage" has no stage-set percentage here. The plan is every DirectX 11 shader the planner found in the game's files, and the ring is the share of those left in the cache after the compile.

## Evidence

Ready or Not (`steam:1144200`):
- games.json: Status `Unsupported`, StatusReason `Rename ReShade to dxgi.dll next to the exe to compile through RenoDX`, ShaderModBlocks true, ShaderModLayer false, Plan Recorded 4822 / Generated 235131, WarmedAt 2026-10-10, WarmedDriverVersion 617.42.
- state.json: `WarmedLayer = null`, FirstLaunch null, LastWarmFailed 4.
- warm-rejects.log: `warm: compiling 239953 recorded + 0 generated PSOs + 0 D3D11 shaders` (recorded and generated tuples both count as "recorded" in the warm).
- Exe folder (names only): `dxgi.dll` (786,944 B), `Reshade64.asi` (5,592,064 B), `winmm.dll`, `ReShade.ini`, `renodx-ue-extended.addon64` (modified 11/11), `zzz_renodx-dlss.addon64`. No ReShade.log.
- `Games\ReShade.cs:281`: `files?.FirstOrDefault(f => (Ext(f, ".dll") || Ext(f, ".asi")) && IsReShade(f))`, so an `.asi` counts as ReShade.
- `Games\ReShade.cs:61,69-71`: `Loaded = ["dxgi.dll","d3d12.dll",...]`. A DLL named in `Loaded` gives `None`. Otherwise, with no OptiScaler there, the result is `LayerBlock.UnloadedName`, which the enum comment at line 31 describes as "an .asi, ReShade64.dll or a renamed file another loader may or may not pick up".
- `App\ScsKiller.cs:6976`: the `_ =>` arm of `ShaderModReason` is the rename text. Every other cause has its own text (lines 6968-6975). The state shows that text, and the SpecialK, OptiScaler, ProxyLibrary and NotBesideExe texts are absent. That leaves `UnloadedName` (deduced).
- `Games\ReShade.cs:80`: `Blocks => !Copyable && ShaderMod is { Kind: AddonKind.LayoutInjecting }`. Comment at lines 78-79: "a compile without it matches nothing if the game loads it, and one through it nothing if the game doesn't."
- `Games\shader-mods.json`: `ue-extended` is in the `layout_injecting` list. The file's `about` says it "adds a constant to every root signature the game creates."
- `Games\ReShade.cs:587`: `File.Copy(r.Loader ?? r.Dll, Path.Combine(dest, "dxgi.dll"))`. The comment (578-579) says the warm's exe loads that name "whatever the game's is".
- `App\ScsKiller.cs:1845`: `_ when reshade is { Blocks: true } => (GameStatus.Unsupported, ShaderModReason(reshade))`. Line 1733-1735 also removes the recorder. Lines 11623 and 12195 refuse a compile with `not ready:`. Line 7120 sets the recorder skip to "an HDR mod changes every pipeline" (matches `RecorderSkip` in games.json).
- `App\ScsKiller.cs:2562`: the page still shows coverage for an Unsupported game while `WarmedAt != null`. That is why the old plan and compile still show.

Castlevania (`steam:4231820`):
- games.json: Status `Warmed`, ApiDetected `D3D11`, Plan `D3D11Shaders` 7139 and every other count 0, Records11 true, ShaderCount 7139. Engine is Unity 2022.3.62f2, GraphicsApi `D3D11`.
- state.json: PlanApi `"11"`, LastWarmTried 7139, WarmedFiles two `.nvph` files, CreatingCompiles 2, WarmedD3DSCache true.
- warm-last.log: `warm: D3D11 items only: no D3D12 device`, `warm11: 7139 D3D11 items on 4 threads in 5.5 s`. Stage counts: PS ok x6067, VS ok x979, CS ok x92, GS ok x1. Final line: `done ok=7139 fail=0 skipped=0`.
- app.log 2026-11-11 03:05:10Z and 2026-11-13 01:56:37Z: `done in 7s, 7,139 of 7,139 created, 0 failed` and `done in 5s, ...`. Also `7,139 shaders read from the game's files: the recorder records them by hash only`.
- `Planning\Planner.cs:103-122`: the vendor's D3D11 cache is per shader and keyed on the exe name. NVIDIA gets every stage and a staged warm "creates and draws/dispatches each shader once".
- `App\ScsKiller.cs:2538-2541`: `Coverage` is null for "a DirectX 11-only plan". `ShownPercent` (2551-2557) uses 1/1 when StageSets is 0, then multiplies by the share of items the warm left in the cache.
- `App\ScsKiller.cs:2626`: `PageShaders` shows `D3D11Shaders` for a D3D11-only plan.
- `App\ScsKiller.cs:2471-2474`: `PlanItems` adds `D3D11Shaders` to Recorded and Generated.
- `App\ScsKiller.cs:7523-7524`: the recorder goes in as `d3d11.dll` with frames only (no recording) for NVIDIA DirectX 11 games.
- `App\BeforeAfter.cs:33`: `Dx11Label = "DirectX 11: SCSKiller can't tell shader compilation stutters from other stutters"`.

## Open

- Whether `Reshade64.asi` loads at all in Ready or Not, and what loads it. The game-folder `dxgi.dll` and `winmm.dll` may be loaders. Neither was examined, as game binaries are out of bounds. The user's own ReShade.log or the game's launch would settle it. A ReShade.log is absent now.
- Whether RenoDX loaded during the 10/10 compile. `ue-extended` has a newer write time (11/11) and the earlier add-on set is unknown, so the old plan's match to the game is unproven.
- Whether the DirectX 11 compile removes play compiles. There is no measured first launch (FirstLaunch null, LastPlay null), and the app labels DirectX 11 stutter attribution unknowable.
- The two `.nvph` files total ~45 MB after a `LastCacheGrowthBytes` of 256 MiB. How many of the 7,139 shaders the driver actually kept is not shown.

## New questions

- Could Kindling read an ASI loader's rule (which `.asi` names load) from the loader's own ini or file names, instead of treating every `.asi` as unknown?
- If the user renames `Reshade64.asi` to `dxgi.dll` while the game-folder `dxgi.dll` is another loader, does that break the existing loader? (The rename text doesn't say.)
- Do plan items for a DirectX 11-only game need a measured "first launch" check, since coverage of 100% there means only "created", not "used"?
- Ready or Not's old 10/10 cache is unmatched or matched depending on RenoDX loading. Should the page say the old compile may be unused rather than showing its coverage?
