# Test a candidate Requiem rule against a short recording

Type: prototype
Status: open
Blocked by: 14

## Question

Does a copy of the `re9demo` root-signature rule, matched to the `re9` fork, rebuild Resident Evil Requiem's recorded root signatures byte for byte (99% or more, the planner's own bar)? HITL: you record Requiem for a few minutes with Record while I play on. The agent then plans it on a throwaway Kindling build whose built-in rules add the candidate, and reads the rebuilt count. Both the recording and the plan must come from a current build, not the 10/08 build started at sign-in, so that Requiem's engine carries its `re9` fork (see [Whether Resident Evil Requiem's engine carries its fork at plan time](14-requiem-fork-at-plan-time.md)). If it passes, a `re9` rule is a spec candidate that lets Requiem compile without a recording; if not, Requiem stays recording-only.
