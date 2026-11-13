# Whether Resident Evil Requiem can plan without a recording

Type: research
Status: open
Blocked by:

## Question

Resident Evil Requiem (RE Engine, fork `re9`) has a working reader but no root-signature rule, so it needs a recording; the rules cover `re9demo` among others. From the source and the rules file: could the `re9demo` rule apply to `re9` (by family or version), what check shows a rule is safe for a game (the recording check that counts root signatures rebuilt byte for byte, around `src/SCSKiller.Core/Planning/PlanBuilder.cs:469`), and can that check run without a recording of Requiem? If it can't, say what one short recording would settle.
