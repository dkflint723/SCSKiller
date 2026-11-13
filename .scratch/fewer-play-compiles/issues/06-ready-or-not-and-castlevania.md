# Ready or Not's ReShade rename, and Castlevania's empty DirectX 11 plan

Type: research
Status: resolved
Blocked by:

## Question

Two oddities from the library survey, both from the source and the app's own records (read field by field):

1. Ready or Not is Unsupported with "Rename ReShade to dxgi.dll next to the exe to compile through RenoDX", yet it has a plan (4,822 recorded + 235,131 generated) and a compile from 10/10 for driver 617.42. Why does the app require the rename, what happens to a compile without it, and is the requirement something Kindling could lift or is it a fact of how RenoDX loads?
2. Castlevania: Belmont's Curse (Unity, DirectX 11) is Warmed with a plan of 0 recorded, 0 generated, 0 middleware. What did its compile actually compile (DirectX 11 shaders are counted separately), and what does coverage mean for a DirectX 11 game here?

## Answer

1. **Ready or Not**: the block is Kindling's own rule, not a RenoDX fact. Kindling compiles a RenoDX game through a copy of ReShade; that only matches if the game loads ReShade under a name Windows loads by itself. Here ReShade is `Reshade64.asi`, so Kindling can't tell whether an ASI loader loads it, and shows the "rename to dxgi.dll" catch-all. The 10/10 compile ran without the layer, so whether the game ever used it depends on RenoDX loading, which is unknown.
2. **Castlevania**: the plan is all 7,139 DirectX 11 shaders the planner found, and the compile created every one (done in 5 s, 0 failed). On NVIDIA a DirectX 11 game gets no pipelines and no stage-set count: each shader is created and drawn once. So "coverage" means created, not shown to be used; only a first launch shows use.

Findings: [research/06-ready-or-not-and-castlevania.md](../research/06-ready-or-not-and-castlevania.md)
