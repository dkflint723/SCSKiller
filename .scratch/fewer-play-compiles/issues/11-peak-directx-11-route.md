# Whether PEAK should run on DirectX 11

Type: grilling
Status: resolved
Blocked by:

## Question

PEAK (Unity) needs a recording on DirectX 12 but could be planned from its files on DirectX 11 (Unity's `-force-d3d11` launch option, read by `src/SCSKiller.Core/Unity/UnityReader.cs:83-85`). Is running PEAK on DirectX 11 an acceptable route for you, given what it might change in the game's look or performance, or should it stay on DirectX 12 and be recorded?

## Answer

Facts checked first: PEAK's build offers DirectX 12, DirectX 11 and Vulkan (its build-settings list read by Kindling's own Unity reader: 18, 2, 21; Castlevania read as 2, DirectX 11, as a control). Kindling takes a `-force-d3d11` in the game's Steam launch options as the game's API (`src/SCSKiller.Core/Unity/UnityReader.cs:83-93`) and plans a Unity DirectX 11 game from its files, as it did for Castlevania. Whether PEAK looks or runs differently on DirectX 11 was not checked.

Decided in the grilling session on 2026-11-20:
- Whether Kindling should suggest DirectX 11 for Unity DirectX 12 games that offer it, to skip recording: **no**. The build spec gets no such item.
- PEAK's own route: the user stated **no preference**, both when asked to choose and when asked to confirm "keep the current route", so no route was chosen. This effort changes nothing for PEAK: its status still asks for a recording, and switching it to DirectX 11 remains the player's own choice.

Probe used for the API list: the scratchpad's `peak-apis` project (not kept in the repo).
