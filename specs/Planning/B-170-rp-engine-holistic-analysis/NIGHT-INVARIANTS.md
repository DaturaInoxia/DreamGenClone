# The night's six invariants — the encounter contract

**Status: landed as the implementation contract, 2026-12-13.** This page is the ordered checklist the night is measured against.
It is not evidence. Every row cites the code and tests that own the claim; a night is cited separately when one has actually
observed it. Where this page and a newer session disagree, the session wins and this page is corrected in the same pass.

**Tags:** `[code]` read in the implementation, `[journal]` queried from a session/journal, `[inference]` not yet verified.

## How to read this page

The night's acceptance shape is:

> prologue / party → approach → slip away → open encounter (acts, one per beat) → his finish → resolve → return →
> composed surface. `[spec: DRAMA-ENGINE-INTENT.md §"The encounter is the goal"]` `[spec: D142-ACT-IN-PROGRESS-SPEC.md §11]`

The two variants share one lifecycle. **The non-watcher path** is: the pair slip to a private place, play the budgeted
acts, reach HIS terminal finish, play resolve/cleanup, and return to the ordinary surface. **The watcher path** adds:
the husband goes to a separate hidden vantage first; every act also has his concealed POV and private reaction; his
`scene-close`-triggered return happens before the wife's return to him. His watching never spends an act. If no sighting
of him survives, he is not moved and is not released — an explicit skip, never a guess. `[spec: operator's 2026-12-13
acceptance definition]`

Each invariant below is a **state/eligibility rule**, not a script. The manager's pick remains the law; the ladder owns the
open encounter; no lower layer may refuse the pick except a genuine boundary/limit/consent.
`[spec: DRAMA-ENGINE-INTENT.md §"The manager decides; the pick is the law" and §"The gates are not vetoes"]`

Three levels of proof are kept distinct:

| level | meaning |
|---|---|
| **wired** | the production implementation exists at the named code site |
| **targeted-tested** | the named focused test(s) pass |
| **night-proven** | a real session id and the observed beats are named; never inferred from a green unit run |

A row may be `wired + targeted-tested` while its night acceptance is still owed. That is the honest state of several rows.

## The six invariants

| # | invariant | production owner | targeted test(s) | night claim | proof state |
|---|---|---|---|---|---|
| 1 | The scene kind is derived per beat from journal facts; the physical return ends the slip. | `ActSituationDerivation` | `D142ActSituationTests` | The same night can be `brief`, `private`, `facade`, or `open`; a return does not leave every later scene `brief`. | wired + targeted-tested; kind acceptance exercised in `368f2886`; full composition night owed |
| 2 | While an act is open AND an eligible real ladder act exists, that act owns the beat: it is drawable, and every non-ladder/non-finish candidate is either excluded or held at zero salience (watcher family visible but not drawable). When `FinishPending` is false a finish is also held at zero salience; the budget's promoted finish is the one finish beat. The manager sees only drawable (`Eligible && Salience > 0`) candidates. Non-act beats do not spend the budget. If no ladder act/finish is available, the open encounter must still not fall through to world/social beats: only a designed watcher transition or D-284's route-out is legal; otherwise selection fails `DRAMA-SEL-002`. | `StoryletSelector.ApplyLadderOwnsTheOpenAct` (D-363/D-364); `StoryletSelector.EnforceOpenEncounterHasAction` (D-372); `AgentDirector.Decide` (drawable candidates only); `DramaStepOrchestrator.ActsLandedInKind` (D-245/D-299) | `EscalationIsNeverExcludedTests`; `EncounterRouteTests`; `PostCrossingFactsTests`; `WatcherFollowReservationTests.AnEligibleLadderAct_OwnsTheBeat_AndTheFollowDoesNotReplaceIt`; `AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen`; `SceneActBudgetTests` | A frame/display/world/watcher-catch-up beat cannot replace a budgeted act; a non-act sharing the scene does not spend two act units; there is never a no-act/world-beat fallback inside the open encounter. | wired + targeted-tested; night `6064da8e` motivated the D-364 ordering, `a83efe65` motivated D-372, post-fix acceptance owed |
| 3 | A landed act writes `act-in-progress`; a finish/escalation/close supersedes it; the contract suppresses the "one act" contradiction and carries continuity. | `ActContinuity`; `ContractBuilder` (D-142) | `D142ActSituationTests`; `D142ActRecordIntegrationTests` | The next beat continues/escalates the same physical act; no second act starts inside it. | wired; unit covered, real-pack integration has a known fixture blocker (below) |
| 4 | The act budget promotes/reserves the first eligible matching finish; it never makes an ineligible finish eligible. | `StoryletSelector.ApplyFinishReservation`; `FinishPending` derivation in `DramaStepOrchestrator.SceneBudget` | `FinishReservationTests`; `D142EligibilityAuditTests` | With `finishAllowed`, budget spent, and no HIS finish for the scene, the beat is reserved; a HER in-act finish is not HIS terminal finish. | wired + targeted-tested; night per kind owed |
| 5 | After the finish, resolve precedes return; the return follows the resolved residue, not the party. | `StoryletSelector.ApplyFinishResolveReservation`, `ApplyFinishReturnReservation`; `SceneSelectionContext.FinishUnresolved` / `FinishReturnPending` | `NonTerminalFinishTests`; `FinishSystemS1Tests`; `SceneThreadTests.AFinishResolveBeat_SurvivesALiveEscalationThread_AndIsReserved` | The beat after his finish is the cleanup/resolve; the next is the return; a HER in-act finish does not end the encounter. | wired; targeted coverage exists but a single composed cross-stage assertion is still owed |
| 6 | A concealed watcher is released only at the encounter's `scene-close`, and only to the latest place the wife saw him. No sighting means no invented destination and no release. | `Journal.WatcherReturn`; `StateCommitter` stage after the watcher pass (D-322/D-356) | `WatcherReturnTests`; `WatcherPovContractTests` returning knowledge | Watch → HER in-act finish → still concealed; his finish/scene-close → released/moved; the return is his knowing performance while she does not know. | wired + targeted-tested; night acceptance owed |

## 1. The scene kind and the slip

**Invariant.** The kind is re-derived every beat by precedence: `brief → private → facade → open`; the concealed third party is
not a visible audience, and a physical `aftermath {kind: return}` (or `returned-composed`) ends the slip. `[code]`

**Code.** `DreamGenClone.Domain/RolePlay/Drama/Director/ActSituationDerivation.cs`:

- `Derive` supplies the exhaustive kind, `open` as the complement, never a cached kind.
- `Facts` reads the visible cast, not the concealed husband, for `NobodyElsePresent`/`HusbandPresent` (D-317).
- `PairAlone` reads the pair's belief: a concealed watcher does not make them "exposed".
- `SlipIsLive` reads the newest slip/return fact, so a later slip re-opens it (D-291).

**Tests.** `D142ActSituationTests` covers precedence, the visible-cast reading, `PairAlone`, and
`TheReturn_EndsTheSlip_EvenWithoutTheComposure`. `[code]`

**Night claim.** A brief does not permanently overwrite a private/facade later. The night must show the kind changing when the
facts change. **Status:** targeted; the full ordered night chain is not one unit.

## 2. The open encounter owns the beat, and the budget counts acts

**Invariant.** While `OpenActCode` is set and at least one eligible real ladder act exists, `ApplyLadderOwnsTheOpenAct`
runs before the watcher trail/follow/response reservations and returns that the act owns the beat. The candidate
handling is:

- a real rung act stays drawable;
- a finish stays drawable only when the budget has actually set `FinishPending`; otherwise its salience is zero, so it
  cannot replace an available act in the ordinary draw (session `6064da8e` step 9, where a drawable
  `finish.manual.him` took `act.continue`'s beat);
- the watcher `watch.*` and `conceal.watcher.*` families stay **eligible in the report** for D-363's contract, but are
  held at zero salience so a standalone follow/watch beat cannot spend the pair's act budget (D-364);
- every other candidate is excluded with `encounter:the-open-act-owns-the-beat`.

`AgentDirector` reads the same contract: a candidate is a manager candidate only when it is `Eligible` **and**
`Salience > 0`. Without that, the manager sees the report's eligible-but-suppressed follow, proposes it, and the
pin-is-law path commits it even though the selector suppressed it (`6064da8e` step 9 was exactly this). The watcher's
sight/response belongs on the real act's covert/private positions (D-316/P5), not on a second standalone watcher beat.

This is the **single rule** that supersedes the per-family patches: display (D-334) and frame (D-357) remain as narrower
reasons/diagnostics, while D-363 is the general ownership rule. `[code: StoryletSelector.cs; AgentDirector.cs]`

**Boundary — no empty-encounter fallback (D-372, 2026-12-14).** If no eligible real ladder act exists, the ownership
pass returns false, but an open encounter may **not** fall through to a world/social beat. The legal continuations are
the already-designed transitions: the watcher's own follow/response, D-284's one reserved route-out while it is the
only non-ineligible candidate, and the terminal finish's resolve/return chain. A relocation candidate is exempt only
**when D-284 actually reserved it** (every other candidate carries `scene:route-out`); an ordinary relocation while the
budget is unspent is not a route. Otherwise `StoryletSelector.EnforceOpenEncounterHasAction` raises
`DRAMA-SEL-002` with `encounter:no-act-or-finish` and the eligibility report. This is deliberately a loud failure: the
state that caused zero acts is the bug, not a licence to invent a beat. "The open encounter owns every beat" means every
beat until a designed route or the terminal cleanup exits it. `[code]`

**The state that made the ladder empty is fixed at its cause (D-372).** HER in-act finish is not the encounter's
terminal finish (`FinishTerminal.IsInAct`). `PostCrossing.Release` reads only terminal finish facts, so her in-act
climax does not apply the D-283 release and cannot drain the pair into a state where D-361 ascent, the higher acts,
and `finish.him` are all ineligible. In `a83efe65` step 10 the wrong release changed her arousal `47.31 -> 32.96` and
his `35.73 -> 7.00`; step 11 then had no ladder act/finish and `world.movement.husband-cards` took the beat. The
terminal finish path remains unchanged, and the historical working path `a2686db1` (HER in-act grind -> finish.him ->
resolve) is the regression oracle. `[journal/code]`

**Tests.** `PostCrossingFactsTests.TheRelease_IgnoresHerInActClimax_SoTheOpenEncounterDoesNotCollapse`,
`TheRelease_StillReleasesOnATerminalFinish`;
`EscalationIsNeverExcludedTests.AnOpenAct_WithNoEligibleLadderBeat_OrFinish_FailsExplicitly`;
`EncounterRouteTests.AnUnspentOpenEncounter_WithNoActOrFinish_AndNoRoute_FailsExplicitly`,
`AFacadeWhoseCoverAdmitsNoFinishableAct_TakesTheRoute`,
`ASceneWithNoFinishableAct_ReservesTheRoute_AndNamesTheExclusion`;
`NonTerminalFinishTests` remains the proof that HER in-act finish does not open the resolve chain.

**Budget.** `ActsLandedInKind` counts distinct act-producing **step indices** in the current kind/scene, so a world frame,
an observer watch, or two rung facts on one planned act do not spend two act beats. The narrative `BeatNumber` still
counts every commit. `[code: D-245, D-299, D-363 budget correction in DramaStepOrchestrator.cs]`
`[journal: session 2f921cd8 steps 7-8 motivated D-245; session 093d0854 steps 12-15 wrote engine+prose rungs on one step]`

**The identity survives the beat, not the other way around (D-366, 2026-12-14).** The encounter's identity is the
session's wife/other pair, not the selected storylet's role bindings. A world beat must never reset an open scene:
`BuildSceneBrief` now goes through `EncounterPrincipalsForBrief`, which reads the open pair from committed facts, then
the co-located/other fallback when no scene is open. Session `020dc906` step 13 (`world.movement.stays-in-conversation`,
husband-only binding) reset an open scene to scene 0/beat 1 and there was no `scene-close`; that reset was the reason the
budget caught only 4 acts and no finish/return could follow. Regression:
`SceneActBudgetTests.AWorldBeat_DoesNotResetThePairsOpenScene_AndBudget`. `[code/journal/test]`

**The identity and the budget survive the world beat (D-366, D-368, 2026-12-14).**
`BuildSceneBrief` resolves the wife/other pair from committed facts, not the selected beat's bindings (D-366), and
`SceneBudget` resolves the open encounter's kind/budget/act count from its **scene-open `loc`**, not the interrupting
beat's place (D-368). Both selection and the brief consume that one frame. A world beat in another room therefore
cannot turn the den's open `brief`/8 into `private`/2 while there is no `scene-close` ([code/journal: `668beaf9`
steps 15-16]; regressions `SceneActBudgetTests.AWorldBeat_DoesNotResetThePairsOpenScene_AndBudget`,
`AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation`, and
`SceneBriefBuilderTests.AnInterruptBeat_UsesTheOpenEncountersBudgetAndKind_NotItsOwnPlace`). The brief's
`BudgetMin`/`BudgetMax`/`BeatsRemaining` are the same encounter budget, so it cannot print "up to 2" beside "7 left".

**The encounter opens only on a real earned rung (D-367).** D-161 injects open-commitment clauses into the writer's
contract; `DramaStepOrchestrator.RungOwnedClauses` removes exactly those injected clauses from the list given to
`RungEarned`. A missed appointment can no longer turn a staged act into an `intimacy-attempt` with `scene:0`, while a
missed authored act/frame clause still withholds the rung. The budget is also journalled on every open-scene beat
(including a theme-reserved beat), so the plan no longer reads `budget: null` throughout the acts.
`[code/test: RungEarnedTests.AnInjectedCommitmentClause_DoesNotVetoTheActRung_ButARealActClauseStillDoes; D142ActSituationTests.AnUnspentBudget_IsStillRecordedOnThePlan]`

**The shared page is the act's page (D-369).** The open encounter owns the beat only if the page the positions answer
is the scene that was actually rendered. `4237d9ec` step 9 had a valid `act.hand-brush` scene in the LLM call but a
`null` committed scene: the reply was untagged prose, the client returned `ParseFailed`, and the old D-259 recovery
handled only `Rendered`. Positions were given no scene and replayed the previous beat. `RepairLoop.UntaggedSceneText`
now recovers only a parser failure whose errors are exactly CH-001/CH-004 with no tag character, and the page enters
`sceneSoFar` before position calls. A malformed/mixed-tag reply keeps the empty-scene path. Tests:
`RepairLoopTests.Run_UntaggedSceneProse_IsKeptAndGivenToPositions`,
`Run_SceneWithMalformedTags_StaysEmpty`,
`Run_SceneRenderDoesNotParse_LeavesThePositionPublicAlone`. A fresh night must show the boundary from step 8's
`act.gaze` into step 9's hand-brush prose, not the wine-glass beat. `[code/journal/test]`

**A silent act's stop owns the prose, and only the parser owns channel format (D-371).** Two invariants work
together. (1) A stop clause such as `act.gaze`'s "before either of them speaks" supersedes the generic scene
interaction/attribution rules: the prompt must not ask for dialogue in the same beat that forbids it. (2) The model
verifier runs only after the deterministic parser accepted every channel, so its `Format` verdict is never a real
channel failure; it is discarded before repair/policy, while a real parser failure still fails `DRAMA-FMT-001`
before the model is called. Session `a83efe65` step 8 had both a true speech-commit violation and a false
model-format verdict. Tests: `RepairLoopTests.Run_ModelFormatClaimOnParsedRender_IsDiscarded_NotRejected`,
`Run_ChannelFormatRejected_RejectsWithDramaFmt001AndNoRender`,
`DramaScenePromptBuilderTests.Build_AStopBeforeSpeech_OverridesTheGenericDialogueRules`,
`DramaVerifierClientTests.ThePrompt_DoesNotTreatDialoguePunctuationAsChannelFormat`. `[code/journal/test]`

**A supplied hidden vantage is inside the watcher's view (D-370).** The concealed position's `LOCATION` section
carries the place's authored `VoyeurDescription` as a **"Hidden vantage OF THIS ROOM"**: what the watcher can
reach and see from the current place, entered during the beat, not a separate place already occupied. The verifier
receives that same section as `perceivedContext` and must treat it as in-view knowledge. Session `90ce0319` step 7
(`conceal.watcher.trail`) was failed four times for using the access panel and baseboard gap that were in both the
writer prompt and the verifier's own context; the bare old label "Your hidden vantage" had made the utility room
look like a second place. Non-voyeurs still get no vantage paragraph. Tests:
`DramaPromptBuilderTests.Build_VoyeurProfileFlag_GetsTheCurrentRoomsHiddenVantage`,
`Build_NonVoyeurProfileFlag_DoesNotGetTheHiddenVantage`,
`DramaVerifierClientTests.ThePrompt_TreatsTheSuppliedHiddenVantageAsInsideThePositionsView`. `[code/journal/test]`

**The shared scene is event continuity, not the watcher's sightline (D-375).** D-370 made the supplied hidden
vantage valid input, but `conceal.watcher.trail` still failed `knowledgeOutsideView` in `930219cc` step 7: the writer's
repair prompt carried the full close-up scene, including Dean finding Becky's sleeve and her arms loosening, while the
verifier's `perceivedContext` supplied only the floor-level strip: the sofa edge, feet, movement and voices. The
elleptical repair rule for the 180-340 covert target made the model fill the passage from the shared scene's camera
view, which is not the watcher's view. The first-pass `SCENE SO FAR` block had the same defect. **The invariant:**
the shared scene is authoritative for **what happened**, never for **what the concealed watcher can see or hear**.
The hidden vantage is the only source of his sensory detail. The block is removed and re-appended on each repair so
the current vantage-specific instruction survives every attempt. The ordinary position path is unchanged. Tests:
`TheSceneSoFarSection_ForAWatcher_IsNotSensoryEvidence`,
`TheSceneOnThePageSection_ForAWatcher_KeepsTheCloseUpSceneOutOfHisSightline`,
`TheWatchersVantage_IsStatedFirst_AndBoundsTheSight`,
`AWatcherCovert_UnderItsFloor_IsAStyleDeviation` (the floor never licenses close-up detail).
`[code/journal/test]`

**The active budget source (D-226).** `SceneBudget` uses
`OpportunityActBudget(...) ?? situation.ActBudget`. The active budget is the opportunity window's authored mapping:
Brief=2, Some=4, Long=8, Open=8; the `ActSituation` row is used only when no place/environment/dyad window resolves.
Session `020dc906` had `den=long`, party environment=`long`, dyad opportunity=50 -> Long, so the top-level
`brief.actBudget=8` was correct; `brief.situation.actBudget=2` was the fallback row, not the active budget, and no
fallback was executing. `[code/journal]`

**Tests.**

- `EscalationIsNeverExcludedTests.AnOpenAct_ExcludesTheDisplayFamily_TheWholeNonLadderPool` — the display and ordinary pool
  are excluded while the act remains eligible.
- `EscalationIsNeverExcludedTests.AnOpenAct_KeepsTheWatcherFamily_AndExcludesTheRestOfThePool` — the watcher family is not
  stamped with the D-363 failure; `facilitate.look-away` is.
- `EscalationIsNeverExcludedTests.AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` — real authored content
  proves the state after HER in-act finish still offers a real act/finish (at the `4c` state, `finish.him`), not a world
  beat and not a hard stop.
- `EscalationIsNeverExcludedTests.AnOpenAct_WithNoEligibleLadderBeat_OrFinish_FailsExplicitly` — no world/social
  fallback when the open ladder is empty (D-372).
- `EncounterRouteTests` — D-284's spent-scene route-out remains legal; an unspent no-act/no-finish state fails loudly
  (D-372).
- `EscalationIsNeverExcludedTests.NoOpenAct_TheOrdinaryPoolIsNotExcluded`.
- `WatcherFollowReservationTests.AnEligibleLadderAct_OwnsTheBeat_AndTheFollowDoesNotReplaceIt` — the acted beat is
  `act.continue`, not `conceal.watcher.follow`, while the follow stays eligible but at zero salience and the premature
  finish is not drawable.
- `AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen` — the manager cannot propose
  a zero-salience suppression, so the pin cannot bypass the selector's ownership.
- `SceneActBudgetTests.AFacadeBudget_DoesNotSpendTheOpenKindsActs`.
- `DirectedSelectionIgnitionTests.AReSelection_KeepsTheBaselinesBudgetRecord` — a manager re-selection keeps the
  baseline budget record instead of committing `budget: null`.
- `StateCommitterTests.Commit_AnAuthoredMoveToIsInTheWorkingMap_BeforeProsePlacementIntegrity` — authored `move_to`
  updates the working map before prose integrity, so a `moved` prose fact cannot strand the watcher out of the pair's
  place.

**Night claim.** No display/frame/facilitator/watcher-catch-up/premature-finish interposes while a real ladder act is
eligible; a non-act sharing the scene leaves `actsLanded` unchanged. **Status:** targeted-tested; post-D-364 night owed.
`[journal: 6064da8e steps 6-9]`

## 3. The open act is the same act, and its record is the truth

**Invariant.** A landed act writes `act-in-progress {a,b,code,what,started,scene}`. An escalation appends `act-closed
{how: escalated}` then opens the new act; a finish ends it `finished`; a scene close ends it `scene-closed`/`separated`.
The latest `intimacy-step` is the fallback open record (D-358) **only while the pair's current scene is open and the rung
is stamped with that scene**. Once `scene-close` is written, the fallback is disabled: a historical rung can never
re-open an act after the encounter ended. `[code: ActContinuity.CurrentOpenScene]`

**Code.**

- `DreamGenClone.Domain/RolePlay/Drama/Director/ActContinuity.cs` — `Open`, `Effects`, `SceneClosedEffect`.
- `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs` — while an act is open and the beat is an act beat, the
  exact `OneActClause` / `NewActProhibition` are removed; `ContinuityClause` replaces them for the pair, and the husband's
  position gets the non-naming clause (D-142 §3/§8). A non-act beat gets `OpenActAroundClause`, so a frame/display/world beat
  cannot reset the pair to before/after the act (D-357).

**Tests.**

- `D142ActSituationTests.OpenAct_SuppressesTheOneActClause_AndReplacesIt`.
- `D142ActSituationTests.HusbandPosition_NeverReceivesTheNamedAct`.
- `D142ActSituationTests.AnActThatLandedWithoutItsInProgressFact_IsStillTheOpenAct` (D-358).
- `D142ActSituationTests.AnExplicitClose_IsNotResurrectedByTheRungFallback` (the `scene-close` guard).
- `SceneActBudgetTests.ABudgetCountsAPlannedActOnce_EvenWhenTheStepCarriesTwoRungs` (distinct step count).
- `SceneBoundaryTests.AnInActFinish_DoesNotCloseTheScene_ButATerminalFinishDoes` (Ruling A shared lifecycle).
- `D142ActRecordIntegrationTests` covers the real pack path but is currently blocked by a pre-existing missing `hallway`
  prologue location fixture (`DRAMA-CFG-002`), reported separately; it is not a pass in this run.

**Night claim.** Every next act beat continues the physical record until it is closed; the couple does not reset. **Status:**
unit covered; real-pack/nightly composition acceptance remains.

## 4. The budget promotes an eligible finish; it never invents one

**Invariant.** `FinishPending` is true only when:

```text
scene kind finishAllowed AND actBudget > 0 AND actsLanded >= actBudget
AND no HIS finish exists in this scene
```

`[code: DramaStepOrchestrator.SceneBudget]` When true, `ApplyFinishReservation` filters to the eligible finish(es) matching
the open act and `finish:reserved-for-the-encounter` excludes the rest. `[code: StoryletSelector.ApplyFinishReservation]`

**Eligibility stays authoritative.** The budget cannot override the act code, willingness, arousal/thrill, recovery,
boundary/refusal or per-variant gates. If no matching finish is eligible, the declared path is close/return without a finish;
the acceptance is **first eligible beat**, not "every encounter has a finish". `[spec: D142 §4/§11]`
`[code: D142ActSituationTests / D142 eligibility audit]`

**Tests.**

- `FinishReservationTests.ABudgetSpentScene_ReservesTheBeatForHisFinish`.
- `FinishReservationTests.WithoutTheReservation_TheBeatIsAnOrdinaryDraw`.
- `FinishReservationTests.HerPeak_IsNotTheReservedFinish` — HER climax is not the reserved terminal ending.
- `FinishReservationTests.AReservedEnding_IsNotExcludedByAlternation`.
- `D142EligibilityAuditTests` proves no-finish-with-no-eligibility is an accepted explicit state.

**Night claim.** The first eligible matching finish lands; if none is eligible, the night records the honest no-finish path
rather than an ineligible finish or a stalled encounter. **Status:** targeted-tested; night per kind owed.

## 5. Resolve, then return

**Invariant.** `SceneSelectionContext.For` derives two distinct post-finish states:

- `FinishUnresolved` — a finish landed and no resolve exists; `ApplyFinishResolveReservation` reserves the
  `content:finish-resolve` beat.
- `FinishReturnPending` — the resolve landed and the return has not; `ApplyFinishReturnReservation` reserves the
  `content:finish-return` beat. `[code]`

A HER in-act finish writes a finish but does not set `FinishUnresolved` unless it is the terminal scene finish;
`NonTerminalFinishTests` pins the in-act distinction together with `WatcherReturnTests`' scene-close rule. `[code]`

**Tests.** `NonTerminalFinishTests`, `FinishSystemS1Tests`, `ReturnToTheHusbandTests`, and
`SceneThreadTests.AFinishResolveBeat_SurvivesALiveEscalationThread_AndIsReserved`. `[code]`

**Remaining proof gap (explicit, not hidden).** These tests cover each mechanism, but there is not one composed assertion
named "finish → resolve → return" with the same state carried through both flags. **Next test:** an orchestrator/selector
composition fixture carrying one state from the terminal finish through resolve and then return. `[code/inference: the
named classes do not contain that single composition]`

**Night claim.** The residue (cleanup) and the composed return to the ordinary surface follow the finish in that order;
the party does not resume in between. **Status:** wired + unit covered; composed test and night owed.

## 6. The watcher returns at the end, to where she believes he is

**Invariant.** `WatcherReturn.Decide` requires, in order:

1. a `scene-close` in this step's new facts (D-356) — a HER in-act `finish` is not the encounter end;
2. the husband still concealed after those facts;
3. the wife's newest `seen` fact for him, from which the return place is read (D-322). `[code]`

If no sighting survives, the plan has **no place and no release** and the caller journals `watcher-return-skipped`; it never
invents a destination. If a place is found, the release is `concealed {agent, cover: none}` (Private) and the move is to
that place, applied after the watcher's response so the response was decided while concealed. The return runs in the
**Stage 6a prelude**, after `SceneBoundary.Apply` has written `scene-close`; the earlier 2d-bis placement ran before the
boundary and could never see the close it requires. The release's post-crossing location reading uses the pre-return
map, so the husband's alibi move is not misread as separation. `[code: StateCommitter]`

The return prose is not the no-watcher prose: D-322's `HusbandKnowsReturnClause` on the husband's return position states
that he knows what he watched and performs the ordinary surface; the prohibition keeps her from knowing he knows.
The watched-act memory (`WatchedActsFor`, D-325) gives him the same history on later positions. `[code]`

**Tests.**

- `WatcherReturnTests.AFinishWithAConcealedWatcher_ReleasesHimAndMovesHimToTheSeenPlace`.
- `WatcherReturnTests.AnInActFinish_WithoutASceneClose_DoesNotReturn`.
- `WatcherReturnTests.WithoutASightingTheEngineDoesNotInventAPlace`.
- `WatcherReturnTests.AWatcherWhoIsNotConcealed_HasNothingToReturnFrom`.
- `WatcherPovContractTests` for the knowing-return and watched-act clauses on his position only.

**Night claim.** Her in-act finish leaves him in the dark; `scene-close` sends him back to her believed place before the
return beat; she never learns he was there. **Status:** targeted-tested; real night owed.

## Cross-cutting acceptance checklist

- [ ] one night's kind transitions recorded (invariant 1)
- [ ] no non-ladder beat while an open act has an eligible ladder beat; no act-budget spent by a non-act (invariant 2)
- [ ] no one-act contradiction on an open-act beat; the same act continues until its record closes (invariant 3)
- [ ] first eligible matching finish; no finish named when none is eligible (invariant 4)
- [ ] resolve then return, in that order, with HER in-act finish not ending the encounter (invariant 5)
- [ ] watcher release only on `scene-close`, to the believed place, with the no-sighting skip intact (invariant 6)

## Implementation notes / known limits

- **No production behavior is changed by this document.** The underlying mechanisms exist; this page makes their composition
  and the gaps checkable.
- **D-334 and D-357 are not separate ownership rules any more.** They are the specific display/frame exclusions and their
  diagnostics; D-363 is the general open-act rule. This page must not reintroduce a per-family patch when a composition
  failure appears.
- **Known unrelated targeted-test baselines at 2026-12-14:** `EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`
  fails with `facade:no-cover` and `theme:reserved:public-facade`; `D142ActRecordIntegrationTests` fails before its
  assertions because the fixture prologue opens at `hallway`, which the setup does not declare; and
  `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` expects the retired hard-veto behavior and
  fails alongside `EncounterPhaseTests` in the existing `tmp/test13.log`/`tmp/test14.log` baseline. None is caused by
  this lifecycle fix; they are reported separately, not silently absorbed. The 2026-12-14 lifecycle-focused union
  (below) excludes the broad manager-old-contract class and is green except the known theme baseline.
- **The 2026-12-14 lifecycle correction is targeted-tested:** the focused union (`WatcherFollowReservationTests`,
  `WatcherResponseReservationTests`, `WatcherTrailTests`, `EscalationIsNeverExcludedTests`,
  `DirectedSelectionIgnitionTests`, `StateCommitterTests`, `SceneActBudgetTests`, `FinishReservationTests`,
  `NonTerminalFinishTests`, `D142ActSituationTests`, `WatcherReturnTests`) is **83 passed / 1 failed / 1 pre-existing
  skip**; the one failure is the documented theme baseline. The new manager-drawable test
  `AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen` passes **1/1**. The build is
  **0 errors** (220 existing warnings).
- **The 2026-12-13 lifecycle correction is targeted-tested:** the affected union (`SceneBoundaryTests`,
  `D142ActSituationTests`, `SceneActBudgetTests`, `StateCommitterTests`, `WatcherReturnTests`, `NonTerminalFinishTests`,
  `FinishReservationTests`) is **78 passed / 0 failed / 1 pre-existing skip**. The watcher integration cases are
  `StateCommitterTests.AClosedEncounter_ReleasesTheConcealedWatcherAndMovesHimToTheWifesBelievedPlace` and
  `AClosedEncounter_WithoutASurvivingWifeSighting_DoesNotInventAWatcherReturn`.
- **Night policy:** the harness is opt-in and one session (`--runs 1`). A row becomes night-proven only when the session id,
  the beats, and the observed sequence are recorded here or in the backlog item and verification log.

## Cross-references

- `DRAMA-ENGINE-INTENT.md` — the encounter as the goal; the manager's pick; gates are routes.
- `D142-ACT-IN-PROGRESS-SPEC.md` — scene kinds, act budget, promotion vs eligibility, open-act records.
- `FINISH-SYSTEM-DESIGN.md` — finish, resolve, return and their boundaries.
- `WATCHER-HUSBAND-PATH-PLAN.md` / `D316-WATCHER-POV-HANDOFF.md` / `WATCHER-POV-COVERT-CHANNEL-DESIGN.md` — conceal, POV,
  the watcher's belief/knowledge, and return.
- `DECISIONS.md` — D-245, D-322, D-356, D-358, D-363 and the append-only history.
- `HOLISTIC-STATE-2026-11-29.md` §2/§4 — the index rows point here.
- `VERIFICATION-LOG.md` — the targeted run evidence for this contract.

## 2026-12-14 addendum ? the dynamic ladder and the watcher sightline (D-374/D-375)

**The ladder.** The encounter is not an exact-code ascent and not a rigid beat list. Same-band acts are lateral
(oral him/oral her; lap/behind/bend/prone); higher bands remain legal when the live state admits them (D-226); lower
bands are refused (D-361). The authored top rung (`8g`) is the ladder's end: no further act is a valid continuation,
even when the scene budget has units left. `SceneBudget` promotes the finish at `8g` exactly as it does on a spent
budget, and the ordinary finish eligibility still decides which finish (if any) can play. This is the "no acts available"
fix together with D-372's state-preserving in-act release: the answer is a legal act, a finish, or a designed route out
? never a world beat, and never an invented fallback act.

**The watcher's sightline.** The shared scene is event continuity only for the concealed watcher; his hidden `vantage`
is the only source of his sensory detail. A close-up action, sleeve, face, expression, mouth or word that appears on
the shared page is not known to him unless his vantage supplies it. The 180-340 covert target never authorizes
importing those details. This is the prompt-side half of the verifier's existing `knowledgeOutsideView` rule; the
verifier stays strict.

**Targeted union (D-374/D-375):** **145 passed / 0 failed** excluding the pre-existing ALiveThemeReservation baseline; the full union is 145/1. The night acceptance is one fresh non-harness session on
the republished build: lateral/top-rung finishing on every path, the watcher finish not blocked by his own concealment,
and a watcher POV that stays inside its supplied vantage.
