# CONFORMANCE REVIEW — synthesis

**Inputs:** eight area reports in `review/AREA-1..8-*.md` (2026-11-09). **This document ranks the S1 findings and states the decisions; it changes nothing.**

**Totals:** 8 areas reviewed, ~140 findings. S1: 19 as reported, collapsing to **9 distinct clusters** once duplicates are merged (three areas independently found the completion defect, three found the verifier policy, two found the private-fact leak). S2: 57. S3: 45. CONFORMANT statements: 137.

## The one-sentence verdict

The engine records faithfully and decides nothing: every stage is implemented to a reasonable standard, and the four seams where a decision must cross from one stage to the next are where the information is dropped, ignored, or invented.

## S1 clusters, ranked by how much of the design each breaks

| # | cluster | what is broken | findings |
|---|---|---|---|
| 1 | **Decisions are advisory** | Engine-resolved outcomes do not bind the prose or the state. The seeded `VerifierPolicy` accepts all five load-bearing classes against §13; `outcomeUnconfirmed` is filtered before the journal while the planned effects commit anyway — **137 of 341 committed steps** carry an unconfirmed outcome, 81 with empty deviation lists; prose milestones need no verifier+extraction agreement (§11.14); a scene render that fails to parse is swallowed with no violation, no repair, no failed step. | 1-P-01, 6-S1-3, 6-S1-4, 6-S1-5, 8-A8-01 |
| 2 | **The story has no exit** | Completion fires only at the span end, and at the span end with no basin it **throws** `DRAMA-CFG-002`; the `unnamed` closing in content is unreachable; a resolved arc (basin `recommits`) keeps playing. A failed step commits nothing, so the clock does not advance and every retry fails — **the session can never end**. No session in the DB has ever reached a basin, a closing, or `Completed`. | 3-F-3-02, 7-W-1, 2-A2-03 |
| 3 | **The writer is told the wrong thing** | The scene contract carries **no resolved check outcome** — it appends the *success* clause, so a `falls-flat` step instructs the writer to land the attempt (session `4b0f8da4` step 2 did exactly that); **no current story time** in any prompt, so the prose invents elapsed time ("the hour turns" at 19:22, "wakes to dawn" at 21:20); the **authored opening never reaches a non-prologue prompt**, so "the party has just begun" is lost by step 2; the style block says *"advance time when appropriate"* while the contract says *"do not jump forward"*. | 5-A5-01, 5-A5-02, 5-A5-03, 5-A5-08 |
| 4 | **Extraction verifies a different step than the reader sees** | Extraction is never given the shared scene — the only Public prose — so it cannot confirm what the scene delivered (22 of 30 steps unconfirmed in `0e20bdc6`); it grounds and commits **Public** facts on the position `<public>` field the engine discards, citing sentences the reader never saw. | 6-S1-1, 6-S1-2 |
| 5 | **Perception is wrong in three directions** | Private facts are perceived by **every agent their args name**, not the author only (§12.1) — the husband holds a belief `lied` from the wife's private fact; **Public** facts are filtered by the *current* location across all history, so a character in the game room receives the guest room's facts; the **scene render is fed the omniscient close** built from all positions' private text, which then appears verbatim in the next scene prompt. Root cause: a Fact records no author, location or perceiver set. | 4-S1-1..3, 5-A5-07 |
| 6 | **The map does not move** | `moved`/`arrived`/`left` are declared with `"effects": []`; locations change only from `MoveUpdate`. The journal shows `moved(Becky→landing)` and `moved(Ken→stairs)` while every snapshot keeps both in the guest room — **ten beats render a room the reader believes they left**. All **19 world/ambient storylets have `renders:false` on every role**, so they produce no positions, are relabelled `TimeSkip`, skip the close, and commit their moves anyway — a character teleports into another location with no arrival shown. | 7-W-2, 7-W-3 |
| 7 | **Intensity ignores its own function** | §11.9/A-41: `rung = f(band, privacy, arousal, intimacy history, affect)`, clamped by the envelope. Implemented as `min(band.Max, envelope ceiling)` — nothing else. `location.privacy` is read by **0 of 144** storylets; arousal feeds no interest or propensity. A locked guest room and a crowded party play at identical heat, and rising arousal never raises the rung. | 3-F-3-01, 7-W-6 |
| 8 | **The theme phase machine re-entered** | 36 storylets (9 families × 4 later stages) are gated on the previous stage's `theme-step` fact, rebuilt from the legacy phase rows. That is a stage cursor — forbidden by **A-38** and by the migration spec, which states the phase name "never becomes a stage, tag, or precondition". Journal: two of five stages in 30 beats. The shipped pack is a staged beat sheet. | 2-A2-01 |
| 9 | **Our own deviation: `ChainMomentum`** | A sixth salience term (window 3; 4×/3×/2×), hard-coded, not CEL, not catalog data — against §11.2's five-term product, §9.1, I-07, I-02. Cold in every live journal (max 1.0) but it multiplies a rung whose interest now reaches 18. | 3-F-3-03 |

## What is genuinely conformant (do not re-audit)

Journalled replay (both heads reproduce their hashes exactly), stage order in §7, RNG streams and draw recording, failed steps not half-applying state, retries as attempts, eligibility shape, weighted draw with tie-break, check streams and clamping, tendency bundles, pressure-as-state with no progress counter, arcs never steering, engine milestones, `MinTurnsBeforeAdvance` dropped, all LLM calls on deepseek-flash with per-role resolution, no LLM in the deterministic stages, boolean fact-arg rejection, per-fact extraction discard.

## The structural read

Four seams, and the same failure at each:

| seam | the decision | what happens to it |
|---|---|---|
| **director → prose** | which branch of the check resolved | dropped: the contract states the success clause regardless |
| **prose → state** | what actually happened | ignored: unconfirmed outcomes are filtered and effects commit anyway |
| **state → world** | who is where, what time it is | dropped: movement facts have no effects, the clock is not in the prompt |
| **state → knowledge** | who may know this | guessed: facts carry no author/location/perceivers, so perception is re-derived from args |

Everything in the ranked list is one of those four. The prose problems you noticed are consequences of the first two; the "nothing happened" feel is the second and the sixth.

## Decisions only the operator can make

| id | question | options |
|---|---|---|
| **Q1** | **Verifier policy (§13).** The seeded entry accepts every load-bearing class; its own description says it rejects them; a code comment cites a 2026-11-06 operator decision absent from the register. Rejections were stalling the loop (35 failed steps / 56 sessions, 17 `DRAMA-EXT-001`, 12 `DRAMA-VER-001`). | (a) restore §13's reject, repair the specific stalling cases; (b) keep accept-with-deviation, amend §13 and the register, and make the deviation visible + binding; (c) reject only Crossing, accept the rest. |
| **Q2** | **Completion.** §11.12 says basins close a session; the implementation removed it and throws at the span end without one. | (a) restore basin closure as the primary trigger, timeline end as fallback; (b) timeline end only, and synthesise an "unnamed" closing instead of throwing; (c) both, with the unnamed closing as the fallback. |
| **Q3** | **Theme stages.** A-38 forbids cursors; the pack has one across 36 storylets. | (a) delete the chain, re-derive each stage's preconditions from state; (b) amend A-38 to permit ordered theme progressions and say so; (c) delete the chain and the later stages with it. |
| **Q4** | **Fact perception record.** Facts carry no author/location/perceivers, which causes all three perception defects. | (a) add author + location + explicit perceiver set to Fact (schema + journal + hashes change); (b) add author + location only, derive perceivers from channel as §12.1 states; (c) keep args-derived perception and amend §12.1. |
| **Q5** | **`ChainMomentum`.** Our unauthorised term. | (a) delete, accept ~1.4 rungs/25 beats; (b) move it into the catalog as a configurable Interest contribution and amend §11.2; (c) keep as-is and amend §11.2. |
| **Q6** | **Rung interest.** `8 + (need.intimacy−50)/2` is legal CEL but is a tuning constant in effect, and it was set to move a metric. | (a) keep (it does couple escalation to pressure); (b) move the formula into catalog data so it is authorable; (c) revert to a constant and solve pacing by pool shaping. |
| **Q7** | **The acceptance bars.** The "no-monopoly" thresholds in `PacingAcceptanceTests` were invented by us and the selector was tuned against them. | (a) ratify as an `EXECUTION-PLAN` target; (b) delete and measure pacing only in the harness report; (c) ratify with different numbers (state which). |
| **Q8** | **World beats.** 19 storylets render nothing, so they are silent teleports. | (a) give them renders and prose; (b) forbid them from moving anyone; (c) both: prose when it matters, otherwise a time-skip that moves nobody. |
| **Q9** | **The time hole.** No clock in the prompt, gaps `0` on all storylets, the 14-day campground used 1% of its span, and the clock charged one beat late. | (a) author gaps per beat kind and put the clock in the prompt; (b) put the clock in the prompt and derive gaps from the timeframe's phases; (c) fix the one-beat-late bug only. |

## Recommended remedy sequence

Not a fix list — an order, because several of these change the same files and the later ones invalidate measurements of the earlier.

1. **Decide Q1, Q2, Q3, Q5 first** — they are content and policy, they change what every later measurement means, and three of them are cheap.
2. **Seam 1+2 (clusters 1, 3, 4).** The outcome must reach the writer and its confirmation must reach the state. This is the single highest-value change in the review and it makes every subsequent session readable. It also removes the reason I invented `ChainMomentum`.
3. **Seam 4 (cluster 5)** after Q4, because the fix is a schema decision.
4. **Seam 3 (clusters 2, 6, 7)** — completion, movement, intensity. The world must be true before pacing is judged.
5. **Then** pacing (clusters 8, 9 and the S2s: pool shaping, theme stages, world salience) with the acceptance numbers this time written from the design, not from a metric.
6. **Then** W6 (bands), because `DimensionDefinition` is inert and would need to be wired first.

## What must not happen

- Do not patch any of the above against a single session's prose.
- Do not tune `ChainMomentum`, ladder interest or the acceptance bars before Q5/Q6/Q7 are answered.
- Do not restore `RejectStep` wholesale without the case-specific repairs — the 35 failed steps are the evidence.
- Do not treat the last two days' changes as settled. Three of them are in this list as deviations or unauthorised tuning.
