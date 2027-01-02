# E01-S1-P5 — Moment component

**Status:** draft

## Goal

For each committed beat, find the snapshots in time worth an image and record each with the data to render it.

## Rules (D-634)

- A moment is a snapshot of a beat that matters to the plot. The number per beat is not fixed and may be zero.
- Generated automatically, by its own component.
- LLM calls are small, concise and quick; several are allowed. They run on the local Basalt Qwen model (`qwen4`).
- It never blocks, fails or retries a beat.

## Output (D-639)

Each moment must fill the fields in the [composer data contract](../COMPOSER-DATA-CONTRACT.md) §3. The trials below
produced only part of them.

## First sketch (proposal, not approved)

1. Runs as a durable job after the beat commits.
2. Code splits the beat's prose into numbered sentences and gathers journal signals: arrivals, garment changes,
   acts, discoveries, who is present.
3. Selection call: which moments matter, each with its sentence numbers, who is in it and why (from a configured
   list of purposes).
4. One detail call per moment: action, clothing, expression and placement at that instant, including left/centre/right
   and front/back for each view ([P4](P4-placement.md)), with the writer's placement report as input.
5. Code checks references and sentence numbers. A bad item is dropped and logged.
6. Moments are stored on the journal against the beat, without altering the committed beat. The studio reads them.

The model is chosen in Model Manager, with no fallback. A failed job is visible and can be run again.

## Moments cover the whole beat (D-636)

Every beat has moments, not only encounters. Together they show the beat as AVN images.

Proposed: each moment owns a span of the beat's sentences, so every sentence has an image on screen; each is rated
essential, supporting or optional, and the operator chooses how much detail to render. This replaces "may be zero"
above. Moments are ordered by story time, including cross-cuts. Each character view shows only what that character
can perceive.

### Worked example

Session `c477a2ba-8ea0-4924-a64e-090eb0168454`, step 5 `[journal]`. The split is a hand analysis, not model output.

| # | Moment | In frame | Why | Level |
|---|---|---|---|---|
| 1 | Dana in the kitchen doorway, Graham behind with glass raised; the party around the table | Dana, Graham, Priya, Becky, Dean | Setting | Essential |
| 2 | Ken settles on the couch and faces the fire, standing guests between him and the table | Ken, crowd | Separation | Essential |
| 3 | Dean sets down his glass; Becky turns her head, still smiling | Dean, Becky | Approach | Supporting |
| 4 | Dean asks for the minute alone and waits | Dean, Becky | Turning point | Essential |
| 5 | Becky's loud laugh | Becky, Dean | Deflection | Supporting |
| 6 | Dean's hand flat on the table, looking at her too long | Dean, Becky | Reaction | Essential |
| 7 | Becky turns her shoulder and lifts her glass to Priya | Becky, Dean, Priya | She closes it off | Essential |
| 8 | Dana returns with candles, Graham behind | Dana, Graham | Party life | Optional |
| 9 | Dean drinks and stands with the empty glass | Dean | Aftermath | Supporting |
| 10 | Ken, forearms on knees, not turning round | Ken, crowd behind | Husband's choice | Essential |

Moment 10 happens at the same time as 4 and 5, although it is written last. Ken's view of 4 to 6 is the fire and the
crowd, not the table. The private thoughts read as on-screen text, not moments.

## What makes a moment significant (proposal, not approved)

Test: would this picture show something the last one did not?

| Purpose | Example |
|---|---|
| First time | First touch, first kiss |
| Turning point | Permission, acceptance, refusal |
| Escalation | A garment comes off, an act starts or changes |
| Discovery | Someone sees, walks in or is caught |
| Reaction | A watcher's face on seeing it |
| Climax | A finish |
| New setting | Arrival somewhere new |

Not significant: more of the same, or talk with no change. The list, its priority and the most moments per beat are
configured settings. The journal facts point to several of these before any model call.

## Trial on `qwen4` (D-638, 2027-01-02)

Session `c477a2ba-8ea0-4924-a64e-090eb0168454`, reasoning off, JSON schema output, temperature 0.2. Script and raw
outputs: `artifacts/tmp/moment-trial/` (git-ignored, read-only on the database). All results `[journal]` for the prose,
measured model output for the rest.

| Step | Sentences | Moments per run | Selection time |
|---|---|---|---|
| 5 | 43 | 13, 11, 11 (hand split: 10) | 2–3 s warm, 31 s first call |
| 2 | 115 | 33, 31 | 5–8 s |
| 4 | 69 | 20, 20 | about 4 s |

Worked:

- Every sentence covered once, no unknown names, in every run.
- The hand-split moments were found.
- One rule fixed over-splitting (23, 22, 12 before it): if two drawings would look nearly the same, they are one moment.
- Detail calls: 13 moments in 41 s (1–10 s each). Left/right of the two speakers stayed the same across moments.

Did not work:

| Fault | Fix to make |
|---|---|
| Most moments rated essential | Define the levels by purpose, or have code set the level from the purpose |
| "Same time as" sometimes chains every moment to the one before | Ask it separately, or derive it from the journal |
| "Cannot see" lists are wrong and hold free text | Derive what each character perceives from room and position data, not the model |
| Camera and room layout change with every moment | One room layout and camera set per scene; each moment reuses it ([P4](P4-placement.md)) |
| Pictures mention sounds; a few invented gestures (a glass set down) | Tighten the picture rule; the detail call gets the moment's own sentences |
| Clothing always "not stated" | Comes from the journal's wardrobe references ([P3](P3-studio-identity.md)) |

## Trial round 2 (2027-01-02)

Encounter beat `6cdc8437-81ac-4e8f-8e33-894d141b329d` step 22 (a hidden act at a sideboard, husband across the room),
run twice, and step 5 above. Scripts `trial2.py` and `view.py` in the same folder.

| Change | Result |
|---|---|
| Level set by code from the purpose | Works. 9 of 20 essential on the encounter, 3 of 16 on step 5. Step 5 missed two hand-split essentials because the model picked "movement" or "setting" |
| Separate "same time" call | Still unreliable: some right, some chained, one real case missed |
| One room plan per beat | Layout is sensible, but people stay "centre" after moving to a feature placed "left" |
| Character view that reuses the all-seeing pictures | **Failed.** Ken "saw" the hidden hand |
| Character view from the story sentences and the hidden list only | Fixed in 3 of 3 runs: Ken gets two backs above the sideboard and nothing under it. Step 5 view was also right |

Time for a 20-moment beat: selection 4 s, room plan 2 s, layouts 26 s, one view 3 s.

Proposed from this:

- The purpose-to-level table is a configured setting.
- Drop the "same time" call. The reader sees moments in written order; each character view is worked out per moment.
- A character view is never built from the all-seeing pictures. Where the journal holds what a character perceives
  (sightline and witness facts), that is the authority over the model.
- When a character cannot see the action, their view still needs a picture of what they are looking at. The trial
  left it empty.
- The all-seeing camera is never on a hidden list (the room plan put it there once).
- Open fault: explicit stretches still split into near-identical pictures (five at one sideboard pose).

## Open

- Whether every rated moment is rendered by default, or only some levels.
- Whether the operator can add or remove a moment.

## Code sites

- `DreamGenClone.Web/Application/RolePlay/SceneMomentDiscoveryContract.cs` and `SceneMomentEnrichmentContract.cs`
  (current calls, for the output shape)
- `DreamGenClone.Infrastructure/Models/CompletionClient.cs` (Basalt transport retry, reasoning off)

## Tasks

- [x] Trial the two calls on real beats with `qwen4`; record quality and time (D-638).
- [x] Try an encounter beat and a character view.
- [ ] Reduce near-identical pictures in explicit stretches; picture a character's view when they cannot see.
- [ ] Present the design, file list and blast radius; wait for approval.
- [ ] Implement it.
- [ ] Update DESIGN and the Drama component documents.

## Tests (targeted filters only)

New `DramaMomentTests`: several moments, none, a bad reference, model unavailable (beat unaffected), replay.

## Acceptance

On a new session, the recorded moments are ones the operator would want pictures of.

## Session log
