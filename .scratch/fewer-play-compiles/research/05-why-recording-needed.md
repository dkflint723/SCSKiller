# 05: Why three games need a recording

## Answer

Three different gaps, one per game. None is a missing key or a planner bug.

- **Resident Evil Requiem (RE Engine)**: the reader works (138,571 shaders read, `Encrypted` false). It lacks a **planner rule**: `plan-rules.json` has RE Engine root-signature rules only for the forks PRAGMATA, re8, re9demo, DD2CCS and re4demo. Requiem's fork is `re9`, so no rule matches and, with no recording, the planner returns "Record". Onimusha (fork `OnimushaWotS`) has no rule either. Its 140,112-pipeline plan exists because it has a recording (104,676,694 B). So the two RE Engine games are not different in kind; Onimusha was recorded and Requiem was not.
- **PEAK (Unity)**: the reader works (7,350 shaders read). The gap is by design: Unity ships no root signatures, and the plan-rules file has no Unity rule or builder, so the planner can't build DirectX 12 pipelines from files.
- **FINAL FANTASY IX (Carved)**: **no reader recognizes its shaders**. The generic carver finds no raw DXBC/DXIL, and no engine reader claimed the game. The planner then plans from a DirectX 12 recording's own bytes alone.

Gaps a public-spec or open-source reader could close:

- Requiem: a new rule, not a new reader. It is data (root-signature parameters), and the demo's rule is the nearest template. The parameters have so far come from recordings (inferred). A rule written without one would be a guess that nothing has confirmed.
- PEAK: not closable by a file reader. Unity builds its root signatures at run time, and the open parts of Unity (C# reference) don't define them. Inferred: only a Unity rule fitted to recordings could, and none exists to copy.
- FF9: closable only if a public parser exists for its packed shaders. Unverified; see Open.

## Evidence

**Planner decision** (`src\SCSKiller.Core\Planning\Planner.cs`):
- L206-209: `if (CarvedReader.RecordedOnly(engine)) return ... recording != null && File.Exists(recording.DbPath) ... ? new(Readiness.Ready, RecordedOnly) : new(Readiness.NeedsRecording, Record);`. This is FF9's path.
- L233 and L239-240: `if (caps.StateIndependentCache && (RootSig.Verified(engine) || ...)) return new(Readiness.Ready, ...NoRecording...)` and `if (caps.StateIndependentCache && RootSig.RuleFor(engine) != null) return new(Readiness.Ready, ...Untested...)`, then `return SteamOnly(...) ?? new(Readiness.NeedsRecording, ...Record...)`. This is Requiem's and PEAK's path.
- L235-236: with a recording that has a non-empty DB, the game is `Ready` ("planned from a recording"). This is Onimusha's path.
- L173: `Record = "turn on recording and play for about 5 minutes"`, the text all three show.

**Rule matching** (`Planning\RulesFile.cs:263-267`): `Rules.Where(r => kind(r) && Matches(r.Match, e))` and `m.Fork != null && m.Fork != e.Fork` returns no match. Forks are exact strings. `plan-rules.json` lines 427, 452, 462, 488, 513 list the RE forks above. A grep of the file and `confirmed-engines.json` for `OnimushaWotS` and `re9"` found nothing. games.json agrees: Onimusha `Plan.RsRule` = null.

**Requiem** (games.json): Engine = RE Engine, Version "PAK 4.2", Fork "re9", Encrypted false, Unsupported null, ShaderCount 138571, RecordingBytes 0, Status NeedsRecording. Reader notes (`ReEngine\ReEngineReader.cs:14-24`): "No RTS0: the engine builds its root signatures at run time (Planning.RootSig.BuildRe)". The table-key modulus is public (`ReEngineReader.cs:41`, `ReePakRs` pointing at ree-pak-rs), which is why `Encrypted` is false.

**Onimusha** (games.json): Fork "OnimushaWotS", RecordingBytes 104676694, Plan = Recorded 52,093, Generated 140,112, RootSignatures 25, RsRule null, BuiltOk 0 of BuiltN 12,433, RootSigRuleVerified false. `PlanBuilder.cs:123`: `rule = this.rules.RuleFor(engine) ?? ...Single(r => r.Id == "ue-ff7"); // no rule: FF7's is what a recording gets checked against`. app.log: `compile Onimusha: Way of the Sword: done in 6m43s, 192,388 of 192,388 created, 0 failed`. I did not trace how Generated is derived from the recording (see Open).

**PEAK** (games.json): Unity 6000.3.15f1, GraphicsApi "D3D12 (last run)", OffersVulkan true, ShaderCount 7350, Plan null. app.log 2026-11-11 03:44:32Z: `PEAK: 7,350 shaders read from the game's files: the recorder records them by hash only`. `Unity\UnityReader.cs:18`: "No root signatures ship (Unity builds them at run time): DX12 needs a recording." No `"family": "Unity"` entry exists in `plan-rules.json` (grep). `Planner.cs:218-221`: had the last run been D3D11 (`api.StartsWith("D3D11")`), the game would be `Ready` ("compiles every DirectX 11 shader").

**FF9** (games.json): Engine Family "Carved", Version "-", GraphicsApi "D3D11 or D3D12", Unsupported "no raw DXBC/DXIL shaders in its files (0.5 GB sampled): shaders are compressed or packed: needs an engine reader", RecordingBytes 0.
- `Carved\CarvedReader.cs:72-73`: `RecordedOnly(engine) => engine?.Unsupported is { } u && (u.EndsWith(Packed...) || u == GodotReason) && engine.GraphicsApi.Contains("D3D12")`.
- `CarvedReader.cs:137`: where that text is produced (`programs == 0`).
- `Carved\EngineReaders.cs:14-19`: the first reader whose result is not Unsupported wins; otherwise the first reader's Unsupported result is used. `ScsKiller.cs:224-225` lists Unreal, FromSoft, Unity and RE Engine before the carver. The final family is "Carved", so no earlier reader returned an Unsupported result or an indexable one (inferred: Unity's `Find` returned null, since it needs UnityPlayer.dll and a `*_Data` folder with `globalgamemanagers`, `UnityReader.cs:35-47`).
- app.log has no reader line for FF9, only recorder lines (stamped for FF9.exe, installed under `\x64`).

## Open

- Why FF9's files read as "packed", and whether it is an engine with a public parser. I did not examine game files (out of scope). To settle it: the app's own `Detect` notes (`CarvedReader.Detect(game, out notes)`), or public sources on FF9's engine and shader packaging.
- Whether FF9 runs DirectX 11 or 12. The recording path needs D3D12 (`RecordedOnly` requires `GraphicsApi.Contains("D3D12")`); the label "D3D11 or D3D12" is an import-based guess (`CarvedReader.cs:638-644`). If it runs DirectX 11, the recorder never loads (`Planner.Dx12Only`).
- How Onimusha's Generated 140,112 and 25 root signatures were derived with RsRule null and BuiltOk 0. This decides whether a recording-less rule for `re9` could reach a similar plan. Settle it by reading `PlanBuilder` around lines 456-475 and 1819.
- Whether `caps.StateIndependentCache` is true for this GPU. It is not read here; if true, adding an `re9` rule would turn Requiem from NeedsRecording into Ready (Untested) on L239.
- Where the five RE rules' parameters came from. The file gives none (no evidence field, unlike `confirmed-engines.json`), so I can't say if a public source exists.

## New questions

- Can the `re9demo` rule be reused for `re9` by matching on the shared family or version, and what test shows it is safe (the recording check: rebuilt-byte-for-byte share, `PlanBuilder.cs:469`)?
- How do 25 root signatures rebuild with BuiltOk 0 of 12,433 for Onimusha, and does that show the planner's RE root-signature builder is fitted to recordings instead of generating them?
- Does PEAK have a mode that makes the planner choose DirectX 11 (launch option `-force-d3d11`, `UnityReader.cs:83-85`), and does that remove its play compiles?
- What is FF9's engine and shader packaging per public sources, and does an open-source tool read it?
