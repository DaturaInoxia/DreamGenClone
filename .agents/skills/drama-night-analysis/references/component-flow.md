# Component flow — where a beat is decided, and the recurring defects

Read the beat's data, then walk the chain top-down. Name the **first** stage where the wanted beat was lost; later
stages can only play what reached them.

## The chain

| # | stage | owns | what to read | code |
|---|---|---|---|---|
| 1 | **theme** | the spark roll, the theme slots, the reservation window | `ignition.sparks`, `ignitedTheme`, `reservation` | `ThemeIgnition`, `ThemeArc`, `StoryletSelector.ApplyThemeActReservation/Honour` |
| 2 | **selector** | eligibility of every candidate; the stand-down, the escalation/arrival/finish reservations, the thread pass, the weighted draw | `EligibilityJson`, the beat's `draws` | `StoryletSelector` |
| 3 | **director** | the per-agent candidate pool, the policy, the scheduler | `agentDirection.proposals`, `chosenAgentId`, `blocked` | `AgentDirector`, `AgentPolicy`, `TurnScheduler` |
| 4 | **manager** | the hard veto (boundary only) and the soft `Unmet` (privacy/cast/alone/cover); `IntentMatch` | `managerAllowed`, `unmet`, `intentMatch` | `EncounterManager`, `EncounterPhasePolicy` |
| 5 | **orchestrator** | the pin is the law, the D-189 routing of an `unmet`, the re-selection, the journal | `agentDirection.note`, `picked` | `DramaStepOrchestrator.AgentDirectedSelection` |
| 6 | **contract** | must-include, must-not, stop condition, the one-act rule, the intensity ceiling | `positions[].contract` | `ContractBuilder`, `SceneBriefBuilder` |
| 7 | **prompt** | the sections the writer reads | the render `RequestJson` | `DramaScenePromptBuilder`, `AffectMood`, `DimensionBandLexicon` |
| 8 | **writer** | the prose | `RendersJson.scene`, `.summary`, `.positions` | `IDramaRenderClient` |
| 9 | **verifier** | the deterministic word band/must-terms + the LLM verdicts + the repair loop | `VerificationJson`, the raw verifier response | `DeterministicVerifier`, `VerifierPromptTemplate`, `RepairLoop` |
| 10 | **extraction** | the facts and their grounding | `DramaFacts`, the extraction calls | `ExtractionPromptTemplate`, `StateCommitter` |
| 11 | **commit** | the deltas, the moves, the projections | `DeltasJson`, `DramaStateSnapshots` | `StateCommitter`, `SceneBoundary` |

## The recurring defects — check each explicitly

1. **The display outbids the ladder.** `AgentPolicy.DisplayAlignment` = `0.70 + 0.30 × exhibitionism/100` (0.995 at
   98.46); a ladder act under `OwnPleasure` is `min(1.0, 0.90 + rung × 0.01)` (≤0.95) and the other man's approach is
   0.85. `TurnScheduler.Next` takes the highest utility. If the beat is a display on every agent-directed beat, check
   the round and the `displayConsumed` rule.
2. **The theme slot deadlock.** `brief-disappearance` ignites (the spark is authored) but its chain stages are not
   authored (only the spark) and its focus act may be gated on `public-facade`; the dominant slot then blocks
   `exhibitionism`/`public-facade` (`slots-full`). Detection: `ignition.sparks[].blocked == "slots-full"`,
   `reservation.ineligible` names facts, and the theme's `actIds` is empty. The D-108 part 1 gate (`OnlyThePreconditionFailed`
   / `FamilyActCapability`) only treats `presence:<role>` as cast; a facts-blocked family can still ignite.
3. **The other man's pursuit is excluded.** The pre-scene stand-down (`StoryletSelector`, the `scene-continuity`
   failure) keeps `content:display` and `agenda:watchful` but may exclude `agenda:pursue`; the D-011 rescue adds
   `agenda:pursue` only when it is **absent** from the report — an ineligible row suppresses its own rescue; and
   `AgentDirector.Decide` drops `!Eligible` rows with no `blocked` record. Detection: no other-man proposal,
   `blocked: []`, a one-row report, and `DramaActChain` 0 eligible. The pursuit family is
   `om.flirt`/`om.pursue`/`om.proposition`; `StoryletSelector.IsApproach` spares `agenda:pursue`/`agenda:opportunity`.
4. **The display counts as an available act.** `EncounterState.ActAvailable` is documented as ladder/finish, but if
   `content:display` is counted, `EncounterPhasePolicy.Serves` returns false for every non-act while only the display
   is legal (`phase:not-the-encounter`). Detection: `blocked` names `phase:not-the-encounter` for `om.*` while the only
   eligible "act" is a display.
5. **The semantic stop overrun publishes.** The verifier's `stopOverrun` quoting the prose that ran past the stop is a
   shape fault; the deterministic word-band overrun is a length fault. `RepairLoop.IsLengthViolation` must treat only
   the latter as length (the detail names "runs past the tolerated band"). Detection: `pass=false` with a Tempo
   `stopOverrun` and attempt 1 only; the prose moved a character out and changed the next beat's intent.
6. **Two word targets.** The contract's per-position `wordTarget` (200–400) vs the STYLE's scene band
   (`ContractBuilder.SceneWordTarget` = sum of the rendering positions + 80, ± tolerance, e.g. 420–1,664, aim 1,042).
   The writer meets the STYLE; the verifier reads the same band. Record both; do not call it a defect without the
   design row.
7. **The flat affect.** The genesis seed (arousal 25, tension 25, thrill 30 for every principal) makes `STATE RIGHT
   NOW` the same paragraph for all; `AffectMood.Thrill` at 30 says "the risk is part of the appeal" for an oblivious
   husband whose `riskTolerance` is 8.07. D-007 keeps the arousal seed flat; the tension/thrill are not the same ruling.
8. **The discovery variants escape a gate.** A gate on `discovery.someone-notices` does not cover
   `.suspicious`/`.wounded`; an oblivious husband can still `noticed`. Detection: the variant's `preconditions` lack
   the perceptiveness/attentiveness clause and the beat writes `noticed` from an oblivious cast.
9. **The routing picks an ineligible cover.** The D-189 routing searches the report for a routing beat
   (`brief.slip-away`, `wife.get-air`, `om.follow-her`, `om.opportunity`, `cover.*`) and calls `TrySelect` with
   `PickedStoryletId`; the pin is the law and the search does not check `Eligible`. Detection: the routed beat
   carries `failedClauses` in the report but plays.
10. **The pin bypasses the policy.** `StoryletSelector` returns a pinned/reserved beat regardless of eligibility,
    salience or the theme; `AgentDirectedSelection` returns early on `IsReservedBeat(result)`. A theme reservation
    can force its display even when the agent path has consumed the display. Detection: `picked=true` or
    `reservation.decision == honoured` and the beat is the reserved act; the `agentDirection` is absent or a note.
11. **The manager's soft conditions.** `EncounterManager.Check` vetoes only the boundary/limit; privacy/cast/alone are
    `Unmet` (routed, never refused). `AgentPolicy` uses the manager's urgency as a floor for a serving candidate.
    Detection: `managerAllowed=true` with `unmet:[privacy|alone|cast-exclusive]` and the next beat is a cover.
12. **The round is not wired.** `TurnScheduler.Next` excludes `agentsActedThisRound`; if the orchestrator passes none,
    every beat is a fresh round and one agent can win all of them. `DramaStepOrchestrator.RoundActedAgents` derives it
    from the committed steps (the run since the last scene change; reset when every principal has acted; ended by a
    world beat). **D-223 sub-case:** the round is wired but empties after the first `scene-close` — the plan's
    `brief.sceneNumber` is the **bound pair's** (a `husband.check-in` plan carries the husband-wife pair's number) and a
    closed plan carries the last encounter's number while the live context carries 0, so the walk-back breaks on its
    first step. Detection: `agentDirection.roundActed` is `[]` on every post-close beat and one agent wins every beat.
    The fix is the recorded `StepPlan.Encounter.epoch` (the night's encounter ordinal, stable across a close) — the
    brief's number is never the round's key.
13. **The reserved/forced beat is not the agent's.** The reserved beat's `agentDirection` may be null (the selector
    path), so "the director chose it" is false; read `agentDirection` before blaming the policy.
