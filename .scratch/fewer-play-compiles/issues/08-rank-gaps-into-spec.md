# Rank the gaps into the build spec

Type: grilling
Status: resolved
Blocked by: 01, 02, 03, 04, 05, 06, 07, 09, 10, 11, 12, 13, 14

## Question

With the baseline measured and each gap explained, which Kindling changes go into the build spec, in what order, and with what acceptance test each? Every item names the gap it closes (from the resolved tickets), the measurement that shows it closed (zero play compiles on a first launch, or the stated figure), and its cost. Gaps judged not worth building are recorded with the reason.

## Answer

Decided in the grilling session on 2026-11-21 (user confirmed). Five items go into the build spec, in this order: rebuild the most recently played games first after a driver update; count the play compiles whose exact pipeline was compiled (the session log's `known` column) in the `scskiller status` first-launch line; keep the compile's failed keys and split "not created by the last compile" into tried-and-failed and never-tried; a notice when a game still waiting on its driver-update rebuild starts; and a Choose per game button in the driver-update notification that opens the Library filtered to games that need rebuilding. Each has an automated check, in a new tracked `tests/Kindling.Checks` project, and a real check at the next driver update or first launch.

Left out, with reasons: the DirectX 11 recording route, merging the waiting cache databases before the first launch, a Requiem `re9` rule, any change for PEAK, and the ASI loader for Ready or Not. Startup compiles moved to Out of scope.

The spec doesn't reach zero play compiles on a first launch, and nothing in it is measured; only the rebuild order is meant to cut play compiles. The next step is to measure first launches with the two counting items in place.

Spec: [spec.md](../spec.md)
