# Why three games need a recording

Type: research
Status: resolved
Blocked by:

## Question

FINAL FANTASY IX (Carved), PEAK (Unity, last run DirectX 12) and Resident Evil Requiem (RE Engine) show "turn on recording and play for about 5 minutes", while Onimusha: Way of the Sword, also RE Engine, has a generated plan of 140,112 pipelines. From the source and each game's app-log lines (read only those lines): what does each game lack for a generated plan (no reader for its shader files, an encrypted or packed archive, a missing key, a planner rule), and which of those gaps a reader built from public specs or open-source tools could close?

## Answer

Three different gaps, one per game:
- **Resident Evil Requiem**: the reader works (138,571 shaders read). What's missing is a planner rule: the root-signature rules cover RE Engine forks PRAGMATA, re8, re9demo, DD2CCS and re4demo, and Requiem's fork is re9. Onimusha has no rule either; its plan exists because it has a recording.
- **PEAK** (Unity): the reader works (7,350 shaders). Unity builds its root signatures at run time and no Unity rule exists, so a DirectX 12 plan needs a recording. A DirectX 11 run could be planned from files.
- **FINAL FANTASY IX**: no reader recognizes its shaders, so it plans only from a DirectX 12 recording.

No public format spec closes any of these: Requiem needs rule data, PEAK needs run-time data, and nothing public is known for FF IX.

Findings: [research/05-why-recording-needed.md](../research/05-why-recording-needed.md)
