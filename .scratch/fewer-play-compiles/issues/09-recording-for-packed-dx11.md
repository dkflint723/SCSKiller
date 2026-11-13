# Whether a recording helps a packed DirectX 11 game

Type: research
Status: resolved
Blocked by:

## Question

For a game whose shaders Kindling can't read and whose API is DirectX 11 (FINAL FANTASY X/X-2 HD: "only 79 raw graphics shaders: the rest are compressed or packed"), would turning on Record while I play and playing make it compilable, given that planning from a recording alone is limited to DirectX 12 (`RecordedOnly`, `src/SCSKiller.Core/Carved/CarvedReader.cs:72-73`)? From the source: what the DirectX 11 path does with a recording, what stays Unsupported, and what change, if any, would let a recording alone carry such a game.

## Answer

No: a recording can't carry FINAL FANTASY X/X-2 HD today, and none would even be made. The planner returns Unsupported for a game whose shaders it can't read before it looks at any recording; only a DirectX 12 game gets the recording-only route (`src/SCSKiller.Core/Planning/Planner.cs:206-210`). The recorder is also skipped for Unsupported games (`src/SCSKiller.Core/App/ScsKiller.cs:7125`). And on NVIDIA the DirectX 11 recorder only times frames: it records no shaders.

A recording-only route for DirectX 11 would take three changes, all inferred from the code and none prototyped: the recorder capturing DirectX 11 shader creation, the planner building a DirectX 11 shader list from recorded bytes, and opening the Unsupported and DirectX 11 recorder gates.

Findings: [research/09-recording-for-packed-dx11.md](../research/09-recording-for-packed-dx11.md)
