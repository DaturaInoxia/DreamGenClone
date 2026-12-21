# F — the six-funnel audit (RULED O-CD-8 / O-CD-9, 2026-12-01)

**What this is.** The operator's ruling (O-CD-8) is that all six selector-side funnels are audited *trial-gated*: each
keeps its job only on evidence that the defect it was built for is still held. O-CD-9 fixes the scale: the audit needs
only enough evidence to see each funnel works as designed — **~12 sessions total**, never per-funnel × per-arm sweeps —
and the operator does not hand-test personas; every claim comes from a structural check or an automated run.

**What each section owes.** (1) the funnel and its gate, (2) the *original measured defect* it exists for, quoting the
code's own note, (3) the holding test that is green today, (4) the two-session smoke that shows it working as designed.
Nothing in this pass REMOVES a funnel: a funnel is only softened on a measured night showing its defect back, and that
is a design change of its own (P8) — not this audit.

**Current status:** the structural half (1)–(3) is verified below; each gate is present, the defect-holding tests pass
on pack `drama-core@1.9.4`, and no funnel is bypassed by content. The smoke half (4) is specified per funnel as the
operator's 12-session budget (2 sessions each: one that permits the family, one that forbids it).

---

## 1. Escalation reservation

- **Gate.** `StoryletSelector.EscalationReservedFailure` (`escalation:reserved`): inside a scene where the pair are
  together, one beat in three is reserved for the ladder while the scene's ceiling permits a rung; the reserved beat
  excludes every non-ladder candidate by name.
- **Original measured defect.** *"Measured defect: 32 beats [with] 1 rung"* (`StoryletSelector.cs`, the
  `COHESION STAGE 1` note): a night could spend 32 beats without climbing, because the ladder competed on salience
  against routine and lost. The reservation is the smallest cadence that makes the ladder a spine while leaving two
  beats in three to the thread and the theme.
- **Holding tests (green).** `SceneThreadTests.AThread_SpansAtLeastThreeBeats_AcrossALadderProgression`,
  `ThemeLivenessTests.AThemeAct_WinsAnEscalationReservedBeat_AndTheLadderStandsDown`,
  `SelectionAlternationTests.Alternation_RefusesAFourthConsecutiveEscalationBeat_WhileAnotherKindIsAvailable` (the
  neighbour rule: the reservation must not become a ladder-only selector).
- **Smoke (2 sessions).** Session A: a scenario whose ceiling allows a rung — assert a ladder beat lands inside the
  first six together-beats. Session B: a scenario capped below the next rung — assert the same window contains no
  ladder beat and the reserved failure is logged (not silently replaced).

## 2. Ladder — "exactly the next code"

- **Gate.** `LadderPolicy` (`TheNextCode`): from the anchor (the highest recorded code) only the next code, or any
  forward code, or a finish-close is legal; a repeated rung and a backward rung are refused.
- **Original measured defect.** *"The engine had turned the guide into a straitjacket: exactly the next code, no
  skips"* and *"the oscillation session 65f7ef4d"* (`LadderPolicy.cs`): the original policy refused legal forward
  moves and let a scene go back and forth (a reset read on the page). The current policy keeps the no-repeat/no-back
  half and legalises the forward jump.
- **Holding tests (green).** `LadderPolicyTests` — `TheNextCode_IsTheNextRung_InOrder`,
  `ARepeatedRung_AndALowerRung_AreRefused`, `TheHighestRecordedCode_IsTheAnchor_NotTheLastOne`,
  `TheHolesNoLongerMatter_AnyForwardCodeIsLegal`, `AFinishClosesTheLadder_ForActsAndForASecondFinish`.
- **Smoke (2 sessions).** Session A: a ladder-heavy scenario — assert the sequence of `intimacy-step` codes strictly
  increases and never repeats. Session B: a scene with a hole below the anchor — assert a forward jump is accepted and
  the plan names the code it moved from.

## 3. Theme act reservation

- **Gate.** `StoryletSelector.ApplyThemeActReservation` + `ThemeIgnition` (the liveness window, re-armed every beat,
  precedence `ThemeIgnition.OverEscalation`): while a theme is live one slot is reserved for one of its own acts; a
  theme with no act released after six beats as a dud.
- **Original measured defect.** *"the measured failure was the scene never forming at all"* — a live theme's act was
  left to "a 3-4% draw" and routinely never played (`StoryletSelector.cs`), so a spark could ignite and the audience
  never see the theme act.
- **Holding tests (green).** `ThemeLivenessTests` — `ALiveThemesWindowReArmsEveryBeat_AndNeverExpiresAtPlusThree`,
  `AThemeAct_WinsAnEscalationReservedBeat_AndTheLadderStandsDown`,
  `AfterSixBeatsWithNoAct_TheThemeIsReleasedDud_AndAnotherSparkCanIgnite`,
  `ASparkWhoseFamilyHasNoAct_IsRefusedNoActAvailable_AndTheSlotStaysFree`.
- **Smoke (2 sessions).** Session A: a theme with acts available — assert a theme act lands within the window and the
  reservation is logged. Session B: a theme family whose act cannot bind (wrong roles) — assert the spark is refused by
  name and the slot stays free for the next candidate.

## 4. Thread pricing (cohesion stage 1)

- **Gate.** `StoryletSelector.ApplyThread` + `SceneThread.Read`: while a thread is live, a beat that continues it keeps
  3× its interest, a beat that changes the subject is not a candidate at all (world beats capped, never excluded;
  escalation and live-theme beats exempt).
- **Original measured defect.** *"A different subject is not a candidate at all"* — the scene's own subject was
  unpriced, so beats scattered across unrelated subjects and the scene never cohered (the cohesion stage's note,
  `StoryletSelector.cs`).
- **Holding tests (green).** `SceneThreadTests` — `Read_StartContinueResolveAndTheFourBeatCap`,
  `MinimumLife_TwoBeats_BeforeABeatMayResolveTheThread`,
  `AThread_SpansAtLeastThreeBeats_AcrossALadderProgression`, `AWorldBeat_IsCappedButNeverExcluded`,
  `LadderCrossing_KeepsTheEscalationThread_WhicheverWayTheCrossingGoes`.
- **Smoke (2 sessions).** Session A: a scene with a live thread — assert the next beats continue it (3× pricing in the
  plan). Session B: no live thread — assert every candidate is evaluated exactly as before the thread pass (a no-op,
  not a refusal).

## 5. Scene bands (frame opportunity / audibility / pacing)

- **Gate.** `FrameBands` (`OpportunityBand` — the four bands, edges 0-24 / 25-49 / 50-79 / 80-100; `SoundBand` — the
  three-band audibility vocabulary) and `PacingBudget` (the three settled budgets), asserted against the pack's own
  vocabularies.
- **Original measured defect.** S3 (`SCENE-FRAMING-DESIGN E.2`): the frame's bands existed in code but not in the
  content vocabulary — a scene could not declare which band it was in, so the *frame* (the window, the cover, the
  sound) was not stageable.
- **Holding tests (green).** `SceneFrameContentTests` —
  `FrameOpportunityBands_TheFourEdgesAreTheCodeEdges`, `FrameAudibility_IsTheThreeBandVocabulary`,
  `PacingBudgets_AreThreeEntries_WithTheSettledNumbers`, `FramePositions_EveryPackPositionHasASurfaceReading_AndTheActsMatchThePack`;
  `SceneBriefBuilderTests` for the brief's band lines.
- **Smoke (2 sessions).** Session A: a scene with a narrow window — assert the brief prints the band and the pacing
  budget it maps to. Session B: a scene with a wide window — assert the band and budget change accordingly.

## 6. D-142 group budgets

- **Gate.** `GroupSceneRules` / `GroupPass` / `ActSituation` (the D-142 act records): a group scene's budget and act
  eligibility are declared per pair, and a reserved (e.g. wife-reserved) pair cannot reach a finish.
- **Original measured defect.** D-142: group/collection scenes staged acts nobody had chosen and a reserved wife could
  reach a finish the scenario had refused (`D142EligibilityAuditTests` encodes the invariant).
- **Holding tests (green).** `D142EligibilityAuditTests` — `EachFinish_IsMeasuredOnABriefPath`,
  `AReservedWife_CannotReachAnyFinish_OnABriefPath`; `D142ActSituationTests`; `GroupCollectionCompleteTests`.
- **Smoke (2 sessions).** Session A: a group scenario with two men and a budget — assert the group beats respect the
  declared budget and name the acting pair. Session B: a reserved wife — assert no finish is reachable and the
  eligibility log says which gate refused it.

---

## Verdict of the structural half

All six gates are present, none is bypassed by content on `drama-core@1.9.4`, and every defect the funnel was built for
is held by at least one green test naming that mechanism. **Keep all six.** No funnel is softened in this pass — that
would need the measured night O-CD-8 requires, and O-CD-9 says the audit's job is to see them working, not to re-run
each night at volume.

## The 12-session smoke (operator's budget)

Six funnels × two sessions (permit / forbid) = **12 sessions**, each 6–10 beats on a fixed seed, using the deterministic
step harness (no live model calls). A funnel passes if the *permit* session shows the family appearing with its gate
satisfied and the *forbid* session shows it absent with the gate's named refusal — the same assertion style as
`SelectionAlternationTests` and `ThemeLivenessTests`, run as one long-form smoke rather than per-funnel sweeps.
