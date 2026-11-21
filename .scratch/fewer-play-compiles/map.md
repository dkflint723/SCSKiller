# Map: fewer play compiles

Label: wayfinder:map

## Destination

A ranked build spec of Kindling changes that cut **play compiles** on this PC (Windows 11, RTX 5090). Each item names the gap it closes, how it is measured, and an acceptance test. The map ends when the spec is written and nothing is left to decide before building; it builds nothing.

## Notes

- Domain: Kindling (this repo), an unofficial fork of SCSKiller. Vocabulary in `GLOSSARY.md`: a **play compile** is the stutter this effort counts; **startup compiles** are tracked but don't count; a compile is judged on its **first launch**.
- Target: zero play compiles on a game's first launch after a complete compile. Ranking is by how many play compiles a gap causes and how slow they are.
- Measured on this PC only, with Record while I play on, from the app's own first-launch and last-session figures (`scskiller status "<game>"` lines `1st launch` and `last play`, or the game's `state.json` / `games.json` fields read field by field).
- Shader readers may only come from public format specs, open-source tools' source, or recording. Working a format out from game files is out of scope.
- Changes land in Kindling only.
- Skills for every session: `grilling` and `domain-modeling` for grilling and prototype tickets, `research` for research tickets; a task ticket follows its own checklist. Read `docs/agents/` and `GLOSSARY.md` first.
- Library on 2026-11-12: 14 entries. 7 compiled for driver 621.24 (recompiled by the app on 11/12, 17:54 to 18:45) and none launched since; 4 need a recording (3 games, plus the Unreal Engine editor, which is out of scope); 3 unsupported.

## Decisions so far

<!-- one line per resolved ticket: [title](issues/NN-slug.md): gist -->

- [Public sources for FINAL FANTASY X/X-2 HD's shader packaging](issues/07-ffx-shader-packaging.md): nothing public documents its shader packaging, so no reader can be built from public sources; whether a recording helps instead is ticket 09.
- [What "the compiled pipelines aren't in the game's cache yet" means](issues/03-cache-not-reached-yet.md): after the driver update, six games' compile databases wait because the game's own database names the old driver; the first launch runs without them and the fold after it should merge them (fewer hits on that launch is inferred, not measured).
- [What happens after a driver update](issues/04-driver-update-recompile.md): games rebuild one at a time in alphabetical order (70 minutes here for 7); a game launched before its turn starts on an empty cache with no warning at launch.
- [Why three games need a recording](issues/05-why-recording-needed.md): Requiem lacks a planner rule, PEAK's Unity DirectX 12 needs run-time root signatures, FF IX has no reader; no public format spec closes any of them.
- [Ready or Not's ReShade rename, and Castlevania's empty DirectX 11 plan](issues/06-ready-or-not-and-castlevania.md): the rename is Kindling's rule for an ASI-loaded ReShade it can't see; Castlevania's 7,139 DirectX 11 shaders were all created, but "covered" there means created, not shown used.
- [Whether a recording helps a packed DirectX 11 game](issues/09-recording-for-packed-dx11.md): no; FF X/X-2 stays Unsupported because recording-only planning exists for DirectX 12 alone, and a DirectX 11 version would take recorder, planner and gate changes.
- [How a play compile is classified](issues/02-classify-play-compiles.md): the session log tells a key mismatch (`known=1`, a column the app never reads) and an other-state compile apart from "not created by the last compile"; that last bucket can't be split further because the compile's failed and skipped keys are deleted with its work folder.
- [Whether Resident Evil Requiem can plan without a recording](issues/10-requiem-planner-rule.md): not safely; a rule must name the `re9` fork exactly and its safety check needs a recording; one short recording plus a candidate rule (ticket 13) settles it.
- [Baseline first launches of the seven compiled games](issues/01-baseline-first-launches.md): skipped on 2026-11-20 with no measurements; the only figures on record are two older sessions (CONTROL 0 play compiles, Onimusha 2,422).
- [Whether PEAK should run on DirectX 11](issues/11-peak-directx-11-route.md): PEAK's build does offer DirectX 11; the spec won't suggest DirectX 11 to skip recording, and no route was chosen for PEAK itself (the user had no preference), so this effort changes nothing for it.
- [What a launch during a driver-update rebuild should do](issues/12-launch-during-rebuild.md): three spec items: rebuild the most recently played games first, a notice when a game still waiting on its driver-update rebuild starts, and per-game Skip or When idle in the driver-update toast.
- [Whether Resident Evil Requiem's engine carries its fork at plan time](issues/14-requiem-fork-at-plan-time.md): no, because the 10/08 build Windows starts at sign-in writes engines without a fork; a current build restores it once it detects the game again, so the Requiem rule test must run under a current build.
- [Test a candidate Requiem rule against a short recording](issues/13-test-re9-rule.md): skipped on 2026-11-20 with no recording, so no `re9` rule is shown safe and Requiem stays recording-only for now; a later recording could still run it.
- [Rank the gaps into the build spec](issues/08-rank-gaps-into-spec.md): five items in [the build spec](spec.md), led by rebuilding the most recently played games first; none is measured to cut play compiles, and the next step is measuring first launches with the two counting items in place.

## Not yet specified

Nothing. Per-game diagnoses wait for measured first launches, the next step [the build spec](spec.md) names; the spec lists the ASI loader for Ready or Not as left out.

## Out of scope

- The Unreal Engine 5.8 editor (in the library as a game): a development tool, not a game played.
- SCSKiller's community database for Patreon supporters: upstream's paid online service.
- DirectX 9 support (FINAL FANTASY VII 2013): a whole new API path for one older game.
- Pull requests to upstream SCSKiller.
- Measuring on Linux or AMD hardware.
- Working out a game's file format from its files.
- Startup compiles (CONTROL Resonant's 11/10 launch: 184 startup compiles, 0 play compiles): they don't count as stutters here; a possible later effort of its own.
