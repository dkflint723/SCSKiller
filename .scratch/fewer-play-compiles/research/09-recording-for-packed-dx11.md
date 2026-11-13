# 09: Does a recording help a packed DirectX 11 game?

## Answer

No. For FINAL FANTASY X/X-2 HD on this PC (NVIDIA), turning on Record and playing would change nothing, for three independent reasons, each sufficient:

1. The recorder is never installed. A game whose engine is Unsupported is skipped by the recorder, and the DirectX 11 recorder modes are gated on "Unsupported: null".
2. Even if installed, the NVIDIA DirectX 11 recorder records nothing (frame times only).
3. Even where the DirectX 11 recorder records (AMD), it stores only vertex-shader bytes tied to input layouts. It never stores pixel, compute, hull, domain or geometry shader bytes. So a recording cannot carry the game's DirectX 11 shaders.

The game stays Unsupported, with the engine's own reason text, "only 79 raw graphics shaders: the rest are compressed or packed: needs an engine reader" (the 79 comes from the ticket; the string is built in `CarvedReader.cs:139`). `RecordedOnly` is DirectX 12 only. A DirectX 11 game never reaches that branch.

A change that would let a recording alone carry it (not built; the pieces are inferred from the code):
- Recorder: hook the DirectX 11 shader-creation calls (`CreatePixelShader` and the other stages) and store the DXBC bytes as 'B' blobs. Today only `CreateInputLayout` is hooked. On NVIDIA, load it in recording mode, not `frames_only`.
- Planner: let `RecordedOnly` (or a sibling) cover DirectX 11. Build the DirectX 11 shader list from `recBlobs`, not only from the game-file index.
- Gates: let the recorder go into an Unsupported DirectX 11 game (`RecorderSkip`, `Records11`).

## Evidence

- `RecordedOnly` is DirectX 12 only: `CarvedReader.cs:72-73`: `engine?.Unsupported is { } u && (u.EndsWith(Packed, ...) || u == GodotReason) && engine.GraphicsApi.Contains("D3D12");`
- FFX's reason string: `CarvedReader.cs:139`: `: $"only {graphics} raw graphics shaders: the rest are {Packed}";`
- Check ignores the recording for this game. `Planner.cs:206` tests `RecordedOnly` (false for DirectX 11), then `Planner.cs:210`: `if (engine.Unsupported != null) return new(Readiness.Unsupported, Dx9For(engine.Unsupported, caps));`. This runs before the DirectX 11 branch at `Planner.cs:214-221`, so the DirectX 11 cache path is never reached for a packed game.
- Status: `ScsKiller.cs:1846`: `Readiness.Unsupported => (GameStatus.Unsupported, check.Reason),`. Label: `Format.cs:216`: `... : "Engine not supported yet"`.
- A kept recording does nothing: `ScsKiller.cs:2400`: `{ Unsupported: not null } e when !CarvedReader.RecordedOnly(e) => "This game isn't supported yet, so its recording is kept for later and nothing compiles from it now."`
- The recorder stays out: `ScsKiller.cs:7125`: `s.Status == GameStatus.Unsupported && s.StatusReason != CantReachReason && !Records9(s.Engine) ? SkipUnsupported`. The DirectX 11 gates require a supported engine: `ScsKiller.cs:7514`: `Records11 ... engine is { Unsupported: null } && Records11Api(...)`, and `ScsKiller.cs:7524` (`Frames11`) has `engine is { Unsupported: null }`.
- NVIDIA records nothing for DirectX 11: `ScsKiller.cs:7520-7522`: `Frames11 ... frames_only=1 (frame times, nothing recorded), on NVIDIA for regular play too`. `proxy.cpp:13`: `frames_only=1 (ini only, as d3d11.dll): frame times and the csv's session marker only: no db, no keys, no hook.` `Planner.cs:116-119`: NVIDIA's DirectX 11 stages include Vertex (`D3D11CoversVs` true), so no recording is wanted.
- What the DirectX 11 recorder records: `proxy.cpp:6744-6749`: "each input layout the game creates, with the vertex shader it's created against, as a 'D' record". The only DirectX 11 device hook is `hk11_il` (`proxy.cpp:6761`). A search of `proxy\` for `CreatePixelShader|CreateComputeShader|CreateVertexShader` finds hooks only in `d3d9rec.cpp` (DirectX 9), plus benchmark calls in `layout11.cpp`.
- 'D' records are used only on AMD, to give vertex shaders their layouts: `PlanBuilder.cs:522`: `if (!stages11.Contains(Stage.Vertex) && draws11.Count > 0)`. The shader list comes from the game's index: `PlanBuilder.cs:518`: `indexMaps.Where(...).Select(m => m.Shaders.Where(h => bc.TryGetValue(h, out var s) ...` (`bc` is the index's bytecode map). A packed game's index is empty (`CarvedReader.cs:259`: `if (RecordedOnly(engine)) return new ShaderIndex(ShaderIndex.EmptyContentHash, ...)`, same shape for Unsupported).
- The DirectX 11 plan holds hashes only: `PlanBuilder.cs:1761`: `D3D11 shaders (proxy db records, no shader bytes)`; items are `D3D11Item(bc[h].Stage, h)` (`PlanBuilder.cs:1784`).
- Live data (read field by field): `games\steam_359870\state.json`: `GameName` = "FINAL FANTASY X/X-2 HD Remaster", `Plan` null, `RecordingImportedAt` empty, `RecordedLong` False. The folder holds only `state.json` and its lock; there is no recording db. (Reading `games.json` and `app.log` for this game gave no output.)

## Open

- The exact status line currently shown for FFX is inferred from `Check`/`Format.cs` (reason string plus the "Engine not supported yet" label). I did not read the stored `Status` or `StatusReason` fields; a second PowerShell read of `state.json` was blocked, and the first read did not include them. Reading those two fields would settle it.
- I did not check whether the recorder is skipped for Unsupported games through any other path (for example the offline/risk session path in `ScsKiller.Offline.cs`). Gate 3 above holds regardless of the recorder gates.
- Whether hooking `CreatePixelShader` etc. in the DirectX 11 recorder is technically safe (the comment at `proxy.cpp:6746-6747` says only the device is hooked) and whether pixel shaders recorded this way would compile with the right state is unknown. A prototype would settle it.
- Whether FFX's DirectX 11 shaders are even passed to `CreatePixelShader` as plain DXBC (and not rebuilt in some other form) can't be answered from the source.

## New questions

- Is a DirectX 11 shader-bytes recorder (pixel, compute and the other stages as 'B' blobs, with a recording-only plan for packed DirectX 11 games) worth building for the games it would unlock? How many library games are packed DirectX 11?
- Does a DirectX 11 compile from recorded bytes alone fill the NVIDIA cache entries the game reads, given the cache is keyed per shader and not per pipeline (`Planner.cs:103-106`, "measured")?
- Is the "recording is kept for later" note (`ScsKiller.cs:2400`) misleading for packed DirectX 11 games, since the recorder never goes in?
