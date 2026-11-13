# Public sources for FINAL FANTASY X/X-2 HD's shader packaging

Type: research
Status: resolved
Blocked by:

## Question

The app reports FINAL FANTASY X/X-2 HD as Unsupported: "only 79 raw graphics shaders: the rest are compressed or packed: needs an engine reader". Without examining the game's files, find whether a public format specification or an open-source tool (with readable source and a license that allows reuse) documents how this release packs its shaders, and what Kindling's existing Carved reader would need from it. If nothing public exists, say so; the gap then stays recording-only.

## Answer

Nothing public documents how this release packs its shaders. Public tools cover its outer VBF archive (vbf-fs, BSD-3-Clause; source not read) and its data, model and texture files, not shaders. So no reader can be built from public sources today. Searches were standard web searches, not exhaustive, and one Nexus Mods page couldn't be read (403).

A caveat surfaced: Kindling plans a game from its recording alone only when the game is DirectX 12 (`RecordedOnly`, `src/SCSKiller.Core/Carved/CarvedReader.cs:72-73`), and this game is DirectX 11. Recording may therefore not make it plannable either. That question is its own ticket.

Findings: [research/07-ffx-shader-packaging.md](../research/07-ffx-shader-packaging.md)
