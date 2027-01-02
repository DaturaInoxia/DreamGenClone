# The night's six invariants — the encounter contract

**Status: landed as the implementation contract, 2026-12-13.** This page is the ordered checklist the night is measured against.
It is not evidence. Every row cites the code and tests that own the claim; a night is cited separately when one has actually
observed it. Where this page and a newer session disagree, the session wins and this page is corrected in the same pass.

**Tags:** `[code]` read in the implementation, `[journal]` queried from a session/journal, `[inference]` not yet verified.

## How to read this page

The night's acceptance shape is:

> warm-up / approach → independently chosen public-covered or private opportunity → admitted encounter acts →
> configured finish or non-finish ending → applicable resolve / return → composed surface.
> `[spec: DRAMA-ENGINE-INTENT.md §"Encounter routes are independent"; D-628 implementation handoff]`

The variants share the existing encounter lifecycle, not a mandatory route chain. Neutral cover may end without
an encounter; private commitment and slip-away remain independent. Public-covered contact does not require a
private slip or husband follow/hide. A physically present public observer has bounded private prose alongside
the pair action, including a resolved missed meaning. The **concealed watcher path**, when actually chosen, adds
his justified POV/private reaction, including non-encounter preludes; neither lane manufactures discovery.
At the applicable ending, a **rendered** `conceal.watcher.return` takes the concealed watcher back to the place his
wife believes he is, before her return. His watching never spends an act, and the return release is only the
`watcher-returned` marker written by that rendered beat (D-378, superseding D-376). If no sighting of him survives,
he is not moved and is not released — an explicit skip, never a guess. `[spec: operator's 2026-12-13 acceptance
definition; code: `WatcherReturn`, `StoryletSelector`]

[code] D-628 regression correction: passive watchful observation does not release concealment.
`husband.hears-something` requires the concrete pair's open act and authored audible path; public cover does not
manufacture a private trail. Actual facilitator/interrupt/confrontation actions retain their agency and open-action
cleanup even when tagged watchful; the director and committer share the classifier.
The D-628 handoff records **382/382** focused consumer proofs and source manifest
2.0.56; the operator's new session remains acceptance. This amends the old private-only/finish-only reading above,
not the watcher-return integrity or per-act consent rules.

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

**D-527 room-boundary graph integrity.** `[code]` `SceneBoundary.PairCoverZone` requires the authored cover list
after `RoomGraph.IsComplete`; an absent graph is not proof of cover and an authored empty list remains valid. The
affected boundary/room/group filter passed 77 tests with three separately failing group-rung tests excluded; night
acceptance remains open.

**D-527 Phase 4 binding rule.** [code] Existing Storylet role slots project to `None`, `Exact1`, ordered `Exact2`, or
`AllCurrent`. Open group candidates bind only the concrete active encounter participants, in scenario-cast order; a
pre-join or otherwise inactive man is never substituted to fill a group role. `EncounterBinderTests`,
`RoleBinderRealGuidTests`, and the couple/world selector compatibility tests pass **18/18**. This is targeted proof, not
night acceptance.

## The six invariants

| # | invariant | production owner | targeted test(s) | night claim | proof state |
|---|---|---|---|---|---|
| 1 | The scene kind is derived per beat from journal facts; the physical return ends the slip. | `ActSituationDerivation` | `D142ActSituationTests` | The same night can be `brief`, `private`, `facade`, or `open`; a return does not leave every later scene `brief`. | wired + targeted-tested; kind acceptance exercised in `368f2886`; full composition night owed |
| 2 | While an act is open AND an eligible real ladder act exists, that act owns the beat: it is drawable, and every non-ladder/non-finish candidate is either excluded or held at zero salience (watcher family visible but not drawable). When `FinishPending` is false a finish is also held at zero salience; the budget's promoted finish is the one finish beat. The manager sees only drawable (`Eligible && Salience > 0`) candidates. Non-act beats do not spend the budget. If no ladder act/finish is available, the open encounter must still not fall through to world/social beats: only a designed watcher transition or D-284's route-out is legal; otherwise selection fails `DRAMA-SEL-002`. | `StoryletSelector.ApplyLadderOwnsTheOpenAct` (D-363/D-364); `StoryletSelector.EnforceOpenEncounterHasAction` (D-372); `AgentDirector.Decide` (drawable candidates only); `DramaStepOrchestrator.ActsLandedInKind` (D-245/D-299) | `EscalationIsNeverExcludedTests`; `EncounterRouteTests`; `PostCrossingFactsTests`; `WatcherFollowReservationTests.AnEligibleLadderAct_OwnsTheBeat_AndTheFollowDoesNotReplaceIt`; `AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen`; `SceneActBudgetTests` | A frame/display/world/watcher-catch-up beat cannot replace a budgeted act; a non-act sharing the scene does not spend two act units; there is never a no-act/world-beat fallback inside the open encounter. | wired + targeted-tested; night `6064da8e` motivated the D-364 ordering, `a83efe65` motivated D-372, post-fix acceptance owed |
| 3 | A landed act writes `act-in-progress`; a finish/escalation/close supersedes it; the contract suppresses the "one act" contradiction and carries continuity. | `ActContinuity`; `ContractBuilder` (D-142) | `D142ActSituationTests`; `D142ActRecordIntegrationTests` | The next beat continues from the prior moment and can continue that act or move to the selected new act, without replaying the previous moment. | wired; targeted continuation tests passed, live acceptance owed; real-pack integration has a known fixture blocker (below) |
| 4 | The act budget promotes/reserves the first eligible matching finish; it never makes an ineligible finish eligible. The open-act ownership pass must preserve that promoted finish's positive salience **before** its general ladder-beat suppression, so `ApplyFinishReservation` and `ApplyFinishAtBudget` can see it. | `StoryletSelector.ApplyLadderOwnsTheOpenAct` (finish-first ordering, D-382); `ApplyFinishReservation`; `FinishPending` derivation in `DramaStepOrchestrator.SceneBudget` | `FinishReservationTests`; `D142EligibilityAuditTests`; `D142ActSituationTests.OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat` | With `finishAllowed`, budget spent, and no HIS finish for the scene, the beat is reserved; a HER in-act finish is not HIS terminal finish. A promoted finish is not zeroed by the open-act pass (`c4d1f1fe` step 10). | wiring fix landed 2026-12-15; targeted proof + night per kind owed |
| 5 | After the finish, resolve precedes return; the return follows the resolved residue, not the party. | `StoryletSelector.ApplyFinishResolveReservation`, `ApplyFinishReturnReservation`; `SceneSelectionContext.FinishUnresolved` / `FinishReturnPending` | `NonTerminalFinishTests`; `FinishSystemS1Tests`; `SceneThreadTests.AFinishResolveBeat_SurvivesALiveEscalationThread_AndIsReserved` | The beat after his finish is the cleanup/resolve; the next is the return; a HER in-act finish does not end the encounter. | wired; targeted coverage exists but a single composed cross-stage assertion is still owed |
| 6 | A concealed watcher watches the finish and resolve, then **renders the walk back** before the wife's return; only the `watcher-returned` marker releases him, and only to the latest place the wife saw him. No sighting means no destination and no return beat. | `Journal.WatcherReturn` (`AwaitingReturn`/marker-only `Decide`); `SceneSelectionContext.WatcherReturnPending`; `StateCommitter` stage 6a-prelude (D-322/D-378) | `WatcherReturnTests`; `ReturnSettleTests`; `StateCommitterTests`; `WatcherPovContractTests`; `DramaPromptBuilderTests` | Watch → HER in-act finish → still concealed; finish + resolve POV → `conceal.watcher.return` → `finishresolve.return`; both return privates know the same finish/residue; she never learns he watched. | wired + targeted-tested; night acceptance owed |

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

**The active budget source (D-379/D-379B, 2026-12-14 — supersedes the D-226 window reading).** `SceneBudget` reads
the open encounter's budget and finish permission from the FROZEN `EncounterFrame` — the per-kind `BudgetPolicyPacket`'s
one persisted selector names one `ActBudgetPolicy` matrix cell, and the opening beat's boundary writes it as the
sibling `encounter-frame` fact (canonical string/numeric args, booleans 0/1; latest frame wins). The D-227
`OpportunityActBudget(...) ?? situation.ActBudget` line is deleted: opportunity never overrides the situation, and the
long-place Brief stays 2. The kind in force for act legality, contracts and `ActsLandedInKind` remains the LIVE
per-beat derivation (design §2B.3). A session with no packet, selector or cell fails `DRAMA-CFG-002`; an open
encounter with no frame fact fails `DRAMA-CFG-003` — no budget default exists. Tests:
`SceneActBudgetTests.AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation` (now Brief 2),
`ALiveKindChange_DoesNotRewriteTheFramesBudgetOrRoute`, `AnOpenEncounterWithoutAFrame_FailsFastWithCfg003`,
`ActBudgetPolicyTableTests`, `EncounterFrameTests`, `SceneBoundaryTests.ThePendingFrame_IsWrittenBesideTheSceneOpen_WithTheBoundarySceneNumber`.
`[code/test]`

**The private route is a selected beat, once (D-379 S2, 2026-12-15).** The open frame's route fields are the one
trigger source (`SceneSelectionContext.Frame`): `ApplyPrivateRouteReservation` reserves the frame's named route
producer (Brief → the `brief.slip-away` family, Private → `world.commit.a-private-room`) only when the frame's
policy or a stuck ladder requires it, ordered after the finish/return/watcher reservations and before D-284; a
committed route appends the successor `encounter-frame` (`RouteDestinationId`/`CurrentLocationId`/`RouteCompletedAtStep`,
every policy field copied) and a completed frame never routes again (`route:completed`), except D-284's terminal
cannot-finish case. A failed or suppressed route leaves the frame unchanged; a retry runs fresh. Occupancy is the
D-317 visible read (`AffairContext.HusbandVisible`): a concealed husband is not an occupant, a visible one still
blocks, all-visible-occupied answers `presence:scene` by name. The acts carry no relocation (the route is the
producers' beat) and the undress gate reads the place, never a bare `slipped-away` fact. Pack `drama-core@1.9.130`.
I-59 distinguishes an ordinary private move before an encounter from its policy route; it must not mint a frame or
avoid missing-id errors for a real route. `DramaStepOrchestratorTests.PlayStep_PreEncounterPrivateRelocation_CommitsMovementWithoutEncounterRoute`
and `PlayStep_OpenEncounterPrivateRoomRoute_PersistsSuccessorFrameWithDurableIdentity` cover the live commit path.
Tests: `PrivateRouteTests` (8), `PrivateRouteFrameTests` (4), `OccupancyTests` (8),
`PrivateRouteContentTests` (8), `ActRelocationTests`, `Phase3FinalBatchTests.
EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects`. `[code/test]`

**D-527 Phase 2 encounter identity and membership revisions.** V2 `scene-open`, `scene-close`, membership, frame, and
speech-mode facts carry the durable `EncounterId`; the selector plan and all frame/speech readers prefer it. Numeric
scene-number lookup is v1 compatibility only and ignores v2 facts. For v2, the latest frame by durable ID is the sole
current-location source—missing frame state is `DRAMA-CFG-003`, never the opening-location fallback. `StateCommitter`
routes v2 committed lifecycle facts through `ActiveEncounterRegistry`; each still-open membership change gets one
successor resolved from the configured `ActBudgetPolicy` cell, with contiguous `MaterialChangeSeq`, unchanged durable
identity, and the same facts-derived `ActsLanded`. Missing or invalid transitions/successors fail as
`DRAMA-CFG-003`; terminal closure has no successor. Tests: `ActiveEncounterRegistryTests`,
`EncounterIdentityGapTests`, `EncounterIdentityTests`, `EncounterFrameTests`, `SceneBoundaryTests`, and
`DramaStepOrchestratorTests`. `[code/test]`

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

**Staging agreement (D-594).** The current act's staging must not contradict its own mechanics; a covered-facade
contact must also remain at the authored cover. `[code: ActStaging.Select, ContractBuilder.FacadeCoverClause;
test: ActStagingTests, SceneFrameContentTests.CoveredManualOnHim_KeepsActStagingAndFacadeCoverInTheSameContract]`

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

**Invariant.** D-378 supersedes the D-376 release-at-resolve trigger. The rendered watcher-return beat is the only
release path:

1. `WatcherReturn.AwaitingReturn` requires a terminal `finish`, its same-step `scene-close`, a later
   `finish-resolved`, continued concealment, and no `watcher-returned` marker — a HER in-act `finish` is not the
   encounter end;
2. `SceneSelectionContext.WatcherReturnPending` makes `conceal.watcher.return` own the beat and holds
   `FinishReturnPending` false, so `finishresolve.return` cannot fire early;
3. the rendered beat uses `believed-place` (the wife's newest `seen`), moves only the husband, and writes
   `watcher-returned {a: husband}`; `WatcherReturn.Decide` releases only on that marker. No sighting means no
   destination and no return beat; nothing is invented. `[code]`

The release is `concealed {agent, cover: none}` (Private). The plan's own movement has already staged the walk in the
same commit, so the commit does not add a second move. The release's post-crossing location reading uses the
pre-return map, so the husband's alibi move is not misread as separation. `[code: StateCommitter]`

The return prose is not the no-watcher prose: D-322's `HusbandKnowsReturnClause` on the husband's return position states
that he knows what he watched and performs the ordinary surface; the prohibition keeps her from knowing he knows.
The watched-act memory (`WatchedActsFor`, D-325) gives him the same history on later positions. `[code]`

**Tests.**

- `WatcherReturnTests.TheFinishStep_DoesNotReleaseTheWatcher_BeforeTheResolve`.
- `WatcherReturnTests.TheResolveStep_DoesNotReleaseHim_UntilTheRenderedReturn` and
  `TheRenderedWatcherReturn_ReleasesHimAndMovesHimToTheSeenPlace`.
- `WatcherReturnTests.AnInActFinish_WithoutATerminalFinishOrResolve_DoesNotReturn`.
- `StateCommitterTests.TheFinishStep_WritesTheClose_ButKeepsTheWatcherConcealedForTheResolve` and
  `TheResolveStep_WaitsForTheRenderedWatcherReturn`; `ReturnSettleTests` for the pending order.
- `WatcherReturnTests.WithoutASightingTheEngineDoesNotInventAPlace`.
- `WatcherReturnTests.AWatcherWhoIsNotConcealed_HasNothingToReturnFrom`.
- `WatcherPovContractTests` for the knowing-return and watched-act clauses on his position only.

**Night claim.** Her in-act finish leaves him in the dark; he watches the terminal finish and the resolve; a rendered
watcher-return beat takes him back to her believed place; then `finishresolve.return` plays with both privates aware.
She never learns he was there. **Status:**
targeted-tested; real night owed.

## Cross-cutting acceptance checklist

- [ ] one night's kind transitions recorded (invariant 1)
- [ ] no non-ladder beat while an open act has an eligible ladder beat; no act-budget spent by a non-act (invariant 2)
- [ ] no one-act contradiction on an open-act beat; the same act continues until its record closes (invariant 3)
- [ ] first eligible matching finish; no finish named when none is eligible (invariant 4)
- [ ] resolve then return, in that order, with HER in-act finish not ending the encounter (invariant 5)
- [ ] watcher POV on acts + finish + resolve; the rendered `conceal.watcher.return` runs after `finish-resolved`,
  then `finishresolve.return`; release happens only on `watcher-returned`, to the believed place, with the no-sighting
  skip intact (invariant 6)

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
  `FinishReservationTests`) is **78 passed / 0 failed / 1 pre-existing skip**. **D-376 (2026-12-14)** superseded the watcher
  integration names/behavior: `TheFinishStep_WritesTheClose_ButKeepsTheWatcherConcealedForTheResolve`,
  `TheResolveStep_ReleasesTheConcealedWatcherAndMovesHimToTheWifesBelievedPlace`, and
  `AClosedEncounter_WithoutASurvivingWifeSighting_DoesNotInventAWatcherReturn`; lifecycle **89/0/1**.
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

## 2026-12-14 addendum ? the watcher watches the finish and the resolve (D-376)

**The order.** `finish -> resolve -> finishresolve.return`. The watcher gets concealed POV on the terminal finish and
the resolve, just as he does on the acts. The return beat comes after he has hurried back, so it is excluded from the
watcher POV.

**The release.** `WatcherReturn.Decide` now requires (1) `finish-resolved` in the current step, (2) a terminal `finish`
and (3) the `scene-close` already in prior state. The prior D-356 implementation released on the finish step's
`scene-close`; because the terminal finish writes that close immediately, the watcher was moved before the resolve
(session `930219cc` steps 14-15). The new rule keeps him concealed through finish/resolve and releases him at the end
of the resolve, in time for the wife's return.

**The POVs.** `WatcherPov.IsEncounterBeat` recognizes `finish-renderer` and `content:finish-resolve`; the real
`finish.him` payload authors only stat effects (the orchestrator writes the finish), and resolve writes
`finish-resolved`. `content:finish-return` is excluded. The pair's finish/resolve/return selection is unchanged.

**Targeted union:** lifecycle **89 passed / 0 failed / 1 pre-existing skip**; broader watcher/finish **187 passed /
1 failed** (the pre-existing theme baseline). Acceptance is a fresh non-harness session on the republished build.

## 2026-12-15 addendum � the watcher's return is rendered and knows (D-378)

**The order.** `finish -> resolve -> conceal.watcher.return -> finishresolve.return`. D-376's release-at-resolve is
superseded. `WatcherReturn.AwaitingReturn` is the single waiting predicate: terminal finish + same-step `scene-close`
+ `finish-resolved` + still concealed + no `watcher-returned`. `SceneSelectionContext.WatcherReturnPending` reserves
`conceal.watcher.return`; `FinishReturnPending` remains false until the marker exists. A watcher path without a
rendered return cannot reach the wife's return by a silent state move. The non-watcher order remains
`finish -> resolve -> finishresolve.return`. [code]

**The visible return.** `conceal.watcher.return` uses the `believed-place` relocation policy (the wife's latest
`seen`), moves only the husband, stages the walk and composes him, and writes `watcher-returned {a: husband}`.
`WatcherReturn.Decide` releases only on that marker; the commit does not duplicate the plan's move. No sighting means
no destination and no return beat, not an invented place. [code]

**The private is not accidental discovery.** Ordinary `Scene` position prompts still omit the shared `MustInclude`
(D-179), but `BeatContract.PrivateDirectives` carries actor-owned directives. The returning husband receives his
knowledge, watched acts, finish/resolve recall and deliberate pretence. The wife receives the physical residue from
the same `FinishMemory` (`finish {place, act}` + `finish-resolved {how}`). The return private target is 80-180 words
and 3-6 sentences; accidental-discovery framing is a violation of the contract, not a substitute for knowledge.
[code]

**Tests.** Current rebuilt-binary results: the D-378 core union is **91 passed / 0 failed / 1 pre-existing skip**;
the extended watcher/finish union is **107 passed / 0 failed**. The earlier `113/0/1` figure was stale `--no-build`
output and is not the current proof. Pack `drama-core@1.9.128` (880 entries, hash `41ad4117...`). Acceptance is one
fresh non-harness session on the republished build showing the visible return and the two aware privates;
`a0ea005b` is evidence only. No publish/restart, seed, harness, or new session was performed for this documentation
update.


## 2026-12-15 addendum - start-rung preference and state-aware exposure (D-379 S3; source + targeted tests, night owed)

**Invariant 2** now also carries the exposure half: an exposed act (the undress act and the window-gated ladder) is
judged on its own authored exposure requirement against the LIVE place's undress cap lifted by visible occupancy/cover
(a concealed watcher is not visible occupancy), the open frame's own `privacyFloor`, and the committed wardrobe state.
A bare `slipped-away` fact is never a window; the place/cover/visible-alone gate is. The S3 exposure gate
(`ExposurePolicy` + `StoryletSelector.ApplyExposureRequirement`) names its failures
(`exposure:full-undress-not-allowed-here`, `exposure:bare-contact-not-allowed-here`,
`exposure:below-frame-privacy-floor`) and adds no second router; the S2 private-route reservation remains the only way
the pair move to a place that can host the act. `[code]` `StoryletSelector.ApplyExposureRequirement` and
`ExposureRoutePlanner.Plan` reject a blocked gate with a missing or blank reason as `DRAMA-CFG-002`.
`[code]` The context obtains traffic from the scenario environment selected by `SceneBriefBuilder.SelectEnvironment`.
`[code]` `RoomGraph.Describe` rejects authored sightlines with invalid endpoint references; missing sightlines do not
become blocked-cover evidence.
`ActStaging`'s undress branch requires the FULL cap and declares both
characters' still-worn garments removed; `GarmentClauses` drops removed-garment and already-done clothing-step clauses
from every mechanics field, so post-undress bare-skin carries no removed-clothing contradiction. Evidence:
`ExposureStateTests` (7), including `Undress_PublicOpenPlace_IsIneligible_EvenWithSlippedAway`,
`Undress_WithCompletedPrivateRoute_IsEligible`, `Undress_PrivatePlaceWithoutRoute_IsEligible`,
`PostUndress_BareSkin_HasNoRemovedClothingClause`,
`UndressMechanics_ReflectCurrentExposureState_NotStoryletDefaults`,
`Public_RouteOrCoverTransitions_DoNotProduceANakedLadder`,
`WorldBeats_PreserveFrame_WhileExposureFollowsLivePlaceAndWardrobeState`; pack `drama-core@1.9.131`. [code/test]

**Invariant 4** is unchanged in mechanism and now carries the start-rung preference proof: the frame's frozen
`StartRungMode` (Any | State | Low | High) ranks eligible acts only (positive factors from the one
`StartRungRanking` helper; the selector salience and the director policy utility read the same factor), it never gates
an ineligible act, and it never alters the frame's budget or finish permission. The D-382 finish-first ordering still
lets a promoted finish own the spent Brief under High. `SceneBudget` copies the mode from the frozen frame; a world
beat reads the same frame and never re-resolves the packet; the beat that opens an encounter resolves the prospective
packet cell's mode for selection only and the boundary still writes the frame once. Evidence:
`StartRungPreferenceTests` (6), including `StartRung_Any_State_Low_High_RankTheEligibleBandsDifferently`,
`Brief_HighStart_PreservesBudgetAndFinish`, `Private_LowStart_BuildsGradually`,
`StartRungMode_DoesNotBypassStateLegality`,
`HighStart_StillReachesTerminalFinish_AndIncludesTheD382Regression`; `S3StartRungFrameTests` (2), including
`WorldBeat_DoesNotReResolveFrameOrStartRung`. [code/test]

**Status.** Build 0 errors; new S3 classes 15/15; the operator's required targeted union 90 passed / 1 pre-existing red
(`EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`, the documented baseline); touched
content/director consumers 77 passed / 5 pre-existing reds (reported in the S3 design record). No publish, restart,
seed, harness, or new session. The fresh non-harness night is the acceptance and is still owed: a Brief quickie stays
2 and may start high if her state admits; a Private low start builds gradually; a private route occurs once; no public
naked ladder; post-undress prose/contracts carry no removed-clothing contradiction; budget -> finish -> resolve ->
return with the watcher return only at the end. [test/inference]


## 2026-12-15 addendum - failed-act consistency (D-379 S4; source + targeted tests, night owed)

**Wrong acts cannot advance the night.** On a ladder or finish beat, a render that misses the selected act's defining
must-include or mechanics clause is a wrong-act render, not an ordinary Commitment deviation. The repair loop promotes
such a missed clause to the named `VerificationClass.ActDefining` class; `VerificationClasses.ActionFor` returns
`RejectStep` for it unconditionally, before the configured `perClass` lookup, so `Commitment = AcceptWithDeviation`
cannot soften it. The defining clauses are `ActDefiningClauses.Of(storylet, plan.Positions)` -- the storylet's first
authored must-include and the composed physical/mechanics clause (`"The act: ... Its mechanics: ..."`). The original
evidence and `[ActDefining]` diagnostics are preserved; repair still runs; after the budget the step is `Rejected`
before extraction/commit. Non-act/social beats carry an empty defining list and keep the configured Commitment policy.
`[code: `ActDefiningClauses.cs`, `RepairLoop.cs`, `DramaStepOrchestrator.cs`; tests: `S4FailedActConsistencyTests`]

**No malformed record on a fail path.** A rejected step returns before commit; `JournalFailureAsync` writes the failed
step with no renders and no facts. No `act-in-progress`, `intimacy-step`, `finish`, scene-open or scene-close is
written for a rejected wrong-act render; a previously open act is not closed; on a finish beat the terminal finish /
scene-close is never written when the selected finish's defining clause was missed. This protects invariant 2 (the open
act is only advanced by a real act) and invariant 4 (the terminal finish only lands when the selected finish happened).
`[code/test: S4FailedActConsistencyTests tests 3/4]`

**Attempts are diagnostics only.** `intimacy-attempt` no longer enters the selector's recorded ladder history: only a
LANDED `intimacy-step` is a recorded rung, so an attempt neither blocks the next rung nor raises the band floor, and
`ActContinuity.Open` / `ActsLandedInKind` never count it as an act or a rung. A rejected wrong-act render writes no
attempt fact either; an accepted ordinary deviation's attempt remains a diagnostic, never a ladder/finish record.
`[code/test: StoryletSelector.LadderGate, S4FailedActConsistencyTests test 5]`

**Preserved.** D-382's finish-first ownership is unchanged
(`D382_PromotedFinish_StillOwnsSpentBrief_WhenActDefiningClausesArePresent`); D-367's real act-clause rung veto is
unchanged (`D367_CommitmentClauseMiss_StillRejectsTheRungCorrectly`); D-161's injected open-commitment clause still does
not veto the rung (`D161_InjectedOpenCommitmentClause_DoesNotVetoRung`); a genuine boundary/limit/consent rejection
stays a rejection (`GenuineBoundaryLimitConsent_RemainsARejection`). `[test]

**Status.** Build 0 errors; `S4FailedActConsistencyTests` 10/10; affected targeted union 166 passed / 2 pre-existing reds
/ 1 pre-existing skip (`DeterministicVerifierTests.PrivateTextOverThePrivateTarget...` and
`D142ActRecordIntegrationTests.AnActThatLands...` -- unrelated setup baselines); S3 targeted union unchanged at 90 passed
/ 1 pre-existing red (`EscalationIsNeverExcludedTests.ALiveThemeReservation...`). No publish, restart, seed, harness,
or new session. The operator's one fresh non-harness session with an actual wrong-act render is the acceptance and is
still owed. [test/inference]

## 2026-12-15 correction addendum - after the failed D-379 night 1e56d413

**The night.** Session `1e56d413-5ff9-46ff-9032-90eddc425299` is a **failed D-379 acceptance**: head 15, step 16
`Failed` (Commitment + WardrobeContinuity; no facts, head unchanged). The first encounter was a Brief 2 frame at the
hot tub (`act.gaze` 1a, `act.grind.through-cloth` 1g, `finish.him`, `finishresolve.mouth.swallow`,
`conceal.watcher.return`, `finishresolve.return`); S1 frame freeze, D-382 promotion and the watcher POV/return order
were observed. The second was a Facade 2 frame in the living room: `act.bare-skin` (2a) and `act.breast` (2d) were
eligible with `undressLimit:"none"` and a visible husband plus three visible guests; step 15 removed the dress and bra,
its raw `mustNotPresent "naked"` was absent from stored verification, and the next world beat failed on
`wardrobeStateRegression`. Step 7's finish beat started a new oral act on the grinding open act; its raw
`mustNotPresent "a new act starting in this beat"` was absent from stored verification, the missed open-act clause
remained Commitment, and the finish fact recorded `act:"grinding", place:"In Mouth Swallow"`. The route was the
pre-scene `brief.slip-away`; the S2 frame-owned route/successor was not exercised. `[journal]`

**Correction (source + targeted tests only; no publish/restart/reseed/harness/session).**
- S4: `ActDefiningClauses.Of` now includes the built open-act continuity clause (`ContractBuilder.OpenActAroundPrefix`)
  and the `ContractBuilder.NewActProhibition`; `IsActDefining` accepts both `mustIncludeMissing` and `mustNotPresent`
  (never Boundary/Format). `RepairLoop` promotes before `EngineClauseCorroboration`/`MustNotDeviations`; `OnlyMustNotRejecting`
  refuses an ActDefining must-not. The raw uncorroborated must-not is retained on the attempt as
  `VerificationRecord.DiscardedMustNots`. `[code]`
- S3: the 8 rows of `act.bare-skin*`/`act.breast*` (2a/2d base + three registers each) carry the canonical
  cover/privacy/`visible_alone` window arm, never a bare `slipped-away`; `ExposurePolicy.RequiredCap` maps 2a/2d to
  bare-contact cap 2, with 2b still full-undress cap 3. The live place, visible occupancy/cover, frame floor and
  wardrobe remain authoritative; a concealed watcher does not block. `[code/content]`
- S1: `GenesisCatalogBuilder.BuildPinned` includes `ActBudgetPolicy`, `ActBudgetPolicyPacket`, and
  scope-resolved `EncounterPolicy` versions; a non-empty session pin missing any required kind fails `DRAMA-CFG-001`.
  The empty-pin harness fixture remains outside the enforcement.
  `[code; test: DramaGenesisServiceTests.AutoAccept_PersistsEncounterConfigurationPinsInSessionAndSeed]`
- The finish-locations audit retains `In Mouth Swallow`'s `grinding` entry per the existing D-220 outcome-space rule
  (mouth/face reachable after every family); under the operator's B ruling the universal new-act guard rejects a finish
  render that starts another act, and the disputed grinding-to-oral wrong-finish test is dropped. `[operator/code]`
- Pack becomes `drama-core@1.9.132`, 893 entries, hash
  `ec02f8d8430d00c6acd8d5d54364e353271271e7abe0659b0df54d22a25377d8`; no migration converter was edited. `[content/test]`

**Proof.** Build 0 errors. Requested targeted union **223 tests: 221 passed, 1 pre-existing red, 1 pre-existing skip**
(the red is `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget`; the skip
is `StateCommitterTests.Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`). Finish/must-not additional
classes **25/25**; `EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects` passes; `PackValidityTests` and
`PackCelSyntaxTests` pass. Pre-existing reds kept separate: `Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact`
and the two `PackCatalogValidationTests` failures on the S1 `ActBudgetPolicyPacket` `source.type: operator`. `[test]`

**Status.** D-379 remains **not accepted**; no S5 closure. The operator still owes republish + reseed and ONE fresh
non-harness session from the beginning: wrong-act finish rejected, no malformed fact, public 2a/2d ineligible,
private/cover-valid exposure eligible, frame route/successor exercised or explicitly marked unexercised, and terminal
finish -> resolve -> return -> watcher return. `[operator]`

## 2026-12-15 addendum - display is not an encounter exposure route; the manager no longer emits alone

The display is the wife's seduction of the OTHER MAN, not an encounter act. Sixteen display rows are legal with the
husband absent and carry no husband role; only `display.unaware`, `display.pretends`, `display.knows-she-does-not` keep
him (`DisplayWitness` then resolves an openly nearby husband's perception, knowledge and response; no `WatcherPov`).
`EncounterIntentBuilder.SoftAlone` and `EncounterManager.Alone` are removed, so a legal public gaze/approach has no
`alone` unmet and no privacy route pre-empts it. The display's explicit-nudity audience bound was its own
(`display_safe_audience`), not the encounter exposure policy — operator ruling 2026-12-25 removed the bound from the four
explicit rows (bare flash allowed in front of the party), so the helper now has no content caller; the display-only
separation from the exposure policy is unchanged; no display row carries exposure metadata and
`ExposurePolicy.RequiredCap` is null for every display row. Targeted display tests: 99 passed / 2 pre-existing reds;
affected manager/pack/panel set: 38 passed / 6 pre-existing reds. **No publish/reseed/night; the fresh non-harness night
remains owed.**

## 2026-12-15 addendum - encounter exposure metadata, live actor risk, and the shared route (D-385, Slice 2; PARTIAL)

Encounter exposure is authored data now. Every encounter act carries `exposureTier` (`none|cloth|freed|bare|undressed`)
and `publicContact` (`open|covered|private`); no display row and no other non-encounter row carries either. `ActExposure`
is the only reader: runtime no longer derives the depth from intensity, ladder code or family. `ExposureContextReader`
resolves the live place, the same environment `SceneBriefBuilder.SelectEnvironment` uses, clock/traffic, visible
occupancy, `WalkIn` + the existing `Facilities` `"lock"`, concealment/cover and the open frame. `ExposureRisk` adds the
actor leg: wife willingness/state, the bounded other-man modifier, and the husband she believes near/far/unknown plus
the personality she knows; secret stance is never read. `SituationKnowledge.Open` alone turns the husband term off;
`husband-allows` is not Open. The visible-bystander, unlocked-walk-in and high-traffic hard ceilings are never raised by
arousal. Missing config/dimension/place affordance is a named `DRAMA-CFG-002`. Display remains separate and is never
passed into exposure.

A selected exposure-blocked act on the agent-directed path is routed through `ExposureRoutePlanner`; the planner
validates the named destination against both caps, refuses a repeat, and never routes a public gaze/display/flirt/
proposition/pursue. The non-agent path keeps the selector gate. **Not yet retired:** the D-189 manager-unmet route,
`RoutingCandidateOrNull`, `IsRoutingBeat`, `NoUndressBand`, `SoftPrivacy`, `SoftCast`; the S2/D-284 route callers have
not yet moved to the planner. **Slice 2 is partial, not night-proven.**

Targeted exposure core **35 passed / 0 failed**; pack+display **106 passed / 2 D-383 pre-existing reds**;
`DramaStepOrchestratorTests` **12/13** (one pre-existing); manager/phase/ignition/panel **40/46** (six pre-existing).
Pack `drama-core@1.9.134` (894 entries,
`88a5a55e821a93d1219da6f9229ddea3e15f12205c43e2b7b9d81a830bd9ac2f`). No publish/reseed/night was run; the fresh
non-harness night remains owed. [code/test]

## 2026-12-15 completion addendum - D-385 complete; D-386 facade budget loop fixed in source

The D-385 addendum above is completed: D-189 manager-unmet routing, `RoutingCandidateOrNull`, `IsRoutingBeat`,
`NoUndressBand`, `SoftPrivacy` and `SoftCast` are retired; S2's private route and D-284's scene exit call the shared
`ExposureRoutePlanner`; `SceneBriefBuilder` consumes the live `ExposureContext` (environment, traffic, walk-in, cover,
pair concealment, authored place cap); the panel reads the planner's route note. Still not read: the plan 4.3b
known-stance term and the separate other-man "min of the pair's own undress willingness" (the approved block has no such
weights); the other-man term is the configured disposition modifier. No fallback is added.

**D-386 (session `64fcc280`) - loop fixed in source; night owed.** The session looped `act.gaze`/`act.grind.through-cloth`
in a spent `facade` budget: the plan had `beatsRemaining=0`, `finishAllowed=true`, only the clothed 1g eligible, and the
route producers `brief.slip-away`/`wife.get-air`/`world.commit.a-private-room` ineligible as
`encounter:the-open-act-owns-the-beat`. `ApplyLadderOwnsTheOpenAct` excluded the relocation candidates before D-284's
`ApplySceneExitReservation` could reserve. New `SceneExitRouteNeeded` is shared by both; the open-act pass preserves the
`content:relocation` candidates when the scene needs the D-284 route. The manager soft `privacy` unmet and D-189 route
are gone. `EncounterRouteTests` 9/9 (new spent-budget clothed-act test); manager/facade/private/route/ignition/brief
141 passed / 1 pre-existing; Web build 0 errors. **No publish/reseed/new session was run; the existing session is
evidence, not the test bed.** [journal: 64fcc280 step 19; code: StoryletSelector.SceneExitRouteNeeded,
ApplyLadderOwnsTheOpenAct; test: EncounterRouteTests]

## 2026-12-16 addendum - the start-rung preference does not suppress a legal display entry (D-390)

Session `8ea8c5b2` steps 3-4 (facade, exhibitionist wife, display rows legal) played `act.gaze` then `act.hand-brush`
because the frame's `State` start-rung factor multiplied the band-1 act by 2.5 (act utility 2.03294) and the D-182
display alignment 0.9658 lost; the operator expected a Display. `AgentPolicy.Propose` now applies the start-rung
multiplier only when the agent has no legal `content:display` candidate. With manager urgency 1 the display's utility is
0.9658, above the other man's 0.85 court and the unboosted act 0.614. The preference resumes when no display is offered;
the selector's own start-rung scaling is unchanged. New `AgentPolicyTests` cover the display and the low-exhibitionist
act; targeted set 16/17 with one pre-existing red; Web build 0 errors. **Night acceptance owed; no publish/session.**

## 2026-12-16 addendum - the exposure no-route fallback turns the direct gate on (D-391)

Session `8ea8c5b2` head 7 (hot-tub after a slip-away; `act.gaze`) threw `DRAMA-CFG-002 Exposure route: sixteen
re-selections...` on the next beat. The post-pick fallback kept `RouteExposureBlockedActs=true`, so
`ApplyExposureRequirement` skipped the whole blocked exposure pool and the loop excluded one act at a time. The fallback
and its `afterAll` now set the flag false and clear `PickedStoryletId`; the direct live gate excludes every blocked
exposure act before `ApplyLadderOwnsTheOpenAct`, so a legal shallower act, the D-284 route, or a named no-action failure
takes the beat. The normal first pass still routes the picked act. New regression test: 17 blocked synthetic bare acts
plus legal `act.hand-brush` returns hand-brush; class 3/3; route/private/exposure/orchestrator 49/50 (one pre-existing
missing `saw` FactType); Web build 0 errors. No pack change; no publish/session; **night owed**.

## 2026-12-21 addendum - D-527 Phase 3 consent and pre-pick exposure slice

`AdvanceMatrix` evaluates join and per-act responses per bound target before selection; finish permission remains a
separate per-finishing-man decision. Viewer-specific display debt is supplied to `AgentDirector`, and the display
witness commits the husband's known-but-hidden knowledge. Advance-response formula coefficients, band floors, and
deferral minutes come from required `EngineSettings.advanceResponse` configuration. Exposure legality and route
promotion also run before the pick; post-pick `ResolveExposureSelection` is removed. `[code]`

The approved targeted filter plus `AgentDirectorTests` passed **184/184** (`AdvanceMatrixTests`, `AdvanceResponseTests`,
`AcceptedAdvanceGateTests`, display/perception, exposure routing, encounter legality, private/encounter routing, and
finish selection/outcome tests). `[test]` This is targeted proof, not a real-night acceptance. Full
`EncounterParticipantSet` projection through exposure routing and the join-refusal lifecycle are still open; do not
mark the full D-527 Phase 3 handoff accepted until those are verified.


## D-590f addendum (2026-12-27) - the route reopens the encounter, and coverage passes cannot empty it

`[code]` A closed pair's route is reserved after the night's first encounter; `IsOpenEncounterActionCandidate` is the
one predicate for an open encounter's legal action, used by `EnforceOpenEncounterHasAction`, husband rotation and the
recent-repeat exclusion. This forbids a world/closing beat from satisfying a coverage pass and removing the pair's
entry acts, and it makes the D-443 `act.gaze`/`act.hand-brush` family count as the encounter action it is. `[test]`
`ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene`, the new
`SelectionAlternationTests.HusbandRotation_DoesNotUseAWorldBeatAsTheHusbandAlternativeInAnOpenEncounter`, and the
81-test D-590 union prove the selector path; `[journal]` baseline divergence trace opens `enc:13:2`, `enc:24:3`, and
`enc:26:4`. [journal: 96fee7d5-ed8b-4c1d-b785-2dee12f73c03] Route beats open `enc:14:1` (step 14) and, after the step-15 close, `enc:16:2` (step 16). The run fails at step 29 on a separate `DRAMA-VER-001` placement/prose miss and does not complete; no route is committed after the step-21 close, so the post-close re-route is not night-proven.
