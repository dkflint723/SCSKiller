# Whether Resident Evil Requiem can plan without a recording

Type: research
Status: resolved
Blocked by:

## Question

Resident Evil Requiem (RE Engine, fork `re9`) has a working reader but no root-signature rule, so it needs a recording; the rules cover `re9demo` among others. From the source and the rules file: could the `re9demo` rule apply to `re9` (by family or version), what check shows a rule is safe for a game (the recording check that counts root signatures rebuilt byte for byte, around `src/SCSKiller.Core/Planning/PlanBuilder.cs:469`), and can that check run without a recording of Requiem? If it can't, say what one short recording would settle.

## Answer

Not without a recording, if "safe" means checked. A rule must name the fork exactly (`src/SCSKiller.Core/Planning/RulesFile.cs:267`), so the `re9demo` rule never applies to `re9`. A version range can't help either: the RE reader reports the version as "PAK 4.2", which `Version.TryParse` rejects. A family-wide RE rule would also catch Onimusha and every other RE game without its own rule.

The safety check counts how many of a recording's root signatures the rule rebuilds byte for byte, and passes at 99% or more (`src/SCSKiller.Core/Planning/PlanBuilder.cs:466-469`). Its input is the recording, so it can't run for Requiem without one. A rule shipped with no recording would make Requiem compile with no recording at all on this PC, labeled untested.

What settles it: one short Requiem recording, then a plan made under a Kindling build whose built-in rules add a `re9` copy of the `re9demo` rule, and a read of how many root signatures it rebuilt. That is ticket 13.

Findings: [research/10-requiem-planner-rule.md](../research/10-requiem-planner-rule.md)
