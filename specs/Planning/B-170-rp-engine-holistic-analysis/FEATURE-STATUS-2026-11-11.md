# DRAMA ENGINE — STATUS AND HANDOVER (2026-11-11)

**Written because four cycles of fix-then-verify have not produced a playable session.** This document records what is true, with evidence, so the work can be resumed or dropped without repeating it.

## 1. The honest summary

The engine has never completed a session end to end with a real model: no night has run from prologue to closing with the cast present, locations coherent, escalation begun and prose that holds up. The best session on record ran **12 committed beats** (`2922374f`) and ended with all three principals frozen in one room while the prose moved them around the house.

6260 tests are green and a 20-seed soak commits 688 beats with zero engine rejections. **Neither is evidence that the feature works**, because neither exercises what a player sees over a full session.

## 2. What actually works (verified, not asserted)

| capability | evidence |
|---|---|
| Journalled replay is faithful | both session heads replay to their recorded state hashes; `DRAMA-JRN-001` is the check and it has caught real divergences |
| Selection is a weighted draw on `director.select` | journaled draws; 5 seeds produce 5 distinct beat sequences |
| Pressure is character state | `need.attention` 50.5 → 73.2 over 30 beats in `0e20bdc6` |
| Escalation moves state | landed rungs raise arousal, lower `need.intimacy` (`EscalationMovesStateTests`) |
| Failure leaves a trace | 73/73 `falls-flat` branches write a fact; zero-fact steps 9/30 → 0/30 |
| Consequence is wired | consequential storylets 72/144 → 133/144; arc milestones beyond `repeat` fire |
| Beliefs form | private facts perceive their named holder; 10 beliefs in `2922374f` |
| A session can end | basin closing, or the `unnamed` closing at the span end; the old `DRAMA-CFG-002` throw is gone |
| The writer knows the time and place | `It is 19:22 — early evening…` and a scenario setting anchor in every prompt |
| Contracts carry the resolved outcome | a `falls-flat` step instructs failure and cannot be written as success |
| Locations are recorded and applied | `StepPlan.SceneLocationId`, prose movement with `DRAMA-PRES-00x` validation |

## 3. What is broken or unproven (ranked)

1. **Cast starvation — being fixed as this is written.** `left` facts with no destination took principals off-stage (`presence:scene` ×82); the party emptied by step 2 of `3b52193b`. §16.1 rule 4 was amended wrongly by us; the fix removes the inference and adds a cast-off-stage warning.
2. **Pacing / completion.** Soak: 3 of 20 runs complete, 17 hit the 40-beat cap. Nothing decides when a night should end except a basin or the clock, and the ladder rarely reaches the point where either happens.
3. **The escalation ladder barely engages.** Ladder share of eligible mass ≈ 5–10%; ~1 rung per 18 beats. Themes fire instead, so the scenario's spine is largely decorative.
4. **Beliefs may not reach the prose.** They exist in state, but the conformance review found they render as raw proposition keys. Unverified since.
5. **Milestone labels are proxies.** `first-flirt` fired on a `noticed`; `lie` on an `excuse-cover`. The arc's vocabulary overstates what it measures.
6. **Prose continuity is unverified.** Callbacks are invented because scene memory is one scene: *"I said my feet were tired"* refers to a line never written.
7. **Unverified assumptions in tests.** "A contradiction is repaired", "the writer shows an attempt", "locations track the prose" are asserted through doubles. Only a real session proves them.

## 4. Spec amendments made this week (keep these)

| where | what it settles |
|---|---|
| §14 observability | only *Observable* fact types may reject a step; interpretive claims are withheld, not fatal |
| §14 contradiction vs addition | rejection is for contradicting the plan, not for exceeding it — dialogue is an addition |
| §14 silence is not a contradiction | an unconfirmed `lands` outcome withholds effects rather than killing the session |
| §16.1 recorded location | every beat records its place; roles must be co-present; prose movement is authoritative; the verifier rejects relocations |

These were genuine design gaps, not implementation bugs, and they should survive any rewrite.

## 5. Why four cycles failed — the structural read

- **The feature was never run end to end.** Every defect found this week was a first-day defect (cast vanishing, rooms frozen, prose contradicting the dice, no ending) discovered on day nine, because day nine was the first time anything ran past beat five.
- **Verification was test-shaped, not play-shaped.** Green suites and soak tables measured what we built, not what a player reads. The soak's own doubles produced the behaviour being tested.
- **Each fix widened the surface.** Outcome contracts, location recording, observability and reconciliation are all correct and all new, so each one introduced new failure modes faster than sessions could confirm the old ones.
- **Feedback came one session at a time.** A 20-beat real session costs minutes; we discovered its failures one per evening.

## 6. What would need to be different to resume

1. **A golden session harness before any further feature work**: one real-model session of ≥20 beats, recorded and replayed, judged on six checks (cast present throughout; state locations match the prose; escalation started; an ending reached; no failure; prose a human would read on). Every future change is measured by whether that session still holds.
2. **A cast assertion**: no committed state may leave all principals off-stage without a warning. This class of silent emptiness should be impossible.
3. **Play before policy.** No new reconciliation rule until a full night plays through with the current one.
4. **One change at a time, judged on the session**, not on a suite count.

## 7. How to resume in an hour

- Read §14 and §16.1 of `ARCHITECTURE-V2.md` (they are the newest rules and the most contested).
- Run `tools\run-tests.ps1 -Group all` (expect 6260 total / 0 failed) and `-Group drama` for the soak table.
- Start a session on the current pack and play it to twenty beats, watching the inspector's `sceneLocationId`, `withheldOutcomes`, and cast locations.
- The known-likely failure order: cast starvation (in flight), then pacing, then ladder engagement.

## 8. Files worth keeping

`review/AREA-1..8-*.md` (the conformance audit — still accurate and still the best map of the engine), `CONFORMANCE-REVIEW.md` (ranked findings), `DIMENSION-BANDS.md` (authored band content, unused), `PRESSURE-PACING-AND-CONSEQUENCE-PLAN.md` (pacing options), and the four amendments inside `ARCHITECTURE-V2.md`.

## 9. Final state at handover (2026-11-11, 00:55)

| | |
|---|---|
| full suite | **6317 total / 6296 passed / 0 failed / 21 skipped** (verified independently) |
| arch guard | 44 / 44 |
| drama / harness | 1138 / 94 |
| pack | `9ba7a8e2ab549bea8b487980879bfb7823080984732ac53914a010173eb3d3b3` |
| uncommitted | everything; no commit or push was made at any point |

The last change (departure semantics + `DramaCastOffStage` guard) is in: a bare `left` no longer removes a character from the story (`DRAMA-PRES-006`, moves nobody), off stage needs the explicit `off-stage` destination, and a commit that leaves every principal off stage emits a named warning. Its measured effect: on the same seed and an equivalent state, eligible candidates go from **4 to 15**, and cast-eligible storylets from **0 to 11**.

Two things this episode records for whoever resumes:

- **The starvation was invisible to the harness because the doubles only ever emitted `moved` with a declared destination — never a bare `left`.** A test double that speaks more correctly than the model tests the wrong thing. Every double used to verify prose behaviour should be able to produce the sloppy version of the same input.
- **A guard is needed for "the thing the session is about has left the room".** `DramaCastOffStage` covers the extreme (all principals gone). The weaker case — the two principals who matter are never co-present, so the marriage/affair beats are permanently ineligible — still has no guard, and it is the next silent-emptiness shape.

## 10. What was never demonstrated

A single session, real model, twenty beats, with the cast present, locations matching the prose, the escalation begun, an ending reached, and prose worth reading. Everything above is infrastructure in service of that, and it remains unproven.
## 11. The last defect, and the general lesson

Contract wording was applied by *class* but reasoned by *verb*. For a Perception check the engine told the writer:

> *"The attempt IS made and it does not land: Becky tries to make sure nothing about the evening shows on her face and it goes nowhere."*

That is nonsense twice over: a Perception branch decides whether someone **notices**, so a `falls-flat` means the concealment **succeeds**; and it named the hiding character as the perceiver. The writer produced the correct scene — her face smoothing and holding pleasant — and the verifier rejected it for not staging a failed attempt that does not exist.

Fixed by making the framing class-aware and keeping the wording in one table (`BranchWording`) that both the converters (must-include) and `ContractBuilder` (playable clause) read, so the two halves of a contract cannot drift apart. Attempt framing now applies only to Crossing, Disclosure and Commitment; Perception and Presence get their own branch statements.

**The general lesson, which recurs in almost every defect this week:** a rule that is right for one outcome class gets applied uniformly, and the failure appears as prose that is coherent and rejected, or incoherent and accepted. Contracts must be written from the branch's semantics, not from a shared template with the noun swapped.