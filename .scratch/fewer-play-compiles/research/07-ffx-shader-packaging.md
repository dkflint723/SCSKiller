# 07: Public sources for FFX/X-2 HD shader packaging

## Answer

No public format specification or open-source tool for how this release packs its shaders turned up. The public tools cover the outer archive (VBF) and data/model/texture files, not shaders. One BSD-3-Clause library (vbf-fs) reads and writes VBF archives; its README does not document the format, so its source would have to be read. Nothing found says whether the shaders sit inside VBF entries, `.phyre` files, or elsewhere. So the gap stays recording-only for now. A new `IEngineReader` would need two things the public record does not give: a way to enumerate the packed files, and the shader container layout (inferred to be PhyreEngine; unconfirmed). Searches were web-search level (standard mode), not exhaustive.

## Evidence

Kindling side:
- `src\SCSKiller.Core\Carved\CarvedReader.cs:123-139` counts only raw DXBC found by scanning files: `var kind = Dxbc.Kind(c); if (kind < 0 ...) return;` then `: $"only {graphics} raw graphics shaders: the rest are {Packed}"`. Packed text: `CarvedReader.cs:67`, `Packed = "compressed or packed: needs an engine reader"`. `MinGraphics = 256` (line 92).
- The reader has no unpacking step: it scans bytes in `Walk(game.InstallDir, ...)` (line 121). Anything compressed is invisible to it.
- `CarvedReader.cs:72-73`: `RecordedOnly` requires `engine.GraphicsApi.Contains("D3D12")`. This game is D3D11, so that helper would not mark it recorded-only. Inferred: that is a separate wiring question (see New questions).
- `EngineReaders.cs:11,43-51`: a new engine reader would be one more `(Family, IEngineReader)` entry, implementing `Detect`, `Index`, `ReadShaders` (sha1 set to bytes sink). It would have to produce DXBC blobs, since `Dxbc` is the only parser.
- Live data (read field by field): `games.json` entry for steam:359870, `Engine.Family="Carved"`, `Version="DXBC"`, `GraphicsApi="D3D11"`, `Unsupported="only 79 raw graphics shaders: the rest are compressed or packed: needs an engine reader"`. Exe: `FFX-2.exe`. The 79 DXBC blobs found means the shaders are DXBC (inferred: the rest are likely DXBC too, wrapped or compressed). `app.log` has no FFX line (only a Resonance compile matched); this is not a tool-ready log.

Public sources (each fetched or surfaced by search, none downloaded):
- FFXDataParser, https://github.com/Karifean/FFXDataParser, MIT. Java parser of extracted game data (items, monsters, events, ATEL scripts). Page does not mention shaders. Its setup says to use vbfextract on `FFX_Data.vbf`, so it confirms VBF is the outer archive, not its internals.
- vbf-fs, https://github.com/michivi/vbf-fs, BSD-3-Clause (per fetch of repo page). Library plus CLI: dump, extract, tree, pack, unpack; "repacking includes compression". README does not document header, compression algorithm or block size, and does not mention shaders. This is the only readable-source VBF implementation found; its source (not read) is the likely place the header and compression are encoded. Not verified for this release's version of VBF.
- Nexus Mods tools (glTF extractor/repacker for `.phyre` models and textures; External File Loader by ffgriever; Spira Modifier): https://www.nexusmods.com/finalfantasyxx2hdremaster/mods/315 returned HTTP 403 to my fetch, so I know it only from search-result summaries: models and textures only, no shaders, license unknown. The `.phyre` extension suggests PhyreEngine (inferred; a Wikipedia mirror result lists the HD Remaster among PhyreEngine titles, not independently confirmed).
- Special K / UnX, https://wiki.special-k.info/SpecialK/Custom/UnX: runtime hook, not a format spec; its wiki was not read.
- Searched for a PhyreEngine PC shader container: no hit. Only a Lua gist for PS3-era `PHYR` serialized files (platform check is GCM) turned up, and the `physis` crate's `shcd.rs` (FFXIV, a different game). Neither is evidence for this release.

## Open

- Where the shaders live: VBF entry, `.phyre` file, or exe resource. Would settle it: a file listing from a VBF tool such as vbf-fs (tree listing, by name only), which is a decision about handling game data, per the hard rules not done here.
- VBF header and compression: read vbf-fs source (BSD-3-Clause, reusable with notice) and compare with the behavior of this release. Not done; I did not open it.
- Whether the Phyre shader blobs are plain DXBC after VBF decompression. Settle by the same listing plus a DXBC magic search, i.e. what Kindling's carver already does, once files are extracted.
- Licenses of the Nexus tools are unknown (403).

## New questions

- Does `RecordedOnly` (D3D12 only) need to cover D3D11 carved games, or is a D3D11 "Unsupported" game already recording-capable by another path?
- Can the carver be fed pre-extracted files (a user-run vbf-fs dump) instead of writing a VBF reader into Kindling?
- Is adding a dependency on vbf-fs (BSD-3-Clause) acceptable to this fork, versus a clean-room VBF reader?
- Is one game worth an engine reader at all, given 79 raw shaders found? How many PSO compiles could it save?
