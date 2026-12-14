# NEEDS A NIGHT — test matrix (hand to the implementer)

Seventeen backlog items that **cannot be verified from the code or the pack**: each one needs a night run under a
specified condition, and a specific thing to look for. Hand this over as a test matrix, not as a list of fixes.

**How to use it:** one night per row. Set the cast/state as the *Setup* column says, run the night, and record the
*Observe* column verbatim (journal facts, prompt excerpt, or the prose line). A row is **proven** only when the
observation matches the *Pass* column; a row whose condition never occurs in the night is **inconclusive**, not a pass.

## The divergence column (B6 — every acceptance night runs twice)

Every acceptance night on the current build runs **twice**. Run A is the row's setup; run B is the same seed, same
scenario and same build with exactly **ONE character's preset flipped** (`drama-create --wife-personality` /
`--husband-personality` / `--other-personality` / `--other2-personality`). Record in the row's report:

- the flipped character and the two preset ids;
- the **first ordinary beat where the two runs' beat sequences differ**, and what differs (the storylet, the resolved
  branch, or both);
- the number of differing beats, and the end-state distance when the analyser reports it;
- the row's own observation in run A vs run B — or **`identical`**.

`identical` is a finding, not a pass: it means the character under test did not reach the story on that night, and it is
exactly what B1–B3 measure in the test suite. The D-142 nights (`368f2886`, `0a8b2607`) predate this column; the next
acceptance night is the first to carry it.

| # | item | setup | observe | pass |
|---|---|---|---|---|
| 1 | **D-005** competition catches | cast with an active `competition` spark; a night whose beats still contain the theme's window | `theme-ignited{competition}` in the facts, at or before the window's last beat | at least one ignition before the window closes |
| 2 | **D-008** group / collection | scenario with a second `other` role bound (`other2`) | `theme-ignited{collection}` and a `group-*` beat with three men present | one igniting night; if the scenario cannot bind `other2`, record that as the blocker |
| 3 | **D-009** knowledge variants | husband present at a display; run the three variants | the prose for `display.pretends`, `display.knows-she-does-not`, `display.unaware` | each says plainly what he saw/did not see, and the facts agree |
| 4 | **D-037** the meal | night that reaches a meal window (kitchen occupied) | `activity-skipped{activity: buffet}` and who is in the kitchen | the meal is played when someone is there, skipped with a reason when not |
| 5 | **D-043** premise line recited | any night, premise with a conflict line | the prose quoting the premise's conflict line verbatim | the line is not recited; the conflict is dramatised |
| 6 | **D-051** betrayal gravity | cast with a willing wife, night to penetration | `betrayal-act{gravity}` sequence | non-decreasing to the intercourse band; never regresses |
| 7 | **D-057** guest as the other man | cast where a background guest could be taken for the other man | `other` role bindings and fact `a`/`b` attribution in every beat | `other` is always the other man; no fact attributes him to a guest |
| 8 | **D-060** invented names | any night; a character says a name | every name spoken that is not in the cast | zero invented names, or the extractor records the name as unknown |
| 9 | **D-062** verbatim copy | two consecutive beats in the same place | longest shared word-run between the two scenes | under ~20 words; no paragraph copied |
| 10 | **D-069** elided object | a beat whose decision needs a place/object | the prose naming the place/object of the decision | the object is on the page and in the facts |
| 11 | **D-073** private POV | any night with two principals | each private panel against its agent's gender/voice | every panel is in its own head |
| 12 | **D-081** skipped stage | a beat that sets up a question or a walk | the next beat answering/staging it | answered or explicitly deferred on the page |
| 13 | **D-112** presence across a move | display/act beat where the pair leave the husband's room | `moved` facts + `noticed` facts | the move is journaled; no witness recorded for a room he was not in |
| 14 | **D-116** invented wife | cast without a wife for the other man | the other man's backstory lines | no invented spouse; if he has one, genesis states it |
| 15 | **D-021** close on prologue | any night | `DramaNarrativeClose` calls per beat | the prologue spends no close (if the ruling stands) |
| 16 | **D-028** display attribution | display the husband cannot see | `noticed{a: husband}` and the prose | the fact means "he noticed", or it is not written |
| 17 | **D-310 + D-311** the watchful husband behaves like an oblivious one | `husband.watchful` on the Party (pack `1.9.106`), the B6 run B with `husband.oblivious` on the same seed | run A: the eligibility of `discovery.someone-notices` (dims clear 45/45), `display.pretends` eligible on the first display with no `hides-knows`, and when `display.kneel` plays the `checks[]` branch (`lands` = saw and no sign, `falls-flat` = the explain-away) plus the `noticed`/`watched` facts; run B: the same beat's branch; then the divergence column | run A writes a `noticed` or `watched` fact where `b7ed8b7b` had none, and `display.kneel` resolves `lands` for run A and `falls-flat` for run B — `identical` is a failure of the calibration |

## Reporting format

For each row: **night id · beats that mattered · the observation verbatim · the divergence column (flipped character,
first differing beat, differing beats, what moved — or `identical`) · proven / inconclusive / failed.** A row that
fails with a clear reproduction becomes a normal backlog item with the night id as evidence — do not patch it inside
this matrix.

## Two preconditions

1. **The build must be the one with D-122/D-123 landed** — otherwise rows 3, 10, 13 and 16 test a prompt that is
   about to change.
2. **One row per night.** Shared nights make attribution impossible; if a night happens to cover two rows, say so in
   both.
