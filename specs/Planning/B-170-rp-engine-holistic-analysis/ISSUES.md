# ISSUES — the drift ledger

Every issue in this epic resolves to exactly one of two things. Nothing gets worked on until it has a classification and
a citation. This is the working protocol (`.github/instructions/drama-engine.instructions.md`, P2); the point is that a
reader can see, for any change, whether the design moved or the code moved.

- **DESIGN GAP** - the spec is silent, ambiguous or contradictory. Only the operator can authorise the spec change
  (ARCHITECTURE-V2 section 25). Do not build around it.
- **IMPLEMENTATION GAP** - the spec says it, the code does not do it (missing, stubbed, or wrong). The fix is code.
- **IMPLEMENTATION BUG** - the code does something the spec forbids, or contradicts itself.

## The rule that keeps this honest

**If code and spec disagree, the code is wrong until an operator decision says otherwise.** Editing the design to match
what was built is what produced the drift this ledger exists to stop.

## Open issues — D-527 second-pass verification (2026-12-21)

- **IMPLEMENTATION BUG — open-encounter continuation contradicts an act change:** `[journal]` session
  `1e8c835b-fb91-4c75-a492-3900673875c3` step 21 required a new act and "the next part of the same act" in the
  same contract. `[code]` `ContractBuilder` emits the latter for every landed ladder/finish in an open scene;
  `SceneBrief.Render` repeats it. `ENCOUNTER-ENGINE-REFERENCE.md` section 6.1 and section 9's rewind rule require
  continuity from the previous page without replay, not an instruction that blocks the selected new act. Operator
  approved a scoped wording correction, targeted consumer tests and one same-session continuation. Both clauses now
  describe encounter continuity, not same-act continuity; the verifier remains unchanged. Four cases failed before
  the edit and the act/finish/prompt/verifier filter passed 135/135 afterward. After operator re-pin to active
  EngineSettings v16, `1e8c835b` step 21 attempt 2 committed a different act with the corrected continuation clause;
  the resumed run reached step 30 with replay matching. Uninterrupted new-session acceptance remains open.

- **IMPLEMENTATION BUG — D-594 manual-act staging:** `[journal]` session
  `1e8c835b-fb91-4c75-a492-3900673875c3` step 6 composed the act's seated-or-kneeling mechanics beside a hard
  on-her-back staging clause. `ACT-STAGING-AND-NEXT-CONTENT-PASS.md` section 1b forbids staging that contradicts the
  act. `[code]` `ActStaging.ChooseForAct` does not identify this 3a posture before register/table ordering.
  Approved: correct that selection, preserve facade cover and hard verification, test the affected consumers, and
  resume this same session. `[journal]` The resumed step 6 committed with `At His Hip` and the pair behind the
  couch, passing verification on its second render attempt; step 21 then failed a separate continuity finding.
  Replay matched through step 20. The resumed night is partial evidence; uninterrupted new-session acceptance is open.

- **IMPLEMENTATION BUG / DESIGN GAP — boundary participant completeness:** `[code]` all four
  `SceneBoundary.BoundaryFact` callers pass an explicit list for additional participants; the callee now requires that
  list instead of substituting an empty one. The boundary/registry/orchestrator/binder filter passed 110/110 afterward.
  The downstream registry consumes the recorded list, so completeness of each upstream participant source remains a
  separate open design gap. `[code]` `OpeningThirdParticipants` collects bound other-man slots without a separate
  participation test; determine how the selected plan distinguishes a participant from an observer before relying on
  that set. The scanner was not exempted. Next: trace each source without inventing identities.
- **IMPLEMENTATION BUG — blank bound participant:** `[code]` `SceneBoundary.OpeningThirdParticipants` previously
  skipped a present `other` slot with a blank identity. It now fails `DRAMA-CFG-003` naming the role, while absence
  of an extra slot remains valid. Two regressions failed before the change; the boundary/registry/orchestrator/binder
  filter passed 110/110 afterward. Participant-source completeness and live acceptance remain open.

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-527-A | `other`/`other2` real-GUID slot identity and cast-order authority | **IMPLEMENTATION BUG — LIVE-REPRODUCED `[code]`** | Fixed in Phase 0B; `RoleBinderRealGuidTests` passes 6/6 and the combined Window 1 proof set passes 110/110 available Phase 1 filters plus 46/46 orchestration/binding filters. | resolved in Phase 0B — Phase 4 dynamic `EncounterBinder` remains the broader 1..N replacement |
| I-527-B | Shared-one-zone facade cover and required participant capacity | **IMPLEMENTATION BUG — LIVE-REPRODUCED `[code]`** | Fixed in Phase 0B cover slices: strict shared zone/all-vantage logic and `MaxCoveredParticipants`; raw `party.json` now carries 43/43 capacities. Live 3-man participant-count transport remains a Phase 2/3 dependency. | phase 0B resolved; live participant transport open |
| I-527-C | `other2` pursue-sex goal and concrete bound proposal owner | **IMPLEMENTATION BUG — LIVE-REPRODUCED `[code]`** | Fixed in Phase 0B `AgentGoals`/`AgentDirector`; per-viewer display debt remains deferred to Phase 3. | resolved in Phase 0B identity slice; display debt still Phase 3 |
| I-527-D | No-fallback guard baseline and runtime fallback cleanup | **0/0 GREEN (`[code]`, 2026-12-23)** | All standalone runtime fallbacks, Bucket 4/5 scanner classifications, and all 60 Phases 2–7 `ArchitecturePhaseRatchet` entries (`Phase2: 13`, `Phase3: 17`, `Phase4: 16`, `Phase5: 8`, `Phase7: 6`) have been retired. `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` enforces **0/0** across all runtime Drama folders with zero entries added to legacy `rp-fallback-debt.json`. | **DONE — 0/0 GREEN** |
| I-527-E | Live multi-other-man encounters are NOT proven in real sessions; 7/8 DB sessions cast only 1 `other` (Dean) because active operator Party `ScenarioSetup` v25 overrides the pack's 2-man setup; `4f1b1890` had legacy pre-E1 `AgentId:"other2"` | **IMPLEMENTATION GAP in live evidence — VERIFIED `[journal]`** | `[journal: evidence-d527/group-facts.json, all 8 cast-*.json, operator-rows.json]` `020dc906`, `1077f996`, `342a2401`, `4eec4d96`, `703f6f21`, `882f9755`, `9d5555aa` all have 1 `other`; `4f1b1890` step 17 is `Prose`/`Public` `{a:Becky, b:Ken, c:"other2"}` | open — downgraded to **fixture/unit-proven ONLY** in [DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md](DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md) §2 & [d527-handoffs/07](d527-handoffs/07-CONTENT-EDITORS-AND-OPERATOR-MIGRATION.md); Phase 8 operator night closes |
| I-527-F | Prose/extraction writes load-bearing participant identity as role placeholders or duplicated agent IDs (`020dc906` step 19 duplicated Becky as `a` and `c`; `4f1b1890` step 17 wrote `c:"other2"`) | **IMPLEMENTATION BUG / data-integrity gap — VERIFIED `[journal]`** | `[journal: evidence-d527/group-facts.json]` `4f1b1890` step 17 (`Prose`/`Public` `group-act {c:'other2'}`); `020dc906` step 19 (`Prose`/`Public` `group-act` `a == c == Becky`) | open — engine-bound identity + `ExtractionClaimGate` rejecting role placeholders (`DRAMA-EXT-002`) & self-duplicates (`DRAMA-EXT-003`) specified in [d527-handoffs/06](d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md); Phase 5 fix |
| I-527-G | Active operator edits (`char.becky` v9, Party `ScenarioSetup` v25) need backed-up migration, AND `ActBudget` caps have two conflicting owners (exact code correction: `ValidateActBudgetPolicy:2148` caps `<= 8`, `ValidateActBudgetPolicyPacket:2169` has no budget cap, **`ValidateActSituation:2228`** caps `<= 6`) | **IMPLEMENTATION GAP / config ambiguity — VERIFIED & CORRECTED `[code; journal]`** | `[journal: evidence-d527/pack-state.json, operator-rows.json]` `skippedOperatorEdited=["char.becky","a3f6e87d-..."]`; `[code: PayloadSchemaValidator.cs:2148, 2169, 2228]` | open — single `ActBudget` owner in [d527-handoffs/01](d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md) (Phase 1/2) & backed-up v25→v26 migration plan in [d527-handoffs/07](d527-handoffs/07-CONTENT-EDITORS-AND-OPERATOR-MIGRATION.md) (Phase 6). **2026-12-24 `[journal; code; test]`:** operator-host live DB was still Operator v25 after pulling (the v26 repair existed only in the tracked snapshot; seeding skipped Operator rows and did not validate them), so session start failed `DRAMA-CFG-002` on `maxOtherMen`. Applied v25→v26 (`maxOtherMen=2`) to the live DB from the snapshot payload; both active Operator rows validate; evidence in `artifacts/tmp/db-backup-d527-20261224-081519/`. Seeder-side Operator-row validation and the broader migration remain open. |
| I-527-H | Pass-1 plan overstated readiness as "single, implementation-ready" while policy coverage, encounter keying, phase ordering, and DQ-1..DQ-13 remained open | **DESIGN GAP / process — ADDRESSED IN PASS 2** | [DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md](DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md) & [d527-handoffs/](d527-handoffs/) | **PLANNING RESOLVED 2026-12-21** — master plan demoted to **PROPOSED ARCHITECTURE CORE (NOT implementation-ready)**, split into 8 specialist handoffs, exhaustive 132/132 policy coverage matrix added, phases re-ordered (0–8) so identity/policy/legality precede live dynamic binding, and DQ-1..DQ-13 + D-209 ruled in the §6 answer key |
| I-527-I | `HeadlessSimulator.Run` bypassed the live operator planning path, so previews/headless runs omitted scenario cast order, encounter context, and the agent director before commit preparation | **IMPLEMENTATION GAP — VERIFIED `[code]`** | `DramaStepPlanner.OrderParticipants` and `PlanStep`; `HeadlessSimulator.Run` and `DramaStepOrchestrator.RunStagesAsync` call the planner; preview implementations pass `ScenarioSetup`; `DramaStepPlanner.PrepareCommit` validates selected storylet/bindings before `StateCommitter.Commit`; approved targeted filter passed **25/25** (`HeadlessSimulatorTests`, `NoScriptChecksTests`, previews, `ProfileDrivenDivergenceTests`) | approved Phase 7 work is in progress, not closed: the bounded `EncounterBinder`, shared encounter-policy/legality and exposure-routing path, deterministic headless finish-menu choice, and shared complete step-plan assembly remain outstanding |

**`e4c6bf44` post-20-beat Facade-loop & multi-man partner selection — IMPLEMENTATION BUG (UNIT-VERIFIED, LIVE ACCEPTANCE OPEN) `[journal; code]`:**
Operator review of 20-beat 2-man session `e4c6bf44-d618-44a3-9f75-2e1e9b8af928` steps 11–20 identified four coupled bugs
(GUID-first `SceneSelectionContext.ForCore` skipping Dean's resolve/return/refractory, `SceneBoundary` leaving `cover: sofa`
active after `scene-close`, wife-initiated single-`other` storylets lacking per-partner candidate emission and partner-arousal
weighting, and `RoomGraph` allowing standing penetrative/`6a` mutual oral behind waist-high sofa cover). All four fixes
plus 7 independent code-review forward fixes are implemented in `StoryletSelector.cs`, `DramaStepPlanner.cs`,
`AgentDirector.cs`, `AgentPolicy.cs`, `SceneBoundary.cs`, `RoomGraph.cs`, and `SceneBriefBuilder.cs`; targeted unit filter
passed **390/390** (`ReplayRegressionTests` **2/2**, `RolePlayNoFallbackGuardTests` **0/0**) and
`E4_OneOtherManVsTwo_PlayDifferentNights` passed **1/1**. Live validation deferred per operator request.

**I-527-C planner regression — IMPLEMENTATION BUG `[code]`:** `DramaStepPlanner.Direct` previously overwrote an
eligible candidate's concrete initiator binding with the first agent of that role, attributing Sam's proposal to
Dean. Handoff 02 §2 requires the selector's concrete bindings. The planner now passes its candidates unchanged to
`AgentDirector.Decide`; `RoleBinderRealGuidTests.SharedPlanner_SamBoundAsOther_AttributesProposalToSam` failed before
the change and passes afterward. The binder/director/headless filter passed 21/21. This does not complete the dynamic
binder or prove the cause of the profile-divergence failure; production-path harness acceptance remains open.

**I-60 live-harness startup side effects — RULED `[code]`:** `HarnessHostFactory` starts the web host against the
development database and `Program.cs` runs its normal initialization and seeders. The operator superseded the earlier
no-seeding/no-unrelated-development-DB-mutation restriction and explicitly requires the same startup initialization as
the web app. Do not add a harness-only startup bypass. A focused live harness run remains to be verified.

**I-60 hosted-service parity — IMPLEMENTATION GAP `[code]`:** `HarnessHostFactory.ConfigureWebHost` removes
`SceneAssetPendingJobRecovery`, `DurableBackgroundJobStartupRecovery`, and `TextAnalysisDurableWorker` in live mode.
The operator now requires the live harness to follow the same startup as the web app. The updated
`LiveHost_UsesProductionServicesAndHostedWorkers` test was red before the correction. The live-mode removal is now
deleted; isolated-copy substitutions remain. The harness host/command filter passed 56/56. Focused session
`ae78ef3e-ab3a-4b7a-9c70-324141b873b7` committed two beats with a matching replay but started before the correction,
so it cannot prove hosted-service parity. Corrected-host session `0672a3a4-1723-4c03-9fbb-97bbb902c9d1` committed
one beat, projected it and matched replay; the running app displayed its transcript at head 1. This short run does
not prove full D-527 implementation or encounter behavior.

### Phase 0C baseline repair classification

- **HEADLESS/LIVE PARITY GAP — reaction round:** `[code]` `DramaStepOrchestrator.RoundActedAgents` reconstructs
  the round from committed plan records and clears at three actors; `HeadlessSimulator.Run` maintains its own set and
  clears at `principalCount`. `EligibleNowPreview` and `SelectionSimulatorPreview` omit round state. These are
  separate paths, not proof of parity. Next: consolidate with participant-aware, journal-derived round semantics
  during the approved shared-planner work; do not make previews silently assume an empty round.
- **SOURCE + TARGETED TESTS — finish-limit alias precedence:** `[code]` `FinishMoveSelector.LimitFor` previously
  let a soft direct-key limit mask a matching hard alias limit, and same-key matches were order-dependent. It now
  honors any matching hard limit before a soft limit. The new cases had 31 passed / 4 failed before the change;
  `FinishMoveSelectorTests|FinishOutcomeSpaceTests` passed 35/35 afterward. Live acceptance remains open.
- **SOURCE + TARGETED TESTS — betrayal act words:** `[code]` `BetrayalPass.Apply` previously substituted a gravity
  band for missing act words. Landed authored/staged acts now require words (`DRAMA-CFG-002`); a selected recorded
  floor without words fails `DRAMA-CFG-003`. The emitted detail names the selected floor. Betrayal/commit/disclosure
  tests passed 57 with 20 pre-existing skips; a subsequent production-commit regression brought the betrayal filter
  to 13 passed / 19 pre-existing skips. Live acceptance remains open. Next: separately inspect disclosure
  stamping's treatment of missing historical words without changing historical replay.
- **SOURCE + TARGETED TESTS — pair visibility source:** `[code]` `PairAlone` previously accepted concealment separate
  from the state and otherwise derived it from state; it now derives only from the state's committed facts. The sole
  production caller already used state only. `WatcherVisibilityTests` passed 4/4; the broader visibility/scene-brief
  filter returned 37 passed / 2 failed. No pre-change baseline was captured for those two scene-brief failures.
  `[code]` Both failing tests construct `SceneFrame` directly and do not call `PairAlone`; their fixture is not the
  Party content graph. Their `PenetrativeAct` fixture uses an obsolete `add(...)` effect that
  `PhysicalContact.WritesIntimacyStep` does not recognize, so neither reached its authored sightline checks.
  The fixture now uses the current fact effect with unchanged assertions; the combined filter passed 39/39.
  Live acceptance remains open.
- **SOURCE + TARGETED TESTS — selected commit preparation:** `[code]` `DramaStepPlan.CommitPreparation` previously
  produced partial data and substituted decision draws when no storylet was selected. It now requires the selected
  result through `StoryletSelector.RequireResult`, retaining its original eligibility diagnostic and successful
  bindings/draws. Headless/preview/orchestrator tests passed 59/59; live parity remains open.
- **SOURCE + TARGETED TESTS — director journal display source:** `[code]` `AgentDirector.Journal` previously accepted
  an independent display override. Its sole caller already passed the same input used to construct the turn; the
  journal now records `turn.Display` only and retains separate per-viewer response data. Director/headless tests
  passed 36/36; per-viewer live acceptance remains open.
- **SCANNER FALSE POSITIVE — display witness mode label:** `[code]`
  `DisplayWitness.Resolve` determines perception before constructing `DisplayWitnessDecision`; its `mode ?? "auto"`
  supplies the recorded `KnowledgeMode` label when the no-tag state-based branch ran. The plan serializes the
  property; no runtime reader was found. The scanner classifies only this exact constructor expression and retains
  nearby fallbacks. The scanner/display perception filter passed 104/104; the guard remains red at 111 findings.
- **SOURCE + TARGETED TESTS — historical pair projection head:** `[code]`
  `SceneBoundary.LegacyPairState` now restricts boundary and act reads to `headStepIndex` inclusive. Three cases of
  `LegacyPairState_HistoricalHeadExcludesFutureBoundariesAndActs` failed before the correction and passed afterward;
  the boundary/headless filter passed 188/188. Historical journal bytes are unchanged; live acceptance remains open.
- **SOURCE + TARGETED TESTS — extraction text memoization:** `[code]`
  `DramaExtractionClient.ConfirmProseOriginatedAsync` obtains `garmentReaderText` from `ReaderVisibleTextFor(request, fact)`
  only for a garment claim. Its later coalescing expression calls that reader again when the cached value is absent.
  The reader could return a null position text despite its non-nullable contract; repeated list enumeration is not
  guaranteed stable. The client now rejects null text with `DRAMA-CFG-002`, retains empty text, and uses the already
  resolved garment text rather than retrying. Garment and non-garment consumer tests passed 32/32. The targeted
  no-build guard remains red at 112 findings; running-session acceptance is open.
- **IMPLEMENTATION BUG — redundant room-graph cover-list fallback:** `[code]`
  `SceneBoundary.RoomInterruption` calls `PairCoverZone` only after `RoomGraph.IsComplete` confirms all three graph
  lists exist, yet `PairCoverZone` substitutes an empty list for null. A place with all graph fields absent remains
  a documented no-graph state, not evidence that cover is blocked; an authored empty list remains valid. Handoff 06
  section 1 and DQ-13c require removing the unreachable substitution without changing either state. A separate
  unmatched-cover-kind route still chooses a facade zone; it is not addressed by this change. Next: verify the
  boundary, group-close and room-graph consumers. The boundary/room/group consumer filter returned 76 passed / 4
  failed: three fail at the separate group-rung reader before reaching the boundary, and one lacked the advance
  policy. After the approved fixture repair, 77 passed with the three group-rung cases explicitly excluded; the
  group-rung failures remain open, and no pre-change group-filter baseline was captured.
- **DESIGN/IMPLEMENTATION CONFLICT — unmatched room-cover kind:** `[code]` `SceneBoundary.PairCoverZone` chooses a
  husband-vantage facade zone when the cover fact's kind does not match a zone. D-242 slice 2 describes this route;
  DQ-13c prohibits guessed fallbacks, and the `cover` FactType explicitly uses `none` to release cover. An unknown
  kind is not necessarily a corrupt fact: authored cover kinds need not identify a room-graph zone. Determine the
  explicit interruption outcome and preserve the `none` release semantics before changing this route; never treat
  an unproven sightline as blocked. No implementation change has been made to this route.
- **TEST FIXTURE GAP — collection selector policy:** `[code]`
  `GroupCollectionCompleteTests.TrySelect` does not supply the required advance-response   policy. The affected
  `LevelProofE_CollectionActsWorkWithoutAnyGroupScene_TwoMenSeparateBeats` fails before room-boundary processing.
  Supply the existing `DramaFixtures.AdvanceResponsePolicy()` fixture, then rerun the group and boundary consumers;
  do not change production defaults or weaken the assertion. The fixture now supplies the policy; the focused test
  passed 1/1 and the broader filtered consumer run passed 77/77 with the three group-rung failures excluded.
- **DESIGN GAP — encounter recall text:** `[code]` `EncounterRecall.Clause` reads either `act-in-progress` or
  `intimacy-step`, substituting `"the act"` when `what` is absent. The `act-in-progress` FactType requires `what`;
  the `intimacy-step` FactType requires only `a`, `b`, and `code`, and authored effects omit `what`. The helper has
  test callers but no production caller found. Requiring `what` unconditionally would reject valid facts; deleting
  the helper or inventing a description is not established by the current audit. Next: resolve its intended contract
  and historical-fact behavior before changing it; the guard finding remains open.
- **DESIGN GAP — non-act advance-response band:** `[code]` `AdvanceResponse.ResolveForTarget` selects literal
  band 1 for non-act responses; `AdvanceResponseSettings` has no configured non-act band selector. Formal, display,
  immediate and join responses use this path. Resolve the persisted, UI-backed source and validation before removing
  the literal; do not guess a replacement or disguise the guard finding.
- **IMPLEMENTATION BUG — unrelated engine-clause diagnostic:** `[code]`
  `EngineClauseCorroboration.UncorroboratedEvidence` falls back to the first must-include when no clause matches the
  model's report. Its only production caller, `RepairLoop`, invokes it after `Corroborated` returned false, which
  requires a matching engine clause. Handoff 06 section 1 and DQ-13c require eliminating this unproven substitution;
  reject an impossible diagnostic request explicitly and retain the actual clause for valid calls. Next: test the
  diagnostic helper and repair-loop consumers. The unmatched regression failed before the change (5 passed / 1
  failed); afterward the affected diagnostic/repair filter passed 32/32. Live acceptance remains open.
- **SCANNER FALSE POSITIVE — staging exposure error label:** `[code]` `ActStaging.Select` supplies `(act)` only
  as the optional entry identifier passed to `ActExposure.For`; the latter validates the identifier and uses it to
  label configuration errors. Staging selection retains the original identifier. The scanner recognizes that exact
  expression without exempting nearby or altered fallbacks; its targeted filter passed 96/96.
- **IMPLEMENTATION BUG — synthesized hand-finish contract clause:** `[code]` `ContractBuilder.Build` writes the
  hand-finish must-include and must-not together; `DeterministicVerifier.CheckHandFinishTargetAsk` synthesized the
  must-not when a malformed contract omitted it. Handoff 06 section 1 and DQ-13c require no behavior fallback.
  The verifier now rejects the missing clause with `DRAMA-CFG-003`; scene and position verification call the same
  check. The combined verifier/guard filter passed 83 and failed the separate guard with 118 findings; a subsequent
  verifier/corroboration/finish-contract run with scene and empty-position regressions passed 72/72. Live acceptance
  remains open. Next: finish the Phase 0C guard, then perform the phase review and integration proof.
- **DESIGN/SEQUENCING CONFLICT — guard gate versus frame retirement:** `[code]` `SceneBrief.ActKind`,
  `SceneBrief.ActFinishAllowed`, and `SceneBriefBuilder.Build` still contain encounter-frame fallback branches.
  Handoff 06 §1 assigns their removal to Phase 2, once `EncounterFrame` v2 is the single source, but also requires a
  genuinely green guard in Phase 0C. The operator required 0C before Phase 1 and later phases. A subsequent guard run
  reported 119 findings. Do not call Phase 0C green or exempt these branches. The operator chose strict gates: continue fixing
  Phase 0C before Phase 1; do not carry the failing guard forward. Reconcile the frame dependency without claiming
  later phases complete or suppressing genuine findings.
- **IMPLEMENTATION BUG — implicit overture initiator role:** `[code]` `DisplayResponseState.WritesAdvanceStarted`
  substitutes role `other` when its optional initiator-role argument is null. Its production callers are
  `AgentPolicy`, `AdvanceMatrix`, and `StoryletSelector`, each passing the role being examined. The D-527 no-fallback
  contract requires that explicit role; a missing/blank argument must fail instead of guessing. Preserve each
  consumer's role-specific behavior and test all three families. `[code]` The role is now required; the targeted
  consumer filter passed 131/131, with live acceptance open.
- **IMPLEMENTATION BUG — overture role prefix:** `[code]` the same predicate uses `Contains("a: " + role)`, so
  looking for `other` also matches an authored `a: other2` effect. Match the complete role token and verify each
  consumer family; do not let one participant's overture satisfy another participant's debt. `[code]` The predicate
  now matches complete role tokens; all three consumer-family regressions passed in the 131/131 filter.
- **IMPLEMENTATION BUG — encounter-id journal read:** `[code]` `EncounterId` has no JSON-accessible constructor,
  so `ProfileDrivenDivergenceTests.ReadBeatAsync` cannot deserialize a committed `StepPlan` containing an encounter id.
  `DATA-MODEL.md` §0 and §6 require canonical, replayable journal serialization. Six targeted profile tests exposed
  `NotSupportedException`. `EncounterIdJsonConverter` now preserves the existing JSON shape and delegates validation
  to `EncounterId.Parse`; the identity and plan-reading consumer filter passed 91/91. The retry case tests its parser
  directly. The profile filter then reached a separate `ActRungs.CodeOf` error (4 passed / 6 failed); running-app
  acceptance remains open.
- **IMPLEMENTATION GAP — group-act rung codes:** `[code]` six `ProfileDrivenDivergenceTests` previously failed at
  `ActRungs.CodeOf` via `StoryletSelector.LadderGate` with `DRAMA-CFG-002` naming codes `2a, 2b`. The approved
  `group.takes-two` variants write one code for each man (`d527-handoffs/07` §3), while the scalar reader rejects
  multiple codes. The selector calls it while scanning even non-selected candidates; `ActContinuity`, `ActStaging`,
  `AdvanceResponse`, `AgentPolicy`, `ContractBuilder`, `DramaStepPlanner`, `RoomGraph`, and `SceneBriefBuilder` also
  consume it. The identity error previously masked this path; no pre-change execution established when it first failed.
  `[code]` `ActRungs.CeilingOf` separately reads the first effect, and `GroupCollectionCompleteTests` expects a scalar
  `2a`. Participant-aware handling is not yet specified for each scalar consumer; do not silently pick one code or
  change a test to hide the incompatibility. Next: resolve the consumer semantics before changing this shared primitive.
  `[code]` The consumer families also include finish selection, cover, prose and offline migration; `CodeOf` combines
  top-level and check-outcome effects, which may represent mutually exclusive outcomes. Open design questions include
  per-participant code attribution and consent, shared staging/cover/register, partial landing and expansion to 2..N
  participants. One shared encounter and budget do not determine those answers.
  `[code]` After I-65 the profile filter returns 7 passed / 3 failed, rather than six group-code exceptions.
  `SecondOtherManDivergence_HisOwnBeatsDiverge` fails because neither run has the second man initiate within 20 beats.
  Focused reruns show `DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` still reaches the group-code
  exception through `AdvanceResponse.BandOf` / `AdvanceMatrix.ActFailures`, while
  `E4_OneOtherManVsTwo_PlayDifferentNights` fails `SceneBoundary.ValidateRouteRequest` on a second route for
  `enc:6:1`. `[code]` `StoryletSelector.ApplyPrivateRouteReservation` leaves completed-route producers available when
  `FinishPending` is true, while `SceneBoundary.ValidateRouteRequest` rejects any second policy route. The failing
  test's exact reservation path and the correct distinction between an encounter-policy route and a terminal exit
  still need tracing; do not remove either guard speculatively. Attribution and fixes remain open.
- **IMPLEMENTATION BUG — unused candidate-wide ladder scan:** `[code]` `StoryletSelector.LadderGate` builds an
  `implemented` set by calling `ActRungs.CodeOf` on every candidate but never passes the set to `LadderPolicy.Deny`.
  The current policy uses only terminal-finish status; D-462 removes ordering and anti-repeat selection. This unused
  scan could fail an unrelated gate evaluation on a multi-code candidate. The unused scan was removed without
  changing `LadderPolicy.Deny`. The isolated gate regression passed, as did selector/ladder tests (51/51); the
  selector still evaluates other candidates, so this does not resolve multi-code group acts or the failing guard.
- **IMPLEMENTATION BUG — unnamed watcher residue action:** `[code]` `ContractBuilder.WatcherResidueCoverClauseFor`
  substitutes `"the residue action"` when a non-facial-feed finish-resolve storylet has no nonblank authored
  must-include. Its watcher-position caller needs the actual selected action (D-464); the substitute cannot name it.
  The authored clause is now required; absence raises `DRAMA-CFG-002` naming the storylet and field. The facial-feed
  clause remains unchanged; direct, watcher-position, valid-action and facial-feed cases passed in a 106/106
  verifier/contract filter. Live acceptance remains open.
- **IMPLEMENTATION BUG — contract garments and prologue metadata:** `[code]` `ContractBuilder.Build` constructs a
  garment list, but `DramaStepOrchestrator` previously substituted an empty list if that result was null. Separately,
  `PrologueAspectProgress.ForStep` returned `new ContractSet(positions)`, discarding the input's garments, frame and
  staging; the orchestrator reads staging after this call. The transformation now preserves metadata and a null
  builder garment list fails `DRAMA-CFG-003`, while a valid empty list remains valid. The metadata regression failed
  before the change; the prologue/orchestrator/contract filter passed 124/124 afterward. Live acceptance is open.
- **OPEN INVESTIGATION — retry policy context:** `[code]` the normal orchestrator commit supplies
  `PolicyContext(catalog, driftState, settings, recent)` to `CommitInput`; `RetryProseCoreAsync` calls
  `StateCommitter.Commit` without `EncounterPolicyContext`. This can select the non-policy boundary path on retry.
  `[code]` The normal commit also includes `finishEffects` while retry omits them; shared closure reads finish facts.
  Context wiring alone would not prove retry parity. Next: determine how to reuse the original recorded decision and
  effects without re-drawing or inventing them, then prove both paths; do not weaken the shared-finish guard.
  `[code]` The chosen finish key is recorded in a `finish-choice` call, not as `FinishChoice` in `StepPlan`;
  `FactsJson` combines engine, prose, operator and downstream-derived facts. Retry also omits act-continuity, cover,
  ignition, attempt and situation effects, additional advance targets, and staging/wardrobe/frame facts. Copying all
  old facts would retain old prose consequences; re-deriving a finish would redraw a decision. A typed, durable
  planned-input record and explicit behavior for existing v2 journals need design before implementation.
- **IMPLEMENTATION BUG — same-step shared boundary membership:** `[code]` `OpeningThirdParticipants` can add bound
  other men to a pair-originated open fact, while the in-memory open was previously stored as a pair; a same-step
  non-policy close then omitted those additional participants. `SceneBoundary` now keeps that open as a group through
  same-step stamping and closure, and uses stamped step facts when closing its acts. The explicit-end and discovery
  regressions failed before the change and passed afterward; boundary, policy, registry and orchestrator tests passed
  97/97. Policy-context retry reachability and live shared-encounter acceptance remain unproven. The separate
  `third ?? []` scanner finding has since been removed by requiring the supplied list; participant-source completeness
  remains open: `[code]` `Apply` reconstructs groups from prior state, while
  `PolicyCloseReason` considers current-step join facts and may close on an independently resolved `EndsEncounter`.
  A same-step join followed by pair-close may therefore omit the joining participant; no guard excluding that
  combination was found. A follow-up change is in progress with join/close tests; its departure path needs additional
  proof because `[code]` `PairState` reads open/close facts and a close naming only remaining members could leave a
  departed pair open. A close naming a joiner has the opposite risk: `PairState` does not count the join as an open,
  so that close could cancel a later pair open. The reference requires preserving participant history. Test the
  shared selector and orchestrator consumers; do not exempt the scanner finding yet. The initial membership fold
  inferred v1 from absent identities; the follow-up replaced that with a v2-only lifecycle reader and an explicitly
  named legacy reader. The headless path now carries authored encounter policies. The orchestrator's expanded focused
  consumer filter passed 185/185, including new producer-to-reader tests; after a fixture correction the supplemental
  filter remains red at 124 passed / 4 failed. Three failures concern group rungs; the fourth is an existing
  start-rung test/source contract conflict, without a pre-change test run. Next: resolve those failures before
  accepting this shared-primitive change.
  The operator approved the headless dependency within Phase 0C; the strict phase gate remains.
- **IMPLEMENTATION BUG — exposure environment source selection:** `[code]` `ExposureContextReader.Read` accepted an
  optional caller-supplied environment and otherwise resolved one from the scenario. The D-527 no-fallback rule
  (`d527-handoffs/06` §1) prohibits alternative source-selection paths. Both existing production routes must use the
  same `SceneBriefBuilder.SelectEnvironment` authority without a hidden null-driven branch. The reader now resolves it
  unconditionally; the gate and orchestrator tests are in the 66/66 combined targeted run.
- **SCANNER CLEANUP — optional commitment target:** `[code]` `OpenCommitments.For` substituted an empty-string
  dictionary key for an absent optional target, although `AimedAt` already normalizes empty targets to null. The key
  now retains the nullable target directly without changing which commitments collapse (D-179); this removes two
  sentinel substitutions without guessing an agent. The commitment and orchestrator tests are in the 66/66 run.
- **IMPLEMENTATION BUG — room graph labels:** `[code]` `RoomGraph.Describe` substituted raw ids for unresolved
  sightline endpoints, although `PayloadSchemaValidator` requires a vantage source and a vantage-or-zone destination.
  The D-527 no-fallback contract requires invalid referenced configuration to fail explicitly. This concerns an
  authored but invalid endpoint, not an absent sightline; missing sightlines remain unproven cover, never blocked.
  The reader now fails `DRAMA-CFG-002`; room-graph, content and scene-prompt consumers passed 30/30.
- **SCANNER CLEANUP — display-family sentinel:** `[code]` `AgentDirector.Decide` substitutes an empty family when
  `DisplayFamilies.FamilyOfStorylet` has no family. The shared display-family contract treats null/blank as no family;
  consumed families are derived from real displayed facts. Check presence before membership instead of manufacturing
  an empty family, preserving the D-260 per-family rule. The consumer filter passed 27/27.
- **IMPLEMENTATION BUG — orchestrator character dimensions:** `[code]` `ClaimModeReadings` and the
  `SituationModifiers`/`SituationModes` dimension helper substitute zero for missing required character dimensions,
  contrary to DQ-13 and handoff 06 §1. The source is accepted genesis-seeded agent state; preserve legitimately
  absent optional roles, but fail `DRAMA-CFG-002` when a required present actor or dimension is missing.
- **SCANNER FALSE POSITIVE — scene-open counter:** `[code]` `DramaStepOrchestrator` adds the Boolean
  `SceneOpens ? 1 : 0` increment to the scene number. Both numeric branches encode a count, not a missing value;
  handoff 06 §1 bucket 5 permits narrowly tested counter classification. The scanner now recognizes this expression
  narrowly; scanner/guard tests returned 66 passed / 1 failed (150 guard hits). No numeric ternary blanket exemption.
- **REDUNDANT CLAMP — writer memory:** `[code]` `DramaPromptBuilder.MemoryBody` rejects a negative configured
  `ExcerptOlderBeats` before applying `Math.Max(0, tiers.ExcerptOlderBeats)`. Remove the redundant clamp and keep the
  explicit configuration error; do not change empty-memory behavior or clamp classification generally. The clamp was
  removed; the prompt-builder filter passed 42/42 and the guard reports 148 findings.
- **SCANNER FALSE POSITIVES — writer-memory character count and index:** `[code]` `DramaPromptBuilder` adds either
  the omitted marker's character length or zero to a required length and returns `-1` as the no-next-index sentinel.
  Both are arithmetic/index results, not missing RP configuration. Classify only the exact proven expressions;
  numeric behavior defaults and unrelated clamps must remain detectable. The scanner/legacy filter passed 67/67;
  the guard still reports 146 findings.
- **SCANNER FALSE POSITIVE — prompt-budget diagnostic name:** `[code]` `DramaPromptBuilder.Add` uses
  `diagnosticName ?? configName` only to label the `DRAMA-BUD-001` exception; the budget and prompt section still use
  their own configured values. `FallbackScanner` recognizes only that exact exception context, with altered path,
  exception and behavioral-use negatives; scanner/legacy tests passed 93/93. The Drama guard has not yet been rerun.
- **SCANNER FALSE POSITIVES — memory-field and finish-error labels:** `[code]` `PayloadSchemaValidator` and
  `DramaStepOrchestrator` use the respective coalesces only in `DRAMA-CFG-002` and `DRAMA-FINISH-001` exception text.
  The scanner recognizes exact path and error contexts, with changed-code, behavior and adjacent-fallback negatives.
  Scanner/legacy tests passed 95/95; the Drama guard has not yet been rerun.
- **IMPLEMENTATION BUG — exposure state bonus:** `[code]` `ExposureRisk.Of` clamps configured
  `StateBonus.MaxTiers` to zero, while `PayloadSchemaValidator` requires a nonnegative value. Runtime callers must
  receive an explicit `DRAMA-CFG-002` for negative input; valid configured zero and positive values must not change.
  `[code]` The runtime check is implemented and the exposure consumer filter passed 52/52. The separate other-man
  delta bounds need their own policy analysis and are not part of this slice.
- **IMPLEMENTATION BUG — omitted exposure state-bonus maximum:** `[code]` `ExposureStateBonusSettings.MaxTiers` is a
  nonnullable `int`; `DramaJson.Options` does not enforce required constructor parameters, and the schema validator
  previously checked only its numeric range. `PayloadSchemaValidator` now requires explicit JSON presence and fails
  `DRAMA-CFG-002` for omission; authored zero remains valid. Schema/exposure consumers passed 142/142.
- **PARTIAL — affair-placement dimension absence:** `[code]` `AffairPlacement.Dimension` now requires dimensions for
  present agents. The targeted filter returned 19 passed / 6 failed: `OccupancyTests` fixtures omit wife's
  `disposition.dominance`. After the approved fixture repair, it returned 21 passed / 4 failed because test locations
  omit required `EncounterRisk`; their pre-change status was not measured. With approved explicit test-location values,
  the filter passed 25/25. `AffairContext.RiskTolerance` now represents an absent other man explicitly, includes
  present zeroes in the pair average, and rejects partial or out-of-range risk inputs; the expanded filter passed
  32/32. A further selector/orchestrator/headless consumer filter returned 108 passed / 15 failed due to
  orchestrator fixtures lacking `disposition.dominance`; after fixture repair, the filter expanded to include retry
  consumers passed 128/128. **Regression found:** `disposition.dominance` has no authored Drama dimension definition
  and `AffairContext.WifeDominance` had no Drama consumer. The new read incorrectly required it in live sessions.
  The unused field/read and artificial dominance fixture values were removed; the expanded consumer/retry filter passed
  129/129, including a real-shaped fixture without that dimension. Running-session acceptance remains open.
- **OPEN — private-channel limits:** `[code]` `DramaPromptBuilder` and `DeterministicVerifier` read nullable
  `BeatContract` limits and substitute `ContractBuilder`'s code constants. `PlanRecords` documents that convention.
  The `EngineSettings` payload and authored engine settings contain no private word/sentence target fields. A no-default
  repair must establish a persisted, UI-backed source and update the producer and every consumer together; do not
  silence the guard by preserving the constants under another name. Existing v2 plans can omit these fields:
  `RetryProse` reuses recorded plans, and `RetryStep` truncates before re-entering play. An explicit compatibility
  decision and a preflight before any truncation are needed; replay/inspection must preserve historical plan bytes.
  `[code]` `TempoBounds` configures only scene word targets, not private targets; both that schema and the existing
  engine settings lack the required private fields. Normal, display-witness and watcher contracts omit targets;
  watcher POV supplies a word target but not sentences. The verifier checks the word maximum, not sentence counts.
  Next: specify persisted position-specific targets and v2 retry compatibility without rebinding historical plans.
- **OPEN — scene-brief guard dependency:** `[code]` `SceneBriefBuilder` chooses between exposure and frame environment,
  falls back from act count to total committed beats, and derives pair-alone when not supplied; `SceneBrief` also
  chooses between encounter and current situation. Resolving the already-existing opening policy frame before the
  brief may address its budget timing, but does not by itself resolve the other source-selection contracts or the
  Phase 2 frame dependency. Do not move fallbacks into callers or suppress them.
- **OPEN — missing affair context:** `[code]` `LocationMap` and `StoryletSelector` pass `AffairContext.None` when no
  affair context is supplied for risk-scored routes. This is a ternary source substitution, not one of the scanner's
  reported coalesces. `HeadlessSimulator` omits window, traffic and discretion; the two previews omit context entirely.
  `AffairAmbientFor` selects the opportunity partner separately from `AffairPlacement.Ambient`'s other-man selection,
  so the two can differ. `SceneBriefBuilder` uses authored environment opportunity when the dyad reading is absent,
  but the live affair reader does not. Before replacing these paths, resolve the window source, which bound other man
  supplies its dimensions, and quiet-house semantics; do not treat fixture-only defaults as live state.
- **OPEN — scheduler round parity:** `[code]` `AgentDirector.Decide` substitutes an empty round when none is supplied.
  Live `RoundActedAgents` reconstructs from committed plans but resets at three actors; `HeadlessSimulator` maintains
  its own round and uses the configured principal count, while two editor previews omit the round entirely. D-014
  principal completion and D-018 proposer exhaustion are distinct; D-223 excludes historical missing epochs from any
  round, but `ReactionRoundTests.CountsALegacyBeatThatCarriesNoEpoch` asserts the opposite. `[code]` Preview snapshots
  do not carry the committed plans needed to reconstruct a round. Next: resolve the historical-test conflict and
  principal/proposer boundary semantics, then supply equivalent committed history across consumers without inventing
  a preview round.
- **IMPLEMENTATION BUG — unassigned verifier clause:** `[code]` `MustNotDeviations.Resolve` and `Corroborated`
  previously used the first must-not clause when a model verdict could not be matched. Unmatched verdicts now retain
  their quote with explicit unattributed diagnostics; hard-class and negative-must-include handling remain. The
  repair-loop regressions cover both an uncorroborated unrelated quote and a semantic hard-class finding; the combined
  boundary/verifier filter passed 159/159. Live acceptance remains open.
- **IMPLEMENTATION GAP — observability fixture place clause:** `[code]` the broader must-not consumer filter returned 124 passed,
  1 failed, and 1 skipped: `ObservabilityGateTests.ProseOriginatedObservableFact_ViolatingAMustNotClause_CommitsWithTheNamedDeviation`
  fails on a missing Living room must-include because its scripted scene names no place. No pre-slice execution of
  this test is recorded. Its scripted scene now names the place; deviation assertions are unchanged. The expanded
  must-not/verifier filter passed 125 with the pre-existing skip
  `ExclusivePairContractTests.LadderContract_SplitsTheDeclarationAcrossMustIncludeAndMustNot`; live acceptance remains open.
- **SOURCE + TARGETED TESTS — malformed display-response entry:** `[code]` `DisplayResponseMap.For` preserves a
  missing pair as `None` and rejects a matching null response with `DRAMA-CFG-003`, naming the pair. The
  `AgentDirector.Decide` consumer and display/advance/selector filter passed 134/134 after a 122/122 baseline.
  Running-session acceptance remains open; the Phase 0C guard remains red with 119 findings.
- **OPEN — verifier hand-finish clause:** `[code]` `DeterministicVerifier.CheckHandFinishTargetAsk` substitutes a code
  constant when the plan has the hand-finish include but lacks its matching must-not; `ContractBuilder` emits both.
  Next: verify all producer and historical-retry contracts before requiring the must-not explicitly; do not weaken the
  verifier or silently rewrite recorded plans.
- **REMOVED — unreachable legacy selection block:** `[code]` The uncalled private
  `DramaStepOrchestrator.AgentDirectedSelection` and core, including the unreachable pre-planner block, and three
  exclusive private helpers were removed after caller and reflection searches. The live planner and separately tested
  internal helpers remain. The orchestrator/retry/ignition/planner filter passed 64/64. The guard still fails with
  124 findings; no running-session acceptance has occurred.
- **REMOVED — repeated live selection:** `[code]` `DramaStepOrchestrator.PlayStepAsync` now consumes the planner's
  existing `SelectionOutcome` through `StoryletSelector.RequireResult` instead of re-running selection after an empty
  outcome. A null result raises `DRAMA-SEL-001` using the original eligibility report; a selected result is unchanged.
  Selector/orchestrator/planner tests passed 92/92; the original report and selected-result identity have focused tests.
  The existing orchestration test harness cannot distinguish a deterministic re-run without an extra test seam. Running acceptance
  remains open.
- **SOURCE + TARGETED TESTS — reservation role sentinel:** `[code]` `StoryletSelector.TrySelect` rejects blank
  `RequiredCastRoles` entries with `DRAMA-CFG-002`, and theme reservation tests membership only for an actual initiator
  role. World initiators remain roleless. Selector tests passed 47/47. The wider filter returned 46 passed / 5 failed
  before the validation tests and 52 passed / the same 5 failed after; the failures are listed in `VERIFICATION-LOG.md`.
  Their causes are not attributed to this change. The Phase 0C guard remains red and live acceptance is open.
- **SOURCE + TARGETED TESTS — two reservation-filter fixtures:** `[code]` `FacadeTableauTests` now uses projected
  Party room assets for the tableau test, and `EscalationIsNeverExcludedTests` supplies the existing authored
  `DramaFixtures.FinishPolicy()`. Both failures occurred before the reservation edit; the two-test filter passed 2/2.
  The wider filter returned 54 passed / 3 failed; all three failures need retired spark content and remain open.
- **DESIGN GAP — exposure other-man delta:** `[code]` `PayloadSchemaValidator` accepts
  `exposureRisk.otherMan.maxTierDelta` from 0 through 3, while `ExposureRisk.Of` caps the effect at one regardless
  of a configured 2 or 3. The exposure plan requires a bounded configured modifier but does not state how a
  score selects a magnitude. Do not silently choose a formula or misclassify the hardcoded cap as an index clamp.
  The attempted implementation was stopped before edits; resolving this needs a defined score-to-magnitude rule.
- **IMPLEMENTATION BUG — null journal encounter id:** `[code]` `EncounterFrame.FromFact` sends a present null
  encounter value to `rawEncounter.ToString()`, throwing a null-reference exception instead of its established
  `DRAMA-CFG-003` invalid-fact diagnostic. Preserve valid v1 decimal and v2 string cases and fail invalid types
  explicitly; this is journal validation, not a permission to substitute an encounter id. The null case now fails
  `DRAMA-CFG-003`; frame/identity/registry/boundary tests passed 69/69.
- **SCANNER FALSE POSITIVES — bounded collection/string indices:** `[code]` `StoryletSelector` bounds the start index
  for its recent-list window, and `GarmentClaimGrounding` bounds a string-search start index. These are index
  arithmetic, not substitutes for missing behavior settings. Classify only the exact proven call shapes and keep
  neighboring configuration clamps detectable. Exact line contexts are now recognized; scanner/legacy tests passed
  89/89 and the guard remains red with 143 findings.
- **IMPLEMENTATION BUG — test fixture:** `DramaStepHarness.BuildEngineSettings` omits the required `finish` payload;
  `PayloadSchemaValidator.ValidateEngineSettings` requires it. This prevents the three inspector tests from reaching
  their assertions. The fixture now supplies existing `DramaFixtures` finish, encounter and policy data; the inspector
  tests pass in the 47/47 combined repair filter. The shared-fixture consumer run then exposed 34 failures because
  the fixture creates a schema-v1 session that the live-play gate correctly rejects (`DRAMA-MIG-001`); live fixture
  sessions now use schema v2, while the explicit legacy-gate test sets v1 itself. The same shared-consumer filter is
  now 43 passed / 14 failed: scripted scenes miss current required place/continuity clauses and some request predicates
  expect old prompt shapes (`DeterministicVerifier.CheckContractClauses`; `OutcomeSeamTests`;
  `ProseContradictionRepairTests`). After aligning test inputs and predicates without weakening the verifier, a combined
  filter is 221 passed / 1 failed: the remaining close-relocation test expects summary validation that current intent
  forbids. The operator approved aligning that test with D-192; summary/scene relocation tests passed 17/17, followed
  by 238/238 combined affected consumer tests. No runtime default was added; the Drama fallback guard remains red.
- **IMPLEMENTATION BUG — legacy fallback:** `SceneVideoPromptTriggers.Apply` treats a missing LoRA list as empty,
  contrary to the no-fallback guard described in `d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md` §1.
  The operator approved rejecting null and updating its existing test; an explicitly empty list remains valid. The
  legacy guard and trigger tests pass in the 47/47 combined repair filter; the Drama guard remains open.
- **IMPLEMENTATION BUG — missing state dimensions:** `AffectMood.Read`, `OpeningSituation.Dimension`/`Dyad`, and
  `RegisterClause.Dimension` substitute zero for absent dimensions, contrary to DQ-13 and
  `d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md` §1. The operator approved making missing required
  genesis-seeded agent and dyad dimensions fail explicitly while preserving genuinely absent roles. The changed readers
  use `RequiredDimension.Read` and the targeted consumer filter passed 140/140; the broader Drama fallback audit remains
  open. Three unrelated prompt-string assertion failures were observed in a broader run, without a prior baseline run.
- **IMPLEMENTATION BUG — post-encounter and consent dimensions:** `PostEncounterState.Dim`, `PostCrossing.Dim`, and
  `StoryletSelector.ApplyConsentFrame` silently substitute zero for missing dimensions, contrary to DQ-13 and
  `d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md` §1. The operator approved using seeded agent state and
  `DRAMA-CFG-002` for missing required dimensions while retaining the genuine no-husband path. The before-change
  consumer filter was 137 passed / 1 pre-existing skip; the combined affected filter passed 367 / 1 pre-existing skip.
  Read-only review found no significant issue. The broader fallback audit remains open.
- **IMPLEMENTATION BUG — watcher control:** `[code]` `ContractBuilder` defaulted missing watcher control to Engine,
  and the orchestrator read the cast flag rather than the session's control map. Open and concealed watchers now use
  `SessionSettings.AgentControl`; missing/invalid controls fail `DRAMA-CFG-002`. `WatcherPovContractTests`,
  `SceneFrameContentTests`, `DramaStepOrchestratorTests` and `GenesisCatalogBuilderTests` are in the 155/155 targeted
  consumer run. The separate Drama fallback guard remains red with 162 findings; this is not live-session proof.
- **IMPLEMENTATION BUG — invalid route/spark inputs:** `[code]` `ExposureRoutePlanner` substituted a generic label
  for a missing blocked-gate reason, and `SparkFormulas.Evaluate` returned zero for a nonnumeric result. Both now
  fail `DRAMA-CFG-002`; valid routes and numeric scores retain their behavior. The affected-consumer filter passed
  205/205. `StoryletSelector.ApplyExposureRequirement` also rejects missing/blank blocked gate reasons;
  `ExposureStateTests|PrivateRouteTests` passed 29/29. The guard last reported 161 findings and live acceptance remains open.
- **TEST/PACK MISMATCH — spark integration:** `[code]` three `OrchestratorEmergentSelectionTests` require eight
  theme-chain sparks, but the currently seeded pack contains no matching theme-chain entries, so their ignition report
  is null. `SITUATION-MODEL-MIGRATION.md` §1 and D-272 retire these old sparks and call for replacement of the old
  theme suite. A pre-change run was not captured. Do not invent a fixture and claim that the current pack was tested.

## Open issues

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-19 | A claim beat planned her REFUSAL while the journal held the accepted arrangement (`accepted` f3:11+f4:6, `husband-allows`, live stag-vixen) - session `882f9755` step 6 wrote Dean's unilateral ask and her refusal onto a night the couple had already arranged | **IMPLEMENTATION BUG (three parts)** - (a) `ClaimModeReadings` reads `Arrangement` from the static `ScenarioSetup.Arrangement` while the beats that make an arrangement in play write `accepted`/`encouragement-known` FACTS, so D-063's stated input ("her dimensions plus the arrangement and the live themes") is dead for two of its three terms; (b) the theme flags scan fact ids for the prefix `theme.` (a dot) which the engine's hyphenated vocabulary (`theme-ignited`, `ThemeIgnition.IgnitedFactType`) can never match; (c) neither claim beat self-gates on the journaled answer the way `stag.propose` does, and `om.claim` never even declared the husband its own description pushes | D-063 (B-170 D063-CLAIM-MODES-HANDOFF section 2; `ClaimModes.cs`), DATA-MODEL 3.2 `FactType` `theme-ignited` | **RESOLVED 2026-12-01 (D-154)** - the live-theme flags read the journal through one reader (`ClaimModes.ThemeLive`), `om.claim` declares the husband (non-rendering, so the beat asks in front of him), and both claim beats gate `not exists(fact('accepted', {a: husband, b: wife}))` at the converter; pack 1.9.10, dev DB reseeded. Evidence: `ClaimModesTests.ThemeLive_*`, `PackValidityTests.ClaimBeats_RetireOnceTheArrangementIsAccepted` |
| I-20 | The prose walked three characters to the patio; the map moved one (session `882f9755` steps 5-6), and `presence:other` + `together(wife, other)` refused every sanctioned-arc continuation - 94/266 candidates | **IMPLEMENTATION GAP** - the `moved` fact type carries the right semantics (`presenceEffect: Move`, `loc` arg) and the extraction emitted it at step 3, but the extraction prompt states no relocation rule: nothing tells the model that a walk-out is a move for EVERY walker, so step 5 reported one `arrived` and left the pair's location stale | DATA-MODEL 3.2 `FactType` `moved`/`arrived` `presenceEffect`; `ExtractionPromptTemplate` | **FIXED 2026-12-01 (D-153, prompt + hints) - NIGHT PENDING** - the extraction system prompt and the `moved`/`following` hints state the every-walker rule (`ExtractionPromptTemplateTests.RelocationRule NamesEveryWalker`). Acceptance = a night whose beat-after-walk-out shows the walkers in the new place and the `together`-gated beats eligible again |
| I-21 | A night that had accepted the arrangement (`882f9755` steps 3-6) had no beat that put the couple's proposition to the other man - the only claim shape was `om.claim` (him asking her, directly, to cheat), so the draw could only fall to the affair track | **DESIGN GAP, resolved by the operator's ruling (2026-12-01, verbatim in D-156): two situations, two beat shapes** - the couple asks HIM and HIS answer is the decided uncertainty; the other man asking her to cheat stays the standard and retires once accepted (D-154). Landed as the `stag.husband-offers`/`stag.wife-offers` acts + the `offer-answered` fact + the family gate | the D-156 ruling; STAG-COMPLETE's family conventions (`StagActConverter`); DATA-MODEL 3.2 `FactType` | **RESOLVED 2026-12-01 (D-156, pack 1.9.11)** - `StagOfferTests` (5 proofs: the ask exists/is one-shot/reachable, his answer from his numbers, the four modes' before/after on his yes, his decline closes the family); the acceptance night pending |
| I-12 | `DRAMA-CFG-002 fact arg value 'Dean' must be a string or decimal` | **IMPLEMENTATION BUG (two parts)** - (a) a fact read back through the journal has its args deserialised as `JsonElement` nodes, not CLR strings/decimals, and `DramaPromptBuilder.FormatArg` accepted only `string` and `decimal`, so the prompt threw on a value that *was* a string. (b) The same mismatch silently broke fact matching: `exists(fact('desire-spoken', {a: wife}))` compares a JSON node against a bound string and answered false, so an arc milestone on a replayed fact never fired | DATA-MODEL 6.3; ARCHITECTURE-V2 §14 | **RESOLVED** - `FormatArg` accepts `JsonElement` string/number, and `StateCommitter` normalises replayed fact args to CLR values on absorb (the serialised form is unchanged, so the canonical hash is unaffected). 796 drama + 44 architecture tests passing |
| I-18 | `ladder.1a` is rejected with `boundaryHit` even after the scenario removed the boundary | **IMPLEMENTATION BUG** - `ScenarioSetup.boundaryRuleIds` was only VALIDATED: `DramaStepCatalog` checked that every declared id existed and then applied **every** boundary rule in the catalog. So `boundary.no-same-sex`, a legacy global default, filtered every scenario regardless of what the scenario declared, and the LLM verifier read an ambiguous two-person scene as same-sex and stopped the beat | DATA-MODEL `ScenarioSetup.boundaryRuleIds`; ARCHITECTURE-V2 �11.1 | **RESOLVED** - the scenario's declared ids are the boundary set; a catalog rule is a library entry, not an automatic filter. A scenario that declares none has none |
| I-11 | Turn 2 fails: `DRAMA-CEL-003 agent 'Ken' does not exist` | **IMPLEMENTATION BUG** - a fact argument typed `Agent` was validated only as "a non-empty string", so a display name from the model ("Ken") went straight through. Commit stage 2a then applies the FactType's own effects (`add(agent(a).sex.libido, 1)`), and `agent(a)` with a name throws mid-commit, stopping the session | DATA-MODEL 3.2 (`FactArgType.Agent`); ARCHITECTURE-V2 §14; §7 stage 10 | **RESOLVED** - `ExtractionOutputParser.ReadArgs` resolves an Agent-typed value to the agent id, matching first by id then by display name; a value matching neither is left as written, because a fact may name a character who is not rendering this beat. Evidence: `ExtractionAgentArgumentTests` (name resolves, id kept), 796 drama + 44 architecture tests passing |
| I-10 | Step 1 of a new session fails: `DRAMA-EXT-001 ... proseLoadBearing: the prose originated the load-bearing Disclosure fact 'asked'/'desire-spoken' that the plan did not decide` | **IMPLEMENTATION GAP (now resolved by operator decision)** - the prose writes what a character says, extraction reads it as a load-bearing fact the plan never named, and the reconciler threw the step away. With `Disclosure -> RejectStep` (ARCHITECTURE-V2 §13's *recommendation*), (a) the very first honest line of dialogue killed the session and (b) every beat without a declared outcome could never pass | §13 vs the operator's requirement (2026-11-06): "the story should flow... it should NOT throw exceptions and just stop the session" | **RESOLVED** - `VerifierPolicy.perClass` now rejects only the hard limits (`Boundary`, `Format`, `Leak`); `Crossing`, `Disclosure`, `Perception`, `Commitment`, `Presence` accept **with a journaled deviation**. Evidence: `BeatChangesTheWorldTests.FirstStep_ProseOriginatedDisclosure_CommitsInsteadOfStoppingTheSession` (first step, `wife.socialize`, no outcomes, prose-originated Disclosure -> step commits, fact kept) and the seeded catalog's `perClass` |
| I-01 | Five turns pass and nothing in the world changes | **IMPLEMENTATION GAP** - the check/outcome/effect mechanism exists (§11.4: `StateCommitter` stage 1 applies the storylet's effects and each committed outcome's effects) but the character and agenda storylets declared no outcomes, so no fact or dimension ever moved. I-10 also means the prose's own facts were being discarded | ARCHITECTURE-V2 §11.4, §11.14 | **RESOLVED** - every agenda beat declares one check with two branches: `lands` writes the fact its agenda tag implies, `falls-flat` commits the refusal's consequence (§11.6). The taxonomy is one table keyed by agenda tag rather than authored beat by beat. Evidence: `om.brag` writes `desire-spoken`; `BeatChangesTheWorldTests` proves the committed fact and the `arc.affair` instance it starts |
| I-13 | One beat rendered as two contradictory scenes; the initiator often absent from its own prose | **IMPLEMENTATION GAP** - each rendering position built its prompt from the state alone, so nothing tied them to the same moment. One step had Ken dealing cards in the guest room and Dean dealing in the game-room | ARCHITECTURE-V2 §12.3 | **RESOLVED** - `RepairLoop` passes the accepted text of earlier positions into later ones as a `SCENE SO FAR` section requiring the same room, minute and conversation |
| I-14 | Every character wrote in the same register; `Guest 2` appeared as a name in prose | **IMPLEMENTATION GAP** - `CharacterDefinition.voice` was declared, described in the editor as "the renderer reads it with the selected presets", and never consumed; and the setup named the background cast `Guest 1..3` | DATA-MODEL 3.2; §12.3 | **RESOLVED** - the voice travels from the catalog's `Voices` map into `ActorFrame.Voice` and renders first in the self section (test: `Build_CarriesTheCharactersAuthoredVoiceIntoItsSelfFrame`); the cast is Graham, Priya, Marcus and Dana |
| I-15 | The reader close re-narrated the beat and was overwritten | **IMPLEMENTATION GAP** - the close template asked the model to "synthesize the moment the positions just played", which invites a replay | ARCHITECTURE-V2 §7 stage 8 | **RESOLVED** - the close must not re-narrate; it says what the moment costs, changes or forecloses, in three sentences at most |
| I-02 | A session cannot end: `DRAMA-CFG-002 no arc instance rests in a basin` | **DESIGN GAP (ambiguous)** - §11.12 says "the timeline end, or every active arc instance resting in a basin, schedules a closing storylet chosen by the basins". It does not say whether the timeline end alone suffices when no arc exists. `CompletionCheck` currently throws. Since I-01 a session that plays an agenda beat now does start an arc, so this is reachable only when no milestone fact is ever written | ARCHITECTURE-V2 §11.12, A-17, A-42 | open - operator decision needed |
| I-03 | Themes are not in the new engine (17 legacy themes, 336 guidance notes, 85 phase-guidance rows) | **IMPLEMENTATION GAP** - A-39 defines the conversion (theme -> tendency bundle: tag weights + arc recognizers); the pack carries only 3 tendency bundles and none of the guidance | ARCHITECTURE-V2 A-39, §11.5 | open |
| I-04 | No scenario opening and no main-character introduction | **DESIGN GAP** - the Drama prompt has sections for System/Self/Location/History/Beliefs/Contract/Style/Format and no scenario-guidance section. The legacy system had `OpeningGuidanceText` + `ScenarioGuidanceSlot`. The new design never replaced it | ARCHITECTURE-V2 §12.3; legacy `ScenarioGuidanceSlot` | open - operator decision needed |
| I-05 | Scenario locations carry slugs where legacy GUIDs belong, so no Asset/Production Studio link | **IMPLEMENTATION BUG** - `ScenarioSetupConverter` passes `legacyLocationId: "game-room"` instead of the legacy GUID | DATA-MODEL location payload; CONTENT-MIGRATION-PLAN | open |
| I-06 | A scenario with no Drama setup cannot be played (Campground) | **IMPLEMENTATION GAP** - `ScenarioSetupConverter` hard-codes The Party's cast and seven locations; nothing derives a setup from an existing scenario | CONTENT-MIGRATION-PLAN fate map; I-15 (content ships with the code) | open |
| I-07 | Beat dwell was hard-coded per turn; a sixteen-hour night died in six beats | **RESOLVED** - tempo carried minutes and `WorldAdvancer` drew from it. Now tempo is mode + word target, the storylet declares its duration and gap, and the envelope keys to the span fraction | TIME-TEMPO-GRANULARITY.md | fixed |
| I-08 | Elision gaps are computed but unwired | **BLOCKED BY I-01/I-02** - reaching the timeline end without an arc triggers I-02. Unwired rather than left as dead code (P8) | TIME-TEMPO-GRANULARITY.md §4 | blocked |

## D-508 classification (2026-12-20, display answer is not pair acceptance)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-36 | Step 3 `display.reach-up`/`display-answered {how: taken}` then step 4 `act.grind.through-cloth.other.hesitant` won before the other man's own answer; D-294 `ServingAct` could also override a higher-utility display/approach | **IMPLEMENTATION BUG** - D-447's `HasDisplayAcceptance` treated a display answer as pair consent, while D-294 contradicted the pre-encounter design (D-442: `ServingAct` must not override an approach in the pre-scene) | D-442-PRE-ENCOUNTER-REFACTOR §3; D-399/D-445; session `72718500` steps 3-4 [journal] | **IMPLEMENTED (D-508).** `DisplayResponseState` is the one display-response reader; `PhysicalContact` routes all contact through `AcceptedAdvanceGate`; `opening:display-response-owed` blocks contact until a later engine `advance-started {a: other, b: wife}`; D-294 `ServingAct` removed; `AdvanceResponse.LatestVerdict` excludes display verdicts; `om.flirt`/leading-question/proposition author `advance-started`; `om.touch` requires it and no longer writes `display-answered`; inspect projects the debt/overture. Isolated targeted union **160/160**, pack **960** valid. **Follow-up D-520**: the ordinary proposal path still let `om.pursue`/gaze win while debt was owed (session `0a0ccf43`); `WritesAdvanceStarted` now constrains the other man's proposal to eligible response overtures, with no ordinary-pursuit fallback; related union **202/202**. Operator app session acceptance owed for both. |

## Closed

| id | symptom | classification | resolution |
| --- | --- | --- | --- |
| I-09 | Test coverage was green while the operator path was broken | **PROCESS** - scripted clients supplied facts directly, so the real effect path was never exercised | P5 added; a first real-path test is required with I-01 |

## How to use this

1. A symptom arrives. Find it here or add it.
2. Classify it with a citation. If you cannot cite the behaviour, the spec has not been read yet - read it.
3. DESIGN GAP: stop and ask the operator. IMPLEMENTATION: fix the code, never the spec.
4. Close an issue only with evidence in the row - a test name, a query result, a journal row, a page state.

## Resolution 2026-11-08

- I-06 **RESOLVED** (IMPLEMENTATION GAP). `ScenarioSetupConverter` now converts every registered scenario from its own row: The Party keeps its authored setup, and Campground Intimacy has a ScenarioSetup, five CharacterDefinitions, a `timeframe.campground`, and twelve Campground-scoped world/ambient storylets. The shared world/ambient/agenda prose was made setting-neutral so both scenarios read correctly. Evidence: `ScenarioSetupConverterTests.Convert_Campground_DerivesCastLocationsAndPremiseFromItsOwnRow`, `PackSeedingTests.Pack_CreatesARealCampgroundSession_AndLoadsItsOwnStepCatalog`, `PackSeedingTests.Pack_CampgroundGenesis_AndThePrologue_PlayThroughTheRealContent`.

## Resolution 2026-11-08 (themes)

- I-03 **RESOLVED** (IMPLEMENTATION GAP). The nine distinct legacy theme families are now content: one deduplicated `TendencyBundle` per family (Exhibitionism V3, Brief Disappearance V3, Public Discovery, Public Facade V4, Public Facade & Exhibition, NTR Open World, Spontaneous Threesome Exclusion V4, Stag & Vixen, The Wife's Reawakening) and five state-driven situations per family carrying the BuildUp, Committed, Approaching, Climax and Reset concepts, plus a `theme-step` fact. Version siblings are recorded in provenance and deliberately not duplicated. Both scenarios offer all nine tendencies. Evidence: `ThemeConversionTests` (9 bundles, 45 storylets, no `-v` ids), `ThemeReachabilityTests` (all 45 preconditions reachable), `SelectionVarietyTests.TwentyBeatNight_BreaksTheLadderChain_AndStillEscalates` (themes emerge in real play).

## Open issues (2026-11-21, genesis preset review)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-19 | On the genesis review screen, choosing `sexself.cuckold`, `sexself.sharing`, `sexself.swinger` or `sexself.exhibitionist` for an agent that also has a `wife.*` / `husband.*` / `om.*` personality preset fails Save with `GEN-007 ... presets declare dimension 'disposition.compersion' more than once; one source per value` | **DESIGN GAP (operator-authorised 2026-11-21)** - B-193 section 2 gives each value one layer, but the generated sexual-self presets also declare `disposition.compersion` / `disposition.exhibitionism` / `disposition.voyeurism`, which the personality presets already declare. The builder/rederivation treated the cross-layer overlap as a content error; the validator already resolved it last-declaration-wins. The operator approved a merge rule: layer precedence Circumstance > SexualSelf > Personality, with a duplicate inside ONE layer still `GEN-007`. Root content issue remains (the converter's `SexualSelfSpecs.ExtraRanges` put personality dispositions in the sexual-self layer); the next pack regeneration removes it | B-193 section 2 (layer table), section 4.6 (sexual-self presets hold libido, desire/fantasy pools, soft limits, attractions only), section 8.1 step 4; DATA-MODEL 3.2; `CharacterPresetConverter.SexualSelfSpecs`; `GenesisDraftBuilder.SampleDimensions`; `GenesisProfileRederivation.RederiveAgent`; `GenesisValidator.ValidateDimensions` | **RESOLVED (code)** - `GenesisPresetRanges.Merge` owns the one precedence rule and both the builder and the rederivation call it; `DramaGenesisPresetChangeTests` covers a real-pack `wife.reserved + sexself.exhibitionist` save |
| I-20 | The genesis review preset pickers list every active preset of the layer regardless of role, so a wife can be given `husband.controlling` and a guest can be given `wife.uninhibited` | **IMPLEMENTATION BUG** - the review screen is the operator's picker and B-193 section 4.2-4.5 scope every preset family to a role; the loader discarded `CharacterPreset.roles` | B-193 section 4.2-4.5; EDITORS-S2 section 1 (pickers instead of raw ids); `GenesisReviewLabels.PresetsForLayer` | **RESOLVED (code)** - the loader normalises `roles` to engine role keys and `PresetsForLayer` filters by the agent's role; the current selection is always kept visible |
| I-21 | Step 1's scene prompt describes each character by the *menu* of candidate personality presets plus the legacy five base stats, and the SELF prompt carries only the derived numbers, so the preset the operator chose is never legible to the writer | **IMPLEMENTATION GAP** - B-193 section 8.2 requires the review screen's choices to be what the session runs on, and ARCHITECTURE-V2 section 12.3 builds the self frame from the agent's own state; neither prompt carried the selected preset or its description | B-193 section 8.2; ARCHITECTURE-V2 section 12.3; `PrologueBuilder.Character`; `DramaPromptBuilder.SelfBody`; `DramaScenePromptBuilder.AppendPrologue` | **RESOLVED (code)** - the step loads the accepted seed's preset refs and the pinned preset descriptions, and the SELF/prologue lines carry `Personality (id): description` / `Sexual self (id): description` |
| I-22 | The husband's per-beat noticing is decided by a check whose propensity reads `agent(husband).sex.libido` only - with `sexself.low-libido` seeded the propensity sits at ~0.11-0.24 in every session regardless of the personality preset (measured: perceptiveness 5.81 in `65f7ef4d`, 87.08 in `9373e52d`, same draw odds), and the `falls-flat` branch contracts a flat null ("the noticing does not happen and the moment passes unremarked") where the operator's rendering rule (prose methodology L045) requires the preset's explain-away | **IMPLEMENTATION GAP** - AWARENESS-PROFILES-FIT S3.4 ("perceptiveness/attentiveness **gate the draw**") and S4.2 ("confidence from the perceiver's `perceptiveness`") name the inputs; the shipped storylet CEL reads libido. Fix is catalog data (the propensity is a CEL string in the storylet payload) under a spec citation. Drama-code-analysis F-003 (routes 1-2 approved by the operator 2026-11-29, with the two regression sessions `65f7ef4d`/`9373e52d` as tests) | AWARENESS-PROFILES-FIT S3.4, S4.2, line 456; ARCHITECTURE-V2 §11.4; `content/drama/Storylet/husband.watchful.md`; prose methodology L045 | **approved, execution pending** - blocked by the concurrent D-132 working set |
| I-23 | The scene render - the ONE writer of Public (§12.1a) that stages each character's visible behavior - never sees the genesis-selected preset (0 occurrences of the selection in every scene-prompt variant probed), while the position prompts carry it in their SELF frame | **DESIGN GAP (operator-authorised 2026-11-29)** - §12.3 scopes the scene render's inputs to "the BeatContract, the location, the named present cast, and the authored voice of each character" and is silent on the genesis selection; the operator ruled the scene render MAY carry it, only as authored voice (not numbers, not mutable): "Ken: a curious observer - aware, interested, mostly watching.", per present agent, silent for an agent with no genesis selection, in the same block as I-24's mood fix | ARCHITECTURE-V2 §12.3, §25; drama-code-analysis F-003 point 1; operator ruling 2026-11-29 | **approved, execution pending** (with I-24, one builder change) - blocked by the concurrent D-132 working set |
| I-24 | `AffectMood` renders EVERY bound agent's state through hard-coded feminine band sentences under a "HER STATE RIGHT NOW" heading with no per-agent attribution - s8 of `9373e52d` told the scene writer KEN's state as "Nothing has started in her body - she is cold to it so far"; s6 rendered DEAN as "She is warm and getting warmer" | **IMPLEMENTATION BUG** - D-064's own stated goal is "different characters should behave differently based on their stats"; the state read is per-agent (correct) but the rendered words are the wife's, unattributed. Logged in DRAMA-BACKLOG as D-137 ("should land first"); role-voiced sentences + named lines + neutral heading | D-064 part 5 (`D064-AFFECT-EROSION-HANDOFF.md`); `AffectMood.cs`; `DramaScenePromptBuilder` mood section; drama-code-analysis F-014 | **approved, execution pending** (with I-23, one builder change) - blocked by the concurrent D-132 working set |
**I-19 addendum (2026-11-21):** the code-level fix does not change the content pack. `CharacterPresetConverter.SexualSelfSpecs.ExtraRanges` still puts `disposition.exhibitionism` / `disposition.compersion` / `disposition.voyeurism` in the sexual-self presets, so the generated `sexself.*` entries still declare them. The pack-regeneration follow-up is to remove those four `ExtraRanges` in the converter and bump the pack version; until then the precedence rule is what makes those preset combinations save and run.

## Open issues (2026-11-30, Drama place authority — D-134)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-25 | Every Drama place has TWO authors: the linked Asset Manager row owns prose/privacy/adjacency while the authored setup row owns the six affordances + ownerRole and still carries its own prose; nothing reconciles them (measured: session `9373e52d` — the linked asset's "Hot Tub Overlook" prose fed every render prompt while the authored setup's garden prose reached none, and the reader saw the garden teleport). S2-19 made the setup a REQUIRED second author: a directly-linked place with no authored row fails session creation, and a sub-room with no authored row is silently not a Drama place | **DESIGN GAP (operator-authorised 2026-11-30, ruling "B")** — SCENE-FRAMING DESIGN E.1(a) authored the affordances on the setup's location payload, which splits place authority across two records that can contradict. The operator ruled the Asset Manager is the single author: the asset row carries prose, voyeur prose, privacy, adjacency, the six affordances and ownerRole; sub-rooms project with no setup authoring (reverses S2-19's descendant gate); the pack's `locations[]` keeps drama-only places only; the arena place check (V-013) moves to session creation | DRAMA-BACKLOG D-134; IMPLEMENTATION-DECISIONS-2026-11-19 S2-19 (superseded by this ruling) and the behaviour-change note at its §"six clauses" item 6; DRAMA-LOCATION-BRIDGE-PLAN "Editing workflow"; operator ruling 2026-11-30 ("B - is what i want", this session) | **landed 2026-11-30** — the asset-single-author program is in (projector, schema, UI, pack, migration, manifest tool); the follow-up that remains is the content-test migration to the projected-setup pattern (~35 files, helper `DramaPartyAssets` provided) and the open set-dressing decision |
## Open issues (2026-12-02, open commitments — D-161 / F-007)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-26a | A commitment stated on the page is discarded as unestablished: s5 of `9373e52d` reported `planned {when:"two in the morning"}` + `decided {answer:deferred,until:"two in the morning"}`, and the adjudicator refused both — "no planned event between them is shown occurring", "the passage shows Becky deferring … not deciding anything". The judge receives only `factTypeId`/`subjectAgentId`/`channel`, never the type's meaning, and its question is whether the passage shows the event HAPPENING | **IMPLEMENTATION GAP** — ARCHITECTURE-V2 §14 judges a prose fact on whether the prose supports it; B8's own rule accepts a supported claim rather than discarding it. `planned`'s catalog meaning is "A future was promised" and `decided`'s hint says "deferred is a real answer"; a commitment is established by the UTTERANCE, not by the future event | ARCHITECTURE-V2 §14; `AdjudicationPromptTemplate.BuildUserPrompt`; `DramaExtractionClient` adjudication pass; prose session `9373e52d` s5 | **routed** — D-161 T0.1 (adapter prompt + `AdjudicationPromptTests`); no gate |
| I-26b | A live commitment is silently discharged, and forgotten after one beat: s9 "I'll be right behind you…" was never extracted (six facts, none a commitment), and even if it had been, `StatedIntention.Target` drops any fact older than the previous step while `ApplyStatedIntention` treats "a candidate binds the named person" as discharge — so s10, which binds Ken in the living room for unrelated reasons, satisfies the promise with no obligation to keep it or mark the break. `planned`/`decided`/`intention.horizon` have no reader at all; only `offer-answered` is read (by four `stag.*` preconditions) | **IMPLEMENTATION GAP** — §11.1 ("selection reads the initiator's own state"; a promise the character made is that state); A-40 explicitly permits CEL over a character's own state. Not an architecture gap: §25's first branch is satisfied with a fact + predicate + this-moment contract clause + a clock-keyed world storylet | ARCHITECTURE-V2 §11.1, §11.15, A-40, A-43, I-18; `StatedIntention.cs`; `StoryletSelector.ApplyStatedIntention`; `DramaStepOrchestrator` (abandon clause); DATA-MODEL §3.2, §5.4 | **RESOLVED (code) 2026-12-02** — T0.2 hints shipped (pack 1.9.24); T0.3 landed — `StatedIntention.Live` + one `Addresses` rule (every named agent) + both-branch clause; 23/23 targeted, full Drama suite identical to the `e39ec408` baseline (88 failed both sides). **Night pending** (N-2/N-3) |
| I-26c | The engine has no policy for what a stated commitment owes the reader (keep it / mark the break / let it lapse), nor where it surfaces (owner state, contract, scene prompt, close). The spec is silent | **DESIGN DECISION (operator)** — not an architecture change; the mechanism is expressible with existing kinds and CEL within I-18/A-43, but the behaviour is a game-feel ruling | D-161 §6 DQ-A..DQ-F; `D160-PROMISE-LEDGER-PLAN.md` | **RULED 2026-12-02** — keep, with anticipation and acknowledged lapse; multiple concurrent commitments, prioritised, horizons next-beat to next-day; early fulfilment allowed and marked; lapses mentioned. Plan §5 RULING LOG; implementation B1—B7 defined and **awaiting "go ahead"** |

## Open issues (2026-12-19, writer memory / D-500 + D-501)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-27 | The position prompt's `PERCEIVED HISTORY` and `RELEVANT BELIEFS` are the raw state/verifier tables: they print extraction hints, numeric speech-mode payloads, proposition keys, booleans, confidence/level numbers, source fact ids and internal UUIDs, so the writer's character voice is contaminated by engine extraction vocabulary | **IMPLEMENTATION BUG / IMPLEMENTATION GAP** - ARCHITECTURE-V2 12.2-12.3, CONTEXT-AND-MEMORY 3/7 and rule 7 require the writer prompt to be built from that actor's view in writer-facing language, and decision A already requires per-character memory; the raw formatter was left on the writer path | session `933d9c50` step 40.2 Becky position render [journal]; `DramaPromptBuilder.HistoryBody`/`BeliefsBody`; `CONTEXT-AND-MEMORY.md` 7 (decision A) | **IMPLEMENTED (source + targeted tests, 2026-12-19, D-500)** - writer `MEMORY` (prose, per-character `ActorMemoryBuilder`) + natural `BELIEFS` (`BeliefWriter`); verifier keeps a separate structured view reference; `ActorMemoryBuilderTests`, `BeliefWriterTests`, `D500WriterPromptTests`, `DramaPromptBuilderTests`; **operator app session after rebuild + reseed 1.9.171 is the acceptance** |
| I-28 | The timeframe's `historyWindow` has only `{steps, hours}`: it defines the fact window but has no configured writer-memory tier counts or excerpt lengths, so a new memory tier would have to invent hard-coded defaults (forbidden by the no-fallback rule) | **DESIGN GAP (operator-authorised by the D-500 handoff, 2026-12-19)** - ARCHITECTURE-V2 7 stage 5 / 12.2-12.3, DATA-MODEL 3.2 and CONTEXT-AND-MEMORY 4 call for required configurable thresholds but never name the final fields/values; D-501 adds the required `historyWindow.memory` block | D-500 handoff section 6 (D-501); DATA-MODEL 3.2 `TimeframeProfile`; `TimeframeProfile.cs`; `PayloadSchemaValidator.cs`; `DramaKindDescriptors.cs` | **IMPLEMENTED (source + tests, 2026-12-19, D-501)** - `historyWindow.memory = {fullRecentBeats, excerptOlderBeats, excerptSentences, excerptMaxChars}`, party/campground `1/4/2/400`; missing fields fail `DRAMA-CFG-002`, invalid values fail catalog validation; pack `drama-core@1.9.171`; `PayloadSchemaValidatorTests`, `PackCatalogValidationTests` |

## Open issues (2026-12-19, D-506 prompt-contract corrective)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-29 | The open-act scene contract carried four different stop instructions, including `Stop at: the moment he is close but not finished`, `This beat covers this act only... stop at its completion`, `the beat stops with the act still in progress`, and `Stop when: the act is on the page and finished` | **IMPLEMENTATION BUG** - the base stop condition from `ActRegisterConverter.BaseStopCondition` and the act's own mechanics `stopHint` contradict the one-act/continuation clauses and the "still in progress" prohibition. `ARCHITECTURE-V2` §12.2/§13 and `ACT-STAGING-AND-NEXT-CONTENT-PASS.md` §1b require one consistent instruction and forbid the act reading as finished | session `cfaf5d9f` step `9:2` [journal]; `ActRegisterConverter.BaseStopCondition`; `ContractBuilder.PhysicalClause`/`Build`; `content/drama/Storylet/act.manual.him.md` [code] | **FIXED 2026-12-20 (D-506 A, source + targeted tests)** - `ContractBuilder.OpenActStopClause` is the one open-act stop; finish beats keep their own; `ContractBuilderTests.OpenAct_ContractHasOneConsistentStopInstruction_AndNeverSaysFinished`, `FinishContract_NeverContainsTheOpenActStopInstruction`; operator session acceptance owed |
| I-30 | `Wardrobe this beat` rendered only the destination state (`dress is open`) and never said it was a transition from the baseline `WHAT EVERYONE IS WEARING` or that an adjusted article is not removed | **IMPLEMENTATION BUG** - the operator corrected that the clause is the engine-declared wardrobe **transition**, and the writer must show the subset of changes the engine is about to record | session `cfaf5d9f` step `9:2` [journal]; `StagingGarments.Clause` [code] | **FIXED 2026-12-20 (D-506 B, source + targeted tests)** - `StagingGarments.ClausePrefix` labels the transition; tests `ActStagingTests.TheBareGrind_DeclaresTheExposureCap_NotAStrippingOrder`, `ARemovedGarmentClause_SaysItComesOffAndMustBeShownOnThePage`, `TheWardrobeClause_IsIndependentOfTheBaselineAndHasNoClauseAtTheTargetState`; D-507 configurable wording not approved; operator session acceptance owed |
| I-31 | Ken's `BELIEFS` carried `You believe that you learned what Becky was hiding.` - generic, with no usable specificity | **IMPLEMENTATION BUG** - `BeliefWriter` renders `discovered` as a generic sentence even though the belief proposition carries no concrete `what` and the actor's view cannot supply one without fabricating private facts | session `cfaf5d9f` step `9:2` [journal]; `BeliefWriter.Clause("discovered")` [code] | **FIXED 2026-12-20 (D-506 C, source + targeted tests)** - `BeliefWriter.SuppressedFactTypes = { seen, present, discovered }`; `BeliefWriterTests.DiscoveredBelief_IsSuppressedByTheNamedSet_AndDoesNotEraseOtherBeliefs`; verifier `RawBeliefsBody` unchanged; operator session acceptance owed |
| I-32 | The watcher's `MEMORY` (`What you did unseen`) repeated the entire prior cover that was also printed under `YOUR PREVIOUS HIDDEN COVER` | **IMPLEMENTATION BUG** - `ActorMemoryBuilder` and `BuildPreviousWatcherCovers` independently supply the same prior watcher covert | session `cfaf5d9f` step `9:2` [journal]; `ActorMemoryBuilder.Build`; `DramaStepOrchestrator.BuildPreviousWatcherCovers`; `DramaPromptBuilder` watcher handoff [code] | **FIXED 2026-12-20 (D-506 D, source + targeted tests)** - `ActorMemoryBuilder.Build(..., previousWatcherCover)` drops the matching prior covert; `ActorMemoryBuilderTests.APreviousWatcherCoverMatchingTheHandoff_IsNotRepeatedInMemory_PrivateAndOlderMemoriesStay`; operator session acceptance owed |
| I-33 | The scene request repeated the full `SCENE` system text as a user `## SCENE` block, and the previous-page block could overlap the interaction history | **IMPLEMENTATION BUG** - `DramaScenePromptBuilder` joined the System section into `ScenePrompt.Text`; `BuildInteractionHistory` skipped only the newest committed row, not the row `BuildSceneMemory` actually used; `BuildSceneMemoryBody` also replayed the previous-scene recap summary | session `cfaf5d9f` step `9:2` [journal]; `DramaScenePromptBuilder.Build`; `DramaStepOrchestrator.BuildInteractionHistory`/`BuildSceneMemory`; `DramaScenePromptBuilder.BuildSceneMemoryBody` [code] | **FIXED 2026-12-20 (D-506 E.2/E.3, source + targeted tests)** - scene System/SCENE not repeated in user text (`ScenePrompt.SystemText`); `BuildSceneMemory`/`BuildInteractionHistory` share `PreviousSceneStepIndex`; `BuildSceneMemoryBody` drops `In summary:` when scene text is present; `SceneHistorySplitTests`, `DramaScenePromptBuilderTests`; operator session acceptance owed |
| I-34 | The position `SELF` printed the raw numeric state table (`State: affect.arousal=65.48, need.climax=80.80, ...`) | **IMPLEMENTATION BUG** - D-169/D-496 built a writer-facing `DimensionBandLexicon` for the scene's `STATE IN WORDS`, but the position's `SelfBody` still printed the raw dimension keys and numbers | session `cfaf5d9f` step `9:2` [journal]; `DramaPromptBuilder.SelfBody`; `DimensionBandLexicon` [code] | **FIXED 2026-12-20 (D-506 E.1, source + targeted tests)** - position SELF `State in words:` via `DimensionBandLexicon.Lines`; missing lexicon fails `DRAMA-CFG-002`; verifier `ViewSummary` keeps raw self frame; `D500WriterPromptTests.PositionSelf_RendersStateInWords_AndNoRawAffectOrNeedKeys`; operator session acceptance owed |
| I-35 | The rung-3 style told the writer to avoid graphic anatomical descriptions while the explicit act contract requires the body's own contact words | **IMPLEMENTATION BUG (prompt precedence)** - the conflict is in the authored rung-3 text over the act's `Name what is touching what` clause; D-506 adds the code-level precedence instruction and leaves the authored rung wording to content approval | session `cfaf5d9f` step `9:2` [journal]; `content/drama/IntensityRung/rung.3.md`; `ContractBuilder` body-words clause; `DramaPromptBuilder.StyleBody`; `DramaScenePromptBuilder.FormatStyle` [code] | **FIXED at prompt level 2026-12-20 (D-506 E.4, code only)** - `DramaPromptBuilder.ActTermsStylePrecedence` added to rung-3 STYLE (scene + position) without touching authored content; `DramaScenePromptBuilderTests.Rung3Style_StatesTheActTermsPrecedence_WithoutHidingTheAuthoredRule`, `DramaPromptBuilderTests.Rung3PositionStyle_StatesTheActTermsPrecedence`; a content-pack wording edit still needs content approval; operator session acceptance owed |

## D-513 classification (2026-12-20, raw willingness was clamped and the open-scene response was post-selection)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-36 | Session `4f9d522b` step 12 selected `act.penetrative.standing` (7b) then committed `advance-answered verdict=refuse`, `advance-refused`, and `scene-close`; step 13 therefore rendered a display as penetration/finish/discovery | **IMPLEMENTATION BUG** - raw 1.462995 was clamped to 1.0 while linear band gates demanded 1.45 at band 7 and 1.60 at band 8; the open-scene ladder path skipped `AcceptedAdvanceGate`, and the plan response ran after selection. The committer also filtered extracted refusal but not the engine's own extra effect | `AdvanceResponse.Willingness`/`VerdictForScore`; `StoryletSelector.LadderGate`; `StateCommitter`; `SceneBoundary`; session `4f9d522b` steps 11-13 [journal/code] | **IMPLEMENTED (D-513).** Raw uncapped willingness, authored per-band floor table in `EngineSettings.advanceResponse`, one selection-time `AcceptedAdvanceGate` path, verified landed-act refusal suppression, headless/preview policy wiring, pack `1.9.173`. Targeted union 252/253 (1 pre-existing skip), `drama-seed --check` 960. Rebuild + reseed + operator session acceptance owed. |

D-513 review follow-up: a withdrawn/withheld outcome does not count as a landed rung and cannot suppress the engine refusal. Final targeted union 252/253 (1 pre-existing skip).

## D-518 classification (2026-12-20, forced act-menu locks contradicted the state-opened menu)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-38 | Session `9dedd982` steps 10/12 had manual, oral and most penetrative acts eligible but touch/grind selected; step 13 excluded them with `escalation:reserved` and forced `act.grind.bare` | **IMPLEMENTATION BUG** - `StoryletSelector.ApplyEscalationShare` forced one highest-salience act every third beat, excluding the legal menu. D-518 also removed the exact-act/register continuity and overcorrected, letting the open act be re-drawn every beat; D-519 restores those two preferences without restoring the rung lock. | session `9dedd982` steps 6-14 [journal]; `StoryletSelector.ApplyEscalationShare`/`ApplyBudgetAllocation`, `AgentPolicy.Propose` [code] | **IMPLEMENTED (D-518 + D-519).** Every-third-beat forced reservation removed; D-462/D-476 continuity preferences restored as preferences; no start-rung/rung-order/repeat ban; last-act finishability and terminal finish kept. D-519 affected union 323/323; D-518 prior union 1209/1209 (21 skips); pack check 961. Rebuild + reseed + operator session acceptance owed. |

## D-516 classification (2026-12-20, display debt did not block the route/manager decision)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-37 | Session `9d5555aa` step 9 reserved `brief.slip-away.hungry` while `displayResponse.owed=true`; step 10 took `conceal.watcher.trail` and the wife/other act never came | **IMPLEMENTATION BUG** - `ApplyPlanNeededReservation` and `MayPreferAct` used `AcceptedAdvanceGate.HasAccepted`, which treated an OLD formal accept as still valid after a LATER taken display. The trail then took the beat (`watcher:trail-reserved`), and the new watch thread excluded the required overture (`thread:watch`). The wife had already acted, so no overture proposal survived. | session `9d5555aa` steps 6/8/9/10 [journal]; `AcceptedAdvanceGate.HasAccepted`; `StoryletSelector.ApplyPlanNeededReservation`/`ApplyThread` [code] | **IMPLEMENTED (D-516).** One shared display-debt-aware `HasAccepted`; no route reservation while the overture is owed; only the debt-clearing `advance-started` overture is spared under a live watch. New accepted-advance, manager-path, and watch regressions; targeted union **269/269**; pack check 960. Rebuild + reseed + operator session acceptance owed. |

## D-527 Whole-Engine Architecture Review Classification (2026-12-21, lead-architect audit; phases synced to Pass-2 re-ordered Phases 0–8)

| id | symptom | classification | citation | status |
| --- | --- | --- | --- | --- |
| I-39 | In The Party (`ScenarioSetup/a3f6e87d...md`), Dean is cast first (`a9e0...`) and Sam second (`28d6...`), but `StoryletSelector.TrySelect` sorts `agents` by ordinal `AgentId` before passing them to `RoleBinder.Enumerate`, inverting Sam into slot 1 (`other`) and Dean into slot 2 (`other2`); `MultiOtherMenCompleteTests` missed it by using `"dean"`/`"sam"` string IDs *(live-reproduced as `I-527-A`)* | **IMPLEMENTATION BUG** - `RoleBinder` assumes scenario cast order while `StoryletSelector.TrySelect` passes ordinal `AgentId`-sorted agents | `StoryletSelector.cs:1329-1330, 6131`; `RoleBinder.cs:34-47`; `content/drama/ScenarioSetup/a3f6e87d-a6b0-4161-9888-efec7db35039.md`; `MultiOtherMenCompleteTests.cs:30-31` [code] | **open** — planned in D-527 Phase 1 (cast-order fix) & Phase 4 (`EncounterBinder`); see [Handoff 02](d527-handoffs/02-DYNAMIC-BINDING-AND-CARDINALITY.md) |
| I-40 | `RoomGraph.ReadFacadeForAudience` evaluates each visible audience role independently instead of intersecting on **one shared `CoverZone`**, so Zone A (hiding from husband) + Zone B (hiding from guests) falsely passes facade cover *(live-reproduced as `I-527-B`)* | **IMPLEMENTATION BUG** - D-460 requires the room's cover to hide the act from the whole visible room; two disjoint zones cannot host one physical contact simultaneously | `RoomGraph.cs:212-238`; `DECISIONS.md` D-460; `DRAMA-ENGINE-INTENT.md` ("Encounter exposure is authored and live") [code] | **open** — planned in D-527 Phase 1 (`RoomGraph.ReadFacadeForAudience` shared-zone intersection); see [Handoff 03](d527-handoffs/03-EXPOSURE-COVER-AND-PRE-PICK-ROUTING.md) |
| I-41 | `DramaStepOrchestrator.RetryStepAsync` deadlocks indefinitely on the non-reentrant per-session `SemaphoreSlim` because `RetryStepCoreAsync` calls public `PlayStepAsync` while already holding the gate | **IMPLEMENTATION BUG** - live production retry hangs and `DramaRetryTests.RetryStep_DrawsNewValues_AndKeepsBothAttempts` hangs | `DramaStepOrchestrator.Retry.cs:695-747`; `ARCHITECTURE-V2` §15 [code] | **open** — planned in D-527 Phase 0 (`PlayStepCoreAsync` internal entry); see [Handoff 06](d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md) |
| I-42 | `AgentDirector.Decide` resolves initiator via `FirstOrDefault(a => a.Role == initiatorRole)` (ignoring `candidate.Bindings` and dropping `other2`-initiated storylets when cast uses `role: "other"`), broadcasts one pair's `DisplayResponse.Owed` to every `Role == "other"` agent, and `AgentGoals.ForRole` maps `"other2"` to `HisAgenda` instead of `PursueSex` *(live-reproduced as `I-527-C`)* | **IMPLEMENTATION BUG** - breaks multi-man initiation, goal alignment, and per-viewer display debt isolation | `AgentDirector.cs:175-182, 242`; `AgentPolicy.cs:21-27`; `EncounterPhase.cs:206-214`; `DramaStepOrchestrator.cs:7855-7865` [code] | **open** — planned in D-527 Phase 1 (`AgentGoals`/`AgentDirector`) & Phase 3 (`DisplayResponseMap`); see [Handoffs 02 & 04](d527-handoffs/04-ADVANCE-JOIN-AND-CONSENT.md) |
| I-43 | `DisplayAudience.Safe` and `CelFunctions.VisibleAlone`/`Unobservable`/`FinishUnobservable` still treat some co-participants and participating/known-watcher husbands as blocking outsiders; the Phase 3 selector/exposure-reader symptoms are resolved | **IMPLEMENTATION BUG — PARTIAL** - whole-room audience and private closed-circle rules must hold across each consumer | `StoryletSelector.ContactAudienceRoles` / `EncounterInnerCircleAgentIds`; `ExposureContextReader.Read`; remaining `DisplayAudience.cs:20-48`; `CelFunctions.cs:225-360` [code]; `FacadeCoverCapacityTests`, `ExposureStateTests`, `ExposureRouteWiringTests` [test] | **partial** — selector and exposure-context projection landed in Phase 3; remaining display/CEL consumers belong to the shared-primitive audit in [Handoff 08](d527-handoffs/08-PROMPTS-MEMORY-SPEECH-AND-SHARED-PRIMITIVES.md) |
| I-44 | `ConcealmentState.InForce` reads only dyad `cover(a, b)` so two cover facts naming `wife` overwrite `byAgent[wife]`, breaking shared multi-man cover; `FacadeCover.Effects` binds only `others[0]` and emits literal `b: other` | **IMPLEMENTATION BUG** - cannot represent shared Public+Covered cover for 2+ other men and fails when `other2` opens a facade encounter | `Concealment.cs:111-165`; `FacadeCover.cs:54-169` [code] | **open** — planned in D-527 Phases 1 & 2; see [Handoffs 03 & 08](d527-handoffs/03-EXPOSURE-COVER-AND-PRE-PICK-ROUTING.md) |
| I-45 | `DramaStepOrchestrator.SceneBudget` counts live-kind `ActsLandedInKind` at `OpenSceneLocation` (`scene-open.loc`, stale after S2 route) against frozen `frame.ActBudget`, and reads `OpenActCode`/`OpenActRegister` via `FirstOtherAgentId` | **IMPLEMENTATION BUG** - live kind flips reset `actsLanded` to 0 against a frozen budget, routed scenes evaluate the old room, and non-first men read Dean's open act | `DramaStepOrchestrator.cs:3648-3686, 4256-4345`; `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §2B.3 [code] | **open** — planned in D-527 Phase 2 (`EncounterBudgetAccountant`); see [Handoff 01](d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md) |
| I-46 | Exposure legality and route promotion previously ran after `AgentDirector`'s pick, with a raw-selector retry path | **IMPLEMENTATION BUG — FIXED `[code; test]`** - the manager selects only among pre-pick legal acts/routes; there is no post-pick substitution or second selector | `StoryletSelector.ApplyExposureRequirement`; `ExposureRouteWiringTests.Selector_ExcludesBlockedExposureActsBeforeSelection`; `ResolveExposureSelection` and `RouteExposureBlockedActs` removed [code; test] | **resolved in Phase 3** — operator-session acceptance is tracked in [Handoff 03](d527-handoffs/03-EXPOSURE-COVER-AND-PRE-PICK-ROUTING.md) |
| I-47 | `DramaStepOrchestrator.AgentDirectedSelectionCore` and `PostEncounterState.Build` hard-code `SituationDuration.Brief` and `SituationVisibility.Covert`, compute `husbandInTheAct` from mere 3-way co-location, and `SituationResolver.Of` omits 4 of 10 `SituationType` values (`Threesome`, `Awakening`, `Competition`, `Collection`) — always returning `UnderHisNose` for non-`Open` sessions | **IMPLEMENTATION BUG** - `SituationTerms` derivation is largely dead/hardcoded contrary to D-186 | `DramaStepOrchestrator.cs:7791-7818`; `PostEncounterState.cs:225-241`; `SituationTerms.cs:66-92` [code] | **open** — planned in D-527 Phase 2 (retire `SituationTerms`, derive `EncounterIntent` from 5 axes + participants); see [Handoff 01](d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md) |
| I-48 | Shared encounter lifecycle previously closed on any one participant's departure, lacked one durable identity/membership history, closed only the primary pair's act, and ended on the first man's finish | **IMPLEMENTATION BUG** — contradicted DQ-3 `AllActiveMenMustFinish` and DQ-4/DQ-5 shared participant/frame rulings | `SceneBoundary.cs`, `ActiveEncounterRegistry.cs`, `PostCrossing.cs`, `StateCommitter.cs` [code]; `SceneBoundaryTests`, `ActiveEncounterRegistryTests`, `PostCrossingFactsTests` [test] | **approved lifecycle slice implemented + targeted-tested (2026-12-22); live-night acceptance remains open** — one `EncounterId`/participant set; partial departures, revisioned successor frames, all-active-men finish close, all-pair act closure, split release. Broader Phase 4 work remains in [Handoff 05](d527-handoffs/05-LIFECYCLE-FINISH-AND-POST-ENCOUNTER.md). |
| I-49 | `ActBudgetPolicyTable.Resolve` hard-wires `packet.DefaultSelector`, and all 8 shipped `ActBudgetPolicy` cells have only 2 non-zero budgets (`2`/`3`) differing only by D-462's deleted `StartRungMode` | **IMPLEMENTATION BUG / IMPLEMENTATION GAP** - contradicts D-379B §2B.1 dynamic/selectable policy and operator's 2026-12-21 dynamic budget/finish requirement | `ActBudgetPolicyTable.cs:148-181`; `content/drama/ActBudgetPolicyPacket/*.md`; `content/drama/ActBudgetPolicy/*.md` [code] | **open** — planned in D-527 Phase 2 (`EncounterPolicy` + 132-cell V-015 coverage); see [Handoff 01](d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md) |
| I-50 | **190 `DramaFolders_HaveNoFallbacks` hits across 52 files** (`I-527-D`, incl. `AffairPlacement:172`, `ContractBuilder:937`, `DriftApplier:168`, 8 `Dims->0m` readers) + 123 hardcoded `public const` behavioral values across `Director/` (57) & `Journal/` (66) + 6 silent `catch (JsonException)` journal swallows in `DramaStepOrchestrator.cs` | **IMPLEMENTATION BUG** - violates `.github/instructions/roleplay-engine-no-fallback.instructions.md`, `drama-engine.instructions.md` rules 1/2/9, and `DATA-MODEL` §0 fail-fast journal checks | `AgentPolicy.cs:109-118, 277-302`; `AdvanceResponse.cs:167-350`; `ContractBuilder.cs:937`; `AffairPlacement.cs:172`; `DramaStepOrchestrator.cs:3704, 3940, 4173, 4211, 4243, 4466, 7899` [code] | **open** — full 5-bucket audit in [Handoff 06](d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md); planned in Phases 0, 3, 4, 5 |
| I-51 | `group.takes-two` historically carried `exposureTier: "None"`, `publicContact: "Open"`, non-numeric `intimacy-step` codes (`group-2a`/`group-2b`), and a stag-only `offer-answered` precondition | **CONTENT MIGRATION LANDED; ENGINE GAP OPEN** — standard `2a`/`2b` codes, `ladder` tag, removal of the stag-only prerequisite, and `Undressed`/`Private` metadata are authored. `[code: AdvanceResponse.TargetRoleOf]` currently resolves a wife-initiated act only to `other`, so participant-wide response is not established by this content change. | `content/drama/Storylet/group.takes-two.md`; `DreamGenClone.Domain/RolePlay/Drama/Director/AdvanceResponse.cs`; `GroupCollectionCompleteTests.TheGroupSceneBoundary_OpensOneEncounterForTheGroup_NotOnePerPair` [code] | **content slice landed; engine/night acceptance open** — approved targeted content/schema/editor filter passed **113/113**; no SessionHarness or live-night acceptance was run. See [Handoff 07](d527-handoffs/07-CONTENT-EDITORS-AND-OPERATOR-MIGRATION.md) |
| I-52 | `HeadlessSimulator` bypasses `AgentDirector`, `EncounterFrame`, `SceneBudget`, `ExposurePolicy`, `AdvanceResponse`, `DisplayWitness`, `DialoguePlanner`, `FacadeCover`, and `FinishSelectionPolicy`; `StoryletSelector.Evaluate` runs gates before binding and emits only 1 `Evaluation` per storylet; `FinishMoveSelector.ForState`, `FinishSelectionPolicy.WifeHeat`, `PostEncounterState.Of`, and `WifeCharacterKnowledge.Build` hard-code first cast other man; `AcceptedAdvanceGate.Fail` has a dead `IsImmediateBandOneAct` branch | **IMPLEMENTATION GAP** - violates `drama-engine.instructions.md` P5 (operator-path coverage) and multi-man parity | `HeadlessSimulator.cs:350-550`; `StoryletSelector.cs:5709-5820, 6168`; `FinishMoveSelector.cs:157`; `FinishSelectionPolicy.cs:46`; `PostEncounterState.cs:87`; `WifeCharacterKnowledge.cs:20`; `AcceptedAdvanceGate.cs:79-85` [code] | **open** — planned in D-527 Phases 3, 4 & 7 (`DramaStepPlanner`); see [Handoffs 05, 07, 08](d527-handoffs/07-CONTENT-EDITORS-AND-OPERATOR-MIGRATION.md) |
| I-53 | `StateCommitter.cs` (2,003 lines) infers act/refusal outcomes from raw CEL substrings, silently filters 4 extraction fact classes before logging, writes un-evidenced `discovered` beliefs (D-514), rebuilds state 4 times per commit, and discards `ArcRecognizer` `CommitResult.Arcs = []` (drifting from `DATA-MODEL` §6.1 `DramaState.arcs` & 3 active dev-DB `ArcRecognizer` rows) | **IMPLEMENTATION GAP** - monolith couples outcome policy into commit and leaves `DATA-MODEL` §6.1 / D-514 unreconciled | `StateCommitter.cs:155-235, 360-397, 748-845, 1011-1045, 1368`; `DramaState.cs:35-48`; `DATA-MODEL.md` §6.1; `evidence-d527/catalog-inventory.json` [code; journal] | **open** — planned in D-527 Phase 5 (9 pure passes + `CommitContext` + `DRAMA-EXT-002/003` + D-514 + DQ-11); see [Handoff 06](d527-handoffs/06-COMMIT-REPLAY-AND-NO-FALLBACK-AUDIT.md) |
| I-54 | D-527 Whole-Engine Refactor Decision Queue (**DQ-1..DQ-13 + D-209**) | **RULED — Phase 0A RED proof evidence collected 2026-12-21; Phase 0B runtime work awaits explicit go** | Answer key `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md` §6; `DECISIONS.md` D-527 dated entries; `d527-handoffs/00-PHASE-0A-RESULTS.md` | **DECISIONS COMPLETE 2026-12-21**: max N 1–9; shared act budget; AllActiveMenMustFinish; join = wife+joining man only (no existing-man vote); one shared frame; 1..N engine with 1/2/3-man initial proof; v1 replay-only + participants-only OtherMenAway; semantic slots; global no male–male sexual touch (non-sexual positional contact allowed) + required cover capacity; Private=no visible outsider + successor frame; ArcRecognizer Restore; D-209 beat-lock replacement; D-514 in / D-442 separate; missing reachable policy fails fast + active Public+Covered husband-participant + no scanner IOU. **Phase 0A combined RED 15F/6P/21T + retry timeout (incl. per-viewer display-debt RED) — tests only; no runtime/content/DB; strict all-vantage audit leaves only kitchen.counter currently cover-legal. D-527 Phase 6's separately approved minimal content/schema/editor slice is landed; no broader Phase 0B runtime work is authorized.** |
| I-55 | A refused/deferred/compromised join was excluded before its response effects could be journaled; accepted joins lacked an authored path and pinned lifecycle FactType | **IMPLEMENTATION BUG — FIXED `[code; test]`** — only accepted wife/joiner consent may add the joining man; DQ-4 forbids an existing-man veto | `AdvanceMatrix.Resolve` / `TargetsFor`; `AdvanceResponse.EffectsOf`; `Storylet.JoinPath`; `CatalogValidator`; `PayloadSchemaValidator`; `ActiveEncounterRegistry`; `AdvanceResponseTests.JoinAcceptance_WritesEncounterScopedAnswerAndAuthoredMembershipPath`, `JoinRefusalCompromiseAndDefer_AreRecordedWithoutJoining`, `JoinRequiresAuthoredPathAndDurableEncounterIdentity`; `EncounterIdentityGapTests` [code; test] | **resolved in Phase 3 (2026-12-22)** — join-path schema and `encounter-joined` lifecycle implemented; no operator-session acceptance claimed. |
| I-56 | `AdvanceMatrix` omitted bound husband/other participants from per-act consent; exposure readers lacked the complete active participant set and visible principal outsiders | **IMPLEMENTATION BUG — FIXED `[code; test]`** — every non-initiator bound to the act gets an independent response; exposure excludes the encounter inner circle and routes against the complete set while keeping visible outsiders in the audience | `AdvanceMatrix.ActParticipantsFor` / `ActFailures`; `StoryletSelector.EncounterInnerCircleAgentIds` / `ContactAudienceRoles` / `ApplyExposureRequirement`; `ExposureContextReader.Read`; `AdvanceMatrixTests`; `FacadeCoverCapacityTests`; `ExposureStateTests`; `ExposureRouteWiringTests` [code; test] | **resolved in Phase 3 (2026-12-22)** — display debt remains pair-keyed and `DisplayWitness` knowledge is preserved; operator-session acceptance remains open. |
| I-57 | A newly accepted Drama session omitted the `EncounterPolicy` kind from both `DramaSessions.PinnedCatalogJson` and the accepted genesis seed, so its first step failed `DRAMA-CFG-001` despite 10 active scoped policy rows | **IMPLEMENTATION GAP — FIXED `[code; test]`** — `ARCHITECTURE-V2` §15 requires catalog versions pinned per session; the D-527 policy-source contract makes authored `EncounterPolicy` the runtime authority and the step catalog explicitly rejects a missing session pin | Session `ccb0dd46-2dcb-4707-b09d-6cafb1265fbd` `[journal]`; `GenesisCatalogBuilder.LoadAsync`/`BuildPinned`; `DramaStepCatalog.RequirePinnedKind`; `DramaGenesisServiceTests.AutoAccept_PersistsEncounterConfigurationPinsInSessionAndSeed` [code; test] | **source + focused test fixed (2026-12-22);** the reported accepted session remains unmodified and live-session acceptance is still owed |
| I-58 | A new session's first step rejected three pinned character-initiated storylets with no agenda tags | **CONTENT GAP `[journal; code]`** — `IntentionCalculator.AgendaTags` requires a character initiator to have an `agenda:*` tag; the original authored and pinned versions of `group.invite-join`, `om.ask-to-join`, and `group.leave-early` lacked one | Session `ff03136f-f533-4bc2-946f-85e7bd8a8577` originally pinned Storylet v1; `IntentionCalculator.Compute` / `AgendaTags`; `PackValidityTests.Pack_CharacterInitiatedStorylets_HaveAgendaTags` | **content + targeted tests, live acceptance pending** — read-only DbQuery now confirms that session pins active global v2 for all three corrected storylets; v1 is retired. |
| I-59 | A pre-encounter slip-away failed at step 3 with `DRAMA-CFG-003` demanding a durable encounter id | **IMPLEMENTATION GAP `[journal; code]`** — the orchestrator classified private movement as a route before an encounter existed; `SceneBoundary.ValidateRouteRequest` requires an ID for policy routes | Session `ff03136f-f533-4bc2-946f-85e7bd8a8577` step 3 selected `brief.slip-away.hungry`; `DramaStepOrchestratorTests.PlayStep_PreEncounterPrivateRelocation_CommitsMovementWithoutEncounterRoute` and `PlayStep_OpenEncounterPrivateRoomRoute_PersistsSuccessorFrameWithDurableIdentity`; `EncounterPolicyResolverTests` | **source + targeted tests; live acceptance pending** — the 62-test focused route/boundary/orchestrator filter passed. Missing-id and repeated-route diagnostics remain; headless parity is separate. |
| I-60 | The production-service harness copies its database, so its sessions are not visible in the running app; the separate headless simulator is not the app's execution path | **IMPLEMENTATION GAP `[code]`** — the operator requires one new live-DB session using the same RP service as the UI; the source session must remain unchanged | `HarnessCommands.CreateLiveSessionAsync`; `HarnessHostFactory.ConfigureWebHost`; `DramaCommandTests.LiveSession_PinsSourceGenesisAndCreatesASeparateVisibleHeader`; session `2c26209c-3b16-413b-bd1f-ce542384de07` | **live acceptance blocked at step 3** — the app URL returned HTTP 200 and the new session's agents match the source. The first run failed after step 1; the resumed run committed step 2 and failed step 3 with `DRAMA-VER-001`. Its report preserves journal progress. No 40-beat or encounter acceptance. |
| I-61 | Live extraction repair ended with a `JsonReaderException`; the run stopped before committing step 2 | **IMPLEMENTATION GAP `[journal; code]`**, `ARCHITECTURE-V2` §14 — unreadable extraction answers follow one repair then a journaled unusable-answer path. Controlled malformed-JSON tests reproduced the same exception in `ExtractionOutputParser.Parse`; the exact throw site in the live run remains unconfirmed because its report captured no stack trace or failed call record. | session `2c26209c-3b16-413b-bd1f-ce542384de07` steps 0–2; `Extract_MalformedJson_UsesExistingRepairPath`; `Extract_MalformedJsonAfterRepair_ReturnsJournalableUnusableAnswer`; `Drama_CrashReport_PreservesCommittedGenesisAndActualStatus` | **code/test landed; guard and live acceptance open** — parser routes malformed model JSON through the existing contract, the crash report reads persisted progress and preserves the exception stack, and a guarded resume continues the same session. Related targeted filter passed 105/105. The no-fallback guard now reports 107 findings versus its prior 106: its F4 catch rule flags the new `JsonException`-to-parse-error conversion. This remains a new guard red; no exemption was added. |
| I-62 | Step 3 fails when the verifier returns no verdict twice | **UNCLASSIFIED `[journal; code; inference]`** — `DramaVerifierClient` enforces `ARCHITECTURE-V2` §7's required verdict. The verifier and its repair both ended at `length` with empty content. Their causal relationship to I-63's oversized preceding render repair is unproven; do not attribute this failure to settings or a provider without evidence. | session `2c26209c-3b16-413b-bd1f-ce542384de07` step 3 attempt 1; `DramaVerifierClient.VerifyAsync`; `RepairLoop.RunAsync` | **open** — address the demonstrated I-63 defect, then retry the same session and diagnose any remaining verifier failure without bypassing the required verdict. |
| I-63 | One untagged position produced 1,817 identical format violations and oversized repair feedback | **IMPLEMENTATION BUG `[journal; code]`** — `ARCHITECTURE-V2` §§12.3, 13 require deterministic format rejection and actionable repair; `ChannelParser.Parse` emitted the same `CH-004` for every non-whitespace character outside a tag, and `DeterministicVerifier.Verify` turns every error into feedback. | session `2c26209c-3b16-413b-bd1f-ce542384de07` step 3 attempt 1, `DramaVerifierResult` and `DramaRepairAttempt`; `ChannelParser.Parse`; `DeterministicVerifier.Verify` | **source + targeted tests; live retry continuing** — one `CH-004` per parse, preserving rejection and other errors. Parser, render, verifier, repair and V1 consumer filter passed 105/105; four focused regressions were red before the change. Step 3 attempt 2 committed on retry, but the prior empty verifier verdict is not yet proven to have been caused by this defect. |
| I-64 | The first post-arrival selection skipped the operator's expected display and approach in favor of a slip-away | **INVESTIGATING `[journal; code]`** — step 3 attempt 1 of session `2c26209c-3b16-413b-bd1f-ce542384de07` selected `brief.slip-away.hungry`; its eligibility report marked `om.flirt`, `om.proposition`, `display.kneel` and `display.reach-up` as `plan:needed`. Genesis recorded `crossed` and `lovers-before` for the bound pair; `AcceptedAdvanceGate.HasAccepted` treats those as established, and `StoryletSelector.ApplyPlanNeededReservation` can exclude every other eligible candidate. | session `2c26209c-3b16-413b-bd1f-ce542384de07` steps 0–3; `AcceptedAdvanceGate.HasAccepted` / `Established`; `StoryletSelector.ApplyPlanNeededReservation`; `AdvancePlanTests` | **open** — after the beat-execution retry, trace the complete selection chain and pinned genesis against the source session and the operator's expectation; distinguish the established-pair rule from a regression before proposing a correction. Do not impose a scripted sequence. |
| I-65 | A two-code group candidate stops an unrelated one-other-man session after beat 5 | **IMPLEMENTATION BUG `[journal; code]`** — D-462 removes act-code ordering from selection and retains the terminal-finish boundary. `StoryletSelector.LadderGate` called `ActRungs.CodeOf` before `LadderPolicy.Deny`, which ignores that code; the approved `group.takes-two` writes `2a` and `2b`, so the scalar read threw even while merely evaluating a candidate. | session `2c26209c-3b16-413b-bd1f-ce542384de07`, run `d527-live-resume-parser-fix`, report stack; `StoryletSelector.LadderGate`; `LadderPolicy.Deny`; `content/drama/Storylet/group.takes-two.md` | **source + targeted tests; live acceptance open** — the gate now reads only terminal-finish status, without selecting a group act code or changing the boundary. Both new real-pack open/finished regressions failed before the change; selector/ladder tests passed 53/53 afterward. The same session committed through step 16; the separate group-rung semantics listed above remain open. |
| I-66 | Live app-visible harness only copies an existing genesis (`PinGenesisAsync`), cannot generate/validate its own fresh genesis, cannot add/remove starting other men, and broadcasts `--other-personality` across every `Role == "other"` agent in multi-man casts | **IMPLEMENTATION GAP & IMPLEMENTATION BUG `[code]`** — `HarnessCommands.CreateLiveSessionAsync` clones a source genesis instead of running `DramaSessionCreation` + `CreateGenesisDraftAsync` + `AcceptGenesisAsync` + Genesis Validation Gate; `DramaCreateRunner.ApplyOtherCharacterOrder` only reorders existing cast; `DramaCreateRunner.ApplyProfileAsync` matches `agent.Role == "other"`, overwriting every other man with one preset; no declarative situation-coverage or paired A-vs-B preset-sensitivity validator exists | `HarnessCommands.cs:257-305`; `DramaCreateRunner.cs:1013-1112`; `HarnessCommandLine.cs:178-210, 498-540`; `DECISIONS.md` (2026-12-23 D-527 expansion); [d527-handoffs/09](d527-handoffs/09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md) §5 | **open (planned for D-527 Phase 7, downstream of Phase 0C; `DQ-17` open)** — retain `PinGenesisAsync` copy as explicit regression mode; add fresh-genesis live mode, concrete per-`AgentId`/slot presets, mid-session admission hook, and non-scripted situation/preset-comparison validator (`Pass`/`Fail`/`Inconclusive`). |
| I-67 | `/roleplay/create` (`DramaSessionOptions.razor`) cannot add or remove other-man actors in a new session's starting cast | **DESIGN GAP (operator-authorized scope 2026-12-23) `[code]`** — `DramaSessionCreation.LoadCastControls` / `LoadCastPresetOptionsAsync` and `DramaSessionOptions.razor` only render the fixed active `ScenarioSetup.Cast`, forcing catalog edits to switch between 1-man and 2/3-man nights | `DramaSessionCreation.cs:783-855`; `DramaSessionOptions.razor:270-360, 845-910`; `DECISIONS.md` (2026-12-23); [d527-handoffs/09](d527-handoffs/09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md) §3 | **open (planned for D-527 Phase 6, downstream of Phase 0C; `DQ-14`, `DQ-15`, `DQ-18` open)** — per-session `ResolvedSetupJson` cast editing only (within `1..MaxOtherMen`), live per-man preset/speech pickers, never mutating the catalog `ScenarioSetup`. |
| I-68 | No journaled mid-session cast introduction exists to add a brand-new other man after step-0 genesis | **DESIGN GAP (operator-authorized scope 2026-12-23) `[code]`** — `DramaJournalDelta`, `StateDelta`, `StateCommitter.ApplyDelta`, and `JournalReplay.Apply` mutate only existing agents; `DramaStepKind` has no cast-admission kind; `DramaStepPlanner.OrderParticipants` requires exact 1:1 bijection against static `ResolvedSetupJson.Cast`; `DramaStepCatalogBuilder` requires pinned `CharacterDefinition`/rules; `DramaWorkspace.razor` has no introduction UI | `DramaJournalDelta.cs:25-32`; `StateDelta.cs:54-60`; `JournalReplay.cs:88-115`; `IDramaJournalStore.cs:16-30`; `DramaStepPlanner.cs:335-385`; `DramaStepCatalog.cs:270-285, 361-370, 500-514`; `DramaWorkspace.razor`; [d527-handoffs/09](d527-handoffs/09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md) §4 | **open (planned for D-527 Phases 5–6, downstream of Phase 0C; `DQ-14`, `DQ-16`, `DQ-18` open)** — pure `CastAdmissionBuilder` reusing genesis primitives, `DramaStepKind.CastAdmission` + `WhenWritingNull` `CastAdmissionDelta` (byte-identical non-admission hashes), step-scoped effective cast order, catalog pin extension, workspace UI, and strict DQ-4 encounter-join separation. |
| I-69 | After a route-opened encounter closes, `ProfileDrivenDivergenceTests.DoseResponse_MidScene` has no common mid-scene window: the baseline closes its only encounter at beat 11 while the middle/far runs open at 18/20; `ReserveRouteAfterClose` never fires because its empty-pool guard returns on an eligible route itself | **IMPLEMENTATION BUG `[code; test]`** — D-590 makes the route beat the encounter opener, so a closed pair must be able to route again; the selector's post-close reservation was dead code (its guard returned on any eligible candidate and then searched only eligible candidates) and was attached to any null frame, not specifically a closed scene. The intended single decision path is the closed-pair route reservation; no fallback is allowed. | `StoryletSelector.ReserveRouteAfterClose`/`ApplyPrivateRouteReservation`; `ProfileDrivenDivergenceTests` route trace: baseline ordinary beats 13–25 had `brief.slip-away.*` eligible at salience 1,208–5,189 but never drawn, while `cover.pair.take` failed `preconditions,presence:scene` | **FIXED + targeted-tested; live route-openers verified, post-close re-route night acceptance owed** - closed-pair route reservation + open-encounter action predicate; tests 2/2, 81/81, PackValidity 14/14. [journal 96fee7d5-ed8b-4c1d-b785-2dee12f73c03] route beats open `enc:14:1` and `enc:16:2`; run fails at step 29 on separate `DRAMA-VER-001` placement/prose path; no route after step-21 close. |
| I-70 | Session `b032be24` delayed the first private-relocation watcher follow and played a second follow after finish/resolve/return | **IMPLEMENTATION BUG `[journal; code; test]`** — D-315 expects the follow to bridge a private relocation before the pair's ladder/finish, but `ApplyLadderOwnsTheOpenAct` ran first and displaced it; after return, `conceal.watcher.follow*` had no open-scene close gate and reserved `finishresolve.return` out of place | `StoryletSelector` pass order; `conceal.watcher.follow.md`, `.hunting.md`, `.ashamed.md`; session `b032be24-28e9-4a8c-8bab-32c960bf4094` steps 9–18 | **FIXED + targeted-tested 42/42; pack 2.0.39 seeded; live acceptance owed** — follow reserves before ladder ownership and all follow variants require an open scene. |
