# 10: Whether Resident Evil Requiem can plan without a recording

## Answer

- **The `re9demo` rule can't reach `re9` as written.** A fork is an exact string, and RE Engine versions ("PAK 4.2") never match a version range. A family-only RE rule (no fork) would match `re9`, but it would also catch every other RE game that has no rule of its own. That includes Onimusha, which is now checked against Unreal's FF7 rule. No such rule exists.
- **The safety check is the byte-for-byte rebuild in `PlanBuilder`.** For every recorded pipeline, it compares the rule's rebuilt root signature with the recorded root-signature blob. The rule is trusted only if at least 99% match.
- **That check can't run without a Requiem recording.** Its inputs are the recording's 'B' blobs. With none, `verified` falls back to the rule's hand-set `verified` flag. On this NVIDIA PC, any `re9` rule would make Requiem Ready without a recording, labeled "Untested" (or "NoRecording" if flagged `verified`). Either way it's untested.
- **One short recording settles it**, planned under a build whose embedded rules add a `re9` copy of `re9demo` (steps in Open).

## Evidence

**Matching** (`src\SCSKiller.Core\Planning\RulesFile.cs`):
- L267: `if (m.Family != e.Family || m.Fork != null && m.Fork != e.Fork || ...) return false;`. The fork must equal the exe-derived fork exactly. A rule with no fork matches the whole family.
- L263: `.OrderBy(r => r.Match.Fork == null).ThenBy(r => r.Match.Games == null)`. A rule naming a fork wins over a family-wide one.
- L268-269: `if (m.From == null) return true; if (!Version.TryParse(e.Version, out var v)) return false;`. I ran a check in PowerShell 7.6 (.NET `System.Version`): `TryParse('PAK 4.2')` returns False, and the positive control `TryParse('4.2')` returns True. So a version range can never match an RE game. The five RE rules have no range anyway: my script found no `from` or `games` on any of them.
- L133: a `games` (store id) match is also allowed if `requires` lists `rs.desc.v2` (inferred from the validator, untested).

**Fork and version source** (`src\SCSKiller.Core\ReEngine\ReEngineReader.cs`):
- L102-103: `Fork(Game game) => string.Concat(Path.GetFileNameWithoutExtension(game.ExePath).Where(...))`. The fork is the exe's name.
- L111: `var version = paks.Base is { } b ? $"PAK {b.Major}.{b.Minor}"`. games.json: Requiem Version "PAK 4.2", Fork "re9", Status NeedsRecording, RecordingBytes 0; Onimusha also "PAK 4.2" ("OnimushaWotS"). The version can't tell RE games apart.

**RE rules in effect**: the embedded `src\SCSKiller.Core\Planning\plan-rules.json` L425-534 (forks PRAGMATA, re8, re9demo, DD2CCS, re4demo). `%LOCALAPPDATA%\SCSKiller\plan-rules.json` is a signed envelope with one rule, `ue-wukong`; `WithServer` (L236-238) keeps the embedded rest. A script comparing `rootSignature` blocks: `re-dd2ccs` is identical to `re-re9demo` (but `verified` false); PRAGMATA and re4demo share its samplers, not its `re`. Parameters repeat across RE titles.

**The check** (`src\SCSKiller.Core\Planning\PlanBuilder.cs`):
- L295: `foreach (var r in recBlobs.Read(recording.DbPath)) // every record but 'B', which recBlobs keeps`. The root-signature blobs come only from the recording.
- L352-363: `builtN++;` per recorded PSO with a blob; `...SequenceEqual(rsBlob) ... builtOk++;`.
- L468-469: `var fromRecording = builtN > 0; verified = fromRecording ? builtOk >= 0.99 * builtN : RootSig.Verified(rules.RuleFor(engine), engine);`
- L123: `rule = this.rules.RuleFor(engine) ?? RulesFile.Embedded.Rules.Single(r => r.Id == "ue-ff7");`. Without a `re9` rule, a Requiem recording is checked against FF7's rule, so the candidate must match `re9` at plan time.
- L1819 stores `RsRule`, `BuiltOk`, `BuiltN`; L506 logs `root sigs rebuilt from shader counts: {builtOk}/{builtN} exact`.

**Without a recording** (`src\SCSKiller.Core\Planning\RootSig.cs:27`): `Verified(...) => r != null && (r.Verified || ConfirmedEngines.Current.Contains(e))`. `ConfirmedEngines.cs:29-30` accepts only a numeric "x.y" version and `GAME_` forks. So "PAK 4.2" / "re9" can't be confirmed there. That leaves the rule's own flag, which nothing checks. `Planner.cs:233` (`RootSig.Verified(engine)` gives Ready, NoRecording) and L239 (`caps.StateIndependentCache && RootSig.RuleFor(engine) != null` gives Ready, Untested). `NvidiaBackend.cs:80` sets `StateIndependentCache: true`.

**Where the RE rules came from**: source comments cite recordings, not specs: `RootSig.cs:126` ("RE Village's recording: 18708 of 18710 PSOs rebuilt byte for byte"), `Planner.cs:795-796` ("RE Requiem demo: a shared recording of 15,758 pipelines").

**Changing the rules**: only the embedded file or a signed server copy (`RulesFile.cs:9-13`, `ScsKiller.cs:180, 1302`), so a candidate rule means a Kindling build with an edited embedded `plan-rules.json`.

## Open

- **Whether `re9demo`'s parameters fit `re9`.** That's unknown until a recording's `BuiltOk/BuiltN` is measured. The settling run:
  1. Turn on Record and play Requiem briefly on this PC, through the title screen and into gameplay.
  2. Plan it under a build that adds `{"id":"re-re9","match":{"family":"RE Engine","fork":"re9"}, ...re9demo's rootSignature, verified false}`.
  3. Read `Plan.BuiltOk`/`BuiltN` and `RsRule` = `re-re9`. At least 99% means the rule is safe to ship with `verified: true`.
- **How long "short" is.** My inference: it needs both compute and graphics pipelines, including pixel shaders that bind UAVs, so that every parameter is exercised (`BuildRe`, `RootSig.cs:128-163`). Nothing in the source sets a minimum count.
- **The other-vendor path.** This PC tests only NVIDIA's `cbvBase 4`; `otherCbvBase` stays unchecked (out of scope).
- **What a wrong unverified rule costs** at compile time (wasted compiles or worse): not traced; the warm path for `Untested` plans would settle it.

## New questions

- Should Kindling ship a `re9` rule marked `verified: false` (Ready, Untested) before any recording, given that Untested plans compile without being checked?
- Would a family-wide RE Engine rule help or hurt Onimusha? Its plan rebuilt 0 of 12,433 root signatures against FF7's rule. Rechecking its recording against `re9demo`'s parameters needs only a re-plan.
- Can a candidate rule be checked against an existing recording offline, without embedding it?
