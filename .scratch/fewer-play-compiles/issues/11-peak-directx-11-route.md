# Whether PEAK should run on DirectX 11

Type: grilling
Status: open
Blocked by:

## Question

PEAK (Unity) needs a recording on DirectX 12 but could be planned from its files on DirectX 11 (Unity's `-force-d3d11` launch option, read by `src/SCSKiller.Core/Unity/UnityReader.cs:83-85`). Is running PEAK on DirectX 11 an acceptable route for you, given what it might change in the game's look or performance, or should it stay on DirectX 12 and be recorded?
