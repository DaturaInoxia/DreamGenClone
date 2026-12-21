# The encounter identity and the round — D-223 design

**Status: landed 2026-12-07 (operator: "I want the full non narrow long term solution").** This is the model behind the
fix for session `4b3599b7` (the 22-beat stall after the first `scene-close`). It is the durable reference for any later
change to the round, the scene identity or the "which encounter is this" read.

---

## 1. The defect it replaces

The one-reaction round (D-168/D-194) is the engine's pacing rule: `TurnScheduler` plays the highest proposal **whose
agent has not already acted this round**, so one agent cannot win every beat. The round was derived by walking back over
the committed plans and comparing each plan's `brief.sceneNumber` with the live `SceneSelectionContext.SceneNumber`.

That comparison had no single truth:

- a **closed** pair's plan carries the last encounter's number (`SceneBrief.SceneNumber = pair.SceneNumber`, D-157's
  "a closed pair carries the last scene's number");
- the live context carried **0** while closed (`SceneNumber` was only set inside `if (pair.IsOpen)`);
- and the brief's number is the **bound pair's**, not the night's — a `husband.check-in` plan carries the husband-wife
  pair's number, while the night's encounter is the wife-other pair's.

So after the first close the walk-back hit `1 != 0` on its first step, the round was `[]` on every beat, and the other
man's approach (.6948 / .85) outbid the wife's scene-opening act (.5495 / .785) for 22 consecutive beats
`[journal, 4b3599b7 steps 9-30]`. The same symptom D-194 fixed pre-close came back after the first close.

## 2. The model — one identity

`EncounterIdentity(Number, IsOpen, Epoch)` (`DreamGenClone.Domain/RolePlay/Drama/Director/EncounterIdentity.cs`):

| field | meaning | source |
|---|---|---|
| `Number` | the pair's scene number: the open number while open, the pair's open count while closed, 0 before the first scene | `SceneBoundary.PairState` |
| `IsOpen` | the pair's scene is open at this beat | `SceneBoundary.PairState` |
| `Epoch` | **the night's encounter ordinal** — the count of committed `scene-open` facts at or before the beat; stable across a `scene-close`, incremented by the next `scene-open` | committed `DramaFacts` |

The epoch is the value every "which encounter" question reads. The close **ends the scene, not the night's encounter
run**: the beats after a close keep the same epoch until the next open, so they belong to the same round instead of
starting a phantom one.

**Where it is derived.** `SceneSelectionContext.For` computes it once per beat and exposes it as
`SceneSelectionContext.Encounter`. The selector's old `SceneNumber` init property is removed; nothing else read it.

**Where it is recorded.** `StepPlan.Encounter` (`EncounterIdentity?`, appended to the record so old journals deserialize
with `null`). The orchestrator writes the identity of the encounter the beat is **played in**:
`sceneBrief.SceneOpens ? context.Encounter.Opening() : context.Encounter`. A beat that opens a scene therefore records
the NEW epoch, and the next beat's round sees the opener as the new round's first member.

**What still uses the per-pair number.** The brief keeps its own `SceneNumber` for the prompt ("scene 2, beat 1 of up
to 4"): a husband beat's brief is about the husband-wife pair, and it must not claim the wife-other encounter. The
brief's number and the identity's number are allowed to differ; the round never reads the brief's number again.

## 3. The round rule (D-223)

`DramaStepOrchestrator.RoundActedAgents(committed, encounter)`:

1. walk the committed steps back from the newest;
2. a Genesis row or a plan with no agent direction ends the run (the world-beat boundary);
3. **a plan whose recorded `encounter.epoch` differs from the current epoch starts a new round**;
4. the same agent twice ends the run;
5. three distinct principals complete the round (the set clears and the next beat starts fresh — D-195's reset);
6. a plan written before the identity existed carries no epoch: it does not break the run, and its agent still counts
   for the current round, so a legacy beat can never let an agent repeat (new sessions only, per the 2026-12-03 policy).

The set is journaled on the plan as `AgentTurnJournal.RoundActed` (the agents the scheduler excluded, by display name in
the inspector's Director panel), so "why did the same agent play again?" is answerable from the record.

## 4. Why there is no new utility weight

The full solution deliberately does **not** add an "encounter pressure" multiplier or a cadence. The round is the
encounter's progress mechanism; the manager's phase filter is the scene's:

- with the round keyed to the encounter, an eligible opener act gets its turn within the round (the approach can win an
  ordinary beat, but not every beat);
- once the act opens the scene, `EncounterPhase.Act` filters the approach (`phase:not-the-encounter`), so the acts own
  the scene.

A hard "the act must follow the cover in N beats" rule would contradict the operator's D-211 (one or more display
beats, one or more flirt beats) and D-209 (no hard-coded cooldowns; actor/state-driven). If a stronger guarantee is
wanted later, it is a separate ruling, not a silent weight.

## 5. Non-goals (deliberately not changed)

- **The close semantics.** An `interruption` is still a real end (D-158). The defect was the *reopen*, not the close: the
  pair's moment genuinely broke when Graham walked out. The round now makes the reopen immediate (the next beats
  alternate; the opener plays at step 11 in the measured shape instead of step 31).
- **The finish page vs the open act** (step 33 staged a handjob while the `finish` fact says `act: grinding`). That is
  the D-206/D-217a finish-page family, owned by its own item.
- **The display window.** It stays "once per encounter since the last `scene-close`" (D-012); the close is the correct
  reset for the entry display, and the epoch does not change that.

## 6. Evidence

- Unit: `EncounterIdentityTests` (the derivation: zero before the first scene, the open number, the SAME epoch after a
  close, the next open advancing it), `ReactionRoundTests` (the run, the world-beat boundary,
  `RoundActedAgents_KeepsTheRoundAcrossASceneClose_D222`, the legacy plan, the display window).
- Wiring: `DramaStepOrchestratorTests.PlayStep_RecordsTheEncounterIdentity_FromTheSelectionContext` (the plan carries
  the identity).
- The night: `4b3599b7` (the defect), and a new session on the republished build is the acceptance (the acts alternate
  after a `scene-close`; scene 2 opens within a beat or two; no 20-beat conversation stretch).

## 7. Files

| file | change |
|---|---|
| `EncounterIdentity.cs` (Domain/Director) | the record + `Opening()` |
| `StoryletSelector.cs` | `SceneSelectionContext.Encounter` (replaces `SceneNumber`); the epoch derived in `For` |
| `PlanRecords.cs` | `StepPlan.Encounter`; `AgentTurnJournal.RoundActed` |
| `AgentDirector.cs` | `Journal(turn, roundActed)` |
| `DramaStepOrchestrator.cs` | the round keyed to the epoch; the plan's identity (with `Opening()`); the journal's round |
| `DirectorPanelView.cs`, `DirectorPanel.razor` | the "Round acted" row |
| tests | `EncounterIdentityTests`, `ReactionRoundTests`, `DramaStepOrchestratorTests`, the four `SceneSelectionContext` fixtures |
| pack | none — no content change, no new pack version |
