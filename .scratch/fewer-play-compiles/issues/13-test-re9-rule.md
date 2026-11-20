# Test a candidate Requiem rule against a short recording

Type: prototype
Status: resolved
Blocked by: 14

## Question

Does a copy of the `re9demo` root-signature rule, matched to the `re9` fork, rebuild Resident Evil Requiem's recorded root signatures byte for byte (99% or more, the planner's own bar)? HITL: you record Requiem for a few minutes with Record while I play on. The agent then plans it on a throwaway Kindling build whose built-in rules add the candidate, and reads the rebuilt count. Both the recording and the plan must come from a current build, not the 10/08 build started at sign-in, so that Requiem's engine carries its `re9` fork (see [Whether Resident Evil Requiem's engine carries its fork at plan time](14-requiem-fork-at-plan-time.md)). If it passes, a `re9` rule is a spec candidate that lets Requiem compile without a recording; if not, Requiem stays recording-only.

## Answer

Skipped by the user's decision on 2026-11-20, with no test run. When checked that day at 14:52, the current build (`acfe446`) had re-detected Requiem, and its scan-cache entry carried fork `re9`, so a rule matched on `re9` would apply. But Requiem had no recording (0 bytes, no `recording.db`; Steam last played it on 08/25), and the rule's safety check needs one.

So the test settled neither branch: no `re9` rule is shown to be safe, and Requiem stays recording-only for now (it compiles after a few minutes of play with Record while I play on). The ranking has no tested `re9` rule to weigh; a later recording could still run this test.
