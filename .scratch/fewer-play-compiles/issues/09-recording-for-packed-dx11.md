# Whether a recording helps a packed DirectX 11 game

Type: research
Status: open
Blocked by:

## Question

For a game whose shaders Kindling can't read and whose API is DirectX 11 (FINAL FANTASY X/X-2 HD: "only 79 raw graphics shaders: the rest are compressed or packed"), would turning on Record while I play and playing make it compilable, given that planning from a recording alone is limited to DirectX 12 (`RecordedOnly`, `src/SCSKiller.Core/Carved/CarvedReader.cs:72-73`)? From the source: what the DirectX 11 path does with a recording, what stays Unsupported, and what change, if any, would let a recording alone carry such a game.
