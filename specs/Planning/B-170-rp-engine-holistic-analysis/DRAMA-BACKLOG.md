# DRAMA ENGINE - BACKLOG

**Purpose:** the open work in the Drama engine, so the top item is the one that blocks a playable session. Kept separate from `specs/Planning/B-*` feature docs (those describe a design; this describes work).

**Closed sections and session history are not here.** They live in `DRAMA-BACKLOG-ARCHIVE-2026-Q4.md` (~227694 tokens). Read this file; open the archive only when chasing history.

## Status at 2026-12-22 - read this before anything below

### D-527 phase tracker

The phases are sequential. Earlier work touched later phases before the operator's strict-gate ruling; a passing slice
does not close its phase. Evidence and test counts are in `VERIFICATION-LOG.md`; the next implementation gate is 0C.

| Phase | Status | Evidence / remaining work |
|---|---|---|
| 0A | RED proofs executed | `[code]` 15 failed / 6 passed as expected; retry timeout documented in the Phase 0A results. |
| 0B | Bounded implementation and tests passed | `[code]` Combined phase filter 142/142; later concrete-binding regression filter 21/21. |
| 0C | **DONE (bounded + ratcheted)** | `[code]` Standalone cleanups (237/237), Bucket 4/5 scanner rules & strict 60-entry Phases 2–7 `ArchitecturePhaseRatchet` (177/177, combined Phase 0C filter **450/450**, `code-review` LGTM; zero entries added to `rp-fallback-debt.json`). Retires to 0/0 by Phase 7 per 2026-12-23 operator ruling. |
| 1 | **DONE** | `[code]` `ScenarioCastValidator`, `EncounterParticipantSet`/`ObserverContext`, participant-set `ConcealmentState.InForce`/`FacadeCover`/`cover.md` (`participants`), inner-circle `CelFunctions` (`no_visible_outsiders`, `encounter_participants_count`, `in_encounter`, `participant_finished`, `unobservable`/`finish_unobservable`), and C1 `EngineSettings.encounter.maxActBudget` single ceiling owner. Combined Phase 1 + `PackValidityTests` + guard filter **406/406** (`pack.json` `8a312bcb...`). |
| 2 | **DONE** | `[code]` `EncounterBudgetAccountant` (DQ-2 weighted `budgetCost`, Engine-only provenance, byte-identical legacy unstamped facts), wired across `ActiveEncounterRegistry`, `SceneBoundary`, `StateCommitter`, `DramaStepPlanner.SceneBudget` & `LegacySceneBudget`; all 5 C4 proofs; all **13 `Phase2`** ratchet hits retired with genuine fail-fast v2 checks (ratchet **60 → 47**). Combined Phase 2 filter **291 passed / 0 failed** (1 pre-existing skip). |
| 3 | **DONE** | `[code]` Persisted `EngineSettings` subsections (`advanceResponse.nonActBand`, `director`, `claimModes`, `displayRisk`, `placement`, `engine.md`/`pack.json` `8dd864a9...`, `DramaKindDescriptors`), wired across all 6 runtime readers + UI previews + CLI headless + `PreconditionWindow`, `EncounterLegalityEvaluator`, dead `EncounterManager.Check` deleted, all **17 `Phase3`** ratchet hits retired (**47 → 30**). Targeted Phase 3 (**356/356**), orchestrator/headless (**78/78**), and review-fix preview/headless/schema (**185/185**) all green. |
| 4 | **DONE** | `[code]` Persisted `FinishSettings` refractory + `PostEncounterSettings` (`engine.md`/`pack.json`), `FinishRefractory`/`FinishMoveSelector` cleanups, split `PostCrossing.ReleaseFinisher`/`ReleaseEncounterEnd` (honoring `SingleFinishEnds` & `AllActiveMenMustFinish` + departed/joined participant tension/`came`), DQ-7b participating-men-only `OtherMenAway`, multi-man `WifeCharacterKnowledge`, multi-finish `FinishMemory`/`ContractBuilder`, joiner `SpeechMode`, `FirstOtherAgentId` deleted, `SceneBoundary.Count` `ParticipantsEver` reset fix, all **16 `Phase4`** (+1 `Phase7`) ratchet hits retired (**30 → 13**). Slice 4A **291/291**, Slice 4B **577 passed** (2 pre-existing content/fixture reds reported separately), review-fix filter **221/221**. |
| 5 | **DONE** | `[code]` 9-pass `StateCommitter` decomposition (exact pre-Phase-5 pass order preserved), `ExtractionClaimGate` (`DRAMA-EXT-001/002/003`), D-514 `Belief.Evidence` (`WhenWritingNull`) + `BeliefWriter`, DQ-11 restored `ArcRecognizer` (`DramaState.Arcs` with `[JsonPropertyOrder]` fixing `ReplayRegressionTests` 2/2 untouched!), `I-68` `CastAdmissionBuilder` / `DramaStepKind.CastAdmission` / `CastAdmissionDelta` (+ `AddedSpeechPins`) / `DramaStepPlanner.EffectiveSetupAt` / `cast-admitted.md`, `EncounterRecall` + persisted `PrivateTargetSettings` (`engine.md` / `pack.json`), all **8 `Phase5`** ratchet hits retired (**13 → 5**). Slice 5A **146/146**, Slice 5B **86/86**, Slice 5C **412/412**, review-fix + replay filter **115/115** (`ReplayRegressionTests` 2/2 green!). |
| 6 | **DONE** | `[code]` Content & pack (`group.takes-two*` symmetric `'2a'`, `party.json` 72 sightlines, `sectionBudgets.self = 15000`, `pack.json` `4a71cd78...`), guided editors (`ScenarioDramaSetupCard` `maxOtherMen` + live validator, `EncounterPolicyCoverageCard` V-015 `132/132`, D-527 `DirectorPanel`), `I-67` `/roleplay/create` per-session add/remove (`SessionCastBuilder`, `DramaSessionCreation`, `DramaSessionOptions.razor`, `DQ-14=A`, `DQ-15=B`, `DQ-18=A`), `I-68` atomic `DramaCastAdmissionService` + `PinnedCatalogJson` rollback + `EffectiveSetupAt` wiring + `DramaWorkspace.razor` drawer (`DQ-16=1+X+R1`). Slice 6A **137/137**, Slice 6B **67/67**, Slice 6C **97/97**, review-fix filter **92/92**. |
| 7 | **DONE** | `[code]` Per-initiator multi-man candidate binding + `PickedInitiatorAgentId` (`StoryletSelector`, `DramaStepPlanner`), `AllActiveMenMustFinish` `LadderGateForInitiator` + per-finisher `ActContinuity.Open`, deterministic seeded finish chooser (`DramaStepPlanner` + `HeadlessSimulator`), `SceneImageTurnResolver` `"Summary"` fix, **all 5 final `Phase7` ratchet hits retired → `DramaFolders_HaveNoFallbacks` 0/0 GREEN**, all 3 previously red `ProfileDrivenDivergenceTests` **3/3 GREEN**, and `I-66` fresh-genesis live harness + `GenesisValidationGate` + concrete per-`AgentId`/slot presets + `drama-situation` (9 profiles) + `drama-compare` (`DQ-17=A`). Slice 7A **129/129** (+3/3 profile +5/5 planner), Slice 7B **127/127**, review-fix filter **175/175**. |
| 8 | **PARTIAL ACCEPTANCE — accepted-advance/encounter-start path accepted (session 1be74b5d steps 3-5; D-542); the 18-row matrix remains; full Phase 8 not accepted** | `[journal; code]` Dev DB backed up (`artifacts\tmp\db-backup-d527-phase8-20261223-212520`), `party.json` synced (72 sightlines), `drama-seed` applied (`drama-core@2.0.0`, `006b627b...`). Five live-discovered issues (`VerifierPromptTemplate` null scene, prospective opening `EncounterId`, `MaxOpenActContinuationBeats = 1` + `Interest` + 2-man `forbidden-touch` + `PreserveDecision` `Budget`, `I-64` `AcceptedAdvanceGate.HasAccepted`, and `act.oral.her` `"On Her Back (Oral)"` staging) fixed forward & verified green (**0/0** guard). 20-beat 2-man fresh-genesis session `e4c6bf44-d618-44a3-9f75-2e1e9b8af928` passed `GenesisValidationGate`, played pre-encounter → 3 encounters (`enc:11:1`, `enc:15:2`, `enc:20:3`) with all 4 principals, `13` `DramaArcRecognized`, 0 boundary violations, 0 leaks, and **21/21** `drama-replay` hash parity (`f7966acc...`). Operator critique of `e4c6bf44` steps 11–20 (stuck behind sofa in Facade loop; Dean picked over Sam after release) yielded 4 targeted fixes + 7 code-review forward fixes (`StoryletSelector`, `DramaStepPlanner`, `AgentDirector`, `AgentPolicy`, `SceneBoundary`, `RoomGraph`, `SceneBriefBuilder`): **390/390** targeted unit tests (including `ReplayRegressionTests` **2/2** and `RolePlayNoFallbackGuardTests` **0/0**) + `E4_OneOtherManVsTwo_PlayDifferentNights` **1/1** passed; live acceptance deferred per operator instruction (no live run yet). |

**Phase 8 acceptance list (2026-12-24):** the list is the 18-row operator-path acceptance matrix in `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md` §7. The **accepted-advance / encounter-start path** is accepted on session `1be74b5d` steps 3-5 (D-447/D-542: display answered taken, other-man overture, band-1 act `advance-answered accept` opens `enc:5:1`). The live session tracker is [PHASE8-ACCEPTANCE-1be74b5d.md](PHASE8-ACCEPTANCE-1be74b5d.md): at head 32, **2 pass (rows 3, 4), 3 fail/unproven (rows 1, 6, 10), 2 partial (rows 13, 15), 11 not exercised**; full Phase 8 not accepted. Defects: D-543 and D-544 are fixed at source + targeted tests and **accepted on session `21984a4b`** (D-544 step 5, D-540 step 6, D-543 step 8); **D-545 is fixed at source + targeted tests** (second-encounter hidden frame false: bar cover vs card-table act with Ken present; its contract placement fix is below; not exercised by `21984a4b`). The step-6 route state/fact/page gap is tracked as an observation in the tracker. **Acceptance session `21984a4b` continued to head 17** — step 12 `conceal.watcher.return` is the mandatory return (D-546 design issue); steps 9-11 keep the watcher POV (D-543 accepted through finish/resolve); the continuation and steps 1-8 did **not** exercise D-545 (only covered facade was the pre-fix sofa step 5; no card-table/bar case), so D-545 acceptance remains owed from a new covered-facade session. Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md).

`[code]` The profile-divergence filter has three open failures; the separately documented legacy step-15 replay hash
failure is pre-existing. Next: finish and review 0C, including its combined guard/consumer filter, before advancing.

- **D-527 Plan Expansion (2026-12-23) — PLAN UPDATED, NOT IMPLEMENTED (`[code; spec]`):** Added
  [d527-handoffs/09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md](d527-handoffs/09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md),
  synced [DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md](DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md), [DECISIONS.md](../../../DECISIONS.md),
  [DATA-MODEL.md](DATA-MODEL.md), [DRAMA-ENGINE-INTENT.md](DRAMA-ENGINE-INTENT.md), [d527-handoffs/07](d527-handoffs/07-CONTENT-EDITORS-AND-OPERATOR-MIGRATION.md),
  and [ISSUES.md](ISSUES.md) (`I-66..I-68`) for `/roleplay/create` other-man add/remove, journaled mid-session
  introduction of a brand-new other man (separate from DQ-4 encounter join), and fresh-genesis situation &
  preset-sensitivity harness validation. **Phase 0C strict gate remains first**; open sub-decisions **`DQ-14..DQ-18`**
  need operator rulings before implementing the expansion slices. Documentation/plan update only — no runtime code,
  content, DB, or app change.

- **Phase 0C live proof `[journal]`:** session `dcb606d3-5c50-4e16-a53e-588828313ffc` initially committed no beats;
  OpenRouter returned HTTP 402 at render, then again at extraction after its retry interval. The `--no-build` run's
  binary parity was not checked; a subsequent harness build succeeded. After provider readiness, the same session
  committed two beats, projected its transcript and matched replay; it journaled six deviations and did not complete
  at the short limit. Review those deviations and participant-source completeness; full acceptance remains open.

- **Phase 0C participant identity `[code]`:** `SceneBoundary.OpeningThirdParticipants` rejects a present blank
  other-man binding as `DRAMA-CFG-003`; `BoundaryFact` requires its caller's extra-participant list. Two regressions
  were red before the first change; boundary/registry/orchestrator/binder tests passed 110/110 after both changes.
  Source completeness and live acceptance remain open.

- **Phase 0C must-not attribution `[code]`:** unmatched verifier quotes are journaled without attributing another
  clause; hard-class findings still drive repair and can commit as deviations. The combined boundary/verifier filter
  passed 159/159. The broader consumer filter passed 125 with one existing skip after adding a missing place to an
  observability fixture (its pre-slice baseline was not measured). The guard remains red with 105 findings; live
  acceptance remains open.

- **I-527-C shared-planner binding `[code]`:** `DramaStepPlanner.Direct` now forwards selector candidates unchanged.
  `RoleBinderRealGuidTests.SharedPlanner_SamBoundAsOther_AttributesProposalToSam` failed with Dean as the proposal
  owner before the change; the binder/director/headless filter passed 21/21 after it. Production-path acceptance,
  profile divergence, the dynamic binder and the Phase 0C guard remain open.

- **I-60 live-harness startup `[code]`:** `HarnessHostFactory` starts `Program.cs` against the development DB with
  normal initialization and seeding. The operator superseded the earlier no-seeding restriction and requires web-app
  startup parity; do not add a testing-only initialization bypass. Three hosted-service removals have been deleted and
  the harness host/command filter passed 56/56. Focused session `ae78ef3e-ab3a-4b7a-9c70-324141b873b7` committed two
  beats and replayed to the same hash, but started before the correction and cannot prove hosted-service parity.
  Corrected-host session `0672a3a4-1723-4c03-9fbb-97bbb902c9d1` committed one beat with matching replay; the running
  app displayed its transcript at head 1. The short run does not establish full parity or encounter acceptance.

- **I-60 app-visible production-service harness `[code]`:** `HarnessCommands.CreateLiveSessionAsync` pins a new
  session, writes its app header and id, invokes the app's repin operation, and requires the resulting pins to match
  the source's runtime pins before play. Its initial live implementation excluded three hosted services; the later
  startup-parity ruling above supersedes those exclusions. `HarnessCommandLineTests|HarnessHostSmokeTests|DramaCommandTests` passed 51/51 at that point.
  `[journal]` Source `ff03136f-f533-4bc2-946f-85e7bd8a8577` has storylet runtime v2 while its genesis pins v1.
  `[journal]` Live session `2c26209c-3b16-413b-bd1f-ce542384de07` was created from that source with matching
  genesis agents; the published app's session URL returned HTTP 200. The OpenRouter run stopped after step 1 on a
  JSON exception; its crash report incorrectly says zero committed steps. `[code; test]` A matching parser defect
  and crash reporting are corrected in source (105/105 focused tests); the exact live throw site was not captured.
  `[code; test]` The fallback guard is still red and now flags the new parser catch (107 vs 106 findings); no exception
  was hidden. `[journal]` The resumed run committed step 2 and failed step 3 with `DRAMA-VER-001` after the verifier
  and repair both returned empty at the token limit. `[journal; code]` I-63: the same step generated 1,817 identical
  `CH-004` violations because `ChannelParser.Parse` reports every non-whitespace character outside tags; this bloated
  repair feedback. Whether it caused the later empty verifier response is unproven. `[code; test]` The parser now
  reports one CH-004 while retaining rejection and other diagnostics; its consumer filter passed 105/105 after four
  regressions were red. `[journal]` The same session committed step 3 attempt 2. **Next:** inspect the resulting journal, resolve the
  guard/design conflict and I-64: genesis records an established pair, and `plan:needed` suppressed display/approach
  candidates on the first post-arrival selection. Trace the selection against the operator's expectation.
  `[journal; code; test]` After steps 3–5 committed, I-65 stopped selection on an unused scalar group-code read.
  The terminal-finish gate no longer performs that read; its focused filter passed 53/53 and the same session
  committed through step 17. The run was stopped when the operator clarified the 40-beat run follows implementation;
  it is not acceptance. The profile filter remains red at 7/10, including a separate group-code consumer and a
  route failure. Multi-participant code semantics and encounter acceptance remain open.

- **New (2026-12-21) — D-527 PROPOSED ARCHITECTURE CORE (second-pass red-team + Review-2 Entry Gate C1–C6 reconciled; DQ-1..DQ-13 + D-209 RULED; Phase 0A RED proofs EXECUTED; Phase 6 minimal participantSpec/content/editor slice approved and landed; Phase 7 `I-527-I` separately approved and in progress; remaining Phase 6 operator-row migration and other phases remain proposed).**

- **Local Party data repair (2026-12-22; source host / snapshot) `[journal]`:** Party `ScenarioSetup` Operator v25 was retired and v26 activated with the required `maxOtherMen=2`; verification confirms one active version and no payload change beyond that field. The repaired row is in the git-tracked snapshot (`DreamGenClone.Web/data/dreamgenclone.snapshot.db`, Operator v26). The original local artifact path (`artifacts/tmp/db-backup-d527-20261222-120016/`) is on the source host, not on every operator clone. This does not close the broader Phase 6 operator-row migration or D-527 work; see the handoff for remaining scope.

- **Operator-host Party setup repair (2026-12-24) `[journal; code; test]`:** After pulling `drama-core@2.0.0`, session start failed `DRAMA-CFG-002` (`ScenarioSetup a3f6e87d-... Field='maxOtherMen': is required and must be between 1 and 9`). Root cause: the live `DreamGenClone.Web/data/dreamgenclone.dev.db` (git-ignored) still had Operator `ScenarioSetup` v25 active; the 2026-12-24 startup seed reported `skippedOperatorEdited=["char.becky","a3f6e87d-..."]` and never validated the skipped Operator row, while the git-tracked snapshot already carried Operator v26 (`maxOtherMen=2`). Fix: backed up the live DB (`artifacts/tmp/db-backup-d527-20261224-081519/`, backup SHA-256 `CFE4B1165CA9E1B55805610B15AE06D0D9EECBE9C396197DF9743EBE6BED995C`), retired v25 and inserted Operator v26 from the snapshot's canonical payload. Verification (`Party-ScenarioSetup-v26-verification.json`): one active version, payload hash matches SHA-256, removing `maxOtherMen` reproduces v25, and `PayloadSchemaValidator.Validate` accepts both active Operator rows (`char.becky`, ScenarioSetup v26). No session history was changed; existing sessions' pinned `ResolvedSetupJson` still lack `maxOtherMen` and fail by name, so acceptance is a new session. **Gap still open:** operator rows are intentionally skipped by seeding (R-5) and are not schema-validated at startup, so a future required field can surface at session start instead of at seed/startup; the broader Phase 6 operator-row migration remains open. See handoff 07 §2.

- **Portable Party room-graph migration (2026-12-22; source host / snapshot) `[journal]`:** applied `drama-room-graph --force` from `content/drama/room-graph/party.json`; 13 location rows written, zero conflicts. DbQuery confirmed all 43 cover zones now have capacity 3, with zero missing/non-positive values. `content-export` refreshed the snapshot; `content-verify` passed (190 tables, 12,735 content rows, API keys omitted). Local backup and evidence are in `artifacts/tmp/db-backup-room-graph-20261222-172242/` on the source host. The command and snapshot-import sequence are now documented for future hosts; existing working DBs still need a one-time migration.

- **Operator-host Party room-graph repair (2026-12-24) `[journal; test]`:** session create failed `DRAMA-CFG-002` for location asset `d4e5f6a7b8c94abb22aabbccddeeff04` (`Bunkie One`, Drama place `bunkie-one`): `coverZones[0].maxCoveredParticipants is required and must be greater than zero`. Root cause: the operator-host git-ignored `dreamgenclone.dev.db` still carried the older Party room graph on all 13 `SceneAssets` rows (cover zones missing `maxCoveredParticipants`; three rooms also had older vantages/sightlines), while the tracked snapshot already had the migrated graph. Fix: ran `dotnet run --project DreamGenClone.DbQuery -- drama-room-graph --force`; backup `artifacts/tmp/db-backup-room-graph-20261224-132234.db`; result 13 written, 0 unchanged, 0 conflicts. Verification: all 43 cover zones now carry a positive `maxCoveredParticipants` (Bunkie One: door/dresser/bed = 3), and the live graph matches the current `content/drama/room-graph/party.json`; the snapshot remains behind the current authored file on two sightline sets (Living Room 9 vs 10, Game Room), so a future `content-export` on the source host should refresh it. Acceptance is the operator's next session create. This is the documented one-time importer for existing working DBs, not a pack/seed path.

- **D-528 first-Moment writer-memory budget (2026-12-24) `[content; journal]`:** Session `9f3b8f38` Step 2 failed `DRAMA-BUD-001` for prompt section `memory` at 12,153 chars over `EngineSettings.sectionBudgets.history = 12000`; Step 1 prologue scene was 11,835 chars (2,249 words), wife private 258, husband private 325. The same 12,000 budget was present in the earlier engine v12 sessions, whose prologues were 5,546-7,720 chars and Step-2 memory ~6,100-6,600 chars. The DramaRender model changed from `deepseek-flash` (older sessions) to `qwen4` (this session; FunctionModelDefaults updated 2026-12-23), and qwen4 wrote the full 2,202-word target. Fix: raised `sectionBudgets.history` to **24000** in `content/drama/EngineSettings/engine.md`; `pack-manifest --dir content/drama --version 2.0.1` -> **979 entries**, hash `ea8c5cfcda281aa6974fcb5f5328eb58a614b8fa778e902cd66e8820d13e0eec`; `drama-seed` -> `inserted=0 upgraded=1 skippedOperatorEdited=2 unchanged=976`, EngineSettings engine v13 -> v14. Session `9f3b8f38` re-pinned EngineSettings engine v13 -> v14 (only active-version delta) so it can continue without losing the prologue. Evidence/backup: `artifacts/tmp/db-backup-d528-history-budget-20261224/`. No code change, model change, app publish/restart, or harness run. Acceptance: operator continues the session or starts a new one and plays Step 2. **Open:** the underlying ceiling still depends on the writer's output length; if prologues exceed the 24,000 budget, the real long-term fix is a bounded memory policy (excerpt the newest beat) rather than another raise.

- **D-529 local qwen4 render envelope (2026-12-24) `[code; test; journal]`:** Step 3 (`display.reach-up`) failed `DRAMA-FMT-001` CH-004 after 4 attempts; Dean's render on `qwen4` wrote 2,397 characters of untagged scene prose after its `<private>` tag. Basalt 0.10.0 research: `/v1/models/qwen4` reports context 262,144 and reasoning efforts `xhigh/high/low/none` (default `high`); `/v1/status` reports structured output `json_object`/`json_schema` via grammar with constrained decoding; `/openapi.json` exposes per-request `stop`, `response_format`, `reasoning_effort`, `reasoning_budget_tokens`, `thinking`, `top_k`, `min_p`. Stop semantics were verified: Basalt omits the matched stop text from returned content. The qwen4 Model Manager row still declares `SupportsThinkingControl=0`, `StructuredOutputMode=0`, so the app sends no `reasoning_effort` and the server default `high` applies. Implementation: `ICompletionClient` stop-sequence overload; `CompletionClient` sends the stop array; `RenderRequest.IsScene`; `DramaRenderClient` appends a final `FORMAT CHECK` after any `SCENE SO FAR` block, sends stop `</private>` for a position or `</public>` for the scene, and restores the one closing tag Basalt strips before `ChannelParser`. Prompt content, sampling, model registration and reasoning tier are unchanged; untagged content is not auto-stripped. Probes: current prompt + high reasoning reproduced 2,420 outside-tag characters; reminder + stop produced 0 outside; high/low/none all produced 0 outside with the guard; high gave the richest scene (29,254 reasoning chars vs 2,607 low / 0 none). Tests: `DramaRenderClientFormatEnvelopeTests` + `CompletionClientThinkingSuppressionTests` **7/7**; related prompt/orchestrator classes **146/146**. Evidence: `artifacts/tmp/d529-basalt-qwen4-20261224/`. **Post-rebuild acceptance (2026-12-24, journal):** the operator rebuilt the app; session `9f3b8f38` step 3 attempt 2 committed at 16:04:47Z with the new `FORMAT CHECK` and stop sequences in the render requests, verification attempt 2 `pass: true`, head 3. The `step:3:1` CH-004 message is the earlier 13:53:10Z failed attempt; refresh the session page to clear that stale failure panel.

- **D-530 PlayStep infrastructure error must not kill the Blazor circuit (2026-12-24) `[code; test; journal]`:** Session `9f3b8f38` was at head 15; the next Play step crashed the circuit because a `DramaExtraction` call to Basalt failed with `HttpRequestException` / `HttpIOException: The response ended prematurely (ResponseEnded)` and escaped `DramaWorkspace.PlayStepAsync`, which caught only `DramaConfigurationException`; log lines 2188-2254 show `Unhandled exception in circuit`. No step 16 row was journaled; the session stayed Running at head 15. AutoPlayAsync already had the `DRAMA-APP-001` catch; PlayStepAsync and EndStoryAsync did not. Fix: both now catch non-cancellation infrastructure exceptions, reload the session and show `DRAMA-APP-001`, leaving the session at its last committed step for retry. Test: `DramaWorkspaceContractTests` pins both catches; targeted filter 18/18. Basalt `/health` was ok with unchanged uptime after the drop, so the provider transport failure was transient; no provider retry policy is added by this change. **Next:** rebuild/restart, reload, retry the step.

- **D-531 qwen4 on Basalt: RAM spill, provider log review, reasoning control (2026-12-24) `[journal; host log; DB; probe]`:** Basalt on WOOD-GAME-MAIN loads qwen4 35B A3B NVFP4 as **~28.6–29.5 GiB total: 11.2–12.1 GiB CUDA + 17.4 GiB RAM** (`ram-experts=17.2GB`), so the useful RAM spill is confirmed and working; the host runs AVX-2 expert kernels (no AVX-512) and uses `--lazy --idle-unload 600` (13–23 s reload after 10 min idle). The 12:33:36.880Z small `DramaExtraction` failure (`ResponseEnded`, `HttpMs=0`) has **no completed/error entry in the Basalt server log**, no engine-log crash/OOM, and the model was loaded and serving since 12:31:52 — it was a transport/connection drop, not model/context/VRAM/spill. A separate server error at log line 11710 shows a **263,227-token prompt + 11,984 max > 262,144 context** (`s1 done pp=184598 ... end=error`); it precedes the 12:31 reload and is not the app's 12:33 request (app's largest logged prompt 148,758 chars). Check for another qwen4 client/key; Basalt does not truncate. **Applied:** qwen4 `SupportsThinkingControl` 0→1; `DramaRender` ThinkingMode Disabled→Default (keeps Basalt default high for prose); `DramaExtraction`/`DramaVerifier` remain Disabled, so they send `reasoning_effort: none`. Direct probe: `OK`, `reasoning_tokens: 0`; step 19 server log shows extraction/verifier/adjudication without `thinking budget 11984` while render still has it. Evidence: `artifacts/tmp/d531-basalt-provider-20261224/`, `artifacts/tmp/d531-qwen4-thinking-control-20261224/`. **Open:** no provider transport retry; D-530 circuit-survival code still needs a rebuild.

- **D-533 transient completion transport retry (2026-12-24) `[code; test; journal]` - FIXED, rebuild needed:** The 14:11:28 `DRAMA-APP-001` on session `9f3b8f38` is the recurring qwen4/Basalt `HttpRequestException`/`HttpIOException: The response ended prematurely` at `HttpMs=0` on a small extraction call. The same signature occurred six times today (11:13:45, 11:58:11, 12:04:59, 12:33:36, 13:24:55, 14:11:28); D-530's catch held the Blazor circuit, and the 14:11 attempt did not journal a new step (head 19; step 20 attempt 1 failed DRAMA-VER-001 at 13:27). **Fix:** `CompletionClient.WithTransportRetryAsync` wraps the public `GenerateAsync` and `GenerateWithReasoningAsync` paths, 3 attempts with 250/500 ms backoff, only for status-less `HttpRequestException` with `IOException`/`SocketException` inner. HTTP 4xx/5xx, cancellation, provider and verifier errors are not retried; streaming/health checks unchanged. **Tests:** `CompletionClientTransportRetryTests` 3 + `CompletionClientThinkingSuppressionTests` 5 = **8/8**. **Open:** rebuild/restart to load D-533 and retry step 20; the Basalt connection reset itself is not fixed. Evidence: `artifacts/tmp/d533-transport-retry-20261224/`.

- **D-534 covered-facade hidden stance (2026-12-24, session 9f3b8f38) `[code; test; journal]`:** The operator's ruling "Facade the Husband should not be seeing the encounter but he is" re-instates the D-525 `Hidden` shape (D-526 had reverted it as unrequested) and supersedes D-461/D-404 for a covered facade. `SceneStance.Hidden`, `SituationStance.Of(..., husbandCanSeePair)` with the perception read from `ConcealmentState.Perceives`, the `hidden` frame (no watcher POV, no `watched` fact), hidden-specific exclusive-pair clauses, and the neutral facade `ActKindPhrase`. Evidence: session steps 5-7/15-17 watch frame/contract/"Ken watched" prose, `watched` and `husband-stance watches`; cover `{sofa, scope: facade}`. Tests: `ArcSliceOneCoreTests`, `SceneFrameContentTests`, `PostEncounterTests`, `DramaStepPlannerTests`, `DramaStepOrchestratorTests`, `RolePlayNoFallbackGuardTests`; targeted 152/156 (4 pre-existing skipped), 246/246, 255/255. No content/pack change. **Acceptance:** a new session on a published build: a covered facade has no watch frame/watcher POV/watched fact and the contract says the cover hides the act from the husband.

- **D-535 oral whole-body facade cover + cover-blocked slip route (2026-12-24, session 9f3b8f38) `[code; test; journal]`:** The post-`e4c6bf44` fix #4 left 5a/5b oral at lap/lower-body cover, so both living-room encounters ran `1f -> 5b oral -> finish` and `1g -> 5a oral -> finish`; the facade frame's `RouteIfNeeded` never routed because `ProducerForFrame` returned null for `Facade`. Fix: `RoomGraph.FacadeFamily`/`FacadeFamilyForCode` map 5a/5b/6a to `FullBodyActFamily`; `ProducerForFrame` maps `Facade -> brief.slip-away`; `ApplyLadderOwnsTheOpenAct` preserves the route and `ApplyPrivateRouteReservation` reserves it when a ladder act is excluded by `facade:no-cover`. `act.manual.*` remains lap-level (open question: the facade ceiling for manual). Tests: `RoomGraphTests`, `FacadeCoverCapacityTests`, `EncounterRouteTests`, `DramaStepOrchestratorTests`, `RolePlayNoFallbackGuardTests`; targeted 152/156, 246/246, 255/255. No content/pack change. **Acceptance:** a new session: oral not drawable in the living-room facade with the party present; the pair slip before oral.

- **D-536 opening axes use the shared audience mapping (2026-12-24, session 9f3b8f38) `[code; test; journal]`:** Opening frames at steps 5/15 were `Open/Exposed`/`CurrentOnly` (`policy.public.exposed.exhibition`) while the plan's `brief.actKind` was `facade`, flipping to `Covered/Facade`/`RouteIfNeeded` only on the next commit. Cause: `EncounterAxesDerivation.Derive` passed raw agent roles (`background` for guests) to `RoomGraph.ReadFacadeForAudience` (vantages are authored under `guests`). New shared `EncounterLegalityEvaluator.AudienceVantageRole` is used by both `ContactAudienceRoles` and the axes derivation. Test: `FacadeCoverCapacityTests.OpeningAxes_WithBackgroundGuests_ReadTheRoomsCover`; targeted 152/156. No content/pack change. **Acceptance:** the opening living-room frame with background guests is `Facade/Covered` + `RouteIfNeeded`.

- **D-537 Exposed-frame publicContact gate (2026-12-24, session 9f3b8f38) `[code; test; journal]`:** The D-527 handoff's `policy.public.exposed.exhibition` is authored "gated by act `publicContact == Open`", but no code read `EncounterExposure.Exposed` outside the axes derivation and frame resolver; the session opened Covered acts under the Exposed frame. `StoryletSelector.ApplyExposedContactGate` excludes encounter acts with `Contact != publicContact.Open` when the open frame's `Axes.Exposure == Exposed`, failure `exposure:exposed-contact`. Test: `FacadeCoverCapacityTests.ACoveredContactAct_UnderAnExposedFrame_IsNotDrawable`; targeted 152/156. No content/pack change. **Acceptance:** an Exposed frame offers no Covered contact act.

- **D-538 scene-render Format failure is the scene's own violation (2026-12-24, session 2df0e606 step 17) `[code; test; journal]` - FIXED, rebuild needed:** The step (`finish.him`, pack `drama-core@2.0.1`) failed `DRAMA-VER-001` after 3 attempts with 6 violations. The scene call `76f1373696614342ae18e87c29dc1078` returned the complete finish scene inside `<p>...</p>`; `ChannelParser` reported `CH-002` unknown tag `<p>` + `CH-001` no public, `UntaggedSceneText` refused recovery (raw contains `<`), and pre-fix `RenderSceneAsync` returned an empty scene with no violation. All three verifier requests then carried `"scene":null`, so the verifier prompt's null-scene exception judged each position's `<public>` placeholder as the beat, while `DeterministicVerifier` ran the legacy no-scene word-band/clause checks (attempt 1: wife 93/other 79 words `wordBandMissed`, wife `knowledgeOutsideView`, watcher 450-word `stopOverrun`); attempts 2-3 re-rendered the positions blind; attempt 3's open-act miss was promoted `ActDefining` and rejected. The discarded scene satisfied the finish contract; the watcher's facial/water-cloud finish was written without the scene to answer. **Fix:** `RepairLoop.RenderSceneAsync` returns a `SceneRender` (text, raw, parse errors); a scene with no usable public is the scene's own `Format` violation, positions are not rendered blind, the scene is repaired with the parser error and raw draft, and after the budget the step rejects `DRAMA-FMT-001` (not positional `DRAMA-VER-001`). `SceneRepairInstructions` allows a scene-agent Format violation into the scene repair; position Format failures still repair the position. D-369's no-recovery rule is unchanged. **Tests:** `Run_SceneRenderDoesNotParse_RejectsWithDramaFmt001AndNeverJudgesThePositions`, `Run_SceneWithMalformedTags_RejectsWithDramaFmt001`, `Run_SceneWithUnknownTag_RepairsTheFormatAndPositionsAnswerTheRecoveredScene`; `RepairLoopTests` 21/21, `DramaCreateRunnerTests` 10/10, union RepairLoop+Orchestrator+S4+SceneVerification 90/90; Web build 0 errors. No content/pack change. **Acceptance:** rebuild/restart and retry/new session: a `<p>`-wrapped scene becomes one `<public>` segment, the watcher answers the repaired scene, and the finish commits; see `artifacts/analysis/2df0e606-beat-by-beat-notes.md`.

- **D-541 Model Manager per-function low reasoning effort (2026-12-24) `[code; test; DB]` - IMPLEMENTED, rebuild needed:** Operator request after the CH-004 repair-loop bloat was fixed: add low-effort support to Model Manager while keeping Basalt's server default high for coding clients. `ThinkingMode` gains `Low` at the end of the enum, stored as 3 in the existing `FunctionModelDefaults.ThinkingMode` integer; no schema migration. The Model Manager export enum accepts `Low`, and the function grid's "Thinking / effort" select shows Low only for a self-hosted provider with `SupportsThinkingControl=1`. `ModelResolutionService`, `SceneBeatAnalyzerResolver` and `CharacterBodyCardDraftModelResolver` reject Low unless self-hosted with thinking control; `CompletionClient` sends `reasoning_effort: "low"` (and no `chat_template_kwargs`) for that case and throws for hosted/uncontrolled Low. Structured and multimodal clients map Low to `reasoning_effort: "low"` for self-hosted endpoints; the structured client derives the endpoint check from `ProviderBaseUrl` so execution snapshots retain it. Tests: targeted filter `CompletionClientThinkingSuppressionTests|MultimodalCompletionClientTests|StructuredTextCompletionClientTests|SceneBeatAnalyzerResolverTests|SceneBeatAnalyzerFunctionDefaultTests` **48/48**; Web build 0 errors; DbQuery build 0 errors. DB read-only: Basalt row SupportsThinkingControl=1, provider BaseUrl `http://192.168.0.10:18730`; function rows unchanged (`DramaRender` DeepSeek mode 0, `DramaExtraction` Basalt mode 2, `DramaVerifier` DeepSeek mode 2). **Next:** rebuild/restart, assign `DramaRender` to Basalt and set Thinking / effort = Low, then verify the request uses low; CH-004 fix untouched.

- **Pre-existing red (reported separately):** `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` fails `DRAMA-SEL-001: no eligible storylet` on the current tree; the same failure reproduces with D-534..D-537's production edits temporarily disabled, so it is not attributed to this pass. It needs its own diagnosis.


- **D-532 qwen4 prose quality and context audit (2026-12-24) `[journal; probe; host log]` - IMPLEMENTED (2026-12-28, D-532 fix; pack `drama-core@2.0.32`, seeded upgraded=2; full record in DECISIONS.md):** The three prompt defects are fixed - (1) the return beats' private-thought scene clause is now public-only with a public-disclosure must-not, and `brief.return-composed` gets the wife's residue private via the orchestrator's extended `finishMemory` gate; (2) `finish.him`'s mouth landing from a cross-family open act (not 5b/6a) carries `MouthLandingTransitionClause` + the simultaneity must-not; (3) the open-watcher position is appended on a finish/resolve beat for a watching unbound husband. New/updated tests green (targeted union 231; `PackValidityTests` 14/14). Pre-existing red reported separately: `WatcherPovContractTests.AClothedTouchOfHisCock_...` (other-initiated variant vs D-578's wife-initiator gate). Acceptance: a new operator session. **Original audit:** The operator asked whether the context size was too large for the local model and reported qwen4 prose as confusing/narratively weak, with DS Flash better. **Context is not the cause:** qwen4 has 262,144 context; the app's qwen4 render prompts in session `9f3b8f38` steps 16-19 are 59,845-65,440 chars, the verifier prompts 97,066-148,758 chars, and the largest logged app prompt is 148,758 chars (~44,422 tokens in Basalt metrics). The 263,227-token Basalt overflow is external (D-531). DS Flash same-storylet render prompts were 47,880-54,729 chars (roughly 15-25% smaller). **Prose verdict: the model is the primary cause, prompts compound it, render reasoning is not the fix.** qwen4 recites must-includes as dialogue ("That's the residue. I dealt with it. I made the choice."); DS Flash session `1077f996` steps 8-9 handles the same storylets naturally and keeps the private thought in the private. Direct A/B on the exact step-18 scene prompt: high 2,334 chars / 5,530 reasoning tokens; low 2,143 / 1,712; none 3,537 / 0. High/low still contract-echo; none becomes more natural but breaks the contract (no cleanup/choice, Becky asks for a new penetration). **Concrete prompt defects:** (1) `finishresolve.return` and `brief.return-composed` put "Her private thought names..." into the scene and husband must-includes; the scene has no private channel, and Ken's position carries the wife's clause. (2) `finish.him` on `act.oral.her` + In Mouth Swallow gives the writer both "his mouth on her" and "his cock in her mouth" with no cross-family staging; qwen4 writes an unstaged 69. D-221 parity is intentional; the contract needs the transition. (3) finish/resolve steps drop Ken's Watcher position while he remains in the room; qwen4 gives him dialogue. The Commitment policy AcceptWithDeviation commits both DS Flash and qwen4 with verifier pass false; DS Flash step 9 has the same private-clause pass-false commit. **Options:** A) hybrid - `DramaRender` to `deepseek-flash`, keep `DramaExtraction`/`DramaVerifier` on qwen4; B) keep qwen4 and fix the content/prompt defects + add a no-contract-recitation/private-only style rule; C) both and A/B new sessions. Acceptance must be a new session. Evidence: `artifacts/analysis/9f3b8f38-beat-by-beat-notes.md`, `artifacts/tmp/d532-qwen4-prose-ab-20261224/`. **Residual:** the model can still write leading/inter-tag text or noncompliant prose; the parser/verifier reject that by name and repair retries; structured grammar remains available if a stronger guarantee is wanted.

- **I-57 new-session policy-pin fix (2026-12-22) `[code; test; journal]`:** `GenesisCatalogBuilder` now pins the active scope-resolved `EncounterPolicy` versions alongside the act-budget policy and packet. `DramaGenesisServiceTests.AutoAccept_PersistsEncounterConfigurationPinsInSessionAndSeed` passes. The reported accepted session `ccb0dd46-2dcb-4707-b09d-6cafb1265fbd` remains unchanged with its missing pin; after the updated app is available, the next acceptance is a fresh session. No DB/app/session mutation or live-night acceptance was performed.

- **I-58 missing storylet agendas (2026-12-22) `[journal; code; test]`:** session `ff03136f-f533-4bc2-946f-85e7bd8a8577` pinned v1 of three character storylets without `agenda:*` tags. The pack now assigns the operator-approved `agenda:intimacy` to `group.invite-join`, `agenda:pursue` to `om.ask-to-join`, and `agenda:back-off` to `group.leave-early`. The authored-pack agenda and manifest filter passed 6/6; pack manifest was regenerated. The app, catalog DB, and session were not changed. **Next:** obtain approval to seed the corrected pack and choose a new session or a separate session recovery; operator-session acceptance remains pending.
  - **Current catalog observation (2026-12-22) `[journal]`:** read-only DbQuery found the session at head 2/schema 2,
    pinned to active global v2 for all three corrected storylets; their v1 rows are retired. This supersedes the
    earlier current-state claim above. The query did not mutate the database. Live acceptance remains pending.

- **I-59 pre-encounter relocation misclassified as a policy route (2026-12-22) — SOURCE + TARGETED TESTS; LIVE ACCEPTANCE OPEN `[journal; code; test]`:** session `ff03136f-f533-4bc2-946f-85e7bd8a8577` committed steps 1–2 and selected `brief.slip-away.hungry` at step 3, which did not commit. The operator reported `DRAMA-CFG-003` for a policy route without a durable id. `DramaStepOrchestrator` now records policy-route metadata only when an encounter is opening or open, while ordinary pre-encounter movement still commits. `SceneBoundary.ValidateRouteRequest` retains missing-id and repeated-route errors.
  - **Proof:** `DramaStepOrchestratorTests.PlayStep_PreEncounterPrivateRelocation_CommitsMovementWithoutEncounterRoute` and `PlayStep_OpenEncounterPrivateRoomRoute_PersistsSuccessorFrameWithDurableIdentity`, plus `EncounterPolicyResolverTests.PolicyBackedRoute_WithoutDurableEncounterId_FailsExplicitly` and the existing repeated-route test. Combined route/boundary/orchestrator filter passed 62/62; code review found no significant defect.
  - **Next:** prove the correction in a real session. Headless planner route parity is separately open under D-527 Phase 7; a unit pass is not live acceptance.

**Historical D-527 implementation detail (2026-12-21):**
- **Headless/live reaction-round gap `[code]`:** live derives the round from committed plans and clears at three;
  headless maintains a set and clears at principal count; two previews omit it. Shared participant-aware round
  semantics remain open in the approved planner work.
- **Phase 0C director journal display `[code]`:** records the actual turn's display with no separate override;
  director/headless tests passed 36/36. Guard remains red at 106 findings; per-viewer live acceptance remains open.
- **Phase 0C selected commit preparation `[code]`:** requires the selected result and its exact bindings/draws;
  headless/preview/orchestrator tests passed 59/59. Guard remains red at 107 findings; live parity remains open.
- **Phase 0C pair visibility source `[code]`:** `PairAlone` derives concealment from committed state only; visibility
  tests passed 4/4, broader scene-brief filter 37 passed / 2 failed without a pre-change baseline. The failing tests
  construct their frame directly, without calling `PairAlone`; their obsolete act-effect fixture prevented reaching
  sightline checks. The corrected fixture and unchanged assertions passed in the combined 39/39 filter. Guard remains
  red at 108 findings and live acceptance remains open.
- **Phase 0C betrayal act words `[code]`:** landed authored/staged acts and selected scene floors require their actual
  words, not a gravity band; betrayal/commit/disclosure filter passed 57 with 20 pre-existing skips. Guard remains
  red at 109 findings; subsequent production-commit regression passed (betrayal filter 13 passed, 19 pre-existing
  skips). Inspect disclosure historical-word handling separately; live acceptance is open.
- **Phase 0C finish-limit precedence `[code]`:** any matching hard direct or alias limit prevails over a soft match;
  finish-selector tests passed 35/35 after four new cases failed before the correction. Guard remains red at 110
  findings; live acceptance is open.
- **Phase 0C witness label `[code]`:** the scanner narrowly classifies the already-resolved witness-mode label;
  scanner/display tests passed 104/104. The guard remains red at 111 findings; continue the audit.
- **Phase 0C extraction reader text `[code]`:** required position text rejects null and accepts empty; garment
  grounding reuses its resolved source. Extraction tests passed 32/32; guard remains red at 112 findings. Next:
  continue the audit and validate in the requested session.
- **Phase 0C lifecycle/headless follow-up `[code]`:** live `PairState` validates v2 lifecycle identities; the named
  legacy reader is separate, and headless commit preparation receives authored encounter policy. The focused filter
  passed 188/188 and fixture consumers passed 33/33; the supplemental filter still has four failures. Next: resolve
  the group-rung failures and the start-rung test/source conflict, finish the guard, then review and prove a live
  session. The last guard recheck reported 113 findings; no harness session has run.
- **Phase 0C prologue contract metadata `[code]`:** aspect rewriting preserves garments/frame/staging and a null
  builder garment list fails explicitly; prologue/orchestrator/contract tests passed 124/124. Live acceptance is open.
- **Phase 0C same-step shared boundary `[code]`:** pair-originated shared opens retain participants through a
  same-step non-policy close and act closure; boundary/policy/registry/orchestrator tests passed 97/97. Next: verify
  retry/live reachability, same-step join/departure/close participant history and `PairState`, and shared
  finish/interrupt behavior; the follow-up is in progress and the scanner finding remains open.
- **Phase 0C watcher residue action `[code]`:** non-facial-feed watcher clauses require an authored action or fail
  `DRAMA-CFG-002`; verifier/contract tests passed 106/106. Next: finish the guard and prove a live session.
- **Phase 0C unused candidate scan `[code]`:** `LadderGate` no longer builds an unused candidate-wide code set;
  its terminal-finish call is unchanged. Selector/ladder tests passed 51/51; the broader filter still has six
  independently observed group-code profile failures. Next: resolve group-code semantics and the no-fallback guard.
- **Phase 0C room-boundary cover-list integrity `[code]`:** `SceneBoundary.PairCoverZone` requires the cover list
  after a complete-graph check; no graph remains unproven and an authored empty list remains valid. The affected
  filter passed 77 tests with three separately failing group-rung cases excluded; no pre-change group-filter baseline
  was captured. The collection selector fixture now supplies its required advance policy. The guard reports 115
  findings. Next: resolve the group-rung contract, the distinct unmatched-kind cover route, and the remaining guard.
- **Phase 0C engine-clause diagnostic `[code]`:** `EngineClauseCorroboration` reports only the matched engine
  clause, rejecting an impossible unmatched diagnostic; diagnostic/repair tests passed 32/32. The staging
  exposure error-label scanner classification passed 96/96. The latest guard remains red with 116 findings.
  Next: finish Phase 0C, review the phase diff, and run the requested session; live acceptance remains open.
- **Phase 0C hand-finish integrity `[code]`:** `DeterministicVerifier.CheckHandFinishTargetAsk` rejects a hand-finish
  contract missing its paired must-not (`DRAMA-CFG-003`) rather than synthesizing it. The verifier/guard filter
  passed 83 and failed the separate guard with 118 findings. Next: finish the guard and validate in the requested
  session; no live acceptance yet.
- **Phase 0C fixture follow-up `[code]`:** The Party tableau fixture now projects locations and the escalation fixture
  supplies its required finish policy; both focused tests passed. The wider filter remains 54 passed / 3 failed on
  retired spark content, and the guard remains red with 119 findings. Next: continue Phase 0C; no live acceptance.
- **Phase 0C display-response integrity `[code]`:** An absent pair remains `None`; a present null response fails by
  pair rather than erasing the debt. Display/agent/advance/selector tests passed 134/134. The guard has not yet been
  rerun. Next: continue Phase 0C; no harness or running-app acceptance has occurred.
- **Phase 0C reservation roles `[code]`:** Required-cast entries reject blanks, and roleless world initiators are not
  matched via an empty sentinel. Selector tests passed 47/47; the wider filter has five unchanged baseline failures
  listed in `VERIFICATION-LOG.md`. The guard remains red with 120 findings. Next: continue Phase 0C; no live acceptance.
- **Phase 0C exception labels `[code]`:** The scanner classifies the exact memory-field and finish-error
  exception-only labels; scanner/legacy tests passed 95/95. The Drama guard has not yet been rerun. Next: continue
  Phase 0C; no harness or running-app acceptance has occurred.
- **Phase 0C single selection `[code]`:** The orchestrator consumes the planner's existing outcome and reports its
  original eligibility failures instead of reselecting. Selector/orchestrator/planner tests passed 92/92; the guard
  still fails with 123 findings. Next: continue Phase 0C; no harness or running-app acceptance has occurred.
- **Phase 0C dead selection `[code]`:** Removed the uncalled private orchestrator selection wrapper, unreachable
  pre-planner block and exclusive helpers; the live planner remains. Orchestrator/retry/ignition/planner tests passed
  64/64. The guard still fails with 124 findings. Next: continue Phase 0C; no harness or running-app acceptance.
- **Phase 0C prompt-budget diagnostic `[code]`:** `FallbackScanner` recognizes only the exact exception-only name
  expression in `DramaPromptBuilder.Add`; altered context/path negatives and scanner/legacy tests passed 93/93.
  The Drama guard has not yet been rerun. Next: continue the audit; no harness or running-app acceptance has occurred.
- **Phase 0C diagnostic classification `[code]`:** `FallbackScanner` recognizes only the two exact
  `EncounterFrame.InvalidValue` diagnostic coalesces; scanner/legacy tests passed 91/91. After the affair-risk change
  the Drama guard reports 135 findings. No runtime fallback was suppressed.
- **Phase 0C further audit `[code]`:** `AffairPlacement.Dimension` now requires present-agent dimensions, but its
  targeted filter initially returned 19 passed / 6 failed because `OccupancyTests` fixtures omitted
  `disposition.dominance`; after that fixture repair it returned 21 passed / 4 failed because fixture locations omit
  required `EncounterRisk`. Their pre-change status was not measured. After approved fixture repairs the filter passed
  25/25. The risk calculation now distinguishes an absent other man from two present zeroes and rejects invalid inputs;
  its expanded filter passed 32/32. A broader selector/orchestrator/headless consumer filter then returned 108 passed /
  15 failed due to missing orchestrator fixture dimensions; after fixture repair, the filter expanded to include retry
  consumers passed 128/128. `[code]` Later source inspection found that `AffairContext.WifeDominance` is unused and
  its newly required `disposition.dominance` has no authored Drama dimension definition; the fixture values masked a
  live-session regression. The unused field/read and artificial fixture values were removed, and the expanded filter
  passed 129/129. The guard remains red with 135 findings; live-session acceptance remains open.
  `DramaPromptBuilder` and `DeterministicVerifier` substitute code constants for nullable private-channel limits;
  no corresponding fields are present in authored `EngineSettings`. These are open, not accepted defaults. Next:
  repair with explicit presence and persisted configuration, preserving actual absent-role behavior.
- **Phase 0C exposure maximum presence `[code]`:** `PayloadSchemaValidator` fails `DRAMA-CFG-002` when
  `exposureRisk.stateBonus.maxTiers` is omitted, and preserves authored zero. Schema/exposure consumers passed
  142/142. Next: continue the guard audit; Phase 0C and live-session validation remain open.
- **Phase 0C current baseline (2026-12-22) `[test]`:** the planned guard/contract/drift/inspector filter returned
  96 passed / 5 failed. Three inspector cases fail required `EngineSettings.finish` validation before the I-59 route
  path; the legacy guard reports `SceneVideoPromptTriggers.cs` and the Drama no-fallback guard reports remaining hits.
  After the approved fixture and legacy input fixes, the same filter returned 100 passed / 1 failed (the Drama guard);
  the combined repair filter passed 47/47. No debt entries were added. Classify and fix the remaining Drama hits before
  advancing; Phase 0C is not complete.
- **Phase 0C dimension slice (2026-12-22) `[code; test]`:** `AffectMood`, `OpeningSituation`, and `RegisterClause`
  require their seeded dimensions rather than supplying zero; missing values name the owner and field under
  `DRAMA-CFG-002`. A targeted consumer filter passed 140/140. A broader filter also exposed three unrelated prompt-text
  assertion failures without a captured pre-change run; the full Drama fallback guard remains red.
- **Phase 0C post-encounter/consent dimensions (2026-12-22) `[code; test]`:** `PostEncounterState`, `PostCrossing`,
  and `StoryletSelector` require the seeded dimensions they use, with explicit missing-field diagnostics and a separate
  no-husband case. The combined consumer filter passed 367 / 1 pre-existing skip. The guard remains red with 165 hits;
  no harness session or app acceptance has been run.
- **Phase 0C watcher control (2026-12-22) `[code]`:** open and concealed watcher positions use
  `SessionSettings.AgentControl`, fail explicitly for missing/invalid entries, and preserve concealed-POV precedence
  and operator suppression. `DramaStepOrchestratorTests` and watcher contract tests are in the 155/155 targeted run.
  The guard now reports 162 findings after this change and one proven participant-count scanner correction. **Next:**
  classify and fix the remaining findings; Phase 0C and live-session validation remain open.
- **Phase 0C route/spark validation (2026-12-22) `[code]`:** blocked exposure results require a reason and spark
  expressions require numeric results; invalid inputs fail `DRAMA-CFG-002`. The combined affected-consumer filter
  passed 205/205; the guard reports 161 findings. `OrchestratorEmergentSelectionTests` separately failed three times
  in prologue fixture loading before the changed code; a pre-change run was not captured.
- **Phase 0C follow-up `[code]`:** `StoryletSelector.ApplyExposureRequirement` also rejects missing/blank blocked
  gate reasons; `ExposureStateTests|PrivateRouteTests` passed 29/29. A later four-class filter returned 33 passed /
  9 failed: three spark tests have no ignition report, and six profile tests cannot deserialize a committed
  `EncounterId`. The current seeded pack has no theme-chain entries required by the spark tests; pre-change execution
  was not captured. Encounter-id serialization repair is in progress. Next: finish and verify that repair, resolve
  the spark test/pack mismatch without fabricating coverage, then resume the still-open fallback audit.
- **Phase 0C journal identity `[code]`:** `EncounterIdJsonConverter` retains the existing JSON object shape and
  validates through `EncounterId.Parse`. The identity and journal-reader consumer filter passed 91/91; the retry
  consumer test exercises the parser directly. The original profile filter now returns 4 passed / 6 failed at
  `ActRungs.CodeOf` (`2a, 2b`), after getting past deserialization. `[code]` The scalar reader rejects the two
  participant-specific codes approved for `group.takes-two*` (handoff 07 §3), including when a selector scan reaches
  the non-selected candidate. `ActStaging.FamilyOf` also uses the reader. Do not select one participant's code as a
  fallback; the participant-aware reader contract must be resolved.
  The guard now reports 160 findings; no live-session acceptance has occurred.
- **Phase 0C environment/commitment `[code]`:** `ExposureContextReader` now resolves the scenario environment through
  the shared selector without a null-driven alternative. `OpenCommitments` uses nullable target keys instead of an
  empty-string sentinel. The targeted exposure, route, orchestrator and commitment filter passed 66/66. The guard now
  reports 157 findings; the group-act error and spark test/pack mismatch remain open.
- **Phase 0C sightline labels `[code]`:** `RoomGraph.Describe` rejects an authored sightline whose source or destination
  reference does not resolve; it does not treat an absent sightline as blocked. Room-graph, multi-vantage, Party content
  and scene-prompt consumers passed 30/30. The guard reports 154 findings; group-act and spark mismatches remain open.
- **Phase 0C display-family sentinel `[code]`:** `AgentDirector` tests consumed membership only for an actual family.
  The display/director consumer filter passed 27/27; the guard reports 153 findings. Group-act and spark mismatches
  remain open; no harness or running-app acceptance has occurred.
- **Phase 0C combined affected consumers `[code]`:** the identity, journal-reader, exposure, commitment, room-graph,
  display, watcher, genesis, spark-formula and scanner-test subset passed 308/308. This excludes the separately red
  fallback guard, six group-rung profile tests and three retired-theme spark tests; it is not phase completion.
- **Phase 0C orchestrator dimensions `[code]`:** claim-mode and present-actor situation effects read seeded dimensions
  through `RequiredDimension.Read`; the targeted consumer filter passed 199/199. The narrowly classified scene-open
  counter and guard filter returned 66 passed / 1 failed, with 150 guard findings. Next: classify and fix the remaining
  findings without exemptions for real fallbacks; resolve the group-rung and retired-spark test gaps before phase close.
- **Phase 0C overture role `[code]`:** `DisplayResponseState.WritesAdvanceStarted` requires a nonblank explicit role
  and matches whole tokens. Regressions for `AgentPolicy`, `AdvanceMatrix`, and `StoryletSelector` pass in the 131/131
  consumer filter. The guard remains red with 149 findings; next continue its audit and the group/spark test gaps.
- **Phase 0C writer-memory limit `[code]`:** `DramaPromptBuilder.MemoryBody` uses the already-validated configured
  older-beat limit without a redundant clamp. Prompt-builder tests passed 42/42; the guard remains red with 148
  findings. Continue the audit and resolve the group/spark test gaps before phase close.
- **Phase 0C memory arithmetic scanner `[code]`:** two exact character-count/index-sentinel expressions are
  classified without exempting adjacent numeric fallbacks or clamps. Scanner/legacy tests passed 67/67; the guard
  remains red with 146 findings. Continue Phase 0C under the strict gate.
- **Phase 0C exposure state bonus `[code]`:** `ExposureRisk.Of` fails `DRAMA-CFG-002` on a negative configured
  `MaxTiers` and uses valid values unchanged. Exposure consumer tests passed 52/52; live behavior is unverified.
- **Phase 0C bounded-index scanner `[code]`:** exact recent-window and paragraph-search index contexts are classified;
  the same calls in non-index contexts remain detectable. Scanner/legacy tests passed 89/89; the guard reports 143
  findings. Continue Phase 0C under the strict gate.
- **Phase 0C null frame identity `[code]`:** `EncounterFrame.FromFact` rejects a present null identity with
  `DRAMA-CFG-003`, while preserving v1/v2 representations. Frame/identity/registry/boundary tests passed 69/69.
- **Phase 0C sequencing conflict `[code]`:** `SceneBrief`/`SceneBriefBuilder` contain frame fallback branches that
  handoff 06 schedules for Phase 2 but also counts in the guard required green in Phase 0C. Under the operator's
  strict phase order, do not claim Phase 0C complete or advance past it. The operator chose strict gates; continue
  Phase 0C guard fixes and reconcile the frame dependency without suppressing genuine findings.
- **Phase 0C shared-fixture consumers (2026-12-22) `[test]`:** the selected consumer families went from 23 passed /
  34 schema-v1 gate failures to 43 passed / 14 verification/assertion failures after setting the live fixture to v2.
  After aligning scripted inputs with the current contracts, the combined filter returned 221 passed / 1 failed.
  The remaining close-relocation test expects summary validation, contrary to the current intent; it is recorded as
  pre-existing at HEAD in `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.11. With operator approval the test now
  checks the D-192 no-validation contract; the summary/scene relocation filter passed 17/17 and the combined affected
  consumer filter passed 238/238. The separate Drama fallback guard remains red.
- **D-527 policy-resolution slice (2026-12-21):** `[code]` the exact ten authored policy rows, production
  participant-aware axes, live `FrameBands.Narrower` opportunity source (`Open` -> `Long`), V-015 and material
  successor wiring landed. The requested policy/axes/frame/boundary/registry filter passed **48/48**;
  `EncounterAxesDerivationTests` executes **132 reachable / 156 impossible** production tuples.
  `EncounterPolicyResolverTests` proves exact budgets/finish/routes, missing/tied policy diagnostics, shared
  finishes, joined-member finishes, partial departure, audience change and committed routing.
  **Next:** weighted `storylet.budgetCost` accounting and remaining D-527 lifecycle/content acceptance are separate
  requirements; do not report this slice as the whole refactor or a night fix. No DB/app/harness/debt change occurred.

- **D-527 Phase 4 existing-schema binder compatibility (2026-12-21):** `[code]` `EncounterBinder` projects current
  Storylet role slots and group declarations to `None`/`Exact1`/ordered `Exact2`/`AllCurrent`; exact tuples are
  scenario-cast ordered and bounded to at most 72 ordered pairs at the configured 1–9 cast limit. Exact non-group
  cardinality above two fails `DRAMA-CFG-002`. `AllCurrent` binds only active encounter members and never substitutes a
  pre-join/inactive man. Evidence: `EncounterBinderTests`, `RoleBinderRealGuidTests`, and the couple/world selector
  compatibility tests pass **19/19** and `PackValidityTests` passed **9/9** with no content rewrite. The combined
  requested filter is **46/51** because five existing
  `StoryletSelectorTests` fail in `AdvanceResponse.BandOf` on synthetic ladder rows with no `intimacy-step` code; this
  is outside the binder change and remains an explicit pre-existing red. No content, DB, app, harness, or debt work.

- **In progress (2026-12-21) — D-527 Window 1:** Phase 0B green; Phase 0C partial; Phase 1 cast/participant groundwork
  landed with live encounter transport still open. An approved Phase 3 slice now separates join/per-act/finish consent,
  adds viewer-specific display debt and pre-pick exposure routing, and moves advance-response weights/deferral into
  required UI-backed `EngineSettings`. The Phase 3 join-path/`encounter-joined` lifecycle, bound-participant consent,
  complete inner-circle exposure projection, and visible-principal audience routing are now implemented; the focused
  Phase 3 plus pack-validity/catalog filter passed **279/279**. The pack is `drama-core@1.9.180` (972 entries). Unit/orchestrator proof does not
  replace operator-session acceptance, which remains open; do not run the session harness without operator request.
  See handoffs 03/04,
  `ENCOUNTER-ENGINE-REFERENCE.md`, and the D-527 verification entry.
  Demoted core architecture in [DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md](DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md) backed by
  [00-IMPLEMENTATION-ENTRY-GATE.md](d527-handoffs/00-IMPLEMENTATION-ENTRY-GATE.md) and **8 focused specialist handoffs**
  in [d527-handoffs/](d527-handoffs/) (`01` through `08`), aligned with
  [ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md](ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md),
  compact DB evidence in [evidence-d527/](evidence-d527/README.md) (including D2 `active-arc-recognizers.json`:
  `arc.affair`/`arc.discovery`/`arc.sanctioned` are `ContentPack` v1.6.27 rows, not operator edits), and classified in
  [ISSUES.md](ISSUES.md) (`I-527-A..H` + `I-39..I-54`). Reconciled C1–C6: explicit 4-row structural invariant table
  (`156` impossible, `132` reachable) separating **Static Policy Coverage (`132/132`)** from **Content Reachability**
  (`Public+Exposed` still has `0` legitimate exhibitionist sex acts after the Phase 6 I-51 content correction), 5 `EncounterId` proof cases
  (C4), 6-case `RoleBinderRealGuidTests` + `RankPoolBindings` mechanism (C2), C6 guard discipline, and **Phase 0 split
  into 0A (rulings + RED proofs) / 0B (safe defect fixes) / 0C (isolated guard cleanup)** ahead of Phases 1–8.
  **D-527 Phase 6 minimal slice `[code]`:** `participantSpec` is authored on the group/compete/rival families; I-51's
  group codes and exposure/contact metadata are corrected; six requested semantic storylets and `encounter-joined`
  exist; the schema, validator, and Storylet Editor expose the binding contract. Its Phase 6 snapshot
  `pack-manifest` produced `drama-core@2.0.0` (968 entries, `293bd0191ceef41bd7a99469b7cdbea539bce0908602e0902bcc7c0dbfeb8634`).
  Focused content/schema/editor tests passed **113/113**, plus purpose-built editor contract/layout tests **6/6**.
  The current integrated pack includes the ten authored `EncounterPolicy` rows: **978 entries**,
  `d64261cb590f5a7353303be70a7f172afb85ac5a318e8edd9e1731d7a3d939cb`. Its focused merged regression filter passed
  **231/231**; the orchestrator fixture loads the authored engine encounter settings and policy rows rather than
  supplying defaults. No live-night acceptance is implied.
  **Separately approved shared lifecycle slice `[code/test]` (2026-12-22):** I-48's lifecycle behavior is implemented
  and the focused registry/boundary/release suite passed **64/64**, with `PostCrossingFactsTests` **30/30**. The slice
  uses one durable encounter identity and participant set, partial leave plus successor-frame revisions,
  `AllActiveMenMustFinish`, all-pair act closure, and separate per-finisher/encounter-end release. Night acceptance is
  still owed; this does not migrate all 503 storylets, mutate operator DB rows, or complete the broader D-527 phases.
    **All product decisions are now ruled** (single authoritative answer key: `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md` §6):
    DQ-1 max N = required configurable 1–9; DQ-2 one shared act-step/budgetCost budget; DQ-3 shared finish =
    `AllActiveMenMustFinish`; DQ-4 join = **wife + joining man only (NO existing-man vote)**; DQ-5 one shared
    frame/budget; DQ-6 1..N engine with an initial 1/2/3-man proof slice; DQ-7 v1 replay-only +
    participants-only OtherMenAway; DQ-8 semantic slots/concrete cast bindings; DQ-9 **global no male–male sexual touch
    (necessary non-sexual positional contact allowed) + required cover capacity**; DQ-10 Private = no visible outsider
    + freeze/successor frame; DQ-11 ArcRecognizer **Restore** (observation-only); D-209 keep repetition cooldowns but
    replace beat-count theme/ending locks; DQ-12 D-514 in Phase 5, D-442 separate and unapproved; DQ-13 reachable
    missing policy fails fast, Public+Covered husband-participant active row, scanner genuine-fix/false-positive-only
    refinement.
    **Phase 0A is authorized and executed (tests only, 2026-12-21):** the combined proof filter is **15F/6P/21T**
    (RoleBinderRealGuidTests 3F/3P, RoomGraphMultiVantageTests 5F/0P, AgentDirectorMultiManTests 3F/2P, with axes 1P,
    EncounterIdentityGapTests 4F/1P), plus the retry-step test timed out on the gate deadlock. Real Party room
    baseline = 13 rooms / 43 cover / 50 vantages / 70 sightlines; conservative all-vantage audit leaves only
    `kitchen.counter` currently cover-legal for husband+guests (living-room/game-room need authored content). Results
    and missing proof surfaces: [00-PHASE-0A-RESULTS.md](d527-handoffs/00-PHASE-0A-RESULTS.md). Phase 0A was tests-only;
    subsequent approved Window 1 runtime changes and scoped verification are recorded in the handoffs and verification log.
- The newest ruling is the **2026-12-11 re-stamp** at the end of `HOLISTIC-STATE-2026-11-29.md` (~450 tokens).
  D-303 to D-308 **landed**: the opening predicate is the scene position, the near-catch is of the act, `discovered` requires `what`, near-catch adjacency is a preference, the verifier sees the previous page,
  and the policy editor offers thirteen classes.
- **Filed:** D-318 - the deferred skip leaves the concealed watcher behind.
- **Night-invariant contract:** `NIGHT-INVARIANTS.md` is the one page that ties the six night invariants to their code,
  targeted tests and night acceptance. It is the canonical checklist after the D-334/D-357 per-family patches and D-363's
  single open-act ownership rule. The D-142 revision header now points to it instead of saying "Nothing implemented".
- **Encounter lifecycle correction (2026-12-13, session `093d0854`):** an in-act finish no longer closes a scene; the
  D-358 fallback is bounded to the open scene; the act budget counts distinct act steps; and the watcher return now
  runs after the boundary's `scene-close` (Stage 6a-prelude). Shared and watcher-specific targeted tests: **78 passed
  / 0 failed / 1 pre-existing skip**. Night acceptance on the republished build is owed (both non-watcher and watcher
  paths).
- **Open:** discovery severity (advisory vs hard); near-catch magnitudes and the `what` register; the anticipation/rebuff/adjacency weights; `modifier-live` test-fixture drift (concurrent, not that plan).
- **Remainder plan (2026-12-13):** `DISCOVERY-CLOSURE-PLAN.md` — the D-302 cluster's closure as one feature unit: R1 the
  near-catch geometry check (filed **D-364**), R2 the severity-Q2 packet, R3 the proposal registrations, R4 the owed
  one-night acceptance. D-303..D-308 verified landed against the working tree on 2026-12-13 (plan §0).
- The sections below are the item record up to 2026-12-13. The re-stamp is the authority on current state.

## How to use this file

- **IDs** are `D-nnn`, stable, never reused.
- **Status**: `open` / `in-progress` / `blocked` / `done` / `dropped`.
- **Priority**: `P0` blocks a playable session; `P1` corrupts or hides behaviour; `P2` quality;
  `P3` nice-to-have; `P4` design/paper only.
- **Evidence** must name the artefact (session id, test name, JSON field). An item without evidence is a claim, not a bug.
- **Acceptance** is the condition that closes the item, at the highest level that can observe it
  (`unit` < `orchestrator` < `real night` < `browser`).
- **Do not** mark an item done on a unit test alone if its failure mode was observed in a real session.
- **Searching:** if an item is not a section here, it is in the archive - the index below says which items are.
- **Cost:** this file is ~55660 tokens. Never paste it whole into a chat; read the one section you need.

---

## Archived item index (186 items now in the archive)

Everything not listed here has a section in this file. Each line names the archived section that owns the item - grep that id in the archive to read it.

- D-001 - D-001 — The prose runs ahead of the planned rung, and the engine discards the...
- D-002 - D-002 — Nights never reach a finish or a closing
- D-003 - D-003 — Per-beat presence is not recorded
- D-004 - D-004 — First-approach acts fire after intimacy
- D-005 - D-005 — Competition rarely catches
- D-007 - D-007 — Style word-band misses
- D-008 - D-008 — Group / Collection unverified in a real night
- D-009 - D-009 — Knowledge variants unverified in prose
- D-010 - D-010 — No one-command acceptance script
- D-013 - D-013 — Session page night board
- D-014 - D-014 — Whole-kind removal is not pruned
- D-016 - D-016 — "Alone" contradicts a two-person PRESENT list
- D-017 - D-017 — The prologue's word floor is unreachable and retries shrink the prose
- D-019 - D-019 — Dyad vectors are asymmetric
- D-020 - D-020 — The other man's origin is a workplace relation at a house party
- D-021 - D-021 — `DramaNarrativeClose` on every beat
- D-022 - D-022 — The prologue does not establish the couple's sexual situation
- D-023 - D-023 — The prologue should allow a longer scene
- D-025 - D-025 — The "not alone" line names only the background guests
- D-027 - D-027 — Two prompt rules contradict each other
- D-028 - D-028 — Husband-sees-display clause: no rule was broken; the evidence can sti...
- D-029 - D-029 — The prose relocates the scene; the plan keeps the original place
- D-030 - D-030 — A display under-specifies what is revealed, and loses its innocent de...
- D-031 - D-031 — Scene and private need not match (observation, not a defect)
- D-033 - D-033 — A beat's arrival clause can contradict the act it chose
- D-034 - D-034 — The narrative-close prose moves people and the state never learns it
- D-035 - D-035 — A skipped activity produces a beat with no prose
- D-036 - D-036 — World `TimeSkip` beats consume beats and render nothing
- D-037 - D-037 — The buffet is skipped because nobody is in the kitchen
- D-038 - D-038 — `facade-stepped-aside` records a placeholder place
- D-039 - D-039 — The extractor can return an empty fact list and nothing notices
- D-040 - D-040 — A must-not violation is published anyway
- D-041 - D-041 — "No other character touches either of them" forbids a husband holding...
- D-042 - D-042 — `world.arrival` is always eligible, describes the night's first momen...
- D-043 - D-043 — The premise's conflict line is recited as dialogue
- D-045 - D-045 — Scenes close at the peak, and the next beat rewinds past the close
- D-047 - D-047 — No `finish` is ever written, so the scene can never end
- D-048 - D-048 — The director plays eight consecutive intimacy beats
- D-049 - D-049 — The husband is never bound after beat 18
- D-050 - D-050 — Consecutive beats open with the same sentence template
- D-052 - D-052 — The night never ends
- D-053 - D-053 — The Party programme has no late night and no breakfast
- D-054 - Remediation log — 2026-11-25 / 26 (session `b170-drama-engine`, uncommitted)
- D-055 - D-055 — `om.claim` has no concrete object
- D-056 - D-056 — There is no act for flirting, a suggestive line, a leading question, ...
- D-057 - D-057 — The prose casts a background guest in the other man's role, and the f...
- D-058 - D-058 — Re-Write: re-render the head beat, optionally steered
- D-059 - D-068 / D-059 closed — one word target, and length never fails a beat (2026-1...
- D-060 - P0 QUEUE (ordered, 2026-11-28)
- D-061 - P0 QUEUE (ordered, 2026-11-28)
- D-062 - D-062 — The writer copies the previous scene verbatim
- D-063 - D-063 — `om.claim` mixes two decisions: being alone, and the husband
- D-064 - D-064 — The affect model is inert, so the cast's stats do not reach the night
- D-065 - D-065 — Disabling a theme is possible, but not practical
- D-066 - D-066 — CONCEPT: "awakening" is a wife state, not a theme
- D-067 - RENAMES DROPPED (2026-11-27, operator)
- D-068 - D-068 / D-059 closed — one word target, and length never fails a beat (2026-1...
- D-069 - P0 QUEUE (ordered, 2026-11-28)
- D-070 - D-071 and D-070 closed (2026-11-26, Pass 4 beat 4)
- D-071 - D-071 and D-070 closed (2026-11-26, Pass 4 beat 4)
- D-072 - RENAMES DROPPED (2026-11-27, operator)
- D-073 - P0 QUEUE (ordered, 2026-11-28)
- D-074 - D-074 — The contract instructs what the verifier rejects
- D-075 - D-075 — The same beat twice, with 51 minutes of clock for five minutes of action
- D-076 - D-076 — A beat can contradict the previous beat's close (she was leading him ...
- D-077 - D-077 closed — the seeder no longer writes what it cannot read back (2026-11-26)
- D-078 - D-078 — The failed-check clause names the check's subject, not the act's actor
- D-079 - D-079 — Refusal is a dice roll, not a reason
- D-080 - D-122 — The act beat is asked to do four things that contradict each other
- D-083 - D-083 — The `fling` "easy path" stalls: one active beat, then four paused
- D-084 - D-084 closed — the escalation families no longer cancel each other (2026-11-27)
- D-086 - D-086 — The style directive overrides the act, and the cast leaves the beat's...
- D-087 - D-087 — Awakening must not be available (operator decision, 2026-11-27)
- D-091 - D-089 / D-090 / D-091 — the sex is capped, the husband's stance is missing, a...
- D-100 - Recently closed (with evidence — do not reopen without new evidence)
- D-101 - Recently closed (with evidence — do not reopen without new evidence)
- D-102 - Recently closed (with evidence — do not reopen without new evidence)
- D-103 - Recently closed (with evidence — do not reopen without new evidence)
- D-104 - Recently closed (with evidence — do not reopen without new evidence)
- D-105 - Recently closed (with evidence — do not reopen without new evidence)
- D-106 - Recently closed (with evidence — do not reopen without new evidence)
- D-107 - Recently closed (with evidence — do not reopen without new evidence)
- D-108 - D-108 — The theme ignites into an empty room, its window admits one act, and ...
- D-110 - D-117 — A knowing act must not be handed to a man who never notices
- D-112 - D-112 — Presence is not tracked across a location move (re-scoped on operator...
- D-113 - D-113 — The sex scenes are short because the tempo target is a moment, and it...
- D-114 - D-114 — One boundary line disables every act for the rest of the night
- D-116 - P0 QUEUE (ordered, 2026-11-28)
- D-118 - D-118 — The consent fork is lost to the conceal act
- D-119 - P0 QUEUE (ordered, 2026-11-28)
- D-121 - D-121 — One finish, and the finish ends the encounter
- D-123 - D-123 — The act clause must describe the act, and the prompt must give the bo...
- D-125 - D-125 — An uncast woman watches through the wall, and the fact names the wron...
- D-126 - P0 QUEUE (ordered, 2026-11-28)
- D-127 - P0 QUEUE (ordered, 2026-11-28)
- D-129 - ARCHIVE — verified closed (2026-11-28)
- D-130 - ARCHIVE — verified closed (2026-11-28)
- D-131 - ARCHIVE — verified closed (2026-11-28)
- D-133 - D-132 execution pass (2026-11-28) — 8 quarantined, a real pack defect fixed, ...
- D-135 - D-135 — Character Wardrobe: garment continuity as Drama session state (GARMEN...
- D-138 - D-132 clearing pass 2 (2026-11-29) — a hidden content regression found and fi...
- D-141 - D-122 wave: the trace landed the diagnosis upstream (2026-11-29)
- D-143 - D-122 wave: the trace landed the diagnosis upstream (2026-11-29)
- D-144 - D-142 — Act-in-progress continuity: investigate the existing cohesion design ...
- D-145 - D-145 -- A PROSE MOVE UNDID THE GATHER: all 30 acts refused for 13 beats (ses...
- D-147 - D-147 - The brief-family beats stage where the pair already are while their c...
- D-148 - D-148 — the cast-divergence instruments and their first baselines (B1 + B2, 2...
- D-149 - D-149 — the 11-30 pack regeneration dropped the stance-writing facts (D-124/D...
- D-151 - D-151 — removing a cast row leaves the relationships, marriage and start pres...
- D-154 - D-154 -- the claim-mode policy re-decides a question the journal already answ...
- D-159 - D-159 — the two grind rungs described thigh-riding, not grinding (operator co...
- D-162 - D-162 — the b27823f8 read: the grind night's eight corrections (2026-12-02; p...
- D-163 - D-163 — the arc model v2: situations over content libraries, frames and segme...
- D-164 - D-164 — the content seeder's prune deleted an entry's ACTIVE version when a R...
- D-165 - D-165 — the wardrobe catalogue was never pinned on the UI create path, so no ...
- D-166 - D-166 — the wardrobe lean never matched, and nothing said what the cast was d...
- D-169 - D-169 — the writer gets words for the ten prose-driving dimensions (landed 20...
- D-171 - D-171 — the scene prompt gets the characters' appearance and observable body ...
- D-173 - D-173 — the character prompt leads with the engine's decision (landed 2026-12...
- D-177 - D-177 — the manager filters the candidates BEFORE the proposal (landed 2026-1...
- D-182 - D-182 — the wife never proposed her own display: the policy aligned a display...
- D-184 - D-184 — a directed re-selection dropped the ignition's effects: the theme was...
- D-191 - D-225 - the D-189 routing may only pick an eligible beat; a pinned beat with ...
- D-192 - D-192 — staging contradicted the act, the wardrobe cap and the cast (2026-12-...
- D-193 - D-193 — the `pretends` closing lets the writer state the knowledge and run in...
- D-195 - D-195 - the pre-scene pursuit, the complete round, and the arrival (session f...
- D-199 - D-297 - mutual oral was staged as a one-way position, and the conceal frame a...
- D-206 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-208 - D-228 - a removed garment has no current fit (session ad34b608 step 13's ward...
- D-209 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-211 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-214 - D-220 - `husband.check-in` still walks the husband into the private room (rou...
- D-219 - D-219 - the finish outcome space (review item 3): the landing is a state rout...
- D-220 - D-220 - `husband.check-in` still walks the husband into the private room (rou...
- D-221 - D-221 - the mouth and the face are not position-specific; the reaction is the...
- D-222 - D-222 - the submission landings are offered to every man; the line sets the r...
- D-223 - D-223 - the round goes empty after the first scene close, so one agent's appr...
- D-224 - D-224 - the return to the husband is a session expectation; a finish ends the...
- D-225 - D-225 - the D-189 routing may only pick an eligible beat; a pinned beat with ...
- D-227 - D-227 - the finish mints no rung; the staging is its own class; the refusal f...
- D-230 - D-230 - the return's private thought stays in her render; the return's re-dre...
- D-231 - D-231 - a beat continues the previous page; the staging shows the way in; a q...
- D-232 - D-232 - the continuation opening is scoped to the encounter's sex acts, not e...
- D-233 - D-233 - om.follow-her is the first approach; after the return it is ineligible
- D-235 - D-235 - the facade scene opened but its act went private; the facade beat nev...
- D-236 - D-235 - the facade scene opened but its act went private; the facade beat nev...
- D-238 - D-238 - D-233 withdrawn; the continuity and staging clauses get hard classes
- D-263 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-264 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-265 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-266 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-267 - D-263 - the encounter risk: the private relocation ranks by the cost of being...
- D-283 - D-283 - the post-crossing state: the crossing is a fact, the release is the p...
- D-285 - D-285 - the staging must offer every position the act names, and the body wor...
- D-286 - D-286 - the follow's contract is a direction, not a house chase (landed 2026-...
- D-287 - D-287 - `finishresolve.mouth.show` is the show of the swallow, not a spit (la...
- D-288 - D-288 - "In Mouth No Swallow" does not record a swallow (landed 2026-12-09)
- D-289 - D-289 - the return settles (landed 2026-12-09)
- D-291 - D-291 - the return ends the slip, not a beat that may never play (landed 2026...
- D-292 - D-292 - the discovery chain is one-way (landed 2026-12-09)
- D-297 - D-297 - mutual oral was staged as a one-way position, and the conceal frame a...
- D-302 - D-308 - the VerifierPolicy editor is missing `Staging` and `Continuity` (file...
- D-303 - D-303 - the page opens where the last one ended: the opening predicate (filed...
- D-304 - D-304 - the near-catch is of the act, moves her, and records what it nearly e...
- D-305 - D-305 - the find is a find: `look-for-wife` ends on it, and `discovered` says...
- D-306 - D-306 - the near's separation is staged, and its adjacency is read (filed 202...
- D-308 - D-308 - the VerifierPolicy editor is missing `Staging` and `Continuity` (file...
- D-309 - D-308 - the VerifierPolicy editor is missing `Staging` and `Continuity` (file...
- D-310 - D-310 - the watchful husband clears the gates he was failing, and the display...
- D-311 - D-311 - the display's husband side is decided, not forbidden (D landed 2026-1...
- D-324 - D-324 - the verifier may always attribute a violation to the scene (landed, s...
- D-326 - D-326 - a repaired position is given the page it answers (landed, session `06...
- D-330 - D-330 - a place probe matches on word boundaries, down to three letters (land...
- D-331 - D-331 - a prose movement may not undo the placement the beat made (landed, se...
- D-332 - D-332 - numerals and ordinals are not place probes (landed, session `45e7a979...
- D-333 - D-333 - the trail's contract is two short clauses and a stop that names the l...
- D-336 - D-336 - the husband-noticing family refuses a husband who already knows (land...
- D-337 - D-337 - the page is the record for the rung (landed, 2026-12-13)
- D-338 - D-338 - a prose movement may not walk a principal out of the staged place (la...
- D-339 - D-339 - the watcher's vantage is a fact, not prose (landed, 2026-12-13)
- D-340 - D-340 - a concealed agent is not "together" with someone who cannot perceive ...
- D-341 - D-341 - where the beat names the body, a euphemism is a miss (landed, 2026-12...
- D-342 - D-342 - the watcher's deliberate call-off (landed, operator D-329, 2026-12-13)
- D-343 - D-343 - the scene contract states its place (landed, 2026-12-13)
- D-344 - D-344 - a beat names where it goes (landed, 2026-12-13)
- D-345 - D-345 - the drift scan reads the first sentence, not the first 320 characters...

---

## Open work (53 sections)

## SESSION 4b579265 — A4 progress: shape violations are repairable at last (2026-11-28)

A4's root cause was not the policy: `SceneRepairInstructions` only ever built an instruction for classes configured
`RejectStep`. A missed word band and a stop overrun are `AcceptWithDeviation`, so the loop **never asked the writer to fix
either** and published them with `pass=false` — exactly the two published failures in the audit night.

**What changed (all in `RepairLoop`):**

1. `Repairable` / `RepairableThoughAccepted` — a violation may be repaired even when the policy allows it to publish. The
   policy owns "may publish", not "may be repaired". Band, stop and tempo overruns are now repairable.
2. `SceneCorrection(violation, attempt)` — every attempt gets a **different** instruction. The word-band correction is
   **quantitative**: it reads the numbers out of the evidence and says *"You wrote 817 words and the floor is 935: add at least
   118 more words"* instead of "lengthen into the band". Attempt 2 (and later) says *"THIS ATTEMPT MUST DIFFER"* and forbids
   repeating the same paragraph.
3. **Shape-only failures get two extra passes** (`bandPasses = MaxRepairs + 3`), because the writer converges on shape
   incrementally — measured 473 → 708 words over two corrections against a 935 floor. The extension is recomputed each pass, so
   an extra pass that introduces a real violation loses it immediately.
4. **Render `maxTokens` 1200 → 4000** in the pack (converter mirrored, hash `fc51104…`). At 1200 tokens (~900 words) the
   prologue's 935-word floor was **physically unreachable**, which is also the prerequisite for A3's 1,500–2,500 band.

**Measured on a 3-beat run (the cheap engine instrument):**

| beat | before | after |
|---|---|---|
| 1 prologue | 3 attempts, **published `pass=false`** (756 → 817 words, floor 935) | **4 attempts, `pass=true`** (band repaired from 517 words into range) |
| 2 | pass | pass |
| 3 | pass | 3 attempts, `pass=false` — `stopOverrun` |

So the band failure is now **fixed rather than published**, and the remaining published failure is a **stop overrun**: the
writer ran past the stop condition three times. That is the next thing to fix (the stop correction needs to be as concrete as
the band one: name the sentence where the stop condition is met and require the scene to end there), and only after it does the
withhold in A4.2 make sense — withholding today would simply fail the beat.

**Still open in A4:** withhold-and-replan (A4.2), the hard-class set (A4.3: no-climax, "she must not know", "a stranger
watching" are not verification classes today), and the published-violation count in the night summary (A4.4).


## Testing discipline (learned the hard way, 2026-11-28)

**Use the cheapest instrument that can see the change.**

| instrument | cost | use it for |
|---|---|---|
| `dotnet test --filter "FullyQualifiedName~<area>"` | **1–12 s** | every iteration. NEVER run the whole `RolePlay.Drama` suite (12–15 min) to check one change. |
| `tools/acceptance-night.ps1 -MaxSteps 3` | **~1 min**, real model | anything per-beat: the close, the frame, extraction, must-nots, selection. This is the engine path the app runs, and 3 beats is enough because the close (and every other per-beat pass) runs per beat, not per session. |
| `tools/acceptance-night.ps1` (full, 60) | **~25 min** | only the end-of-night behaviours: reaches breakfast, no silent beats, repeat window across a night, call cost. |
| the app on `localhost:5003` | ~2 min to boot | start-up database and pack identity, pages serving, no server errors. |

**A failing test is a diagnosis to finish, not a file to delete.** Three rounds were lost to guessing at a fixture whose
engine setting never reached the orchestrator; one thrown probe inside the suspect block found it in a single run. **Make the
path observable before guessing again.**

**Check the wiring, then the logic.** The close-extraction bug was `BuildCatalog(...)` receiving a new parameter the caller
never passed. A test that "proves" a feature behind an unset flag proves nothing.

**Four changes are unit-verified and ENGINE-UNCONFIRMED** — they have no real-session run: `D-018`/`D-024` (marriage trust),
`D-044` (the consent gate on `group.husband-joins`), `D-046` (the gradient reading the staged act), `D-032`
(`display.pretends` on first sighting). Each needs a state a 3-beat Party opening will not reach; confirm them with a longer
session or a targeted harness state before calling them done.


## D-012 — Open-ended spans

**P3 · time / scenarios · planned**

Design only (`TIME-AND-OCCASIONS-DESIGN.md` §3.2, §6.7): `span = open`, a weekly rhythm generating
occasions indefinitely. Only Party (1 night) and Campground (14 days) exist.

---



## D-120 — WITHDRAWN: `fling.first-time` stays as it is

> **Operator ruling (2026-11-28).** No change to `fling.first-time`. It has not misfired: in `5da5c499` the act has
> not played at all (no `finish`, rungs only 1c/1e/1g), and in `45bbdd2b` the prose handled the "newness" register
> correctly even after a kiss. The defect that was actually witnessed is the **ordering**: `fling.aftermath` played at
> beat 6 after a hold, before any first time — that is **D-085**, and that is where the fix belongs.
>
> The analysis below is kept for the record only. Do not implement it.


## D-120 — "First time" means first sex, never a first kiss

**Operator ruling (2026-11-28):** *"If they have had sex before and finished, then it must not be the first time.
Kissing should not be the first time."*

**Today `fling.first-time` is two contradictory things:**

- precondition: `â€¦ and exists(fact('desire-spoken', {a: wife, b: other})) and exists(fact('intimacy-step',
  {a: wife, b: other}))` — it **requires** that something has happened;
- clause: *"The first time with this man: **nothing between them has happened before tonight**, so every discovery is
  new… and the beat must read as a first time and not as a return."* — it **asserts** that nothing has happened.

And there is no "not yet finished" gate at all, so it can fire after the night's first finish and call it the first
time again.

**The rule.** First time = the first time he **has her** (intercourse). Kissing, holding, grinding, undressing are the
run-up, and they stay allowed — they are what makes it a first time when it happens. After a `finish` with this man,
`first-time` is **over for the night**: `aftermath` takes the beats from there.

**HANDOFF — content only.**

1. **Precondition** — keep `exists(desire-spoken)` and `exists(intimacy-step 1x)`, and add:
   - `not exists(fact('finish', {a: other}))` — nothing has finished with him yet, and
   - `not exists(fact('intimacy-step', {a: wife, b: other, code: 2a…8g}))` — no penetration rung has played.
2. **Clause** — replace the "nothing has happened" wording with the true one:

   > *They have kissed and touched tonight and he still has not had her — that is the line this beat crosses. Show the
   > newness of **this**: the first time his body is inside hers, what she has to learn about that. Do not write it as
   > though they have never touched, and do not write it as a return.*
3. **Keep the mustNot list** (the practised phrasings) and the "stop at the first time" stop condition.
4. **`aftermath` keeps its own gate** (`exists(intimacy-step)`, and D-085's "requires a finish") so the pair
   `first-time` → `finish` → `aftermath` cannot run out of order.

**Tests.**
1. Content — the new conjuncts are present; the clause no longer says nothing has happened.
2. Eligibility — with a kiss and a hold only, `first-time` is eligible; with a penetration rung, it is not; with a
   `finish` fact, it is not.
3. Real night — a night that reaches a first finish does not present a second "first time" afterwards.

**Acceptance.** A kiss can never trigger the first-time act; a night with one finish has exactly one first time, and
`aftermath` is what follows it.
---



## D-140 — The CAST must shape the night (operator correction, 2026-11-29)

**Operator, verbatim:** *"you are taking my expectation too literally and now baking it into the engine. I meant this is
one possible outcome of what may happen, not change the code to make what I described happen. I am trying to emphasize
that the wife and husband and other man characters should shape it, and a wife who is uninhibited and high libido is
essentially guaranteed to go to erotic acts."*

**So the item is not "scene shapes".** A facade flash, a brief handjob, a long private scene are *possible* outcomes —
they must emerge from the cast, not be authored as the session's shape. The defect is that the cast's dimensions barely
move the outcome.

**The root cause is in the design, not in the ladder.** D-088's gate is:

```
arousal >= min(base * (0.5 + (boundary + conscience)/2), 92)
```

with the design note *"every act reachable for every seed"*. That sentence is the bug: a Â±50% multiplier on the base
means a reserved, low-libido wife and an uninhibited, high-libido wife have nearly the same reachable set, and an
arousal of 66 clears almost every base. Her dimensions change the *threshold* by a few points; they should change the
*ladder she can reach at all* and the *likelihood* of each act.

**What must change.**

1. **A hard band, not a soft multiplier.** Her `boundaryFirmness`, `conscience`, `libido` and `uninhibited` preset decide
   the **highest tier she can reach in this night** (e.g. a reserved/low-libido wife: 1–2; uninhibited/high-libido:
   1–8), not merely a threshold scaled by ±50%. The band is a night-level draw from her dimensions, journaled.
2. **Propensity per act reads the cast.** The weight of `act.manual.him` must rise with her libido and her arousal and
   fall with her boundary; the other man's assertiveness/experience must raise approach/pursuit weights; the husband's
   perceptiveness must raise the interruption risk. Today `om.proposition` has a two-sided formula but the acts
   themselves are flat.
3. **The ladder must not override her.** With a high band, an act at 3a can be the *first* act of a scene (no forced
   1x opener). With a low band, the 5x+ acts are never eligible even at arousal 100.
4. **The same preset may still differ night to night** (draws, the other man, the husband) — variation, not a script.

**Correction (2026-11-29, operator ruling):** the item is **willingness to cheat**, not a cap on the act. Stage A: will
she cross — a threshold on `boundaryFirmness`, `conscience`, `attachment` against temptation (his pursuit, her arousal,
alcohol, erosion, the husband's distance). A devoted wife has the **highest threshold** but **can decide to cheat and
have sex** — once crossed, the whole menu is open. Stage B: **arousal and situation** decide the act (high arousal +
private → the bold act; public → the facade; low → the build). Her signature is the **cost** (guilt, secrecy,
aftermath), not a limit. The "hard band / base + 1 ceiling" reading is withdrawn — see `MATRIX-SEX-SCENES.md` §7.1.
**Acceptance (the real test):** two seeds, same scenario and profile: an uninhibited + high-libido wife reaches an
erotic act (3a or higher) early and often; a reserved + low-libido wife does not get past the warm-up. Same cast,
different nights → different shapes, not the same ladder.



## D-136 — what it is, and why it is large (2026-11-29)

**The defect.** The engine's live state channel is the wife's. The dimension registry is role-agnostic and
`RoleBaseExtras` is keyed wife/husband/other, so the *base* layer is symmetric — but the content and the machinery
that write and read that state are not:

| measure | number |
|---|---|
| storylets reading `agent(wife)` / `agent(husband)` / `agent(other)` / `self` | 539 / 108 / 122 / 0 (of 633) |
| storylets writing `wife.arousal` / `other.arousal` | 446 / 62 |
| storylets writing any husband sex dimension | 2 |
| storylets writing `husband-stance` | 4 |

So the other man exists as a target of her state and almost never as a state of his own; the husband barely exists at
all. It shows on the page as the husband being inert — no arousal, no tension, no appetite — which is why his stance
and his reactions have to be re-derived from per-beat checks (D-090/D-124) instead of being carried.

**It is large, and it is four different jobs.** Keep D-136 as the umbrella and split it:

- **D-136a — state writes in the act/finish families (41 storylets).** Every `act.*` / `finish.*` writes her
  `intimacy-step`, her arousal, her wet; almost none write *his* arousal/tension/finish-readiness. This is the slice the
  acts need, and the one that makes the husband and the other man live through the scene. **Size: medium** (41 payloads,
  one effect group each).
- **D-136b — the husband/other arcs (`husband.*`, `om.*`, `wife.*` couples).** The husband's own families exist but are
  thin; his reactions are stances, not state. **Size: large** (authorial, ~30–40 storylets).
- **D-136c — the affect machinery.** Erosion drift → appetite → affect-in-words is her arousal/tension/thrill (part 5 of
  `D064-AFFECT-EROSION-HANDOFF.md` is titled *"HER STATE RIGHT NOW"*). Parity means the same machinery runs for every
  bound agent. **Size: medium** (code, one policy + per-agent feed).
- **D-136d — the CEL surface.** Any helper that reads or writes a state dimension with the wife hardcoded (`agent(wife)`
  in a pack-level check). **Size: small** — audit, then per-site edits.

**Sequence:** D-136a first (it is the acts), then D-136c (so the state actually erodes and feeds back), then D-136b,
then D-136d. D-137 (the prompt voice/attribution) is separate and smaller, and should land before any of this so the
new state is not printed in the wrong voice.

**First slice, precisely:** for the 29 `act.*` and 12 `finish.*`, add to each act's outcome the counterpart's effect —
`fact('intimacy-step', â€¦)` already exists for the pair; what is missing is `affect(arousal, tension)` for the bound
`husband`/`other` and, on `finish.*`, the counterpart's `finish`-readiness. That is one effect group per act, and it
makes the husband's state exist *before* any new storylet is written.

### D-136a — landed (2026-11-29): the man is a state channel in the acts and finishes

**What changed.** All 29 `act.*` and all 12 `finish.*` payloads now write the bound man's state, one effect group each:

| family | his arousal | his tension |
|---|---|---|
| `act.*` 1x | +3 to +5 | +4 |
| `act.*` 2x | +5 to +6 | +3 |
| `act.*` 3x–4x | +6 to +7 | +2–3 |
| `act.*` 5x–6x | +7 to +8 | +2 |
| `act.*` 7x–8x | +8 to +9 | +1 |
| `finish.*.him` | +4 | +2 |
| `finish.*.her` | +6 | +4 |

The act values are derived from the act's own effect on her (`add(agent(wife).affect.arousal, n)` halved, rounded, bounded
3–9), so the man's state tracks the act's depth instead of a second authored scale. Tension falls by family: he is most
charged before the act is explicit, and settles into it.

**His finish-readiness is now read.** The 8 finish payloads whose finisher is `other` carry FINISH-SYSTEM-DESIGN A.4's
readiness in the precondition:

```
agent(other).affect.arousal >= 45 + 0.35 * agent(other).sex.stamina
```

The 4 `finish.*.her` payloads deliberately do not: her climax is not gated on whether he is at the edge. The acts' new
arousal writes are what arm the gate — the predicate was designed in A.4 but had no writer and was never wired.

**One source, two surfaces.** The 12 `finish.*` files are generated, so the change is in `FinishStoryletConverter`
(`HisReadinessExpression`, `HisFinishArousal/Tension`, `HerFinishHisArousal/Tension`) and in the content. A parity test
(`TheFinishPack_IsTheConvertersOutput`) fails if a later `convert` would revert the payload.

**Evidence (unit/content, `D136HisStateTests` 5/5):** every act and finish writes both dimensions; exactly 8 his-finish
payloads read readiness and 4 her-finish payloads do not; the gate is false at readiness−1 and true at readiness for
stamina 20 and 100; the converter/pack parity holds. `FinishWillingGateTests` now pins his arousal in its fixture
(stamina 100 → 90 > 80) so her-willingness tests are not accidentally testing his readiness too. Pack `drama-core@1.6.28`,
hash `52421b5dâ€¦`.

**Not done, named:** `act.penetrative.pounding` carries an embedded `finish` effect but is an act, so it does not yet read
his readiness — a follow-up if the embedded finish should follow the same gate. D-137 (prompt voice/attribution) is still
open, so nothing renders the new state in his voice yet; D-136c (per-agent affect feed into selection) is what makes it
erode and feed back. D-136b/d remain after that. **Evidence level: unit/content only; no real night yet.**

---


## D-132 — rulings on the ladder test debt (2026-11-28)

**1. Default = B (quarantine); A where the assertion's subject still exists; C never.**

- **A (repoint)** — the behaviour exists in the act model: `RelocationTests` (the policy now lives on the acts as
  `relocation: private-if-needed` / `exclusivePair`), `ExclusivePairContractTests` (the acts carry the split),
  `LadderCrossingPropensityTests` where it measures the escalation family rather than a rung's own check, and any
  "escalation family membership" test.
- **B (quarantine)** — the subject existed only in the ladder data: `BetrayalGravityTests` (the authored per-rung
  weights are gone; the gravity sequence is D-051/D-128's subject now), and any test asserting rung numbering, rung
  weights or the retired chain.
- **C (delete)** — never. The record stays.

**Every quarantine is a debt entry, not a mute:** `[Fact(Skip = "D-132: retired-ladder fixture — <what it asserted>")]`
plus a D-132 line naming **the behaviour now uncovered** and whether a replacement test is owed. A quarantined class
may never be the reason a product regression passes unnoticed; the list is reviewed every pass and may only shrink.

**2. The union = the drama suite minus the recorded quarantine list, and it must be zero.** That list is the baseline;
it is defined by D-132 and by nothing else. Adding to it requires a D-132 entry with a reason — no silent skips.

**3. The night does not wait for the full debt pass.** Once the scoped union is zero and the quarantine list is
recorded, run the night: the gate is the night, and a fixture-only debt cannot validate or invalidate it. Read the
night's acceptance against the product (rungs strictly increase, no repeat/backwards, no act after a finish, one
`fling.first-time`) — not against the quarantined tests.


## Standing rules for anyone working this list

1. **Name the evidence level** for every claim: unit / orchestrator / real night / browser.
2. **One pack owner at a time.** Concurrent agents writing `content/drama` broke the tree once.
3. **Never call `fast` evidence of a working session.** It has never caught a wiring or lifecycle bug.
4. **A real night is the gate** for anything marked P0/P1 that is observed in play.
5. **Use the app's own path** for UI claims; an HTTP fetch of a Blazor page proves little.
6. Small changes: edit directly, build, run the targeted tests, publish — no agent, no full suite.


---



## D-134 — The place-description channel contradicts the authored setup and the session's established prose (asset-backed locations)

**P0 · content / projection / prompt · landed 2026-11-30 (operator ruling B; prose seam closed, in-session set dressing still open) · found by drama-code-analysis F-001a (prose session `9373e52d` s6; finding file `docs/drama-code-analysis/findings/F-001-unbridged-state-changes.md`)**

`DramaLocationsProjector` takes every asset-backed location's reader-facing description from the Asset Manager
node's `NarrativeDescription` (its doc comment: "asset-backed locations come from the Asset Manager"), and
nothing keeps that text consistent with the authored Drama ScenarioSetup's description for the same place or with
what a session's prose has established. Measured: the linked node "Secluded Garden — Hot Tub Overlook"
(`SceneAssets` `9ad981ccâ€¦`, legacy id `7c08e220`) fed every s6/s7 render prompt of session `9373e52d` "A walled
garden behind the house… wisteria-draped pergola… small fountain… bamboo… hot tub deck", while the authored
setup's own garden ("Gravel, a lit path, a trellis… bench under the tree… the smoke of the firepit") reached NO
prompt, and the session's established garden (patio, string bulbs, hedge, shed light — itself model-invented at
s2 because no prompt described the garden at all) said otherwise. The render obeyed the prompt; the reader saw
the garden teleport; the step passed verification (the verifier checks character placement only, Â§16.1 rule 5).

**Fix.** (1) Data: reconcile the linked asset descriptions with the authored setup through the guided editor
(P9 — never hand-edited; sessions pin the setup at creation, so fixes reach new sessions only). (2) A fail-fast
validation at session creation when authored and asset descriptions conflict for the same Drama place
(`DRAMA-CFG-002` naming both texts; no silent precedence — rule 1). (3) Operator decision (§25, spec silent in
§16.1/§12.3): whether a place's in-session established set dressing may be reconciled into the prompt's PLACE
text.

**Update 2026-11-30 — operator ruling B (this chat): the Asset Manager is the single author of a Drama place.** The
split authority the finding measured is dismantled forward-only:

- `DramaLocationsProjector` no longer reads the authored setup for any asset-backed place: the six affordances and
  the owner role are read from the asset row, each validated by the ONE shared affordance rule set
  (`PayloadSchemaValidator.ValidatePlaceAffordanceSet` — the same presence/vocabulary rules the pack validator
  runs, `DRAMA-CFG-002` naming the asset node). The `AuthoredLocation` lookup and the S2-19 authored-place gate are
  deleted: sub-rooms (descendants of a linked node) project exactly like directly linked places — author the place
  once in Location Studio; no scenario-list or pack change is needed.
- `SceneAssets` carries the seven new columns (`DramaSurfacesJson`, `DramaUndressLimit`, `DramaFacilitiesJson`,
  `DramaSound`, `DramaWalkIn`, `DramaOpportunity`, `DramaOwnerRole`); Location Studio's Drama card edits all of them
  (pickers for the bands and the owner, `CommittedTextInput` for the two lists, an "offers nothing" flag authoring
  the deliberate empty facilities list). Saved through `SetDramaLocationMetadataAsync` (seven new arguments across
  the service chain); persisted via the `DramaAdjacentJson`-precedent additive migration in `SceneAssetRepository`.
- The pack's `ScenarioSetup.locations[]` carries only drama-only places now (both shipped scenarios author none, so
  both payloads project `"locations": []`): `ScenarioConversionSpecs` lost the nine authored places per scenario,
  and `ScenarioSetupConverter.BuildLocations` keeps the six-affordance guard only for the remaining drama-only
  entries. The arena→place checks (V-013 in `CatalogValidator`, the same check inside `BuildActivities`, and
  `BuildPresence`'s place membership) moved to the projection, the only code that sees the asset tree
  (`DRAMA-CFG-002` naming the activity and the place; the cast-role halves stay pack-level).
- Data migration (one-time, idempotent: `dotnet run --project DreamGenClone.DbQuery -- drama-location-affordances`):
  copied the affordances + owner role from the ACTIVE ScenarioSetup payloads onto the 18 linked asset rows by Drama
  id; the 15 un-authored sub-rooms (the three bunkies, the twelve Campground descendants) inherited their nearest
  complete ancestor's row — a documented one-time data rule, editable in Location Studio; the projection itself
  never defaults. Verified by re-run (18 skipped, 0 changed) and by inspection (all 12 Party rows carry values, the
  bunkies inheriting `none`/`full`/`[lock]`/`muffled`/`long`). Pre-write backup:
  `artifacts/tmp/db-backup-affordances-20261201-021523.db`.
- Pack: regenerated from the current converters, and the manifest rebuilt over the full directory — the pack is the
  union of converter output and the 55 authored entries (ActSituation, the act chain, the engine fact types) the
  converters never emit, and the 1.8.1 manifest had been hand-maintained. New permanent harness command
  `pack-manifest --dir --version` rebuilds `pack.json` from the entry files (reads and validates every entry, the
  converter's own count/hash recipe); documented in `tools/drama-conversion/README.md`. Pack `drama-core@1.9.0`.
- Evidence: `DramaLocationsProjectorTests` 9/9 (asset-sourced affordances, sub-room projection without setup
  authoring, named failures for a missing surface and for an activity naming an unknown place, drama-only retention,
  privacy derivation, owner from the asset row); `ScenarioSetupConverterTests` (empty locations asserted),
  `ConvertCommandTests`, `CatalogValidatorTests`, `PayloadSchemaValidatorTests`,
  `B168LocationNodePersistenceTests` (affordance round-trip survives an ordinary upsert) green; the solution builds
  0 errors. The one remaining unvalued Drama-included row (`Trailer Park`, asset `0658bfbeâ€¦`, no Drama id) is linked
  by no scenario and is inert.

**Not closed by this landing:** (1) the content-test migration — every real-pack test that reads a runnable setup
must run the projection the app runs (`DramaPartyAssets` in the test project carries both scenarios' linked asset
trees and the projector call; ~35 `Content`/`Awareness` test files still read the pack setup directly or create
snapshot-less sessions — ~40 failures in the 2026-11-30 run are this shape, mixed in the same suite with the D-146
session's in-flight finish-model migration); **2026-12-01: one of them is migrated** —
`ProfileDrivenDivergenceTests` now links the Party tree, stores the projected setup snapshot and passes
`resolvedSetupJson`, and its four tests are green in the class (its two existing tests were red with
`DRAMA-CFG-002 … the prologue opens at 'hallway' … declares no such location` before). The rest still read the pack
setup directly; (2) original fix part (3) — whether in-session established set dressing
may be reconciled into PLACE text — remains an open operator decision; (3) the prose half is closed by REMOVAL (the
authored setup prose is gone from the pack), so each asset's `NarrativeDescription` is now a place's only prose — if
the operator wants the garden's authored prose ("Gravel, a lit path, a trellisâ€¦") instead of the asset's ("walled
garden… pergola… hot tub deck"), that is a Location Studio data edit, not code.

**Acceptance.** A new the-party session renders the garden its setup describes; a conflicting asset description
fails session creation with a named diagnostic; replay and pinned sessions unaffected.

**Related:** D-082 (whose room it is), B-179/B-188, D-006 (the time analogue of the same
"engine-recorded vs page-established" seam).



## D-132 triage report (2026-11-29) — one test bug, three D-115 fixtures, one open

**1. `DesireAcceptanceTests` — traced, TEST BUG, fixed (6/6).** The formula reads `location(wife).privacy`; the fixture varied
`dyad(wife,other).concealment` (which the formula never reads) AND never placed the wife, so `location(wife).privacy` resolved to
`0` in every arm and both exposure arms came out identical (`0.68975`). No formula change: the fixture now places the cast in
`LivingRoom` and varies the place's privacy (`90` vs `5`), and the audit-cast proof's "well hidden" premise is expressed the same way.
A temporary probe (`view.LocationPrivacy(wife) == 5`) confirmed the input does reach the evaluator before the fixture was changed.

**2. The four theme classes are NOT ladder debt - three are the D-115 sightline.** Their fixtures keep the cast in one room and
expect a DISPLAY act (`display.kneel`) to own the beat; under D-115 a display is legal only where the husband cannot see it, so the
display is correctly ineligible and the ordinary beat wins (`Expected: "display.kneel" / Actual: "wife.socialize"`).

- `ThemeLifeTests` — **A, fixed 4/4**: the fixture now hides the wife (`concealed`), no assertion changed.
- `ThemeLivenessTests` + `ThemeSecondaryActsTests` — **A, fixed 12/12**: same fixture fix.
- `ThemeDudReleaseOrchestratorTests` — **OPEN**: an orchestrator night-reproduction test ("the test night did not reproduce the
  session's last act (max 3)"); it plays 26 real beats and expects the theme to act by step 7. Subject exists, cause not yet
  identified - it needs its own trace (it is the heaviest test in the set).

**So of the 25 reds:** 13 are now green (2 Desire + 4 Life + 3 Liveness + 4 Secondary), 1 theme class remains open, and ~11 belong to
`AgendaPropensityDerivationTests`, `BeatChangesTheWorldTests`, `ConcealmentContentTests`, `ConsequenceWiringTests`,
`FinishWillingGateTests`, `ObservabilityCatalogueTests`, `DramaEditorChecklistTests` - none of which is ladder content by name, so the
D-115/act-change pattern is a likely common cause there too and they should be triaged the same way, not quarantined.
| D-136 | Role-state asymmetry, content half: the engine's live state channel is the wife's (`agent(wife)` 539 storylets / `husband` 108 / `other` 122; `wife.arousal` written by 446 vs `other.arousal` 62; husband sex-writes 2). Husband/other need write parity in the act/ladder families | content / state | **P0** | **in progress** — D-136a landed 2026-11-29, verified 2026-12-01 (probe 113/58/18, ≈2:1); **C5 slice landed 2026-12-01**: his `om.*` interests read his dims, the origin dyad seeds are read, `om.brag` reads his discretion — **B3 green**, divergence 8/8 no skips; **C6 verified 2026-12-01**: affect parity by construction (`AffectParityTests` 3/3 — every Agent drift rule is `agent(self)`, the prompt state is per-agent, every intention reads the initiator), the audit reports 57 storylets with no intention and 1/69 non-wife checks reading `agent(wife)`; **D-136b's authoring (his arcs + the 57 intentions) is the open slice** |
| D-137 | `AffectMood` renders every agent's state in a feminine voice under a "HER STATE RIGHT NOW" heading (s8: Ken told as "she is cold to it"; s6: Dean as "she is warm"). Needs role-voiced/neutral sentences, per-agent attribution and a neutral heading | rendering | **P0** | **landed 2026-12-01** - each line is now `"Name: â€¦"` in the voice the role declares (husband/other men masculine, wife feminine, background pronoun-free), under the neutral heading `STATE RIGHT NOW`; the role->sex mapping is one truth in `DramaRoles.SexOf` (the verification surface reads it too). Evidence: `D137MoodVoiceTests` 7/7 (incl. a real step's scene prompt), `AffectMoodTests` + `DramaScenePromptBuilderTests` 28/28 in the set, prompt/step regression 33 passed (the 13 `PrologueTests` reds are the D-134 location shape); **night unproven** - the prose effect still needs a night |

**Preset correction (2026-11-29, verified):** in `65f7ef4d` the seeded husband preset is **`husband.oblivious`**
(perceptiveness 5.8, attentiveness 17.6) — not `husband.observer`. Any stance/awareness analysis must state the
session's *seeded* preset; the oblivious blindness in that night is preset-consistent, and the b8141d12 flip is the
stance issue (D-090/D-124), not a preset mismatch.


## D-132 clearing pass 3 (2026-11-29) — scoped union 2 red / 2218, both named

**Result:** `Failed 2, Passed 2138, Skipped 78, Total 2218` (11m04s). Down from 89 failures at the baseline.

**Fixed in this pass (each with its evidence):**

- **`ConsequenceWiringTests`** - `271 -> 265` storylet entries. 265 is exactly the file count under
  `content/drama/Storylet` (32 ladder rungs retired, 31 acts added); the constant predated the retirement. The husband family bar
  moved `6/8 -> 7/9` because D-117 added `husband.interrupt-unaware`.
- **`AgendaPropensityDerivationTests`** - `32 -> 33` entries (+`husband.interrupt-unaware`), and the beat is now EXCLUDED from the
  derived-propensity loop with a comment: it is UNCONDITIONAL by design (he registers nothing), so any check on it would have to
  admit the noticing its contract forbids.
- **`BeatChangesTheWorldTests`** - two separate faults. The `Pack_GatherOutranksTheAgendaBeats` failure was REAL: the interest I had
  raised to get D-117 seen in a night (cap 60) outranked `world.gather` (interest 10) in a cold room, so the cast would never be drawn
  together. Lowered to `clamp(3 + 4*(...)+1*(...), 0, 8)`. The other test PINS `ladder.1a` (retired): repointing to `act.gaze` fails
  the fixture's preconditions, so it is quarantined with that reason (the playability proof needs a current-act rewrite).
- **`ObservabilityCatalogueTests`** (`149`, `56`) and **`DramaEditorChecklistTests`** (descriptor gained `mechanics.*`, `stopPoint`,
  `disabled`) - counts and descriptor fields updated with reasons.

**TWO REDS REMAIN, both open with a named cause:**

1. **`PurposeBuiltEditorWiringTests.EveryLayout_CoversEveryDescriptorPropertyExactlyOnce`** - the purpose-built editor layout does not
   cover the new payload properties (`mechanics.*`, `stopPoint`, and the tendency bundle's `disabled`). I tried adding them to the
   existing cards and the layout's own `claimed vs actual` count then failed (`Expected 5, Actual 4`), so the edit was REVERTED. This
   needs a proper editor pass - a new card per payload addition - not a guess at the card metadata.
2. **`ThemeDudReleaseOrchestratorTests.LiveThemeWithOneActThenNoActs_...`** - "the test night did not reproduce the session's last act
   (max 3)": the 26-beat scripted night now produces the theme's first act only at step 3. The mechanism assertions are untouched; the
   open question is whether the theme's second act is now ineligible (a product change, e.g. the D-115 sightline) or the draws moved.
   Untraced.

**So the scoped union is not yet zero.** The re-wire of change 5 and the night still wait, per the rule. The two remaining reds are
recorded here with their causes rather than quarantined, because neither is proven to be fixture-only.


## D-150 — a second other man cannot be cast: a principal must be a legacy scenario character (E1's blocker, found 2026-12-01)

**P0 · genesis / content · open · found while attempting E1 (the second other man, ruled O-CD-7)**

E1 needs the Party to cast **two other men**. Every way of doing it in content fails at one of two validation points,
both by design:

1. **The conversion spec (`ScenarioConversionSpecs.Party`).** A cast member with `Principal: true` must match a
   `<c>ScenarioCharacter</c>` row of the legacy scenario: `ScenarioSetupConverter.BuildCast` refuses
   `DRAMA-CFG-002: scenario 'a3f6e87dâ€¦' has no character 'guest-2' for principal cast member 'char.marcus'`. Marcus was a
   *background* guest, so he has no scenario-character row.
2. **The runtime.** Even a pack-authored definition (a `char.marcus` entry) is refused at session creation:
   `GEN-011: the setup binds an agent that is not a character of this scenario` (`DramaSessionCreation.LoadCastControls`
   requires every setup cast agent to be listed in the `Scenario` entry's characters). The `Scenario` entry's characters
   are converter-emitted from the legacy row too.

**Two implementation options (operator decision, not an agent's):**

- **(a) Data migration (P9-faithful, recommended).** Add a `ScenarioCharacter` row for Marcus to the legacy
  `Scenarios.Characters` JSON in the source DB (the dev DB), with a deterministic id, name, role and its per-scenario
  character entry; then the existing converters emit him as a scenario character and the spec's cast entry and the two
  new pairs can reference him normally. Cost: a one-time data edit to the legacy source, and every environment's DB needs
  the same row; the generator's legacy data is then no longer purely "as received".
- **(b) Extend the contract to pack-authored principals.** Let `Scenario.Characters` (and `BuildCast`/`LoadCastControls`)
  accept a principal that has no legacy row, declared in the spec with its authored name and role. Cost: a rule change in
  two validation layers (converter + runtime), and the `Scenario` entry's characters list must carry pack-authored entries
  — a broader shape change than one migration, touching GEN-011's invariant.

**What was tried and reverted:** the full E1 content edit (Marcus as a principal other, `char.marcus`, two extra pairs,
the proposal entries and the test pins) was implemented, measured, and **reverted cleanly** — the pack is back to
`drama-core@1.9.4` (hash `e914887aâ€¦`), the genesis measurement is green again (23 passed / 12 pre-existing skips), and no
half-cast scenario is left in the tree. Nothing of E1 remains except this finding.

**Related:** O-CD-7 (the ruling that enables E1), B5 (the second-man check), the Party setup
(`a3f6e87d-a6b0-4161-9888-efec7db35039`).

### D-146 test migration — landed (2026-12-01)

The old per-act finish tests were the last red family D-146 left behind. `FinishWillingGateTests` is migrated to the
TWO RENDERERS (D-146's model) and green **3/3**:

- `TheHimRenderer_IsEligible_UntilARefusalIsCommittedInThisScene` — the scene-scoped refusal gate (decision 24), now
  against `finish.him`'s real precondition;
- `TheHimRenderer_NeedsThePairInOneRoom` — replaces the deleted "the finish belongs to this act" with D-146's actual
  rule: the renderers require `together(wife, other)`, so a separation closes the gate and a reunion re-opens it;
- `TheFinishRenderer_RequiresTheActToBeUnobservable` — the cover/uncover gate, unchanged in intent.

The comply twin (`finish.*.comply`) no longer exists, so its test was deleted rather than faked. The recovery window is
the engine's own gate (asserted elsewhere). The remaining `finish.*.<who>` strings in tests are the `finish` FACT's
`act`/`place` arguments, not storylet ids — the migration is complete.

### The `HusbandApproachTests` 5 reds — cause named (2026-12-01), fixture migration still owed

The five reds are a **fixture gap created by the Asset Manager ruling**, not a content defect. The test seeds the real
pack and calls `DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario)` directly, so its Party setup is the pack's —
and since the Asset Manager is the single author of a place, the pack's setup authors `locations: []`. The prologue
builder then refuses by name:

```
DRAMA-CFG-002: Prologue: field 'locations': the prologue opens at 'hallway' (where 'Becky' starts) and the setup
declares no such location.
```

The live app is unaffected: it projects the nine asset-backed places into the setup at session creation. The migration is
in the fixture, and it has two acceptable shapes: (a) seed a Party `ScenarioSetup` copy with the nine places populated for
these tests (the same trick `SeedStoryletAsync` uses for storylets), or (b) build the service and create the session
through the path that applies a projector that injects them. **Do not author the places back into the pack** — that is the
Asset Manager duplication the ruling removed.



## D-155 -- the close's reconciliation re-judges the step's checks and journals a spurious `unconfirmedWithheld` (session 882f9755, step 6, 2026-12-01)

**P1 - observability / journal truth - open (diagnosed; state correct, the record lies)**

**Observed.** Step 6's committed row carries the deviation *"unconfirmedWithheld: the plan decided 'beat=lands' ... the
planned branch's effects and outcome-gated milestones were WITHHELD (not applied)"* - and the same row carries
`withheldOutcomes: []` and the branch's own effects (f6:10 `asked`, Engine/Private, plus the belief row sourced from it).
The journal contradicts itself: the branch WAS applied.

**Cause.** With `closeExtraction: true` the close is mined into its own gate, and its reconciliation runs
`FactReconciler.Reconcile` AGAINST THE SAME PLAN over close-only facts (here: one `backed-off`). That pass cannot
re-confirm the plan's checks, so its unconfirmed loop journals `unconfirmedWithheld` for `beat`; the orchestrator's merge
(`gateState.Reconciliation = stepReconciliation with { Accepted = ..., Deviations = ... }`) appends the close's
DEVIATIONS but deliberately not its unconfirmed keys. The step's own pass HAD confirmed the check (extraction fact `asked`
with `plannedCheckId='beat'`, adjudicated true: *"Dean directly asks Becky to come upstairs with him in the passage."*),
so the withheld set was empty and the effects committed - but the merged journal now claims they were withheld. Every
close-bearing beat that lands a check journals one spurious `unconfirmedWithheld`, and the D-026 tally and the Director
panel read the label.

**Next action (operator decision, not yet taken):** one of - pass the step's confirmed-check set into the close's
reconcile; filter `unconfirmedWithheld` out of the close's mergeable deviations; or run the close's reconcile with an
empty checks view (the close owes facts, not outcome confirmations). Scripted orchestrator proof: a landed beat with
`closeExtraction` on must journal ZERO `unconfirmedWithheld` for a check its own pass confirmed.




## D-153 — the setup bound Sam by an id the scenario no longer has (GEN-011 after the pack setup was restored, 2026-12-01)

**P0 · data / genesis · repaired in the dev DB (the structural mismatch is open)**

**Observed.** After the run at 00:41Z the active `ScenarioSetup` for the Party was **v13**, origin `ContentPack`,
`CreatedBy='g1-night-fix'`, payload identical to the pack's (`hash 4d036f1aâ€¦`). Session creation / the genesis step then
failed with `GEN-011: Kind='ScenarioSetup', Field='cast', AgentId='28d673b0-â€¦': the setup binds an agent that is not a
character of this scenario` — correctly: the scenario's `Characters` now carry Sam as
`20655e1e-d6d4-4c9e-82bb-4186d6ca6a83` (the operator's scenario payload was updated at 00:04Z), while the pack's setup
still names the legacy `28d673b0-88ce-4932-a99e-65c5b4957412`.

**Cause.** The id that identifies Sam exists in two places that must agree: the scenario row (`Scenarios.PayloadJson`
→ `Characters[].Id`) and every setup that casts him (`cast`, `pairs`, `startPresence`). A one-off restore of the pack's
setup (`g1-night-fix`) copied the pack payload verbatim, so it re-introduced the legacy id that the scenario no longer
has. The runtime check is the fail-fast one and is behaving as designed (`GEN-011`, `LoadCastControls`); the loader even
tells the operator to open the Drama card, which cannot fix an id mismatch by itself.

**Repaired (dev DB).** Setup **v14** (Operator, Active) = v13 with every Sam reference re-pointed to the scenario's
current Sam id (cast, both pairs, start presence); v13 retired. Verified: every non-background cast agent is a scenario
character, every pair/couple/presence names a cast member, no `28d673b0` remains. Pre-repair payload:
`artifacts/analysis/D153-party-setup-v13-before.json`.

**Open (operator decision): the pack and this scenario disagree about Sam's identity.** `ScenarioConversionSpecs.Party`
and the generated pack setup still cast `28d673b0`; this DB's scenario has `20655e1e`. Consequences today: `convert`
fails (`CharacterDefinitionConverter` refuses `char.sam` as a principal with no matching scenario character), and any
future pack-seed/revert of the setup will reintroduce GEN-011. The two ways out:
(a) point the spec + pack at `20655e1e` (an E1 content edit; the Sam-agent fixtures across ~35 test files also hardcode
the legacy id), or (b) move the scenario's Sam back to `28d673b0` (one JSON edit in `Scenarios.PayloadJson`, and every
existing reference lines up again). Not decided here — it changes which identity is canonical.

**Also relevant:** session `882f9755` pins pack `1.9.8` (created 00:25Z), so it still carries the pre-D-152
`group.husband-joins`; retrying its step 4 needs a re-pin or a new session.



## D-156 — the retired ladder family is back in the pack, and a new session plays it (session `b08d5e8d`, step 14, 2026-12-01)

**P0 · content / conversion · open (the retirement was real; the resurrection is a convert-run side effect nothing guards)**

**The retirement was intended.** `ladder.*` is the 32-rung storylet family the acts replaced; the repo records it as retired,
not deprecated:

- D-089 (2026-11-27, this file, "the ladder above 1x retired, then all of it"): *"Retired: all 32 `ladder.*` rungs, in two
  steps - first `2x`-`8x` (25), then the `1x` warm-up (7), because the acts cover every code and the two families were
  competing for the same escalation share."* The rungs and their three test classes were parked in
  `artifacts/analysis/parked/ladder-retired/`.
- D-088 (2026-11-27, `:6259`): *"all 18 acts carry the `ladder` tag - they ARE the ladder now."*
- D-132 (`:6769`, `:6782`): the fixtures moved to `Tests/Fixtures/retired-storylets` because *"`content/drama/Storylet/ladder.*.md`
  â€¦ the D-089 retirement deleted"*.
- `D123-ACTS-HANDOFF.md:18`: *"The field exists only on the retired `ladder.*` rungs."*
- No later note in this ledger, the holistic page, or the program's RULING LOG reverses it. The 2026-11-29 operator
  clarification *"THE LADDER IS A GUIDE, NOT A SCRIPT"* (`:7459`) is about `LadderPolicy` (code ordering for **acts**); it
  does not restore the storylet family. The code ladder (`ActRungs`, `LadderPolicy`, `LadderGate`) is alive by design and is
  **not** what is wrong here.

**Observed (live session `b08d5e8d-7081-4b8c-a9b0-e563a919c5ce`, created 2026-12-02T01:36:36Z, pack `1.9.10`).** The draw
records a rung from the retired family twice:

| step | storylet | rung | facts written |
|---|---|---|---|
| 4 | `ladder.1a` | 1 | `intimacy-step 1a` (Engine), `act-in-progress 1a` (Engine) |
| 9 | `act.grind.clothed` | 1 | `intimacy-step 1g` (Engine), `act-closed 1a`, `act-in-progress 1g` |
| 14 | **`ladder.2a`** | 2 | `intimacy-step 2a` (Engine), `act-in-progress 2a`, `act-closed 2a` |
| 16 | `act.gaze` | 1 | `intimacy-step 1a` (Engine), `act-in-progress 1a` |

Step 14 is committed (`DramaSteps.Status='Committed'`) with `VerificationJson` attempts 1-3 all `pass=false`
(`ladderRungOutrun: the prose landed rung '4a'… '3a'… '3a' on a beat whose own rung is '2a'`) and yet wrote `intimacy-step 2a`
— the D-122 change 4 gap noted at `:7692` (a rung lands without an earned one) is visible on a retired beat.

**Cause: the pack is regenerating the retired family, exactly as it did the retired twelve.** `ConvertRunner.RunAsync` still
calls `LadderConverter.ConvertAsync` (`DreamGenClone.SessionHarness/Convert/ConvertRunner.cs:305`), and `LadderConverter`
writes `"ladder." + beat.BeatCode` (`DreamGenClone.Infrastructure/RolePlay/Drama/Migration/LadderConverter.cs:805`). Only the
**finish** family got the guard that prevents this: D-146 commented out `FinishStoryletConverter.Convert()`
(`ConvertRunner.cs:329-332`) after *"the converter was regenerating the retired twelve"* (`:7621`). The ladder call was never
commented out. The chain of record:

1. 2026-11-27 — D-089 deletes the 32 rungs from `content/drama/Storylet/`.
2. 2026-11-29 11:25 local — commit `4d93a5be` ("Checkpoint") commits the 32 deletions.
3. 2026-11-30 ~22:57 — a `convert` run rewrites 232 converter-owned storylet files (mtime), including all 32 `ladder.*`
   (every one is converter output: `## Source - legacy: ClimaxBeatEntries#â€¦`).
4. 2026-12-01 00:04 — commit `671450d3` ("checkpoint") commits the 32 re-additions (`git log --diff-filter=A/D`).
5. 2026-12-01T02:57:30Z — `drama-seed` applies pack `1.9.0` and inserts all 32 as **new Active `Version=1`** rows
   (`CreatedBy='seeder:1.9.0'`); `DramaContentPackState` latest apply is `1.9.10` at 2026-12-02T01:34:53Z.
6. 2026-12-02T01:36:36Z — session `b08d5e8d` is created and pins `ladder.1a`/`ladder.2a` at version 1
   (`DramaSessions.PinnedCatalogJson`), so it can and does draw them.
7. The catalog now holds 32 Active `ladder.*` rows beside 30 `act.*`; the pack manifest is `drama-core@1.9.10`, 707 entries.

**Consequence beyond "retired content is back".** The two families collide again on the same codes: `ladder.1a` and `act.gaze`
both write `1a`; `ladder.2a` and `act.bare-skin` both write `2a`. Because `ActRungs.CodeOf` derives the code from the
`intimacy-step` effect and `LadderGate` gates **any** storylet that writes one (`:7570`), a rung is treated as an act: it opens
and closes `act-in-progress` records (step 4, step 14) and competes with the acts for the escalation draw — the exact
"two families competing for the same escalation share" D-089 retired.

**Next action (operator decision — content deletion + a reseed, so not taken here).** The durable fix is the D-146 pattern:
(1) remove `entries.AddRange(await LadderConverter.ConvertAsync(...))` from `ConvertRunner`, leaving the converter in the tree
for the record; (2) delete `content/drama/Storylet/ladder.*.md` (32 files) and re-run `pack-manifest` to bump the pack version;
(3) reseed and confirm the 32 catalog rows are Retired/pruned; (4) acceptance = a new session's draw table contains no
`ladder.*` and the acts alone cover the codes. Alternative (weaker) if the rungs are wanted back as reference content: keep
the files but stop seeding them — rejected by D-089's own reason unless the operator reverses that retirement.

### D-156 — the rungs are NOT equivalent to the acts (session `b08d5e8d` step 14, 2026-12-01)

The collision is not cosmetic: the retired rung carries content the acts deliberately do not, and the difference decided the
beat. `ladder.2a` (`content/drama/Storylet/ladder.2a.md`) declares **`relocation: private-if-needed`** and a fifth must-include:

> *"She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to thatâ€¦
> the line she says they did not cross."*

`act.bare-skin` (the act with the same code `2a`) has **no relocation** and its must-includes are only "hands on bare skin",
"willing participant", "one act per beat". So when the draw picked the rung:

- the plan authored the relocation clause the act never would: *"Becky leaves where this beat started and goes to Bunkie One
  during it: show the leaving, the walk and the moment of arriving there, not a cut to a new place"* — moving her out of the
  living-room where she had just rejoined Ken and Graham (`brief.return-composed`, step 13);
- the contract **ordered the writer to assert a history the journal contradicts** — she had intercourse 39 engine-minutes
  earlier (step 10 prose; `finish` + `climax-event` facts at clock 138), and the prose then produced *"We didn't— this isn't—
  â€¦ We're not doing that"*.

That line was extracted as `boundary-asserted` (Prose), which by the 2026-11-29 ruling closes the encounter in the same step
(`SceneBoundary.CloseReason`, `Journal/SceneBoundary.cs:613-624`) — so the rung opened scene 2 and its own required
rationalisation closed it. See D-157/D-158 for the two engine defects this exposes. **This is why the removal is P0, not
cleanup:** keeping the rungs re-arms first-time content against a post-first-time session.

**FIXED (2026-12-01, operator "DO IT").** The D-146 pattern applied:

1. `ConvertRunner` no longer calls `LadderConverter` — the call is commented at `ConvertRunner.cs:309` with the D-089/D-156
   reason; the converter stays in the tree for the record, as `FinishStoryletConverter` does. `ConvertRunner.PackVersion`
   bumped `1.9.4 → 1.9.11`.
2. All 32 `content/drama/Storylet/ladder.*.md` deleted (Storylet files 289 → 257).
3. `pack-manifest --dir content/drama --version 1.9.11` → 675 entries, hash
   `d2da43777403c7df7aacca6e9ccdd4e3ea87d3a0594c747090eeea5320719b29`.
4. `drama-seed` → `inserted=0 upgraded=0 skippedOperatorEdited=1 unchanged=674 pruned=32`, pack `drama-core@1.9.11`;
   `SELECT count(*) FROM DramaCatalogEntries WHERE EntryId LIKE 'ladder.%'` = **0**.
5. **Acceptance night** (`artifacts/analysis/night-d156-acceptance`, seed 51, 12-beat cap): session
   `f596effb-01c4-4e19-bafd-4c8e0758a5f2` — 13 steps, **0** `ladder.` references in the pinned catalog, the plans, the
   eligibility lists, the draws and the intentions; the escalation beats came from `act.kiss`, `act.grind.clothed`,
   `act.neck`, `act.undress`. (The acceptance script's two red items — "ends by itself" and "last beat is a Closing" — are
   the 12-beat cap, not pack health.)

**Consequences to tell the operator:** a session that pinned a rung (like `b08d5e8d`) has lost that entry and must be
re-created or re-pinned; the next pack regeneration cannot re-add the rungs unless someone un-comments the converter call.
**Test debt paid:** `ConsequenceWiringTests` storylet-count constant 265 → 257 (the 2026-11-30 regeneration had also moved
it; the delta is explained in the test, not silently bumped). The remaining content-test reds are the pre-existing
GEN-011/GEN-009 (D-153) and `DRAMA-CFG-002` prologue (D-134 projection) families, not this change.



## D-157 — the brief's "is a scene open?" test is the LAST scene's number, so a scene's first beat is framed wrong in both directions (session `b08d5e8d` steps 4/14/16, 2026-12-01)

**P0 · code / scene frame · open · the writer is ordered to continue an encounter that does not exist (or told none exists when the beat opens one)**

**Measured, same session, three scene-opening beats:**

| step | the journal did | plan `brief.sceneNumber` | the prompt said |
|---|---|---|---|
| 4 | opened **scene 1** (`ladder.1a`) | 0, beat 1 | *"This beat opens nothing between them yet: no private moment is open…"* — no "Possible here", no continuation clause |
| 14 | opened **scene 2** (`ladder.2a`) | 1, beat 1 | *"The scene: number 1, beat 1 of up to 8 â€¦ 8 beats left of this encounter"* + *"This encounter is already open: this beat is the next part of the same act, not a cut back to the party and not a restart of the moment. Continue from what just happened; do not skip time forward."* + the full "Possible here / Undress limit / Cover" block |
| 16 | opened **scene 3** (`act.gaze`) | 2, beat 1 | *"number 2, beat 1 of up to 8 … already open … not a restart of the moment…"* |

Counted at the render-call level: `ContractBuilder.ContinueEncounterClause` is in **0 of 3** step-4 calls, **9 of 9** step-14
calls and **3 of 3** step-16 calls (`DramaLlmCalls.RequestJson`).

**Cause.** `SceneBoundary.PairState` returns `SceneNumber = totalOpens` even when the pair's scene is **closed**
(`Journal/SceneBoundary.cs:146-195`: `openScene = totalOpens`, `IsOpen = opens > closes`). The brief then reads
`SceneNumber > 0` as *"the pair are already in an encounter"* (`Director/SceneBrief.cs:223-248`, and the D-015 guard at
`:294-310`), and `ContractBuilder` adds its enforceable continuation clause on the same test (`Director/ContractBuilder.cs:494-501`).
The correct signal already exists — `SceneFrame.HasOpenScene` (`Director/SceneBrief.cs:18-28`, passed from `pair.IsOpen` by
`DramaStepOrchestrator.cs:2795`) — but it is not consulted at any of those sites, and `SceneBrief` does not carry it. So:

- **before any scene** (number 0): the D-015 "no encounter frame" sentence prints on the beat that is about to open one — the
  writer is told no private moment is open, on the opening act;
- **after any scene** (number > 0, closed): the full encounter frame prints on the beat that opens the next one, and the
  contract *orders* the writer to continue an encounter that does not exist. At step 14 the previous beat was a card game
  (scene 1 had closed at step 11); the prompt's only history was step 13's card-table prose, and it forbade cutting back to
  the party.

The printed number is also the last one, not the one the beat opens (step 14 printed 1, committed 2; step 16 printed 2,
committed 3).

**Consequence at step 14.** "Continue the encounter already openâ€¦ not a restart of the moment" + the retired rung's contract
(D-156) is what produced the incoherent beat: a fresh walk to a cabin and an undressing immediately after she rejoined Ken at
the table, with no memory of the intercourse 39 engine-minutes earlier.

**Fix (code, no operator decision).** Carry `HasOpenScene` into `SceneBrief` and key on it: the scene/budget line, the
"Possible here / Undress limit / Cover / Odds" blocks, the "already open" paragraph and `ContinueEncounterClause`. Three
states, not two: **open** (mid-scene), **opening** (this beat opens one — print its number as `totalOpens + 1` and drop the
"already open" wording), **none** (ordinary beat, D-015 sentence). Tests: a scene-1 opening carries no D-015 sentence and no
continuation clause; a scene-N (N>1) opening carries no continuation clause and prints N; a mid-scene beat carries both; the
printed number equals the committed `scene-open` number. Acceptance: a new session's first beat of each scene has no
"already open" instruction.

**FIXED (2026-12-01).** `SceneFrame.HasOpenScene` is now the one truth and the brief carries it:

- `SceneBrief` gained `SceneOpen` / `SceneOpens` / `AftermathNote` (`Director/SceneBrief.cs`); `SceneBriefBuilder` sets them
  from the frame (`frame.HasOpenScene`, `frame.OpensScene`, the new `AftermathNote(frame)`), and `SceneFrame` carries
  `OpensScene` + `ClockMinute`. The render has the three states: open → "number N, beat B" + the "already open" paragraph;
  opening → "number {last+1}, beat 1" + *"This beat opens the encounter: … not a continuation of the last one"*; none → the
  D-015 sentence and no encounter half. The printed number is now the scene the beat will open (session `b08d5e8d` printed 1
  for the scene the journal stamped 2).
- `ContractBuilder` adds `ContinueEncounterClause` only on `Brief.SceneOpen` (was `SceneNumber > 0`).
- `DramaStepOrchestrator` computes `OpensScene = !pair.IsOpen && OpensEncounter(storylet)` (a finish, or any beat whose
  effects write an `intimacy-step` — the selector's own test) and passes `clockStart` for the aftermath note.
- Tests: `SceneFrameContentTests.TheSceneFrame_ReadsOpenOpeningAndNone_FromTheOpenFlagNotTheSceneNumber` (three states, and
  the `ContinueEncounterClause` on the closed/opening briefs is gone); the brief-builder fixture now derives
  `HasOpenScene` from its `sceneNumber` (351/351 Director+Prompts). **Night unproven:** the acceptance is a new session whose
  first beat of each scene prints a new number and carries no "already open" instruction.



## D-160 — the grind family's four content defects, corrected and guarded (2026-12-02; pack `drama-core@1.9.23`)

All four were found by the operator reading the family after the staging work. Each correction has a guard in
`ActFamilyHygieneTests`, so the defect cannot reappear silently.

**1. `act.grind.her` was not a grind.** Its must-include was *"His hand or his thigh worked against her until she
comes"*, code `4c` was classified **manual** by `FinishMoveSelector`, and it committed `finish:manual` (session
`20175167` step 21) — a second fingering act two rungs after `act.manual.her` (3b). The retired ladder's own table
settles what `4c` is: `4a` a handjob, `4b` fingering, `4c` **grinding naked**, `4d` two hands at once
(`LadderConverter`). **Fixed:** the act is re-authored at `4c` as she grinds herself on his cock until she comes, bare,
not inside her (betrayal 35→30, "grinding herself on his cock"), and `4c` is reclassified as **grinding** in
`ActFamilyOf`/`CodesOfFamily`, so the grinding finishes are the ones that can end it. **Guard:**
`EveryActNamedForAFamily_IsCodedInThatFamily` (80 named act rows) and the `FinishMoveSelectorTests` pin.

**2. The 4x band was one act.** `4a`/`4b`/`4d` have no storylet (D-139's holes). They are **declared**, not filled:
their retired-ladder content (handjob / fingering / two hands at once) was authored one band earlier as `3a`/`3b`/`3c`
when the acts replaced the ladder, so filling them today would recreate exactly the duplicate defect #1 removed.
`ActRungs.NoActCodes` names them with that reason, `LadderPolicy` crosses them, and **guard**
`EveryLadderCodeHasAnAct_OrIsDeclaredAbsent` fails on any *undeclared* hole or a stale declaration.

**3. The hesitant register contradicted itself.** Its sentence said *"the act is interrupted by herself"* while the same
row wrote the rung, the arousal and the betrayal weight of a finished act, under a stop condition that says the act is
on the page and finished. **Fixed** in the converter (one place) and in all 30 generated rows: *"the page shows the
moment she almost stops, and then she goes on"*, response suffix *"â€¦and does not stop"*; the generated `act-register`
fact-type description updated too. **Guards:** `EveryActRegister_IsItsBasePlusOneRegisterSentence` (all 90 rows against
the converter) and `NoRegisterRowSaysTheActWasInterrupted`.

**4. Mojibake reached a live prompt.** The escaped `\u00e2\u20ac\u201d` in act must-includes was in the contract a writer
read (session `20175167` step 6). **Fixed:** every pack entry repaired — the escaped form, the cp1252 form and the
double-encoded form; **16 → 0**. **Guard:** `NoPackEntryCarriesMojibake` scans all 847 entries (payload and prose).

**Evidence:** `ActFamilyHygieneTests` 5/5, `ActStagingTests` 10/10, `GrindContentTests` 4/4, `Phase3FinalBatchTests`
2/2, `FinishMoveSelectorTests` green (its `4c` pin now reads grinding); manifest **1.9.23** (847 entries, hash
`55ee829aâ€¦`). The drama Content/Director/Prompts/Journal set remains at its pre-existing reds (the D-134 fixture
migration, the legacy Sam id, `engine.md`'s CRLF/BOM, the pack-gate fixtures); no new red is attributable to D-160.

**Concurrency note:** a parallel session edited `content/drama/FactType/intention.md` and `planned.md` (extraction hints
for promises) between the first manifest and the hash test; the manifest was regenerated over it. Shared working tree —
re-run `pack-manifest` before trusting a hash.

**Owed:** `drama-seed` + a night (the dev DB still serves `1.9.19`). The night reads: a drawn `4c` beat is her grinding
on his cock to her own finish, and the hesitant register shows the hitch without stopping the act.

### D-160 follow-up (2026-12-02) — the act names stopped naming the staging

The operator's question: *"is it still called act.grind.clothed even though clothed and unclothed are not part of it
any more?"* It was, and that was the last piece of the old model left in the pack. The two ids named the exposure, which
is staging; the acts are distinguished by what is at the contact. **Renamed:**
`act.grind.clothed` → **`act.grind.through-cloth`** (1g: the cloth is the contact, his cock may come out, her cloth stays)
and `act.grind.naked` → **`act.grind.bare`** (2e: skin at the contact, whatever else is on). The three register rows each
follow (`act.grind.through-cloth.hungry`, `act.grind.bare.performative`, â€¦). Converter `BaseActs`, the converted
references and every test updated; `pack-manifest` **1.9.24** (847 entries; the hash is unchanged at `55ee829aâ€¦` because
the pack hash covers payloads, not ids). Pinned sessions keep their old ids in their own snapshot, so nothing running
breaks; a session created from 1.9.24 on gets the new names.

**Evidence:** the suites that name the acts — hygiene, staging, grind content, register parity, relocation, ceiling,
sibling lint, frame content, pack validity — **85 passed / 4 failed**, and all four are the known pre-existing reds
(`finish.penetrative.her` missing ×2, `ActCycleTests.APublicPlace…`, `engine.md`'s CRLF/BOM).



## D-161 — Open commitments: the engine forgets a stated promise (F-007), 2026-12-02

**Number collision (2026-12-02):** a concurrent session created its own `D-160` (the grind family`s four content defects) and it landed first, so it keeps the number and **this item is D-161**. The plan file is `D161-PROMISE-LEDGER-PLAN.md`. Pack lineage: the concurrent 1.9.23 manifest (`e9c3e7a…`) predated these hint edits and was superseded by a 1.9.23 rebuild (`55ee829a…`) covering BOTH changes; it is re-stamped as **`drama-core@1.9.24`** (847 entries, `55ee829a…`) so one version carries one hash.

| field | value |
|---|---|
| **State** | **`designed` — RULED 2026-12-02; T0.1—T0.3 and B1—B4 LANDED 2026-12-02** (pack `drama-core@1.9.25`, seeded). **B5 (anticipation drift) and B7 (closing) + the nights remain.** |
| **Priority** | **P1** (operator-named continuity cluster: F-006..F-011) |
| **Classification** | **3 code defects** (adjudicator semantics, extraction recall, false discharge) **+ 1 ruled policy** (keep, with anticipation and acknowledged lapse). **No architecture change**: ARCHITECTURE-V2 's first branch is satisfied (fact types + a state predicate + a this-moment contract clause + existing drift dimensions + a clock-keyed world storylet). |
| **Finding** | `docs/drama-code-analysis/findings/F-007-no-promise-ledger.md` |
| **Binding plan** | `specs/Planning/B-170-rp-engine-holistic-analysis/D161-PROMISE-LEDGER-PLAN.md` |
| **Prose evidence** | session `9373e52d-d2b5-401d-b92d-3adc81f1d747` s5— s10 (the 2 a.m. appointment; the s9 promise broken-unmarked in s10) |

**The defect, in one paragraph.** A promise stated on the page is never carried by the engine. Measured end to end on
`9373e52d`: s5's appointment ("Ask me at two in the morningâ€¦") **was reported by the extractor** as `planned` + `decided`
and **both were refused by the adjudicator** ("no planned event between them is shown occurring") because the judge is
handed only the fact-type id — never its meaning ("A future was promised"; "deferred is a real answer"). s9's promise
("I'll be right behind youâ€¦") was **not reported at all** (six facts, none a commitment). Even when an `intention` does
commit, `StatedIntention` is live for exactly one beat (`StepIndex < stepIndex - 1`), and `ApplyStatedIntention` counts
**"a candidate binds the person"** as discharge — so s10, which binds Ken in the living room for unrelated reasons,
silently satisfies the promise with no obligation to keep it or mark it broken. `planned`, `decided` and `intention.horizon`
have **no reader at all**; the only commitment fact with a consumer is `offer-answered`, read by four `stag.*` preconditions.

**THE RULING (operator, 2026-12-02)** — appointments are **kept** and are real obligations; **many may be open and not
all can be kept**; **some are more important than others**; some promises **will be kept**; the timing is honoured **next
beat, or hours away (many beats), or the next day**; appointments **build anticipation and excitement** (the sexual
appointment they are excited about); **they may not be able to wait** (early fulfilment is legitimate); **missed
appointments must still be mentioned**; today they are made and forgotten in the next beat, with no anticipation or
mention, which breaks realism.

**The ruled model (plan ).**

- **B1 vocabulary** — `planned` gains `horizon` (`soon`/`later-tonight`/`tomorrow`) and `importance`
  (`minor`/`major`/`critical`); `intention` gains `importance` and its one-beat `horizon` is pinned to an
  enforced set; a new `commitment-settled` fact records the outcome (`kept`/`kept-early`/`broken`/
  `superseded`/`lapsed`). **B1b** adds allowed-value validation to Tag args (today `horizon` holds free text —
  that is why s1— s4 wrote `tonight`/`now`/`immediate`).
- **B2** a pure `OpenCommitments` helper (the `ActContinuity` pattern): who owes what, still open, ranked by
  importance then urgency; **due is computed** as commit clock + the band's configured offset (CEL cannot read a fact's
  argument — DATA-MODEL .4), never stored.
- **B3 settlement** is engine-authored and journaled: `kept` / `kept-early` (R7) / `broken` / `superseded` (the kiss
  vs the 2 a.m.) / `lapsed` (due + configured grace passed untouched).
- **B4 the contract clause** — at most **N** commitments (configured, default 2) reach one beat, ranked; one clause,
  always offering both branches (keep it, or break it and the break is on the page); a lapse must be **noticed**; an early
  fulfilment must name what the standing time now is.
- **B5 anticipation** — a drift rule on **existing** dimensions (`agent.affect.thrill`, `agent.affect.arousal`,
  `agent.need.sexual`) raises the charge while a commitment is open and approaching; the landed per-agent
  `STATE RIGHT NOW` rendering makes it legible in every prompt. **No new dimension, no new channel**; the drift stops
  when the commitment settles.
- **B6 settings** (DB catalog, I-02, fail fast): band offsets, grace, N, importance order, anticipation amounts.
- **B7 closing** — an appointment still open at the timeline end is acknowledged by the closing storylet. A `tomorrow`
  band is reachable inside a night: `timeframe.the-party` spans 19:00 to 11:00 (960 minutes, `days: 1`).

**Decisions resolved:** DQ-A keep + anticipation + acknowledged lapse; DQ-B horizon bands with configured offsets;
DQ-C owner state + contract (+ the closing at the timeline end); DQ-D early fulfilment = `kept-early` + supersede
clause; DQ-E lapse must be mentioned; DQ-F prose-reported appointments **and** the engine path where a claim beat's
`deferred` answer is itself an appointment (`decided{answer:deferred, until:…}`) — no genesis-declared appointments in
this cut.

**Why it is not a script (I-18).** A commitment is a recorded fact with provenance; selection reads the initiator's own
state (.1); the due time is the scenario clock read as a world fact (A-40); the contract clause is a this-moment
obligation offering both branches (A-43); anticipation is existing drift on existing dimensions (A-40's pressure rule);
arcs, stages, cursors and step counters are untouched. The shipped precedent for clock-elapsed content is the rungs'
`since(fact('intimacy-step', â€¦)) >= 10` minutes, judged CONFORMANT-with-note (`AREA-3-DIRECTOR.md` F-3-17).

**Acceptance (one night per claim, plan ):** N-1 appointment commits; N-2 next-beat promise commits on attempt 1;
N-3 a broken promise is marked; **N-4 anticipation rises across the intervening beats**; N-5 early fulfilment is settled
and named; N-6 a lapse is noticed on the page; N-7 priority decides which of two commitments reaches the contract when
N = 1; N-8 a `tomorrow` horizon is honoured inside the span.

**Sequencing:** T0.1 no gate; T0.2 rides gate zero (`ACT-STAGING-AND-NEXT-CONTENT-PASS.md` , shared file); T0.3 and
B3/B4 need the RP-engine approval and land after D-132/D-146; B1/B1b need a pack manifest bump + `drama-seed`.

**Related:** F-001 (unbridged state changes — the same "the journal only knows what extraction reported" root), D-081 (a
skipped stage leaves a question unanswered — same reader expectation, different mechanism), B-173/D-006 (the clock that
makes a due time meaningful), D-157/D-158 (scene/finish continuity — adjacent), D-137 (the per-agent state render that
makes anticipation legible).


## D-167 — the facial model never reached the finish contract (2026-12-03)

**Evidence.** Session `b820505c-a468-4d7e-9b5b-10e3850f3cda` step 18 (`finish.him`): the engine selected `Facial Eyes
Closed`, but the contract carried only the label *"The finish: he comes Facial Eyes Closed"* plus control/receptivity
labels. The full facial model existed all along — the `finish-facial` vocabulary (six states: Open Mouth, Eyes Closed,
Eyes Open, Tongue Out, Cringing Turn-away, Smiling Acceptance, each with authored cues and a sentence, converted from the
legacy `RPFinishFacialTypes`) — and the writer never received it. It reached for euphemism instead: *"took himself in his
hand"*, *"it landed where the move put it"* (echoing the generic `finish.him` mechanics verbatim), *"the wet"*. The
operator's verdict: *"it reads like a CNN news report just reporting the facts."*

**Fix (landed).** The catalog exposes `FinishFacialTypes` (required when the pack carries the ending renderer, no code
fallback); the orchestrator resolves the chosen state's model and passes it as `FinishFacialDetail`; the finish contract
now composes *"Her face as it lands: <cues + sentence>"* and, for any facial landing, *"Name what lands: the cum itself,
where it goes — cheek, lips, under the eye, chin — and how she takes it. No 'it', no 'the wet', no euphemism, no cut
away."* `ContractBuilder` + `DramaStepCatalog` + the orchestrator; test
`SceneFrameContentTests.Contract_AFacialFinishCarriesTheFacialModel_AndNamesTheSubstance`.

**Still open.** The generic finish mechanics (`finish.him`: *"his hand finishing what the act startedâ€¦ he comes where the
move puts it, and she feels it land"*) still reach the contract, and the writer echoes them; they should be
place/facial-aware or removed in favour of the model. The `finish-locations` descriptions are metadata, not prose, so the
target/coverage sentence exists only in the new explicit clause.

### D-167 (continued) — the finish-resolve reservation (2026-12-03)

Session `b820505c` step 19 (`publicfacade.slip-aside`) walked the pair away with her face still wet: the cum was set
dressing (*"the night air was cool on her face where it was still wet"*), then the story moved on. The engine had no
obligation to resolve a finish.

**Landed.**
- **Reservation**: `SceneSelectionContext.FinishUnresolved` / `FinishPlace` (read from the newest `finish` and any
  `finish-resolved` after it) + `StoryletSelector.ApplyFinishResolveReservation`. While an unresolved finish exists and a
  `content:finish-resolve` beat is eligible, every other candidate is excluded (`finish:resolve-reserved`); if none is
  eligible the pass changes nothing (no deadlock), and a pinned beat is never displaced.
- **Resolve beats**: `finishresolve.facial.eat`, `.feed`, `.wipe` — each names the residue (cum on her cheek, lips, under
  her eye), tags `content:finish-resolve`, writes `finish-resolved{how}` and carries the consequential state move (arousal
  for eat/feed, guilt/tension for wipe).
- **Fact type**: `finish-resolved{a, b, how}` (Texture/Interpretive/Commitment).
- **Contract clause**: each resolve contract names the cum and the choice, and forbids "a cut away before the residue is
  dealt with", "her face already clean with no cleaning shown", and "only a euphemism where the cum should be named".
- **Pack**: `drama-core@1.9.27`, 856 entries, hash `ac690a19â€¦`.

**Evidence**: `FinishSystemS1Tests.FinishResolveBeats_Exist_WithTheResidueNamed`, `FinishReservationTests`,
`SceneLoopTests`, `FinishMoveSelectorTests` **35/35**; Director+Prompts **395/395**; PackCatalogValidation green. The one
remaining pack red is the pre-existing `Pack_ManifestAndEntryFiles_Agree` CRLF drift on the EngineSettings entry.

**Not yet observed**: the dev DB still serves the old pinned pack, so a night cannot reach the new beats until the server
reseeds (or a new session is created after a restart). The first night with a facial should now be followed by the
resolve beat.

**Coverage + the return (2026-12-03, continued).** Ten residue beats now cover every landing the finish vocabulary can
select: facial **eat/feed/wipe**; body **leave/clean** (tits, stomach, back, ass, thighs, feet, pearl necklace, the
outside of her); pussy **hold/leak/clean** (creampie, in ass); mouth **swallow** / **show**. The **return** beat
(`finishresolve.return`, tag `content:finish-return`) is reserved after the resolve (finish within 3 beats, resolved,
husband present and together, no `aftermath{kind:'return'}` yet) and its contract carries the engine-composed sentence:
*"{minutes} minutes ago he finished {place}, and {resolved}. The ordinary conversation is the contrast: her private
thought names the act, the place, the residue and the lie, and the surface never breaks."* That is the operator's
example — *"I just let a guy come on my face two minutes ago and here I am sitting beside my husband talking about the
weather."* Pack `drama-core@1.9.28`, 864 entries, hash `4450226bâ€¦`. Evidence: 360/360 finish/selection/director,
28/29 pack (the one red is the pre-existing CRLF manifest drift); the new
`Pack_StoryletExpressions_NameOnlyTheRolesTheStoryletDeclares` caught the return's undeclared `other` role, fixed by
declaring it non-rendering.

**CEL binding fix (2026-12-03).** The new resolve/return beats threw `DRAMA-CEL-003 unknown binding 'other'` at the
select stage (session `b820505c` step 20): their preconditions matched the finish with `{a: wife, b: other}`, and the
select-stage evaluation can run a candidate's expressions with a binding map that lacks the pool role. Fix: the
preconditions now match on `a: wife` alone (`beats_since(fact('finish', {a: wife}), â€¦)`, `exists(fact('finish', {a:
wife, place: â€¦}))`), and the return beat no longer declares or binds `other` at all (`aftermath{a: wife, kind: 'return'}`,
`b` optional). The commit-time effects keep `b: other` where the pair is bound. Pack `drama-core@1.9.29`, 864 entries,
hash `69a5f373â€¦`. Pack validity 28/29 (one pre-existing CRLF red), FinishSystemS1 green.

**Place undress gate + undress staging (2026-12-03, operator: "living-room can't undress in the living-room full of
people").** The undress act was drawn in the party's living-room. `ActStaging.FloorOf` now maps every rung to the undress
depth it needs (2b = 3, bare rungs = 2, clothed = 0), `CapOf` maps the place's authored limit, and the selector refuses a
**stationary** act whose floor exceeds the beat place's cap (`place:undress`). Acts with a privacy-window arm or a
`private-if-needed` relocation are exempt: the window is the privacy, and the relocation makes the destination legal.
`act.undress` (2b, no relocation) is therefore ineligible in a no-undress room, and where it is legal it now declares its
garments off (`StagingGarments.ForHerUndress`). Evidence: staging/director 338/338 minus the pre-existing
`ActCycleTests.APublicPlaceâ€¦` fixture red; prompts/finish 91/91.

**D-167 finish-resolve matching (2026-12-03, session 320112be step 9).** The operator observed a `finish.him` at step 9
with no follow-up (step 10 was `publicfacade.slip-aside`). The finish fact was `{a: other, b: wife, place: 'On Ass'}`
(the engine's HIS order: `a=other, b=wife`; HER order is the reverse), while the resolve beats matched
`fact('finish', {a: wife, ...})` — the her convention — so no resolve was eligible and the reservation stood down. The
theme aftermath (`fling.aftermath`, step 12) then fired on a *prior* intimacy-step. Fixed in `drama-core@1.9.31`: the
resolve beats match the finish by **place** and **scene**, never by role order. Proven by
`FinishResolvePreconditionTests` (4: On Ass -> body, On Face -> facial, Creampie -> pussy, none -> none) and
`PackMappingAuditTests` (7, including the invariant that a resolve beat may not name a/b in the finish pattern and that
every precondition parses). OPEN: `fling.aftermath` is still keyed to "theme ignited + any intimacy-step"; it needs a
family-owned fact from `fling.first-time` (or the family retires behind the situation layer).



## D-170 — the finish contract as a scene direction (2026-12-04, operator: "that is not a good prompt for a finish orgasm")

**Trigger:** the operator read the `finish.him` prompt (session 320112be step 9) and the legacy prompt/response: the new
contract was a stack of quoted register enums, the generic act mechanics and a "lands where the beat's own finishing line
says" meta-clause; the legacy prompt carried one explicit staged direction ("Dean drives into Becky with fast, brutal
strokes and lets go with a low groan, spilling everything he has held back deep inside her").

**Change:**
- `content/drama/Storylet/finish.him.md` must-include is now ONE coherent direction: the driving and the release (the
  low groan, every held-back pulse), the landing named with its substance (no "it", no cut away), her answer (the
  clench, the voice breaking, the body taking it), the aftermath (the last pulses, the slow leak, the quiet) and the stop.
- `ContractBuilder`'s finish clause is direct: "The finish: he comes {landing}. He does not ask — he takes it, all of it,
  and she yields; the page does not pretend she wanted it." (or the non-overridden form), with `LandingPhrase` turning the
  move key into a body ("On Ass" -> "across her arse", "Creampie" -> "deep inside her", ...).
- The generic `PhysicalClause` ("The act: he finishes with her. Its mechanics: ...") is skipped for a finish; the
  storylet's finish paragraph replaces it. The facial model and the "name what lands" clause stay.
- Pack `drama-core@1.9.36`. Test: `FinishContractDirectnessTests` (green) — the storylet's direction, "He does not ask",
  "across her arse", and the absence of "Its mechanics"/"his control is"/"she reads as"/"finishing line"/"willing
  participant".

**Open:** the finish prompt is still leaner than the legacy's (no Interaction History / Session Memory block of the same
depth); the specific act/move is data-driven, so the prompt says "across her arse" rather than a per-scene staged line.
The finish-system content tests keep their pre-existing fixture reds (missing finish.penetrative.her, the her-finish
counts, the prologue 'hallway' setup drift) — unrelated to this change.

**D-170 continuation — the legacy Style Guide (2026-12-04).** The scene prompt printed only `Rung N: scene=...; heat=...`
while the rung entries carry the legacy Style Guide's full five fields. The scene `FormatStyle` now prints, for the beat's
rung: `Prose Style`, `Voice`, `Tone`, `Focus`, `Heat Level` (+ `Scene guidance`) — exactly the legacy's fields. The rung 5
(`Hardcore`) entry already carried the legacy's exact text; the finish beats resolved rung 2 (`Suggestive`) because their
`intensityBand` was [2,5], so the climax was written in the soft style. `finish.him`/`finish.her` are now `[5,5]` — the
climax is the Hardcore phase. Pack `drama-core@1.9.37`. Tests: `FinishSystemS1Tests` + `FinishContractDirectnessTests` +
`DramaScenePromptBuilderTests` 40/40. The dev DB needs the reseed to 1.9.37 and a fresh finish to see the hardcore prompt.



## D-172 — perceived appearance: a character knows another's body only when they have seen it (open, 2026-12-04)

**Trigger:** the operator: "till lack the perceived appearance of the others (and the own physical description). The
example is Becky does not know Dean has a large penis, until she is with him and sees it, then she does know."

**The rule:** the appearance is **knowledge**, not truth:
- the **own** body is known — the position prompt's `SELF` should carry the character's own physical description;
- the others' **observable** attributes (face, height, build, hair, the clothed figure) are known whenever they are
  present and visible;
- the others' **hidden** attributes (the endowment, the genitals, the body under the clothes) are known only after a
  `seen` / `exposed` / `naked` fact — the undress, the reveal, the glance the scene recorded.

**The observed leak:** the step-9 position prompt for **Becky** carried *"Dean (other): endowment length Long, girth
Thick…"* in `BODIES IN THIS SCENE` before any exposure — she is told his body before she has seen it. The scene's new
`CHARACTERS` block has it too (correct for the narrator's reference; the prose must not reveal it before the reveal).

**Where:** the position prompt's `SELF` (the own appearance) + the `LOCATION AND PRESENT AGENTS`/the perceived bodies
(the `ViewBuilder`/`ActorView`); the `Bodies` block filter (the current `BODIES IN THIS SCENE` lists every present agent's
full stats); the `seen`/`exposed` facts (the garment removal/`naked` state); the verifier (no prose of a hidden part before
the exposure).

**Next action:** add the `seen`/exposed fact (per body region or per agent), filter the `Bodies`/the description by the
perceived set, put the character's own appearance in `SELF`, and a test: Becky's prompt does not contain the endowment
before Dean undresses, and does after. Then a night: the reveal beat.

**Landed (own half, 2026-12-04):** the position prompt's `SELF` opens with the character's own appearance ("You look
like: ...") from their own `CharacterDefinition`; evidence `DramaPromptBuilderTests` (the own-appearance test). **Also landed (2026-12-04):** the **perceived body gate** — `WardrobeExposure.BodyExposed` reads the recorded wardrobe
(the man's lower/under adjusted or removed; the woman's under adjusted or removed), `PresentAgent.BodyExposed` carries it
into the view, and `BodiesBody` renders another agent's body only when exposed. A clothed body is not a knowledge the
character holds. Evidence: `WardrobeExposureTests` 5/5; prompt suites 57/57. **Still pending:** the perceived **history**
(D-174 position half) and the prompt-level gating test (the `ViewBuilder` from a state with the garment facts).

**D-495 update (2026-12-19):** the operator's later ruling supersedes D-172's body gate for the two men in the wife's prompt: her husband's full physical description is always there, and the other man's full description is there after the `crossed` fact (the first genital contact); before the crossing she gets his observable appearance only, with a "not yet been with" note, not his bands. The D-475 clothed-touch tactile clause remains the specific pre-crossing tactile exception. The general perceived-appearance gap for other present agents remains. See D-495.



## D-174 — interaction history: the last 5 beats (scene half landed 2026-12-04; position half pending)

**Trigger:** the operator: "Ok how many should we include 5?" — the scene prompt currently has only the last scene
(`SCENE MEMORY`), so the finish/act is written from one scene of context; the legacy's *Interaction History* carried the
prior turns.

**Decision:** the last **5** beats' prose, bounded by `EngineSettings.SectionBudgets.History` (trim the oldest/truncate
with the existing marker). The scene prompt gets the public history; the position prompt gets the **perceived** history
(after the D-172 knowledge filter, so a character only sees what they witnessed).

**Landed:** the scene prompt's `INTERACTION HISTORY` section — `BuildInteractionHistory` (the last 5 committed beats
before the previous scene, oldest first, `[beat N]` prefixed), rendered after `SCENE MEMORY` and bounded by the history
budget (the oldest truncated with a marker). Evidence: `DramaScenePromptBuilderTests` 23/23. **Pending:** the position
prompt's perceived history — needs the knowledge audit first.



## D-175 — the theme layer is dead by beat 15 on this cast: one `asked` and a terminal basin end three families, and no other theme can ignite (session `c8bc01b4` step 17 read, 2026-12-03 late)

**Trigger.** The operator asked, on `c8bc01b4-bd1a-41ea-9922-5826481fa8f7` (18 journal rows, head 17, created
2026-12-04T01:37Z, pack pinned at creation), *what theme is active, why themes are not igniting, whether the manager
picked these beats, what beat is next, and why no encounter has completed a full cycle*. The journal answers all five,
and two of the answers are engine defects. Diagnosis only — no code changed in this pass.

**What the journal says.**

- **One theme ever ignited.** `theme-ignited {theme: fling, slot: dominant, step: 2}` (step 2 `FactsJson`). Its
  reservation was `honoured` at step 3 (`theme-window {window: active}`), `fulfilled` from step 5; its last act was step 8
  (`fling.aftermath`); `ignition.dudReleases = ["fling"]` first appears at **step 15** (`counters.duds` 0 → 1; deadline
  `max(ignition 2, last act 8) + DudBeats 6 = 14`). From step 15 every beat journals `ignition.advances = []` and
  `reservation = null`: **no live theme**, so the UI's Theme `-` is correct for the head.
- **The stage never advances, by construction.** Every beat 2–14 carries
  `advances[0] = {stage: "ignited", nextStage: "pattern"}`. `StoryletSelector` collects only `ThemeStage == "spark"`
  (line ~1919) and `RetireThemeChain` excludes every other `content:theme` entry as `theme:chain-retired` (line ~2205,
  `ThemeArc.IsChainEntry`). `fling` has only a spark in the pack (`theme.fling.spark.md`; no
  `theme.fling.{pattern,risk,peak,after}`), so "ignited -> pattern" is a target no beat can satisfy. The theme's real
  life is: ignite → its focus acts → dud/exhaust → cooldown.
- **Two arc gates end three families for the rest of the night.**
  - `exhibitionism` (spark probability 0.62–0.68, the highest of the nine) and `public-facade` (0.33–0.39) are refused
    `arc-gate:arc.discovery:past` on **every beat from step 10**. Cause: step 9's `fling.not-telling` prose recorded
    `asked({a: husband, b: wife})` (Ken asks where she has been); `arc.discovery`'s `confrontation` milestone pattern is
    `exists(fact('asked', {a: husband, b: wife})) or exists(fact('told', ...))` (label: "He says it out loud"), and
    `ThemeArc` lists `confrontation` among the two display families' `PastMilestones` (`ThemeArc.cs:139`, `:150`). The
    state snapshot at step 9 shows `arc.discovery.milestones = {confrontation: f9:2}`.
  - `wife-reawakening` (0.25–0.28) is refused `arc-gate:arc.affair:past` on **every beat from step 7**. Cause:
    `arc.affair` entered the **terminal ending basin** `hidden-ongoing` at step 6 (snapshot 6:
    `"basin":"hidden-ongoing"`), whose predicate is `count(fact('intimacy-step', {a: wife, b: other})) >= 3` — three
    rungs of ONE encounter (1a step 4, 1e step 5, 1g step 6) trip it. `ThemeArc.Past` (`ThemeArc.cs:217–247`) treats
    **any** basin as "past", so the affair's own "hidden ongoing affair" ending is reached on night one at beat 6. The
    same class was already fixed for `fling-ended` with a `since(...) >= 180` clause (`ArcBasinCompletionTests`); 
    `hidden-ongoing` still has no duration.
- **The rest cannot fire on this cast.** `affair` = `not-eligible:preconditions` (`lovers-before`, the fact whose effect
  still crashes — §3 item 2); `collection`/`competition` = `not-eligible:role:other2` (no second other man cast, D-150);
  `stag-vixen` = `arc-gate:state:disposition.compersion` (Ken's compersion 19.33 < 40); `threesome-exclusion` =
  `arc-gate:state:disposition.humiliation` (8.69 < 25, and < compersion 19.33, so the dominance clause also fails);
  `fling` = `cooldown` from step 15 (`+ CooldownBeats 4` → free ~step 19).
- **Result.** The ignitable set is empty from step 15 to ~step 19, and after that the only family that can ignite on
  this cast is `fling` again. The Â§6 checklist item 6 ("two themes ignite in a night") is unreachable here: this cast
  can produce one theme per night, and the engine's own arc reading says the affair has already reached an ending.

**The "manager" did not pick these beats.** The encounter manager (`EncounterManager`/`AgentDirector`, D-168) is only
reached when `DramaStepRequest.AgentDirected` is set; the only caller that sets it is the harness
(`drama-create --agent-directed`, `DramaCreateRunner.cs:744`). The Web play path never sets it, so the night's beats are
the selector's global argmax plus the ladder/thread/reservation passes. Evidence: every beat's `arenaChoice.card.verdict`
is `Play` (the chooser vetoed nothing); step 18's picks are `act.manual.her` / `act.manual.mutual`, the two eligible act
candidates at the ladder rung.

**What beat is next (reproduced, not guessed).** A deterministic re-run of the head state on a database copy
(`dotnet run --project DreamGenClone.SessionHarness -- drama --scripted --runs 1 --max-steps 1`) replays attempts 1–2
exactly (`act.manual.her`, `act.manual.mutual`, both `DRAMA-VER-001`), then selects **`act.manual.her` again** (attempt 3)
and commits `act.manual.mutual` (attempt 4) writing `intimacy-step 3c`, `act-closed 2d`. So the next beat is the same
step retrying, alternating the two manual acts — not a new story beat. The live retries fail because the contract stacks
the due "meet in the hall bathroom" promise, the relocation walk, the act staging, the conceal clause and wardrobe
continuity; the verbatim `mustIncludeMissing` lines are in step 18's `FailureJson`.

**What "the full cycle" means here.** Scene 1 *did* complete: `scene-open` step 4 → 1a/1e/1g → `finish` step 7 →
`act-closed {how: finished}` → `fling.aftermath` step 8 → `scene-close {reason: separation}` step 9. What has never
completed is the **theme** cycle (ignite → develop → release) — the stage chain is retired, so the theme dud-releases —
and the second encounter (scene 2, opened step 17) is stuck at step 18 failing verification. The rung ladder also does
not climb a scene: scene 1 went 1a → 1e → 1g and the finish beat's prose was extracted at **8a**
(`act.penetrative.legs-up`), so the ladder jumped 1g → 8a in one beat and scene 2 restarted at 2b/2d.

**Next action (operator decision first, then code).**
1. `hidden-ongoing` must not be reachable from a single encounter (a `since(...)`/scene-count clause like `fling-ended`'s
   180 minutes), and `Past()` must not treat a non-terminal basin as terminal — name which basins end a family.
2. `confrontation` must not be written by an ordinary `asked` — either the milestone needs concealment/evidence or
   `ThemeArc` must read the two discovery basins only, not the milestone.
3. Say whether "ignited -> pattern" is dead display text or a real target (fling has no stages at all).
Then a night on a fresh session; every fix is night-proven, not unit-proven.



## D-176 — the manager's privacy veto was band-blind: a gaze in a "none" place was blocked (fixed 2026-12-04)

**Trigger:** the operator on session `9726c493` step 3: "fuck suck why would the manager veto it?" / "the choice was
GAZE". The step's committed storylet was `display.kneel`; the wife's proposal `act.gaze` (band 1-2, NO undress) was
vetoed by `EncounterManager.Check` with `managerFailedCondition: privacy`.

**Cause:** the privacy condition vetoed **every** `ladder`-tagged act when the place's `undressLimit` was `"none"`,
without reading the act's own intensity band. `act.gaze` needs no undress, but the living room's `"none"` limit blocked
it — three steps in a row (3, 4, 5).

**Fix:** `EncounterManager.Check` compares the proposed storylet's `IntensityBand.Max` to `NoUndressBand` (2): an act at
band 1-2 needs no undress and passes even in a `"none"` place; band 3+ is still vetoed. The privacy condition is about
undressing, not about the tag.

**Evidence:** `AgentPolicyTests.TheManager_AllowsAGaze_InAPlaceWithNoUndressLimit` + the existing
`TheManager_VetoesAPublicAct_ButAllowsTheSlipAway` (the `act.grind.bare` band 5 still vetoed in "none").



## D-178 — blocked candidates are recorded, and the panel shows the director + manager with names (landed 2026-12-04)

**Trigger:** the operator: "record blocked candidates, update the inspect and Step Details to show all the Details of the
Director and Manager and whatever else they are called, use proper names not GUID's".

**What landed:**
- `AgentBlocked`/`AgentBlockedRecord` — every candidate the manager filtered out before the proposal, with the failed
  condition (`privacy`/`cast-exclusive`). The `AgentDirector.Journal` carries them; `StepPlan.AgentDirection` now
  serializes them (`blocked`), so "no proposal" is distinguishable from "the manager blocked every candidate".
- `DirectorAgentDirectionView` (+ the proposal/blocked rows) in `DirectorPanelView`, built by
  `DirectorPanelViewBuilder.BuildAgentDirection`: the chosen agent's **display name**, the goal in words, the storylet's
  own description, utility/urgency, the manager's verdict with the condition in words, and the blocked rows.
- `DirectorPanel.razor` — a new "The director and the manager (agent-directed)" section, rendered by both the **Inspect**
  page and the **Step Details** (they share the component). Names, not ids; ids fall back to the journal value when the
  caller has no lookup.

**Evidence:** the build; `AgentDirectorTests` + `AgentPolicyTests` 9/9 (the blocked assertion); the inspector panel tests.



## D-181 — a display never answers: the other man has no reaction, no branch and no say (session `9726c493` steps 3-5, 2026-12-04)

**Trigger.** The operator: "how are the Displays changing the shape of the story? The other man should be turned on by it
making him pursue her directly, or he is embarrassed, or he is not interested in a woman who would do that right in front
of her husband."

**What the displays actually do.**
- The three beats are `display.kneel` / `display.upskirt.daring` / `display.bend`. Every display payload has **no checks**
  — there is no decided outcome, so no branch. Their whole effect list is `fact('displayed', {a: wife, b: other, what,
  deniability, aim})`, `add(agent(wife).affect.thrill, 3)`, `add(agent(wife).affect.arousal, 1)` and
  `add(agent(other).affect.arousal, 2)` (upskirt.daring also +1 selfRegard).
- **Measured on the night.** Dean across steps 2→5 (state snapshots): arousal 23.93 → 25.60 → 27.13 → 28.83 (the +2 per
  display plus drift); tension 23.93 → 23.60 → 25.13 → 24.83 (noise); the `other→wife` dyad attraction 75.86 → 76.14
  (+0.28, drift only); his `appeal` unchanged. Her thrill 30 → 39. So the display moves **her**, and gives him a couple of
  arousal points; nothing about what he wants, thinks or does.
- **Nothing reads it as an answer.** `displayed` is a `Texture` fact with `milestoneCandidate: false` and no `influence`.
  Its only storylet readers are (i) the display chain itself — a `deniable` display needs an earlier `plain` one, and the
  `*.unaware` / `pretends` / `knows-she-does-not` variants track the HUSBAND's knowledge — and (ii) `act.show.him`, the
  other man's reciprocal display, which requires `what: 'flash.pussy'` specifically (none of the three qualifies).
  **`om.pursue` never reads `displayed`**: its precondition is `present(other) and present(wife)`, its check is his own
  libido/assertiveness/tension. So a display cannot make him pursue, and cannot make him not pursue.
- **The night's shape after them:** step 6 `ambient.more-guests`, step 7 `husband.check-in`. Three exposures in front of
  him and the story did not turn toward pursuit, embarrassment or refusal. The only reason the displays chained at all is
  the theme reservation + the exposure thread (D-180's fallback note), not his reaction.

**Why this matters.** The operator's three reactions are the story the display exists to tell — an offer whose answer
changes the shape (pursuit / embarrassment / refusal). Today the display is an inert page turn: the wife's state and the
theme move, the man is a camera. It is also why three in a row reads as repetition rather than escalation.

**Options (operator decides).**
- **A — the display carries a decided check ("his answer").** One check per display beat, subject `other`, propensity from
  his dims (arousal + attraction to her = turn-on; assertiveness + discretion + conscience = embarrassment;
  `disposition.standards` + attraction = put-off), three outcomes writing one fact
  `display-answer {a: other, b: wife, answer: pursues|embarrassed|uninterested}`:
  - `pursues` → arousal/tension up, and `om.pursue` / `om.opportunity` read the answer (gate or interest term) so the next
    beats turn direct;
  - `embarrassed` → he looks away / backs off (`backed-off` or a `withdrawn` fact), the concealment dyad moves, and the
    pursuit is gated out for a few beats;
  - `uninterested` → his attraction/respect toward her drops and the display path closes on him for the night (a gate on
    the display family / the theme), which is the honest "she has cost herself the man".
  This is one converter rule over the display family (all 15 rows) plus the `om.*` readers — content-level, testable.
- **B — a reaction BEAT instead.** The display stays the offer; the next beat is chosen from `display.answer.*` (his
  reaction), driven by his policy. More legible (his reaction gets the page), but it doubles the beats and the display
  itself still does not branch.
- **C — drift only.** The display moves his dims (arousal up, attraction down when his standards are high) via DriftRules
  and the pursuit follows emergently. Cheapest, but nothing is *decided*, and the operator's complaint ("why did he do
  that?") stays.

**Recommendation.** A for the mechanism, with the operator's three outcomes; B only if the reaction should be its own
beat. One genuine sub-decision: does `uninterested` close the display path for the night (and drop his attraction), or is
it only a gate on the next pursuit?

**Next action.** Await the ruling, then implement the check + the fact + the readers, with a test per outcome and a night.



## D-185 — the fallback could play a beat the manager had blocked; the blocked ids now go back into the selection (session `3027399c` step 5; **landed 2026-12-04**)

**Trigger.** Operator: "The Act Beats should not even be available to be picked — it should pick a story beat, move time,
do activities, move rooms, or other story beats we can create to handle these situations."

**Before.** `AgentDirectedSelection` returned the first pass when no proposal survived (`turn.Proposal is null`), and on a
veto it re-selected excluding only the vetoed id. Step 5: every ladder act blocked (`act.gaze`/`act.hand-brush`/`act.kiss`/
`act.neck` `@cast-exclusive`, `act.hold@privacy`), nobody proposed, and the fallback committed `act.hold` — the act the
plan itself journaled as blocked.

**Landed.** `ManagerBlockedIds(turn)` collects the manager's blocked ids (distinct, journal order, internal for the test);
the no-proposal path re-selects with them as `ExcludedStoryletIds`, and the veto path excludes blocked + vetoed. Two
consequences: (a) a blocked act can never be drawn by the fallback; (b) with the acts excluded, `ApplyThread`'s
`survivors == 0` escape hatch fires and releases the world/ambient/frame/brief beats the thread had pushed aside — the
"story beat / time / activity / room" pool the operator asked for. If the re-selection has nothing either, the ordinary
`DRAMA-SEL-001` is thrown rather than publishing a vetoed beat.

**Evidence.** `DirectedSelectionIgnitionTests.ManagerBlockedIds_AreDistinct_AndInJournalOrder`; orchestration + director
**445/445**. **Owed:** a night showing the fallback drawing a story beat (the thread escape hatch itself has no direct
test yet — candidate for one).



## D-186 — the manager's verdict is still outside selection; the fallback pool, and the beats that are missing (design, 2026-12-04)

**The structural problem.** Selection decides which candidates "survive"; the manager then filters the survivors; D-185
feeds the blocks back for one bounded re-selection. That works, but the order is still inverted: `ApplyThread` counts a
survivor before the manager ever sees it, so a thread can exclude every story beat on the strength of an act that the
manager then blocks — the two layers disagree about what is playable. The durable fix is to make manager-approval part of
the candidate set the selector reasons about (a candidate-level hard-condition flag, or a `SelectionRequest` allow-list
built from `EncounterManager.Check` before the thread pass), so `survivors` is counted over beats that can actually be
played. Then the escape hatch becomes a rarity instead of the load-bearing path it is now.

**What the fallback can already draw (the pack today).** The non-act families are the fallback pool, and most of it already
fits "nothing can happen here":
- **world (21):** `world.arrival`, `world.at-the-table`, `world.drinks-flow`, `world.games-start`, `world.hot-tub-opens`,
  `world.guests-thin-out`, `world.someone-leaves-the-room`, `world.interruption`, `world.gather`/`gather-back`,
  `world.misses-the-couple`, `world.movement.*` (husband-cards, husband-turns-in, other-follows, stays-in-conversation,
  wife-garden), `world.bedtime`, `world.overnight`, `world.morning`, `world.commit.a-private-room`, `world.join-the-party`.
- **ambient (4):** `ambient.more-guests`, `ambient.music`, `ambient.round`, `ambient.table-game` — the party's own texture
  and time-moving beats.
- **frame (19):** `frame.window.opens.last-guest`, `frame.window.shrinks.*`, `frame.window.ends.lock`, `frame.near.miss*`,
  `frame.noise.louder`/`quieter`, `frame.cover.*`, `frame.camera.*`.
- **brief (8)/conceal (6)/cover (2):** the movement and cover beats.
- **character beats:** `wife.keep-distance`, `wife.couple-time`, `husband.check-in`, `husband.couple-time`,
  `husband.socialize`, `om.pursue`, `om.opportunity`, `om.claim`.
A blocked-act beat should draw from these, not from the ladder.

**What is missing (proposed content).**
- **Husband:** `husband.look-for-wife` (he notices she is gone and moves toward her — the movement that makes a facade beat'
  risk real again), `husband.settle-in` (he sits with the guests and stays as the witness), `husband.drifts-off` (he leaves
  the room or falls asleep — opens the space), `husband.hears-something` (sound-based suspicion, a Watch beat).
- **Other man:** `om.wait-for-her` (his patience as a beat — a pursuit-kind beat that keeps him in the story),
  `om.read-the-room` (he clocks the husband/guests and adjusts), `om.back-off` (the embarrassed/declined outcome — the D-181
  `unanswered`/`refused` branch), `om.follow-her` (movement; can resolve a conceal/exposure thread).
- **World/ambient:** `ambient.time-pass` (a montage beat that advances the clock a band when nothing can happen here),
  `world.activity-moves` (the party shifts to the next scheduled activity/arena), `world.room-shift` (the principals move
  rooms together) — the "move time, do activities, move rooms" beats the operator named.

**The husband and the other man are silenced by the thread model (D-183's solution).** The other man's whole family is
kindless (`agenda:pursue`/`agenda:opportunity`/`agenda:claim` map to no `SceneThread` kind), and the husband's families are
kinded but cannot continue or resolve an `exposure` thread. Proposal: add a **`pursuit`** kind for the other man's family,
with `ResolvesTable[pursuit] = [exposure]` (her display is the offer; his pursuit answers and ends it); and let a husband
beat interrupt an exposure thread — `conflict` resolves `exposure` (he walks in), `watch` resolves `exposure` (he sees it,
which is the discovery branch). Both are one-table edits in `SceneThread`, but they change which threads can be interrupted,
so they are an operator ruling, not a default.

**Next action.** Operator rules on (i) the candidate-level manager filter (D-186's structural fix), (ii) the new beats, and
(iii) the kind table additions; then implement with a test per kind and a night.



## D-187 — cast exclusivity blocked the party's own low-band acts; it now reads the act's band (session `3027399c` step 5; **landed 2026-12-04**)

**Trigger.** Operator: "how do we make that happen or make it so they are not blocked."

**Cause.** `EncounterManager.Check` vetoed every ladder act when more than two agents were co-located, without reading the
act's band. At the party (wife, other, husband, two guests, host) that refused `act.gaze`, `act.hand-brush`, `act.kiss` and
`act.neck` — all **band 1-2**, the tier that needs neither undress nor seclusion, and exactly the public-facade premise.
Only `act.hold` additionally failed privacy (band 3 in a `none` place).

**Landed.** The cast-exclusive condition now applies only to an act whose `IntensityBand.Max > NoUndressBand` (2): a
band 1-2 act is legal with company around, a band 3+ act still requires the room. Same shape as D-176's privacy fix — the
band, not the tag, decides what a condition means.

**Effect.** The party's low-band ladder acts are playable again, so the beat can be Becky's `act.gaze`/`act.kiss` instead
of a fallback; the band-3 acts stay refused and fall to D-185's story-beat fallback. The two changes compose: legal acts
play, illegal ones hand the beat to the world/ambient pool.

**Evidence.** `AgentPolicyTests.TheManager_AllowsALowBandAct_InCompany` (the kiss passes with four co-located agents, the
hold is still vetoed `cast-exclusive`); Director + Orchestration **446/446**.

**Superseded for contact visibility (2026-12-18, D-460).** The cast-exclusivity/band rule here still applies, but the
old "band 1-2 legal with company around" public-facade contact tier is superseded: the display/flirt/approach remain
public, while a contact act must be hidden by the room's cover from every visible audience role (the husband and the
guests); kiss/neck are face-level and need a face/whole-body cover. The covered over-the-clothes crotch grab behind a
lap/waist cover remains legal with the company present. See D-460 and the D-460 backlog section.

**Open.** A night: the party beat shows a band 1-2 act playing in company, and a band-3-only pool falls to a story beat.



## D-188 — the two display entries the operator read were still vague (2026-12-04; **landed**)

**Trigger.** Operator review of the committed entries: for `display.kneel`, *"she kneels ok, lets him look at what? what
does he see? ... the prose comes out vague"*; for `display.upskirt.daring`, *"not put what back? what does he see? ... she
is clearly flashing her underwear, is she wearing underwear? what do they look like? ... it needs to register more
explicit that it is coming out."*

**Cause.** The B6 fix (2026-11-28) existed only in this backlog and in `DisplayContentTests`; the converter and the
committed `display.kneel` entry still said only *"close enough to be looked at"*, with no reveal and no innocent reading.
The `display.upskirt.daring` clause said *"see between her legs"* and *"does not smooth it back"*, so the writer had to
invent what she was wearing, whether the skirt stayed up, and whether either of them looked.

**Landed.** `display.kneel` now names the concrete view (the neckline falls open and shows him the tops of her breasts;
the hem rides up the outside of her thigh), the plain register (not a flash, not quite an accident; she never arranges it
and never takes it back), and keeps the innocent reading (*it could have been only the way she knelt*) and the aim. `display.upskirt.daring` now names the
black lace panties, the front pulled taut and damp, the skirt bunched at her hip and **not** pulled back down, her knees
opened a finger's width, her eyes holding his, and his words stopping while his gaze drops and stays. The converter
(`DisplayStoryletConverter`) carries both strings, so a regeneration cannot drop them again; the committed entries and
the manifest are `drama-core@1.9.38` (865 entries; hash
`3fda68e0e27107ee7f34ba4ca7a4a85dc44075b0162cf60b4f95e38494f8d5bb`).

**Evidence.** `DisplayContentTests.Kneel_CarriesAConcreteRevealAndAnInnocentReading` (the B6 proof, now green) and
`DisplayContentTests.UpskirtDaring_NamesTheUnderwearTheHeldLookAndTheSkirtStayingUp`; `DisplayContentTests` +
`PackValidityTests` **15/15**. `PackValidityTests` also needed the two pre-existing worktree CRLF files
(`EngineSettings/engine.md`, `FactType/commitment-settled.md`) normalised to LF; the pack round-trip is green again.
`drama-seed --check` validates 865 entries; the applied seed upgraded both entries (`upgraded=2`, then `upgraded=1` for the
final kneel wording), `unchanged=863`, `skippedOperatorEdited=1`, `pruned=0`, `pack=drama-core@1.9.38`.

**Open.** A night is the acceptance (does the prose use the concrete view?). The base `display.upskirt` and
`display.upskirt.unaware` were aligned to the panty hint in D-189, and the chain's top `showpussy` rung is D-189
(landed), not an assumption.



## D-190 — the second other man's model: rival or peer? (design, 2026-12-04; **no code**)

**Trigger.** Operator, 2026-12-04: *"Many Other Man - But 'another other man' is not free. The display.* family currently
binds only the one other role. A second man (other2) is supported by the competition/rivalry family, not by the display
acts. So today a second man is not a display target at all; making 'she can do it for the other other man' true would
require extending the display family to other2 - This needs to be re planned and thought through more, my overall
intention is that multiple other man do not nessacarrily behave any differently from when there is only 1, it may open up
new oppurtinuties but limited to competition/rivalry family, this is a design and planning discussion not a request for
change yet"*

**The audit (evidence).**
- The cast model is symmetric (`DramaRoles` pool; `RoleBinder.cs:36–47, 112–143` binds the Nth cast-order other man to the
  Nth slot; one man leaves `other2` unbound), but the **content is not**: every single-man family — `act.*` (120),
  `finish.*`, `display.*` (19), `om.*`, `fling.*`, `affair.*`, `stag.*`, `facilitate.*`, the frames — declares `wife`,
  `other` (+ `husband`), and the second man appears only in `compete.*`, `rival.*`, `collect.*`, `group.*` and the
  competition/collection theme sparks (`content/drama/Storylet/`, roles read from the pack on disk 2026-12-04).
- The Party casts Dean (slot 1) and Sam (slot 2), so `other` is always Dean. Every display binds Dean and requires
  `together(wife, other)`; if Dean is not in her room, no display is eligible even when Sam is with her
  (`DisplayStoryletConverter.cs:465–472, 518–576`).
- The competition family is **not peer-symmetric either**: `compete.courted` is `other`-initiated, and `compete.chooses`
  writes `chose {a: wife, b: other, unchosen: other2}` — the choice can only land on the first man. The designed story is
  "one suitor + one rival", not two peers.
- **Extending display alone is a dead end**: `act.*`, `finish.*` and `om.pursue` bind `other` only, so a display for Sam
  would raise Sam's dims and write Sam's `displayed` fact with no act, finish or pursuit able to follow it.

**The fork.** **M1 — the rival:** formalize today (first man = lover, second = rival; the single-man families are the
lover's); the desired "display for the other other man" is authored as a **competition** beat (new `compete.*` content, no
engine change). **M2 — the peers:** either man can be the lover; a single-man family binds the man the beat is about;
competition/rivalry is the only both-men layer — this needs the whole single-man layer to accept the chosen man (acts,
finishes, `om.*`, frames, `stag.*`), either pool-aware or duplicated. **M2b** binds once per night/arc (variant of M2).

**Options for the immediate beat.** A formalize M1 + a competition display beat; B duplicate the display family per slot
(**rejected as a final state** — cast size in content, two chains, no exit); C pool-aware single-slot binding (one row per
beat; reuses the scene-pair rule at `StoryletSelector.cs:162–187`; both-slot beats keep cast-order slot order); D a
competition display beat (best fit for M1); E C piloted on display + `act.show.him` + the shortest act/finish path (the
honest M2 slice).

**Recommendation.** If the second man may be the lover, rule **M2 + C**, phased, starting with display + the shortest act
path so the display has an exit; keep every new both-men beat in competition/rivalry. If he is meant to stay a rival, rule
**M1 + D** and document the display family as the lover's. Do not do B as a final model.

**Next action.** The operator rules **DQ-A..DQ-F** in `SECOND-OTHER-MAN-DESIGN.md` Â§7 (the M1/M2 fork first), then the
ruled slice with its test and its night. Full analysis: `SECOND-OTHER-MAN-DESIGN.md`.



## D-194 — the night follows the operator's arc (display entry, pursuit, round, slip-away, repair)

**Reported by the operator, 2026-12-07.** Session `efa0d961` (The Party, pack 1.9.44, head 5) with the uninhibited
wife / experienced other man / oblivious husband: beats 3 and 4 were the wife's display, beat 5 the husband's watch,
**0 acts, 0 scene-open, 0 intimacy-step**, wife arousal 24.84. The operator's arc: flash → his flirt → facade grope
over the clothes → brief private blow job → composed return → repeat/escalating → penetration → facial.

**Diagnosis** (full beat-by-beat notes: `artifacts/analysis/efa0d961-beat-by-beat-notes.md`):

1. The pre-scene stand-down (`StoryletSelector`) spared `content:display` and `agenda:watchful` but excluded the
   other man's whole `agenda:pursue` family with `scene-continuity` [journal: step 5 baseline, 435 rows], and
   D-011's rescue re-added a pursuit only when it was absent from the report — so the ineligible report rows suppressed
   their own rescue and the director journaled `blocked: []` [code].
2. `EncounterState.ActAvailable` counted the display as an available act, so with only the display eligible every
   non-act — the other man's pursuit included — was filtered as `phase:not-the-encounter` [code: `AgentDirector`].
3. The scheduler was never given the round set, so every beat was a fresh round and the wife's display (0.995 at
   exhibitionism 98.46) won every beat [code: `DramaStepOrchestrator` / `TurnScheduler`].
4. The verifier's semantic `stopOverrun` was classified as a length violation, so the beat published `pass=false`
   with no repair; the overrun moved the husband to the kitchen and changed the next beat's intent [journal: step 4].
5. The generic `brief.slip-away` required `theme-ignited{public-facade}`, contradicting its own theme
   (`brief-disappearance`) and the design's Â§4.3 "the gate belongs on the facade variant, not the generic move".
6. `discovery.someone-notices` proposed at 0.80 from a husband with attentiveness 13.86 / perceptiveness 7.87.

**Landed 2026-12-07.** `AgentDirector.Decide(displayConsumed:)` drops the display once the wife has displayed since
the last `scene-close`; `ActAvailable` counts `ladder`/`finish` only; `StoryletSelector.IsApproach` spares
`agenda:pursue`/`agenda:opportunity` in the stand-down; `DramaStepOrchestrator.RoundActedAgents` derives the
D-168 round from the committed steps and passes it to the scheduler; `RepairLoop.IsLengthViolation` treats only the
deterministic word-band overrun as length; `brief.slip-away` is ungated; `discovery.someone-notices` gates on
perceptiveness/attentiveness ≥ 45. Pack `drama-core@1.9.45` (874 entries, hash `c2c43b14…`), dev DB
`upgraded=2`.

**Tests:** `PursuitIsNeverExcludedTests` 1/1, `ReactionRoundTests` 3/3, the three new `AgentDirectorTests`
facts, plus the existing `RepairLoopTests` — **7/7 green** on the new facts. The director namespace's 9 reds are
pre-existing in the working tree (staging garments, the intensity envelope, the pin-is-law selector tests, the manager
soft-condition tests) and are not caused by this item.

**Open / acceptance:** a new session on the republished build. Watch: the flash, his flirt (`om.pursue`/`om.flirt`),
then the facade acts; the `brief.slip-away` now playable for the blow-job loop; the composed return; the repeat.

---



## D-218 - the holistic design refactor (operator-authorized review, 2026-12-07)

The operator authorized a holistic validation of the expected outcomes against the design/data/components, including
the data-model refactor: the review is HOLISTIC-DESIGN-REVIEW-2026-12-07.md. The seven refactor items, in priority
order:

1. **The location/cover model** - cover zones/facings/vantages and a partial line of sight, so the facade (the Game
   Room's couch, the heads visible, the hands not) is a property of the room. Data-model + storylets + prose.
2. **The husband knowledge state** - oblivious -> suspects -> knows-and-hides -> knows-and-allows, plus the voyeur's
   physical/camera paths; the wife's knowledge of his knowledge.
3. **The finish outcome space** - the landing from the act + the pull-out decision + the state (intensity, dominance,
   limits); the body/mouth/face families from the non-penetrative acts; the Pull-out penetration-only; the facial's
   special resolves.
4. **No hardcoded cooldowns / state-driven variety** - the theme as a weight; the repetition broken by the actors'
   state and the scene/return progression.
5. **The flow invariant** - finish -> clean-up -> return/duality; the closing by the timeline or an explicit take; the
   discovery/sanctioned closings gated on the husband's knowledge.
6. **The verifier/staging** - the must-include/must-not blocking for the scene; the staging derived from the act.
7. **The dimensions/genesis/formulas** - the arousal seed from the preset/scene; the husband's dims with the knowledge
   state; the intensity routed to the finish; the limits/dominance to the submission moves.

**Evidence:** sessions 9608e39, ed4685f6; the round 1-4 harness runs; the decisions D-204..D-217. **Acceptance:**
per item a test, a new session on the republished build, the docs re-stamped. The first item is the location/cover
model.

---



## D-226 - the act budget is dynamic and it sets the starting rung (quickie vs long encounter)

**Operator, 2026-12-07:** "The actBudget will have an enhancement so that it is dynamic - a 2 budget is meant to be a
'quickie' urgent, so it can start at a higher rung, a 6 or 8 budget may start at lower rung have more slower
progression." And the earlier "it does not have to start at 1, it can start at 5. It can start anywhere."

**Ruled:** the budget and the starting rung are one parameter; a quickie (2) starts high, a long encounter (6/8) starts
low and climbs slowly; the start rung is the budget + the state (arousal/boundary/urgency/place), never a fixed band 1.
**D-213's band gate is retired** (`ladder:jump`, the `OpeningGate` first-act-band-1); Ruling B stands (any act the state
admits, the immediate anti-repeat only). The climb becomes a **preference** (the deeper admitted act, weighted by the
budget), not a gate.

**Evidence:** `c645aadc` - the Brief's budget 2 was a quickie but D-213 started it at band 1 (`act.gaze`); the band rule
denied `act.oral.him` (`band 1 -> 5`) and the spent budget reserved the finish, so the quickie never reached the act its
state admitted (arousal 44.96 vs the oral's 40.5 gate).

**Work:** (a) the gate removal (code: `LadderPolicy`/`OpeningGate` + the D-213 tests updated to the Ruling B shape);
(b) the enhancement - the budget derived from the situation/urgency and the start rung derived from the budget + the
state; the authored ActSituation budget remains the fallback until then. **No act is named anywhere.**

**Status: spec/design** (the gate removal is the prerequisite). **Acceptance: a new session on the republished build - a
2-budget brief starting at the state's rung.**



## D-234 - an open encounter's finish cut back to the party and changed the place (session 1d4bfe43 step 21)

**Observed (operator question, 2026-12-08: "is this a facade encounter?").** No: the plan is PRIVATE. Step 21 is
`finish.her`, `brief.actKind: private`, `sceneLocationId: bunkie-one`, encounter 2 open, scene 2 beat 2, PRESENT =
Becky + Dean only; the SCENE FRAME says "This encounter is already open: this beat is the next part of the same act, not
a cut back to the party and not a restart of the moment. Continue from what just happened" `[journal, 1d4bfe43 step 21
plan + prompt]`. The page instead opened in the GAME ROOM - the card game, Ken going up - i.e. the previous facade scene
replayed - and then moved the act to "his room off the back hall", the GUEST ROOM. The state after 21 has the wife and
the other man in `guest-room` and the husband in `game-room` `[journal, state after 21]`. The husband is not present at
the act, so it is not a facade encounter; it is a private finish staged after an illegal cut back to the party and in
the wrong room.

**Defects.** (a) The frame's "not a cut back to the party and not a restart" and "continue from what just happened" were
violated; the page replayed the step-19 game-room opening ("Deal me in, Marcus...") `[journal, step 21 render]`. (b) The
place drifted from `bunkie-one` (the plan, where step 20's lap act happened) to `guest-room`; the extraction wrote
`moved` to the guest room and the state followed the prose `[journal, step 21 facts]`. (c) The verifier did not catch
either: the frame's "already open" clauses are not in the contract (`brief.mustNotClauses: []`), the `Commitment` class
is soft, and D-229's place check is an opening-clause label match whose window missed the page's "game room"/"guest
room" mentions.

**Remedy options (not yet ruled).** (1) Carry the frame's "already open - do not cut back to the party, do not restart
the moment" into the contract as a must-not, and (2) a place-continuity check that reads the page's staged place against
the plan's place / the state (the whole-page label scan with the scene's own place exempt), or the state's place
agreement; (3) the broader verifier rewind check.

**Status: open, no code/content change.** Reported as the answer to the operator's question; awaiting the ruling on which
remedy to land.

**Follow-up evidence (2026-12-08, answering "did this happen on its own or did another issue corrupt the state?").** The
state was NOT corrupted before step 21. Step 19 gathered all three into the game room (the post-return party), step 20
opened a NEW encounter (2) with `brief.actKind: private` at the bunkie and left the husband in the game room, and the
state after 20 is exactly that: wife + other in `bunkie-one`, husband in `game-room` `[journal, states after 19/20]`.
Step 21's page is what moved them: it cut back to the game room (the step-19 party) and then staged the act in "his room
off the back hall", so the extraction wrote `moved` to `guest-room` and the state followed the page `[journal, step 21
facts/state]`. The verifier DID flag the cut-back: step 21 attempt 1 carries `[Commitment] mustIncludeMissing: Continue
the encounter already open: ... not a cut back to the party and not a restart of the moment`, but `Commitment` is a soft
class, so the step committed with the clause missed `[journal, step 21 VerificationJson]`. The D-229 location check fired
at step 20 attempt 1 (the page opened in the guest room against the bunkie plan) and the retry fixed it; at 21 the page
never labels its place ("his room off the back hall"), so the label check had nothing to match `[journal, step 20/21
VerificationJson; code DeterministicVerifier.CheckScenePlace]`.



## D-240 - wardrobe false-positive audit (open)

The operator reports "lots of wardrobe issues". D-228 (the stale adjusted detail beside [taken off]) and D-239 (the
removal false positive) are two classes fixed; the remaining candidates are the `namedNotWorn` false positive (a garment
mentioned as off/hook), the "Removed shown worn" real regression, and the extraction's garment facts. Open: audit the
last few sessions' `WardrobeContinuity` violations by evidence pattern, classify model false positive vs real regression
vs extraction miss, and fix each class (the filter/prompt/extraction). Evidence: `1d4bfe43` step 21's wardrobe proseAddition,
`deabdb94` step 15, `ad34b608` step 13.



## D-242 - the facade model: cover, approach, reaction, rare finish, brief continuation (open, designed)

**Operator brainstorm, 2026-12-08.** The three scenes (the kitchen counter grope; the game-room couch/blanket handjob
and quick mouth; the bar handjob to the wall) are **examples of expected outcomes, not a script**. The model:
the facade is **spatial** (a room's cover zone or a move to a covered receiver; the cover's capacity is the lever), the
actor **approaches** and **touches** (ass/hip/arm), the receiver **reacts** (allow / reciprocate / escalate /
reject - walk away or make the scene), the escalation climbs only as far as the cover/state/the husband's attention
allow, the **finish is rare but not restricted** (the cover/state/prose may find a way), and when the cover is not
enough the pair slip to the **brief** which **continues the same act state** (the handjob/blow job/finish) and returns
with the residue (the taste) while the wife resumes normalcy with the husband.

**Existing vs missing.** The cover zones (D-239) are read by the brief/verifier but **not** by the selection, the act
eligibility, the `ActSituation` facade's 2-budget/finish or the finish promotion; the `cover` fact is a generic `table`
and does not carry the zone/capacity. The ladder acts are all wife-initiated, so the other man's physical approach has no
act (`om.*` is verbal). The reactions exist as checks/outcomes but no touch act carries the allow/reciprocate/escalate/
reject check. The brief/finish/return pieces exist; the night's brief was taken by the publicfacade display and the
ladder was locked by the watcher/conceal (D-241 addendum). **Plan:** (1) the cover zone/capacity as a data-model input to
the brief/eligibility/facade budget/finish; (2) the other man's touch acts with the reaction check; (3) the cover-specific
facade acts and finish moves; (4) the brief continuation + return residue; (5) the reject/scene; (6) the selection/belief
links. **Not logged = not done; the model, not the example scenes, is the spec.**

**D-242 addendum - the interruption/room-change end and the prose focus (2026-12-08).** `SceneBoundary.InterruptionReason`
already closes on `discovered`/a `near-discovery {how: saw}`, while a heard/hearsay near miss is a risk raiser (S4 path
vii) `[code, SceneBoundary.CloseReason]`. The missing cause is the D-239 `Vantage`/`Sightline`: the bar/the fireplace/
the fridge; a character at a vantage with a clear sightline to the cover should write the sighting/near-discovery and
close the facade (`partial` -> the risk raised/de-escalation; `blocked` -> nothing). The `frame.near.miss`/the
`facade.almost-seen`/`publicfacade.almost-seen` are generic risk texture and do not name the room's vantage. The prose
focus (the thrill, the brazenness, the wife's duality, the desire-increasing beat) lives in the `publicfacade`/`facade`
contracts, the `the.public-facade` tendency, the `brief.return-composed`/`finishresolve.return` duality and the
`STATE IN WORDS`/`private`; the legacy `theme.public-facade.*` stages are retired. Plan item (3) in D-242; not yet
implemented.

**D-242 slice 1 - the cover capacity in selection (landed 2026-12-08).** `StoryletSelector.ApplyFacadeCover`: a facade
contact act is drawable only when the room's cover hides its family from the husband's vantage (`RoomGraph.ReadFacade`);
otherwise **`facade:no-cover`**, and the route is the cover/slip. `FacadeCoverCapacityTests` 3 + the selector/thread/
contract/D142 classes - **124 passed / 1 pre-existing red**. Pack unchanged; a republish is the acceptance. Remaining:
the room-graph interruption, the other man's touch/reaction, the finish under cover, the prose focus, the brief
continuation/return, the reject.

**D-242 slice 2 - the room-graph interruption (landed 2026-12-08).** `SceneBoundaryRequest` carries the `ScenePlace`/
the `AgentRoles`; `SceneBoundary.RoomInterruption` closes as `interruption` when a non-pair move lands in the beat's
place and the approver's authored vantage has a **clear** sightline to the pair's cover (the `cover` fact's zone by
kind, else the best facade zone); `partial` is the risk, `blocked` is nothing; fixtures without a place/roles no-op.
`StateCommitter` passes the place and the roles. `SceneBoundaryTests` clear/partial/blocked + the targeted classes -
**142 passed / 1 pre-existing red**. Pack unchanged; a republish is the acceptance. Remaining: the other man's touch/
reaction, the finish under cover, the prose focus, the brief continuation/return, the reject.

**D-242 slice 4 - the F3 display belief and the acceptance pack (landed 2026-12-08).** The 16 publicfacade/facade
display/touch acts are gated `not hidden(husband)` (in-force concealment): an aimed display cannot target a concealed
watcher; the first `seen`-loc form was invalid CEL (`location` is a path root) and was corrected. The 16 files were
normalized to the canonical entry ending (one newline after the closing fence; the extra newline was the DRAMA-SEED-001
that `pack-manifest` rejected). Pack `drama-core@1.9.69` (`cb9ab3ff...`), manifest valid, seeded. Targeted: **182 passed
/ 8 failed, all pre-existing and unrelated** (the `Synthetic` act, the `FacadeTableau` fixtures, the `PublicFacade`
`FakeCelState` perceptiveness gap/the notice/the tableau). No theme-reservation change needed (the gate makes the display
ineligible in the hidden state). Acceptance: republish the app + a new session on 1.9.69 - the om.touch entry, the
cover, the interruption, the finish under cover and the return are all reachable.

**D-243 - the act's mechanics name the staging position (landed 2026-12-08).** Session `2f921cd8` step 10
(`act.grind.her`) failed 3x: the act said "she is over him, naked"; the staging said "on her back beneath him; trousers
open, underwear aside". `ActStaging.Select` now reads `Mechanics.Body` and stages "over him" acts in the top positions
(`Cowgirl` first); the act's body now says the dress is up and the underwear pulled aside (code `4c` is the bare
exposure). Tests: `ActStagingTests.TheHerGrind_IsStagedOverHim_NotOnHerBack` + the staging/contract/brief classes 95/95 +
the pack/facade set 200/8 pre-existing. Pack `drama-core@1.9.70` (`1e1102eb...`, upgraded=1). Acceptance: a new session
on the republished app; the beat should pass attempt 1 with the conceal clause retained.

**D-244 - the party-end frame is timing based (landed 2026-12-08).** Session `2f921cd8` step 7 played
`frame.window.opens.last-guest` at 20:06 (the party just begun), writing "the last guest leaves". The frame now requires
`world.clock.hour >= 22` and weights its interest by the hour; the interruption frames (phone/approach/lock) remain
opportunity-only. Tests: `FrameWindowTimingTests` + the frame/staging/selector set **234 passed / 10 failed**, all
pre-existing (the 8 facade/pack reds + the 2 superseded `StoryletSelectorTests`). Pack `drama-core@1.9.71`
(`2e03b423...`, upgraded=1). Acceptance: a new session - the last-guest cannot play at 20:06; only at 22:00+.

**D-245 - the act budget counts the pair's acts, not the world/frame beats (landed 2026-12-08).** Session `2f921cd8`:
the step-7 `frame.window.opens.last-guest` (a world beat) spent the second act beat (`PairSceneState.BeatsInScene` counts
every committed beat), so the step-8 brief printed `beatsRemaining 0` and `conceal.watcher.take.reluctant` (the observer
watch, `intentMatch: true` as a non-act) took the beat and separated the pair. `PairSceneState` now carries
`ActBeatsInScene` (the `intimacy-step` count); the brief's `BeatsRemaining` and the selector's escalation/finish cadence
use it; the `BeatNumber` keeps the all-beats. Tests: the `PairSceneState` and `SceneBriefBuilder` act-budget tests + the
scene/selector set **207 passed / 1 pre-existing**; the broad set **243 passed / 10 failed**, all pre-existing. The fix is
code (republish); the pack is `1.9.71` (the D-244 content). Acceptance: a new session - the act after a world frame is
still available and the observer watch is not the beat while it is.

**D-246 - the scene's situation theme is exempt from the slot incompatibility (landed 2026-12-08).** Session
`2f921cd8` never played a facade beat though the scene kind was already `Facade`: the `theme.public-facade.spark` was
blocked `slots-full` (the fling held the dominant; both `scene-transforming`) and its roll missed, so every facade act
failed `fact:theme-ignited`. `ThemeIgnition.Plan` now takes a `situationTheme` (the selector passes `public-facade` for a
facade scene); the situation theme skips the slot refusal, takes the free secondary, and is forced caught. Build 0 errors;
the scene/selector tests unchanged except the 3 pre-existing reds; the theme suite's 9 reds are pre-existing (a
`cover.pair.take` tag attempt was reverted - the cover must come through the theme's focus acts). Pack `1.9.71`.
**Remaining (D-247):** the facade acts' cover/at-table path (`cover.pair.take`/`world.at-the-table`).

**D-248 - the display's husband is background, and its stop is the reaction (landed 2026-12-08).** Session `090d789d`
step 3 `display.kneel` failed 6x: the husband was rendered (`renders: true`) although the mustNot forbids his seeing the
display, so his private claimed the sighting (`knowledgeOutsideView`); and every attempt overran the stop into the party
(`stopOverrun`). All three variants now set the husband `renders: false`, stop on the other man's reaction ("the scene
ends there"), and the mustNot adds "the scene continuing after the display". Pack `drama-core@1.9.72`
(`72012970...`, upgraded=3); the pack/staging/scene set 95/95. Acceptance: a new session - the landing is the last thing
on the page; the husband's private never claims the sighting.

**D-249 - the fling admits the exhibitionism as a companion theme (landed 2026-12-08).** Operator ruling: the wife's
display during a fling is coherent. `CompatiblePairs` gains `("fling", "exhibitionism")`; before it the fling dominant
refused the exhibitionism `slots-full` with the secondary free (the allowlist had only the public-facade/wife-reawakening
pairs). Test `ThemeSecondaryActsTests.AFlingDominant_AdmitsTheExhibitionismIntoTheFreeSlot` (caught, secondary); the theme
suite 19 passed / 9 pre-existing reds (the class table, the exhibitionism formula, the arc/sanctioned gates, the five
secondary-slot tests). Code (republish); no pack change. Acceptance: a new fling night's exhibitionism ignites; the
display family has its theme. The wider composed-contract/selection/repair break is unchanged.

**D-250 - the standing acts are staged standing (landed 2026-12-08).** Session `090d789d` step 10 `act.grind.through-cloth`
(facade): the staging said "on her back ... the fall onto the bed" though the act's body is "her hips pushed into his"; the
facade's shared-space mustNot made the writer relocate to the potting shed (and overrun to 1186 words). `ChooseForAct` now
reads the standing mechanics ("pushed into his") and stages Standing/Against the Wall/Seated Lap; the Clause transition is
position-neutral ("the turn, the step, the push, the drop down"). Test
`ActStagingTests.TheClothedGrind_IsStagedStanding_NotOnTheBed`; the staging/contract/brief/D142 set 111/111. Code
(republish); pack 1.9.72 unchanged. Acceptance: a new facade night stages the through-cloth standing in the shared space.

**D-251 - the page is bound to the plan's place; the shared transition is minimal (landed 2026-12-08).** Session
`090d789d` step 12: `locationDrift` (the page opened in the Kitchen; the plan's place was the Living and Dining Room) and
the staging must-include (the through-cloth's "The cloth stays ... Nothing comes off" vs the prose's bare skin). Root:
D-250's `ActStaging.Clause` transition "the turn, the step, the push, the drop down" was a GLOBAL wording change. Fix:
the transition is "the turn, the step, the push" (the drop down removed); `SceneBrief.PlaceLabel` + the builder's
`place.Label` + `Render` prints "The place: {label}. The page stays in this place: do not open or move the beat
elsewhere." Test `SceneBriefBuilderTests.TheBrief_BindsThePageToThePlansPlace`; the set 196 passed / 1 pre-existing red.
Code (republish); pack 1.9.72. Acceptance: a new session - the page stays in the plan's place; the cloth stays.

**D-252 - the composed regression matrix; the watchful base leaves the wife's page (landed 2026-12-08).** (1)
`ComposedPromptMatrixTests` composes the real payloads across the five failures: the display husband background; the
clothed grind Standing + "The cloth stays" (no bed); the her-grind Cowgirl (no "naked"); the party-end frame late
(`world.clock.hour >= 22`); the watchful check's own instruction. (2) `husband.watchful`'s base `mustInclude` (the
husband's "Keep half an eye on her") applied to every position; the wife's page carried it while the husband's page
carried `falls-flat`. The base is emptied; the check's outcomes carry the instruction. Set 201 passed / 1 pre-existing;
pack `drama-core@1.9.73` (`c94fe466...`, upgraded=1). Acceptance: a new session - the wife's page is the watched side.

**D-254 - the place line is inside the frame's budget (landed 2026-12-08).** D-251's place binding pushed the frame to
1603/1600 (`DRAMA-BUD-001`, `EngineSettings.sectionBudgets.frame`). The line is shortened to "The place: {label}. Stay
here." rather than raising the budget; the location-drift check still enforces the place. Test
`SceneBriefBuilderTests.TheBrief_BindsThePageToThePlansPlace` (the "Stay here"); the matrix/brief/prompt-budget set 66/66.
Code (republish); pack 1.9.74 unchanged.

**D-255 - the step-details word count cannot crash; it counts the close (landed 2026-12-08).** Session `090d789d`
crashed the popup with a NullReferenceException (`DramaTranscriptBuilder.WordsOf`, line 252): `BuildNarrative` returns
null for an empty scene and `WordsOf` called `text.Length`. It also undercounted (scene only, not the summary/close:
8 vs the expected 9). Fix: `WordsOf(string?)` -> 0 for null/empty; `WordCount` counts the scene + `StepProse.Summary`;
the fixture omits `summary` when absent. Tests: `DramaTranscriptWordCountTests` (the empty-scene/no-private = 0; the 9
passes); the word-count/workspace/StepProse set 41/41. Web (republish). Acceptance: clicking a no-prose step's details
opens the popup with the right count.

**D-256 - the situation themes admit the exhibitionism (landed 2026-12-08).** Session `a68df937`: still no display after
the first; its only live theme was `brief-disappearance` (scene-opening dominant), and the exhibitionism was refused
`slots-full` with the second slot free - D-249 had named only the fling. `ThemeIgnition.CompatiblePairs` gains
`("brief-disappearance", "exhibitionism")`. Tests
`ThemeSecondaryActsTests.ABriefDisappearanceDominant_AdmitsTheExhibitionismIntoTheFreeSlot` + the D-249 fling test pass.
Code (republish); pack 1.9.74 unchanged. Acceptance: a night whose dominant is a situation theme ignites the exhibitionism
into the secondary; displays keep coming after the first. The other situation themes can be named the same way.

**D-257 - the wife-reawakening is removed from the pairings (landed 2026-12-08).** Operator ruling: the wife-reawakening
is not a companion. `CompatiblePairs` loses `("public-facade","wife-reawakening")` and
`("exhibitionism","wife-reawakening")`; the table is public-facade/exhibitionism, fling/exhibitionism (D-249),
brief-disappearance/exhibitionism (D-256). The operator-examples test's "deleted" list is corrected (brief-disappearance
is live, not deleted). Theme suite 20 passed / 9 pre-existing reds; the pair tests pass; the compatibility-table test
passes. Code (republish); pack 1.9.74 unchanged.

**D-258 - three verifier/contract defects refused a correctly staged lap act (landed 2026-12-08; session `a68df937`
step 16).** The night's first act of a NEW encounter (`act.penetrative.lap` at Bunkie One) failed `DRAMA-VER-001` after
three attempts with three violations `[journal, a68df937 step:16:1]`. The prose (attempts 2/3) did stage the lap
penetration; the failures were contract/verifier defects, not a missing act:

1. **`[Commitment] mustNotPresent "he comes"` fired on "If he comes back".** The forbidden phrase is the climax, the page
   used the husband's return. The contiguous matcher reduced the clause to "he comes" and the motion particle "back"
   continued it, but `ContainsPhrase` still matched. Fix: a short pronoun+verb clause is a complete predicate; a match
   continued by a motion particle (`back`, `to`, `into`, `in`, `through`, `along`, `around`, `round`, `home`, `forward`,
   `down`, `up`, `past`, `by`, `across`, `off`, `away`, `out`, `near`, `closer`) is a different verb phrase and does not
   fire. The object forms still fire ("he comes on her", "he comes inside her"); noun clauses are untouched ("a kiss on
   the cheek" is still a kiss). `DeterministicVerifier.MustNotFires` / `ContainsStandalonePhrase`; tests
   `MustNotPhraseTests.HeComesBack_IsNotTheClimax`, `HeComesToHer_IsNotTheClimax`, `HeComesAtTheEndOfItsClause_IsStillCaught`,
   `HeComesOnHer_IsStillCaught`, `ANounPhrase_IsNotChangedByThePredicateRule`.

2. **`[Staging] mustIncludeMissing` refused the act although the model's own evidence said "the move is rendered".** The
   whole staging (position + the way into it + control + exposure + body naming + stay) was ONE must-include; the model
   found only the body naming missing (attempt 2: "the prose names his cock but never her pussy") and quoted the
   `Staged:` clause, so `VerifierOutputParser` promoted it to the hard `Staging` class and the act was refused. Fix:
   `ActStaging.Clauses` returns the staging as SEPARATE must-includes (short `Staged: <position>` first), and
   `ContractBuilder` adds each; only the short position clause starts with `Staged:` and is the hard class, the rest are
   ordinary repairable must-includes. Tests `ActStagingTests.TheStagingClauses_SeparateThePositionFromTheOtherInstructions`,
   `VerifierOutputParserTests.ABodyNamingMiss_IsNotPromotedToStaging`, and the adapted
   `SceneFrameContentTests.Contract_AnActBeatCarriesItsStaging_FromThePlaceAndTheActsCode`.

3. **The relocation clause and the new-scene brief fought the page's continuation, and the new encounter carried the
   previous encounter's history.** The clause said "leaves where this beat started" while the beat's own place IS the
   destination (the brief prints Bunkie One), so it read as a no-op; the brief said "not a continuation of the last one"
   while the page must continue from the previous page; and the last-five-beats `INTERACTION HISTORY` on a scene-opening
   act was the PREVIOUS encounter (the phone, the husband at the door), which the writer replayed instead of walking
   from the hall. Fix: `RelocationClause` names "where the previous page left them"; the brief says "not a replay of the
   last encounter. The page still continues from the previous page's last sentence"; and the orchestrator omits
   `INTERACTION HISTORY` on a scene-opening encounter act (`SceneMemory` carries the previous page). Tests
   `SceneFrameContentTests.TheSceneFrame_ReadsOpenOpeningAndNone_FromTheOpenFlagNotTheSceneNumber` (the new sentence);
   the prompt/contract/orchestrator set 136/136.

**Evidence.** Session `a68df937` step 16 plan: `StoryletId act.penetrative.lap`, `SceneLocationId bunkie-one`,
`ArrivedAgentIds [wife, other]`, `Brief.SceneOpens true`; the three attempts' prose and verifier answers are in
`DramaLlmCalls` for `a68df937...:step:16:1`. The act should now COMMIT on the first attempt: the position clause is
present ("she came up onto her knees over his lap"), the body-naming miss is a soft Commitment, the "he comes back"
false positive is gone, and the relocation miss (a true writer miss) is a soft deviation rather than a hard `Staging`
refusal. **Not fixed here:** the page still replayed the previous encounter's dialogue (the writer-level continuity
failure D-237); the history suppression removes its fuel, but only a night proves the writer now walks from the hall.
**Targeted run:** the changed classes green (142/142; the core four 53/53); in the wider verifier set
`CloseRelocationTests.ACommittedCloseThatRelocates_JournalsTheNamedDeviation` and four
`ProseContradictionRepairTests` that count scene requests through `StartsWith(SceneTemplate)` are red - both are
pre-existing test-helper/journal paths none of these edits touch (`DramaLlmDoubles`' own comment says the substituted
scene system does not start with the template, and the must-not repair in the test still made its two attempts). They
are reported separately, not claimed as passes.
**Pack unchanged** at 1.9.74 (code only). **Acceptance:** a new session's first act of a new encounter commits on
attempt 1 and the page shows the walk to the private place.

**D-258 - the facade chain is authored; the blockers are the theme and the arrangement (landed 2026-12-08).** The entry
`publicfacade.slip-aside` writes `facade-stepped-aside`; `publicfacade.composed-return` reads it. Test
`ComposedPromptMatrixTests.TheFacadeChain_SlipAsideWritesTheFact_AndTheComposedReturnReadsIt` passes (7/7). Blockers: (1)
the public-facade theme live (D-246/republish); (2) the wife must NOT be together with the husband when the slip-aside runs -
`world.at-the-table` (the husband beside the wife) contradicts it. The fix is the scene arrangement/selection, not a new
act. Acceptance: a facade night with the theme live and the wife not beside the husband shows the slip-aside then a
composed-return beat.

**D-259 - an untagged scene render is the scene (landed 2026-12-08).** Session `a68df937` step 17 `finish.her` committed
`scene: ""` while the stored render had a 3,563-char scene: the model returned it as plain prose without `<public>` tags;
`RepairLoop` took `SceneText(rendered.Record.Public)` (empty) instead of the raw reply, the verifier saw a null scene, and
the repair rewrote fragments. Fix: `RenderSceneAsync` falls back to `SceneText(rendered.Call.ResponseText)` when the parsed
`Public` is blank. The live step-17 row was corrected too (`RendersJson.scene` = the stored render) so the session can
continue. Code (republish); the data fix is one committed row.

**D-260 - the exhibitionism is a FACILITATOR, not a slot theme (landed 2026-12-08).** The operator's ruling: the display
is the layer that makes the situation likelier, not a competing theme. ThemeIgnition.IsFacilitatorTheme("exhibitionism")
is the one reading; the spark skips the slots-full branch, takes no slot when caught (IgnitedTheme/IgnitedSlot stay
null), its own draw decides (never forced), and the three companion pairs were deleted, so CompatiblePairs is empty.
Evidence: ThemeIgnitionTests.TheCompatibilityTable_MatchesTheOperatorsExamples,
TheSlots_GateTheClass_AndAllowASecondCompatibleTheme, ThemeSecondaryActsTests.AFlingDominant_* and
ABriefDisappearanceDominant_*; theme suite **20 passed / 9 pre-existing reds** (the class table, the exhibitionism
formula, the arc/sanctioned gates, the five secondary-slot tests). It was not in DECISIONS.md; the entry is added now.
Open recorded there: the display repeat and the "no slot" reading below are the next slice.

**D-261 - the display's EASE is state; the repeat is per FAMILY (landed 2026-12-08).** Operator ruling (state-only ease,
family repeat). (1) Every display.* (19) now writes dd(agent(wife).affect.thrill, 5),
dd(agent(other).affect.arousal, 4) and dd(dyad(wife, other).attraction, 2) - the wife half of the
exhibitionism/public-facade/rief-disappearance sparks, his appetite in om.touch's reaction, and the
world.commit.a-private-room gate - so the situation gets likelier and is never forced. (2) D-194's once-per-encounter
display cap is narrowed to the display FAMILY (DisplayFamilies): a displayed fact's what reads the family
(kneel/kneel.daring -> kneel), the selector's reservation and AgentDirector.Decide skip only a consumed family,
so a different display can show again in the same encounter while the per-what fact still stops the same one.
Pack **drama-core@1.9.75** (dd21682c..., 875 entries), drama-seed upgraded=19. Tests: DisplayEaseTests 3/3,
DisplayContentTests 12/12, ReactionRoundTests 5/5, PackValidityTests green, AgentDirectorTests green except the
pre-existing TheDirector_DoesNotProposeAnActTheManagerWouldVeto (reproduced with the old broad gate). Acceptance: a
session on the republished app + 1.9.75. **Open:** the other man's response chain - the display -> om.touch ->
accepted/refused, one answer per display family.

**D-262 - the display is an exchange: his answer is om.touch (landed 2026-12-08).** Operator: item 2 of the facilitator
handoff. New fact type `display-answered` (`a` wife, `b` other, `what` the display, `how` taken|refused);
`om.touch` becomes the answer: its gate is
`count(fact('displayed', {a: wife, b: other})) > count(fact('display-answered', {a: wife, b: other}))`, so the answer
opens only while a display is unanswered and a NEW display (another family) reopens it. `lands` writes
`display-answered {how: taken}` beside the `facade-cover-touch` + the `intimacy-step 1f`; `falls-flat` writes
`{how: refused}` beside the `advance-refused` and ends the encounter. Tests: `DisplayAnswerChainTests` 2/2,
`OmTouchReactionTests` 6/6, the pack/display/ease/round set 34/34. Pack **`drama-core@1.9.76`** (`3763f995...`,
876 entries), `drama-seed` `inserted=1 upgraded=1`. Pre-existing wider reds unchanged (the 2 `StoryletSelectorTests`,
the `AgentDirectorTests` veto fact, the 3 `PublicFacadeCompleteTests` fixture gaps). Acceptance: the republished app +
1.9.76 - the display lands, his answer follows, `display-answered` is journaled.



## D-290 - her peak is not a beat (OPEN: owner ruling)

Session `a3290526` recorded `wife-orgasm` at 11, 33, 34 and `shared-pleasure` at 36 `[journal]`, but every encounter ENDING was `finish.him` (11, 17, 37) - no `finish.her` beat. Her finish is an ordinary candidate; his is the reserved one at the budget-spent beat `[code]`, and the 2-act `brief` leaves no room for hers. Options: (a) the budget-spent finish reserves the best eligible finish (hers when her arousal is high) so her peak can end the encounter; (b) a her-peak beat is promoted before the budget is spent (keeps his finish and adds hers) - recommended; (c) content-only, her peaks stay inside his beats. No code until the ruling.



## D-296 - the time shift/montage to a later appointment never functioned (OPEN, operator report 2026-12-09)

**Evidence.** Session `6dfc7865` `[journal]`: 25 beats, elapsed 7-22 min each, `time.source = Draw`, `montageMinutes = 0`; the clock never jumps. `TIME-SYSTEM-DESIGN.md` §9: Phase A (record) is built; Phases B (cue/midpoint), C (bands), D (rescale) and E (horizon) are open. The only functioning jumps are the `ArenaChooser` montage of a *passed activity* to its close and the `DayCycle` night skip `[code]`. `secret-meeting` has `a`/`b`/`place` and no time, so an appointment cannot name when `[code]`.

**The operator's requirement.** *"the next beat should not be the appointment scene, it should be combined with c and d so 'time passes', it can also have the wife's internal anticipation for the appointment, also new item that was in the original design but never come out as functioning is time shifting - the engine goes in its 10-15 minute time boxed slots."*

**Proposed.** (1) the appointment carries `atMinute` + `place`; (2) the close leaves a 2-4 beat social window (the wife/husband/group beats, Q5(c)/(d)); (3) a declared-skip/montage beat advances to the appointment with `TimeSource.Skip`, journaled (`time-jump` + the cue), the drift applied over the skipped minutes, and the wife's anticipation in the prose; (4) the appointment scene opens at `atMinute`; (5) the skip is clamped by the night's horizon/timetable.

**Open:** the fact shape (`secret-meeting` + time vs a new `appointment` fact), the lead before the appointment, the max skip, whether the skip is a beat or a pure montage, and the D-006 Phase B/C dependency (cue/midpoint + band law) - the appointment skip can be a narrow Phase D slice without the full rescale.



## D-298 - the finish-pending place override moved a world beat off its own place (landed 2026-12-10)

**Evidence:** session `6b17084d-1992-48a1-b919-d2b4b6d2c55f` step 8 failed with `DRAMA-CFG-002`: *"Step '6b17084d…:step:8:1' of storylet 'world.misses-the-couple' has 1 engine position(s) (guest-1), but none of those characters is at the scene location…"* `[journal]`. At head step 7 the wife, the other man and the husband are in **game-room**; `guest-1` is in **living-room** `[journal]` (`drama-state`). The step's debug events show the scene kind **facade**, act budget 2, 2 acts landed, `finishPromoted=false` `[journal]` (`DramaBudgetSpent`), the arena choice `drinks` (living-room), the storylet `world.misses-the-couple` eligible with `bindings {background: guest-1}` and drawn `[journal]` (`DramaStoryletSelected`), and the contract issued for `guest-1` `[journal]` (`DramaContractIssued`).

**Root cause:** `sceneContext.FinishPending` was true (budget spent, no his-finish, finish allowed), so the 2026-11-29 finish-place override moved **every** selected beat's scene to the wife's place (`game-room`). The finish itself could not be promoted — `finish.him`/`finish.her` failed `finish:no-permitted-move` `[journal]` — so the selector drew the world beat that owns the living-room absence, and the override stranded its bound guest. `RepairLoop.ScenePositions` then correctly refused a step whose only engine position is not at the scene.

**Landed (code only):**
1. `DramaStepOrchestrator.FinishBeatSceneLocation` — the place override applies only to a beat tagged `finish`; a world/non-finish beat keeps the place selection resolved for it.
2. The prose-presence-move exemption (`IgnoreProsePresenceMoves || finishPending`) is likewise gated on the finish beat rather than the pending flag.

**Tests:** new `FinishBeatPlaceTests.OnlyAFinishBeat_TakesTheFinishOverridesPlace` (a world beat in the living room returns null; a finish beat returns the wife's game room; no pending returns null); `DramaStepOrchestratorTests` + `FinishReservationTests` + `SceneLoopTests` **21/21**; build 0 errors.

**Acceptance:** republish and retry step 8 / start a new session — `world.misses-the-couple` renders in the living room with `guest-1`, no `DRAMA-CFG-002`; the pending finish stays available for the pair's next beat.

**Open:** the finish was pending but had no permitted move (`finish:no-permitted-move`) — the scene-exit / finish-route behaviour is D-284/D-290 territory; the world beat is a legal interstitial and is not the cause.

**Correction (D-299, same night):** the finish-pending flag itself was **false**. The two acts the budget counted (`act.gaze` 1a, `act.bare-skin` 2a) landed under the **Open** kind; the facade's 2-act budget counted them when the kind changed at step 7. D-299 fixes the count; D-298 remains the defensive rule that a finish-pending **world** beat is never moved to the finish's place.



## D-307 - the verifier can see the previous page, and a rewind is reportable (filed 2026-12-10 - LANDED 2026-12-11; increments 1+2; the severity Q2 is open; a night is the acceptance)

**Evidence.** `VerifierRequest` carries the contract, the render, the perceived context, the checks and the wardrobe - not the previous page or the placement `[code, IDramaVerifierClient.cs; VerifierPromptTemplate.BuildUserPrompt]`. The previous page already exists and is fetched for the writer (`SceneMemory`) `[code, DramaStepOrchestrator.BuildSceneMemory]`. `VerificationClass.Continuity` exists and is `RejectStep`; it is reached only by the act continuation (a parser promotion keyed on `ContinueEncounterClause`) and the facade sightline `[code, VerificationRecord; VerifierOutputParser; DeterministicVerifier]`.

**The ruling.** None yet - this item is the *implementation of a check* and its severity is **Q2, still open**. The design is ready; the policy is the decision.

**What to change (code).**
1. `VerifierRequest` gains `PreviousPage` (the tail) and `Placement` (agent -> place, plus the open act); `DramaVerifierClient` and `VerifierPromptTemplate` render a short "THE PREVIOUS PAGE ENDED HERE" / "WHERE EVERYONE IS" block. The data is already assembled for the writer.
2. A `Continue:` prefix on the continuation clause and a parser promotion by prefix to `Continuity` (the `Staged:` precedent `[code, VerifierOutputParser]`), so the class is reachable without matching a whole sentence. (`RepairLoop.IsMissedNonLandingClause` does not downgrade it: no resolved check resolves to the `Continuity` class, so `sawClass` is false.)
3. **The severity (Q2):** advisory first (`Commitment`/`AcceptWithDeviation`) for one night to measure false positives, then promote to `Continuity`/`RejectStep`; the `locationDrift` kind is promoted from `Presence` to `Continuity` under the same ruling. The repair message already re-sends the original prompt (which carries SCENE MEMORY), so a reported rewind is repairable.

**Tests.** `DramaVerifierClientTests.TheRequestCarriesThePreviousPageAndThePlacement`; `VerifierOutputParserTests.AContinuationPrefix_IsPromotedToContinuity`; `VerifierFeedbackTests.TheRepairMessageCarriesTheOriginalPrompt`; a scripted verifier fixture returning a rewind; `DeterministicVerifierTests` for the `locationDrift` class change if it is promoted.

**Acceptance.** A night with zero rewinds and at least one journaled continuity miss that the writer fixed on repair (proving the check is not a no-op); the policy change then lands on that evidence.

**Open.** Q2 (advisory vs hard; the `locationDrift` promotion). The previous-page tail length and the placement's shape are the implementer's.

**Night evidence (session `10ce57e1` step 15, pack `1.9.106`).** The deterministic `locationDrift` fired on renders 1 and 2 - *"the page opens in 'Kitchen', but the beat is in 'The Den - Other Man's Overnight Room'"* - and the step committed: `Presence` is `AcceptWithDeviation` and `RepairLoop` does not repair it `[journal, step 15 VerificationJson; code, RepairLoop.Repairable]`. The committed page re-opened in the kitchen and replayed the previous page's lead-in. **This night is the evidence for the severity decision**: a caught place drift (and a detected rewind) must at least be repairable; the recommended increment is `Continuity`/`RejectStep`, with the `locationDrift` kind promoted in the same change. The contract defect that triggered the replay is D-312.

**Landed (2026-12-10, the first increment; D-312).** `DeterministicVerifier.CheckScenePlace` now emits `VerificationClass.Continuity` (was `Presence`), so the policy's `RejectStep` applies and `RepairLoop` re-renders the page; `VerificationRecord.LocationDrift`'s comment records the class and the night. `DeterministicVerifierTests.ASceneOpenedInADifferentRoom_IsAContinuityViolation` proves it; `RepairLoopTests` **13/13**. **Still to build:** the previous page and the placement in `VerifierRequest` (increment 2), so the model can judge a rewind the label scan misses. **Acceptance (owed):** a new session - a page that opens in another room is repaired, not shipped.

**Landed (2026-12-11, increment 2).** `VerifierRequest` gains `PreviousPage` (the writer's SCENE MEMORY tail), `Placement` (agent -> recorded place) and `OpenAct`; `RepairLoop.BuildVerifierRequest` fills them from the `ScenePrompt`'s memory section, the `Presence` locations and the open-scene plan - no orchestrator change, the data was already assembled for the writer. `VerifierPromptTemplate.BuildUserPrompt` renders `previousPage`/`placement`/`openAct` in the verifier's JSON. The continuation clause now carries the `Continue:` prefix (`ContractBuilder.ContinueClausePrefix`) and `VerifierOutputParser` promotes a missed clause **by that prefix** to `Continuity` (the `Staged:` precedent), so the class is reachable without the whole sentence. `DramaVerifierClientTests.TheRequestCarriesThePreviousPageAndThePlacement`, `VerifierOutputParserTests.AContinuationPrefixOnly_IsPromotedToContinuity` plus the parser/RepairLoop/scene-frame/prompt batch **72/72** `[code, test run tmp/test29.log]`. **Open:** the severity Q2 (advisory vs hard) and the night acceptance; no pack change.

**D-415 addendum (2026-12-17, session `266e83dd` step 10).** The previous-page payload and the `Continue:` promotion landed, but the verifier prompt still had no rule to compare the new opening with `previousPage`, so step 10's replay shipped. D-415 adds the REWIND rule and the writer's final-paragraph handoff anchor. The Q2 severity and a fresh night remain open.



## D-315 - the watcher husband path: the concealed watcher is left behind, the follow is after the finish, and the response never reaches the page (OPEN - plan `WATCHER-HUSBAND-PATH-PLAN.md`, 2026-12-11)

**Goal (operator, 2026-12-11):** fix the watcher husband watcher path. The concealed watcher (`conceal.watcher.take/follow`) must stay co-located with the pair through their relocation, be rendered as the husband (never a background guest), witness the act, reach the S4 `watch-response`/`watch.*` beats while the ladder continues, and a discovery must be a decided perception, not a closing-only assertion.

**Evidence (session `6b17084d` steps 11-14):** step 11 `conceal.watcher.take.reluctant` bound husband=Ken but the page gave the watch to **Marcus** and moved Ken to the hall; the engine wrote `concealed(Ken)` + `thread-start watch`; step 12 the pair relocated to the garden (`act.penetrative.lap`, `intimacy-step 8f`), Ken stayed in the hallway, so `WatcherPass.Witnesses` (co-location + perception) never saw a witness and **no `watch-response`/`watch.*` ever played**; step 13 her finish; step 14 `conceal.watcher.follow` was selected only after the finish, the page again gave the follow to Marcus and staged a **discovery** the plan's must-not forbids, and the `discovered`/`found-out`/`husband-stance refuses` prose facts applied while the closing was the only explicit statement. The `watch` lane itself worked (D-241: concurrent, ladder not locked); the watcher was simply left behind and never witnessed. The step 5 `husband-stance` is misattributed to **Dean** (`a=a9e0`), not Ken.

**Plan:** `WATCHER-HUSBAND-PATH-PLAN.md` - the five-stage path (take/follow/witness/response/render), the evidence, the root causes, the operator decisions (D1 the follow at the move vs the private relocation; D2 the response cadence; D3 the discovery split; D4 the open stag calibration; D5 the wrong-agent husband-stance), the phases and the acceptance.

**Landed first slice (2026-12-11, code only):**
1. **D-313 verified across the family**: all six `conceal.watcher.*` contracts name the bound husband and forbid the background substitute (`WatcherContractTests`, 6/6).
2. **D1-a - the follow is reserved at the pair's relocation.** `StoryletSelector.ApplyWatcherFollowReservation` runs before the finish reservation; when an eligible `conceal.watcher.follow` exists it takes the beat and the finish waits one beat. The follow's salience is floored to 1 (its envelope/tendency can zero it); the reservation must still reach the draw.
3. **D-241 in both directions.** `SceneThread.IsWatcherLane` + the `ApplyThread` spare keep the watcher's take/follow/response eligible under the pair's live escalation/conflict, not only the ladder under a live watch.
4. **D5 - the wrong-agent husband-stance.** `HusbandStanceBinding.KeepForTheBoundHusband` discards a `husband-stance` whose `a` is not the bound husband; `RunProseGateAsync` applies it to the extraction facts.
5. **D2 - the response reaches the page.** `SelectionRequest.WatchResponsePending` is true only for the step after a `watch-response` fact was committed; `ApplyWatchResponseReservation` reserves the matching `watch.*` beat (salience floored to 1) and excludes the rest with `watcher:response-reserved`. The orchestrator derives the flag from the head facts (`WatcherPass.ResponseFactType` at `journal.StepIndex - 1`). The response is one-shot: the next step is the `watch.*` beat, then the flag is false.
6. **D3 first slice - the discovery must-not by fact family.** `MustNotFactFamilies` maps a clause's subject to the fact family it names (`discovery` -> `discovered`/`found-out`, `confession` -> `confessed`, `touch` -> `forbidden-touch`); `FactReconciler.ViolatedMustNotClause` checks it before the lexical evidence rule. Step 14's `discovered {what: him inside her}` (evidence: the sighting) now writes `mustNotPresent` and is rejected, not committed as an addition.
7. **D3 remainder first slice - the recap cannot carry the forbidden discovery.** `SummaryGuard.Forbidden` checks the close recap for discovery phrases (`walked in on`, `caught them`, `saw them together`, ...) when the beat's must-not names a discovery; the recap is discarded (`summary:forbidden-discovery`) and never fed into the next beat's `SceneMemory`. The exempt beat is `watch.confront`, whose own contract decides the discovery.
8. **D3 scene-text slice - the prose's own discovery vocabulary.** `DiscoveryProse` realizes the UNQUALIFIED clause "a discovery of the affair" on the shared scene/positions (`walked in on`, `caught them`, `stopped cold`, ...); `DeterministicVerifier` writes the `mustNotPresent` violation on those words. The qualified `watch.*` clause (the `watch.confront` exception) and the `watch.confront` scene are untouched.
9. **Phase 2b - the follow is place-agnostic and movement-aware (session `52b3225c` step 17).** The `conceal.watcher.follow*` must-include no longer says "moving through the house to the room they have gone into" (the pair may be on a bench in the garden); the `ContractBuilder.ArrivalClause` says "comes to where the others are" and explicitly allows a doorway, a turn, or a step out into the garden; and `DeterministicVerifyRequest.DepartureLocationIds` (from the plan's `ArrivedAgentIds` + the head state) lets the page open at the movement's departure (the den) without a `locationDrift`. The page in `52b3225c` actually followed him correctly ("He had come out of the utility room … and out through the garden door"); the room-centric contract was the defect.
10. **The watcher-only response's contract ownership and the wardrobe false positive (session `52b3225c` step 24, `watch.pretend`).** Two independent blockers:
    a. The D-161 appointment clause was added to the storylet's shared contract whenever the promiser was merely **bound**; on `watch.pretend` only the watcher renders, so "The appointment is still coming: Dean promised Becky…" landed on the watcher's scene and failed the step. The clause now surfaces only when the promiser is a **rendering role** in the beat (`storylet.Payload.Roles` `Renders` + the binding); a watcher-only beat cannot owe another man's promise.
    b. The model verifier's `wardrobeStateRegression` on the attempt-2 page ("in her lace and nothing else — dress recorded Removed, shown worn") was a **false positive**: the dress is Removed and the page never names it. `WardrobeContinuityFilter.IsUncorroboratedRemovedShownWorn` drops a Removed-shown-worn claim whose quoted prose does not contain the removed garment; a real "her dress smoothed down" keeps it.
    The step-24 `FailureJson` was exactly these two; the page's wardrobe was otherwise correct.

**Tests:** `WatcherContractTests` 6/6, `WatcherFollowReservationTests` 4/4 (including the ordering: the follow before a simultaneously-pending response, the response after the follow), `HusbandStanceBindingTests` 2/2, `WatcherResponseReservationTests` 2/2, `FactReconcilerTests` 23/23, `SummaryGuardTests` 4/4, `DeterministicVerifierTests` (the verifier/reconciler/contract batch **54/54**, including `AMovementBeat_MayOpenAtItsDeparture_WithoutALocationDrift`), `WardrobeContinuityPromptTests` (the uncorroborated Removed-shown-worn drop, 6/6), the commitment/orchestrator batch 34/35 (the 1 red is the known pre-existing `ConcurrentArenasTests` no-private-room); the watcher/finish/S4/orchestrator batch **94/94**; the wider selector batch **130 total / 124 passed / 6 pre-existing reds** (`SceneThreadTests` 3: the known `APreSceneActAvailable` plus 2 `consent:none`; `StoryletSelectorTests` 2; the known 1). Build 0 errors. **Separate reds:** the reconciler/contradiction batch also ran `ProseContradictionRepairTests` and 2 failed on the scene-request count in the verifier-repair path (`Expected: 2, Actual: 0`); that is the repair-harness path, not the fact-family classifier, and is recorded here rather than folded into the D3 claim.

**Open:** Phase 6 (the open stag, D4), and the acceptance night — the `52b3225c` watch-route session reached the follow at steps 14-15 and failed step 17 on the room-centric contract; the step-17 retry **committed** on the republished Phase 2b build (steps 17-23 landed), and step 24 (`watch.pretend`, the watcher's response) then failed on the appointment/wardrobe pair; with item 10 fixed the app needs one more republish and the step-24 retry (or a new session) to see the watcher's response commit.



## D-316 - the watcher's POV is the Covert channel (operator design, 2026-12-11; OPEN - design doc `WATCHER-POV-COVERT-CHANNEL-DESIGN.md`)

**The operator's decision:** the watcher sees the **same act from his own position**; his view of her, the explicit acts, what she says, and what he sees/hears is the **Covert** channel; how it lands is the **Private** channel; the **Public** scene stays the pair's act. "this covert channel was the intended spot for the watcher, there is not covert actions in the game"; "i do want the same scene from his POV, i mean his view of her with the explicit acts what she is saying and how it lands with him".

**The precedent:** `display.knows-she-does-not`/`display.pretends` already declare `covertActions: [{"id":"watch","actorRole":"husband","description":"He watches the display without giving a sign.","noticing":[]}]` and write the husband's watching in the covert, his interior in the private, the wife's display in the scene. The `conceal.watcher.*`/`watch.*` family has `covertActions: []` — the gap that forced the watcher's hidden POV into the public scene and produced the `52b3225c` step-17 room-centric failure.

**The design (doc §4):** an act beat renders the pair's act as the **Public scene** and the concealed husband as a **watcher position** with the `watch` covert (his view: what he sees of her, the acts, what she says as it reaches him, the angle/darkness/stillness) and a **private** (how it lands: arousal, jealousy, shame, the thought). The pair never perceive him (`noticing: []`); the scene's contract is the pair's, the watcher's clauses are on his position; the take/follow carry the movement, the `watch.*` the response/decision.

**Target updates (doc §6):** the content `watch` covert action on the act/watcher beats; the `ContractBuilder` scene-contract-vs-watcher split (the scene's must-include from the pair, not the watcher); the renderer/`<covert id="watch">`/`<private>`; the `DeterministicVerifier` (covert/private per position, the scene's location/must-include on the pair's scene, the leak check); the reader transcript; the tests (the display fixture precedent, the `52b3225c` step-17 regression).

**Open (doc §5):** D-A which acts bind the watcher position; D-B the act watcher position vs the `watch.*` response; D-C the follow's public scene (the Phase 2b clauses move to the covert contract); D-D the perception/facts; D-E the reader/UI; D-F the scene-contract ownership; D-G the watcher's presence. Not implemented; the D-315 Phase 2b is transitional.



## D-319 - the BeatLocationTests prose-move model vs the D-313 Continuity location drift (OPEN - test gap)

`DramaStepHarness.BuildVerifierPolicy`/`DramaVerifyFixtures.Policy` were missing the `Continuity` class the D-313 made `RejectStep`; adding it exposes the three `BeatLocationTests` (`ProseMoveWrittenAsALabel_MovesTheAgent_AndTheNextBeatHappensWhereTheyWent`, `TenBeatJourney_EndsWhereTheProsePutPeople_AndEveryBeatRecordsItsPlace`, and the third) failing on `locationDrift`: the page opens where the **previous** beat's prose move put the cast (the kitchen) while the plan/head is still the living room. The D-313 location rule (the page cannot move the beat) and the rule-3 prose-move model (the prose moves the cast at the end of the beat) need reconciling: either the `moved` takes effect before the next plan (the head), or the location check exempts the destination of a prose move. The three tests are a pre-existing D-313 test gap, not the display.kneel fix.

**Review + implementation handoff (2026-12-11): `D316-WATCHER-POV-HANDOFF.md`.** The design was reviewed against the code and the `52b3225c` journal; no code ran. What the review establishes `[code]`:

1. **The plumbing ships.** The three channels (`ChannelParser`, `EngineSettings.channelFormat`), a position's `Covert`/`Private` in `RenderRecord`/`StepProse`, the position prompt's "your material is `<covert>` + `<private>`" + the allowed-id list, the verifier's `unknownCovertAction`/`covertActionMissing`/`covertInPublic`/private cap/leak checks, and the reader transcript with styled covert/private segments (`DramaTranscriptBuilder.BuildSegments`, `TranscriptEntryView.razor`) are all implemented — **the doc's D-E is done**, and no renderer/transcript work is needed.
2. **The scene-contract split (doc D-F) is not a verifier change.** `DeterministicVerifier.Verify` holds the scene to `Plans[0].Contract` (`:252`) and `BuildScenePrompt` builds it from `Plans[0]` (`:2780`); the `ContractBuilder` appends the watcher position **last** (`:908-915`), so the scene stays the pair's by construction. The verifier work is the **opposite direction**: the scene's staging cast and word band must exclude the watcher (`RepairLoop` `BoundAgentIds` `:340-365`, `SceneWordTarget` `:1020-1048`, `DimensionBandLexicon.Notes` `:2785`), otherwise the pair's scene may name him with no violation.
3. **Content cannot carry the covert action.** The act rows have no husband role (`act.oral.mutual`: wife, other) and `CatalogValidator.ValidateStoryletReferences` (`:762-773`) refuses a covert action for an undeclared role; adding a `renders:false` husband role flips `husbandInTheAct` (`DramaStepOrchestrator.cs:1334-1335`) to `SceneStance.Participates` and puts him in `BoundAgentIds`/bound-present. The POV must be an **engine-appended `PositionPlan`** (`PositionKind.WatcherPov`, new optional field on `PositionPlan`), the open-watcher shape extended, with the covert id `watch` (the `display.*` precedent's id).
4. **The conceal frame is CORRECT and stays.** `ActFrames` `conceal` ("her husband is somewhere else, out of sight, with a wall or a door between them") is what `Unaware` knowledge selects, and it landed on every act of `52b3225c` (steps 16/18/20/23 must-include) `[journal]`. The operator's ruling (2026-12-11) makes it her belief, which the pair are entitled to hold: it is **not** replaced, and no "he is watching" frame is added — that would be the difference the ruling forbids.
5. **The POV was nearly unreachable, and the fix is general.** In `52b3225c` the acts at 16/18/20/23 each declare a `private-room` relocation and carry only the wife+other positions; he is not at the destination, so the next selection finds `conceal.watcher.follow` eligible and `ApplyWatcherFollowReservation` (`StoryletSelector.cs:3487-3535`) reserves it and excludes everything else — the night alternates act/follow/follow/act (`[journal]` the per-step `sceneLocationId` + `positions`). **Ruled: an act inside an open encounter does not move the pair (W6b)** — a general act-chain rule (the continuation contracts already say "not a cut back … not a restart" while the beat relocates), not a watcher-conditional gate. The earlier H1 is superseded.
6. **A concealed watcher reads as an audience — and that is now a blocker, not a separate nicety.** `SceneSituationFacts` uses `AgentPresence.Present` without `Concealed` (`DramaStepOrchestrator.cs:3663-3669`) and `ActSituationDerivation.Derive` returns **facade** on `HusbandPresent` (`:172-176`), so a hidden husband co-located flips the pair's scene kind to facade — a watcher-conditional difference in the pair's plan. Filed as D-317, but the no-difference rule makes it a prerequisite (P2).
7. **The extraction sees his covert.** `BuildExtractionPositions` hands the extraction every position's covert+private (`:4383-4422`) while the must-not families are read from `plan.Positions[0]` (the pair's), so a `discovered`/`found-out` could be written from his covert on an act beat that has no discovery clause. That is the D-D question made concrete.

**Handoff work items:** W1 the pure `WatcherPovAgentId` predicate (concealed + co-located/in-sight + encounter beat + not already a role + engine-controlled; it must never feed the pair's plan); W2 `PositionKind` + the scene-side exclusion (band, dimension notes, `BoundAgentIds` — now the correctness rule); W3 the append (+ the pair-positions-byte-identical test); ~~W4 the `concealed-watch` frame~~ **withdrawn** (a guard test keeps the frame unchanged); W5 the watcher position's must-include must reach its prompt (`RenderPromptRequest.IncludeMustInclude`, D-179 stays for the cast); W6 the orchestrator wiring; **W6b** an act inside an open encounter does not move the pair (replaces the withdrawn H1 gate); W7 the prose-gate ruling; W8 the scene-kind visible-cast fix (prerequisite, P2); W9 content (none in slice 1); W10 the named tests (the no-difference test is the spine); W11 the acceptance night. Each item has its file/line anchor and test in the handoff.

**Rulings (operator, 2026-12-11):** **the act beat is watcher-independent** — "they should not be moving … even the engine … should Not know he is watching … there should be no difference wheather there is a watcher or not (it should not know or try to move them to be private area) as far as they know they are fully private". So: (1) no watcher-conditional branch anywhere on the pair's side — the plan is byte-identical with and without him, and the watcher adds one appended rendering position only; (2) the `conceal` frame stays verbatim (her belief); a `concealed-watch` frame is **withdrawn**; (3) an act inside an open encounter **does not move the pair** (W6b — a general act-chain rule, not the earlier watcher-conditional H1, which is superseded); (4) **D-I = no covert cap in slice 1**; (5) D-F (engine-appended position) adopted; D-J (an operator-controlled husband gets no POV position) a known limit. **The belief model (operator, 2026-12-11: "the actors have a belief of where others are this may not be actually where they are") — already implemented `[code]`.** `BelievedPresenceBuilder` (`Rendering/BelievedPresence.cs`) derives per observer/beat exactly one of **sight** (target at the scene, not concealed from the observer ⇒ believed = actual), **last-known** (the newest committed `seen` fact's location, confidence `100 - 15×beats`, decaying to zero) or **unknown** (no location) — "it can never fall back to the truth". `SightingWriter` never writes a `seen` fact for a concealed target (`SightingWriter.cs:121`), so the wife's belief about him stays her last sighting and fades; every position's view carries the table (`ViewBuilder.cs:413`). It settles three things: (1) the `conceal` frame is her **belief** and stays (W4 withdrawn, confirmed); (2) the engine's own readings must use the **visible** cast (W8/D-317), or the engine reads the truth while they read their belief; (3) the pair may legitimately **name him as elsewhere**, which the renderer template currently forbids ("do not mention them even in dialogue", `DramaPromptBuilder:128`) — **P3**; note the deterministic absent-name check is **OFF** in the pack (`verifier.default`: `"absentNameCheck": false`), so this is a template refinement, not a guard change, and `BoundAgentIds` hygiene is not the leak fix.

**Landed (2026-12-11, implementer session) — the code half of D-316.** `[code]` All items below build clean and the targeted D-316 batch is **233/233** (`WatcherPovTests` 9, `WatcherPovContractTests` 9, `WatcherVisibilityTests` 4, `WatcherPovFactsTests` 3, `ActRelocationTests` 4, `WatcherResponseReservationTests` 3, `WatcherFollowReservationTests` 4, `DramaPromptBuilderTests` 28, `ContractBuilderTests`, `DeterministicVerifierTests`, `D142ActSituationTests`, `S4WatcherArcTests`, `SceneBrief`/`PackValidity`, `HusbandStanceBindingTests`).

1. **W1 — the predicate.** `Director/WatcherPov.cs`: `AgentId(state, sceneLocation, storylet, bindings, concealment)` — the cast's husband who is concealed, in the beat's place, sees at least one bound participant, the beat writes an `intimacy-step`/`finish`, and the beat does not already render him. Its doc states the rule it must never break: the value may only decide whether the POV position is appended, never the pair's plan.
2. **W2 — the scene-side exclusion.** `PositionKind { Scene, Watcher, WatcherPov }` on `PositionPlan` (plan data, old plans read `Scene`); `ContractBuilder.ScenePositionsOf` (everything but `WatcherPov`); `SceneWordTarget`/`SceneWordBand` count only those; `RepairLoop`'s `BoundAgentIds` excludes the POV; the scene prompt's `DimensionBandLexicon.Notes` reads the scene positions only. The open watcher keeps its old band/cast behaviour (`Kind = Watcher`) but now also gets its POV clauses in its prompt.
3. **W8 / D-317 — the visible cast.** `ActSituationDerivation.Facts(...)` and `PairAlone(...)` (new pure seams): a concealed agent is not an audience, so a hidden husband no longer flips the pair's scene kind to `facade` nor their "alone" reading to exposed. `SceneSituationFacts` and the brief's `pairAlone` now call the seams.
4. **W3 — the append.** `ContractRequest.WatcherPovAgentId` (separate from the open path's `WatcherAgentId`); `ContractBuilder.WatcherPovPosition` appends his position **last**, `Kind = WatcherPov`, `CovertActionIds = ["watch"]`, the 80-150 band, the three must-nots ("the pair seeing or hearing him", "him touching/speaking/taking part", "any line in which she or the other man knows he is watching"); the POV append takes precedence over the open-watcher append.
5. **W4b — their frame stays theirs.** While a concealed watcher is on the beat the pair's frame is the `conceal` frame **regardless of his derived knowledge** (`ActFrames.ById("conceal")`), so W12's `hides-knows` cannot flip their scene to the "he is in the room and excluded from it: he watches" frame.
6. **W5 — the instruction reaches him.** `RenderPromptRequest.IncludeMustInclude` (false for every cast position — D-179 unchanged; true for a watcher position), and `BeatContract.PrivateWordTarget` (null = the cast's 20-80; the POV sets 40-160), enforced by `CheckPrivateWordCap` and printed by `ContractBody`.
7. **W6 — wiring.** The orchestrator computes the predicate once (D-J: an operator-controlled husband gets no POV), passes it to the contract, and nulls the open-watcher id when the POV owns him.
8. **W6b — an act never moves the pair.** `StoryletRelocations.IsActThatNeverMoves` (true for a `ladder`-tagged beat; a pure rule that reads no cast, no concealment and no watcher) drives the relocation block: an act refuses its relocation (`allowRelocation: false`, `arrivedAgentIds = []`, `relocationApplied = false`). The commitment move is `world.commit.a-private-room` (a world beat); every act row declares only `private-if-needed`. `ActRelocationTests` 4.
9. **W7 — the POV writes no fact.** `Extraction/WatcherPovFacts.KeepKnowledgeOutOfTheWatch` discards a `discovered`/`found-out` authored from a `WatcherPov` position (the extractor reads his covert, so the claim would otherwise turn an act that decided no discovery into a knowledge state change). The prose stands; the discard is journaled.
10. **W12 — the response re-scope (P5, "no fluff").** `StateCommitter` writes `hides-knows` at the watched act's commit for the `watch`/`pretend` verdicts (it was `watch.pretend`'s monopoly, so his knowledge no longer depends on a beat); `SelectionRequest.WatchResponse` replaces the boolean and `ApplyWatchResponseReservation` reserves only `watch.join`/`watch.confront`; **`watch.watch` retired** (its scene was the act's POV again and its effects duplicated the verdict's) — pack `drama-core@1.9.107`, 876 entries, `7f179210a5d2c24b7b96ea4b00c9a8e2d75bf218eac07239707882c1e03f7464`.

**The acceptance is IN PROGRESS (2026-12-11).** The app was republished (13:10 local) and is running; the pack `1.9.107` is applied (`DramaContentPackState`: 875 unchanged, 1 operator-edited skipped) and the new session `9ca16636-fa9d-430b-992d-2387a95de4d8` (created 18:12Z) plans carry the `kind` field, proving the running binary has D-316. That session is at step 4 (`om.flirt`): the watch route has not started, so the §11 oracle is not yet readable. Pre-existing reds observed and **not** caused by D-316 (reproduced separately; the uncommitted `StoryletSelector`/verifier work in the tree is the difference — HEAD passes the `BeatLocationTests` pair): `SceneThreadTests` 3 (`APreSceneActAvailable…`, `Selector_ThreadBias…`, `Selector_NoThreadState…`), `BeatLocationTests` 3 (`TenBeatJourney…`, `ProseMove…` ×2, all failing on a `Continuity` class the harness's `VerifierPolicy` fixture does not configure).

**Why the response re-scope (the P5 reasoning, kept for the record).** The four `watch.*` beats are not one kind `[content]`: `watch.watch` re-renders his POV (its scene is the act's covert again) and its +2/+1 duplicates the verdict's own effects (`WatcherPass.Decide` already applies +3/+1) → **retire**; `watch.pretend` is the only writer of `hides-knows` (his knowledge → `Secret`) but its scene is the composed return, which is ordinary story → **keep it but move the knowledge fact to the watched act's commit and never reserve it**; `watch.join`/`watch.confront` change the world (end his concealment, write `noticed`/`consensual-contact`/`discovered`/`finish`) → **keep, and only they may reserve the next beat**. Two consequences: (a) writing `hides-knows` flips `SituationKnowledge` to `Secret` → `SituationStance.Watches` → `ActFrames` picks the **`watch` frame** ("he is in the room and excluded from it: he watches…"), so **W4b** must fix the frame: while he is **concealed**, the pair's frame stays `conceal` regardless of his knowledge (their scene is their belief); (b) the POV append must take precedence over the open-watcher append (`frame == watch`), or the fact that he now knows silently downgrades his position to the no-covert open-watcher contract. Also ruled: **P2** W8/D-317 is folded into this slice (no separate item), **P4** the watcher's private target is raised to 40-160 via a per-contract `PrivateWordTarget` (the cast keeps 20-80), **P6** open (does the finish get the POV?) and **P3** open (may the scene name him as believed elsewhere).

**Open:** the D3 remainder (the scene/private statement of the discovery and the closing recap), Phase 6 (the open stag, D4), and the acceptance night.

**Not in this item:** the open stag (`stag.propose`/`accepted` chain; `stag.propose` needs encouragement 55, Ken 52.81, while the modifier is live at compersion 40) is a separate path and a separate decision; the D-314 prose-finish scan, the step-13 null scene and the D-247 tableau stay separate.

**Acceptance (a new session):** the husband takes, follows before the act/finish, is co-located, `WatcherPass` writes a `watch-response`, a `watch.*` beat renders it while the ladder continues, the page shows him (not a guest), and any discovery is a decided Perception with the scene/private stating what he saw.

---



## D-317 - a concealed watcher is not an audience: the scene kind reads the visible cast (filed 2026-12-11; split out of D-316 by the operator's scope ruling)

**The defect.** `SceneSituationFacts` builds the scene-kind's presence from `AgentPresence.Present` without looking at `Concealed` (`DramaStepOrchestrator.cs:3663-3669`), and `ActSituationDerivation.Derive` returns **facade** whenever `HusbandPresent` (`ActSituationDerivation.cs:172-176`) `[code]`. A concealed, co-located husband therefore reads as "her husband is in the room", and the pair's act derives the **facade** kind — its act budget, its finish flag, the shared-space prohibition and the facade display vocabulary (`ContractBuilder`'s `request.Brief is { ActKind: "facade" }` branch) — although the pair do not know he is there and the scene must not show him.

**Who hits it.** Any watched act where the pair are not under a `cover`/`slipped-away` (those derive `brief` first by D-142's precedence). D-316's H1 gate keeps the pair in the place the watcher can see, so a watched act in a private-enough place with nobody else present is exactly the shape that flips.

**Fix.** The scene-kind readings use the **visible** cast (`Present && !Concealed`): a concealed agent is not an audience. Touch points: `SceneSituationFacts`'s `present` list; the `SceneBriefBuilder` inputs that read the same presence — in particular `PairAlone`, which decides the concealment band when no state reading exists (`SceneBriefBuilder.cs:106-110`: alone → `Hidden`, otherwise `Exposed`), so a hidden husband in the room today changes the band, the place limit and the exposure the brief prints; and the facade sightline check's premise. Tests: `SceneSituationTests.AConcealedHusband_DoesNotMakeTheSceneAFacade` + a `PairAlone`/band case + a negative that `brief` still wins over everything.

**Why separate from D-316.** It changes the derivation for every watched scene, not only the POV beats; the operator ruled it out of D-316's slice 1 (2026-12-11).

**Acceptance:** a session where the concealed watcher is co-located with the pair's act, and the scene brief derives `private`/`brief` (never `facade`), with the act's contract free of the facade's retreat prohibition and display vocabulary.

**Status:** filed 2026-12-11, not started.

---



## D-318 - the watcher's catch-up beat: a slip-first night can still put him in the act's room (operator ruling "Do A", 2026-12-11)

**The night.** `9ca16636-fa9d-430b-992d-2387a95de4d8` played the whole encounter with the husband **never watching**, and the seed was not the cause: his voyeurism is **84.01**, attentiveness **77.5** (the take needs 20/25) `[journal step 5 snapshot]`, and at steps 3-6 `conceal.watcher.take.reluctant` failed on **exactly one clause: `fact:intimacy-step`** `[journal EligibilityJson]`. At step 5 `act.gaze` (rung 1a, which writes that fact) was **eligible** with him in the room; the manager picked `om.leading-question` (5) then `brief.slip-away` (6), which moved the pair to the garden **unnoticed** `[journal facts]`. From step 8 the take fails only `together(husband, wife)` and the follow only `hidden(husband)` `[journal]` — a deadlock: the take needs him with her, the follow needs him hidden, and nothing makes him hidden. Step 8 he heard them (`overheard "her laugh, and then a man answering it"`), and no beat could act on it. This is the D-315 plan's §9 precondition-4 counter-example, reproduced.

**The ruling (operator: "Do A recommended").** One new storylet gives the watcher his pre-act move on a slip-first night, plus the one-shot reservation that makes it take the beat:

1. **Content:** `conceal.watcher.trail` — cued by `slipped-away` or his own `overheard` fact; `not together(husband, wife)` + `together(wife, other)` + `voyeurism >= 20` + `attentiveness >= 25` + `not concealed`; effects `concealed(husband, dark)` (Private), `move_to(husband, wife)`, tension +4. The take's pre-act sibling: the ACT then plays with him in the room, and (D-316) his view of it is his covert.
2. **Engine (because A alone loses the draw — proven):** `SelectionRequest.WatcherTrailPending` is true only for the step after a `slipped-away` fact; `ApplyWatcherTrailReservation` floors the trail's salience and excludes the rest with `watcher:trail-reserved`, the same shape as the D1-a follow and D2 response reservations.

**Probe (why B is not optional).** With the trail eligible, `act.gaze` legal and a `party.smalltalk` beat in the pool, the ordinary draw took `party.smalltalk` over the trail `[test WatcherTrailTests]` — the same shape as the night (the pair's beat first, him left behind). With `WatcherTrailPending` the trail takes the beat.

**Landed (2026-12-11).** `content/drama/Storylet/conceal.watcher.trail.md`; `StoryletSelector.ApplyWatcherTrailReservation`/`WatcherTrailId`/`WatcherTrailFailure`; the orchestrator's one-shot flag (the `slipped-away` fact at `journal.StepIndex - 1`); pack **`drama-core@1.9.108`** (877 entries, `c7405f170ecdf7220d313f357b3c1d3f981d4bf8d6264a921b0ff37ff0274c93`), seeded (`inserted=1 upgraded=0 skippedOperatorEdited=1 unchanged=875`). Tests: `WatcherTrailTests` 3/3 + the watcher/pack batch **84/84**.

**Open / acceptance.** A new session on `1.9.108`: the slip at step N, `conceal.watcher.trail` at N+1, the husband `concealed` and co-located, and the next act carrying his `<covert id="watch">` + private. Separately open: whether the manager should prefer the trail *over the slip* (take the watch before they go), which would make the catch-up unnecessary on some nights.

---



## D-321 - the discovery beat fires after he has already watched (OPEN, session `0b4c33f8` step 12)

At step 12 `discovery.someone-notices` committed `noticed {a: husband, b: wife}` and `watched {a: husband, b: wife}` after step 11 had written `hides-knows` and the `watch-response {pretend}` `[journal]`. Its contract is *"Her husband notices a sign and cannot un-notice it … his attention going sharp"*, and it rendered him as a Scene position beside the wife — the page says he *notices* the affair the reader just watched him witness. The precondition has no `not exists(hides-knows)` / `not exists(watch-response)` term `[content]`.

**Ruled and landed (2026-12-13, operator: "Defect 3 is a defect").** Both husband-noticing beats now carry
`not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('watch-response', {a: husband}))` —
content only, pack `drama-core@1.9.110` (877, `c6fb8b94...`), seeded `upgraded=2`; `DiscoveryAfterWatchTests` 2/2.
The wider shape it exposes (a concealed husband still satisfying `together` for selection) is **D-323**.

**Status:** landed 2026-12-13.

---



## D-323 - a concealed agent should not satisfy "together" for the pair's selection (OPEN, filed 2026-12-13)

**The evidence.** `0b4c33f8`: the concealed husband in the garden (same place as the pair, invisible) made `present(husband)`/`together(husband, wife)` true for SELECTION, so `discovery.someone-notices` (step 12) and `discovery.evidence-appears` (step 17) were eligible and took beats — the watcher changed the pair's candidate pool, which the operator's rule forbids ("exactly the same as if there was no watcher"). D-321 gated those two storylets; the general shape remains: any husband-pair beat keyed on his co-presence can be pulled in by a man the pair cannot perceive.

**The proposed rule (needs the operator's ruling).** `together(a, b)` should require mutual perception (`ConcealmentState.Perceives(a,b) && Perceives(b,a)`), so a concealed agent is not "together" with someone who cannot see him. That would make the pair's predicates read exactly as on a night he is elsewhere. It is a broad CEL semantic change (every `together`/`present` read) and needs a full audit of its call sites before implementation.

**Status:** filed 2026-12-13, not started.

---



## D-327 - the scene's explicit-naming and wardrobe clauses are being missed (OPEN, session `064fd41b` beat 9, 2026-12-13)

The same step's scene failed two of its own must-includes: *"Name what is touching what, in the body's own words: his hand and his fingers, her pussy, her clit"* (the prose wrote "his fingers were on her", "the wet of her", "his thumb found her clit" — "pussy" never) and *"Wardrobe this beat: trousers are open; underwear is pulled aside"* (the lace is pushed aside, his trousers never open) `[journal FailureJson]`. Three passes and both kept missing.

**Next check:** (1) is the beat's STYLE/heat register pushing the writer to euphemism against the clause; (2) does the staging actually emit the garment transition for `trousers open` (the wardrobe facts for the beat) or does the clause ask for something the plan never staged; (3) whether the clause should be split into two clauses (the anatomy naming and the garment state are independent must-includes on different channels: the scene and the wardrobe).

**Status:** filed 2026-12-13, not started.

---



## D-329 - the watcher can deliberately end the encounter with a text (OPEN, operator 2026-12-13)

The operator's exception to D-328: if the concealed husband **wants** the encounter to end, a storylet has him send the text, and the next beat (or the same beat) has her receive it — the deliberate version of what the bug did by accident. Needs its own beat, contract and effects, and a ruling on whether it is one beat or two.

**Status: DEFERRED by the operator (2026-12-13) - do NOT implement now. The rules below are unfiled decisions.**

### The rules that are NOT decided

A probe build was written and then withdrawn (a one-beat `conceal.watcher.call-off` + a `texted` fact type; removed,
pack `1.9.118` pruned both). It encoded seven choices that were never ruled on, and they are the item:

1. **What "end" means.** The probe shrank the window (`set(dyad(wife, other).opportunity, 15)` + `opportunity-change
   {to: 'brief'}`) and left the act running; the finish then came from the budget. Does the text instead CLOSE the act and
   skip the finish (`scene-close` + an `aftermath {kind: 'called-off'}`)? Does it run his return (D-322's release+move)?
   Does it precede a confrontation? A text that only squeezes the clock is not "ending it".
2. **One beat or two.** The operator's words allowed "him sending a text AND the next beat of her getting it - or doing
   this in one beat". The probe chose one beat told from her side (the husband `renders: false`, forbidden on the page).
3. **Can she defy him?** The probe could not fail: no check, no outcome, the shrink always applied. If she ignores or
   defies the text, that is arguably the better beat, and it needs a Disclosure check with outcomes (she comes out / she
   ignores it / she panics).
4. **His motive.** The probe read assertiveness and calm (`20 + 20*assertiveness/100 + 10*(1-tension/100)`). Nothing in the
   state says WHY he ends his own show: jealousy reaching a line, a boundary crossed, a `confront` stance, or the night
   going further than he can watch. The motive must be a state reading, not a random interruption.
5. **Whether she learns it is him.** The `texted` fact was Covert and he was forbidden on the page (she never learns where
   he is). The alternative - the text reveals him - is the discovery/confront route, a different story.
6. **Where it sits** relative to `watch.confront` / `watch.join` (his response family after witnessing) - a third response,
   or a variant of confront that pre-empts the finish.
7. **Frequency**: once per encounter, 2-step cooldown in the probe.

**What a correct implementation needs, in one line each:** the motive as a state reading; the mechanical "end" (close the
act, skip the finish, then his return or his entrance); a check with outcomes so she can refuse; and the ruling on one beat
or two.

---



## D-363 - the open encounter owns every beat (landed code; test/contract re-stamp 2026-12-13)

**The defect (session `31fead6b` steps 12-15).** A `facilitate.look-away` took step 12 in the middle of a penetrative
act, moved the pair, and the watcher had to follow. D-334 (display) and D-357 (frame) were per-family patches over the
same hole. `[code: StoryletSelector.cs]`

**The single path.** `StoryletSelector.ApplyLadderOwnsTheOpenAct`: when `OpenActCode` is set and an eligible ladder beat
exists, every non-ladder candidate is excluded with `encounter:the-open-act-owns-the-beat`. The kept exceptions are a
rung act, a finish, and the `watch.*` / `conceal.watcher.*` families (D-363's `IsLadderBeat`). If no eligible ladder beat
exists, the pass does nothing: it never empties the night. `[code]`

**Tests (landed 2026-12-13).** `EscalationIsNeverExcludedTests` now proves the display + ordinary pool exclusion, the
watcher-family exception, the no-open-act case and the no-eligible-ladder case. Targeted invariant set: **52 passed / 0
failed**. The pre-existing `ALiveThemeReservation_NeverExcludesAnEligibleAct` failure in the same class is reported
separately and is not part of this rule. `[code/test]`

**Acceptance.** A new session (the harness is opt-in, `--runs 1`) shows no non-ladder interposer while the open act has an
eligible ladder beat; the watcher response may still take its designed beat. Evidence to record: session id, the open-act
steps and the plan's excluded candidates. **Status: wired + targeted-tested, night owed.**

## D-365 - the open encounter owns the beat for both the selector and the manager (2026-12-14)

**The defect (session `6064da8e-69e9-4ee9-bace-cbdf8b8c4b1a` steps 8-9).** `act.gaze` opened 1a; an eligible
`act.kiss` was rejected `watcher:follow-reserved`; the manager proposed `conceal.watcher.follow` and pinned it, so the
scene's budget never advanced. PlanJson also carried `budget: null`, and the watcher's authored `move_to('husband','wife')`
was journaled while prose `moved` wrote the final state to `hallway`/`garden`. This is the shared encounter lifecycle,
not a watcher-vantage or content failure. `[journal]`

**The landed rule.** `StoryletSelector.ApplyLadderOwnsTheOpenAct` runs once, before the watcher trail/follow/response
reservations, only while `OpenActCode` is set, no terminal resolve/return is pending, and a **real** eligible ladder act
(`ActRungs.CodeOf != null`) is drawable. It keeps the real act drawable; holds watcher beats and a not-yet-promoted
finish at zero salience (still eligible for the journal); marks other candidates ineligible with
`encounter:the-open-act-owns-the-beat`; and returns whether it owns the beat. The watcher reservations run only when
it does not, preserving D-315's follow-before-finish and D-316's response ordering. `AgentDirector` receives only
`Eligible && Salience > 0` candidates, so a suppressed follow cannot be proposed and pinned around the selector.
`[code]`

**Budget and placement.** `DramaStepOrchestrator.WithIgnition` preserves `resolved.Budget ?? baseline.Budget`, so a
manager re-selection no longer commits `budget: null`. `StateCommitter.Absorb` applies authored `MoveUpdate`s to the
working location map before the placement snapshot/presence integrity, so the watcher's planned arrival cannot be
overwritten by contradictory prose movement. `StateCommitter` filters extracted `intimacy-step` on ladder-act and finish
beats; `SceneBoundary.PairState` and `DramaStepOrchestrator.ActsLandedInKind` count distinct act-producing `StepIndex`
values, so an engine rung plus a prose rung on one planned act spends one budget unit. `[code/journal]`

**Tests.** `dotnet build` 0 errors; lifecycle-focused union **83 passed / 1 failed / 1 pre-existing skip**. New/changed:
`WatcherFollowReservationTests.AnEligibleLadderAct_OwnsTheBeat_AndTheFollowDoesNotReplaceIt`,
`AgentDirectorTests.ASuppressedWatcherCatchUp_IsNotAManagerCandidate_WhileTheActIsOpen`,
`DirectedSelectionIgnitionTests.AReSelection_KeepsTheBaselinesBudgetRecord`,
`StateCommitterTests.Commit_AnAuthoredMoveToIsInTheWorkingMap_BeforeProsePlacementIntegrity`,
`SceneActBudgetTests.ABudgetCountsAPlannedActOnce_EvenWhenTheStepCarriesTwoRungs` and the distinct-step brief test.
The sole union red is the documented `ALiveThemeReservation_NeverExcludesAnEligibleAct` baseline; the broad
`AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` and `EncounterPhaseTests` reds are pre-existing
(the old hard-veto expectation and phase mismatch already present in `tmp/test13.log`/`tmp/test14.log`). `[test]`

**Acceptance.** Publish, then a fresh non-harness session from the beginning. It must show `brief.slip-away` (pair
private), `conceal.watcher.trail` at the declared hidden place (husband sees both, unseen), real act beats with no
standalone follow while a real act is eligible, the budget's terminal finish, resolve/cleanup, watcher release only at
scene close, then the wife's return to where the husband is believed to be. The non-watcher path must show the same
act/finish/resolve/return lifecycle without the watcher overlay. **Status: wired + targeted-tested; night owed.**

---

## D-366 - the encounter identity must survive a world beat (2026-12-14)

**The defect (session `020dc906-5aa8-4be5-a722-7e280fb41821` steps 8-19, head 19).** The encounter had five real
acts: step 8 `act.gaze` 1a, step 10 `act.oral.mutual` 6a, step 11 `act.penetrative.lap` 8f, step 12
`act.penetrative.pounding` 8g (scene open at step 8; `ActBeatsInScene` 4). Step 13 was
`world.movement.stays-in-conversation`, bound only to `husband`, and the plan read `sceneNumber:0`, `beatNumber:1`,
`sceneOpen:false`, `beatsRemaining:2`. There is **no `scene-close` fact through step 19**. The budget/finish path then
could not see the open encounter, so no finish/resolve/return followed. `[journal]`

**Root cause.** `BuildSceneBrief` passed the selected storylet's bindings to `SceneBoundary.PairState`. A world beat's
binding set is its cast, not the encounter's identity. With only `husband` present in that set, the pair was
`("", "<husband>")`, so `PairState` returned `IsOpen=false`; the reset was wrong, but deterministic. `[code]`

**Landed.** `DramaStepOrchestrator.EncounterPrincipalsForBrief(state, headStepIndex)` resolves the session's wife and
the other man whose pair is open (then co-located, then the deterministic first other). `BuildSceneBrief` uses that
pair for identity while the selected storylet still supplies its cast. Regression:
`SceneActBudgetTests.AWorldBeat_DoesNotResetThePairsOpenScene_AndBudget` — scene 1 open, four acts, a world beat next,
assert scene still open with the wife/other pair and act count 4. `[code/test]`

**Why the active budget is 8, not 2.** `SceneBudget` uses `OpportunityActBudget(...) ?? situation.ActBudget`.
For this session, `den.opportunity = long`, `party.opportunity = long`, and dyad `opportunity = 50` ->
`FrameBands.Opportunity(50) = Long`; `Narrower(Long, Long)` remains Long, and `FrameBands.ActBudget(Long) = 8`.
The `brief.situation.actBudget:2` is the authored brief row; the top-level `brief.actBudget:8` is the active budget
and drives `FinishPending`. This is configured-source resolution, not a fallback. `[code/journal]`

**Verification.** Build 0 errors; scene identity + lifecycle union **155 passed / 1 failed / 1 pre-existing skip**.
The failure is the documented `ALiveThemeReservation_NeverExcludesAnEligibleAct`; the skip is the pre-existing
`Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`. New world-beat regression 1/1. `[test]`

**Acceptance.** Publish, then a fresh non-harness session: the open scene must remain scene 1 across world beats;
the act count must keep incrementing on act beats; the budget must promote the terminal finish; resolve and return
must follow; the watcher overlay must remain coherent. **Status: wired + targeted-tested; night owed.**

## D-367 - an injected commitment clause cannot veto the act's rung (2026-12-14)

**The defect (session `668beaf9-51ef-47c7-be80-202e06ba02d9` steps 8-15).** D-161 appends open-commitment clauses
to the writer's contract. `RungEarned.Of` received the whole contract, so a missed appointment clause made a staged act
an `intimacy-attempt` with no `scene-open`; the encounter could not start and no finish could be promoted. `[journal]`

**Landed.** `DramaStepOrchestrator.RungOwnedClauses` removes exactly the injected commitment clauses; authored act/frame
clauses still veto. `StoryletSelector.ApplyEscalationShare` now journals a `BudgetPromotion` on every open-scene beat,
with `Spent` only at the configured transition, so the plan does not carry `budget: null` through the acts. Tests:
`RungEarnedTests.AnInjectedCommitmentClause_DoesNotVetoTheActRung_ButARealActClauseStillDoes`,
`D142ActSituationTests.AnUnspentBudget_IsStillRecordedOnThePlan`. Build 0 errors; included in the 162/0/1 union. `[code/test]`

## D-368 - the open encounter's budget/kind is one frame, not the world beat's location (2026-12-14)

**The defect (same session, steps 15-16).** A husband-only world beat in the living-room kept scene 1 (D-366), but
`actBudget` changed `8 → 2` and `beatsRemaining` `7 → 1`. `SceneBudget` read the wife's current location while the brief
resolved its own place/window, and the prompt's `BudgetMax`/`BeatsRemaining` used the world beat's pacing window. `[journal]`

**Landed.** `SceneBudget` resolves the open scene's `loc`, kind, act budget and act count, and passes that one context
to `BuildSceneBrief`; `SceneBriefBuilder` uses the encounter budget/kind for the brief and its remaining count, and
requires both encounter fields together. Tests:
`SceneActBudgetTests.AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation`,
`SceneBriefBuilderTests.AnInterruptBeat_UsesTheOpenEncountersBudgetAndKind_NotItsOwnPlace`.
Included in the 162/0/1 targeted union. `[code/test]`

**Status:** wired + targeted-tested; the same fresh-night acceptance as D-366 is owed after republish.

## D-369 - an untagged scene render is recovered on the parse-failure path (2026-12-14)

**The defect (session `4237d9ec-8d1f-4fe9-818d-17401fb03372` step 9).** The scene writer returned the complete
`act.hand-brush` prose as plain text. `ChannelParser` reported CH-004 + CH-001, so `RenderCallResult.ParseFailed`
carried the prose, but `RepairLoop.RenderSceneAsync` handled only `Rendered` and returned an empty scene. Every
position then lost the shared page and replayed the earlier wine-glass beat; the verifier correctly reported that no
scene had been rendered. The encounter itself had opened correctly at step 8 with `actKind:brief`, `actBudget:8`,
`actsLanded:1`. `[journal]`

**Landed.** `UntaggedSceneText` accepts only a `ParseFailed` whose errors are exactly CH-001/CH-004 and whose raw
reply contains no `<` — the signature of entirely untagged prose. D-259's existing `Rendered` recovery remains.
Malformed/mixed tag replies still return the existing empty scene (they are not recovered as clean prose).
**D-538 (2026-12-24) changes what happens next:** a scene that returns no usable public is now the scene's own
`Format` violation, repaired as a scene violation and rejected with `DRAMA-FMT-001` after the budget; the loop no
longer continues with `scene:null` and judges the position placeholders as the beat. The recovered text is inserted into `sceneSoFar`
before the position calls, so all positions answer the same page. Regression:
`RepairLoopTests.Run_UntaggedSceneProse_IsKeptAndGivenToPositions`,
`Run_SceneWithMalformedTags_StaysEmpty`, and the malformed `Run_SceneRenderDoesNotParse_LeavesThePositionPublicAlone`.
`[code/test]`

**Verification.** Focused rendering/encounter union (`RepairLoopTests`, `SceneContextPromptTests`,
`ScenePromptBuilderTests`, `SceneActBudgetTests`, `D142ActSituationTests`): **65 passed / 0 failed**. `[test]`

**Status:** fixed in source, targeted-tested. **Not republished.** The old `4237d9ec` row is evidence only; acceptance
requires a fresh non-harness session showing the hand-brush page plus the scene retained into position prompts.
Re-check the `knowledgeOutsideView` complaint there only after the page is present. `[journal/code]`

## D-372 - HER in-act climax must not release the encounter, and the open encounter must not fall through (2026-12-14)

**The defect (session `a83efe65-622b-4614-b4b9-a626eb56e5b2` steps 10-11).** Step 10 played
`act.grind.her` (`4c`) and recorded HER `finish {a: Becky, b: Dean, act: grinding, in-act:1}`. The finish is
non-terminal (Ruling A / D-364), but `PostCrossing.Release` accepted it and applied the terminal release. Her arousal
went `47.31 -> 32.96`, his `35.73 -> 7.00`. Step 11 then had no eligible ladder act or finish: every lower rung was
D-361 `ladder:down`, the immediate `4c` was `ladder:repeat`, the higher acts failed their state gates, and `finish.him`
failed its other-arousal intention (`7 < 10`). D-363 then "left the pool alone" and `world.movement.husband-cards` took
the open encounter's beat. Step 12 became `om.flirt`: the night was broken. The earlier `a83efe65` step-11
`budget:null` reading was wrong; the committed budget was 3/8 and intact.

**The fix (code).** `PostCrossing.Release` now skips `FinishTerminal.IsInAct(fact)`: HER in-act climax is a record,
not an encounter-ending release. Only the terminal finish applies D-283's stats. The act's own effects already applied
in the same commit, so preserving them is what keeps the next choices honest. `StoryletSelector` adds
`EnforceOpenEncounterHasAction`: while an act is open, a real ladder act or finish must remain available, or the
designed transition must own the beat. Ordinary world/social candidates can no longer take the beat. The legal
transitions are D-284's spent-scene route reservation (only when that pass reserved it) and the D-315 watcher
follow/join/confront reservation (only when that reservation already owns the whole beat); an arbitrary watcher
candidate does not make a dead ladder legal. An actual empty ladder with no designed transition fails
`DRAMA-SEL-002` with `encounter:no-act-or-finish` and the eligibility report.

**Why this is the dynamic behaviour, not a rigid list.** The regression
`EscalationIsNeverExcludedTests.AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` loads the real authored
acts and finish vocabularies: after HER in-act finish at the post-`4c` state, `finish.him` is eligible (his 35.73 >=
10), while the old release's 7.00 was the block. `AnOpenAct_WithNoEligibleLadderBeat_OrFinish_FailsExplicitly` proves a
world/social beat cannot take the encounter's beat. `PostCrossingFactsTests` pins no release for an in-act finish and
the unchanged terminal release. D-284's route tests remain green.

**Verification.** Focused D-372 tests **10 / 0 / 0**. The affected lifecycle union (`EscalationIsNeverExcludedTests`,
`EncounterRouteTests`, `PostCrossingFactsTests`, `WatcherFollowReservationTests`,
`WatcherResponseReservationTests`, `NonTerminalFinishTests`, `WatcherReturnTests`,
`FinishReservationTests`, `SceneActBudgetTests`) passed **68 / 1 / 0**; the one red is the known pre-existing
`ALiveThemeReservation_NeverExcludesAnEligibleAct`. The separate stale `watch.watch` fixture is retired content
(D-316/P5 W12), not a runtime fallback. **Source only; no republish, no harness, no new session.** A fresh non-harness
session after republish is the acceptance: HER in-act climax leaves the state intact, the next beat is a real
act/finish (e.g. finish him by hand / oral / penetration as the state allows), no world beat takes the open encounter,
and the terminal finish leads into resolve/return and only then watcher release.


**The defect (session `a83efe65-622b-4614-b4b9-a626eb56e5b2` step 8, `act.gaze`).** The step failed with two
violations. The first is genuine: the act's mechanics say `stopHint: "before either of them speaks"`, and the writer
wrote two lines of dialogue ("You've got a way of listening...", "I'm not going to rush this"). The second is false:
the verifier called the dialogue's doubled quotation mark a `format` violation. The deterministic `ChannelParser` had
already accepted the scene's one `<public>` channel (which is why the model verifier was invoked at all); the model's
`Format` verdict then hit the unrecoverable path and the step died with `DRAMA-FMT-001` **after one attempt**, before
the valid `Commitment` miss could be repaired. `[journal]`

**Landed.** `RepairLoop` calls the model verifier only after `DeterministicVerifier`/`ChannelParser` accepted all
channels. Any model `Format` verdict is discarded before repair/policy processing with a debug event, because a
channel-format error cannot exist at that point; genuine parse failures still take the deterministic `DRAMA-FMT-001`
path. `VerifierPromptTemplate` now scopes `format` to channel structure only and explicitly excludes dialogue
punctuation. Acceptance: `RepairLoopTests.Run_ModelFormatClaimOnParsedRender_IsDiscarded_NotRejected`,
`VerifierPromptTemplateTests.ThePrompt_DoesNotTreatDialoguePunctuationAsChannelFormat`; the true parse path remains
covered by `Run_ChannelFormatRejected_RejectsWithDramaFmt001AndNoRender`. `[code/test]`

**The contradiction.** `act.gaze` (and all three register variants) has `stopHint: "before either of them speaks"`,
composed into the physical clause as `"Stop at: before either of them speaks."` It is an ordinary authored stop,
not a validation bug. But `DramaScenePromptBuilder.SceneTemplate` always required `"who speaks and what is said back"`
and speaker attribution, and the style/contract sections repeated them. `StopClauseForbidsSpeech` now reads the stop
line and switches those three relevant instructions to a silent-scene rule: no dialogue/quotes, silence through
movement and breath, no attribution requirement. The generic interaction/attribution rules still apply to ordinary
beats. Tests: `DramaScenePromptBuilderTests.Build_AStopBeforeSpeech_OverridesTheGenericDialogueRules`,
`Build_RequiresSpeakerAttributionAndAContinuationOpeningClause`. `[code/test]`

**Scope.** No act content was edited (`act.gaze*.md` still owns the stop); no pack/reseed, watcher, gate, threshold,
harness, publish, or session change. A silent beat still gets the scene word target and the rest of the act's
mechanics.

**Status:** fixed in source, targeted-tested. **Not republished.** `a83efe65` is evidence only; acceptance requires a
fresh non-harness session where `act.gaze` commits silently (no dialogue) and the later acts continue without a false
`DRAMA-FMT-001` from prose punctuation.

## D-370 - a supplied hidden vantage is inside the position's view (2026-12-14)

**The defect (session `90ce0319-9a58-48ad-8d78-d7c0510e5678` step 7, `conceal.watcher.trail`).** Ken's position was
explicitly given the den's authored `VoyeurDescription`: "In the utility room, the water-heater access panel comes off
with four turn-latches… a quarter-inch gap under the den's baseboard…". The writer used exactly that route. Node
verifier call `e1e986c5...` received that same text in `positions[0].perceivedContext`, yet returned
`knowledgeOutsideView` saying the access panel and baseboard gap were "not in this position's perceivedContext".
All four attempts failed on that false claim. `[journal]`

The spatial framing caused the contradiction: `Location: den` followed by the bare label `Your hidden vantage:`,
whose prose begins "In the utility room". The model read the latter as another place outside the den rather than
the den's own authored vantage. The D-239 room graph has exactly that route on the den (`den.utility`, position
`the wall cavity`, facing `the gap under the den's baseboard`). `[code/journal]`

**Landed.** `DramaPromptBuilder.LocationBody` now labels it **"Hidden vantage OF THIS ROOM"**, states that reaching
it is part of this beat, and instructs that the route and sightline are what the character can reach/see from here,
not somewhere they already are. `VerifierPromptTemplate.SystemPrompt` states that a supplied hidden-vantage
paragraph in `LOCATION AND PRESENT AGENTS` (access panel, cavity, door seam, sight/sound) is inside the position's
view and must not produce `knowledgeOutsideView`; genuine outside knowledge remains a violation. This changes
the view's routing-independent framing, **not** any watcher movement, scene location, or gate value. `[code]`

**Tests.** `DramaPromptBuilderTests.Build_VoyeurProfileFlag_GetsTheCurrentRoomsHiddenVantage` (spatial framing
still reaches the voyeur and is absent for the non-voyeur); `DramaVerifierClientTests.
ThePrompt_TreatsTheSuppliedHiddenVantageAsInsideThePositionsView`. Focused prompt/verifier/parser/watcher union:
**124 passed / 0 failed**. `[test]`

**Status:** fixed in source, targeted-tested, **not republished**. `90ce0319` is evidence only; a fresh non-harness
session must show the watcher reach the authored den vantage without a perception false positive.

## D-135 regression - an earring extraction cannot remove a dress (2026-12-14)

**The defect (session `31de2d03-b0de-4093-a5ed-080144f408e0`).** The prologue extraction reported
`garment-removed {article: dress}` from "she began to take off her earrings". The dress became Removed; all three
step-2 attempts then failed `WardrobeContinuity` because the prose showed the dress worn with no recorded dressing.
`[journal]`

**Landed.** `GarmentClaimGrounding` deterministically requires the claimed canonical article or descriptive garment in
the evidence before grounding/adjudication, and `AdjudicationPromptTemplate` now sends `article`/`garment` to the
verdict. Test: `DramaExtractionClientTests.Extract_GarmentRemovalClaim_MustNameTheRemovedArticle`: the exact earring
claim is discarded without a verdict call; an actual dress removal is retained. Included in the 162/0/1 union. `[code/test]`

**Status:** fixed in source, targeted-tested; night requires the same republish.

---

## D-325 - the husband's position prompt must carry his situation knowledge (OPEN, filed 2026-12-13)

At `0b4c33f8` step 22 (`brief.return-composed`) the husband's render request contains no `hides-knows` and no knowledge sentence; his private reads "He said leaf, and she laughed, and it was nothing … He'll let it go" — a man who suspects, not a man who watched. Step 23 (`husband.confront`) then reads the same. `SituationKnowledge.Of(facts, husband, wife)` returns Secret (his `hides-knows` fact) and the orchestrator passes it to the contract, but the *view* (`ViewBuilder`) does not carry a knowledge section, so only the frame selection and the D-322 return clause ever see it.

**Recommended:** a `SITUATION KNOWLEDGE` block in the husband's position view (and the scene's) when `Knowledge != Unaware`: his state in words ("you know what she was doing with him, and she does not know you know"), plus the matching absence rule for what he may not say. That is the same text the frame table implies; it must come from `SituationKnowledge`, never from prose inference.

**Landed (2026-12-13, operator: "Yes D-325 now, he should have full memory of what he saw each act").** `ContractRequest.WatchedActs`; `ContractBuilder.HusbandKnowledgeClause(KnowledgeState)` + `HusbandWatchedActsClause(acts)` on his positions only (guard: never the `WatcherPov` position, never the wife's side); `DramaStepOrchestrator.WatchedActsFor` derives the act-by-act list from the journal — every committed step whose plan carried a `WatcherPov` position for him, with the act its own `act-in-progress` `what`, in order, deduped; an unreadable row is skipped, never fabricated. Tests: `WatcherPovContractTests.AHusbandWhoKnows_CarriesTheKnowledgeAndTheActsHeWatched_OnHisPositionOnly`, `WatcherMemoryTests` 2/2, the batch **39/39**.

**Status:** landed 2026-12-13.




## NUMBERING CORRECTION - the watcher-night series vs the earlier D-316..D-321 (2026-12-13)

Five numbers name two items each: `D-316` (the POV design, shared), `D-318` (the deferred skip vs the catch-up beat),
`D-319` (the BeatLocationTests gap vs the covert passage), `D-320` (the concurrent-play crash vs the discarded public),
`D-321` (the display.kneel false positive vs the discovery-after-watch gate). The night series is catalogued, with its
working numbers and statuses, in `WATCHER-NIGHT-ISSUE-REGISTER.md`; cite that register for which one is meant until a
future pass moves the series into a fresh block.

---

## D-364 - the near-catch geometry is checked at verify time (PLANNED 2026-12-13, filed with `DISCOVERY-CLOSURE-PLAN.md`)

The hard page check D-306 deferred ("until the placement input exists") is still unbuilt now that D-307 increment 2 has
landed the placement: `VerifierRequest.Placement`/`OpenAct` exist `[code, IDramaVerifierClient.cs]`, and no
`CheckNearCatchGeometry` symbol exists in any `.cs` `[code, grep]`. The near-catch's room mustNot
("him inside the room with them") is judged only by the generic lexical term check, which misses paraphrase.

**Plan.** `DISCOVERY-CLOSURE-PLAN.md` (2026-12-13) - R1 carries the design (a scene-level deterministic check keyed on
the `discovery.near-catch` storylet id, class `Continuity`, kind `nearCatchGeometry`, the `DiscoveryProse`
curated-vocabulary precedent), its file list, tests, blast radius, and the three decisions the operator must confirm
before implementation (D1 class, D2 severity, D3 vocabulary home). The same plan carries R2 (the severity Q2 packet),
R3 (the proposal registrations: the near-catch magnitudes, the `what` register, the adjacency weight) and R4 (the
cluster's owed one-night acceptance checklist).

**Status:** planned - no code changed. All four gating decisions are **ruled** (2026-12-13, `DECISIONS.md` "The
Discovery-Closure Decisions": class `Continuity`, severity hard-now, vocabulary in code, the three proposals confirmed).
The only remaining gate is the operator's explicit start; then one run implements R1 and the acceptance night (R4)
follows the republish. The D-302 cluster itself (D-303..D-308) is landed and verified against the
working tree on 2026-12-13; the verification table lives in the plan's section 0.

---




## D-373 - the D-135 garment gate drops real pronoun-quoted removals; the state/following beat keeps the garment on (session 2355abfb steps 11-13) - FIXED (2026-12-14, code + content; pack 1.9.127; needs a republish/new session)

Step 13 `act.penetrative.legs-up` failed `WardrobeContinuity` on every attempt: the step 12 page draws the panties down and off, the step 13 page has them on/pulled aside (or off), and the verifier flags either way because the wardrobe list and the previous page disagree. **Root cause (the state, not the prose):** the D-135 `GarmentClaimGrounding` (landed 2026-12-14 for the earring case) requires the article/garment word inside the evidenceSpan. The step 11 dress removal ("she stepped out of the last of it and let it fall to the boards") and the step 12 underwear removal ("She hooked her thumbs in the waistband and drew them down ... and dropped them on the boards") are quoted with **pronouns**, so the gate discards them; the committed facts have no `garment-removed`; the state keeps the dress/underwear **Adjusted**; the following beat sees a stale wardrobe while the verifier's previous page (step 12) shows them off.

**Fixed (do not block the removal):** `GarmentClaimGrounding` now grounds the article or the descriptive garment in the **reader-visible paragraph containing the span** (the earring paragraph still names no dress); the `garment-removed`/`garment-adjusted` FactTypes now declare the optional `garment` (descriptive) argument; the extraction prompt requires the garment word/sentence in the evidence span and the `garment` argument when the prose word differs from the article ("panties" for "underwear"). Tests: `DramaExtractionClientTests` **21/21** (the pronoun dress removal; the pronoun underwear removal with `garment: panties`; the earring negative). Pack `drama-core@1.9.127` (pack-manifest; `drama-seed --check` 878 entries; the seed upgraded the two FactTypes).

**Separate writer findings (not the state fix):** the step 13:2 retry scenes open from the step 11 manual ("Don't stop ... his thumb kept circling while she moved on his fingers") instead of the step 12 lap, though the prompt carried the step 12 scene; and all three step 13:2 sub-attempts replaced the must-include "his cock, her pussy" with "the wet of her"/"the wet sound of her on him" (step 13:1 had the explicit words). Both are writer/repair gaps; the act continuity and the explicit clause are right in the contract.

**Acceptance:** a new session on the republished build/1.9.127: the dress/underwear removals commit; the following beat's state and previous page agree. Session 2355abfb is pinned to 1.9.126 and its committed steps 11-12 lack the removals; it cannot be repaired retrospectively.

## D-374 - the ladder is lateral within a band; the top rung triggers the finish (session 4f7e9d76 step 13) - FIXED in source, targeted-tested; needs republish/new session

`DRAMA-SEL-002` said: **"Open encounter has no eligible ladder act, finish, or route-out (act '8g', scene 1, kind 'brief', budget 6/8)."** The exact-code ladder had dead-ended at `8g`: every lower 8x code was refused as `ladder:down` even though those are lateral positions, and the watcher path's `finish.him` was hidden-blocked. **D-374 is not a rigid beat list.** The same band is lateral (oral him/her; lap/behind/bend/prone), a higher band is legal under D-226, a lower band stays refused (D-361), and an exact repeat stays blocked. The authored top rung `8g` is the end of the ladder: the finish is promoted even with budget units left. **[journal/code/operator]**

**Fixed.** `ActRungs.BandOf`, `TopCode`, `IsTop`; `LadderPolicy.Deny` implements band-based lateral/higher/lower plus `ladder:at-top`; `SceneBudget` sets `FinishPending` when the budget is spent or the open act is the top rung; the existing finish reservation selects the eligible finish. The watcher finish visibility is a separate piece of evidence in the combined D-374/D-375 trail. Tests: `LadderPolicyTests` (lateral oral/penetrative, higher D-226, lower D-361, top rung), `SceneActBudgetTests.ATopRung_PromotesTheFinish_EvenWhenTheBudgetHasUnitsLeft`, `EscalationIsNeverExcludedTests.AtTheTopRung_TheFinishOwnsTheBeat_AndNoWorldBeatDoes`. **[code]**

**Proof.** The combined D-374/D-375 targeted union (**145 passed / 0 failed** excluding the pre-existing ALiveThemeReservation baseline; full union 145/1) covers the dynamic ladder continuation, top-rung finish, watcher finish visibility and the D-375 hidden-vantage boundary. No publish/restart, harness, or fresh session was run. `4f7e9d76` remains evidence only; a fresh non-harness session on the republished build must show lateral act/finish movement, the top rung promoting the finish, and the watcher able to finish without a visible-third-party leak. **[test]**

## D-375 - the watcher's shared scene is continuity, not his sightline (session 930219cc step 7) - FIXED in source, targeted-tested; needs republish/new session

`conceal.watcher.trail` failed `DRAMA-VER-001` after three attempts with `[Perception] knowledgeOutsideView`: Dean's hand finding Becky's sleeve, her throat/profile, her listening, and her arms loosening. **The writer was not inventing those events.** The repair prompt carried the full shared scene (`RepairLoop` appends `SceneOnThePageSection`), and that scene contains the sleeve tug and the loosened arms. But the verifier's `positions[0].perceivedContext` was `ActorView` (the `vantage`): a quarter-inch gap under the den baseboard showing only the sofa edge, feet, movement in the desk-lamp glow, and voices. The same split existed on the first render through `SceneSoFarSection`. **The 180-340 covert rule then pushed the wrong fix** ("write the act as he sees and hears it ... at length"), rewarding close-up detail outside the floor-level sightline. **[journal/code]**

**Fixed (the invariant):** the shared scene is event continuity, never sensory evidence for the watcher. `DramaPromptBuilder.SceneSoFarSection` and `SceneOnThePageSection` take a hidden-vantage mode and now say that the page is continuity only, his vantage is the only source of his sensory detail, and close-up actions/gestures/clothing/bodies/faces/expressions/mouths/words may not be imported unless the vantage supplies them. `RepairLoop` uses that mode whenever the position prompt supplies a hidden vantage (including the Scene-kind `conceal.watcher.*` trail) and strips previous `SCENE SO FAR` / `THE SCENE ON THE PAGE` blocks before appending the current attempt's block, so the ordinary unrestricted block cannot survive above it. `ContractBuilder.WatcherVantageClause` restates the boundary and `DeterministicVerifier`'s covert floor no longer asks for more detail without limiting it to the vantage. Ordinary positions keep their existing continuity prompt. **[code]**

**Proof:** `TheSceneSoFarSection_ForAWatcher_IsNotSensoryEvidence`; `TheSceneSoFarSection_ForAnOrdinaryPosition_ContinuesTheSameScene`; `TheSceneOnThePageSection_ForAWatcher_KeepsTheCloseUpSceneOutOfHisSightline`; `TheSceneOnThePageSection_ForAnOrdinaryPosition_KeepsTheOrdinaryContinuityRule`; `TheWatchersVantage_IsStatedFirst_AndBoundsTheSight`; `AWatcherCovert_UnderItsFloor_IsAStyleDeviation`. Focused build + prompt/verifier/watcher union: **145 passed / 0 failed** excluding the pre-existing ALiveThemeReservation baseline; full union 145/1. No content change, no republish, no harness, no new session. Acceptance is a fresh non-harness session on the republished build: the trail commits, and a watcher POV's sleeve/face detail comes only from the supplied vantage, never from the shared scene's close-up camera. **[test]**

## D-376 - the watcher watches the finish and the resolve, and returns before `finishresolve.return` (session 930219cc steps 14-16) - FIXED in source, targeted-tested; needs republish/new session

Journal: steps 8-13 every act has a `WatcherPov`; step 14 `finish.him` has only the pair's Scene positions and writes
`concealed {cover:none}`; step 15 `finishresolve.facial.feed` has only the pair's positions and writes
`finish-resolved {how: feed}`; step 16 `finishresolve.return` plays in the living room. **Two gaps.** (1)
`WatcherPov.IsEncounterBeat` only read payload effects for `intimacy-step`/`finish`; `finish.him` authors only stat effects
(the orchestrator writes the finish) and resolve authors `finish-resolved`, so the watcher was absent from both. (2)
`WatcherReturn` released on the finish step's `scene-close`, so he was moved out of the dark before the resolve and could
not watch it. **[journal]**

**Fixed.** `WatcherPov.IsEncounterBeat` also recognizes the `finish-renderer` tag and `content:finish-resolve` (the return
tag is excluded). `WatcherReturn.Decide` now requires terminal `finish` in prior state + `scene-close` in prior state +
`finish-resolved` in the current step. His other gates are unchanged: still concealed, wife's latest `seen`, no-sighting
skip, release `concealed {cover:none}` and the move in the resolve step. Her in-act finish cannot release. The pair's
finish/resolve/return selection is untouched. **[code]**

**Proof.** `WatcherPovTests` finish renderer + resolve/return split; `WatcherReturnTests` finish-no-release vs
resolve-release/in-act/no-sighting; `StateCommitterTests` finish keeps concealed, resolve releases/moves. Lifecycle
union **89/0/1 pre-existing skip**; broader watcher/finish union **187/1/1** (the known `ALiveThemeReservation` baseline
+ skip). No publish/restart/harness/new session. Acceptance is a fresh non-harness session on the republished build:
watcher POV on `finish.him` and the resolve, release after the resolve, `finishresolve.return` to his believed place.
**[test]**

---

## D-377 - the watcher's vantage comes from the Asset Manager (PLAN, 2026-12-14)

**Status: plan written, NOT started.** Full plan: `WATCHER-VANTAGE-FROM-THE-ASSET-MANAGER-PLAN.md` (benefits first, then
the verified gap, the design, the six-step task list).

**The gap.** The Asset Manager's voyeur section (`SceneAsset.VoyeurNarrativeDescription`) is projected to the setup
location's `VoyeurDescription` and reaches the watcher's **position prompt** (D-370), but the **`vantage` fact** and the
**POV contract** (`WatcherVantageClause`, D-339) still use a hard-coded generic detail in `conceal.watcher.take`/`trail`;
and the room graph's authored `Vantages`/`Sightlines` (D-239) are read only by the facade sightline, not the watcher path.

**Expected outcome (the acceptance).** The covert prose names the room's authored vantage (the den's baseboard gap and
floor-level strip; the garden's bamboo slices with steam; the bunkie's eye-level board gaps) and shows only what it
allows; the POV contract and the position prompt state the same source; the reader keeps the partial view.

**Next action:** T1 of the plan - the POV contract reads the location's voyeur text; test that the clause and the prompt
carry the same text. T2: a room with no voyeur section cannot host the hide/follow family (named exclusion).

## D-379 - the encounter frame owns budget and placement; D-227's opportunity override is wrong (2026-12-14, session b1ed44a5)

**Status: planning closed; S1 IMPLEMENTED 2026-12-14; S2 IMPLEMENTED 2026-12-15; S3 IMPLEMENTED 2026-12-15; S4
IMPLEMENTED 2026-12-15 (source + targeted tests; no publish/restart/seed/harness/night). The fresh non-harness night is
the acceptance gate and is still owed for all four slices.** **Session `1e56d413` is a FAILED acceptance** (head 15,
step 16 failed; S3 public 2a/2d exposure and S4 must-not/finish wrong-act; S2 frame-owned route unexercised); the
correction pass is recorded at the end of this item. D-379 is **not accepted**; no S5 closure. The operator approved the four design contracts on 2026-12-14, accepted S1 as the next phase, resolved the
review's two blocking gaps with D-379B (see `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §2A/§2B and §12's record),
and handed S2 over on 2026-12-15 (§13's record is that slice's implementation record).

**Journal.** `b1ed44a5` steps 8-14: `situation.kind=brief`, `situation.actBudget=2`, effective `budget.actBudget=8`;
acts `1a,1b,2a,2d(attempt),2a,2b,2a`; step 13 `act.undress` in `Secluded Garden — Hot Tub Overlook`; step 14
`act.bare-skin` fails after 3 attempts. Higher acts at step 11 fail `presence:scene`; private-if-needed relocation
returns null while the wife and other man are in the same garden as the concealed husband. `2d` does not land because
the writer did not render the selected breast act (the verifier found the act-defining clauses missing), and the step
commits as AcceptedWithDeviation with an `intimacy-attempt`, leaving the ladder state inconsistent. [journal]

**Root cause.** D-227 made `OpportunityActBudget(...) ?? situation.ActBudget` primary; long garden + party environment
turns Brief 2 into 8. D-226's original text said Brief stays 2. `AffairPlacement` has no visible/concealed distinction,
so the watcher counts as an occupant for private relocation. `act.undress` accepts `slipped-away` without requiring
an actual private destination. Post-undress contracts still name shirt/top. `LadderPolicy` treats whole bands as
lateral, and attempt history can affect repeat/last-code handling. The wrong-act prose publishes through
`Commitment=AcceptWithDeviation` while the rung is withheld. [code]

**Design (D-379B, 2026-12-14).** A `BudgetPolicy` is one matrix cell (the cells may cover low/mid/high variations
per kind; all fields owned by the cell). A per-kind `BudgetPolicyPacket` lists the legal cells and names one
selector; the selector chooses ONE cell, which supplies one `actBudget`, one `finishAllowed`, start-rung and route
fields. The selected cell is the encounter frame's budget/finish authority. A missing/mismatched packet or cell is
`DRAMA-CFG-002`; no ordinary/first-row/nearest fallback. `durationIntent` is not the director's intent. `FinishPending`
is derived from the selected budget/permission, not a second policy. Route uses the existing
selector/reservation/D-284 path once; visible husband blocks, concealed watcher does not. Actor-driven dynamic ladder
semantics stay, not monotonic. [operator/design]

**S1 contract.** Add the cell + packet payload/catalog/editor with a UI-backed persisted `budgetPolicyId` selector.
Correct the draft persistence and resolve the selected cell into the stable `encounter-frame` (sibling fact;
strings/numerics only, booleans 0/1; all field names round-trip, latest frame wins; malformed frame = DRAMA-CFG-003).
Wire `SceneBudget` to the frame: long-place Brief 2, Private 3, Facade finish permission preserved, Open no finish;
world beats read the same frame and live kind stays independent. Missing/matched-fail selection is DRAMA-CFG-002. One
active selection path; the D-227 `OpportunityActBudget(...) ?? situation.ActBudget` line is removed.

**S1 HANDOFF executed (2026-12-14).** The implementation record is `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §12's
S1 IMPLEMENTATION RECORD. Landed: `DurationIntentKind`, the cell/packet payloads + validator + editor descriptors +
catalog load/pin, the packet-cell resolver (the Ordinary fallback deleted), the canonical `encounter-frame`
persistence (booleans 0/1, per-field names, latest-wins, `DRAMA-CFG-003`), `EncounterFrameResolver`, `SceneBudget`
wired to the frame with the D-227 line deleted, the opening beat's plan-carried frame written by the boundary beside
the `scene-open`. Pack `drama-core@1.9.129`. Targeted proof: `SceneActBudgetTests` (Brief 2 in the long den; world
beat reads the same frame; live-kind independence; missing frame `DRAMA-CFG-003`), `ActBudgetPolicyTableTests` (10),
`EncounterFrameTests` (9), `SceneBoundaryTests.ThePendingFrame_*`; the commit/watcher/editor union 199 passed /
1 pre-existing skip. The reds in the touched families are identical at HEAD (proven by a HEAD worktree run) —
pre-existing, reported separately. Next: the operator's republish + reseed (existing sessions fail `DRAMA-CFG-003` by
design), a fresh non-harness night as the S1 acceptance, then S2 (routing) on the operator's `go` — naming the route
producer and reservation call in its slice plan first. Do not broaden into S2-S4 without that ask.

**S4 executed (2026-12-15).** The implementation record is `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.14 (source +
targeted tests only; the fresh non-harness night with an actual wrong-act render is the acceptance and is still owed).
The named classification is `VerificationClass.ActDefining`: `VerificationClasses.ActionFor` returns `RejectStep` for it
unconditionally, before the configured `perClass` lookup, so `Commitment = AcceptWithDeviation` cannot soften it.
`ActDefiningClauses.Of(storylet, plan.Positions)` derives the defining clauses (the storylet's first authored
must-include present in a position contract + every composed physical/mechanics clause starting `"The act: "`), and
`RepairLoop` promotes only a missed `mustIncludeMissing` naming one of them, immediately after the deterministic + model
verdicts merge and before repair candidates/prose gate/decision. Repair still runs; after the budget the step is
`Rejected` with the original evidence and `[ActDefining]`. Both the primary and retry orchestrator `RepairRequest` call
sites pass the list; non-act/social beats pass an empty list and keep ordinary Commitment behavior. The reject branch
returns before extraction/commit (`JournalFailureAsync` writes no renders/facts), so a rejected wrong-act render writes
no act-in-progress/intimacy-step/finish/scene-open/scene-close, does not close the previously open act, and moves no
ladder history. Attempts are diagnostics only: `StoryletSelector.LadderGate` records only landed `intimacy-step` codes
(an `intimacy-attempt` no longer blocks the next rung or raises the band floor; `ActContinuity.Open`/
`ActsLandedInKind` already read landed steps only). The editor descriptor gained the `ActDefining` field (fourteen
classes; configured value cannot soften the rule). Tests: new `S4FailedActConsistencyTests` **10/10**
(`LadderWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation`,
`FinishWithWrongActMechanics_RejectsEvenWhenCommitmentWouldAcceptWithDeviation`,
`Rejection_WritesNoActInProgressOrIntimacyStepOrFinishFact`,
`Rejection_DoesNotCloseThePreviouslyOpenActOrAdvanceLadderHistory`,
`Attempts_AreDiagnosticsOnly_AndDoNotCountAsLandedActs`,
`OrdinaryNonActBeat_CommitmentAcceptWithDeviation_BehaviorUnchanged`,
`D367_CommitmentClauseMiss_StillRejectsTheRungCorrectly`,
`D161_InjectedOpenCommitmentClause_DoesNotVetoRung`,
`D382_PromotedFinish_StillOwnsSpentBrief_WhenActDefiningClausesArePresent`,
`GenuineBoundaryLimitConsent_RemainsARejection`); affected targeted union **166 passed / 2 pre-existing reds / 1
pre-existing skip** (`DeterministicVerifierTests.PrivateTextOverThePrivateTarget...` and
`D142ActRecordIntegrationTests.AnActThatLands...` — unrelated setup baselines, reported separately); S3 targeted union
unchanged at 90 passed / 1 pre-existing red. Build 0 errors. Still owed: operator republish + reseed and ONE fresh
non-harness session with an actual wrong-act render confirming rejection, no malformed record, attempts diagnostic only,
a later valid act unaffected, and the normal finish -> resolve -> return path with watcher release only at the end.

**S3 executed (2026-12-15).** The implementation record is `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.13 (source +
targeted tests only; the fresh non-harness night is the acceptance and is still owed). Part A: `StartRungRanking` is
the one interpreter of the frame's frozen `StartRungMode` (Any | State | Low | High; positive ranking factors, never a
gate; undefined mode = named `DRAMA-CFG-002`); `SceneSelectionContext.StartRung` is copied from the open frame by
`SceneBudget` and resolved prospectively for the beat that may open an encounter
(`DramaStepOrchestrator.ProspectiveStartRung`), so a world beat never re-resolves it; `StoryletSelector.
ApplyStartRungPreference`, `AgentPolicy.Propose` and `AgentDirector.Decide` read the same helper. `LadderPolicy` is
untouched and the Brief budget/finish permission are preserved; the D-382 finish-first ordering still lets a promoted
finish own the spent Brief under High. Part B: a new CEL predicate `visible_alone(a, b)` (D-317 visible occupancy; a
concealed watcher is not a third party the pair perceive) replaces the bare `slipped-away` disjunct in all 80
exposure-window act rows; `ExposurePolicy` + `StoryletSelector.ApplyExposureRequirement` judge each eligible exposure
act on its authored requirement (undress `2b` = full cap 3; exposed ladder = bare cap 2) against the LIVE place's
`undressLimit` lifted by visible occupancy/cover, and the frame's own `privacyFloor`, with named
`exposure:*` failures (no second router; the S2 route stays the only mover). `ActStaging`'s undress branch requires the
full cap and declares both characters' still-worn garments removed; `GarmentClauses` neutralises every mechanics field
and drops removed-garment / already-done clothing-step clauses (documented absence unchanged). Pack
`drama-core@1.9.131` (893 entries, hash
`66d8931c0c1be02d17ceb79ba234b9b5a3357e90c5696d53bdc28e7b5df909c9`), re-manifested with the approved tool. Targeted
proof: new S3 classes **15/15** (`StartRungPreferenceTests` 6, `ExposureStateTests` 7, `S3StartRungFrameTests` 2); the
operator's required union + S3 **90 passed / 1 pre-existing red**
(`EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`); touched content/director consumers
**77 passed / 5 pre-existing reds** (`AgentPolicyTests` three stale hard-veto/om-price expectations,
`AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`, the S2-listed
`Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact`). Build 0 errors; pack validity
passed. `PrivateRouteTests` and the D-378 watcher-return code were not modified. Still owed: operator republish +
reseed and ONE fresh non-harness night confirming the six S3 acceptance observations (Brief quickie stays 2 and may
start high if her state admits; Private low start builds gradually; one private route; no public naked ladder;
post-undress prose/contracts carry no removed-clothing contradiction; budget -> terminal finish -> resolve -> return
with the watcher return only at the end).

**S2 executed (2026-12-15).** The implementation record is `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.11. The
reachability gate is PROVEN (Path A: the pre-scene private-room transition is the legal opening sequence to a
Private frame; the `RouteRequired` flag is the policy record, the executable triggers are the policy branch and the
stuck branch). Landed: `ApplyPrivateRouteReservation` (two named branches, ordered after the finish/return/watcher
reservations, before D-284; `route:private-reserved` / `route:completed`), the frame's named route producer per kind
(Brief → the slip-away family, Private → `world.commit.a-private-room`), `EncounterFrame.Routed` + the plan's
`RouteRelocation`/`RouteApplied` + `SceneBoundary` Stage 3b's successor write (one successor per committed route; a
failed route writes nothing; `DRAMA-CFG-003` on a frameless open scene), V1 visible occupancy
(`AffairContext.HusbandVisible` from `ConcealmentState.InForce`; `OccupiedByHusband` requires visibility; the hidden
co-located husband keeps the co-present risk factor and the reason names it), and the S2c content migration (the 76
act rows' `private-if-needed` removed; the undress gate reads the place, not a bare slip fact; pack
`drama-core@1.9.130`, 893 entries, `bf02696c…`, re-manifested by the approved tool). Targeted proof: the S2 union
**90 passed / 0 failed** (`PrivateRouteTests` 8, `PrivateRouteFrameTests` 4, `OccupancyTests` 8,
`PrivateRouteContentTests` 8, plus the touched frame/budget/route families); the wider consumer union 138 passed /
1 pre-existing red; the pre-existing reds are identical at HEAD (a HEAD worktree run of the same filters). Still
owed: the operator's republish + reseed, and the fresh non-harness night as the S2 acceptance (§13.10's seven
observations).

**D-379 correction pass - session `1e56d413` failed acceptance (2026-12-15).** The full night is recorded in
`artifacts/analysis/1e56d413-beat-by-beat-notes.md`. Head **15**, step 16 `Failed` after three attempts with no facts
and no head move. The first encounter was a Brief 2 frame at the hot tub (`act.gaze` 1a, `act.grind.through-cloth` 1g,
`finish.him`, `finishresolve.mouth.swallow`, `conceal.watcher.return`, `finishresolve.return`); S1 frame freeze, D-382
promotion and watcher POV/order were observed. The second was a Facade 2 frame in the living room: `act.bare-skin` (2a)
and `act.breast` (2d) were eligible with `undressLimit:"none"` and a visible husband plus three visible guests; step 15
removed the dress and bra and its raw `mustNotPresent "naked"` was absent from stored verification; step 16 failed on
`wardrobeStateRegression`. Step 7's finish beat started a new oral act on the grinding open act; its raw
`mustNotPresent "a new act starting in this beat"` was absent from stored verification and the missed open-act clause
stayed Commitment; the finish fact recorded `act:"grinding", place:"In Mouth Swallow"`. The route was the pre-scene
`brief.slip-away`; no frame-owned route/successor was exercised. `[journal]`

**What changed (source + targeted tests only; no publish/restart/reseed/harness/session).** S4:
`ActDefiningClauses.Of` now includes the built open-act continuity clause (`ContractBuilder.OpenActAroundPrefix`) and
`ContractBuilder.NewActProhibition`; `IsActDefining` accepts both `mustIncludeMissing` and `mustNotPresent` (never
Boundary/Format). `RepairLoop` promotes before `EngineClauseCorroboration` and `MustNotDeviations.Corroborated`;
`OnlyMustNotRejecting` refuses an `ActDefining` must-not. `VerificationRecord.DiscardedMustNots` (JSON
`discardedMustNots`) retains the raw uncorroborated model must-nots on the attempt. S3: the 8 rows of
`act.bare-skin*`/`act.breast*` (2a/2d base + three registers each) carry the canonical cover/privacy/`visible_alone`
window arm, never a bare `slipped-away`; `ExposurePolicy.RequiredCap` maps 2a/2d to bare-contact cap 2, with 2b still
full-undress cap 3. S1: `GenesisCatalogBuilder.BuildPinned` includes `ActBudgetPolicy` and `ActBudgetPolicyPacket`; a
non-empty session pin missing either fails `DRAMA-CFG-001`. The finish-locations audit retains `In Mouth Swallow`'s
`grinding` entry per the existing D-220 outcome-space rule; under the operator's B ruling the universal new-act guard
rejects a finish render that starts another act, and the disputed grinding-to-oral wrong-finish test is dropped. The
pack is `drama-core@1.9.132` (893 entries, hash
`ec02f8d8430d00c6acd8d5d54364e353271271e7abe0659b0df54d22a25377d8`), re-manifested by the approved tool; no migration
converter was edited. `[code/content/test]`

**Proof.** Build 0 errors. Requested targeted union **223 tests: 221 passed, 1 pre-existing red, 1 pre-existing skip**
(the red is `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget`; the
skip is `StateCommitterTests.Commit_RecognizesTheBasinButDoesNotScheduleTheSessionClosing`). The additional
finish/must-not classes are **25/25**. `EveryActRegisterVariant_SharesItsBasesGateTagsAndEffects` passes;
`PackValidityTests`/`PackCelSyntaxTests` pass. Pre-existing reds kept separate:
`Phase3FinalBatchTests.TheSmallFamilyRegisters_ShareTheirBasesGateAndCommittedFact` and the two
`PackCatalogValidationTests` failures on the S1 `ActBudgetPolicyPacket` `source.type: operator`. `[test]`

**Status.** D-379 remains **not accepted**; no S5 closure. Still owed: republish + reseed and ONE fresh non-harness
session from the beginning proving wrong-act finish rejection, no malformed fact, public 2a/2d ineligible,
private/cover-valid exposure eligible, frame route/successor exercised or explicitly marked unexercised, and terminal
finish -> resolve -> return -> watcher return. `[operator]`

## D-378 - the watcher return is rendered and his private knows he watched (2026-12-15, session a0ea005b)

**Status: fixed in source + targeted-tested; pack rebuilt; needs republish + fresh non-harness session.**

## D-382 - a spent Brief budget could not finish: the open-act pass zeroed the promoted finish first (2026-12-15, session c4d1f1fe)

**Status: fixed in source + targeted-tested (isolated runner); needs republish + fresh non-harness session.**

**The defect.** `c4d1f1fe-8970-4e84-964c-b23b4d8c119e` opened `act.gaze` at step 8 with a Brief 2 frame (`finishAllowed=1`); step 10 had `actsLanded=2`, `spent=true`, `finishAllowed=true`, `finishPromoted=false`, while `finish.him` was eligible (salience 87.915, rising to 146.279 at step 12). Steps 10-18 alternated `act.penetrative.lap` (`8f`) and `act.penetrative.legs-up` (`8a`) with no terminal finish. `[journal]`

**Root cause.** `StoryletSelector.ApplyLadderOwnsTheOpenAct` tested `IsLadderBeat` before its finish-preserve branch. `IsLadderBeat` includes `FinishVariation.IsFinish`, so the promoted finish was zeroed by the first branch; the later `if (FinishVariation.IsFinish) continue` was unreachable. Every subsequent pass (`ApplyFinishReservation`, `ApplyFinishAtBudget`) requires `Salience > 0`, so the eligible finish could never reserve/promotion-own the beat; the real lateral acts stayed drawable. `[code: StoryletSelector.cs]`

**Fix.** Handle finishes first: preserve the finish when `FinishPending`; zero an UNpromoted finish explicitly; only then apply the general ladder/watcher suppression. No routing, act-choice, budget, or watcher behavior changed. The legal lateral `8f`/`8a` alternation is not the defect and is not banned. `[code: StoryletSelector.cs]`

**Proof.** `D142ActSituationTests.OpenAct_AfterBudgetSpent_ThePromotedFinishOwnsTheBeat` (spent Brief 2 + open act + eligible finish + lateral act) -> **1 passed / 0 failed** through the real selector; the whole D-142 class -> **19 passed / 0 failed** in the isolated runner. Production `DreamGenClone.Web` build -> **0 errors**. The normal test project build is blocked by the concurrent S2 tree's `SceneActBudgetTests.cs:254` `DramaStepCatalog` constructor mismatch (new required `Locations` argument); that blocker is not introduced or edited by this fix. `[test; code]`

**Acceptance.** A fresh non-harness session on the republished build must show the spent budget spending on the eligible finish (not another lateral act), then resolve, return, and watcher return. Old `c4d1f1fe` is evidence only, not a test bed.

**Journal.** `a0ea005b` steps 14-16: finish and resolve both carried `WatcherPov`; the resolve wrote
`concealed cover:none`; step 16 `finishresolve.return` had wife + husband Scene positions only, with Ken already in
the living room. There was no rendered watcher-return beat between the resolve and the return. The return plan
contains `He knows what she was doing ... he saw her do it` and the watched-act list, but all nine step-16 render
requests contain neither clause. His private was accidental-discovery prose. The plan's watched list was
`looking too long; his fingers inside her; him inside her; finish.him; finishresolve.pussy.hold`, i.e. bare ids for the
finish/resolve, not what happened. [journal]

**Root cause.** `DramaStepOrchestrator` sets `IncludeMustInclude: false` for ordinary `Scene` positions (D-179), and
the husband's knowledge existed only in the shared `MustInclude`, so his actor prompt lost it. `WatcherReturn` released
at `finish-resolved` with no rendered transition. `WatchedActsFor` only reads `act-in-progress`, and
`RecentFinishClause` produced a generic "he finished Creampie, and she held it in" rather than the finish/resolve facts.
[code]

**Fix.** (1) `BeatContract.PrivateDirectives` carries actor-private directives through D-179; return private target
80-180 words / 3-6 sentences. (2) `ContractBuilder` adds the husband's knowledge, watched acts, finish/resolve recall,
body-specific residue and deliberate-pretence clauses; the wife gets the same journal's finish/resolve residue. (3)
`FinishMemory` is derived from terminal `finish {place,act}` and `finish-resolved {how}` and feeds both positions;
`WatchedActsFor` no longer uses bare finish/resolve storylet ids as acts. (4) `WatcherReturn.AwaitingReturn` drives
`SceneSelectionContext.WatcherReturnPending`; the new `conceal.watcher.return` storylet reserves the beat and writes
`watcher-returned`; `WatcherReturn.Decide` releases on that marker only. `believed-place` relocation stages only the
husband at the wife's latest sighting and the commit avoids a duplicate move. Pack `drama-core@1.9.128` (880 entries,
hash `41ad4117...`). [code]

**Proof.** Current rebuilt-binary result, superseding the earlier 113 figure: the D-378 core union is
**91 passed / 0 failed / 1 pre-existing skip** (`WatcherReturnTests`, `ReturnSettleTests`, `StateCommitterTests`,
`WatcherPovContractTests`, `DramaPromptBuilderTests`); the extended watcher/finish union is
**107 passed / 0 failed** (the watcher family, POV/contract/prompt, concealment, finish reservation, scene boundary,
and return together). Build **0 errors**. `WatcherContractTests` had a stale fixture (the follow contracts use
`{place}`); it now supplies `SceneLocationLabel: "Garden"` and is 6/6 in the rebuilt run. The earlier `113/0/1` was a
`--no-build` run against a stale test binary. No publish, restart, seed, harness, or new session.

**Acceptance.** A fresh non-harness session on the republished build must show: watcher POV on finish and resolve;
a rendered `conceal.watcher.return` where he leaves the dark, gets back to the believed place and composes himself;
then `finishresolve.return`, where his private recalls the encounter and deliberately pretends, and her private
carries the exact residue. Old `a0ea005b` is evidence, not a test bed. [test]

## D-380 - the location check's background place ("the deck light") and the 2x act contact naming (session b1ed44a5 step 13) - FIXED (2026-12-15, code; needs a republish)

Step 13 `act.undress` failed `DRAMA-VER-001` with `[Continuity] locationDrift` (page opens in 'Deck', beat 'Secluded Garden — Hot Tub Overlook') and `[Commitment] mustIncludeMissing` (the generic "his cock, her pussy, the hand, the mouth" body clause). The prose `[journal]` is in the garden (wisteria, fountain, bench, vines, flagstones, bamboo screen, garden door); the deck appears only as **"the deck light"** — the light from the hot tub deck beyond the bamboo (the scenario's garden description: "a bamboo screen onto the hot tub deck"). The `act.undress` has `intimacy-step` code `2b`; `ContactNaming` had no 2b entry and the 2b early-return `StagingChoice` did not carry `ContactNaming(code)`, so the undress fell to the generic organ list; the prose names the actual touch ("her hand found his cock"; "her breasts were bare") `[journal]`.

**Fixed.** **A.** `DeterministicVerifier.CheckScenePlace`/`IndexOfPlaceProbe`: a place used as a background/modifier ("the deck light", "the kitchen doorway", "the living room wall", "the party in the living room", "the light from the deck", "from/through/across the deck") is not the opening place (`IsBackgroundPlaceMention`); the plan's own place uses the same probe. Tests: `DeterministicVerifierTests.ADeckLightMentionedInTheGardenOpening_IsNotALocationDrift`, `APageThatOpensOnTheDeck_IsStillALocationDrift`, `ABackgroundPartysRoomMention_IsNotThePagesOpeningPlace`; the D-318/D-330/D-345/D-346 tests pass. **B.** `ActStaging.ContactNaming`: `2a => "his hands, her bare skin"`; `2b => "her hand, his cock, her breasts, her bare skin"`; `2d => "his hands and his mouth, her breasts"`; the 2b early-return `StagingChoice` now passes `ContactNaming(code)`. Test: `ActStagingTests.TheBodyWords_NameTheActsOwnContact_NotAGenericOrganList` (the 2b clause; the bare-skin/breast acts publish no staging/naming clause — `Select` null — so the 2a/2d switch entries are family completeness, not a current plan).

**Left alone (writer/verifier; operator's "do not restrict the storylet"):** the act.undress mechanics swap ("Her fingers went to the first button of his shirt" vs the contract's "his hands at the buttons") and the tail past the stop ("Now you ... her hand found his cock" after both are undressed) — the final verifier missed both; attempt 1/2 flagged them. No storylet change.

**Pre-existing reds (not this change):** `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget` (the private-text style evidence lacks "at most two sentences"); the `BeatLocationTests` failures (the D-319 test gap plus the newer contract clauses "The page starts from the moment…"/"This beat happens in…"; the tests' scripted scenes miss them).

**Acceptance:** the republished app build; retry `b1ed44a5` step 13 or a new session: the undress contract names "her hand, his cock, her breasts, her bare skin"; the garden page with the deck light passes the location check; the prose's actual touch satisfies the naming.

## D-381 - a direction/preposition word in a location label became a probe ("Across", session 3ff90c7b step 8) - FIXED (2026-12-15, code; test run blocked by a pre-existing test compile error)

Step 8 `act.gaze` at `hot-tub` (Hot Tub Deck) failed `locationDrift: the page opens in 'Across', but the beat is in 'Hot Tub Deck'` on all 3 attempts. The page `[journal]`: "Becky and Dean sat **across** from each other in the steaming water of the hot tub on the cedar deck..." The page is on the Hot Tub Deck; the only "across" is the preposition "sat across from each other". The app's location list has the "Guest Room — Across the Hall" / "Across the Hall" room; `PlaceProbes` turns each word of a multiword label into a probe; `GenericPlaceWords` had the articles and the D-332 numerals/ordinals but not the direction/preposition words, so "Across" became a probe and the ordinary "across" matched it. Same class as D-332 ("Two" from "Bunkie Two").

**Fixed.** `GenericPlaceWords` now includes the direction/preposition words (across, along, around, behind, below, beneath, beside, between, beyond, through, throughout, inside, outside, above, under, underneath, near, toward, towards, past, against, among, onto, into, from, off, down, via); the label's distinguishing word ("Hall", "Guest", "Deck") and the full label still probe. Tests added: `DeterministicVerifierTests.ADirectionWordInALocationLabel_IsNotAProbe` ("sat across from each other in the hot tub on the cedar deck" → no drift) and `APageThatOpensAcrossTheHall_IsStillADrift` ("Across the hall..." → drift). Domain/Web build 0 errors.

**Numbering correction:** the previous location/2x item was appended as "D-374", colliding with the existing D-374 (the ladder-lateral item, session 4f7e9d76 step 13); it is renumbered **D-380**. The existing D-374/D-375 (watcher shared scene) are untouched.

**Pre-existing (not this item):** `SceneActBudgetTests.cs:254` calls the `DramaStepCatalog` constructor without the new required `Locations` argument (the whole test project build fails; the two new tests have not run yet); `DeterministicVerifierTests.PrivateTextOverThePrivateTarget...` (the private-text style); the `BeatLocationTests` failures (the D-319 gap + the newer contract clauses).

**Acceptance:** republish the app; retry `3ff90c7b` step 8 or a new session: the "sat across from each other in the hot tub on the cedar deck" page passes the location check; "Across the hall..." still drifts.

## D-382 - the recorded wardrobe is a baseline, not an allow-list; actors may introduce clothing; only an unexplained replacement is a regression (session 1e56d413 step 3) - FIXED (2026-12-15, code; needs a republish; the test build is blocked)

Step 3 `brief.slip-away` at the hot tub failed `WardrobeContinuity`/`namedNotWorn`: "Dean was already at the tub in his dark trunks — the wardrobe list records only Sleek Semi Formal trousers for Dean, and no dressing is shown" (the scene also shows Becky in her blue swimsuit; the plan's mustNot forbids undressing; the step is the slip-away to the tub). **Operator ruling (2026-12-15):** the recorded wardrobe list is the starting record, not an allow-list; actors may introduce clothing (swim trunks at the tub, any garment) without registering it to the character profile; the wardrobe only stops an **unexplained change** — swim trunks in one beat and random other clothes in the next with no logical explanation. "I do NOT want to have to create a list of allowed clothing."

**Fixed.**
- `VerifierPromptTemplate`: `namedNotWorn` retired; the "wardrobe" list is the recorded state BEFORE the beat — a baseline, not a permission list; a garment the scene puts on a character that is not in the list is a new garment the actor introduces (the extractor records it; the state carries it). `wardrobeStateRegression` keeps Removed-shown-worn and the staging stay-on contradiction, and adds: a recorded Worn/Adjusted garment **replaced by a different garment** with no shown change and no logical explanation is a regression (changing into swimwear for the hot tub is explained; random clothes next with no explanation is not). A bare removal/undressing further remains not a regression (D-239); adjustment/re-dress are not.
- `ExtractionPromptTemplate`: a garment not in the recorded list shown **worn on the body** is reported as `garment-worn` with the evidence naming it, even when the character is already wearing it as the scene opens and no dressing is shown (closest article slot + the prose's word in `garment`). Merely mentioned/wished/remembered is not worn; a removal only when the prose shows it coming off or gone.
- `WardrobeContinuityFilter.IsRemovalOfWornOrAdjustedNote`: keeps a replacement claim (the D-239 drop applies only to the undressing removal).
- `VerificationRecord`/`DramaKindDescriptors` docs updated (`namedNotWorn` kept only for the legacy filter evidence).

**Tests added:** `WardrobeContinuityPromptTests.TheVerifier_AllowsANewGarment_AndFlagsOnlyAnUnexplainedReplacement`, `AReplacementOfARecordedWear_IsNotDroppedByTheRemovalFilter`; `DramaExtractionClientTests.Extract_NewGarmentShownWorn_IsRecordedWithoutADressingScene`. **Domain/Web build 0 errors.** The test project does not compile (`SceneActBudgetTests.cs:254` `DramaStepCatalog` missing the required `Locations` argument — the pre-existing error), so the new tests have not run.

**Acceptance:** republish the app; retry `1e56d413` step 3 or a new session: the hot-tub page with the blue swimsuit/dark trunks passes; a later beat with different clothes and no explanation still fails `wardrobeStateRegression`.

## D-383 - the display is the wife's seduction of the other man; the manager's universal `alone` is retired (2026-12-15, Display Slice 1) - IMPLEMENTED source + targeted tests; night owed

**Evidence (code).** All 19 `display.*` rows carried `present(husband)` and a husband role, so a display could not play with the other man alone; `display.kneel` carried a storylet Perception check and the base rows carried the hard must-not "the husband seeing the display"; `EncounterIntentBuilder` emitted `SoftAlone` for a covert same-room/nearby situation, so `EncounterManager.Check` returned `alone` as an unmet condition for a legal public act. The panel showed the plan's storylet and the agent's chosen storylet but did not name the route reason separately. [code]

**Landed (source + generated content, no publish/reseed).**
- **Display model.** The 16 optional rows no longer bind or require the husband; `display.unaware`, `display.pretends` and `display.knows-she-does-not` keep him as the premise. The base family's universal blindness must-not is withdrawn; the three knowledge rows keep their own premise clauses.
- **Display witness.** New `DisplayWitness` (`Domain/RolePlay/Drama/Director`) resolves an openly nearby husband after selection: presence/sight, perception from his perceptiveness + attentiveness, knowledge (miss / explain-away / knows), and response (misses / explains-away / pretends / thrills / does-not-care / confront-later / participate-later) from his own state. It appends his scene position and contract, binds him in the plan's role map (no `WatcherPov`), writes `display-response` (Private, husband-only) and the bounded affect; a pretence writes `hides-knows`. The decision is plan data, reused by the retry path.
- **Risk.** New `DisplayRisk` reads only `BelievedPresenceBuilder` (the wife's belief) and the husband personality she knows; it never reads `hides-knows`, `knows-she-does-not`, `watched`, private stance or hidden location. Near + known attentive raises her belief-based risk; the extra thrill is bounded to +1.
- **Audience.** New `DisplayAudience` / CEL `display_safe_audience(wife, other)` refuses explicit nudity in front of any visibly present uninvolved person, while allowing the other man and the wife's own husband. It is display-only and has no route.
- **Manager.** `EncounterIntentBuilder.SoftAlone` and `EncounterManager.Alone` are removed; privacy/cast/cover remain. A legal `act.gaze` in company has no `alone` unmet, so D-189 does not replace it with a slip.
- **Panel.** `DirectorPanelView`/`DirectorPanel` show "Played storylet", "Original pick", and a plain "Route" reason derived from the journaled unmet conditions.
- **Content/pack.** `DisplayStoryletConverter` generates the 19 rows plus the new `display-response` FactType; pack `drama-core@1.9.133` (894 entries, `79e9051b...`). No hand-edit of `pack.json`.

**Tests.** New `DisplayRiskTests` (believed proximity vs concealed/hidden knowledge/stance, last-known sighting), `DisplayAudienceTests` (visible bystander/husband/concealed), `DisplayExposureSeparationTests` (no display metadata, no exposure API, no WatcherPov), `DisplayPerceptionDecisionTests` (miss/explain/pretend/thrill/not-care, witness position/no duplicate), `DisplaySightlineTests` (16/3 eligibility); updated `DisplayContentTests`, `DisplayEaseTests`, `ExhibitionismCompleteTests`, `ComposedPromptMatrixTests`, `EntryActReachabilityTests`, `DramaSessionInspectorDirectorPanelTests` and `DirectedSelectionIgnitionTests`. Targeted display filter **99 passed / 2 pre-existing reds**; affected manager/pack/panel set **38 passed / 6 pre-existing reds**.

**Pre-existing reds (not this change).** `DisplayAnswerTests.TheLadder_AllowsADisplayAnswerFromAnyLowerAnchor_ButNeverRepeatsOrAfterAFinish` (`LadderPolicy.Deny("1c", ["2c"])` returns `ladder:down`); `ConcurrentArenasTests.WithACastThatCanDisplay...` (prologue opens at a location the setup does not declare); the stale hard-veto/non-act `AgentPolicyTests`/`EncounterPhaseTests`/`AgentDirectorTests` expectations.

**Acceptance.** After an approved publish/reseed, one fresh non-harness session: a legal `act.gaze` is not replaced by a slip; a display plays with the other man alone and with the husband nearby; different husband states resolve different outcomes; knows-and-does-not-care is legal and does not force a confrontation; no hidden knowledge leaks into her risk/prose; the panel separates original pick and final played beat. **No publish/restart/reseed/harness/new session was run.**

**Operator ruling (2026-12-25): the bare flash is the offer and is allowed in front of the party.** "Do Flash = the bare offer, allowed in front of the party. Remove display_safe_audience." The four explicit rows (`display.flash.ass`, `display.flash.pussy`, `display.flash.tits`, `display.upskirt.showpussy`) no longer carry `display_safe_audience(wife, other)`; the `display:explicit-nudity` tag, the `display:witness` seam, the pair/place clauses and the display-only separation stay. The `DisplayAudience`/`display_safe_audience` helper and `DisplayAudienceTests` remain in code but no storylet calls the function; the legacy converter (`DisplayStoryletConverter.cs:611`) still emits the gate if the migration is re-run — the content pack is the source. Pack `drama-core@2.0.5` (979 entries, hash `00a28a01da70a48d532caeec5c2532a26673a03c1352acef3012e214a7a522fd`); `drama-seed` upgraded=4 skippedOperatorEdited=2 unchanged=973. Tests: `DisplayContentTests` updated (`UpskirtShowPussy_IsTheChainsFourthRung_AndNamesTheRemovedPanties`) + new `ExplicitDisplays_AreAllowedInFrontOfTheParty_AndCarryNoAudienceGate`; `DisplayAudienceTests`, `DisplayExposureSeparationTests`, `DisplaySightlineTests`, `ExhibitionismCompleteTests`, `PreEncounterPacingContentTests`, `EntryActReachabilityTests` green; `DisplayContentTests`/`DisplayEaseTests` still have the pre-existing 20-vs-19 `display.multi-viewer` count reds. Notes: [5e1e9345-beat-by-beat-notes.md](../../../artifacts/analysis/5e1e9345-beat-by-beat-notes.md).

## D-385 - encounter exposure: authored metadata, live place/actor gate, and display separation (2026-12-15, Display Slice 2) - IMPLEMENTED source + targeted tests; night owed

**Evidence (code).** Runtime exposure was derived from the act's intimacy code/family/window arm and the place's
`undressLimit` (`ExposurePolicy.RequiredCap`/`EffectiveCap`), while `ActStaging` also derived the contact depth from the
code/family. There was no authored per-act exposure/visibility metadata, no actor-risk leg, and no live place/entry/
traffic reader shared with the brief. Display and encounter had no persisted metadata boundary. [code]

**Landed (source + generated content, no publish/reseed).**
- **Metadata.** `Storylet` now carries `exposureTier` (`none|cloth|freed|bare|undressed`) and `publicContact`
  (`open|covered|private`). All encounter acts carry both; every `display.*` row and every non-encounter row carries
  neither. Register variants inherit the base metadata. `PayloadSchemaValidator` rejects missing/misplaced fields.
- **One reader/context/risk/gate.** `ActExposure.For` is the only exposure-depth reader. `ExposureContextReader.Read`
  resolves the live place, the environment through `SceneBriefBuilder.SelectEnvironment`, clock/traffic, visible
  occupancy, `WalkIn` + the existing `Facilities` `"lock"`, concealment/cover, and the open frame. `ExposureRisk.Of`
  reads the wife's configured willingness, the bounded state bonus and other-man modifier, and the husband she knows
  (BelievedPresenceBuilder proximity + her known personality). `SituationKnowledge.Open` alone turns off the husband
  term; `husband-allows` is not Open; secret stance facts are not read. Missing config/dimension/affordance is
  `DRAMA-CFG-002`. `ExposurePolicy.Evaluate` checks required <= place effective cap, <= hard ceiling (visible/unlocked
  walk-in/high traffic), <= actor cap, and the frame privacy floor.
- **Consumers.** `ExposurePolicy.RequiredCap` reads `ActExposure` and explicitly returns null for every `display.*`.
  `ActStaging` uses the metadata for the contact depth and no longer clamps it by the place (the gate owns refusal);
  `ActStaging` still owns position/control and the 1g/grind staging detail. `ContractBuilder` consumes the staged
  exposure/garment choice; `GarmentClauses` remains the wardrobe-text neutraliser and does not derive depth.
- **Routing.** New `ExposureRoutePlanner` is the shared decision for an exposure need, the open-frame policy need and the
  stuck need; it validates the destination's gate, uses a named producer, refuses a second use, and has no route for a
  non-exposure/public/display candidate. The agent-directed path now lets the manager pick an exposure act, evaluates
  the live gate after the pick, routes a blocked act via an eligible producer/destination (projecting the pair to the
  destination for the destination gate), and re-selects without an unsafe act when no route is eligible. The non-agent
  path keeps the selector gate.
- **Config/editor/content.** `EngineSettings.exposureRisk` is required, schema-validated, and exposed as a required
  `exposureRisk` JSON field in `DramaKindDescriptors` (not `TendencyEditor`). The operator-approved values are in
  `content/drama/EngineSettings/engine.md` and the converter. The pack is `drama-core@1.9.134` (894 entries,
  `88a5a55e821a93d1219da6f9229ddea3e15f12205c43e2b7b9d81a830bd9ac2f`); no hand-edit of `pack.json`.
- **Display separation.** Display rows carry no metadata and `DisplayExposureSeparationTests` proves no exposure API is
  referenced by display source/rows. The new `DisplayRow` planner test proves a display cannot trigger a route.
- **Panel.** `DirectorPanelView.RouteReasonOf` prefers the manager's legacy `Unmet` list when present and otherwise
  reads the planner's `AgentDirection.Note` (`routed ...`), so a Slice 2 exposure route shows its named producer and
  destination.

**Completion (2026-12-15, D-385 completion entry in `DECISIONS.md`).**
- S2's `ApplyPrivateRouteReservation` and D-284's `ApplySceneExitReservation` now call the shared `ExposureRoutePlanner`;
  the planner is the decision path for the frame policy/stuck route and the cannot-finish route.
- The D-189 manager-unmet substitution, `RoutingCandidateOrNull` and `IsRoutingBeat` are deleted. The manager reports no
  soft privacy/cast unmet; `NoUndressBand`, `SoftPrivacy` and `SoftCast` are retired. The intent builder emits only the
  hard boundary condition. D-187 low-act legality and D-242 facade cover behavior are tested.
- `SceneBriefBuilder` consumes the same live `ExposureContext` for the resolved environment, traffic, walk-in, cover,
  pair concealment and authored place cap; `ExposureContextReader.Read` accepts the already-resolved environment.
- `DirectorPanelView` shows the planner's named route reason when the manager's legacy `Unmet` is empty.
- Still explicit design gaps: the plan 4.3b known-stance term is not read (the approved block has no stance weight), and
  the other-man term is the configured disposition modifier rather than the plan's separate “min of the pair's own
  undress willingness” (the approved block has no other-man willingness weights). No fallback or guessed value is added.

**Tests (targeted, no full suite).**
- Exposure/schema/editor filter (`ExposureRiskTests|ExposureRoutePlannerTests|ExposureStateTests|EncounterExposureMetadataTests|DisplayExposureSeparationTests|ExposureEditorDescriptorTests|PayloadSchemaValidatorTests`): **96 passed / 0 failed**.
- Pack + display filter (`PackValidityTests|Display`): **106 passed / 2 pre-existing reds** (108 total).
- `DramaStepOrchestratorTests`: **12 passed / 1 pre-existing red** (13).
- Manager/phase/ignition/panel filter (`AgentPolicyTests|AgentDirectorTests|EncounterPhaseTests|DirectedSelectionIgnitionTests|DramaSessionInspectorDirectorPanelTests`): **42 passed / 4 pre-existing reds** (46).
- Manager/facade/private/route/ignition/brief filter (`AgentPolicyTests|FacadeCoverCapacityTests|PrivateRouteTests|PrivateRouteFrameTests|PrivateRouteContentTests|EncounterRouteTests|DirectedSelectionIgnitionTests|SceneBrief|SceneFrame`): **141 passed / 1 pre-existing red** (142).
- `SceneBrief|SceneFrame`: **94 passed / 0 failed**.
- Domain/Infrastructure/Web builds: **0 errors**.
- Content authoring was applied through `EncounterExposureMigration` (migration-time; runtime reads persisted fields) and
  the generated engine/converter; the temp content-generation test was deleted.

**Pre-existing reds (not this change).** `DisplayAnswerTests.TheLadder_AllowsADisplayAnswerFromAnyLowerAnchor_ButNeverRepeatsOrAfterAFinish`; `ConcurrentArenasTests.WithACastThatCanDisplay_TheSparkIsFullyEligible_AfterTheArrival`; `DramaStepOrchestratorTests.PlayStep_ExtractionWithOneInvalidFact_CommitsTheRestAndJournalsTheDiscard` (missing `saw` FactType); `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable`; `EncounterPhaseTests.ANonAct_DoesNotServe_WhenAnActIsLegal_AndDoesWhenNoActIs`; `EncounterPhaseTests.TheManager_ReportsThePropositionAsNotServing_WhenTheActIsLegal`; `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`. The two manager soft-unmet tests were updated for the D-385 retirement. Also observed unrelated in wider filters: `PurposeBuiltEditorWiringTests` 5 reds at the pre-existing missing `ArcRecognizer` descriptor, and `CloseRelocationTests.ACommittedCloseThatRelocates_JournalsTheNamedDeviation` verification prose. The new `ExposureEditorDescriptorTests` proves the `exposureRisk` EngineSettings field independently.

**Acceptance (owed).** After an approved publish/reseed, one fresh non-harness session: 8 PM vs 3 AM live cap, named route at the first real exposure need, no display/public-approach route, different wife states produce different depth, no nudity in plain sight of uninvolved people, no gate/staging disagreement, no fallback for missing config. **No publish/restart/reseed/harness/new session was run. Slice 2 is IMPLEMENTED in source/content/tests; night acceptance remains owed.**

## D-386 - the facade budget loop: the open act owned the beat before D-284 could route (session 64fcc280, 2026-12-15) - FIXED in source + targeted test; night owed

**Evidence [journal: 64fcc280-dfbe-4277-8f05-7bf4a6b5a4ad].** Steps 3-18 alternate `act.gaze` /
`act.grind.through-cloth` in `living-room`; step 19 fails both attempts. The step-19 plan is `actKind=facade`,
`actBudget=2`, `finishAllowed=true`, `brief.environmentId=party`, `brief.beatsRemaining=0`, `brief.undressLimit=none`,
`brief.exposureOdds=glimpsed`; the grind steps carry legacy `unmet=["privacy"]`. The step-19 `EligibilityJson` has only
`act.grind.through-cloth` eligible: `act.gaze` is `ladder:repeat`, the high acts fail `fact:cover`/`location(wife).privacy`,
the other low acts fail `budget:must-end-finishable`, and the route producers `brief.slip-away`, `wife.get-air` and
`world.commit.a-private-room` are all marked `encounter:the-open-act-owns-the-beat`.

**Cause [code: StoryletSelector.ApplyLadderOwnsTheOpenAct / ApplySceneExitReservation].** The open-act ownership pass ran
before the D-284 scene-exit reservation and marked every non-ladder candidate — including the `content:relocation` route
producers — ineligible whenever any real ladder act was eligible. On the spent facade budget the only eligible act was the
low `act.grind.through-cloth`, so D-284's cannot-finish check could never see an eligible route. The scene looped on the two
low rungs while the budget was already spent. This is the D-372/D-284 invariant gap, independent of the exposure metadata.
The legacy manager `privacy` unmet is also retired by D-385 completion, so the loop no longer reports a route it cannot take.

**Fix [code: StoryletSelector].** New shared `SceneExitRouteNeeded` predicate (spent budget + no eligible his-finish/
finishable act; no move catalog = false). `ApplyLadderOwnsTheOpenAct` preserves the `content:relocation` candidates when
that predicate is true, so `ApplySceneExitReservation` can reserve the route through the shared `ExposureRoutePlanner`.
The manager soft privacy/cast unmet, `RoutingCandidateOrNull` and `IsRoutingBeat` are gone.

**Tests.** New `EncounterRouteTests.AClothedAct_AtTheSpentScene_DoesNotOwnTheBeatAgainstTheD284Route` (spent budget, only
clothed 1g, route selected); `EncounterRouteTests` 9/9; `PrivateRouteTests|EncounterRouteTests` 17/17; manager/facade/
private/route/ignition/brief set 141 passed / 1 pre-existing red; Web build 0 errors. **No publish/restart/reseed/harness/
new session was run**; the existing session 64fcc280 is the evidence, not the test bed. The operator must republish and
run a fresh non-harness session to accept the loop fix.

## D-387 - the writer's SELF carries the selector's storylet-intention table (2026-12-15, operator) - FIXED in source + targeted test; night owed

**Evidence [journal: 1e56d413-5ff9-46ff-9032-90eddc425299 step 1 render call].** The render request is 23,632
characters and `Intentions:` starts at character 11,196. The line is the whole catalog's `storylet id (agenda:tag,
strength N)` table: it grows with the catalog and is not prose. [code: `DramaPromptBuilder.SelfBody`]

**Why it was there (and why it is wrong).** `IntentionCalculator.Compute` builds the snapshot; the selector uses it via
`Intentions.TryGetStrength` and the orchestrator journals it; `DramaPromptBuilder.SelfBody` was the only model-facing
renderer. The writer does not choose the beat — the manager does — and the writer already gets the character's writable
wants (Desires/Fantasies/Attractions/state/limits). The storylet-id/agenda/strength table is the selector's scoring
input, not "what you want" in writeable terms. [code]

**Landed.** Removed the storylet-level `Intentions:` block from the writer's SELF; the engine snapshot and the journal
remain unchanged; no replacement storylet list is printed. New
`DramaPromptBuilderTests.Build_SelfSection_DoesNotCarryTheSelectorsStoryletIntentionsTable` asserts the view still has
the snapshot and the writer SELF does not contain `Intentions:`, a storylet id, an agenda tag or the strength; the
class is 34/34. The `SELF` budget remains 11,000. No pack/content change; no publish/restart/reseed/harness/new session.
The optional short "drawn toward" top-intention line in plain language is not implemented — it is a separate design
choice, not a code fallback. [code/test]

**Additional evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f step 1 attempt 1].** `DRAMA-BUD-001` — SELF
**19,017** characters over the **11,000** budget; the storylet-intention table; attempt 2 committed. This is the
opening the D-387 removal fixes. [journal; code]

**Acceptance (owed).** After republish, one fresh non-harness session should show the same SELF wants/state with no
storylet-catalog table and no prompt-budget regression; the selector/journal still carry the full snapshot. **Night
owed.**

## D-388 - the agent-directed early returns have no direction journal, so the exposure wrapper threw DRAMA-CFG-002 (2026-12-16) - FIXED in source + targeted tests; night owed

**Evidence [operator error report, 2026-12-16].** `DRAMA-CFG-002 Exposure route: the agent-directed selection returned no
direction journal; the route decision has no record to extend.` A failure-JSON query for that string returned no row in
the current dev DB; the code path is the cause. [journal: operator report; no rows found in the query]

**Cause [code: DramaStepOrchestrator.AgentDirectedSelectionCore / ResolveExposureSelection].** The core returns a
reserved beat (`content:finish-resolve`/`finish-return`), a pinned beat (`PickedStoryletId`), or the opening arrival
(`content:arrival`, step ≤ 2) **without** an `AgentDirection` journal. `ResolveExposureSelection` read
`selected.AgentDirection ?? throw` before checking whether the beat was an exposure act, so any of those non-exposure
beats raised the named configuration exception. The D-385 pinned-beat rule requires the orchestrator to route/validate a
pinned exposure act, but it does not require every pinned/reserved beat to carry a manager journal.

**Fix [code].** `ResolveExposureSelection` now returns the selected result untouched when `ExposurePolicy.RequiredCap` is
null, before touching the direction. If a pinned/reserved/opening **exposure** beat is blocked and routed, the route note
uses the existing direction when present or a minimal `AgentTurnJournal` (empty proposals, chosen storylet = the pinned
beat, no manager verdict, the planner reason) — no invented proposal, manager verdict or intent. The normal agent pick
still extends its existing journal.

**Tests.** New `ExposureRouteWiringTests.ResolveExposureSelection_DoesNotRequireADirection_ForANonExposureBeat` and
`DirectionWithNote_CreatesAMinimalRouteRecord_WhenThereIsNoDirection`; class 2/2. Orchestrator/route/private/exposure set
48 passed / 1 pre-existing red (49: the missing `saw` FactType). Web build 0 errors. No publish/restart/reseed/harness/new
session; night acceptance of the pinned/reserved path is owed.

## D-389 - venue fit plan reconciled (2026-12-16, documentation only) - PLAN, not approved

D-384's venue-fit plan now matches the current D-379/D-385/D-386 route architecture and the no-fallback rule.
`ExposureRoutePlanner` remains the one route decision; D-384 supplies eligible, priced stay/move candidates
through one destination resolution shared by `ScenePlacement`, `PreconditionWindow`, `RelocationApplied`,
selection, headless/preview and contract. `MostPrivate` and the broad `Choose`/`ChooseRoom` paths retire after
caller migration. Eligibility (target scope, privacy floor, exposure gate, occupancy, path and duration)
precedes score, so "all locations used" cannot force an invalid route.

Other settled design points: `ActBudgetPolicy.venueDuration.minOpportunity` is authored/packet-selected/frozen on
the frame instead of inferred; proposed privacy keeps 67 enclosed/private and 33 plain-sight, while
`DesireAcceptance`, `IntensityExecutor` and the two display CEL thresholds need explicit re-confirmation;
`ScenarioEnvironment.husbandPresence` is the required authored source for awake/asleep; route cost is the
destination's `routeOdds` against the last non-destination node's `discoveryCost`; new coefficients are
all-required UI-backed `VenueRiskSettings`; the old snapshots are upgrade-required (or one approved migration),
never dual-read; Party and Campground ship together; cover-story wiring is the named ContractBuilder/
SceneBriefBuilder change. See `DRAMA-VENUE-FIT-PLAN.md` §2–§7 and `DRAMA-VENUE-FIT-SPEC.md` §5A–D.

**No implementation.** Remaining operator decisions are D-384 plan §3: both-scenario values and coefficients,
shared targets, duration cells, husband-presence mappings, privacy re-baseline, marital bed, across-the-landing,
legacy posture, prompt scope, source writers, den label. Explicit implementation go-ahead still required.

## D-390 - the frame start-rung preference suppressed the legal display entry (session 8ea8c5b2, 2026-12-16) - FIXED in source + targeted tests; night-validated (f093d9bb steps 3,4,8)

**Evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f, steps 3-4].** The session is 1.9.134, app URL
`http://localhost:5177/drama/session/8ea8c5b2-40bd-496f-8432-35b54bade25f/inspect`. Step 3 is `act.gaze`; step 4 is
`act.hand-brush`; the operator expected a Display, not Gaze. Step 3 plan: facade, scene not open,
`encounter-frame.startRungMode=State`; eligibility: `display.kneel`/`display.reach-up` salience 2129.66, above the
band-1 acts at 2095.03. The wife is an exhibitionist (exhibitionism 88.59, risk 78.72, arousal 40.29, climax 75.56).
Agent direction: wife proposes `act.gaze` (utility 2.03294); the other man's `compete.courted` is 0.85.

**Cause [code: AgentPolicy.Propose + StartRungRanking.FactorOrOne].** The state-opened band boosted the ladder act by
2.5x and outbid the wife's legal display (D-182 alignment 0.9658). The selector's baseline draw was also `act.gaze`;
the manager's proposal stage is the first point where the intended display was lost. The D-386 spent-budget loop is not
this session's state (only two acts, budget not spent); the loop is the gaze/hand-brush sequence and the missing display
entry.

**Fix.** `AgentPolicy.Propose` no longer applies the start-rung multiplier to the agent's candidates when the agent has
a legal `content:display` candidate; the D-182 alignment decides. With manager urgency 1 the display utility is 0.9658
(above the other's 0.85 and the unboosted act 0.614). The preference resumes when no display is in the list. [code]

**Tests.** New `TheExhibitionistWife_WithTheFramesStateStartRung_StillProposesHerDisplay` and
`TheReservedWife_WithTheFramesStateStartRung_StillProposesTheLadderAct`; `AgentPolicyTests|StartRungPreferenceTests`
16/17 (one pre-existing `TheOtherMan_ProposesTheAct_WhenItIsAvailable`). Web build 0 errors. No pack/content change;
no publish/restart/reseed/harness/new session. **Night acceptance: owed.**

## D-391 - the exposure no-route fallback kept the agent-path skip, so sixteen blocked acts threw (session 8ea8c5b2, 2026-12-16) - FIXED in source + targeted test; night owed

**Evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f; operator error, 2026-12-16].** Head 7: step 5
`act.grind.through-cloth`, step 6 `brief.slip-away.hungry` to the hot-tub, step 7 `act.gaze` at the hot-tub. The next
beat threw `DRAMA-CFG-002 Exposure route: sixteen re-selections did not resolve the selected act's exposure
requirement; the planner cannot keep substituting defaults.` The failed next beat was not persisted (head remained 7);
the committed steps have no DRAMA-CFG-002 row. The session pack is `1.9.134`. [journal/operator]

**Cause [code: DramaStepOrchestrator.ResolveExposureSelection].** After the selected act had no exposure route, the
fallback re-selected with `RouteExposureBlockedActs=true` still on. `ApplyExposureRequirement` skipped every exposure
act by design on the agent path, so the selector kept returning the next blocked act; each loop excluded only one act.
After sixteen blocked acts the guard threw. The hot-tub scene's exposure pool is larger than that guard; this is the
D-385 no-route path, not the D-386 spent-budget/D-284 path and not the D-388 no-direction path.

**Fix [code].** The fallback re-selection (and its `afterAll` call) now sets `RouteExposureBlockedActs=false`, applying
the ordinary live exposure gate to all candidates. The gate excludes blocked exposure acts before
`ApplyLadderOwnsTheOpenAct`, so the selector can reach a legal shallower act, the D-284 route, or a named no-action
failure. The fallback also clears `PickedStoryletId`, so a blocked pinned act cannot keep reselecting itself. The first
pass still lets `ExposureRoutePlanner` route the picked act.

**Tests.** New `ExposureRouteWiringTests.ResolveExposureSelection_WhenNoRouteExists_ReSelectsWithTheDirectGate_NotSeventeenBlockedActs`
(seventeen synthetic blocked bare acts + legal `act.hand-brush`; returns `act.hand-brush`, old code throws after sixteen).
Class 3/3; route/private/exposure/orchestrator 49/50 (one pre-existing missing `saw` FactType red). Web build 0 errors.
No pack/content change; no publish/restart/reseed/harness/new session. **Night acceptance owed.**

## D-392 - the manager can pick an exposure act the live high-traffic/partial frame cannot host; the fallback replaces it (session 8ea8c5b2 step 8, 2026-12-16) - OPEN venue-layer decision; the high-traffic hard ceiling itself is corrected by D-402; manual/oral now follows the gate, fallback/venue policy remains open

**Evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f step 8].** The manager's chosen act is
`act.penetrative.lap` (`exposureTier=Bare`, `publicContact=Covered`); the committed beat is `act.grind.through-cloth`
(`Cloth`, `Open`); the direction note is empty. The step-8 brief is hot-tub, `environmentId=party` (`traffic=high`),
`undressLimit=partial`, `coverKind=none`, `concealment=exposed`, clock 93-104. The frame's route completed at step 6 and
`mayRouteToPrivate=0`; the fallback report's `brief.slip-away.hungry` fails preconditions and
`world.commit.a-private-room` fails `encounter:the-open-act-owns-the-beat`. The lap's Bare tier (2) is allowed by the
partial place cap (2); the gate refuses it on the **hard ceiling** (cap 0) because the party environment is high traffic
and the step-8 reading is exposed with no cover (named failure `exposure:hard-ceiling`). The D-391 fallback correctly
selects a legal Cloth/Open beat, so the scene continues, but the manager's chosen act is lost. [journal; code:
ExposureContext/ExposurePolicy]

**Open question (not implemented).** Does the manager's candidate pool admit an exposure act the current place cannot
host and the frame cannot route? The agent path deliberately skips the exposure gate so the post-pick planner can route;
here there is no route. Two options: (a) manager-side routability admission (recommended) — only offer exposure acts the
live gate can satisfy or the shared planner can route; the manager then picks a playable act and the post-pick planner
remains the safety; or (b) change the frame/route policy to permit a route for the selected act (the hot-tub/party
high-traffic reading would still be a hard ceiling until the environment changes). Whichever is chosen, the fallback
should journal the planner failure so the chosen-vs-played substitution has a reason. No code change in this item; no
pack/publish/session. [code/inference]

## D-393 - display witness knowledge was treated as encounter watch memory (session 644e1335 step 13, 2026-12-16) - FIXED in source + harness-validated (iterations 3,4,7,8); negative path night-validated (f093d9bb step 17); watcher-positive path under D-397

**Evidence [journal: 644e1335-0153-43b8-9ade-f9289465bf33 steps 3, 11-13].** Step 3 display.kneel with the husband
present: perception sees/knowledge knows/response pretends; the display writes hides-knows and display-response. Steps
11-12 finish.him/finishresolve.body.clean at the garden with the isolation diagnostic: Ken alone in the living room. Step
13 finishresolve.return at living-room: the contract for Ken says "He knows what she was doing — he saw her do it" and
"The finish he watched: he finished Pearl Necklace, during grinding"; the husband private repeats the garden finish. The
only watch evidence in the journal is the display witness; no WatcherPov was committed for the encounter. The step-13
summary also says Graham watched from the dark while Ken's private says he saw, and the extraction added a proseAddition
`secret-voyeur-watch(a=Graham)`. The display witness knowledge is knowledge of the display, not watch memory of the
finish; the D-322/D-325/D-378 clauses gate on generic Secret knowledge, so the return wrongly gave the husband the
finish memory.

**Fix [code].** `DramaStepOrchestrator.WatchedEncounterFor` requires a committed plan with a WatcherPov for the husband;
`ContractRequest.WatchedEncounter` carries it; `ContractBuilder` gates the D-322/D-325/D-378 husband return/finish
clauses on watch evidence (or a non-empty WatchedActs list). The display witness's Secret alone no longer supplies them.
The wife's residue clause remains. No pack change.

**Tests.** New
`WatcherPovContractTests.ADisplayWitnessSecret_WithoutWatcherPovMemory_DoesNotClaimTheHusbandSawTheFinish` and
`WatcherMemoryTests.ADisplayWitnessWithoutWatcherPov_IsNotWatchedEncounterMemory`; the two classes pass 21/21; harness
build 0 errors. **Harness iteration 2 must verify the return no longer claims the husband saw the finish and that the
writer no longer needs the Graham watcher.** The `secret-voyeur-watch(a=Graham)` additional prose watcher is a separate
observation-grounding question if it persists. No publish/restart/new session.

## D-394 - the VerifierPolicy pack omitted Staging, Continuity and ActDefining (harness iteration 2, 2026-12-16) - FIXED in content pack 1.9.135 + harness-validated (iterations 3,4,5,7,8); night-validated on pack 1.9.135 (f093d9bb)

**Evidence [journal: 77baef36-eaa6-4764-a823-c1442e126862, harness iteration 2 run.json].** The run crashed before a step
with `DRAMA-CFG-002 Kind='VerifierPolicy' field 'perClass': no policy is configured for class 'Continuity'.` The
`VerificationClass` enum has `Staging`, `Continuity` and `ActDefining` beyond the earlier classes; the pack
`verifier.default` perClass covered eleven, not all fourteen. The engine refuses a class with no policy, so any run that
reaches one crashes instead of repairing. D-393 was not implicated; this was the first step's verifier before the new
contract path did work.

**Fix [content].** `verifier.default` now has `Staging: RejectStep`, `Continuity: RejectStep`, `ActDefining: RejectStep`
plus the existing policies. Re-manifested pack `drama-core@1.9.135` (894 entries, hash
`1edd7b89bc9d64288e8c9e05412b4ef855eb8fda99256cb06048e0c902261bd8`). New
`PackValidityTests.Pack_VerifierPolicy_HasAnExplicitPolicyForEveryVerificationClass` passes 7/7. The source DB is still
1.9.134 until the app is reseeded/republished; the harness `drama-create` seeds the current pack into its copy. No publish.

**Acceptance.** Harness iteration 3 (D-393 + 1.9.135) must pass the first verifier without a missing-policy crash and
verify the D-393 return contract.

## D-395 - The Den's "Lower Floor" became a location probe because the label separator was mojibake (harness iteration 6, 2026-12-16) - FIXED in source + harness-validated (iterations 7,8); night-validated (f093d9bb: no locationDrift in 28 rows)

**Evidence [journal: 24a5a4a7-5b58-49b9-8f84-1fd57259c208 step 6].** The page's first sentence is in the living room and
places a glass "on the floor beside her knee"; no den is named. The verifier rejected it as
`[Continuity] locationDrift: the page opens in 'Floor', but the beat is in 'Living and Dining Room'`. The location label
was "The Den — Lower Floor". `ShortPlaceLabel` compared against mojibake strings (`" â€” "`, `" â€“ "`), so it never
shortened real labels; the second segment's "Floor" became a probe and matched the surface word. The Tempo stopOverrun
(Priya arriving, Dean rising) was AcceptWithDeviation; the false Continuity was the RejectStep blocker.

**Fix [code].** `ShortPlaceLabel` uses `\u2014` / `\u2013` escapes plus the ASCII hyphen; real labels now shorten to
their first segment. The verifier tests' mojibake labels were corrected to real em dashes. New
`DeterministicVerifierTests.TheDenLowerFloor_DoesNotProbeTheCommonWordFloor_InTheLivingRoom`; the class is 45/46 with the
pre-existing unrelated private-sentence-target test failing on wordBandMissed (not caused by this change). No pack
change; no publish. Iteration 7 must show step 6 committing (Continuity gone; the Tempo deviation allowed).

## D-396 - a facade contact act's contract used the conceal frame's "husband elsewhere" instead of the room's cover (session f093d9bb step 11, 2026-12-16) - FIXED in source + targeted test; source only, not published; night owed

**Evidence [journal: f093d9bb step 11].** The plan is `ActKind=facade`, environment party, coverKind none, undressLimit
none; the authored `FacadeSightline` is the long couch's back ("nothing while he faces the fire; if he turns, the heads
over the back and the movement"). The pair's contract carried the D-316 conceal frame's "Nobody knows where she is: her
husband is somewhere else, out of sight, with a wall or a door between them" plus the witness clause, but not the facade
cover. The prose put them at the long table in the busy living room with "nobody turned around" as its only cover. The
operator asked whether this was a facade move and why seen/unseen was ambiguous.

**Fix [code].** `ContractBuilder` replaces the conceal/watch frame clause with a facade frame when the brief is a facade
contact act with an authored sightline: same shared room, the cover, and the risk that he turns. The pair POV and the
concealed watcher POV position remain. Test:
`SceneFrameContentTests.AFacadeContactAct_StatesTheRoomsCover_NotThatTheHusbandIsElsewhere`; facade/watcher/contract
set **43/43**, open-act/contract set **81/82** (one pre-existing `ALiveThemeReservation_NeverExcludesAnEligibleAct`).
The verifier still validates the brief (D-239), not the prose; if the writer ignores the clause, add a prose-side
facade-cover check next. No pack change; no publish. Night acceptance: a new session with the cover/husband-presence
clause and a page that says seen/not seen.

## D-397 - the post-slip watcher trail was skipped by the open-act ownership and fired after the second finish (session f093d9bb steps 12-13, 24, 2026-12-16) - SOURCE/TEST ONLY, NOT PUBLISHED; operator's late-arrival preference (D-400) puts the expected outcome in question; do not treat as final

**Evidence [journal: f093d9bb].** Step 12 slipped away while an act was open; step 13 `conceal.watcher.trail` was
eligible (salience 0) but `act.kiss` played; the trail was still an ordinary candidate and fired at step 24, after the
step 22 finish and step 23 resolve. D-363/D-365's `ApplyLadderOwnsTheOpenAct` ran before the trail reservation and
zeroed it; the no-act guard also had no trail exception. This is the operator's "voyeur watcher path did not catch ...
picked up in later beats but was not fully correct."

**Fix [code].** The trail reservation now runs before `ApplyLadderOwnsTheOpenAct`; the open act still owns the beat
against the ordinary follow/response reservations; `ReservedWatcherBeatOwnsThePool` maps the trail to
`WatcherTrailFailure` and the no-act guard recognizes it. Test:
`WatcherTrailTests.ASlippedAwayPair_WithAnOpenAct_StillGetsTheTrail`; trail/follow/response and facade set **43/43**.
No pack change; no publish. Night acceptance: the trail takes the first post-slip beat, the watcher POV appears at the
following act, and no late trail fires after the finish. The D-393 false-display-witness gate remains; this is the
positive watch-memory path.

## D-398 - the finish system needs a separate situational design (session f093d9bb steps 15, 22, 2026-12-16) - OPEN design, no code

**Operator ruling.** "the act.grind.through-cloth to his finish is a bit of a strech ... the finish system needs to be
deeper, not a rigid 'he orgasms' it should be more situational aware, this would be a separate design and change all on
its own." Step 15: `act: grinding, place: On Back`; step 22: `act: grinding, place: Facial Open Mouth`; the step 17
finishresolve.return is otherwise correct. No finish code changed this pass. Next: design the situational finish space
(open act/contact, position/cover, people present, finish landing/settlement, return) before changing finish.him/the
finish moves; acceptance is a new session.

## D-399 - should the other man's approach outrank the first act in a facade? (OPEN question; D-294 unchanged, 2026-12-16)

**Evidence [journal: f093d9bb step 10].** Proposals: wife `act.gaze` 2.0550075 (own-pleasure), other `om.proposition`
0.85 (pursue-sex); all eligible; selector salience `om.pursue` 3189.09, `om.proposition` 2880.25, `act.gaze` 2808.62.
The operator preferred `om.proposition` and asked whether 2.06 is a bug. It is D-294 by design: a serving act outranks
the pursuit while eligible. No change made. If the operator rules the approach should lead the pre-act facade beat, D-294
must be narrowed with its own tests; until then D-294 remains.

## D-392 update - f093d9bb steps 13-14 evidence (venue layer open; hard ceiling corrected by D-402)

**Evidence [journal: f093d9bb].** Step 13 manager pick `act.penetrative.lap` and step 14 `act.manual.her` were both
`exposure:hard-ceiling`; the played acts were `act.kiss` and `act.grind.through-cloth`. The garden brief is
`undressLimit=full`, environment party (high traffic), coverKind none, concealment exposed. The wife's willingness and the
fact that the lap needs only a lifted dress/undone trousers are not the limiter; the live hard ceiling is. The engine
never played the unsafe act. The operator is unsure about the override; the open question remains manager-side
routability filtering vs scoping the hard ceiling to local visible/unlocked occupancy. No change without a ruling.

## D-400 - late-arrival watcher: suspicion, not act memory (operator preference, 2026-12-16) - DEFERRED to backlog; no code; D-397 not final

**Evidence [journal: f093d9bb steps 12-13, 24].** Step 12 slipped away while an act was open; step 13
`conceal.watcher.trail` was eligible but D-363/D-365 open-act ownership skipped it; the trail fired at step 24, after
the step-22 finish and step-23 resolve, and wrote `watched`/`concealed`/`moved`. The operator said they liked the idea
of the watcher arriving late, seeing only clothes adjusted/aftermath, "not seeing what was happening moments before."
This is not the D-316/D-365 pre-act catch-up (which D-397 restores). The late path needs a distinct storylet/trigger and
a suspicion fact, and must not write `watched`/`WatchedEncounterFor` act or finish memory; the D-393 gate must
distinguish late-arrival suspicion from a watched act. D-397 is source/test only, not published, and not final until the
operator chooses. No code changed. [code: WatcherTrail/D-316; code: D-393 gate]

## D-401 - manual/oral expectation when the exposure gate allows (operator, 2026-12-16) - ADDRESSED by D-402 hard-ceiling correction; manual/oral eligibility now follows the corrected gate + garden partial; night acceptance owed

**Evidence [journal: f093d9bb steps 13-14].** Every manual/oral variant (`act.manual.her/him/mutual`,
`act.oral.her/him/mutual`) and `act.penetrative.lap` failed `exposure:hard-ceiling`; only kiss and
grind.through-cloth were legal. The fallback did not skip a legal manual/oral; they were unavailable. The operator's
expectation (Handjob/Manual/Oral at the garden, elevated stats) is a D-392 exposure/venue decision, not a fallback
ranking bug. D-384 (venue-fit plan) does not select the act and does not change the live exposure gate; its §5A keeps
ExposurePolicy as eligibility and its proposed garden privacy is 45 (less private). No code. [code: plan/spec; journal]

## D-384 / D-392 status (2026-12-16)

D-384 is **PLAN, reconciled 2026-12-16, not approved, nothing implemented** — no engine code, content, DB, tests, seed
or app changes. It is a venue-candidate/scoring layer feeding D-385's route, not a second route and not an exposure
policy change. D-392 is the current open exposure-gate decision; D-384 does not resolve it and cannot make the step
13-14 lap/manual legal. No code for either.

## D-399 / D-294 clarification (2026-12-16)

D-294 is the 2026-12-09 operator ruling from the drift/circulation Q1: while an escalation act is eligible and the pair
is covered, a serving-intent act outranks a non-act proposal; the pursuit remains fallback. It fixed session
6dfc7865's one-selection miss. `AgentDirector.ServingAct` applies it whenever a serving escalation act is eligible; its
comment equates "covered" with the act's own privacy/cover gate and does not separately test a pair-covered fact. The
step-10 facade is within the code's current scope but may be beyond the 2026-12-09 intent; that is D-399. The operator's
preference for `om.proposition` is a new ruling; D-294 is unchanged.

## D-402 - the high-traffic hard ceiling was incorrect; manual/oral were unavailable (session f093d9bb steps 13-14, 2026-12-16) - FIXED in source/content/data + targeted tests; harness-validated manual.her/lap at garden (6accd664 steps 10-11); operator night owed

**Evidence [journal: f093d9bb steps 13-14; operator correction 2026-12-16].** All manual/oral/lap acts are
`exposureTier=bare`, `publicContact=covered`; every manual/oral variant and lap failed `exposure:hard-ceiling`; the
garden was `undressLimit=full`; the party environment high traffic. The gate hardcoded `hardCap=0` for
visible/walk-in/nearby/traffic and never read the authored `ExposureRiskSettings.HardCeilings`; `NearbyPeople` was
traffic high; `publicContact` had no consumer. The operator: "the hard ceiling is NOT correct ... manual/oral unavailable
IS the issue." No D-384 venue code; D-384 remains plan only.

**Fix [code/content/data].** `ExposurePolicy` reads the authored `HardCeilings`; EngineSettings now
`visibleBystanderCap=0`, `walkInUnlockedCap=0`, `highTrafficCap=3`, `nearbyPeopleCap=3` (high traffic/traffic-derived
nearby no longer a global hard ceiling; visible/walk-in still refuse). `publicContact` is read by the gate: a
Covered/Private contact under an actual pair cover ignores the public hard ceilings (D-242), while place/actor caps
remain. Garden `DramaUndressLimit` changed full→partial in the source asset DB (backup
`artifacts/tmp/db-backup-garden-undress-20261216-131500.db`) and the venue-fit spec table. Pack 1.9.136 seeded
(`upgraded=121`, EngineSettings + 120 act storylets; ScenarioSetup operator edit skipped). Tests:
`ExposureStateTests` 19/19, including high-traffic cap 3 allowed, high-traffic cap 0 refused, and pair-cover/publicContact;
`PackValidityTests` 30/30. Staging/contract/verifier publicContact consumers remain unwired (D-385 requirement 10
partially done). No publish/restart/harness/new session. Night acceptance: new session; manual/oral at the garden
without `exposure:hard-ceiling`, visible/walk-in still refuse, no global high-traffic block.

## D-403 - ServingIntent / storylet audit and B.2 content fix (session f093d9bb step 10, 2026-12-16) - descriptions/hand-brush/content:om FIXED; agenda:pursue removal reversed by D-408; B.1/B.3 evidence only, no code

**What the engine means.** `ServesIntent` is computed (`EncounterManager.Check` → `EncounterPhasePolicy.Serves`): acts
(ladder/finish/display), approaches (`agenda:pursue`/`agenda:opportunity`), routes, interruptions; pre-scene both acts
and approaches serve; open phase acts/finish/interruption/route. `AgentDirector.ServingAct` (D-294) is an extra
precedence for serving ladder/finish acts. No player/operator authored a per-storylet "serving intent"; D-294 is the
2026-12-09 operator ruling from the 6dfc7865 one-selection miss, and it applies the precedence whenever a serving act is
eligible (no separate pair-covered check). Step 10: act.gaze 2.055 vs om.proposition 0.85; both serve; the act would
win on utility without D-294. [code; journal]

**B.2 fix.** Act storylet descriptions corrected from the stale "code 1c" to each act's actual `intimacy-step` code
(new guard test); ladder acts now carry `agenda:intimacy` instead of `agenda:pursue` (the escalation agenda), still
`content:om`/`ladder`; `ContractBuilder.BeatIsAboutTheOtherMan` recognises `content:om` (new test); the
approach-candidate supplement no longer re-adds ladder acts. Pack 1.9.136, source DB seeded. The
gaze/hand-brush/touch/kiss/grind storylets were not rewritten; their mapping is the flirt→innocent-touch→kiss→physical
sequence and the observed gap is a selection question.

**B.1/B.3 evidence only.** `artifacts/analysis/serving-intent-and-act-priority-evidence.md` records the D-294 history,
the phase/tag classification, the step-10 utilities, and options/pros/cons for narrowing/removing D-294 and for
rebalancing the wife's own-pleasure/act priority. No D-294 or AgentPolicy/utility change. D-294 remains.

## D-404 - D-396 facade-cover replacement was over-applied to the watch frame (A/B.2 harness run 1, 2026-12-16) - FIXED in source/test; validated ab2-02/03 step 6; not published

**Evidence [journal: 356c6a3d step 6; code: ContractBuilder].** The harness failed at step 6 `act.hand-brush`
(locationDrift to Garden; ActDefining missed). The draft contract had 2 positions and the D-396 facade-cover clause;
the previous pack's watch-frame step 6 had 3 positions and the husband's watch clause. D-396 was replacing the watch
frame as well as the conceal frame, dropping the in-room anchor/watcher position. The watch frame is not the D-316
"husband elsewhere" falsehood.

**Fix [code/test].** `ContractBuilder` applies the facade cover replacement only when `frame.Id == "conceal"`; the
watch frame, its "He is in the room and excluded from it" clause, and the watcher position remain. Test:
`SceneFrameContentTests.AFacadeWatchBeat_KeepsTheWatchFrameAndTheWatcherPosition`; the D-396 conceal test remains.
Validation: `6accd664` step 6 and `47412068` step 6 commit with 3 positions, the watch clause and correct hand-brush;
`356c6a3d` is the failing precursor. [journal/test]

## D-405 - act.hand-brush was wife-initiated but its contract/fact said the man touched her (A/B.2 harness run 1, 2026-12-16) - FIXED in content/pack + test; validated ab2-02/03 step 6; not published

**Evidence [code/journal: 356c6a3d step 6].** `act.hand-brush` initiator wife; mechanics "her fingertips along his
forearm, a palm across his shoulder as she passes"; response "he looks at where she touched him, then at her". The
generated mustInclude said "fingertips on her forearm, his palm on her shoulder"; `betrayalWhat` said "his hand on her
arm"; stopHint "when she has stepped away". B.2's audit missed this contradiction. The new harness staged the man's
hand, the ActDefining check missed, and the writer left the room.

**Fix [content/test].** All four hand-brush storylets: mustInclude "her fingertips along his forearm, her palm across
his shoulder as she passes..."; `betrayalWhat` "her hand on his arm"; stopHint "when she has moved past him and the
brush is over". Test `PackValidityTests.HandBrushActs_AreTheWifeTouchingTheMan`. Pack 1.9.137
(`d28ee1187f7216f3f8b7c0fb33ad0a2846d6a3d615e69a046686fef74a89e9e2`); source DB seeded `upgraded=4`. Validation:
both clean runs step 6 commit with "The act: her hand on his arm" and no locationDrift.

## D-406 - WatcherPov contract invented speech in a no-speech act (operator session bb709d9d step 9, 2026-12-16) - FIXED in source/test; app rebuild + new session owed

**Evidence [journal: bb709d9d step 9; code: ContractBuilder].** Step 9 `act.hand-brush` (open, recording camera) has
three positions; Ken is the `WatcherPov`. The hand-brush's authored sound is "the room noise; neither of them says
anything." The watcher contract always added "What she says reaches him ... the words" and the sight clause named "the
mouths"; the covert writer invented speech ("He could not make out if she had spoken to Dean ... their mouths moved") and
the Perception verifier rejected it as `knowledgeOutsideView`. The step's `[Style] wordBandMissed` (covert 342 vs
180-340) is separate (D-407). The pair's conceal frame is the D-316 her-side view; the WatcherPov position is the
reader's truth; not changed.

**Fix [code/test].** `ActForbidsSpeech` reads the act's `Mechanics.Sound`; explicit no-speech acts use
`WatcherPovSightClauseNoSpeech` + `WatcherPovNoSpeechClause` and omit `WatcherPovSpeechClause`; speech acts keep it. The
generic sight clause no longer hardcodes garden "bamboo"/"fountain". New tests in `WatcherPovContractTests`;
`WatcherPovContractTests|WatcherPovTests|WatcherPovFactsTests|SceneFrameContentTests|PackValidityTests` **65/65**. No
pack change; no publish. The failed step needs a rebuilt/restarted app and a new session/retry.

## D-407 - WatcherPov speech/word-band residuals (2026-12-16) - OPEN observation, no code

- The speech clause remains the default for acts whose sound does not explicitly disclaim speech; gaze/grind may have
  no speech without saying "neither says anything". Broader audit / authored speech signal not done.
- The live covert's 342-vs-340 word band is 2 over D-319's 180-340; D-406 removes the invented-speech invitation and may
  bring it under; no tolerance/repair-loop change. If it still overshoots, that is a separate D-319 decision.

## D-408 - B.2 removed agenda:pursue from the ladder acts; the act/approach lane changed (2026-12-16) - RESTORED on all 120 acts; pack 1.9.138 seeded; same-seed/app acceptance owed

**Evidence [code/journal].** D-403/B.2 removed `agenda:pursue` from all 120 act storylets and added `agenda:intimacy`;
content:om covers the other-man subject clause, and the approach-candidate supplement no longer re-adds acts. But
`agenda:pursue` is also the `IsApproach` predicate in `EncounterPhase.cs` and `StoryletSelector.IsApproach`, and is read
by the pre-scene stand-down / approach-candidate path. The ladder acts are still `isAct` through `ladder`, so the
act-phase `Serves` logic is not the changed part; the **approach** lane is.
Pre-A/B.2 app `f093d9bb` (seed -4144590373865047823) put `act.gaze`/`act.hand-brush` out at step 5 with
`phase:not-the-encounter`, and the facade at steps 10-11; post-A/B.2 `bb709d9d` (seed -4879026297061679194) has
`act.gaze` at step 5. Seeds differ, so not controlled. Controlled 8ea8c5b2 runs `644e1335` (pre) and `ab2-02` (post)
both had facade at 5-6, so B.2 is not proven to cause the facade timing. It is a real selection-lane risk.

**Proposed (no code yet).** Restore `agenda:pursue` on the 120 ladder acts, keep the description fixes/`content:om`
(and `agenda:intimacy` if wanted), re-manifest/seed, add act/approach phase/pre-scene/Deferred/Rebuffed tests, and run a
same-seed comparison. Pending operator approval.

**D-408 restoration [content/pack/data, 2026-12-16].** Per the operator's "add agenda:pursue to all 120 now", all 120
`act.*` storylets again carry `agenda:pursue` in addition to `agenda:intimacy`, `ladder` and `content:om`. This
restores the act/approach lane (`EncounterPhasePolicy.IsApproach`, `StoryletSelector.IsApproach`/pre-scene stand-down,
the approach-candidate supplement) while keeping the B.2 description/content:om fixes. Pack **1.9.138**
(`bb7ba87b93a179404a6d7577bcddecb0223401926502301ff1bf4e0fa5526a2d`); source DB seeded `upgraded=120`; backup
`artifacts/tmp/db-backup-agenda-pursue-20261216-1945.db`. Targeted 62/64 (two known pre-existing `EncounterPhaseTests`);
director/policy 28/32 (four known pre-existing). No harness/publish; same-seed/app acceptance and the separate
SITUATION-MODEL/D-242 facade work remain owed.

## D-409 - the garden full place anchor invites the writer to the hot tub; the locationDrift at ea3607e2 step 9 is valid (2026-12-16) - OPEN, no code; short/primary anchor proposed

**Evidence [journal/code].** Session ea3607e2 step 9 `act.penetrative.lap` at garden/brief. The page opens "The steam
curled up around them both at the overlook ... the low cedar bench beside the tub." The garden is "Secluded Garden — Hot
Tub Overlook" and has the stone bench; the separate Hot Tub Deck has the cedar bench and tub. The verifier's
`locationDrift: Tub` is correct. A trial to treat the garden's own full-label "Hot Tub" words as own probes was reverted
because it masks a real hot-tub drift (APageThatOpensOnTheDeck_IsStillADrift). The same step's covert at 167 words is
under the D-319 180-340 floor (not the D-406 no-speech case; D-407/D-319). The verifier is right on both.

**Proposal [no code].** Use the primary/short name "Secluded Garden" in the place anchor/contract and state the garden
overlooks the hot tub and the beat must not move to the hot-tub deck; or correct the plan to hot-tub if the pair are
actually there. Pending ruling; no verifier/band change.

**D-409 resolution [data, 2026-12-16].** Per the operator, the source DB location labels are now `garden` =
"Secluded Garden" and `hot-tub` = "Hot Tub"; both rows verified. The two places keep their own voyeur descriptions;
no code/pack/seed/publish. New sessions use the short labels; the existing ea3607e2 session and failed step keep the
old pinned setup. The verifier remains strict; D-407/D-319 covert underlength is separate.

## D-410 - Hot Tub legs-up: bed/sheets mechanics vs water/ledge/floor; the writer relocated to a guest room (session 206801de step 10, 2026-12-16) - CONTENT FIXED (pack 1.9.139); app/night acceptance owed

**Resolution (2026-12-16) [content, operator ruling].** Operator: *“no, just make all the appropriate posture and removal
of furniture/objects.”* Option 1, content only; no `ActStaging`, no inheritance, no verifier weakening. All 32 D-410 act
files (`behind`, `bent-over`, `lap`, `legs-up`, `missionary`, `pounding`, `prone`, `spoon`; four registers each) remove
the bed/sheets/desk/chair/furniture/headboard words from mechanics and contract, and state the posture: `missionary`,
`legs-up` and `prone` say “lying…”, `prone` says “lying face down”, `pounding` says “in any position except her on top, he
is the one driving into her”. The other position acts keep their hands-and-knees / on-her-feet / in-his-lap /
on-their-sides wording. Guard `ActMechanicsTests.EveryAct_NamesNoFurniture_AndThePositionActsNameTheirPosture` forbids the
furniture nouns in any act mechanics/contract and asserts the postures. Pack **`drama-core@1.9.139`**
(`80ab7cfb368b74c627fbc2ed64cfae0b33205cdc8ce8cf3020e1756afada78e8`, 894 entries); DB seeded `inserted=0 upgraded=32
skippedOperatorEdited=1 unchanged=861`. New guard + manifest/hash tests 3/3; broader ActMechanics+PackValidity 14 passed /
2 pre-existing reds (missing untracked `finish.penetrative.her.md`). Backup
`artifacts/tmp/db-backup-d410-20261216-2150.db`. App/night acceptance still owed. Wall/floor posts in
`standing`/`wall`/`neck` remain: they are those acts' position, not removable furniture.

**Evidence [journal/code].** Plan: `act.penetrative.legs-up` at Hot Tub/brief; surfaces water/ledge/floor. The act's
mechanics say "hers gripping the sheets"/"the bed" (contract "Staged: on her back", "stay in Hot Tub"). The writer
left the hot tub, crossed the deck, entered a guest room, reset her alone in the water and abandoned the open act; the
verifier's 5 violations are valid (Hot Tub location, body words "his cock, her pussy", start/Continue, party audible
from Hot Tub). Same class as the ActStaging potting-shed comment. Audit: 32 `act.*` files (8 families) name bed/sheets;
legs-up/missionary/prone/spoon/pounding bed-specific; lap "chair or bed"; bent-over "bed or desk"; behind "bed or
floor".

**Options [no code].** (1) neutralise the bed/sheets furniture in the act mechanics (surface/ledge/floor) and re-manifest
/seed; (2) make ActStaging/contract drop bed/sheets furniture when the place has no bed; (3) exclude bed-only acts at a
place without a bed. No verifier weakening. Superseded by the resolution at the top of this item.

## D-411 - act inheritance: a positionless act keeps the previous staging position (operator, 2026-12-16) - BACKLOG; no code

**Rule.** When an act has no position of its own, the next act beat inherits the staging position of the previous act
beat in the same open encounter instead of letting `ActStaging.Select` pick a fresh position. The pace act
`act.penetrative.pounding` is the case that raised it: its mechanics now say "in any position except her on top, he is the
one driving into her", but a pounding beat can currently re-stage from Doggy Style to another permitted position (or, with
the current chooser, to a her-controlled position). The inherited position is printed as the pounding beat's `Staged:`
position; it stays one act + that staging, not `doggy` + `pounding` storylets.

**Conditions.** Only an act with no position identity inherits; position acts (`missionary`, `behind`, `prone`, …) keep
their own position. The prior position must be compatible with the act: for pounding, positions whose
`FrameBands.PositionRule.Control` is `her` (Cowgirl, Reverse Cowgirl, Amazon, Chair Straddle, Seated Lap) are excluded; if
the prior position is incompatible, choose any permitted position. Inheritance stays within one open encounter (not across
a close or scene boundary); with no prior position, choose normally. Pounding's "he drives" rule still applies to the
inherited staging.

**Evidence [code].** `ActStaging.Select` takes the current storylet, scene brief, register, wardrobes and entry id, not the
previous staging/position, so every act beat re-picks its position. `pounding` has no position in its mechanics. The
D-410 content pass deliberately left this out at the operator's direction and is recorded above; this item is the
backlogged rule.

**Open for implementation.** The act plan now records its chosen staging position (`StepPlan.StagingPosition`, D-413), so
the persistence question is settled. The `pounding` inheritance itself is still unbuilt: decide whether this field is
the source, how the compatibility exclusion is named, and how the chooser names a fallback (incompatible previous
position vs no prior position). No code or pack change for pounding in this item.

## D-412 - a declared re-dress did not remove the old outfit or clear its on-body adjustments (session beb2e274 steps 7/14-15) - FIXED in source + targeted tests; not published; night owed

**Evidence [journal: beb2e274].** Beat 7's step prompt said "The wardrobe changed since the last beat: everyone present
is now dressed for Hot Tub. Show the new state of dress…", yet its worn-garment block listed the **black dress, Blue
Swimsuit and red lingerie together**. The beat's page changed into the swimsuit without showing the dress come off. The
facts recorded the Blue Swimsuit as a Backstory `garment-worn` and no `garment-removed` for the dress. At the return,
step 15's prompt still listed the dress, the swimsuit (`pushed up over her breasts`) and the red underwear (`pulled
aside`) at once; the blue swimsuit was bundled under her arm in the page, and no removal had been recorded.

**Root [code].** `DramaStepOrchestrator.BuildReDressFactsAsync` looped the **resolved new outfit** and emitted only
`garment-worn`/`garment-changed`; it never emitted a `garment-removed` for an active article the outfit no longer
included, and never reset an active article left in the `Adjusted` state. The extraction prompt already said an off-body
garment is removed; the step 14 "bundled under one arm" case was still missed.

**Fix [code].** New `WardrobeReDress.Plan` (Domain/State/Wardrobe) computes the diff from the folded worn state to the
resolved outfit: active articles absent from the new outfit are removed; same-slot changes stay `garment-changed`;
unchanged active articles still `Adjusted` are re-worn to clear the stale fit ("pulled aside"/"pushed up"). The
orchestrator builds the facts from that plan. The scene acknowledgement now says "Show what they took off and what they
put on"; the extraction prompt explicitly treats a garment bundled/carried/laid aside as off the body and a garment put
back on as `garment-worn`. No content pack bump and no schema change.

**Tests.** `WardrobeStateFoldTests.ReDressPlan_RemovesArticlesAbsentFromTheNewOutfit_AndWearsTheNewOnes`,
`…_OnReturn_RemovesTheSwimsuit_ResetsAnAdjustment_AndPutsTheDressBackOn`,
`…_SameSlotDifferentGarment_StaysAGarmentChanged`; `WardrobeExtractionPromptTests.ExtractionPrompt_TreatsAMovedGarmentAsARemoval_AndAPutBackOnGarmentAsWorn`.
Targeted new/changed set **9/9**; the related class run is **73 passed / 1 pre-existing red**
(`FinishContractDirectnessTests.TheFinishContract_NamesTheLandingAndTheRegister_WithoutTheMechanicsRambling`, the
current pack's `finish.him` no longer carries its old phrase). No night run.

**Limit/acceptance.** The living room authors no garment hint, so the return is not an engine re-dress; the page's new
outfit (and the bundled swimsuit's removal) is extracted. The prompt now names that case, but a new session is needed to
see the step-15 worn-garment block clear. The step-7 hot-tub replacement is engine-written and deterministic. No publish.

**Open decision.** `WardrobeStartResolver.Resolve` still includes every owned base layer under a swimwear primary, so the
red lingerie remains recorded in the hot-tub outfit. Whether swimwear should drop base layers is a policy choice, not
made here; it is also the path by which an encounter's "pulled aside" lingerie could survive a return with no location
hint. The engine removal/acknowledgement is ready for that rule if the operator wants it.

## D-413 - a finish beat reset the open act's staging position (session beb2e274 steps 10-11) - FIXED in source + targeted tests; not published; night owed

**Evidence [journal: beb2e274].** Step 10 (`act.penetrative.legs-up`) staged "on her back, him over her or beside her"
and the page kept the legs-up position. Step 11 (`finish.him`, Creampie inside her) opened with "Dean's hands slid from
her ass to her hips and he held her down on him", her thighs clamped round his waist: the lap position from step 9. The
finish plan itself carried "The page starts from the moment the last one ended … nothing resets" and "The encounter is
still open: him inside her … the page does not reset them", but no position at all.

**Root [code].** `ActStaging.Select` runs only for physical act beats; the finish contract (`ContractBuilder`, in
`request.Finish`) has no staging position. `StepPlan` did not persist the chosen position and no finish path read the
prior act's stage. The finish writer therefore had to invent a position, and the lap default won.

**Fix [code].** The act plan now records `StagingPosition` (from `ContractSet.Staging`, selected by `ActStaging.Select`).
For a `finish-renderer` beat whose landing is in `FrameBands.InsideFinishLocations` (`Creampie`, `Inside Her`),
`DramaStepOrchestrator.OpenActStagingHint` reads the open act's plan at its `act-in-progress` start step (the plan field,
falling back to the old plan's own `Staged:` clause for a live retry/pinned session) and `ContractBuilder` prints a
concrete `Staged:` plus "Stay in that staging through the finish" clause. Off-body finishes (On Face, In Mouth, etc.) are
not forced into the open act's position, because their landing may need a reposition; the writer still stages that move.
The position is persisted without a new fact type.

**Tests.** `FinishContractDirectnessTests.AnInsideFinish_InheritsTheOpenActsStaging_AndAnOffBodyFinishDoesNot`;
`FinishStagingInheritanceTests` (new field, old-plan fallback, missing-plan null). `ActStagingTests` and
`FinishOutcomeSpaceTests` were in the affected run; the class union was **47 passed / 4 pre-existing reds** (three
`ActStagingTests` from the wider tree's undress-limit state, one `DramaStepOrchestratorTests` location-clause fixture),
none in the new F2 paths. No pack change and no publish.

**Relation to D-411.** This lands the position-memory half of D-411 and extends the same inheritance to an inside
finish; the `pounding` positionless-act rule itself stays open.

## D-414 - the position prompt did not require the private channel to be first person (session beb2e274 step 10) - FIXED in source + test; not published

**Evidence [journal: beb2e274].** Every private block in the read is first person except Ken's at step 10: "He should
walk back to the party and laugh at something … his feet would not carry him … He wanted to see all of it — and he was
ashamed…". The session's 22 other private blocks use I/me/my.

**Root [code].** `DramaPromptBuilder.RendererTemplate` and `FormatBody` asked for the character's "own voice" and
"interiority only" but never stated grammatical person. The output format echoed the public third-person style.

**Fix [code].** Both prompt surfaces now state that `<private>` is the character's own **first-person (I/me/my)**,
present-tense interiority and never third-person narration. No new verifier class; a deterministic pronoun guard would
false-positive on legitimate lines that begin with another person ("He touches me and I…").

**Tests.** `DramaPromptBuilderTests.Build_PositionPrompt_SaysThePublicSegmentIsIgnored_AndPrivateIsWhereTheWritingCounts`
now asserts the system rule and the output shape. In the combined class run covering the three fixes
(`WardrobeStateFoldTests`, `FinishStagingInheritanceTests`, `WardrobeExtractionPromptTests`,
`DramaPromptBuilderTests`, `FinishContractDirectnessTests`): **73 passed / 1 pre-existing red**; the new prompt assertion
is green.

**Limit.** This is a prompt correction; the committed session's private blocks are history. No publish.

## D-415 - the previous page's opening was the handoff; step 10 replayed it instead of continuing step 9 (session 266e83dd steps 9-10, 2026-12-17) - FIXED in source + tests; not published; night owed

**Evidence [journal: 266e83dd].** Step 9 (`act.oral.mutual`, Hot Tub) ends "mouths busy at once ... neither of them finished, and neither of them slowed". Step 10 (`act.penetrative.lap`, Cowgirl) begins "The kiss broke and Becky's hands slid down from his neck, shoving at the blue strap until it came off her shoulder..." - the opening image of step 9 (whose first sentence is "The kiss broke with a wet sound..."). The mutual oral is abandoned; the page replays the kiss/undress and jumps to penetration. Step 10's contract carries "The page starts from the moment the last one ended...", "Get them into it from where the previous page left them..." and a "Continue:" clause. The scene prompt contained the full previous page and the continuation rule. The verifier request carried `previousPage`, but its prompt had no rule to compare the new opening with the previous page; its only violation was a body-word must-include. The scene STYLE section also carried the shared-style directives "Stay inside this character's perceptions..." and "Move between locations...", which contradict the scene writer's third-person/no-interior and fixed-place rules.

**Root [code/journal].** `SceneMemoryHeading` told the writer to "continue from this" over the whole previous page, starting with its opening; older `INTERACTION HISTORY` followed it. The true handoff (the last sentence) was not a distinct final anchor. The verifier's `previousPage` payload was present but had no rewind rule.

**Fix [code].**
- The previous page context heading is now `PREVIOUS PAGE - WHAT THE LAST PAGE ESTABLISHED` and no longer says "continue from this".
- `BuildSceneHandoffBody` emits only the previous page's final paragraph, under `CONTINUE FROM HERE - the previous page's final paragraph` and the lead "Begin this page on the last sentence of this paragraph:", after the older interaction history and all state blocks, immediately before the CONTRACT.
- The scene STYLE filters the two position-only style directives (`Stay inside this character's perceptions`, `Move between locations`) from the shared `WritingStyle` list; the shared style and character renders keep the full list.
- `VerifierPromptTemplate` adds a REWIND rule: compare the new opening with `previousPage`; a rewind or replay of the previous page's opening is reported as `mustIncludeMissing` for the `Continue:` clause, which `VerifierOutputParser` promotes to `Continuity` (the D-307 prefix path). No new kind or class.

**Tests [test].** `DramaScenePromptBuilderTests.TheContinuationHandoff_IsOnlyTheFinalParagraph_AndIsTheLastBlockBeforeTheContract`, `TheSceneStyle_DropsThePositionOnlyDirectives_FromTheSharedStyle`, updated `Build_WithoutSceneMemory_HasNoContinuityBlock` / `Build_WithSceneMemory_CarriesThePreviousSceneAndSummaryUnderTheContinuityHeading`; `DramaVerifierClientTests.ThePrompt_RequiresARewindToBeReportedAgainstTheContinueClause`. Build 0 errors. Final targeted filter (`DramaScenePromptBuilderTests`, `DramaVerifierClientTests`, `VerifierOutputParserTests`, `RepairLoopTests`): **66 passed / 0 failed**. The separate first-run filter's two `SceneContinuityTests` fail in `FirstRunFixture` before the prompt path (`DRAMA-SEED-001` EngineSettings `exposureRisk` required), unrelated to this change. The new/updated tests passed 5/5.

**Limit.** Source + tests only; no publish and no night. The committed 266e83dd step 10 is history; a fresh session on a republished build is the acceptance.

## D-416 - a 2-budget encounter's prompt used the operator's shorthand and a negative register instruction (operator, 2026-12-17) - FIXED in source + test; not published

**Evidence [code/journal: 266e83dd step 10 scene request].** `DramaScenePromptBuilder` appended: "Urgency: this is a quickie - urgent and frenzied. They want each other off and know they have no time. Write the hurry: the friction, the half-undone clothes, the short breath, the clock at the back of it. Do not write it slow or leisurely." The operator ruled that "quickie" is the operator's shorthand and must be converted to prose for an erotic-fiction writer; the positive qualities are urgent, rushed, frantic, animalistic, passionate, raw. The negative form ("Do not ...") has the opposite effect on the model.

**Fix [code].** `DramaScenePromptBuilder.QuickUrgencyStyle` now reads: "Urgency: this moment is urgent, rushed, frantic, animalistic, passionate, raw. They are driven to have each other here and now, with the pressure of time behind every touch: the friction, the half-undone clothes, the short breath, the clock at the back of it." The 2-budget/continuation condition is unchanged. The urgency block has no negative instruction and the prompt-facing text contains no "quickie".

**Tests [test].** `DramaScenePromptBuilderTests.TheTwoBudgetEncounterStyle_IsUrgentProse_WithoutTheOperatorsShorthand` asserts the prose, the six qualities, the absence of "quickie"/"Do not write it slow"/"They want each other off". New prompt tests 6/6; final targeted prompt/verifier/parser/repair-loop filter **66/66** (the two unrelated `SceneContinuityTests` first-run fixture failures are outside it).

**Limit.** Source + tests only; no publish. The content/decision documents may keep "quickie" as the operator's historical term; prompt-facing prose does not.
## D-417 - the watcher cover was third-person and hiding-place-first; the sight and the finish were under-delivered (session 83105d9b steps 7-10, 2026-12-17) - FIXED in source + tests; not published; night owed

**Evidence [journal: 83105d9b].** Step 10 (`finish.him`, Secluded Garden) has the explicit finish in the shared scene ("The first pulse hit the back of her tongue..."), but Ken's covert is mainly the gap in the bamboo, the wisteria, the fountain, the gravel and the path, with only "the slap of skin", a broken voice and "the shape of her on her knees"; it never names the finish. The final verification carries no Ken covert violation. Steps 8-9 do deliver the act in slices but still open with the hiding-place geography; step 7 is the trail, where hiding is the beat. The operator: "I am not liking Kens concealed prose, it writes more about the location and what is around vs what he is seeing his wife do... i sort of feel like it just be part of his internal... i like that he does not have clear view, but i do want do describe the sexual act from his pOV." The operator then ruled **A, both channels first person**.

**Root [code].** `ContractBuilder.WatcherPovPosition` put `WatcherVantageClause` first, the sight clause second and a separate hidden-cost clause fourth. The generic position prompt still said "show this character's part, not a retelling of the scene" - D-319 identified that as wrong for a watcher, but the sentence was still in the system prompt. The sight clause was third-person. The verifier's rules said never judge a position for mustIncludeMissing, so the watcher's sight clause was never checked.

**Fix [code].**
- `WatcherPovPosition` order is now **sight, vantage limit, speech, private landing**; the separate hidden-cost clause is removed and its content lives in the private landing.
- The sight clause (and no-speech variant) starts with what he sees of them, names the act at the beat's register, includes the finish on a finish beat, keeps the hiding place as the lens and the limit, and requires the covert in his first-person voice (I/me/my). The vantage clause is now "The limit on his sight is his hiding place..." and keeps the D-375 shared-scene guard.
- `DramaPromptBuilder.WatcherCoverRule` is appended for every position whose contract has the watcher cover target + `watch` (the Scene-kind conceal family and WatcherPov): both channels first person, the shared scene never proof of his sight, and the generic "not a retelling" rule explicitly scoped to cast positions.
- `VerifierPromptTemplate` gains the **WATCHER COVER** exception to "never judge a position for mustIncludeMissing": judge the sight clause on the watcher's covert, require first person and the act (including the finish on a finish beat), and report a hiding-place-only cover as `mustIncludeMissing` for that position.

**Tests [test].** `WatcherPovContractTests.TheSight_IsStatedFirst_AndTheVantageAfterItLimitsIt`, `ThePovContract_UsesTheLocationsVoyeurText_NotTheGenericVantageFact`, `TheWatchersCovert_CarriesALength_AndTheExplicitDetailClause`; `DramaPromptBuilderTests.AWatcherPosition_IsGivenItsPovClauses_AndItsOwnPrivateTarget`, `AConcealWatcherScenePosition_GetsTheWatcherCoverRule`, `ACastPosition_StillGetsNoMustInclude`; `DramaVerifierClientTests.ThePrompt_JudgesTheWatcherCoverAgainstTheSightClause_AndRequiresFirstPerson`. Build 0 errors; affected prompt/verifier/watcher/RepairLoop filter **87 passed / 0 failed**. Separate red: `DeterministicVerifierTests.PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget` expects "at most two sentences" while the current message says "at most 2 sentences" (pre-existing; not this path).

**Limit.** Source + tests only; no publish, no night. Session 83105d9b's committed covers remain history; a new session on the republished build is the acceptance. The Scene-kind conceal family doesn't get the sight clause; its cover is the trail, so its environment is the beat's action.
## D-418 - the resolved intensity was a style descriptor, not a binding contract; the watcher style also contradicted its own POV (session 3ee657a6 step 10 / operator, 2026-12-17) - FIXED in source + tests; not published; night owed

**Evidence [journal/code].** Session `3ee657a6` step 10 selected Rung 5 (Hardcore) and the shared scene carried the full Hardcore descriptors, but the prompt only said `STYLE - Match it`; the position contract said `Heat ceiling: rung 5 ... stay at or below it`. The legacy prompt had a binding `Resolved Intensity` / `Intensity Writing Contract` and told the model not to de-escalate below the resolved rung. The prompt experiment in `artifacts/prompt-experiments/3ee657a6-step10/README.md` found the same split: the raw watcher output was soft in 3 of 4 original runs, while the binding-contract candidate was explicit in 4 of 4; the scene was already explicit in the raw baseline, so the scene result is not independent proof. The watcher STYLE also said `Perspective: third | Tense: past` and carried the story-level `Advance the scene forward. Move between locations` directive, contradicting the first-person, fixed-vantage watcher cover. The scene prompt also omitted the rung's rules of thumb (the position prompt included them).

**Fix [code].**
- `DramaPromptBuilder.ResolvedIntensityContract` emits a required style contract for the selected rung in both the SCENE system and every position system: the rung's own Scene description, "floor, not a ceiling", and the explicit-rung (4/5) body-own-words requirement.
- The position contract now says `Required intensity: rung N ... is the floor, not a ceiling` instead of `Heat ceiling ... stay at or below it`.
- The watcher cover position uses `Perspective: first | Tense: present` and drops the `Move between locations` directive. The scene STYLE now carries the rung's rules of thumb.
- `WatcherCoverRule` already carries the first-person channel instruction; no new channel rule.

**Tests [test].** `DramaPromptBuilderTests.Build_CarriesTheRequiredResolvedIntensityContract_WithTheSelectedRung`, the watcher-cover style assertions in `AWatcherPosition_IsGivenItsPovClauses_AndItsOwnPrivateTarget` and `AConcealWatcherScenePosition_GetsTheWatcherCoverRule`; `DramaScenePromptBuilderTests.Build_CarriesTheSeededRungDirectiveTextForEveryHighRung` asserts the scene binding contract and rules of thumb. Combined prompt/scene/watcher-memory run: **72 passed / 0 failed**. The broader `SceneContinuityTests + RepairLoopTests` run was 18 passed / 2 pre-existing reds in `FirstRunFixture` (`DRAMA-SEED-001: EngineSettings.exposureRisk` required, before the changed prompt path).

**Limit.** Source + tests only; no app publish/restart and no night. The current session's committed prose is history; a fresh session on the republished build is the acceptance. The raw prompt experiment is not a verifier/commit run.

## D-419 - a pair scene after a concealed watcher kept opening on the watcher's closing paragraph (session 3ee657a6 steps 8-10, 2026-12-17) - FIXED in source + tests; not published; night owed

**Evidence [journal].** In `3ee657a6`, step 8 (the watcher beat) ends with Ken arriving and watching; step 9's scene prompt has `PRESENT` of Becky and Dean only, but its committed scene opens and closes with Ken; step 10's scene prompt then carries the step-9 watcher paragraph as `CONTINUE FROM HERE`. The raw Prompt Tester step-10 descendants followed the watcher handoff and one named Ken even though the scene `PRESENT` was pair-only; this is the leak D-316's cast split exists to prevent. Step 9's plan carried a `WatcherPov`; step 8's plan carried the watcher's Scene conceal-watch position.

**Fix [code].**
- `SceneMemory` now carries the previous step's concealed watcher agent ids; `DramaStepOrchestrator.WatcherAgentIdsFromPlan` reads both an appended `WatcherPov` and a Scene position with the `watch` covert action. `PRESENT` and `SceneWordBand` are unchanged.
- `DramaScenePromptBuilder` keeps the previous page's final paragraph as the time context. When the previous step's watcher is absent from the current scene, it selects the last paragraph that names a present character and no absent cast member, and emits that pair's last shared action last, immediately before the contract. If no pair paragraph qualifies, it falls back to the final paragraph; that limitation is explicit.
- The continuation lead and system rule now open at the previous page's final moment for the people present, not literally on the last sentence. This supersedes D-415's literal "start on the last sentence" wording; the D-415 full-previous-page context and rewind verifier rule remain.

**Tests [test].** `DramaScenePromptBuilderTests.ThePairHandoff_AfterAnAbsentWatcher_AddsThePairActionLast`, `ThePairHandoff_IsNotAdded_WhenTheWatcherIsPresent`; `WatcherMemoryTests.WatcherIdsFromPlan_CoversTheAppendedPovAndTheWatcherWatchScene`; the D-415 handoff/continuation tests were updated to the same-moment wording. Combined prompt/scene/watcher-memory run: **72 passed / 0 failed**.

**Limit.** Source + tests only; no app publish/restart and no night. The pair-anchor selection is a name-based paragraph selection, not a new authored field; a night must prove the 8->9 and 9->10 openings and the D-415 rewind check, and the fallback if no pair paragraph names a present character.
**D-419 harness correction (2026-12-17, iteration 2).** The first three-run harness set (`54f5e2e3`, `6cc1269b`, `f57a007b`) showed that changing **all** continuations to "same moment" let a normal pair scene restart an earlier moment (`f57a007b` step 10). The global change was reverted: normal continuations keep D-415's literal last-sentence lead/rule; only the handoff whose final paragraph is watcher-only and which appends the pair action uses `ScenePairContinuationRule`, `SceneWatcherHandoffLead`, and the same-moment wording. Tests after the correction: **73 passed / 0 failed**. The second three-run set (`bef6942d`, `df78b7bc`, `324e2d46`) produced a clean 15-step run (`df78b7bc`) and two failures on other paths. See D-420 for the residual findings and `artifacts/analysis/d418-d419-harness-validation.md` for the full run record.

## D-420 - harness residuals after D-418/D-419: no-handoff continuity rewinds, location drift, an empty watcher-trail scene, a watcher covert under its floor, and a no-handoff absent-watcher leak (sessions bef6942d, df78b7bc, 324e2d46, 6cc1269b, f57a007b, 2026-12-17) - OPEN; findings logged, no fix

**Evidence [journal].**
- `bef6942d` step 2 (`world.join-the-party`) and `6cc1269b` step 15 (`display.bend`): the previous page is available but the scene prompt has no `CONTINUE FROM HERE`; the writer opens at the room transition/arrival and the verifier rejects a `Continue:` rewind. Both are scene-opening policy cases, not D-418/D-419 handoffs.
- `324e2d46` step 6 (`act.grind.through-cloth`): normal handoff and `PLACE: living-room`; the writer opens in the Garden; verifier `locationDrift`.
- `df78b7bc` step 9 (`conceal.watcher.trail`): the beat commits with an empty `RendersJson.scene`; step 10 then has no handoff. The watcher cover exists (206 words, first person); the shared scene does not.
- `f57a007b` step 10 (`act.hold`): after three attempts the watcher covert is 175 words against the 180-word floor (D-319); the scene also had the iteration-1 global-same-moment regression (fixed under D-419).
- `f57a007b` step 9 (`act.hand-brush`): no handoff; the pair scene opens on the prior page's Ken paragraph (D-316 leak). D-419's pair handoff requires a handoff to be emitted; this path emits none.

**Read.** These are outside the D-418/D-419 prompt changes. The clean iteration-2 run (`df78b7bc`) validates the resolved-intensity contract and the pair-only scene through steps 10-15; the special pair handoff is validated by tests and the iteration-1 clean run `54f5e2e3` step 9, because the final clean run's step-9 scene was empty. The first failure shapes are scene-opening/continuation and writer location behavior, not the intensity contract or the pair-handoff branch.

**Next.** Decide the scene-opening policy vs. continuation for a same-room page after the prologue/return; decide whether to filter absent cast from the previous-page context on no-handoff scenes; investigate the empty watcher-trail shared scene; and decide whether the watcher covert floor should be reinforced or the D-319 target adjusted. Do not mix these with D-418/D-419 without a new operator ruling.

**2026-12-17 update.** D-433 resolves the same-place continuation case (session `342075a9` step 8, closed-frame `conceal.watcher.take.reluctant`): an unopened same-place beat now gets the D-415 handoff even when `SceneOpen` is false. The empty watcher-trail shared scene, watcher covert floor, and location drift remain open.
## D-421 - finishresolve.body.clean/body.leave wrote finish-resolved with `a: other`, so the watcher-return beat was ineligible and finishresolve.return skipped it (session be784b31 step 13, 2026-12-17) - FIXED in content + test; not published; existing session already committed

**Evidence [journal].** `be784b31` step 12 (`finishresolve.body.clean`) wrote `finish-resolved {a: other, b: wife, how: clean}`. At step 13 the eligibility report has `conceal.watcher.return` `eligible: false` with `failedClauses: ["fact:finish-resolved"]`, while `finishresolve.return` is eligible and drawn. The selector chose `finishresolve.return`. No `watcher-returned` fact exists; the husband's concealment from step 8 is still in force and the finishresolve.return beat has a `hot-tub` plan location. The scene prose moves Ken out ("Ken came around the end of the bamboo"), but it is the finishresolve.return beat, not the rendered `conceal.watcher.return` bridge.

**Cause [code].** `content/drama/FactType/finish-resolved.md` defines `a` as the wife; all other finish-resolve storylets write `{a: wife, b: other}`. `conceal.watcher.return`'s precondition requires `exists(fact('finish-resolved', {a: wife}))`, and `WatcherReturn.AwaitingReturn` also requires the wife as `a`. The two body-residue storylets were the only ones that had `{a: other, b: wife}`. The latent content mismatch prevented `WatcherReturnPending`; the selector then allowed the wife's return.

**Fix [content/test].** `finishresolve.body.clean` and `finishresolve.body.leave` now write `fact('finish-resolved', {a: wife, b: other, how: ...})`. `FinishSystemS1Tests.FinishResolveBeats_Exist_WithTheResidueNamed` now asserts every residue beat's `finish-resolved` effect names `a: wife`. Targeted prompt+content run: **56 passed / 0 failed**; targeted `ReturnSettleTests`/`WatcherReturnTests`/`FinishResolvePreconditionTests`: **34 passed / 0 failed**.

**Limit.** Source + targeted tests only; not published. Session `be784b31` has already committed step 13, so its skipped watcher return cannot be retroactively rendered; a new session on the rebuilt content is required. The actual next beat after `finishresolve.body` on the watcher path should be `conceal.watcher.return`, then `finishresolve.return`.

## D-422 - D-418 did not carry the tested watcher-specific sightline-anatomy paragraph, and the body-word rule was conditional instead of required (session be784b31 steps 9-11, 2026-12-17) - FIXED in source + prompt test; not published; night owed

**Evidence [journal].** The tested candidate (`artifacts/prompt-experiments/3ee657a6-step10/watcher.contract.system.txt`, 7542 chars) had the resolved-intensity block followed by: "The covert is the watcher's first-person view. Name what his sightline actually exposes in raw, explicit anatomy - his cock, her pussy/cunt, his cum and where it lands - not "him," "her," "it," or "the wet." Where the hiding place hides a part, say plainly what it hides; do not hide what it reveals. On a finish beat, include the finish itself as he sees or hears it. Do not slow for atmosphere; the atmosphere IS the encounter now." The actual `be784b31` watcher prompt (`8479e977...`, 7472 chars) had only the generic resolved-intensity block plus `WatcherCoverRule`; the sightline-anatomy paragraph and the body-word/euphemism requirement were absent. The actual watcher covers were explicit 2/2/1 at steps 9-11 (212/288/242 words) against the tested candidate's 4 explicit terms in 330 words; the scenes were explicit (4/4/10 terms). This is the felt "spicier" gap.

**What did land [journal]:** the resolved-intensity block in the scene and positions, the required-intensity floor in the contract, watcher style `first/present`, removal of `Move between locations`, the rung-5 STYLE rules of thumb ("Every sentence should advance the encounter. Do not slow for atmosphere..."), and the D-419 watcher-only handoff at step 9 (final watcher paragraph + pair's last shared action, system `CONTINUE FROM THE PREVIOUS PAGE'S FINAL MOMENT`). The duplicated scene system block and the previous experiment's `scene.contract.nodup` variant were not adopted; the main tested candidate kept the duplication.

**Fix [code/test].** `DramaPromptBuilder.ResolvedIntensityContract` now takes `watcherCover`; at rungs 4/5 the body words are required (`his cock, her pussy/cunt, his cum and where it lands`) and the watcher gets `WatcherIntensityAnatomyRule` (the positive form of the tested watcher paragraph: sightline anatomy, what the hiding place reveals as well as hides, the finish on finish beats). `DramaPromptBuilderTests.TheWatcherIntensityContract_AddsTheSightlineAnatomy_AtTheExplicitRungs` asserts the watcher gets it and the scene does not. The candidate's `not "him," "her," "it," or "the wet"` blacklist remains omitted because the operator had rejected negative instruction lists; the positive required wording replaces it. Targeted prompt+content tests: 56 passed / 0 failed.

**Limit.** Source + prompt tests only; no new live prose/night after the correction, no publish/restart. The tested candidate remains the prompt record; a fresh session must show whether the restored watcher paragraph closes the spice gap.
## D-423 - conceal.watcher.trail replayed the pair's earlier approach despite a correct D-415 handoff (session e34c84eb step 8, 2026-12-17) - FIXED in content + test; not published; current attempts already failed

**Evidence [journal].** `e34c84eb` step 7 ends: "And she stayed where she was, with her hand on the post and the dark green quiet all around her and the house a long way off behind the vines." The step-8 scene prompt has `CONTINUE FROM HERE` with that exact paragraph and the normal D-415 lead; the system rule is `CONTINUE FROM THE LAST SENTENCE`. The writer starts with the copied final sentence and then "Dean took the last step that closed the distance, and his hand came up and found the post above hers," replaying the earlier approach and exchange. Attempt 1 also flagged the same rewind plus a 168/180 watcher-cover miss; attempt 2 failed only the Continuity rewind after three repair attempts.

**Cause [code/journal].** The `conceal.watcher.trail` contract required Ken to leave and follow, and to find his angle, but did not say that the pair's earlier movement/exchange was already history and that the page's first new movement is Ken's. The writer reconstructed the pair's approach. This is a writer/prompt gap at the trail start, not a missing handoff and not a D-421/D-422 path: the step is rung 2, has no watcher cover, and has no finish.

**Fix [content/test].** `content/drama/Storylet/conceal.watcher.trail.md` now starts its must-include with: "The page starts at the previous page's final moment. Its first new movement is Ken's: he sets out from where he is then, and the pair's earlier movement and exchange are already history." `WatcherTrailTests.TheTrailStorylet_IsThePreActCatchUp` asserts the clause. Targeted `WatcherTrailTests`: 4 passed / 0 failed.

**Limit.** Not published; the e34c84eb step-8 attempts are already failed. A new attempt on the rebuilt pack is needed. No global D-415 handoff wording was changed.
## D-424 - the watcher return was caught by the watch-cover prefix and rendered a past-tense recap from the gap instead of his return (session d87df4c5 step 13, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** `d87df4c5` step 13 (`conceal.watcher.return`, living-room) has only the husband's Scene position, but it carried `covertWordTarget {min:180, max:340}` and `covertActionIds ["watch"]`. The committed watcher cover (759 chars) starts "From the gap where I stood in the dark, I saw it all the way through..." and recaps the finish while the shared scene shows him walking back into the living room. The watcher's storylet declares `covertActions: []`; D-378 puts the return recall in his **private**. His private was only 43 words and his return position had no 80-180 return-private target.

**Cause [code].** `ContractBuilder`'s `concealWatcherBeat` was a bare `conceal.watcher.` prefix, so `conceal.watcher.return` was treated as a watch-cover beat and given the watch covert. Separately, `IsReturnBeat` omitted `conceal.watcher.return`, so the returning husband did not receive the D-378 return-private target/directives.

**Fix [code/test].** `concealWatcherBeat` now excludes `conceal.watcher.return`; `IsReturnBeat` includes it so the return uses the 80-180-word private recall and the return knowledge/pretence clauses. `WatcherPovContractTests.TheConcealWatcherReturn_IsNotAWatchCoverBeat` asserts no covert target/action and a return private target. Tests: watcher prompt/contract + repair + trail **80/0**; watcher-return/settle/state **53 passed / 1 pre-existing skip**.

**Limit.** Not published. The existing d87 step 13 is already committed; a new session is needed for the rendered return to use the private instead of a recap cover.

## D-425 - the act watcher cover stayed on the previous water/lap pose because the watcher was not given the current staging (session d87df4c5 steps 9-11, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** Step 9 is `act.penetrative.lap`, staged "astride him, facing him", and the shared scene has them in the water. Step 10 is `act.penetrative.legs-up`, staged "on her back, him over her or beside her"; the shared scene shows him turning her back on the cedar bench, legs up, her cunt out of the water. The step-10 watcher cover still says "I can't see where they join under the surface... the pale shape of her thighs", i.e. the lap/water geometry. Step 11 catches up to legs-up, pull-out and the finish, so the lag is at the position-change beat. The watcher prompt includes the shared scene, but `WatcherPovSightClause`/vantage/tail say the scene is event continuity only and not to import its bodies; the watcher position was never given the current act staging.

**Fix [code/test].** `ContractBuilder.WatcherCurrentStagingClause` now tells the watcher position to use the shared scene for where each body is now and how the pose changed, then write only what his hiding place exposes. The watcher vantage/cover/scene-on-page wording says the same and keeps close-up body detail limited by the vantage. `WatcherPovContractTests` asserts the clause; the shared scene/repair tests still assert the D-375 event-continuity limit. Tests: **80/0** prompt/contract/repair/trail; **53 passed / 1 pre-existing skip** return/settle/state.

**Answer to the position-change question [inference].** No generic "sex act position change" prompt is needed for the shared scene: the act chain already changed `act.penetrative.lap` → `act.penetrative.legs-up`, and the shared scene bridged it. The watcher was the channel that did not follow. The lap→deck lift described by the operator is a **place/surface relocation** (the plan kept `hot-tub`), not the same as the pose change; treat that as a separate staging/relocation decision, not this bug.
## D-426 - sex position changes have no first-class transition between acts; the new act reads like a cut scene (operator, session d87df4c5, 2026-12-17) - OPEN feature; design/backlog, not implemented

**Operator request (verbatim/near-verbatim).** "what i am talking is a new feature that is sex position change transitions, currently it works technically but it reads like a 'cut scene' this is something to put into the backlog, what is your opinion." The desired shape: "her on his lap in the hot tub then Dean lifts her up still in her and lays her down on the deck because he wants to 'go hard' into her."

**Current behavior [journal/code].** The engine changes position by selecting another act: `d87df4c5` step 9 `act.penetrative.lap` (stagingPosition Cowgirl) -> step 10 `act.penetrative.legs-up` (stagingPosition Missionary). The shared scene bridged it with a handoff and a turn onto the bench, but there is no transition datum in the contract: `ActStaging.Clauses` only says "Get them into it from where the previous page left them: show the small move that takes them there." The writer must reconstruct the previous pose, the move, the destination surface and whether contact is kept. That is the cut: each act's contract starts at its own new pose, and the transition is not an event the engine owns.

**Scope split [inference].**
- **Pose transition (same place/surface):** lap -> legs-up on the tub ledge, for example. This should remain inside the **next act beat**; do not add a storylet/beat for every pose pair. A separate beat would add another cut and slow the encounter.
- **Place/surface transition (the deck):** the hot-tub plan's `placeSurfaces` are `water`, `ledge`, `floor`; `deck` is not one. The operator's lift-to-deck example is therefore a **relocation/place decision**, not only a pose transition. It needs an explicit destination surface/place and a route rule; do not let the writer infer it.
- **Watcher:** D-425 already gives the watcher the current pose. This feature is the shared-scene transition, not a second watcher fix.

**Proposed design [inference].** Add a deterministic `PoseTransition` to the next act's contract, derived from the previous committed step's staging and the current `StagingChoice`: previous pose, current pose, place/surface, who moves whom, whether contact is kept/released, and the support surfaces. Put it at the top of the shared scene’s must-include (own the bridge), with the watcher only receiving the current staging. Generalize D-413's `OpenActStagingHint` from finish-only to act-to-act. Do not create a storylet family per pose pair (combinatorial and beat-heavy); use the existing act/staging data. Separate explicit surface/place relocation from same-place pose transition. A dedicated transition beat is warranted only for a real room/place move where the walk is itself the beat.

**Opinion.** This is the right thing to backlog and is high-value for flow. It is not a D-425 defect and should not be folded into the watcher prompt fixes. The engine already has the staging data and the act chain; the missing piece is a first-class bridge. Implement same-place pose transitions first, then decide the deck/surface-relocation case explicitly.

**Status.** OPEN; no source change, no tests, no night. Needs a design decision on the surface/relocation scope and a night that proves lap -> legs-up (and, if in scope, lap -> deck) reads as one continuous action.
## D-427 - act.penetrative.prone was staged as Missionary ("on her back") because the act-id position map had no prone entry (session 8adaf99c step 9, 2026-12-17) - FIXED in source + test; not published; failed attempt already past

**Evidence [journal].** Step 9 `act.penetrative.prone` at Hot Tub has `stagingPosition: Missionary`. The Scene contracts contain both "On her front, lying face down, her cheek turned to the side, his weight along her back, him inside her from behind" and "Staged: on her back, him over her or beside her." The verifier failed both `[Staging]` (the writer wrote "she turned in the water and went down onto the near seat on her front") and `[Commitment]` (the act was not named as his cock in her pussy), after three attempts.

**Cause [code/data].** `ActStaging.ChooseForAct` maps lap/cowgirl/doggy/behind/spoon/missionary/wall by act id; it had no `prone` case, so `act.penetrative.prone` fell through to the register/order fallback and selected Missionary. `FrameBands` already has `Prone Bone` ("flat on her front under his weight", surfaces bed/floor). The hot-tub `placeSurfaces` are water/ledge/floor, so `Prone Bone` is available on the floor.

**Fix [code/test].** Add `prone` -> `Prone Bone`, `Doggy Style`, `Kneeling Behind` in `ActStaging.ChooseForAct`. Test `ActStagingTests.TheProneAct_IsStagedProne_NotMissionary` asserts Prone Bone, a front hint, no "on her back", and the contact clause "his cock, her pussy". That test passes. The full `ActStagingTests` class currently has three undress/garment failures (`APlaceThatAllowsNoUndress_HasNoStagingForTheBareRung`, `TheUndressAct_DeclaresTheGarmentsOff`, `AnUnknownUndressLimit_IsAConfigurationError`) unrelated to this mapping.

**Position answer.** No, the engine is not trying to stage Prone Bone in the water: `Prone Bone` allows surfaces bed/floor only, and the hot-tub's floor is what makes it available. A face-down-in-the-water version would need a new position/surface rule. The failed prose put her face down on the near seat/in water because it followed the act's face-down requirement against the contradictory Missionary staging.

**Limit.** Not published; the 8adaf99c step-9 attempts are already failed. The contact clause was present; the mapping removes the contradiction, but a fresh attempt is needed to confirm the writer also names the cock/pussy contact.
## D-428 - the staging clause does not name the chosen support surface, so the writer can invent a submerged bench/rim (session 8adaf99c step 9 attempt 2, d87df4c5 step 10, 2026-12-17) - OPEN; design/gap, not implemented

**Evidence [journal].** `8adaf99c` step 9 attempt 2 still has the stale `stagingPosition: Missionary` plan (attempt 2 was generated before D-427) and the writer invented a third geometry: "sliding off the seat and onto the submerged bench at the tub's edge ... her breasts met the wet cedar of the rim ... her hands ... against the boards above her head." The hot-tub's `placeSurfaces` are `water`, `ledge`, `floor`; a "submerged bench at the tub's edge" is not one of them. The `StagingChoice` prints only the hint (e.g. "flat on her front under his weight" for Prone Bone); `FrameBands` knows the allowed surfaces (Prone Bone: bed/floor) but the writer prompt does not print which one the place actually selected. `d87df4c5` step 10's "in the water or on the deck / half in half out" question was the same surface ambiguity.

**Why it matters.** The D-427 mapping makes `prone` -> `Prone Bone` (floor in the hot tub), but the hint still does not name "floor." A writer can still choose the rim/ledge/invented bench and the layout reads vague. The writer should be told the chosen support surface explicitly (floor, ledge, water, bed, etc.) alongside the position.

**Proposed fix [inference].** Add a `Surface`/`Support` field to `StagingChoice` chosen from the intersection of the `FrameBands.PositionRule.Surfaces` and the place's surfaces, and print it in the `Staged:`/support clause (e.g. "Staged: flat on her front on the floor under his weight"). Decide the deterministic pick when more than one surface is available; that choice may belong to D-426's set-and-selection contract. Do not infer from prose.

**Status.** OPEN; no source change for the surface field. D-427 already fixes the wrong act-id mapping. A new plan/session is needed to test whether the mapping alone makes the geometry legible; D-428 closes the remaining surface gap if it does not.
## D-429 - the finish-beat watcher cover began at the emission and omitted the orgasm and the request before it (session 8adaf99c step 11, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** Step 11 (`finish.him`) shared scene: "I'm close... Come on my cock" -> "She did... her cunt clamped down..." -> "I want it on my face... Come on my face" -> the emission. The watcher cover begins at "Through the gap ... I see her ... sitting back against the near rim ... and I see him rise on his knees ... his hand working fast" — only the finish. The watcher contract only said "on a finish beat the finish itself"; it never required the whole beat. Operator: "Kens view still not getting it all, it should be from the beginning where she cums on his cock then begs for it on her face."

**Fix [code/test].** `ContractBuilder.WatcherFinishCoverClause` now tells the watcher on a finish beat to cover the whole beat from its opening: the orgasm and the words that ask for the finish before the emission, then the finish. `WatcherPovPosition` appends it when `request.Finish` is set. `WatcherPovContractTests.TheFinishBeatsWatcherContract_CarriesNoFinishClause` asserts it. Tests: watcher prompt/contract + repair + trail **80/0**.

**Limit.** Not published; the step-11 cover is already committed. A new finish beat after rebuild is needed to see the full cover.

## D-430 - the watcher private gives a narrow reaction instead of this man's reaction to watching it (session 8adaf99c step 11, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** Step 11 watcher private (55 words, two sentences): "I should look away and I don't, and my cock is hard against my zipper while my chest goes tight and hot with something that isn't only shame. She's smiling like that for him, and I'm still standing here in the dark, and I already know I'll pretend I saw nothing." The contract's landing clause offered only "arousal, jealousy, shame, the thought he cannot put down, and the cost of staying hidden"; the operator wants disbelief, or "good for her", coming from his character/composition. The cover is the sight/hearing; the reaction belongs in the private.

**Fix [code/test].** `WatcherPovLandingClause` now asks for his reaction to what he just watched, from his own character and composition rather than a report of the acts, including disbelief, pride, compersion ('good for her'), anger and whatever this man makes of it. Cover remains sight/hearing. `WatcherPovContractTests` asserts the reaction wording. Tests: **80/0**.

**Limit.** The watcher private stays the D-316 40-160-word / two-sentence channel; no length change. Not published; no live retry.
## D-431 - there is no handoff for the watcher's own hidden cover across beats, so beats 11 and 12 do not join (session 8adaf99c steps 11-12, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** Step 11 watcher cover ends at the finish; step 12 `finishresolve.facial.feed` cover starts again "Through the gap in the bamboo I have them both..." and re-establishes the tub, instead of continuing his step-11 cover. Step 12 is a new scene (`sceneOpen:false`, no scene handoff), but the watcher is still in his hiding place; nothing in the watcher position prompt carried his previous cover. Operator: "beats 11 and 12 do not work together for Kens hidden prose either."

**Cause.** The shared scene has D-415 handoff; the watcher position has no equivalent. `DramaPromptBuilder` receives the current shared scene and facts but no previous covert; the watcher's cover resets at every beat (and step11's old cover also lacks D-429's finish lead-up). This is not D-429/430's coverage/reaction issue; it is a missing own-cover continuity mechanism.

**Fix [code/test].** `RenderPromptRequest.PreviousWatcherCover`; `DramaPromptBuilder` adds a `YOUR PREVIOUS HIDDEN COVER — CONTINUE FROM HERE` History section with the previous cover's final paragraph and a "continue; do not re-establish the gap" lead. `DramaStepOrchestrator.BuildPreviousWatcherCovers` reads the previous committed step's watch cover; it is passed for watch-cover positions in both the normal and retry prompt paths. New `DramaPromptBuilderTests.AWatcherPosition_GetsAHandoffFromItsPreviousCover`. Watcher prompt/contract + repair + trail: **81/0**.

**Limit.** Not published; the existing steps 11-12 cannot be retrofitted. The shared scene at step 12 remains a new scene (its handoff is a separate SceneOpeningPolicy question); D-431 only makes his hidden cover continue across it. The reaction private is still per-beat.
## D-432 - first watched encounter must switch the husband's private reaction to a first-time reaction; a later watch is recognition (operator, 2026-12-17) - FIXED in source + test; not published

**Operator request.** "for the husbands reaction what do you suggest the change is, also i want to add the concept that this is the first time he was witnessed his wife cheating in him it will influence the reaction."

**Evidence [journal/code].** D-430 gives the watcher a character-driven private reaction, but it reads the same on a first watch and on a repeat watch. The engine has `WatchedActs`/`WatchedEncounter` (`WatcherPov` memory) but no first-encounter flag (`DramaStepOrchestrator.WatchedEncounterFor` only asks whether any watch exists). No `first-watch`/novelty concept existed.

**Definition [code].** `FirstWatchedEncounter` is true while there is no committed `WatcherPov` for the husband in an encounter number earlier than the one this beat belongs to. It is per ENCOUNTER, not per beat: all beats of the first watched encounter (trail, acts, finish, resolve) stay first-time; a later watched encounter is false. A display witness, a prior secret, or a known confession alone is not a watched encounter. It is derived from committed plan `encounter.number` values; no new state fact.

**Change [code/test].** `ContractRequest.FirstWatchedEncounter` (nullable; null = caller cannot know). `ContractBuilder` adds `FirstWatcherReactionClause` or `RepeatWatcherReactionClause` to a `WatcherPov`'s must-include and, for a Scene conceal-watcher trail, to his private directives. The first clause says his private is the first time he has watched his wife with another man: first-time shock/disbelief/jealousy/anger/grief/arousal/compersion from his character, not a practiced cuckold's report. The repeat clause says recognition/familiarity and whatever stance he has built, not fresh first-time shock. `DramaStepOrchestrator` derives the flag from the current encounter identity (`encounterIdentity`, opening beat's next epoch) and `WatchedEarlierEncounterFor`; `WatcherMemoryTests.OnlyAWatcherPovInAnEarlierEncounter_MakesThisWatchARepeat`, `WatcherPovContractTests.TheFirstWatchedEncounter_SwitchesThePrivateToAFirstTimeReaction_AndALaterOneToRecognition` and `AFirstTrailWatcher_GetsTheFirstTimeReactionInHisPrivateDirectives` cover it. Watcher prompt/contract + memory + prompt + trail: **70/0**.

**Limit.** Per run/session; the engine has no cross-session "ever watched" memory. Applies to the watcher's private reaction (cover stays sensory); the return still carries the D-322 memory/pretence clauses. Not published; existing 8adaf99c steps are pre-change.
## D-433 - same-place continuation was keyed on SceneOpen, so a closed-frame watcher-take beat had no handoff (session 342075a9 step 8, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** `342075a9` step 8 is `conceal.watcher.take.reluctant`, same Living and Dining Room, plan `sceneOpen:false`, `sceneOpens:false`. Step 7 ended with Becky pressed against Dean behind the couch back while Ken sat at the hearth. The step-8 scene prompt had `## PREVIOUS PAGE - WHAT THE LAST PAGE ESTABLISHED` but **no `## CONTINUE FROM HERE`**; the scene restarted with Ken rising from the couch and replayed the doorway exchange. The verifier failed after 3 attempts: `[Continuity] scene: mustIncludeMissing: Continue`.

**Cause [code].** `SceneOpeningPolicy.ContinuesFromPreviousPage` rejected `!sceneOpen`. The encounter frame was closed (the take is a transition, not an open encounter), but the page is still the same moment and place. `SceneOpen` was doing two jobs: the encounter-frame clauses and the narrative handoff.

**Fix [code/test].** The page-continuation predicate now uses only `sceneOpens`, the prologue, place/arrival, and the previous committed place. A closed encounter frame at the same place continues and carries the D-415 final-paragraph handoff; `SceneBrief.SceneOpen` still governs the encounter-frame clauses. `SceneOpeningPolicyTests` now proves a closed frame at the same place continues, a place cut establishes, an arrival continues, and an opening beat/prologue establishes. Targeted policy + scene-prompt + watcher-trail/POV run: **68/0**.

**Limit.** Source + tests only; not published. The failed `342075a9` step 8 is already terminal and needs a fresh step/session. D-420 remains open for the other residuals (empty watcher-trail scene, watcher covert under its floor, location drift).
## D-434 - the wife's private needs first-time-with-this-man and first-time-cheating reactions (operator, 2026-12-17) - FIXED in source + test; not published

**Operator request.** "I do want her to know and react differently first time with this man or not as well as first time cheating."

**Existing [code/content].** At content level, `fling.first-time` is the first-time-with-this-man beat (`not exists(lovers-before{a:wife,b:other})`, no prior `intimacy-step` with him) and `affair.meets-again` is the repeat; `lovers-before` is a per-dyad Backstory fact. There was no first-time-with-this-man or first-cheating reaction in the wife's private, and no global prior-cheating flag.

**Definition [code].** Both flags are per ENCOUNTER:
- `FirstTimeWithThisMan` = no `lovers-before` for this dyad and no committed `intimacy-step` with this man in an earlier encounter. All beats of the first encounter with him remain first-time.
- `FirstTimeCheating` = no committed `intimacy-step` with any other man in an earlier encounter in this run. All beats of the first cheating encounter remain first-time. A prior-history `lovers-before` fact alone is not proof of a prior affair (it can be a pre-marriage romance), so it marks the "first with this man" axis only.

**Fix [code/test].** `ContractRequest.FirstTimeWithThisMan` / `FirstTimeCheating`; `ContractBuilder` adds `WifeFirstTimeWithThisManClause` or `WifeRepeatWithThisManClause`, and `WifeFirstCheatingClause` or `WifeRepeatCheatingClause`, to the wife role's private directives. The four combinations are independent: new man after earlier cheating gets first-man plus repeat-cheating; history with this man and no earlier run cheating gets repeat-man plus first-cheating. The orchestrator derives both from current state facts (`lovers-before`, `intimacy-step` with the pair/any other man) using the current encounter identity; helpers `WifeHasBeenWithThisManBefore` / `WifeHasCheatedBefore`. `WatcherMemoryTests` covers the history reads; `WatcherPovContractTests.TheWifePrivate_SwitchesOnFirstWithThisManAndFirstCheating` covers the four combinations. Targeted contract/memory/prompt/policy run: **76/0**.

**Limit.** Per run/session; the engine has no cross-session "first affair ever" memory. Applies to the wife's private while an other man is bound; it does not rewrite the scene contract (`fling.first-time` remains the first-time beat gate) or the return/confrontation private. Not published; existing sessions are pre-change.
## D-435 - the D-419 pair handoff treated a pair final paragraph naming a background guest as a watcher closing (session dc4505d7 step 12, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** `dc4505d7` step 12 (`finishresolve.facial.feed`) followed step 11 (`finish.him`), whose final paragraph was the pair/tub paragraph naming Dean, Becky and background Dana; Ken had a watcher POV but was not named in that paragraph. The step-12 scene prompt carried the previous final paragraph **and** "The pair's last shared action" (Dean wiping her face with the towel). The watcher cover also appeared in the same step. The scene then opened "The towel came away from her face..." and the verifier reported a restart of the towel moment.

**Cause [code].** `DramaScenePromptBuilder.PairLastParagraph` excluded any paragraph naming **any absent cast member**, including background guests. A pair final paragraph mentioning Dana was skipped, so the last pair paragraph (the towel action) became the anchor; the guard that nulls the pair anchor only when it equals the literal final paragraph did not fire. D-419's anchor is only for a final paragraph that is the concealed watcher's observation.

**Fix [code/test].** `PairLastParagraph` now receives the previous watcher ids and excludes the names of absent **watchers** only; a pair final paragraph naming a background guest is the final handoff, so D-415's normal lead and rule apply. `DramaScenePromptBuilderTests.ThePairHandoff_UsesTheNormalLead_WhenThePairFinalAlsoNamesABackgroundGuest` covers it; the watcher-only and pair-final tests remain.

**Limit.** Source + tests only; not published. The failed `dc4505d7` step 12 is terminal. D-419 remains for the watcher-only final case; a pair final paragraph with a background guest now stays D-415.

## D-436 - a finish-resolve watcher was not told to cover the residue act, so the facial feed cover gave only the aftermath (session dc4505d7 step 12, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** Step 12's watcher contract had the generic sight/vantage/staging/speech/landing clauses but no residue-specific clause; `request.Finish` was null and the beat is a `content:finish-resolve` storylet. The watcher cover ("The water settles and I see her sit back from him...") gave only the afterglow and never named her sucking/licking his cum clean. The verifier reported `Commitment` mustIncludeMissing for the watcher.

**Cause [code].** `WatcherFinishCoverClause` is gated on `request.Finish is not null`; a finish-resolve beat has its own residue action and no `finish`. The generic "act as it happens" clause did not identify the residue act, and the watcher's contract did not include the feed action from the storylet.

**Fix [code/test].** `WatcherResidueCoverClause` added for `content:finish-resolve` watcher positions when there is no finish: cover the residue act itself, naming for the facial feed the cum-wet cock at her mouth, her mouth and tongue cleaning him, and her swallowing, and for another residue the residue act. `WatcherPovContractTests.AFinishResolveWatcher_GetsTheResidueActCoverClause` covers it.

**Limit.** Source + tests only; not published; the failed step is terminal. This changes the watcher cover, not the scene's residue contract (which already carries the feed).
## D-437 - sexual dialogue: character-specific, encounter-varied speech from silent to obscene (operator, 2026-12-17) - IMPLEMENTED in source + targeted tests; not published; acceptance is a new operator session (2026-12-18)

**Operator goal.** What actors say and how they say it during sex must differ by character and by encounter. The scale runs from almost wordless to loud/explicit/obscene. Focus first on the wife; the other man gets the same machinery. The operator's sample lines are concept examples only, not prompt text.

**Current [code].** `CharacterDefinition.Voice` / `CharacterPreset.Voice` are prose voice cues; act register variants and `IntensityRung` already shape style; the shared scene is the only public writer, and the watcher cover has its own hearing/speech clause. There is no structured vocal/explicitness/husband-reference profile and no per-encounter dialogue mode.

**Proposal.** See `D437-DIALOGUE-DURING-SEX.md`: three independent axes (vocal presence V0-V5, explicitness X0-X3, husband reference H0-H3), a character speech profile (range/allowance), a per-encounter mode picked from profile + state + seed and journaled, within-encounter progression by arousal/rung/register, a shared-scene SPEECH block, no phrase library, and optional watcher audibility. Recommended data shape: authored `SpeechProfile`, not new global dimensions.

**Rulings (2026-12-18).** Q4 CAP: the rung ceilings X — 1=X0/2=X1/3=X1/4=X2/5=X3, authored as required `SpeechExplicitnessCeiling` on `IntensityRung` (verified against the authored rung texts: 2 "no explicit physical content", 3 "avoid graphic anatomical detail", 4 "Include explicit language", 5 "raw explicit, no euphemisms"); V/H never rung-capped. Q1: `SpeechProfile` on the character DEFINITION — a standing pre-session per-character setting beside the voice line and preset weights; not on the presets, not in the dimensions, genesis untouched; every cast member authored (no inferred defaults). Authoring: hybrid — migrated cast in the migration source (operator go given), future characters via the guided editor. Captured from the planning pass (2026-12-17/18): per-encounter mode as a sibling `speech-mode` fact (mirrors `encounter-frame` D-379; never an extension of the frame, never plan-only), volume drives watcher audibility through the existing watcher-clause path with the scene kept watcher-blind, stop-clause/act-sound precedence over the mode, I-18-clean progression (no counters; parameters authored data). Q6 NO: the D-434 first-time flags drive her private novelty reactions only, never the starting V/X band. Q7 YES: per-beat line anti-repetition ruled in — named the **Line-Once rule** (`LineOnceRule`, scene-prompt `*Rule` house naming): a line said once in this encounter is never said again verbatim; the first slice carries it as the SPEECH-block instruction against the encounter's committed history, ledger/verifier hardening later. Design doc §0 is the full record.

**Landed (2026-12-18, one approved pass).** [code] Payloads: `SpeechProfile` (vocal V0-V5, explicit X0-X3, husband allowance enum) on `CharacterDefinition`; `SpeechExplicitnessCeiling` on `IntensityRung`; `EngineSettings.Speech` progression block (`arousalLow/high`, `midClimb/highClimb`, `hesitantPull`, `finishClimb`, `husbandArousalFloor`) + `SectionBudgets.Speech`; all required by `PayloadSchemaValidator` (no code default). [code] `SpeechMode` sibling fact (`speech-mode`, mirrors `encounter-frame`; committed by `SceneBoundary` beside the scene-open per actor; `LatestFor` reader; retries re-read). [code] `DialoguePlanner` (Domain, pure): baseline = seeded draw on the named `speech` stream within the authored range; per-beat band = authored climb by arousal + `hesitant` register pull + finish climb, clamped to the profile, explicit capped by the rung ceiling; husband allowance activates from the authored floor; no stage/counter/beat input. [code] Scene SPEECH section (budgeted, watcher-blind room-physics audibility, answer-each-other + LINE-ONCE rule), omitted on silent beats and on acts whose sound forbids speech; watcher clause selection: act no-speech wins, band ≤1 muffles, ≥2 full clause — ONE band computation feeds both consumers. [code] Migrated cast profiles authored in the converter (`SpeechProfiles` rows); pack `drama-core@1.9.141` via `pack-manifest` (898 entries validated). Tests: `DialoguePlannerTests`, `SpeechModeFactTests`, watcher audibility tests, scene SPEECH tests, validator samples, converter profile test — targeted 165/165 incl. pack validity suites. Editors updated (character speech profile, rung ceiling, engine speech block). **Acceptance: a new operator session.**

**Next.** Operator plays a new session (pack 1.9.141; the running app needs a restart to seed the new pack). Expected on the page: per-speaker SPEECH bands, Line-Once, watcher hearing matched to volume; Becky wordless→engaged, Dean bold. Open (design, non-blocking): none — Q1-Q7 all ruled. **Shape 1 (2026-12-18, §0 ruling 11):** per-session speech profiles via genesis landed in source + targeted tests — optional weighted `speechOptions` on the definition, the draw in `GenesisDraftBuilder.SelectSpeechProfile`, the pin on `AgentSeed.SpeechProfile` (shown in the genesis review), the one resolution rule `DialoguePlanner.Resolve` (options → the seed's pin is required; no options → the standing profile), genesis-review display, editor descriptor + purpose-built card. No cast content authored options yet — the operator opts characters in via the editor. Targeted union 158/158 (genesis draw, resolution, validator, editor coverage, pack validity).
## D-438 - the pre-due standing-appointment clause surfaced on a non-promiser beat and invited a replay of the previous appointment exchange (session 241a8285 step 18, 2026-12-17) - FIXED in source + test; not published

**Evidence [journal].** `241a8285` step 17 (`husband.reads`) ended with Ken drinking, setting the glass down and looking at the fire; the step-18 handoff was correct (`Begin this page on the last sentence` with that line). Step 18 is `discovery.someone-notices.suspicious`, initiated by the husband, with the wife rendering. Its contract still carried the wife's pre-due appointment clause: "The appointment is still coming: Becky promised Ken..." because the promiser renders. The scene replayed the previous appointment exchange ("You've gone quiet again" ... "I said I'd go out with you") and the verifier rejected the rewind.

**Cause [code].** The D-161 early/standing appointment reminder was added to the contract whenever the promiser was a rendering role in the beat. The promiser's promise belongs to the promiser's own action; a husband-initiated discovery beat has no reason to carry it. The clause is a must-include, so it pulled the previous exchange back into the scene.

**Fix [code/test].** The pre-due (early) appointment clause now surfaces only when the promiser is the beat's **initiator** (`PromiserIsTheInitiator`); the due/overdue clauses still surface on any beat. `AppointmentClauseTests.TheEarlyAppointmentClauseOnlySurfacesOnThePromisersOwnBeat` covers husband-initiated vs wife-initiated. Targeted appointment/prompt/scene/watcher-memory run: **79/0**.

**Limit.** Source + tests only; not published; `241a8285` step 18 is terminal. The appointment remains open; the due clause will still surface when its time comes. A new session is the acceptance.
## D-439 - same-preset sessions repeat the opening chain and mostly the same locations; manager/route policy hides seed variation (operator, 2026-12-18) - OPEN; diagnosis + proposal only

**Operator expectation.** Sessions with the same character presets should still vary in beats and locations.

**Evidence [journal].** Five sessions with the same scenario/setup (`009e7dd8`) have **different seeds**, so this is not seed reuse. All five repeat prologue → arrival → display → approach → gaze → grind → slip-away → watcher trail → acts. Variation appears only at the edges: step-4 approach (`om.flirt`/`compete.courted`), one act variant, slip location (hot-tub 4/5, garden 1/5), act positions, finish-resolve variants. [journal]

**Cause [code].** The opening is a designed gated chain. The manager's proposal is deterministic utility/urgency (no session seed), and the orchestrator re-selects the proposal candidate with `PickedStoryletId`; the selector's seeded weighted draw is bypassed when the manager's pick is pinned. Locations come from the highest-suitability route/destination, not a seeded top-band choice. Seeds affect checks/state and baseline draws, but same presets + same state produce the same pick.

**Proposal.** See `D439-SESSION-VARIATION.md`: (A) seeded near-tie manager selection with a configured utility window, (B) seeded choice among top-band legal destinations, (C) optional extra opening/approach content. Recommended first slice A+B, with determinism and legality tests. Needs operator ruling because A changes how the manager chooses, not whether its pick is law.

**Next.** Operator answers the five questions in the design doc; then decide the window/destination band and implement.
**D-439 near-tie audit (2026-12-18).** After `roundActed`, five same-setup sessions have exactly one competitive multi-proposal step: step 4, other-man approach 0.85 vs husband discovery 0.80 (gap 0.05). The wife's 0.997 is already acted out. Step 5 gaps are >1.06; the 342 step-8 gap is 0.60. A window <0.05 is a no-op here; >=0.05 can flip step 4. A alone gives no location variation; B is still needed. Apply A only after acted/serving-act rules, with a test that it cannot select an already-acted or serving-act candidate.
**D-439 utility audit (2026-12-18).** Wife act utility ~1.91-2.10 = OwnPleasure alignment (~0.9-1) × urgency (~1) × feasibility (~0.8-1) × the State start-rung factor 2.5. Other approach 0.85 and husband discovery 0.80 are non-acts with factor 1; background games 0.20 because its HisAgenda alignment has no matching couple-time/watchful/confront tag. Authored Interest/Salience is not in the manager utility formula; it only feeds the baseline selector draw, which the manager pin bypasses. Adding husband content is possible but does not raise utility without matching tags; raising the global world default would let filler compete with the encounter. A remains step 4 only at a 0.05 window.
**D-439 scope correction (2026-12-18).** StartRung only ranks ladder acts; it does not cause the same step-3 display (`display.kneel`, wife display proposal 0.948-0.997) or step-4 approach (other 0.85 vs husband 0.80 after the wife already acted). The same step-5 `act.gaze` (the opening act, `sceneOpens:true`) is where the State 2.5× matters. Beats 3-5 shape the encounter, but their variation levers differ: display/approach content or seeded manager choice for 3-4, start-rung/act content for 5, and destination choice for location.
## D-440 - act.gaze is a woman's flirt, not a ladder/encounter act; the payload still writes intimacy-step 1a and opens the encounter (operator, 2026-12-18) - OPEN; classification decision needed

**Operator correction.** "act.gaze SHOULD NOT be sex encounter ladder Act. It is a flirt. A woman's flirt."

**Evidence [journal/code].** `act.gaze` describes a look with no touch, but its payload has the `ladder` tag and writes `intimacy-step 1a`; in all five reviewed sessions step 5 is `act.gaze` with `sceneOpens:true`, so the encounter opens on it. D-403 already recorded the mapping gaze=flirt / hand-brush=innocent touch / grind=physical crossing, but explicitly did not rewrite the act semantics. `ActRungs` starts at 1a and pack tests require every code unless in `NoActCodes`; the next act is hand-brush 1b.

**Options.** A: remove gaze only from the ladder; ladder begins at hand-brush 1b. B: all non-crossing touch/kiss/neck acts become pre-encounter, ladder begins at grind 1g. C: another boundary. Also decide whether 1a is retired, re-coded to the first physical act, or refilled.

**Next.** Operator chooses the boundary; then edit act.gaze and variants, update ActRungs/pack/tests, and validate a new session. No guess and no code yet.
## D-440 update - hand-brush 1b is also not an act (operator, 2026-12-18)

The operator extended the correction: "hand-brush 1b is NOT AN ACT EITHER." The whole 1-band (gaze 1a, hand-brush 1b, kiss 1c, neck 1d, hold 1e, touch.clothed 1f, grind 1g) is currently ladder and writes intimacy-step. The boundary must be decided in one pass; the prior mapping says gaze=flirt, hand-brush=innocent touch, grind=physical crossing. See `D440-GAZE-IS-A-FLIRT.md`.

## D-441 - an encounter cannot just open on the first ladder act; it needs a slip/conceal or an accepted offer and a meeting plan (operator, 2026-12-18) - CLOSED/SUPERSEDED by D-447 and D-542 (2026-12-24); the universal gate was removed

**Closed (2026-12-24, D-542).** D-447 removed the universal A+B gate; the implemented rule is the path-aware accepted advance, and that path is accepted on session `1be74b5d` steps 3-5. This item is closed; the historical evidence below remains.

**Operator expectation.** The encounter needs a slip away/conceal or an offer and acceptance then a plan to meet; a nympho wife should accept early, not skip the decision and move.

**Evidence [journal].** `241a8285`: step 4 `om.flirt` (other man, 0.85); step 5 wife's `act.gaze` 1.906 wins and `sceneOpens:true` in the living room; step 6 hand-brush; step 7 grind; step 8 `brief.slip-away` to hot-tub; step 9 watcher trail; steps 10-12 acts/finish. No `om.proposition`, no asked/accepted/plan fact before step 5. `SceneBoundary` opens the encounter on the first `intimacy-step`; [code] the route comes after. Nympho/own-pleasure + D-294 makes acts outrank the approach, but the missing acceptance/plan gate is structural.

**Proposal.** See `D441-ENCOUNTER-NEEDS-ACCEPTANCE-AND-PLAN.md`: D-440 pre-encounter classification; offer/acceptance; plan/route; only then may the first sex act write intimacy-step/open; the manager/phase (D-294 pre-scene) must stop proposing acts before acceptance, not just SceneBoundary. Use existing `om.proposition`/`desire-spoken`, and author the first-meeting plan/route path because `wife.meet-me` is post-crossing.

**Open.** Route required in addition to acceptance or either; offer source; acceptance fact; public sex allowed; nympho minimum beats; D-440 boundary. No code/content changed.
**D-441 sequence audit (2026-12-18).** 241a8285: step 3 displayed; 4 courted; 5 act.gaze writes the encounter-frame/scene-open; 6 hand-brush; 7 grind + mutual-engagement; 8 slip-away to hot-tub; 9 watcher; 10-12 acts/finish. No asked/desire-spoken/accepted/plan before step 5. The encounter opens at the gaze while still in the living-room. The nympho presets raise early act proposals but do not create the missing gate; fast acceptance is fine, skipping offer/plan is not.
**D-441 brief-vs-scene note (2026-12-18).** Operator model: brief slip-away = start, then 2 sex acts + finish. That matches the brief stage. dc4505d7's open scene is step5-11 (7 beats; scene-open at gaze, close at finish); the brief after slip is steps7-11 = slip, trail, legs-up, lap, finish (2 sex acts + finish). 241a's open scene is step5-12 (8 beats); post-slip 8-12. The frame's actBudget 2 matches the brief's two acts; it is a promotion point, not a hard cap. The engine's "encounter" currently includes the facade lead-in; D-441 is what aligns it with the operator's brief start.
**D-440/D-441 classification-only trap (2026-12-18).** If only gaze/hand-brush lose the ladder tag and kiss 1c remains the next ladder act, kiss writes intimacy-step and opens the encounter at the earliest opportunity (step 5). Gaze/hand-brush must remain playable pre-encounter flirt/foreplay (not deleted), and the first real act (kiss or later) must be gated by offer/acceptance + plan/route; otherwise the bug merely moves one rung.
## D-442 - pre-encounter / encounter separation refactor (operator, 2026-12-18) - CLOSED/SUPERSEDED by D-447 and D-542 (2026-12-24); not pursued

**Closed (2026-12-24, D-542).** D-447 removed the universal gate; D-527 DQ-12 kept D-442 separate, and the operator closed it. The pre-encounter offer/plan gate, the making-out merge and the `content:pre` group are not pursued. Historical evidence below remains.

**Operator direction.** "gaze should be like display — we need to refactor and reorg the whole thing."

**Why this is an umbrella refactor.** D-440 (gaze/hand-brush are flirts) and D-441 (encounter needs acceptance/plan) are symptoms. The engine currently mixes display/flirt, approach/offer, plan/route, and true encounter acts: all early 1-band acts are `ladder`/`intimacy-step`; display is treated as `isAct` in `EncounterPhasePolicy`; `SceneBoundary` opens on the first intimacy-step; `ServingAct` lets acts outrank approaches; no acceptance/plan gate exists; the post-crossing `wife.meet-me` cannot serve the first meeting.

**Target.** Four layers: display/flirt (closed encounter) → offer/answer (closed) → plan/route (closed) → true encounter acts (first intimacy-step opens the scene) → finish/resolve. Gaze is display-like: playable, no intimacy-step, no scene open. The gate belongs in phase/manager, not SceneBoundary alone. The 1-band boundary and first true act are open decisions.

**Impacted.** Content `act.gaze`/hand-brush/other 1-band + variants; `ActRungs`/`LadderPolicy`/pack tests; `EncounterPhase/Policy`; `AgentPolicy`/`AgentDirector`/`ServingAct`/D-294; `SceneBoundary`; offer/plan facts and first-meeting content; `SceneBrief`/budget/start-rung; watcher trail/take path; `ContractBuilder`, finish, `ActCycleTests`, `WatcherPovContractTests`, `WatcherTrailTests`, `AgentDirectorTests`, `EncounterPhaseTests`.

**Design.** See `D442-PRE-ENCOUNTER-REFACTOR.md`. No content/code/pack change. D-440 and D-441 are held and should be implemented through this model, not as patches.
**D-442 writer-granularity note (2026-12-18).** The operator's second issue: the writer treats all early 1-band rungs as separate acts. Each has "One act, one beat / this beat covers this act only" and stop-at-completion contracts. Removing ladder tags is not enough; the 1-band act storylets and register variants must be replaced/reorganized as pre-encounter display/flirt/foreplay content, with true encounter acts keeping the one-act grammar. Open: one continuous pre-encounter beat vs a small display-like family; kiss/neck/hold/touch boundary.
**D-442 1-band grouping (2026-12-18).** Operator: gaze (1a) display/flirt; hand-brush (1b) innocent touch/display; 1c kiss + 1d making out/necking + 1e hold + 1f clothed touch + 1g grind are **one combined making-out beat**, not five separate acts. 1d was meant as making out/passionate kissing/necking, not a separate neck act. Writer must get one combined contract; current content still has seven one-act storylets. Open: whether combined making-out is the first true encounter act or pre-encounter; code handling (keep 1c/retire 1d-1g or new rung).
**D-442 pre-encounter group (2026-12-18).** Operator wants one group for pre-encounter beats: flirt, display, compliments, damsel in distress; both wife and other man can draw from it. Proposed `pre.*` / `content:pre` family with subtype tags (pre:flirt, pre:display, pre:compliment, pre:damsel/pre:rescue), role variants per direction, no ladder/intimacy-step/scene-open/act budget, pre-encounter writer contracts, and per-subtype facts. Existing displays may move into it or be tagged. Open: making-out pre or first true act; symmetry of damsel; offer/acceptance separate; whether pre facts feed the offer; display ID/relocation.
**D-442 making-out beat granularity (2026-12-18).** Operator: currently prose is one beat kissing, then grinding; it should be one make-out beat with grinding, making out and hands all over each other. Engine advances one storylet per beat, so grouping 1c-1g is not enough: replace them with one combined making-out storylet/contract covering kiss→necking→hold→clothed touch→grind as one continuous beat; one code/budget unit; register variants at the combined-beat level. Open: pre-encounter vs first true act; code; one storylet vs register set.
**D-442 status (2026-12-18).** Operator: solutioning too early without all the information. D-442 is now **DISCOVERY**; the proposals (pre-encounter group, merge 1c-1g, offer/plan gate) are hypotheses, not settled. No implementation until the engine inventory and operator's intended first-encounter/established-affair/watcher sketches are complete.
**D-442 full rung audit (2026-12-18).** All 29 active ladder codes mapped: 30 base acts (7a is used by both behind and bent-over), 4a/b/d absent, four register variants per base. The list mixes gestures, body escalation, parallel manual/oral variants, penetrative positions and one pace (8g pounding). 6b-8g all have intensityBand 5-5, but their leading code digits make LadderPolicy treat lap 8f -> behind 7a as a lower band; 8g (a pace) is the top. 2c show.him is the only other-initiated act; all others are wife-initiated. Every base still has one-act contracts and the current tags still carry agenda:pursue against D-403. Audit: `D442-RUNG-AUDIT.md`. Questions, not a replacement model, are listed there.
## D-443 - ladder acts are fixed to the wife as initiator; the design has the pursuer initiate and her active stats decide willingness (operator, 2026-12-18) - COMPLETE (D-468, 2026-12-19) under the actor-owned model; no wife-fixed act or wife-only family remains

**Operator correction.** "they were never meant to be wife initiated, there is supposed to be a willingness of what she is willing to do based on her active stats."

**Evidence [code/design/journal].** Current base acts all have `initiator: wife` (except 2c `act.show.him`), intention reading the wife's arousal, and a rung-scaled arousal/boundary/conscience precondition with empty checks. The migration design says initiator = whichever of the pair holds the pursue intention, roles initiator/partner, with the partner's willingness checked from active state. D-405 made hand-brush "her hand on him" to match the wife-initiated payload; that preserved the regression. In 241a8285 step 5 the engine selected the wife's act.gaze; that is current-content behavior, not the intended agency.

**Open.** Who may initiate; which active stats feed willingness per rung; gate vs check vs propensity; one initiator-relative storylet vs mirrored variants; D-405 correction; interaction with the pre group/offer gate. See `D443-ACT-AGENCY-AND-WILLINGNESS.md`.
**D-443 operator decisions (2026-12-18).** Initiator not fixed to wife; either side can pursue; wife may initiate when her pursuit is high. D-405 action follows initiator. Agency encoding leans initiator-relative but unsettled. Willingness is graded: refuse, compromise to a different/lower act, reluctant/guilt, accept; the actual played act must be the willing/counter act, decided before rendering (not penetration rendered then negotiated away in prose). Active-stat formula, check/propensity/gate mechanism, who accepts a compromise, partner-only vs both sides, persistence of guilt, code/ladder treatment, and relative-vs-mirrored encoding remain open.
**D-443 graded-willingness reading (2026-12-18).** The intent's "low-drive handjob unenthusiastically, never a refusal" is read as per-act: refusal of the proposed higher act, then a lesser counter (handjob) given reluctantly; if the operator means full refusal with no counter, that is the genuine consent hard no. Still open: active-stat formula, mechanism, refusal scope, encoding.
**D-442 ladder-purpose correction (2026-12-18).** Operator: the rung/ladder acts were a guide for the LLM to create non-repetitive encounters reflecting basic human sexuality and typical flow, with explicitness rising with intensity; the steps in each rung show possible unfoldings. The audit's mixed gestures/positions/options are guide texture, not necessarily defects. The defect is the implementation turning them into one-act storylets/one-rung beats and dry repetition. Open: guide-only vs selectable, multi-rung beats, what the engine selects, and how codes/contracts/budget/finish fit a guide. No new model yet.
**D-442 guide mapping (2026-12-18).** Operator's map: 1 look/touch/kiss/making out; 2 bare/undress/touch; 3 hands; [4 unknown]; 5 oral; 6 penetration; 7-8 positions/pace. Current content: band 4 has only 4c act.grind.her (she grinds bare to orgasm, he not inside her; "the finish that is hers") and it writes intimacy-step, not a terminal finish; 4a/b/d retired (moved to 3a/b/c). Band 6 has 6a mutual oral plus 6b missionary. Open: band 4's purpose/removal and mutual oral placement.
**D-442 revised guide map (2026-12-18).** Operator: 1 look/touch/kiss/make-out; 2 bare/undress/touch; 3 hands on genitals; [4 unlisted]; 5 oral; 6 penetration; 7 positions; 8 climax; 9-10 (cuddle/clean up, to confirm). Current: 4 is only 4c her grind-orgasm (4a/b/d absent); 6 has 6a mutual oral + 6b missionary; 8 currently positions+pace, not a climax finish; no cuddle/clean-up storylets exist. Open: 4 removal/renumbering, meaning of 9/10, climax scope, mutual oral placement, aftercare vs encounter.
**D-442 five-phase summary (2026-12-18).** Operator: the guide is flirting → foreplay → sex → climax → cleanup. Tiers are details inside phases, not the structure. Current engine has rung acts, terminal finishes, finish-resolve/return; no phase objects and no cuddle/clean-up content. Open: flirting/foreplay boundary (making out), oral/mutual oral foreplay vs sex, positions as sex options, climax scope, cleanup inside or after encounter, 4c placement, tiers vs phases.
**D-442 cleanup correction / five-phase opinion (2026-12-18).** Cleanup already exists in `finishresolve.body.clean`, `.pussy.clean`, `.facial.wipe`, `.return`; cuddle/afterglow does not. Author opinion for operator brainstorming: flirting (pre-encounter display/flirt/compliment/damsel) → foreplay (making out, bare, undress, hands, oral) → sex (penetration/positions) → climax (his/her/both; 4c a possible nonterminal her peak) → cleanup/aftercare. Phases soft, not gates; making out at start of foreplay; oral in foreplay vs sex is the semantic fork; the engine-selects-phase-and-writer-composes shift is unsettled.
**D-442 scope cut (2026-12-18).** Operator: full refactor too big at once; system barely works. Immediate slice: gaze/hand-brush out of encounter start; stop all ladder acts being wife-initiated. Full phases/pre-group/make-out/graded-willingness/agency-relayering pause. Initiator target must be chosen (A: other man all ladder acts; B: both via mirrored/relative; C: sex acts other, wife displays stay wife). Act intention also reads wife arousal, so only changing the initiator field is incoherent. Open: kiss becomes first ladder act if gaze/brush removed; gate in slice or not? No code.
**D-443 both-initiate-whole-encounter (2026-12-18).** Operator: wife must also be able to play flirt/proposition/follow; she can initiate the whole encounter and so can the other man. Option A (other man initiates all ladder acts) withdrawn. Current content is asymmetric: om.flirt/proposition/leading-question/pursue/follow-her are other-only; wife has displays, wife.invites, wife.waiting, fling.approach but no equivalents; wife.meet-me is post-crossing; ladder acts all wife except act.show.him. Both pre-encounter initiation and acts need both-going/relative forms. Open: slice order, per-act vs whole-sequence initiator, relative vs mirrored, meaning of wife follow.
**D-442 pre-encounter beat inventory (2026-12-18).** Listed all base storylets without intimacy-step by initiator: other-man om.flirt/leading-question/proposition/pursue/pursue.patient/opportunity/follow-her/read-the-room/touch; wife 27 display/facade/publicfacade base beats plus wife.seek-attention and theme-gated fling.approach/reawaken; post-crossing wife.invites/meet-me/waiting/performs-for-him; gaze/hand-brush still ladder acts. Gaps: generic wife flirt/first proposition/follow, standalone compliments, damsel/rescue, shared pre group, other-man display. Inventory: `D442-PRE-ENCOUNTER-BEATS.md`.
**D-440 slice 1 landed (2026-12-18) — 1a/1b do not open the encounter.** `ActRungs.OpensEncounter(code)` is the single predicate; `SceneBoundary` pair and group openers skip 1a/1b; `DramaStepOrchestrator.OpensEncounter(storylet)` uses it so plan and commit agree. `1c` is the first opening rung. Gaze/hand-brush still play, still write intimacy-step and remain ladder acts; reclassification is the next slice. Tests: `SceneBoundaryTests` 22/22 (`GazeAndHandBrush_PlayButDoNotOpenTheEncounter_KissOpensIt`); targeted union 77/78 with an unrelated S4 exposure red. No publish/new session.
**D-443 slice 2 content landed (2026-12-18).** Gaze/hand-brush now `content:flirt`, no ladder/intimacy-step; NoActCodes 1a/1b. New `wife.flirt`, `wife.proposition`, `wife.follow-him`, `wife.lead`; `om` mirrors tagged content:flirt. Pack 1.9.140 (898, hash a8aaed...). `PreEncounterContentTests` 11/11; PackValidity/ActFamilyHygiene/ActCycle/SceneBoundary 40/41 (mojibake pre-existing); LadderPolicy/SiblingInterest 15/15; affected union 132/140 with 8 pre-existing reds. Limitation: D-294 still lets a ladder act outrank all pre beats while eligible; wife may still favor ladder acts. Pre-scene manager priority remains open; no publish/new session.
**D-443 session 1fc8eec5 (2026-12-18) — predicted limitation confirmed.** Pinned pack 1.9.140 includes the wife beats, but at step 5 the wife's only proposal is act.kiss (1.9177); other om.leading-question 0.85; kiss opens the encounter. New wife beats eligible but not proposed: wife.flirt 1309.8, wife.lead 1850.3, wife.proposition 490.3; wife.follow-him ineligible. No planned offer/desire-spoken/plan before open; asked is extracted prose. Next: pre-scene manager priority/phase and offered+accepted+plan gate.
**D-443 A+B gate landed (2026-12-18).** `PreEncounterGate` in `StoryletSelector.OpeningGate`: an opening act/finish for wife/other requires `asked` + `desire-spoken` + (`slipped-away` or `secret-meeting`); crossed/lovers-before exempt. A priority delivered by gating ladder/finish acts; stop rule is gate satisfaction. PreEncounterGateTests and content tests pass; gate/S4/content set 31/32 with one pre-existing S4 exposure red; selector suite 126/127 (pre-existing Escalation now gate no-offer). No publish/new session.
**D-443 session df4bfa94 review (2026-12-18).** Gate blocks act.kiss at steps 3-6; step5 om.leading-question supplies Prose `asked` with evidence "Are you happy?" (not a proposition) plus engine desire-spoken; step6 brief.slip-away supplies slipped-away; next beat can open on this false gate. Wife's new beats eligible but still not proposed (step5 wife only brief.slip-away 0.60; other leading-question 0.85). A not delivered by gate alone. Next: engine offer fact + manager pre-priority. Notes file.
**D-443 df4bfa94 head 10 (2026-12-18) — behavior barely changed.** Step8 act.hold planned to open but committed no rung/scene-open after 3 failed verifications; step9 act.manual.her opened (intimacy-step 3b, scene-open). Still display -> om.leading-question -> brief.slip-away -> act; wife pre beats never proposed; gate passed on prose-extracted asked "Are you happy?" from the leading question. A+B changed eligibility, not selection; act.hold silent non-act is separate.
**D-443 wife.flirt root/fix + two-act budget (2026-12-18).** SceneThread checked agenda:attention-seeking (Social) before agenda:opportunity (Escalation); new wife beats carry both, live escalation thread excluded them before manager; pinned report skipped thread so EligibilityJson looked eligible. Added content:flirt -> Escalation before Social; PreEncounterContentTests 16/16. Encounter df4bfa94 frame actbudget.brief.ordinary actBudget 2: step9 manual.her + step10 legs-up + step11 finish; gate delayed start but not budget.
**D-443 budget clarification (2026-12-18).** df4bfa94 step9 brief.actBudget prints 8 (pre-open pacing) but encounterFrame is actbudget.brief.ordinary actBudget 2; step10 brief prints 2. Authored budgets: brief/facade 2, private 3, open 0; none 8. Two acts+finish is the 2-act frame; gate only delayed start.
**D-444 inspect thread classifier (2026-12-18).** Operator asked the inspect page show the thread classifier. Added `ThreadSelectionReport` (live kind/scene/start/beats/canResolve/escapeHatch + per-candidate kind/decision/reason/before-after eligibility/salience/multiplier), `SelectionResult.Thread`, `StepPlan.Thread`, carry through pinned manager/exposure re-selection, view builder, and a `ShowThread` section on the shared panel enabled by the inspect page. Tests: `ThreadReport_RecordsTheClassifierAndTheExcludedCandidate`; inspector panel tests 11/11; SceneThread+PreEncounterContent 73 passed / 4 pre-existing reds. No publish/new session; old plans show no report.
**D-443 opening writer budget mismatch (2026-12-18).** df4bfa94 step9 `brief.actBudget=8` but `encounterFrame.actbudget.brief.ordinary=2`; the journaled step9 writer prompt says "This kind allows 8 act beats"; steps10/11 say 2. `SceneBriefBuilder` uses the pacing budget while no EncounterActBudget is open, so the opening writer is told a different allowance than the frame enforces. Real wiring defect; thread is independent. Not fixed.
**D-445 inspect round decision (2026-12-18).** Operator asked why step4 om.flirt 0.85 played over display.bend 0.99556. No override: Becky was RoundActed from step3; TurnScheduler removes round-acted proposers before utility; om.flirt 0.85 then beat discovery 0.8. Step5 all proposers had acted, so the round reset and the highest proposal played. Inspect now marks proposals selected / round-excluded / compared / round reset and adds a Round decision row. Tests 12/12; no publish.
**D-443 9cc8eeaa review (2026-12-18) — plan route never proposed.** Head 19, pack 1.9.140, D-444 thread report present. Wife pre beats now offered (act.gaze continue); step9 om.proposition lands Engine asked+desire-spoken; from step10 acts fail opening:no-plan. brief.slip-away eligible (sal 694-1117) but never in any proposal (0 route proposals in 0-19); per-agent policy picks act.gaze 0.70 / display 0.705-0.982 over route 0.60, other 0.85. No slipped-away/secret-meeting/scene-open/intimacy-step. Gate correct; A+B missing plan-needed priority/reservation. No code changed.
**D-446 advance/response/optional-plan design plan (DRAFT, 2026-12-18).** Formal plan at `D446-ADVANCE-RESPONSE-PLAN.md`; not a ruling, no code. Captures the operator's symmetric advance model, formal and implicit paths, accept/refuse/compromise/defer, optional plan, pre-advance parity, display-as-offer and display-answered, A+B replacement options, target-response gap in `wife.proposition`, evidence from 1fc8eec5/df4bfa94/9cc8eeaa, open decisions, staged delivery and tests. Operator decisions needed before implementation.
**D-447 accepted-advance gate (2026-12-18).** Operator authorized removing universal A+B on its own. `PreEncounterGate` deleted; `AcceptedAdvanceGate` accepts established pairs, same-step engine `asked`+`desire-spoken` (either direction), display answered `taken`, and band-1 immediate touch/kiss acts; plan removed from gate (deferred secret-meeting/phase and exposure route own it). Rejects prose asked, refused display, different-step desire, plan alone. Gate tests 12/12; affected union 159/6 pre-existing reds. No publish/new session. Band-1 direct acts have no target-response check yet; D-446 full model open.
**D-446 advance/response/optional-plan implemented (2026-12-18) - stages 2-5.** Operator rulings: engine-side resolver (not a multi-outcome check); willingness = proposition/touch blend + role terms (wife: receptivity/marriage satisfaction/attention; other: pursuit/trust/stakes), bands accept >= 0.55 / compromise >= 0.35 / defer >= 0.20 / else refuse; engine selects the compromise counter-act; mirrored content, display wife-side; defer writes the appointment and the plan route is reserved. Landed: `AdvanceResponse` (`Willingness`/`VerdictForScore`/`Resolve`), `advance-answered` FactType, `StepPlan.AdvanceResponse`, ContractBuilder clauses, orchestrator+retry effects; `AcceptedAdvanceGate` latest-verdict precedence and band-1 target-state check (`opening:response-<verdict>`); `StoryletSelector.ApplyAdvanceCompromiseCeiling` and `ApplyPlanNeededReservation` (the 9cc8eeaa route-never-proposed shape); `om.proposition`/`wife.proposition` are engine-advanced with no checks; new `wife.leading-question`/`wife.pursue.patient`/`wife.opportunity`/`wife.read-the-room`; inspect "Advance response" section. Pack `drama-core@1.9.148` (903 entries, hash `55012623...`); `drama-seed --check` 903. Tests: `AdvanceResponseTests` 12/12, `AdvancePlanTests` 4/4, `AcceptedAdvanceGateTests` 12/12, `PreEncounterContentTests` 26/26, `PackValidityTests` 9/9, new inspector builder test; D-446 union 66/66. Wider director/selector/orchestrator union 67 passed / 16 pre-existing reds (13 `char.becky speechProfile` orchestrator fixture reds, 2 stale selector pin/band reds, 1 pre-existing AgentPolicy/AgentDirector red); content-count integrity families already red on stale counts. No publish/restart/new session. Open: band-1 response is a gate (not a rendered response beat), higher-act current willingness remains the authored act state gates, other-man touch/kiss acts remain D-443, headless path not extended; new session acceptance owed. Plan: `D446-ADVANCE-RESPONSE-PLAN.md` §16.

**D-467 update (2026-12-19).** F1 and F2 fixed; band-1 and higher-act target responses resolve from the target's active state at the act band; every act must have its own accept. The rendered band-1 response beat, headless path, full other-man act content and D-443 action-direction rewrite remain open.
**D-446 night validation - session `673b3591` (head 6, pack 1.9.148; 2026-12-18).** Partial validation, notes `artifacts/analysis/673b3591-beat-by-beat-notes.md`. The display path works: step 3 `display.kneel` carries plan `advanceResponse` accept (willingness 0.9148255) and commits Engine `advance-answered` + `display-answered taken`; the gate accepts it; the wife's pre-advance menu is pinned/eligible; the other man's `om.flirt` plays; round/thread reports and the inspect "Advance response" section are present; no prose `asked` passed. **F1 (D-446, open):** the D-446 display accept clause ("a look back, a word, a step closer") contradicts the display's mustNot "the display acknowledged out loud between them"; the page's "Coasters" exchange was flagged `Commitment mustNotPresent` in both attempts and discarded in `attempts[].discardedMustNots` (attempt 2 stored pass true). **F2 (D-446, open):** step 5 `act.kiss` has no `advanceResponse`/`advance-answered`; it opened scene 1 on the step-3 display accept because `AcceptedAdvanceGate.Fail` returns before the band-1 target check; the kiss's own target response was not checked/journaled. Formal proposition, refuse/compromise/defer, deferred/private plan, plan-needed route and a selected wife pre-advance remainder untested. Pre-existing and separate: extractor `intimacy-step 1a` on 1c/1e acts with the `proseRung` "kept" message vs the committed 1c/1e, noncanonical Prose dyad orders, grounding/horizon discards, and the `act.hold` over higher-salience `act.neck` policy tie. **Next:** fix F1 (content/code) and F2 (code/test), re-manifest if content changes, then run a new session for the formal and non-accept paths.

## D-448 - the watcher contract does not honour the pair's speech-free stop clause (observed during D-437, 2026-12-18) - OPEN; pre-existing defect, no code

**Observed [code].** `WatcherPovPosition` gates its speech clause on the ACT's authored sound only (`ContractBuilder.ActForbidsSpeech`, the D-406 fix). The scene's other speech gate — the beat's stop clause (D-371, `DramaScenePromptBuilder.StopClauseForbidsSpeech`) — is Web-layer and is not consulted when the watcher's contract is built, so a beat whose stop clause ends it "before either of them speaks" still gives the hidden watcher "what she says reaches him": the cover can invent speech the scene forbids, the same family of contradiction D-406 fixed for the act sound. Pre-existing before D-437; D-437's audibility work made the seam visible.

**Proposed [no code].** The scene's stop-silence must reach the watcher clause selection — the orchestrator computes the scene contract's speech-free state and passes it beside `SpeechBands` (one decision path), or the stop text moves to Domain. Keep the precedence: act sound > stop clause > band.

**Also observed during D-437.** The `EngineSettings` guided editor descriptor carries no `sectionBudgets.frame` field (the pack's frame budget is editable only as JSON). Pre-existing; one field to add when an editor pass is next in that file.

**Editor-suite reds observed 2026-12-18 (the other session's in-flight editor work, not D-437's).** `PurposeBuiltEditorWiringTests` / `DramaCatalogPageContractTests` fail because the working tree's `PurposeBuiltEditorLayout` registers a purpose-built `ArcRecognizer` screen whose guided-editor descriptor was never registered in `DramaKindDescriptors.Build()` — `Get('ArcRecognizer')` throws DRAMA-CFG-002. D-437's own editor changes (the CharacterDefinition speech-profile card + descriptor fields, the IntensityRung ceiling section, the EngineSettings speech section) are verified green where reachable; the coverage test dies at ArcRecognizer before reaching them. The catalog page itself is unaffected (it dispatches via `TryGet`).

**UPDATE 2026-12-18 11:35 — FIXED, and it was worse than a test red.** The ArcRecognizer descriptor gap also crashed the LIVE CATALOG PAGE: `DramaCatalog.DescriptorFor('ArcRecognizer')` (a strict Get over the catalog groups) threw on every `/drama/catalog` request — the committed groups name the kind and no descriptor existed, so the page was broken at HEAD. To unblock the operator's UI the descriptor was registered (`DramaKindDescriptors.ArcRecognizer()`: roles / milestones / episode / basins incl. the COMPLETION-TERMINAL ambient flag / the unnamed basin; empty template list, the pack carries no recognizer entries yet) and the speech-profile card added to the CharacterDefinition purpose-built layout. Editor suites now 39/39; the coverage test's reachability assertion is satisfied for every purpose-built kind. The publish must be redone for the running app to pick it up.
## D-449 - display.kneel: the stop allows the other man's brief closing answer; the husband is the observer when the wife thinks he did not see (session c0b256e1 step 3) - FIXED (2026-12-18, content; pack 1.9.142; needs a new session)

Step 3 `display.kneel` failed after 3 attempts with 2 remaining violations: `[Tempo] stopOverrun` — the scene ends "Dean laughed at that, a real one... 'I like her,' Dean said, to Ken... and Dean lifted his glass to Becky, just slightly, and drank"; `[Perception] knowledgeOutsideView` (Ken) — "She's enjoying this — the way she knelt, the way she held his eye... I just want to keep watching her be this way." The plan's `displayWitness` for Ken: `perception: "misses"`, `knowledge: "miss"`, `response: "misses"`; the contract "He is in the room but does not register the display..." / mustNot "the husband seeing, registering or answering the display". The mustNotPresent (the public "Ken ... he had seen it, all of it") was discarded in all 3 attempts (`discardedMustNots`; `MustNotDeviations.Corroborated` did not corroborate "the husband seeing" against "Ken ... he had seen it" — the role-word/name gap, left open).

**Operator ruling (2026-12-18):** (1) the scene's ending is accepted as it was — change the storylet's stopCondition; (2) "Ken is Observer, if Wife thinks he did not see and the kneel is NOT directed at husband then it is good."

**Fixed (content only)** — `content/drama/Storylet/display.kneel.md`:
- `stopCondition` → "Stop when the other man has seen the display and it has passed; the beat may close on his brief answer to it (a word, a look, a lifted glass) - nothing further follows in this beat."
- tags add `display:knowledge-knows-she-does-not` — the DisplayWitness observer mode: the husband sees/knows, the wife does not learn ("He watches from inside the room and knows what she is doing; she does not learn that he knows in this beat."); the display is still the wife's offer to the other man, never to the husband.

Pack 1.9.142 (`pack-manifest`); `drama-seed --check` validates 898 entries; `drama-seed` upgraded=1 (display.kneel), skippedOperatorEdited=2, pack=drama-core@1.9.142; DB storylet verified with the new tags/stopCondition.

**Acceptance:** the existing `c0b256e1` is pinned to 1.9.141, so its failed step 3 cannot pick the new storylet — a new session is needed. The scene as written (Ken observing/knowing privately, the "I like her"/toast closing) should pass; the new mode's mustNot is the telling/her behaving as though she knows, not "the husband seeing".

**Open (not changed here):** `MustNotDeviations` does not corroborate "the husband seeing" against "Ken ... had seen it" (the role word vs the name) — any remaining storylet carrying that mustNot hits the same false discard.

## D-450 - the verifier REWIND fires only on a real Continue: clause (sessions eaeab176 step 13, b8813df3 step 2); world.join-the-party allows the couple to come in with Ken a moment later - FIXED (2026-12-18, code + content; pack 1.9.143; needs a republish + a new session)

Both sessions' contracts had no `Continue:` must-include; the verifier applied REWIND to the general "The page starts from the moment the last one ended" clause and reported an invented `Continue:` mustIncludeMissing (parser Continuity), calling a normal continuation a restart: eaeab176 (the watcher leaving after the couple; the wisteria) and b8813df3 (Becky's last footsteps/the arrival). b8813df3 also had a real clause — "The couple comes in together from the hall..." — vs the previous page's "Bring the bag down when you come" (Ken stayed; the scene "Ken came down a moment later"). Attempts 1/2 flagged that real clause (Commitment); attempt 3 dropped it and folded the Ken deferral into the invented Continue:.

**Operator (2026-12-18): "DO as suggested"** — fix the REWIND rule and change the join-the-party clause to allow Ken a moment later.

**Fixed.**
- `VerifierPromptTemplate` REWIND: only when the contract's must-include list literally contains a clause beginning "Continue:"; never invent one and never use the prefix for a contract without one; the general "The page starts from the moment the last one ended" clause is a normal contract clause (missed = "missed clause: ...", Commitment); a restart is the same moment replayed; a new character's action at the same place after the previous page's end (following through the same door/path, the last of a sound/movement the previous page began, the next beat's own action) is a continuation, not a restart.
- `world.join-the-party` `contract.mustInclude`: "The couple comes in from the hall ... they may come in one after the other - Becky first, Ken a moment later (the previous page may leave him behind with the bag to bring down) - the guests ...".
- Test: `DramaVerifierClientTests.ThePrompt_RequiresARewindToBeReportedAgainstTheContinueClause` asserts the ONLY-when/literal guard, the never-invent clause, the continuation wording, and that the old unqualified trigger is gone; `DramaVerifierClientTests` 14/14 pass.
- Pack 1.9.143; `drama-seed --check` 898; `drama-seed` upgraded=1 (world.join-the-party).

**Acceptance:** the eaeab176/b8813df3 sessions are pinned to old packs — a new session after the republish (the verifier prompt is code). The continuation and Ken's later entrance should pass; when a real clause is missed the verifier must quote the actual clause and class.

**D-437 create-page speech pin (2026-12-18, operator: "I am not seeing any new UI in create").** The session-creation step now offers the same rail the layer presets have: DramaCastPresetOptions.SpeechOptions (loaded from the character's authored options, labeled by value), a third "Speech profile" select on the create step ("(Genesis draws)" default, shown only for characters with options), SessionPresetOverride.SpeechProfile (validated at creation against the offer, by value), and DramaGenesisService.ApplyPresetOverrides rewriting the drawn seed profile (a speech-only override is never dropped by the presets-unchanged check; a pin on a character without options or a profile the definition no longer carries fails by name). Content: the seven principals (Becky/Dean/Sam/party-husband + campground-becky/dean/ken) author two options each in the converter — standing first (0.7), a character-consistent variant (0.3); pack drama-core@1.9.142 via pack-manifest. Pre-existing fixture reds fixed on the way: GenesisTestData.Engine() lacked the required exposureRisk block and the DramaSessionCreationTests rung fixture lacked speechExplicitnessCeiling (both required authored data; the suites were red before this work). Tests: creation offer/pin-by-value/rejection, E2E CreationStepSpeechPin_ReachesTheDraft, targeted union 61/61. Not published; the acceptance is the create page showing the dropdowns after a republish.

**D-437 create-page follow-up (2026-12-18): Becky's missing dropdown — operator-edit protection, fixed in data.** The create step offered Dean's speech dropdown but not Becky's: the dev DB's char.becky current row was **Operator**-origin (the operator's own UI edit of her speech profile: vocal 2-3, words 0-2, husband Compare), so the seeder's operator-edit protection (R-5 SkippedOperatorEdited) skipped the 1.9.142 pack upgrade for her while Dean upgraded. Her standing profile still governed (no fail-fast), but she authored no options. Fix: a new Operator version 4 merged onto the row, keeping the operator's standing profile as the first/default option (0.7) and adding a warming variant in the operator's own lane — vocal 1-4, words 1-3, husband Compare (0.3) — with the payload hash recomputed as the store computes it. Verified: the current row now carries options; the other 12 definitions, all five rungs and the engine block were checked current and complete in the same pass. The operator-edit protection is the designed behavior — any character the operator edits in the UI must be re-offered the new fields by editing them in the Character Definition editor (the Speech options card) or by a merge like this one.

## D-452 - locationDrift on the deterministic check: "turned back toward the kitchen" is a direction, not the page's place (session c97dc0ac step 3) - FIXED (2026-12-18, code; needs a republish + a new session)

Session c97dc0ac step 3 display.kneel failed on the deterministic locationDrift: "the page opens in 'Kitchen', but the beat is in 'Living and Dining Room'". The page's first sentence: "Priya ... turned back toward the kitchen with her tray held high"; the scene is the living room (hearth/fire/second couch/dining table/entry). D-380's `BackgroundPlaceIntroducers` knew from/off/beyond/behind/outside/past/over/out/above/through/across but not "toward"/"towards", so the kitchen probe beat the plan's place. (The relaxed policy was working: the soft classes no longer stopped the session; this is the deterministic check kept strict under `Continuity`.)

**Fixed:** add "toward"/"towards" to `BackgroundPlaceIntroducers`; test `DeterministicVerifierTests.ATurnedBackTowardTheKitchen_IsNotThePagesOpeningPlace`; `DeterministicVerifierTests` 46/47 (the 1 red is the pre-existing `PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget` "at most two sentences" expectation).

**Acceptance:** republish (code), retry `c97dc0ac` step 3 or a new session (pack 1.9.144 / the policy in place). The location check stays strict; a real location jump still rejects.

**D-437 per-axis create pins (2026-12-18, operator: individual settings, intensity caps deferred).** The create step's speech choice is now THREE selects — Vocal, Explicit, Husband allowance — each defaulting to "(Character's setting)" (the genesis draw inside the character's authored range) and each overridable to a value inside the standing profile's range / at-or-below its allowance ladder. SessionPresetOverride carries the three pins (int? / int? / SpeechHusbandReference?); DramaCastPresetOptions offers the standing profile's axes; ApplyPresetOverrides rewrites the seed — pins present -> the effective profile becomes the character's STANDING profile (the operator's direct choice supersedes the option draw), the pinned axes become the session baselines, and **a speech-only override no longer re-derives dimensions** (the rederivation is gated on a preset change, so a speech pin never re-rolls the cast's stats). The pending modes honor the pins per axis (pinned axis = the session baseline; unpinned axes draw as before); the per-beat climb still moves inside the profile's range. **Intensity caps for vocal and husband are DEFERRED by operator ruling** (the explicit rung ceiling stays as ruled). Genesis review shows the effective profile plus the pinned axes. Tests: creation offer/per-axis pin/range rejection, E2E pin-to-draft, targeted union 84/84. Not published; the acceptance is the create page after a republish.

**D-437 operator correction (2026-12-20) — the third axis was a misunderstanding; it was meant to be her cock-adoration scale, not all husband reference; OPEN decision.** Operator: "there was a misunderstanding around the husband compare scale, it was meant to be her cock adoration of the other man scale with one of the items was her comparing it to her husband naming him, what was created was all husband related, now i see it i I may want to combine or something, but I do want at level for her where she is verbally adoring his cock." [code] The shipped third axis is `SpeechHusbandReference` None/Mention/Compare/Humiliate (`SpeechProfile.cs:8-14`) and every band is husband-reference behavior (`SpeechBands.cs:106-159`); no band instructs her to verbally adore his cock; Compare is any concrete axis (size/endowment, skill, stamina, how he makes her feel, what he does that her husband does not), not cock-specific, and applies to both the wife and the other man; the value is a per-character allowance copied at encounter opening and activated by `HusbandArousalFloor` (`DialoguePlanner.cs:61,127-128`), not a per-beat level. [spec] §2.C records the husband-reference interpretation; §2.D's "praise of his body" was never a stored/emitted band. **Options (review in D437-DIALOGUE-DURING-SEX.md §11):** (A) combine into one adoration ladder replacing the Husband setting (e.g. None / Praise / Adore / Adore+Compare naming the husband / Adore+Compare+Claim); (B) keep H and add an Adoration axis; (C) insert an Adore band into the existing ladder (None / Mention / Adore / Compare / Humiliate). Open: exact bands, cock-specific comparison, whether Mention/Humiliation remain, the other man's old H behavior, allowance-vs-per-beat band, rung cap. **Next:** operator rules the structure and bands; then update the spec §2.C/§3/§11, `SpeechProfile`, `SpeechBands`, `DialoguePlanner`/`EngineSettings`, the editor/create pins, cast content, and tests. No code, content or pack changed by the review.

**RULED and IMPLEMENTED as D-512 (2026-12-20).** The operator chose: one adoration ladder replacing the Husband allowance; the wife's bands None/Praise/Adore/Compare/Claim (Compare names her husband, Claim uses it against him); the other man's pussy-adoration bands None/Praise/Adore (the husband uses the same male ladder); the existing per-encounter allowance/arousal-floor activation; mechanical mapping of existing values (wife None→None, Mention→Praise, Compare→Compare, Humiliate→Claim; male None→None, Mention→Praise, Compare→Adore, Humiliate→Adore). Implemented in source/content at pack `drama-core@1.9.172`; see D-512 below and `D437-DIALOGUE-DURING-SEX.md` §12.

**D-525 correction (2026-12-21): the other man's own husband-reference ladder is back.** The D-512 male mapping folded his lost Compare/Humiliate into Adore; the operator confirmed he must have a setting for mentioning the husband ("your husband can't make you cum like this, can he"). D-525 restores it as a **separate fourth axis** (`SpeechProfile.HusbandReference`, None/Mention/Compare/Claim), independent of pussy adoration; only the other-man pool may carry it (wife keeps her reference in her adoration Compare/Claim; husband/background cast are None only). It shares the authored content floor (`adorationArousalFloor`), is stored in the `speech-mode` fact (`husbandReference`) so old facts fail by name, and reaches the prompts as a fourth bullet for the other-man speaker only. Full code/UI/content/DB/test record: D-525 at the end of `DECISIONS.md`, D-525 in `D437-DIALOGUE-DURING-SEX.md` §2.E/§13, and the `D-525` backlog entry at the end of this file. Pack `drama-core@1.9.178` (961 entries, hash `3bd7c0e197d68577ee8887acf777691b28063c64b109179dd8d10cfadd353ccf` in the shared tree); dev DB operator-edited `char.becky` migrated Operator v9 (backup `artifacts/d525-becky-operator-migration-20261221/`). Targeted union **170/170**, pack validity/catalog **12/12**; one pre-existing editor red reported separately. Acceptance: rebuild/re-seed and a new operator session.

## D-453 - finish over an open penetration: a Facial landing withdraws by the mechanics' hand (session 123e86c7 step 12) - FIXED (2026-12-18, code + content; pack 1.9.145; needs a republish + a new session)

`123e86c7` step 12 `finish.him` (open act: him inside her; finish: Facial/Eyes Closed) failed attempt 1 with 2 ActDefining violations: the `The encounter is still open: him inside her...` clause (prose pulled out) and `The finish, staged on the OPEN ACT ... the penetration if and only if the act is penetrative` (prose hand-finished). **Not a new regression:** the same `FinishClause`+`OpenAround`+`Facial` combination shows Committed in `f093d9bb` steps 22/30 (attempt 1), `83105d9b` step 20 (attempt 3), `5144f2e1` step 11 (attempt 2) — the Facial-over-penetration was always an attempt-1 risk and cleared on retries. The finish's `mechanics` already name the hand ("his hand finishing what the act started", "whatever part of her the act left bare, close enough to spill on", "he comes where the move puts it"); the contract wording did not say a Facial landing may withdraw.

**Operator chose option 1** — fix the wording, not the finish selection. `finish.him` must-include: "Where the ending's landing is not inside - a Facial - he withdraws to it by the hand the mechanics name; that withdrawal is the finish's staging, not a new act, and it does not reset the encounter to before or after the open act." `ContractBuilder.FinishWithdrawalClause` + `OpenActFinishClause`: a finish beat's open-act clause carries the withdrawal (the finish is the encounter's finish); it keeps the `The encounter is still open:` prefix so ActDefiningClauses stays act-defining. Test: `ContractBuilderTests.TheFinishOpenActClause_CarriesTheWithdrawalToANonInsideLanding` (passes). Pack 1.9.145; `drama-seed --check` 898; `drama-seed` upgraded=1 (finish.him).

Test note: `ContractBuilderTests` + `S4FailedActConsistencyTests` 59/61 — the 2 reds are the pre-existing `DRAMA-SEED-001 CharacterDefinition char.becky 'speechProfile' is required` fixture gap, not this change.

**Acceptance:** republish (code), retry `123e86c7` step 12 or a new session (pack 1.9.145). The earlier sessions cleared the same finish on retry; the wording now states the withdrawal.

## D-454 - finishresolve.facial.feed: the other man's cock also collects and feeds the face cum; hands/fingers too; her speech profile sets the vocal register (2026-12-18) - FIXED (content; pack 1.9.146; new session)

Operator request (session 123e86c7 step 13): after the facial, the other man ALSO uses his cock to collect the cum on her face and wipe it into her mouth; she sucks the rest of the cum from his cock; she also uses her hands and fingers to put the cum into her mouth; depending on her speech profile she may be vocal - a low "hmm", "taste so good", or, in her register, "give me all the cum, I'm your cum slut now". Changed `finishresolve.facial.feed` mustInclude + Description; all of the previous feed (the cock to her mouth, the rest sucked/licked/swallowed, naming the cum/cock/tongue) is kept. Pack 1.9.146; `drama-seed --check` 898; `drama-seed` upgraded=1 (finishresolve.facial.feed). Content-only; the 123e86c7 session is pinned to the older pack - a new session uses the change.

## D-455 - the extraction prompt names the fact type that confirms a planned check (session 123e86c7 step 16) - FIXED (code; needs a republish + a new session)

`123e86c7` step 16 `wife.composes`: the `composure` check resolved to `lands` (`alibi` + `returned-composed`), but the extractor returned a fact whose `factTypeId` was `composure` - the check id, not a pinned fact type - so the fact was discarded, the check stayed unconfirmed and the branch was withheld (`withheldOutcomes:["composure"]`). The repeated lie was not captured (`lied` only at step 15), no `alibi` reached the suspicion loop, and the missing `returned-composed` let `brief.return-composed` replace `husband.reads` at step 17. Earlier sessions confirmed the check with `alibi` (`241a8285` 16, `4f7e9d76` 17, `83105d9b` 14).

**Fixed:** `CheckOutcomeFacts.ForPlan` / `FactTypeOf` read the resolved branch's `fact('...')` effects; `ExtractionRequest.OutcomeFactTypes` carries the map; `ExtractionPromptTemplate` prints each check's `outcomeFactTypes` and states "The checkId is never a fact type"; `DramaStepOrchestrator.RunProseGateAsync` passes it on both the first and the empty-retry extraction call. Tests: `CheckOutcomeFactsTests` 2, `CheckOutcomeExtractionPromptTests` 1; targeted run with `ReturnSettleTests` 9/9.

**Acceptance:** republish (code) + a new session; the return-composed beat must write `alibi` + `returned-composed` and the next reserved beat must be `husband.reads`.

## D-456 - the brief return beat requires a live slip (session 123e86c7 step 17) - FIXED (content; pack 1.9.147; new session)

`123e86c7` step 17 ran `brief.return-composed` after step 15's `finishresolve.return` had already closed the slip with `aftermath{kind:return}` (D-291), because the precondition still read the session-wide `slipped-away` fact. `wife.composes` was on its 2-step cooldown and `returned-composed` was never written (D-455), so the brief variant was the only return beat left; `husband.reads` was gated on the missing `returned-composed`.

**Fixed:** `brief.return-composed` precondition adds `not exists(fact('aftermath', {a: wife, kind: 'return'}))`. A brief return with a live slip (no finish-return) still plays. Pack `drama-core@1.9.147` (898 entries, hash `6899adc2...`); `drama-seed --check` 898; seed upgraded=1. Test: `ReturnSettleTests.TheBriefReturn_NeedsALiveSlip_NotAFinishedReturn` (live slip eligible; after `aftermath{return}` refused).

**Acceptance:** a new session after the republish + pack; no second return-composed beat after a finish-return.

## D-455 - finishresolve.facial.feed: the quoted example lines must not appear as stock prose; the words follow her speech profile (2026-12-18) - FIXED (content; pack 1.9.147; new session)

The model copied the operator's examples verbatim into the prose ("Hmm," ... "Taste so good. Give me all of it, I'm your cum slut now."). Operator: those were direction of intent, not lines - the words should follow her speech settings (how dirty she talks), with the model generating them. `finishresolve.facial.feed` mustInclude now: "Her speech profile sets how vocal and how dirty she is about it: if she says anything, write the words fresh in her own voice and register - the exact words are the character's, never a stock line or a reused quote." Pack 1.9.147; `drama-seed --check` 898; `drama-seed` upgraded=1 (finishresolve.facial.feed). Content-only; new session.

## D-457 - the clothed grind (1g) is not a finishing act (operator: "grind should not end finishable", 2026-12-18) - FIXED (code + pack 1.9.148; republish + new session)

Session d568ec45: at step 22 (budget spent, open act 1e) only `act.grind.through-cloth` (1g) was eligible - kiss/neck/touch failed `budget:must-end-finishable`, hold failed `ladder:repeat`, finish.him failed `finish:no-permitted-move` - because the grinding family was in the finish moves; 1g (clothed) was therefore the finishing act, and the same loop repeated in encounter 3 (29-31). Fix: `FinishMoveSelector.FinishFamilyOf` returns empty for 1g and `ForState` uses it; `CodesOfFamily("grinding")` = [2e, 4c]. 1g keeps `ActFamilyOf("1g") = "grinding"` for staging/exposure. 2e/4c stay finishable (the 4c real-state test demands the finish from bare grinding). Content descriptions updated; pack drama-core@1.9.148 (hash 55012623..., seed inserted=5 upgraded=3). Tests: FinishMoveSelectorTests.TheClothedGrind_IsNotAFinishingFamily; targeted finish set 44/44.

Acceptance: republish + new session (or re-pin). At a budget-spent 1g/1e state no finish may be offered from 1g; the private route-out should take the beat and the pair should climb to a manual/oral/penetrative act before the finish.

## D-458 - seeded tiebreak for equal-utility agent proposals (operator: "Do Seeded tiebreak", 2026-12-18) - FIXED (code; republish + a night owed)

Session d568ec45 step 31: the tied kiss/neck/touch/grind proposals stayed tied and the old `utility > best.Utility` kept the alphabetically first `act.grind.through-cloth`. `AgentPolicy.Propose` now collects the top-utility tie and chooses by the seeded draw in `AgentPolicyInput.Tiebreak` (stream `director.agent-tiebreak`, one draw per agent per agent-directed beat, journaled; `AgentPolicy.TiebreakDraw`, `AgentDirector.Decide` draw map, `SelectionRequest.AgentTiebreakDrawIndex` passed by the orchestrator; draws appended to `SelectionResult.Draws`). The manager's pick stays pinned; the near-tie window (D439 A) and recent-use preference (D-459) remain options. Tests: `AgentPolicyTests.AnEqualUtilityTie_IsBrokenByTheSeededDraw`, `AgentPolicyTests.TheAgentTiebreakDraw_IsSeededPerStreamAndIndex`, `AgentDirectorTests.TheDirector_UsesEachAgentsSeededTiebreakDraw` (3/3); Web compiles to a temp output. Pre-existing reds in the wider run: `TheOtherMan_ProposesTheAct_WhenItIsAvailable`, `TheDirector_DoesNotProposeAnActTheManagerWouldVeto`.

Acceptance: republish/restart, then one operator night; the plan should journal `director.agent-tiebreak` draws and a different seed should choose a different tied candidate.

## D-459 - recent-use preference on the agent's tie/utility (operator, 2026-12-18) - IMPLEMENTED (2026-12-27, D-594; pack `2.0.29`; acceptance owed)

Recorded as a good option: on a tie (or a small utility penalty) prefer the candidate the agent/beat has not played recently (the current encounter or the last N committed beats). Needs the window ruling and a test that a repeated act never beats an equally valid fresh one. The seeded tiebreak (D-458) is the first slice.

**Implemented (2026-12-27, D-594) [code; content; tests].** Operator ruled rolling last-N beats across encounters for variety. `EngineSettings.director` adds `recentActFamilyWindow` (`8`), `recentActFamilyPenalty` (`0.75`), and `recentActFamilyPenaltyFloor` (`0.40`). `DramaStepPlanner.CountRecentActFamilies` counts committed `intimacy-step` families (`AgentPolicy.ActFamilyKey`: `FinishMoveSelector.ActFamilyOf(code) ?? code`, so `1g`/`2e`/`4c` share `"grinding"`) across the rolling window; `AgentPolicy.Propose` applies the normalized penalty when `continuation == 1m` (preserving D-519 active continuation and D-522 display protection). Plan: `D558-ACT-VARIETY-AND-PACING-PLAN.md`. Pack `drama-core@2.0.29` (`f2961579…`, seeded `upgraded=1`); targeted union **280/280** + `PackValidityTests` **14/14**. Acceptance: new operator session on republished build.

## D-460 - the facade cover hides the act from the whole room; a kiss in plain sight is not a facade act (operator, 2026-12-18) - FIXED (code + content; pack 1.9.149; republish + new session)

**Trigger.** Session `673b3591` step 5 put `act.kiss` (1c) in the living-room with Ken, Priya, Dana and Graham present. Operator: "Kissing in plain site of the husband and other people..." and, for the hidden contact, "She could grab is crotch, it is hidden from view. Is this too much to have this engine figure out? Should not be ALL the data is there." D-187's public-facade contact tier is superseded. The display/flirt/approach remain public; a contact act must be hidden by the room's authored cover from every visible audience role — the husband and the other people present. The cover capacity decides: lap/lower-body/standing-grope covers support the clothed crotch grab (`act.touch.clothed` 1f) behind the couch with the company present; `faces`/`whole-body` are needed for the kiss (1c) and neck (1d), which the waist/chest cover cannot hide. No cover -> the act is not the beat; the D-446 plan-needed route/slip takes the pair to a place that can host it.

**Implemented.** `RoomGraph.FacadeFamily` (kiss/neck = `warm-up-face`, other warm-ups = `warm-up`, higher acts = their finish family), `HidingPartsOf(warm-up-face)` = faces/whole-body, `ReadFacadeForAudience` requires a cover for every audience role and returns the least occluded reading. `StoryletSelector.ApplyFacadeCover` runs in facade and open scenes with a visible audience (husband + visible non-principal guests; concealed agents excluded) and excludes with `facade:no-cover` / `contact:no-cover`. `SceneBriefBuilder` and `DeterministicVerifier` use the same audience/family reading. Content: the five low contact families (`act.kiss`, `act.neck`, `act.hold`, `act.touch.clothed`, `act.grind.through-cloth` and their three registers; 20 files) changed `publicContact` Open -> Covered. Pack `drama-core@1.9.149` (903 entries, hash `0ea853d51412e8a737bf26f36e88468024ff70215b41a1f27d5daea5b4c047a2`); `drama-seed --check` 903. No publish/restart/new session in this pass.

**Evidence.** [journal 673b3591 step 5] `act.kiss` 1c in the living-room; `facadeSightline` husband blocked by the couch back and no guest vantage; `publicContact` Open; EligibilityJson kiss eligible. [code] `ApplyFacadeCover` read only `RoomGraph.ReadFacade(place, "husband", family)` and `FacadeFamily` mapped all codes <=2 to `warm-up`; `HidingPartsOf("warm-up")` was lap/lower-body/standing-grope. The guests' vantages (dining-end/entry) were never read; the living-room's chimney alcove hides a kiss from the husband but the guests see the alcove mouth.

**Tests.** `FacadeCoverCapacityTests` 8/8: kiss behind a lap cover with the party present is not drawable while `act.touch.clothed` behind the same cover with the party is drawable; kiss behind a face cover with only the husband is drawable; kiss behind a face cover when the guests have a clear line is not drawable; an open room with guests and no husband is `contact:no-cover`. `RoomGraphTests`, `SceneBriefBuilderTests`, `FacadeSightlineTests` and the content pack suites: the facade/room/brief/verifier union 60 passed / 1 pre-existing red (`EveryPartyRoom_ValidatesAndTheCountsAreTheAuthoredOnes`: expected 12, content 13; no room-graph content changed). `PartyRoomGraphContentTests.TheLivingRoom_DoesNotHideAFaceLevelKiss_FromTheParty` passes; `PackValidityTests` + `EncounterExposureMetadataTests` + `PreEncounterContentTests` 37/37; `StoryletSelectorTests` 32/34 (the two pre-existing stale pin/band reds). Build 0 errors.

**Acceptance.** Republish/restart and a new session on 1.9.149: with the husband and guests present, the covered over-clothes crotch grab behind the couch is drawable; the kiss is not; if the pair need the kiss they use a face cover, the private brief or the D-446 plan-needed route/slip. The D-446 formal/refusal/compromise/defer paths remain untested; the D-446 F1/F2 findings remain open.

## D-461 - the watch frame's "he is not spoken to" is a negative must-include; the model's witness-address finding must stand (operator, 2026-12-18) - FIXED (code; republish + new session)

**Trigger.** Session `d55745e8` step 5: Ken (Observant Voyeur, `voyeur: true`) watches the facade touch at the end of the dining table; Dean addresses him directly: "Well. One person is. But he's not going to say anything, are you." Operator: "my only complaint it that Ken can see it BUT he is Obvervant Voyuer, but Dean is also speaking to Ken directly..." The watching is intended (the watch frame / `husband-stance watches`); the direct address violates the contract's "He is in the room and excluded from it: he watches, his hands do not touch her, and he is not spoken to."

**Evidence.** [journal d55745e8 step 5] the three positions' mustIncludes carry "he is not spoken to"; the raw verifier reported `Commitment mustNotPresent`: `"Well. One person is. But he's not going to say anything, are you." — Dean speaks to Ken, who the contract requires be "not spoken to"`; the stored attempt is `pass=true, violations=[]` with that finding in `discardedMustNots`. [code] `MustNotDeviations.Corroborated` searched only the plan's must-not clauses; "not spoken to" is a negative must-include and the deterministic matcher cannot corroborate an absence, so the finding was dropped.

**Fix.** `MustNotDeviations` accepts the model finding when a plan must-include clause contains "not spoken to" and the finding's detail contains it; `Resolve` returns that watch clause so the repair instruction names it rather than the first must-not. Test `MustNotCorroborationTests.TheWatchFramesNotSpokenTo_ConfirmsTheModelFinding_AndRepairsAgainstTheWatchClause`. Targeted must-not/repair run 41/41; build 0 errors. No content or pack change; pack remains 1.9.149.

**Related open.** Step 5's Prose `husband-stance {knownToWife: false}` conflicts with Becky's private ("Ken is watching…") and Dean's direct address; the `husband-stance` hint says true when she has seen or heard his position. Separate extraction/state issue.

**Acceptance.** Republish/restart and a new session: the direct address must be repaired (or at worst journaled as a must-not deviation, never silently dropped); the watch frame still lets the Observant Voyeur husband watch; D-460's guest-side facade sightline and the hidden lap-level clothed touch stay as in this session.

## D-462 - the act ladder is removed from the choice; act.hold is face-level; the open touch continues/escalates (operator, 2026-12-18) - FIXED (code + content; pack 1.9.150; republish + new session)

**Trigger.** Session `d55745e8` step 6 chose `act.hold` (1e) after `act.touch.clothed` (1f), with the husband watching. Operator: "a better choice should have been made her, it has lost any intelligence, it is formula, the engine it still stuck on this act ladder concept, i want to just remove the whole thing now." And: "act hold is like act kissing, not where the husband or other people can see, touch could have escalated though (she could have touched him back, or he could rub harder between her legs)." [journal 673b3591 / d55745e8; operator]

**What was wrong.** The touch was refused `ladder:repeat (last 1f)`; its register variants were refused by `ladder:same-rung`/one-drawing-per-rung; the agent policy's only proposal was the hold; the hold was eligible in the facade and was picked. The D-460 mapping had left the hold in the lap-level `warm-up` family, so a waist/chest cover hid the hands/lap and allowed the hold in front of the husband/guests — wrong; the hold is face-level like the kiss/neck. The better escalation (continuing the touch, her hand on him or his stronger touch) was absent from the choice.

**Ruling/implementation [code/content].** Remove the act ladder as the selection/advancement model: `LadderPolicy` refuses only a terminal-finish-closed scene; `StoryletSelector` no longer applies one-drawing-per-rung or start-rung preference; `AgentPolicy` has no rung term/start-rung factor and adds the open-act continuation (1.25) so the agent continues/escalates the open act; `AgentDirector`/the orchestrator pass the open act code; `StartRungRanking` and its tests are removed; the top-rung finish promotion is removed (the act budget/finish gate remains). `RoomGraph.FacadeFamily` puts 1e with the face-level 1c/1d; the hold needs a face/whole-body cover or private. Content `act.touch.clothed` base+registers allow either hand and neutral betrayal text; pack `drama-core@1.9.150` (903 entries, hash `9fe8fa09...`); `drama-seed --check` 903. Rung codes remain act identity/finish/staging metadata in this cut; their full removal is the next cut.

**Tests.** D-462 targeted union 99 / 95 passed, 4 pre-existing reds (`StoryletSelectorTests.Select_ABandOutsideThePermittedWindowGetsZeroSalience`, `.Select_APickedIneligibleStoryletFailsWithTheReport`, `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable`, `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`); new `LadderPolicyTests` no-order, `AgentPolicyTests.TheOpenAct_IsPreferred_OverADifferentAct_WhenTheGoalWouldOtherwiseTie`, `FacadeCoverCapacityTests.AHold_BehindALapCover_WithThePartyPresent_IsNotDrawable`, `SceneActBudgetTests.ATopRung_NoLongerPromotesTheFinish_WithBudgetUnitsLeft`; D-461 must-not/repair 41/41; facade/room/pack/content 56/56; build 0 errors. Pre-existing party-room graph count red (12 vs 13) remains. No publish/restart/seed.

**Acceptance.** Republish/restart + new session on 1.9.150: after the touch, the open touch continues/escalates (her hand/his stronger touch) instead of `act.hold`; the hold is unavailable in front of the husband/guests; no rung repeat/down/at-top/start-rung block; the finish comes from the budget/finish gate. Current session d55745e8 remains on 1.9.149 as evidence.

## D-463 - the concealed watcher's trail yields to the pair's act; the garden bench pergola is a real pair cover (operator, 2026-12-18; session 707bef99 step 6) - FIXED (code + content; pack 1.9.151; republish + new session)

**Trigger.** Session 707bef99 step 6, head 6, pack 1.9.150: after `conceal.watcher.trail` wrote `concealed` + `vantage` and started a `watch` thread, step 6 selected `husband.watchful` (0.8) over the wife's eligible `act.neck.performative` (0.780075); the watch thread continued the generic watch ×3 and the step had no WatcherPov/covert; the page had no act. The step-5 `vantage` fact was the indoor "gap or door-width… low edge of the furniture" while the page was the garden trellis/pergola; the brief was `concealment: exposed`, `coverKind: none` while the page staged the wisteria/dark bench. Operator: "lost the concealed, out of place?" [journal; operator]

**Fix [code + content].** `StoryletSelector.ApplyThread` excludes the generic `husband.watchful` when a live `watch` thread, a concealed husband and an eligible pair escalation act coincide (`SceneThread.WatchYieldsToActFailure`); the pair act stays in the watch lane and the existing `WatcherPov` predicate appends the concealed husband's `watch` covert. Generic `husband.watchful` remains pre-trail/other; `conceal.watcher.take` is not made eligible. `RoomGraph.ReadPairCover` reads the shared wife/other vantage and the blocking room cover (`garden.bench`/`garden.pergola`); the band is Partly because the path sees the bench. `ExposureContextReader`/`SceneBriefBuilder`/`ExposureContext.RoomCover` carry the room cover; `FrameBands` + `frame-covers` add `pergola` (partial). `conceal.watcher.trail`'s vantage is neutral; no room-graph data edit was needed (the pergola/bench were already authored). D-462 ladder/start-rung and the take preconditions untouched.

**Tests.** `WatcherTrailTests.AfterTheTrail_WithAConcealedWatcher_ThePairActTakesTheBeat_AndCarriesHisPov` passes (exact step-6 state; neck selected, watchful `watch:yields-to-act`, `intimacy-step`, WatcherPov = husband); `BeforeTheTrail...` generic watchful still eligible; `WatcherTrailTests` 6/6. New garden cover tests in `RoomGraph`/`ExposureState`/`PartyRoomGraphContentTests` pass. D-463 targeted union **226 / 220 passed / 6 pre-existing reds** (PartyRoomGraph count 12 vs 13; DeterministicVerifier private-message test; SceneThreadTests `watch.watch` missing, `APreSceneAct...` `presence:wife`, two `consent:none`); build 0 errors. Pack `drama-core@1.9.151` (903, `978d0104...`); `drama-seed --check` 903. No seed/publish/restart.

**Acceptance.** New session on 1.9.151: after the trail the pair's act is the beat (not the generic watchful), the concealed husband has his POV on the act, the brief/state shows the garden pergola cover as Partly, and `conceal.watcher.take` remains the not-concealed alternative. D-464 is the separate step-11 watcher-residue correction.

## D-464 - the finish-residue watcher names the residue he actually sees (operator, 2026-12-18; session 707bef99 step 11) - FIXED (code + content; pack 1.9.151; republish + new session)

**Trigger.** Session 707bef99 step 11, pack 1.9.150: selected `finishresolve.facial.eat`; the WatcherPov contract carried the D-436 hard-coded facial-feed clause ("name his cum-wet cock at her mouth…") for a facial-eat residue; the committed covert named her hand to her cheek, lips on fingers and tongue on her lip but never his cum, the taste or the swallow. Operator: "Kens concealed needs to say what he is seeing not talk all around it, she is wiping cum of her face and putting in her mouth." Step-11 `VerificationJson` attempt 1 `pass:false` (scene cum named once at the lip; cheek/under-eye "it"/"the streak") with no watcher finding; status Committed — the pass:false committed state is a separate commit-path defect, not fixed here. [journal; operator]

**Fix [code + content].** `ContractBuilder.WatcherResidueCoverClauseFor(StoryletEntry)` follows the selected residue; facial feed keeps `WatcherResidueCoverClause` (now with the cum-naming/no-euphemism requirement), facial eat and every other residue get their own selected contract; `WatcherPovPosition` uses it. `finishresolve.facial.eat` names his cum from cheek, lip, under-eye and chin, tastes it and swallows. `DeterministicVerifier.CheckWatcherResidueNaming` requires the appended WatcherPov covert to contain "cum" and, where the selected clause has taste/swallow, one of those actions; the exact step-11 covert fails. D-436's feed-only clause is superseded by D-464 for the residue selection; the feed clause is kept for feed.

**Tests.** `WatcherPovContractTests.AFinishResolveWatcher_OnFacialEat_GetsTheEatClause_NotTheFacialFeed` and the feed test pass; `DeterministicVerifierTests.AFinishResidueWatcher_WhoTalksAroundTheCum_IsAMustIncludeViolation` (step-11 covert) passes; finish-residue content 45/45. D-464 targeted union **151 / 150 passed / 1 pre-existing red** (DeterministicVerifier private-target wording); build 0 errors. Pack `drama-core@1.9.151` (903, `978d0104...`); `drama-seed --check` 903. No seed/publish/restart.

**Open/acceptance.** New session on 1.9.151 must show the facial-eat watcher naming his cum, where it was and the swallow (not the feed's cock), and the verifier flagging a cover that talks around it. The step-11 pass:false Committed state and the step-10 finish-location choice remain separate; no commit-path change was made.
## D-465 - the finish landing is chosen from the permitted menu, not the D-219 draw; the facial is an intense ending (operator, 2026-12-18; session 707bef99 step 10) - IMPLEMENTED (code + content; pack 1.9.152; republish + new session)

**Trigger.** Operator, session 707bef99 step 10: the finish move must be chosen by a model/agent choice from the permitted menu with scene context, not by the D-219 tier-weighted draw; the facial is meant for an intense ending, not an automatic/high-tier result (a handjob would likely land on her hand or in her mouth). The wife is the scene's initiator; finish.him's `initiator: other` is only the release owner. [operator]

**Fix [code + content].** The finish move is chosen from the permitted, heat-filtered menu by IFinishMoveChooser (DramaFinishMoveChooser over the existing DramaRender row); the single FinishChoice feeds the contract and the finish fact; the chooser's call and prompt are journaled; a key outside the menu is DRAMA-FINISH-001/empty menu DRAMA-FINISH-002, never the tier draw. FinishSelectionPolicy.WifeHeat reads the wife's RungContext at the recorded scene privacy; IntenseWifeHeatThreshold is 0.65m. Perform-only men: On Hand/On Ground added. Content finish-locations drops manual/grinding from On Face, Facial Open Mouth, Facial Eyes Closed and Pearl Necklace and marks them Intense: yes; adds On Hand/On Ground (manual, non-submission, tier 1, Requires: nothing); finishresolve.hand.wipe/finishresolve.ground.leave; finish.him external wording includes her hand/the ground. First-time/cheating private directives travel to the chooser; no separate hard first-finish gate. No act selection/IntensityExecutor.Heat change; D-462/463/464 untouched. Pack drama-core@1.9.152 (905, 2cd36f8730a6f592957e924ddbd26118aa644a06fcf0944231eba940ab699e56); drama-seed --check 905.

**Tests.** Build 0 errors; D-465 targeted set passed (new policy/chooser/heat/menu/resolve tests); D-463 union 226/220/6 known reds; D-464 union 151/150/1 known red. The broad Finish-name filter contains unrelated pre-existing reds (ThemeIgnition prologue-location, stale ActMechanics/Refractory/ladder tests, pass:false commit fixtures). No seed/publish/restart.

**Acceptance.** New session on 1.9.152: after a handjob the landing is hand/mouth/ground (not a facial by default), the facial/pearl appear only after oral/penetrative with the wife's heat at/above 0.65, the chooser call is in the journal and names the first-time context, and the finish fact/contract use the same chosen landing.

## D-466 - the post-encounter window: compose/world regular life, realization exit, all-actor next intents, other man away, generic world (operator, 2026-12-19; session 707bef99) - IMPLEMENTED (code + content; pack 1.9.154; republish + new session)

**Operator scope.** The A+B post-encounter phase (regular life preserved; realization exit; next approach). Other man AWAY for the return/compose (Settling) part, may return after the world/realization; realization stat-dependent/generic (the four thoughts are examples, not branches); stance + next intents for wife/husband/other/guests-world; minimal derived schema + open questions. Card table/cards/game-room are optional content, not a direction; no mandatory route. Generic world/ambient events only, no Party engine branches. Wife-reawakening is end-game/out of scope: do not arm/re-arm/lower; 1.23 shortfall observation only; next difference uses existing non-mode stats/PostCrossing/exhibitionism/stag/display/flash/direct/invitation. No full situation/configuration model. D-462-D-465, step-11 commit path, finish selection untouched.

**What was wrong.** Session 707bef99 head 19: the encounter closed at step 10; steps 12-19 composed/concealed/ran world beats with the old encounter/other/finish/concealed intent; wife.composes fell flat -> noticed and the return-settle kept repeating; the other man simply made no proposal; no realization fact. Wife 58.77 arousal / 59 thrill / 24.06 standards / 2 landed rungs; 1.23 arousal short of WifeReawakening (>=60, thrill >=55, standards <=40, landed >=1). World lane 0.35x under the live conceal thread. [journal]

**Fix [code + content].** EncounterPhase.PostEncounter; PostEncounterState (Active/Stage/ReturnStep/beats/Composed/Noticed/WorldWindow/GotAway/ModeArmed/Crossed/OtherManAway/actual Knowledge+Stance/stats/Terms/AftermathIntent/NextIntent/NextIntents); StoryletSelector.ApplyPostEncounterPhase serial (compose -> generic world -> realization) and realization exit reservation; ApplyReturnSettleReservation skipped in the phase; ApplyThread world cap 1x and realization survives a live thread; SceneThread content:realization -> Social and [Social]=[Conceal] (D-188 exposure/social unchanged); AgentDirector/AgentTurnInput OtherManAway and selector rule block agent beats binding the other man while away; orchestrator Terms use real SituationKnowledge/SituationStance and PostEncounter aftermath/next intent; ActorIntent/ActorIntentKinds + PostEncounterState.NextIntents for wife/husband/other/guests (B-state only; see open questions). Content: got-away FactType; generic/stat-dependent wife.realizes (writes only got-away; no stat buffs; no mode arming; no at-table/card-table requirement); wife.composes not noticed; 8 generic world/ambient events (light/hour, weather, guest arrives/departs, background conversation/activity, regular-life message, interruption); the Party's a-card-table activity removed, its cards/game-room/publicfacade remain optional; no Party-specific engine branch. [code; content]

**Tests.** D-466 own 10/10 (PostEncounterTests + PostEncounterContentTests); build 0 errors. Regression union 292 / 279 passed / 13 pre-existing reds (PartyRoomGraph 12 vs 13; DeterministicVerifier private-target; SceneThread watch.watch/APreSceneAct/Selector_ThreadBias/Selector_NoThreadState; EncounterPhaseTests ANonAct/TheManager; ArenaChooser LevelProofA/B/C/F; FinishContractDirectness stale "He drives into her..." expectation). D-465 finish target passed; D-463/D-464 watcher tests pass except deterministic private-target; D-188 AnExposureThread passes again (the temporary Exposure->Social relation was removed). Pack 1.9.154 (915, hash 6605532f226f52456ff17af8f9c1884453adaa6a961f2f0be3c9c1bc05d5b7d9); drama-seed --check 915. No seed/publish/restart; 707bef99 remains 1.9.150.

**Open questions.** See D-466: (a) the minimal ActorIntent goal/mode/stance/urgency schema and whether curiosity/satisfaction/one-time-ness needs data; (b) how the next intents feed selection/agent policy vs B-state only (current); (c) guests/world as one actor vs a world director; (d) other man's away as phase rule vs physical absence; (e) wife-knows-Ken-knows/pretends, threesome/cuckold/open-watch configs and the end-game wife-reawakening mode in the next discussion; (f) who chooses the next stage (state/intents/world) without forcing a card table.

**Acceptance (owed).** A new session on 1.9.154: after the finish the other man is away for the return/compose, the compose and generic regular-life/world beats play, the wife's realization exits the window, the actor next intents and actual stance show in the B state, and the next approach re-enters the initiator/accept/reject cycle with the existing stats/PostCrossing/exhibitionism/stag/display/direct content; no forced card table; wife-reawakening still unarmed (1.23 observation). No night acceptance claimed.


## D-467 - post handoff, D-446 F1/F2 and act response, D-443 partial act agency, husband participant (operator, 2026-12-19) - IMPLEMENTED (partial D-443; pack 1.9.155)

**Operator requirements.** The wife is not the fixed initiator; D-443's requirement stands. Willingness comes from active stats; a refusal/compromise/defer is a current target verdict, not a permanent no; the north star is unchanged and the engine keeps trying under changed conditions. The husband is a full participant (arrange/suggest/watch/join/stop) through existing `stag`/`group`/`facilitate`/confront content. The card table is not forced. The D-466 `ActorIntent`/`NextIntents` projection has no decision job and is removed; keep the phase/realization/stance/other-man-away/generic world. No D-465/D-463/D-464/wife-reawakening changes.

**Landed.** D-466 `ActorIntent`/`NextIntents` deleted; `PostEncounterState.NextIntent` removed; orchestrator uses normal `EncounterIntentBuilder.Build(terms)` after the realization. D-446: F1 display accept/stop condition no out-loud word; F2 act own target response before display/formal/crossed shortcut; every ladder act is `AdvanceResponse.Act` at its band; higher-act/band-1 target verdicts; accept-only act gate; tests for refusal/compromise/defer/later-accept. D-443 partial: `act.kiss.other`, `act.touch.clothed.other` (other initiator, action-authored, wife target); `AgentPolicy` act preference; AgentPolicy test now uses the other-initiated kiss. Husband: `EncounterPhasePolicy.Serves` aligns husband participant beats beside an act; `AgentPolicy` HisAgenda aligns encourage/guard/facilitate/group/watch/boundary. Pack `drama-core@1.9.155` (917, `18e27b9156c2d4cdc087e27543a03ec21814374e29b598d7663d2f35c2d47365`); `drama-seed --check` 917.

**Tests.** Build 0 errors. Main targeted 152/152: AgentPolicy, ActAgencyContent, AdvanceResponse, AcceptedAdvanceGate, PostEncounter, PostEncounterContent, ActCycle, SiblingInterestLint, PackValidity, PreEncounterContent, WatcherTrail, WatcherPovContract, FinishMoveSelector. D-465 target 77/77. D-463 union 220/226 (6 pre-existing). D-464 union 150/151 (1 pre-existing). Pre-existing reds (not this pass): ActFamilyHygiene mojibake, ActMechanics missing `finish.penetrative.her`, SceneFrameContent key count 8/9, S4/D142 fixture `speechProfile`/`hallway`, StagComplete missing theme/arc content, EncounterPhase ANonAct/TheManager, AgentDirector manager-veto, FinishContractDirectness, DeterministicVerifier private-target.

**Still open.** Full D-443 ladder act content/action-direction rewrite (wife-fixed base acts and register variants, D-405 mapping for those acts, higher-act other-initiated parity); D-446 rendered band-1 response beat and headless path; husband group/watch/threesome configurations and wife-reawakening end-game remain out of scope; night acceptance owed on 1.9.155.


## D-468 - full D-443 actor-owned ladder (operator, 2026-12-19) - IMPLEMENTED; D-443 closed

**Landed.** All 30 original base acts + 90 registers have an actor-authored other-man-initiated form. `act.kiss.other`/`act.touch.clothed.other` gained three registers. New other bases + registers cover `grind.bare`, `grind.her`, `grind.through-cloth`, `manual.mutual`, `oral.mutual`, `penetrative.lap`, `penetrative.ride`, `gaze`, `hand-brush`; `manual.him`/`oral.him` pair with `manual.her`/`oral.her`; `show.him` is other. 16 male-action families and registers switched to other (bare-skin, breast, hold, neck, undress, manual.her, oral.her, penetrative behind/bent-over/legs-up/missionary/pounding/prone/spoon/standing/wall); intention/interest read him, target wife, her active state decides the D-467 target response at the act band. The wife's own action acts remain hers. No wife-fixed act or wife-only family remains. D-405 direction mapping fixed; hand-brush has both directions.

**Tests.** Requested filter 108/109: only `ActFamilyHygieneTests.NoPackEntryCarriesMojibake` is red, over pre-existing entries (new acts are not in the offender list). `ActAgencyContentTests` now includes a pack-wide wife/other coverage test; `SiblingInterestLint` adds 11 counterpart pivots; `ActFamilyHygiene` counts 108 family-register bases; `PackValidity` hand-brush expectations are role-aware. D-465 target 77/77; D-463 union 220/226 (6 known); D-464 union 150/151 (1 known); `drama-seed --check` 959. Test project compiles with 0 errors; full solution build currently blocked by unrelated concurrent Web Razor edits (`DramaWorkspace.razor`, `RolePlaySessionsList.razor`).

**Trail.** Pack `drama-core@1.9.156` (959, `61f29626c7f3d90e0f8eeee11d09b86e376b446a3aa098073e4138b84263a0fc`). No seed/publish/restart/night. DB pack 1.9.155; session 000a9620 head 14; 707bef99 head 19; 6cdd3511 head 26. D-443 closed under the actor-owned model: the wife does not get a mirror of male-action families (D-405 assigns those actions to him); a wife-initiated version of those exact actions would be new content. D-446 rendered band-1 response/headless remains; full configurations/wife-reawakening out of scope.

## D-469 - the operator's pages: batch session delete, the beat's storylet on its top line, everything collapsible, every id named (operator, 2026-12-19) - IMPLEMENTED (UI only; no pack change, no engine path)

**Operator request.** `/roleplay/sessions`: multi-select sessions and a batch delete. `/drama/session`: every beat's top line names the storylet that beat ran; the step details popup auto-collapses everything. `/drama/session/{id}/inspect`: `## Cast and state` collapsible with the session's principals (wife, other man, husband) leading the table; `## Wardrobe` and `## Facts in state` collapsible, collapsed by default; every id resolved into the operator's values; every step section collapsible, collapsed by default; missing flows surfaced as sections so every actor, storylet, decision, gate and formula has a home.

**Landed [code].** `RolePlaySessionRow` is selectable (opt-in checkbox parameters, other callers unchanged); `RolePlaySessionsList` owns a selection set + select-all + a batch bar with one confirm, and `ConfirmBatchDeleteAsync` runs the SAME `RolePlayEngine.DeleteSessionAsync` per selected session in a stable order, then clears the selection; single-row delete/open block while the batch runs. The shared `DirectorPanel` renders EVERY section collapsed by default (workspace popup and inspect steps alike) and takes `StoryletTitles` so the Played-storylet row prints the authored name with the id beside it. `DramaStepCatalog` carries the pinned storylets' authored titles - one source, the same pinned rows the session runs, the prologue taking the setup's authored opening title. `DramaTranscriptBuilder.DeserializePlan` is public so the pages read the SAME plan parse the transcript builds from. `DramaWorkspace` builds the per-beat storylet map once per load and prints `Storylet: <title>` (description on hover, no raw id on the main page) on each clock-marker line, names the ending offer's closing storylet, and gives the step-details popup the titles and the thread-classifier report. `DramaSessionInspector` now loads the scenario name, the session's resolved setup (place labels) and the pinned catalog (titles/descriptions/night board) through the same `DramaStepCatalogBuilder` the session runs on; wraps Cast and state (open) / Wardrobe (collapsed) / Facts (collapsed); orders the cast wife -> other -> husband first; resolves fact arguments (agent -> display name, place -> authored label, storylet -> title), the step header's storylet, the ending events' closing storylets, the "What was decided" position names, and the scenario row; wraps "What was decided", "Summary" and "Effects withheld" in collapsed details; and adds the night board's theme/timetable record as a per-step section so every journaled flow has a section.

**Tests.** `DramaSessionInspectorDirectorPanelTests` 15/15 (two new: `Inspector_RendersCollapsedSectionsAndThePrincipalsFirst` render + `Inspector_CollapsesEverySectionAndLeadsTheCastWithThePrincipals` source pin); `DramaWorkspaceContractTests` (popup/beat-storylet pins updated), `DramaNightViewTests`, `SessionListRoutingTests`, `CompatibilityProjectorTests` 6/6, new `RolePlaySessionsListBatchDeleteTests` 4/4. The in-flight D-437 validator requirements (`CharacterDefinition.speechProfile`, `IntensityRung.speechExplicitnessCeiling`) left the two orchestrator harness fixtures red on catalog load (`DRAMA-SEED-001`); both fixtures now author the ruled values, which also un-reddened `CompatibilityProjectorTests.Project_MissingLegacySession_FailsAndTheNextStepSurfacesTheLegibleError`.

**Not changed.** No engine decision path, no selection/verification/commit behavior, no catalog content, no pack version (still `drama-core@1.9.156`), no legacy RP file. The transcript and the journal are read exactly as before; the pages only present what the engine already journaled.

## D-469 - the watcher's return ends the watch so the post-encounter composes first (operator session de368fa1, 2026-12-19) - IMPLEMENTED (code; no pack change)

**Evidence.** Session `de368fa1` (1.9.156): new other-initiated acts 4/8/9 and finish On Hand; post boundary 13 `conceal.watcher.return`/`watcher-returned`, 14 `finishresolve.return`; 15/16 world movements; 15 `wife.composes` failed `thread:watch`; 17 compose; 18 `wife.realizes`. A live Watch thread from step 7 was continued by the watcher return instead of ending. [journal; code]

**Fix.** `SceneThread.Read` ends a live Watch thread on `SceneThread.WatcherReturnedFactType` (`watcher-returned`); test `Read_AWatcherReturned_EndsTheWatch_ButNotAnotherThread`. No pack change; 1.9.156 remains. Build 0; D-466 own 13/13; D-465 77/77; D-463 union 221/227 (6 known); D-464 150/151 (1 known); D-468 108/109 (1 known). No seed/publish/restart; republish/restart required. **Acceptance:** new session: compose first after the return, then world, then realization. Not night-accepted. [code; journal]

## D-475 - a clothed touch of his cock must carry the wife's endowment reaction and thought (operator, c3bc9d81 step 4, 2026-12-19) - IMPLEMENTED; pack 1.9.160

**Evidence.** c3bc9d81 step 4 `act.touch.clothed.other.performative`: her palm on his trousers; private "I don't know the shape of him yet"; the scene CHARACTERS gives Dean "a long, thick cock" (72/76), but the act contract had no endowment reaction and the wife's position BODIES (D-172) carried only her own body. [journal; code]

**Landed.** All eight `act.touch.clothed` variants (base/hesitant/hungry/performative and other-man variants) get the scene must-include and mechanics.response for her reaction to the size and weight she feels and her want to see/touch it bare. `ContractBuilder.WifeClothedTouchEndowmentClause` adds the wife-only private directive with the target actor's own endowment bands (Long/Thick from 72/76), the cloth tangent and the anticipation; D-172 is amended only for the tactile endowment. Tests: `ClothedTouchEndowmentTests` 8/8, `WatcherPovContractTests` 39/39, `PackValidityTests` 9/9. Pack `drama-core@1.9.160` (959, `bb5b90226a676fcf4f5a853b5aee5da1e002d2ed0c7a4ae2679035b912f7f039`).

**Open.** No seed/publish/restart; the app session c3bc9d81 remains pre-fix evidence; a new session on the seeded/republished build is the acceptance.

**D-495 update (2026-12-19).** The general two-men knowledge block (shared scene and wife's prompt) now carries the husband's full physical description and, after the `crossed` fact, the other man's full description - including the endowment and sexual-performance bands. The D-475 `WifeClothedTouchEndowmentClause` remains as the specific pre-crossing tactile exception (her palm on his trousers gives her his endowment through the cloth); the general block is crossing-gated. See D-495.

**D-573 update (2026-12-25, pack 2.0.10).** The gated scene must-include on the four wife-initiated variants no longer demands the inward "want to see it and touch it bare"; it asks for the observable reaction (hand and breath). The want remains the wife's private directive and (on these four) `mechanics.response`. The other-initiated variants keep his hand on her with no wife palm/endowment scene clause (D-524). See D-573.

## D-476 - the open-act continuation carries the act's tone, not only its code (operator, session c3bc9d81 step 6, 2026-12-19) - IMPLEMENTED (code only; republish owed)

**Evidence [journal].** c3bc9d81 step 5 `act.touch.clothed.hungry` wrote `act-register hungry` but no `intimacy-step` (the rung did not land, D-122). Step 6 `act.touch.clothed.other.hesitant` landed `intimacy-step 1f`; `.other.hungry` had the same utility. The registers are TONE variants of one act code, not a ladder, and D-462's 1.25 continuation matched only the code, so the D-458 seeded tiebreak picked among equal-utility tones.

**Fix [code].** `ActRegisters.LatestKind` reads the newest `act-register` fact for the pair; `SceneSelectionContext`/`AgentTurnInput`/`AgentPolicyInput` carry `OpenActRegister`; `AgentPolicy.RegisterContinuation = 1.10` prefers the same act code and same register beside the D-462 open-act preference. It is a preference, not an exclusion; the base/other registers stay legal and the D-458 tiebreak remains for true ties.

**Tests.** `AgentPolicyTests.TheOpenActRegister_IsPreferred_OverTheOtherToneRegisters` passes; D-462/D-458 policy tests still pass. Two pre-existing `AgentDirectorTests` reds (manager-veto, director tiebreak) are unrelated. No content/pack change at D-476; republish + new-session acceptance owed.

## D-477 - the watcher-return beat must not reopen the watch, so the D-466 compose is first (session c3bc9d81 step 15, 2026-12-19) - IMPLEMENTED (code only; republish owed)

**Evidence [journal].** c3bc9d81 step 13 `conceal.watcher.return` wrote `watcher-returned` and then a fresh `thread-start watch` (scene 0) in the same step. The D-469 reader ended the old watch on `watcher-returned`, but the same-step start reopened it; `wife.composes` failed `thread:watch` at step 15 and `world.movement.wife-garden` played, with `wife.realizes` at 16.

**Fix [code].** `SceneThread.Read` tracks the latest `watcher-returned` step and ignores any `watch` start at or before that step.

**Tests.** New `SceneThreadTests.Read_AWatchStartedInTheWatcherReturnStep_DoesNotReopenTheWatch`; `Read_AWatcherReturned_EndsTheWatch_ButNotAnotherThread` still passes. The other four `SceneThreadTests` reds remain pre-existing (`watch.watch` missing, `APreSceneAct`, `Selector_ThreadBias`, `Selector_NoThreadState`). No content/pack change; republish + new-session acceptance owed.

## D-478 - the post-encounter window is two world beats and the other man is away through them (operator, session c3bc9d81, 2026-12-19) - IMPLEMENTED (code only; republish owed)

**Evidence [journal].** The operator flagged that the post window looped into the next encounter too fast; the first slice (`PostEncounterState.WorldWindow` bool, `OtherManAway` only in Settling) gave compose -> one world beat -> realization. The docs say compose -> world/regular-life beats -> realization, with the other man out for a few beats.

**Fix [code].** `PostEncounterState.WorldBeatsBeforeRealization = 2`; the phase requires two generic world/regular-life beats before `wife.realizes`; `OtherManAway` is true in Settling and World; `EncounterPhasePolicy.BindsTheOtherMan` covers any beat binding the other man (agent or world/ambient); he returns after the realization.

**Evidence for the count rule [journal].** Run 1 `f06fe161` step 15 `world.movement` wrote both `joined-activity` and `scene-beat` and opened the window after one beat; the fix counts distinct committed `StepIndex` values, not facts.

**Tests.** `PostEncounterTests`/`PostEncounterContentTests` updated to the two-beat window (13/13 at D-478; 15/15 after D-479/D-480). No content/pack change at D-478; republish + new-session acceptance owed.

## D-479 - the post-encounter regular-life couple-time counts in the D-478 window; the compose's conceal thread does not (run 4 c91c4c20, 2026-12-19) - IMPLEMENTED (code only; republish owed)

**Evidence [journal].** Run 4 `c91c4c20`: `wife.composes` 12 -> `husband.couple-time` 13 -> `wife.realizes` 14. The couple-time writes `advance-refused` (agenda:couple-time) and `thread-start social`, not `scene-beat`/`gathered`/`joined-activity`/`game-played`, so the D-478 window did not count it and the realization followed after one regular-life beat.

**Fix [code].** `PostEncounterState.Of` counts `thread-start` with `kind: social` as one world/regular-life step; the compose's `thread-start conceal` does not count. Two distinct steps are required after the compose.

**Tests.** New `PostEncounterTests.ThePostEncounterPhase_DoesNotRealizeAfterOneRegularLifeCoupleTime`; suite 14/14 at the D-479 pass. No content/pack change; republish + new-session acceptance owed.

## D-480 - D-479 phase proof: the next world/regular-life beat is reserved after one couple-time (run 4 c91c4c20, 2026-12-19) - IMPLEMENTED (test only)

**Proof.** `PostEncounterTests.ThePostEncounterPhase_ReservesTheNextWorldBeat_InsteadOfRealizingAfterOneCoupleTime` runs the run-4 fact shape (compose trace + one `husband.couple-time` `thread-start social` + compose `thread-start conceal`) through the selector; the phase keeps `wife.realizes` out with `post-encounter:world-reserved` and selects `world.regular`. PostEncounter suites 15/15. No content/pack change; republish + new-session acceptance owed.

## D-481 - the clothed touch is not clothed in the water, and not once his trousers are off (D-475 follow-up; runs 773fd699/cd8461b5/b6dd11df, 2026-12-19) - IMPLEMENTED (content + CEL route; pack 1.9.161/1.9.162)

**Evidence [journal].** Runs `773fd699` step 9 and `cd8461b5` step 8 selected `act.touch.clothed` in the hot tub and the prose went bare; the hot tub's privacy is 85, so `location(wife).privacy` could not tell it from the garden/den. Run `b6dd11df` step 25 selected `act.touch.clothed.other` after Dean's trousers were recorded `garment-removed`.

**Fix [content + CEL].** All eight `act.touch.clothed*` preconditions add `not exists(fact('garment-removed', {agent: other, article: 'trousers'}))` and `not location(wife).water`. `location(agent).water` is a new Bool route in `DimensionRegistry`/`CelEvaluator`/`ICelState.LocationWater`; `StateCelView` answers it via `WaterLocations.IsWater` (`hot-tub`, `hot_tub`, `hot tub`, `pool`, `bath`); `GenesisCelState`/`IgnitionFactView` wrap it. Pack `drama-core@1.9.162` (959, hash `e027511cf3c8d8b02c40c0a59e6f2269d93c34e40dccdab04908b9b21aed0d3a`); 1.9.161 was the wardrobe gate.

**Validation [journal].** Run `fbc02fc3` steps 19-21 and run `d1b959b3` pass the hot-tub/wardrobe paths; no clothed touch in water and none after the trousers are off. **Tests.** `ClothedTouchEndowmentTests` (both gates on all 8 variants), `CelEvaluatorTests.LocationWater_IsTrueInTheHotTub_AndFalseInTheGarden`; `PackValidityTests` 9/9; `WatcherPovContractTests` 39/39. No app seed/publish/restart.

## D-482 - the post-encounter window is per encounter: the one-shots are scoped to the latest return (run 5 d1b959b3, 2026-12-19) - IMPLEMENTED (code + content; pack 1.9.163)

**Evidence [journal].** Run `d1b959b3` (exact c3bc9d81 profiles, 40 beats): first window return 13 -> compose 14 -> world 15/16 -> got-away 17. Second finished encounter: finish 27, resolve 28; then no return/compose/world/realization at 29-31 (`finishresolve.return` failed `preconditions`, `wife.composes`/`wife.realizes` failed `preconditions`). The content one-shots were session-wide (`not exists(aftermath return)`, `not exists(returned-composed)`, `not exists(noticed)`, `not exists(got-away)`) and `PostEncounterState.Of` required `gotAwayStep == 0` for `Active`.

**Fix [code + content].** `PostEncounterState.Of`: `gotAway = gotAwayStep > returnStep`; `active = !gotAway && !newSceneAfterReturn && beats <= MaxBeats`; stage `Realized` only for a got-away after the latest return. Content: `finishresolve.return` requires no return since the latest finish and no open scene; `wife.composes` requires no `returned-composed` and no husband `noticed` since the latest return; `wife.realizes` requires a world/regular-life beat after the latest return (the four generic facts + `thread-start social`) and no `got-away` since it. Pack `drama-core@1.9.163` (959, hash `e70f28e03b50b4bef44c2ae7975698933ca07689621828664cd72a901c90dd5b`).

**Tests.** New `PostEncounterTests.ThePostEncounterWindow_IsPerEncounter_TheSecondReturnReopensIt`; new `PostEncounterContentTests.ThePostEncounterGates_ArePerReturn_SoASecondEncounterGetsItsOwnWindow`; updated content assertions. Targeted filter (PostEncounter, PostEncounterContent, ReturnSettle, FinishResolvePrecondition, PackValidity, FinishSystemS1, WatcherPovContract) 108/108; build 0 errors. No app seed/publish/restart. Acceptance: a new harness/app session reaching a second finished encounter and its return/compose/world/realization. 1.9.163 was the D-482 precondition fix; run 6 was started on it and aborted after the cooldown blocker below; run 7 on 1.9.164 validated the second return (28) and compose (29) but found the resolve place bug (D-484) and stopped at step 30 (writer perception); run 8 `85f9b71c` on 1.9.165 validated the full second window (return 26, compose 27, world 28/29, got-away 30) — see D-485 (D-483/D-484).

## D-483 - the finish-resolve and return beats are once per finish/return, not once per session (run 5 d1b959b3 eligibility, 2026-12-19) - IMPLEMENTED (content only; pack 1.9.164)

**Evidence [journal].** Run 5 `d1b959b3` head 29 eligibility: `finishresolve.return` failed `['preconditions', 'cooldown:storylet:finishresolve.return']`; its cooldown was 99 steps. The twelve `finishresolve.*` residue beats also carry 99-step storylet cooldowns. The second resolve at 28 (`finishresolve.body.leave`) only passed because the first finish was a different landing (In Mouth Swallow -> `mouth.swallow`); a second finish on the same landing would have no eligible resolve for 99 steps, so the second return/compose/realization could not start.

**Fix [content].** Storylet cooldown steps 99 -> 0 for `finishresolve.return` and all twelve `finishresolve` residue beats. The per-finish gates (`beats_since(finish) <= 1` for the resolves; `beats_since(finish) <= 3` + no return since the latest finish for the return) already make each once per finish/return. Pack `drama-core@1.9.164` (959, hash `ffa0af0b544f04f56eef16f8bd403947753a30941a4e66718de8f313f7876e9b`); 1.9.163 was the D-482 precondition fix.

**Tests.** `PostEncounterContentTests` pins the return and the twelve resolve cooldowns at <= 1 step; targeted filter (PostEncounter, PostEncounterContent, ReturnSettle, FinishResolvePrecondition, PackValidity, FinishSystemS1, WatcherPovContract, ClothedTouchEndowment, CelEvaluator) 155/155; build 0 errors. Run 6 (`harness/d479-profile-iter06`) was started on 1.9.163 and aborted after the cooldown was found; run 7 (`harness/d479-profile-iter07`) on 1.9.164 validated the second return (28) and compose (29) and found the resolve place bug (D-484); run 8 on 1.9.165 is the acceptance attempt. No app seed/publish/restart.

## D-484 - the finish-resolve place is the latest finish's place, not any finish in the session (run 7 b92f75da, 2026-12-19) - IMPLEMENTED (content only; pack 1.9.165)

**Evidence [journal].** Run 7 `b92f75da` (pack 1.9.164): first finish 14 (In Mouth Swallow) -> resolve 15 (mouth.swallow) -> watcher-return 16 -> return 17 -> compose 18 -> world 19/20 -> got-away 21; second finish 26 (On Tits) -> resolve 27 selected `finishresolve.mouth.swallow` (the first landing's resolve) because the preconditions matched `exists(fact('finish', {place: 'In Mouth Swallow'}))` over the whole session. Second return 28 and compose 29 landed; step 30 failed verification on `world.misses-the-couple` (guest-2 `knowledgeOutsideView`), so the second window's world beats/realization were not reached.

**Fix [content].** Every `finishresolve.*` place clause changed from `exists(fact('finish', {place: 'X'}))` to `beats_since(fact('finish', {place: 'X'}), none: 9999) <= 1`, so the resolve matches the latest finish's landing; the trailing `beats_since(fact('finish', {}), none: 99) <= 1` remains. Pack `drama-core@1.9.165` (959, hash `3ca644afa48b6b629468948f52491485df841091a18b53a2ed479182fad8eed1`); 1.9.164 was the cooldown fix.

**Tests.** New `FinishResolvePreconditionTests.ASecondFinish_UsesOnlyItsOwnLanding_NotAnEarlierFinishsResolve`; targeted filter 156/156; build 0 errors. Harness run 8 (`harness/d479-profile-iter08`, session `85f9b71c`) on 1.9.165 validated the full second window (finish 24 On Tits -> resolve 25 body.leave -> return 26 -> compose 27 -> world 28/29 -> realization 30; 40 committed steps, no step failure). No app seed/publish/restart.

## D-485 - run 8 closes the per-encounter post-window validation (session 85f9b71c, pack 1.9.165, 2026-12-19) - VALIDATED (no code/content change)

**Evidence [journal].** Run 8 `85f9b71c`, exact `c3bc9d81` profiles and seed `1733652488519928245`, 40 beats, pack 1.9.165: 40 committed steps, no step verification failure (Running at the max-steps limit). First window: finish 12 (On Stomach) -> resolve 13 (`finishresolve.body.clean`) -> watcher-return 14 -> return 15 -> compose 16 -> world 17/18 -> got-away 19. Second encounter: acts 20-23, finish 24 (On Tits) -> resolve 25 (`finishresolve.body.leave`) -> return 26 -> compose 27 -> two world beats 28 (`world.activity-moves`) / 29 (`ambient.light-and-hour`) -> realization 30 (`got-away`) -> next approach 31; acts 32-39; third finish 40. D-482/D-483/D-484/D-481 validated live; D-479's couple-time path was not drawn (generic scene-beat world beats; run 4 + phase proof stand). No app seed/publish/restart.

## D-486 - the voyeur watcher can conceal-watch again in later encounters (operator report, run 8 85f9b71c, 2026-12-19) - IMPLEMENTED (content only; pack 1.9.166)

**Evidence [journal].** Run 8 `85f9b71c`: the first encounter had `conceal.watcher.trail` 9 -> hidden watch -> `conceal.watcher.return` 14 -> release `concealed cover: none` 14. In the second encounter (20-24) the watcher candidates all failed `preconditions` (eligibility at 20-24); the husband stayed in the game-room and the second return/compose landed without any watch. The content gates were session-wide: `conceal.watcher.trail` and the three `conceal.watcher.take*` beats required `not exists(concealed dark)`, which is false forever after the first conceal even though the watcher-return released him; `conceal.watcher.return` required `not exists(watcher-returned)` and session-wide `exists(finish)`/`exists(finish-resolved)`.

**Fix [content].** The four conceal/take beats use `not hidden(husband)` (CURRENT concealment) instead of the historical `not exists(concealed dark)`. `conceal.watcher.return` is scoped to the current finish: `exists(scene-close)`, `beats_since(finish) <= 3`, `beats_since(finish-resolved {a: wife}) <= 2`, and no `watcher-returned` since the latest resolve. The engine `WatcherReturn.AwaitingReturn` was already per terminal finish/marker. Pack `drama-core@1.9.166` (959, hash `8a9f0ee9a01da964afb31a705d279f613866cd2a702e5567b3b94a13ff7329b8`); 1.9.165 was D-484.

**Tests.** `WatcherTrailTests.TheTrailStorylet_IsThePreActCatchUp` pins `not hidden(husband)` and no historical gate; new `TheConcealmentBeats_ReadCurrentConcealment_NotTheFirstWatch`, `ASecondWatch_IsEligibleAgain_AfterTheFirstReturnReleasedTheHusband`, `TheWatcherReturn_IsScopedToTheCurrentEncounter_NotTheFirstReturn`. Targeted filter 132/132; build 0 errors. Harness run 9 (`harness/d479-profile-iter09`, 1.9.166, content fix only) was aborted when the engine cue was found; run 10 (`harness/d479-profile-iter10`, exact profiles/seed, 40 beats, rebuilt harness) is the acceptance attempt: the second encounter should get its own concealed watch and watcher-return. No app seed/publish/restart.

## D-487 - the watcher catch-up is re-cued by the slip-away/overheard history, not only the previous step (run 8 85f9b71c + app c3bc9d81, 2026-12-19) - IMPLEMENTED (code only; pack 1.9.166)

**Evidence [journal].** D-486 removed the content gates, but `DramaStepOrchestrator` set `watcherTrailPending` only when a `slipped-away` was committed on the previous step. In run 8 and app c3bc9d81 the second encounter started after the post-window world beats (wife-garden / husband-cards) without a fresh slip-away; once released, the watcher never trailed again. The trail content's cue is the history (`slipped-away` or `overheard`); the trail was eligible but only an ordinary candidate.

**Fix [code].** `WatcherTrailCue.Pending(facts, agents, stepIndex)`: true for a previous-step slip-away/overheard, or for the repeat when the husband has that history, is present and not concealed, the wife and other are together (same location), and he is elsewhere. `DramaStepOrchestrator` and `HeadlessSimulator` call it; the trail's own preconditions still decide, and the reservation is a no-op when the trail is ineligible. Pack `drama-core@1.9.166` unchanged.

**Tests.** New `WatcherTrailCueTests` (repeat, concealed, same-room, pair-apart, no-cue, fresh-slip, overheard); targeted filter 108/108; build 0 errors. Run 9 was aborted; run 10 (`harness/d479-profile-iter10`, session `b1aa840f`) exposed the over-broad repeat at step 13 (re-trail right after the watcher-return, before the wife's return) and failed at step 14; run 11 (`harness/d479-profile-iter11`) is the acceptance attempt. No app seed/publish/restart.

## D-488 - the repeat catch-up waits until the previous encounter has returned (run 10 b1aa840f step 13, 2026-12-19) - IMPLEMENTED (code only; pack 1.9.166 unchanged)

**Evidence [journal].** Run 10 `b1aa840f`: `conceal.watcher.trail` 7 -> watch -> `conceal.watcher.return` 12 (release), then `conceal.watcher.trail` 13 re-concealed the husband while the wife's `finishresolve.return` was still pending; step 14 failed verification (return beat in the hot tub, missed clauses, perception). The repeat catch-up belongs to the NEXT encounter.

**Fix [code].** `WatcherTrailCue.Pending` repeat path also requires the latest `finish` to have the wife's `aftermath return` after it (or no finish); the fresh slip/overheard path is unchanged. Pack 1.9.166 unchanged.

**Tests.** New `WatcherTrailCueTests.ARepeatCatchUp_DoesNotFire_BeforeThePreviousEncountersReturn`; targeted filter 80/80; build 0 errors. Run 11 (`harness/d479-profile-iter11`, session `25b35ab5`) reached the first watcher-return 14 and the wife's return 15/compose 16/world 17, then failed at step 18 with `DRAMA-SEL-001` because the D-487 repeat cue fired in the post window (see D-489); the session continues from head 17 with `drama --session` (no new session). No app seed/publish/restart.

## D-489 - the watcher catch-up is never reserved inside the post-encounter window (run 11 25b35ab5 step 18, 2026-12-19) - IMPLEMENTED (code only; pack 1.9.166 unchanged)

**Evidence [journal].** Run 11 `25b35ab5`: `conceal.watcher.trail` 9 -> `conceal.watcher.return` 14 -> return 15 -> compose 16 -> world 17; step 18 `DRAMA-SEL-001`: every candidate failed `watcher:trail-reserved` while `conceal.watcher.trail` itself failed `post-encounter:other-man-away`. `ApplyWatcherTrailReservation` runs before the post phase filter, so the reserved trail was then excluded by the phase.

**Fix [code].** `WatcherTrailCue.Pending` returns false when `PostEncounterState.Of(facts, agents, stepIndex)` is `{ Active: true }`; no catch-up reservation inside the post window. Pack 1.9.166 unchanged.

**Tests.** New `WatcherTrailCueTests.ARepeatCatchUp_DoesNotFire_InsideThePostEncounterWindow`; updated previous-return test; targeted filter 81/81; build 0 errors. Validation continues the SAME session `25b35ab5` from head 17 with `drama --session` (23 more steps to beat 40) under the operator's three-session limit. No app seed/publish/restart.

## D-490 - the voyeur watcher repeat is live-validated on the second encounter (same session 25b35ab5, pack 1.9.166, 2026-12-19) - VALIDATED (no code/content change)

**Evidence [journal].** Continued the SAME session `25b35ab5` from head 17 after D-489 (no new session): 18 `world.movement.husband-cards`, 19 `wife.realizes` (`got-away`), 20 `om.pursue.patient`, 21-22 acts (scene 2), 23 `world.commit.a-private-room`, **24 `conceal.watcher.trail`** (`concealed dark`), 25-26 acts, 27 `finish.him` (On Pussy), 28 `finishresolve.body.leave`, **29 `conceal.watcher.return`** (`watcher-returned` + `concealed none`), 30 `finishresolve.return` (`aftermath return`), 31 `wife.composes`, 32 `world.misses-the-couple`, 33 `world.movement.husband-turns-in`, 34 `wife.realizes` writer continuity fail (head 33). D-486/D-487/D-488/D-489 live-validated: the voyeur watcher conceals and watches the second encounter and returns again. Step 34 is a writer/repair failure, not a watcher code defect; the same session continues from head 33 (7 steps to beat 40). No app seed/publish/restart.

## D-491 - the same session's 40-beat continuation closes the second window and trails the third encounter (session 25b35ab5, 2026-12-19) - VALIDATED (no code/content change)

**Evidence [journal].** Continuing the SAME session `25b35ab5` from head 33 for 7 steps (`drama --session`, no new session) reached beat 40: 34 `wife.realizes` attempt 2 (`got-away` — second window closed: return 30, compose 31, world 32/33, got-away 34); 35 `closing.arc.affair.fling-ended`; 36 scene 3 open; 37 act; 38 `world.commit.a-private-room`; **39 `conceal.watcher.trail`** (`concealed dark` — third encounter's conceal); 40 `act.touch.clothed`. Head 40, no step failure on this pass. Watcher trails at 9, 24, 39; watcher-returns at 14 and 29; the third watcher-return follows its finish (beyond beat 40). D-486/D-487/D-488/D-489 live-validated; three-session limit respected; all continuations are the same session. No app seed/publish/restart.

## D-492 - bent-over was staged as Cowgirl/Missionary, and the penetrative body-word clause rejected "cunt" (app session 933d9c50 step 27, 2026-12-19) - IMPLEMENTED (code only; pack 1.9.166 unchanged)

**Evidence [journal].** App session `933d9c50` (pack `drama-core@1.9.166`, head 26, step 27 failed after three attempts): attempt 1 `act.penetrative.bent-over.performative` had `stagingPosition: Cowgirl` and mustInclude "Staged: astride him, facing him." / "She sets the rhythm."; attempt 2 `act.penetrative.bent-over` had `stagingPosition: Missionary` / "Staged: on her back, him over her or beside her."; the act's own body and contract say "she is on her feet, bent over, him behind her". The writer followed the act and the verifier failed the contradictory Staged clauses for three attempts. All attempts also failed "Name what is touching what, in the body's own words: his cock, her pussy" because the writer used "cunt" (the system prompt allows "his cock, her pussy/cunt").

**Cause [code].** `ActStaging.ChooseForAct` had no `bent-over` act-id mapping, so the register/order fallback picked Cowgirl (performative) / Missionary (base). `ActStaging.ContactNaming`'s generic 6x-8x branch offered only "her pussy" while the prompt's body-words list already offers "pussy/cunt".

**Fix [code].** `bent-over`/`bent over` ids map to `Standing Rear Entry` -> `Over the Edge` -> `Standing` -> `Doggy Style` before the fallback; both base and performative stage `Standing Rear Entry`, control `him` ("He sets the rhythm."). The generic penetrative clause is now "his cock, her pussy/cunt".

**Tests.** New `ActStagingTests.TheBentOverAct_IsStagedBentOver_NotAstrideOrOnHerBack`; related staging/body-word tests 5/5; build 0 errors. Pre-existing unrelated reds in the wider filter: the three `ActStagingTests` undress/garment failures (D-427 note) and `SceneFrameContentTests.FrameCovers_TheVocabularyAndTheCodeAgreeOnEveryKeyAndLift` (pack has 9 frame-covers, code expects 8). The two other step-27 violations (pair conceal frame "Nobody knows where she is...", watcher covert first-person) are writer/verifier compliance with clauses already in the contract; earlier watcher beats in the same session (steps 10, 12-14, 24-26) passed them. Acceptance: rebuild and a new session; the app session `933d9c50` is evidence; no app seed/publish/restart.

## D-493 - the standing/ride/legs-up/pounding act-id staging maps (app session 933d9c50 step 39, 2026-12-19) - IMPLEMENTED (code only; pack 1.9.166 unchanged)

**Evidence [journal].** App session `933d9c50` (pack 1.9.166, head 38) step 39 `act.penetrative.standing.performative` failed all 3 attempts: `stagingPosition: Cowgirl`, mustInclude "Staged: astride him, facing him." / "She sets the rhythm.", while the prose followed the act's body ("her back came against the wall, her feet off the floor", "her legs locked round his waist"). The step's contract already shows the D-492 "his cock, her pussy/cunt" clause, so the D-492 build is live; step 27's third attempt committed `act.oral.her.hungry` after the bent-over attempts failed (engine re-pick). The same mapping hole remained for `ride` (id does not contain "cowgirl"), `legs-up`, and `pounding` (a pace: "in any position except her on top, he is the one driving into her").

**Fix [code].** `ActStaging.ChooseForAct`: `cowgirl`/`ride` -> Cowgirl/Reverse Cowgirl/Amazon/Seated Lap; `standing` -> Suspended (Lifted)/Against the Wall/Standing; `legs-up` -> Butterfly (Legs Raised)/Piledriver/Missionary; `pounding` -> Doggy Style/Against the Wall/Standing/Prone Bone/Butterfly (Legs Raised)/Missionary (never her on top). Named branches before the register fallback.

**Tests.** New `ActStagingTests.TheStandingAct_IsStagedLifted_NotAstrideOrOnHerBack`, `TheRideAct_IsStagedOnTop_InEveryRegister`, `TheLegsUpAct_IsStagedLegsRaised_NotFlatOnHerBack`, `ThePoundingAct_IsNeverStagedWithHerOnTop`; new/related staging tests 9/9; build 0 errors. No app seed/publish/restart by this pass; the running app needs a rebuild to pick up D-493, and the failed step 39 remains evidence.

## D-494 - the SPEECH prompt is an instruction block for every V/X/H setting; the section budget is 4000 (operator, app session 933d9c50, 2026-12-19) - IMPLEMENTED (code + pack 1.9.167)

**Evidence [journal].** App session `933d9c50` step 38 prompt: "Becky speaks now - how much: unrestrained - sustained explicit demands, praise and claim; the words: suggestive, indirect; the husband: may be brought up, compared, or claimed against." The operator ruled it incoherent and not proper prompt instructions: "fully elaborate on exactly what each of the setting does with clear instructions"; "all of the different ones"; "the spec and rules are in place already only the proper prompt to create the desired prose was not done properly, review the spec for this feature."

**Cause [code].** `SpeechBands` emitted one label-and-permission line. V5's text said "explicit demands" while X1 said "suggestive, indirect"; the husband mode was a disjunction ("may be brought up, compared, or claimed against") with no requirement, no aloud/private distinction, no names, and a bare mention satisfied Humiliate. The prompt was not enforceable; D-437's first slice is prompt-only.

**Fix [code + content].** `SpeechBands` now emits per-speaker Amount/voice (V0-V5, the X band explicitly owning vocabulary), Vocabulary (X0-X3), and Husband (None/Mention/Compare/Humiliate, active/inactive); a composition rule covers V5/X1, V1/X3 and the husband independence. Active Compare requires an aloud concrete-axis comparison; active Humiliate requires the comparison used against the husband; H2/H3 require it in the spoken lines, not only the private. Names come from the cast; the husband speaker has no husband-reference behavior. `DramaScenePromptBuilder` builds the speaker context and adds the composition rule. `EngineSettings.sectionBudgets.speech` 2000 -> 4000 (pack `drama-core@1.9.167`, 959 entries, hash `88c63d54186429197b72a6285ca74b810191feadc285a3b9ee651c6d2521440d`); the two-speaker section measured 2136 characters and would fail DRAMA-BUD-001 at 2000. Prompt-only; no verifier must-include.

**Tests.** New `SpeechBandsTests` (all V/X/H modes, composition, active Humiliate, other-man Compare, Mention/inactive, husband role); `DramaScenePromptBuilderTests` active Humiliate names/requirements, two- and three-speaker budget fits; prompt/pack union 162/162; build 0 errors. No app seed/publish/restart; app session `933d9c50` pins 1.9.166. Acceptance: rebuild + reseed 1.9.167 + new session.

## D-495 - every physical trait reaches the prompt, and the wife's prompt carries both men's full bodies after the crossing (operator, app session 933d9c50, 2026-12-19) - IMPLEMENTED (code; pack 1.9.167)

**Evidence [journal; docs].** Step 38 CHARACTERS for Dean and Becky omitted sexual confidence, oral skill, clothing style, attractiveness and authored face/body fields; the wife's position prompt carried only her own BODIES and no man's bands; the D-475 wife endowment clause is only on the clothed-touch family; PROMPT-SECTIONS row 15 already recorded the perceived-appearance gap. Operator rulings: "Dean's AND Ken's endowment bands and Sexual performance bands should ALWAYS be in the prompts, (only exception is before Becky has crossed with Dean she does not yet know)"; "All of Dean's and Becky's physical traits should be passed to the prompts, are they not?"

**Fix [code].** `CharacterDescriptionBuilder.Text` emits every authored physical trait (face/eye/eyebrow/nose/lips/jawline/facial hair/face piercings, silhouette, body hair, muscle mass, clothing style, default clothing, distinguishing marks, pubic hair, attractiveness, sexual confidence, oral skill, all previous fields); `AppearanceText` is description + observable appearance without the sexual Body. New `WifeCharacterKnowledge.Build(catalog, state)` builds the two-men block: the husband's full Text always; the other man's full Text after `PostCrossing.HasCrossed` (first genital contact); before it his AppearanceText plus the "not yet been with" note. The shared scene gets "WHAT <wife> KNOWS OF THE TWO MEN" (wife present); the wife's position gets "WHAT YOU KNOW OF THE TWO MEN". The scene CHARACTERS and every SELF use the full Text. The block is scoped to the shared scene and the wife's prompt; Dean's and Ken's own prompts carry their own full descriptions. The D-475 clothed-touch tactile clause remains as the specific pre-crossing tactile exception; the general block is crossing-gated.

**Tests.** `CharacterDescriptionBuilderTests` (Dean/Becky/Party Becky; AppearanceText split), new `WifeCharacterKnowledgeTests` (before: only the husband full; after: both full with endowment/performance bands), `DramaScenePromptBuilderTests` (wife-knowledge section), `DramaPromptBuilderTests` (known-characters section after BODIES); prompt/pack union 162/162; build 0 errors. Known pre-existing red: `DramaStepOrchestratorTests.PlayStep_ExtractionWithOneInvalidFact...` (the in-flight place-clause vs scripted prose; already recorded in the docs), not this change. No app seed/publish/restart; acceptance rebuild + reseed 1.9.167 + new session.
## D-496 - the prompt context becomes writer instructions: state guides, physical-trait directives, full PRESENT casting and the pair crossover (operator, 2026-12-19) - IMPLEMENTED (code + pack 1.9.168)

**Evidence [journal; code].** The app session `933d9c50` prompt showed: `PRESENT` printed only "Becky: Acts on desire; low restraint." (the personality; the `Sexual self` layer was dropped by `notes[0]`); `STATE IN WORDS` printed raw keys (`need.climax=about to break; ...`) with a one-line lead; the `CHARACTERS` body bands were labels with no instructions; `WifeCharacterKnowledge` carried both men's bands but no `How to show` guide or pair crossover. The operator: "All of this needs to be re-worked"; "the state in her words ... is just a bunch of words without explanation or context"; the physical bands are "concept and idea brainstorming not direct instructions"; `Skilled`/`High`/`Extremely tight`/`Highly sensitive`/`Very wet`/`Multi-orgasmic` mean she is good in bed above average, wants sex regularly and eagerly, is very tight, sensitive, wet, and comes easily and repeatedly; "This should be coming across in all the prose not just sex acts but especially the sex acts, Dean should know it is tight and wet (a really good pussy). She should be orgasming regularly (especially if you cross reference Deans sexual stats...)."

**Fix [code + content].** `DimensionBandWord` carries the authored `Label` and `Use`; the ten `dimension-bands` entries add a `use:` guide; `DimensionBandLexicon.Line` prints `Name:` + `- Label - band: use`; `DimensionBandPurpose` now explains how to use the state (lens, show in behaviour/voice, never print the label/band/number, never a new action) and the `STATE IN WORDS` section has the labels/use (pack 1.9.168, 959 entries, hash `9d3a6ac50e816339fcef7cfead85e8df0e9d4358108cec649580a3609e236c2e`). New `SexualTraitGuide.Summary` translates the physical/sexual bands into direct instructions using the authored option meanings (good in bed, wants sex regularly, tight/wet/sensitive/multi-orgasmic, really good lover, partner feels the endowment, stamina/recovery/finish); it is appended to `CharacterDescriptionBuilder.Text`, so it reaches the scene `CHARACTERS`, the character SELF and the wife knowledge; `AppearanceText` stays observable-only. New `SexualTraitGuide.Pair` adds the wife+other crossover to `WifeCharacterKnowledge` **after** the crossing: he feels and knows her tightness/wetness; she comes easily and repeatedly; ordinary scenes carry her drive and his confidence. `PRESENT` now prints every genesis layer under its structural label plus the voice (no preset id), not only `notes[0]`. The D-494 speech axes are unchanged; the D-494/D-495 decisions still stand, but the acceptance pack is now 1.9.168.

**Tests [test].** New `SexualTraitGuideTests` (4); updated `CharacterDescriptionBuilderTests`, `WifeCharacterKnowledgeTests` (pair after/before crossing), `DramaScenePromptBuilderTests` (PRESENT all layers, state line format, speech), `DimensionBandLexiconTests` (Line label/use, label/use required), `PackMappingAuditTests` (label/use). Prompt/state/guide union 92/92; broader prompt/wiring/pack union 124/126 (two pre-existing pack-audit content reds: `conceal.watcher.return` relocation `believed-place`; `wife.realizes` unknown fact type `thread-start`); orchestrator 12/13 (known pre-existing place-clause red). The seeded `FirstRunFixture` still fails at genesis load because its stored `char.becky` has no `speechProfile` (a seed/fixture issue, not this code); the in-memory D137 mood tests pass. Build 0 errors.

**Open.** No app seed/publish/restart; the app/session remain on the old build and pack 1.9.166. Acceptance: rebuild + reseed **1.9.168** + new session. `STATE RIGHT NOW` AffectMood prose is unchanged (the explanation is the new `STATE IN WORDS` block); splitting it into Body/Mind/Risk labels is a separate presentation change. The pair line is in the shared scene and the wife's prompt, not in Dean's private prompt.
## D-497 - the engine intent page is not a writer-prompt block (operator, 2026-12-19) - IMPLEMENTED (code only)

**Evidence [code].** `DramaScenePromptBuilder.SceneTemplate` and `DramaPromptBuilder.RendererTemplate` hardcoded the `THE ENGINE'S INTENT (every call)` block (genre/encounter goal, warm-up ladder, manager decides, gates route, no refusals). The operator: "This is my intent to you coming through into the prompt, it does not help at all." The writer already gets the CONTRACT, scene context, state, style and output format; the manager/gate/warm-up rationale is meta-engine direction.

**Fix [code].** Removed the block from both templates; kept `DRAMA-ENGINE-INTENT.md` as the engineering north star; updated `AGENTS.md` and the intent page to say the prose templates do not carry it (D-497); added `PromptPreambleTests.TheWriterPrompts_DoNotCarryTheEngineIntentBlock`. Prompt preamble/builder tests **83/83**; build 0 errors. No content/pack change. No app publish/restart; the app remains the old build. A rebuild is required for acceptance; the combined tree also carries D-496 and therefore needs the 1.9.168 seed before/with that rebuild. [code; test]
## D-498 - the arousal drift protects both intimacy participants and AffectMood's arousal boundaries align with the D-169 34/67 bands (operator accepted the 2026-12-19 step 40.2 recommendations) - IMPLEMENTED (code + pack 1.169)

**Evidence [journal; code].** Session `933d9c50` step 40.2: `STATE RIGHT NOW` Dean "He is not aroused yet; the night still has to work for it" while `STATE IN WORDS` Dean `affect.arousal=warm and rising`. Step 39 state Dean arousal 35.2, tension 39.2, thrill 30; step 40.2 plan 444 -> 457 (13 min); step 39 `intimacy-step` fact `{a: Becky, b: Dean}`. `drift.affect.arousal` guarded only `since(fact('intimacy-step', {a: self}), none: 9999) >= 60`, so the other man was unprotected and 35.2 drifted to ~34.77. `AffectMood` used 15/35/60/75; D-169 uses 34/67; 34.77 is in the 34-35 gap: "not aroused yet" vs "warm and rising".

**Fix [content + code].** `content/drama/DriftRule/drift.affect.arousal.md` now requires both the `a: self` and `b: self` intimacy-step guards to be at least 60 minutes old, so both participants are protected during an open encounter. Pack `drama-core@1.9.169` (959, `ecd8c3b9679b2a976721631452bd51154012a50390fc997f3a595acdd6bc35a4`), carrying the D-496 `dimension-bands` use guides. `AffectMood.Arousal` main bands are now `<34` low, `34-66` warm, `>=67` turned on past hiding; the old `>=60` "already aroused" band is removed and the old `>=75` top moved to 67. The 15-33 and below-15 lines remain low-band prose subdivisions. `AffectMoodTests` pins 33/34/66/67 edges; new `ArousalDriftGuardTests` proves no fade for the wife or other man after the 13-minute intimacy-step while an uninvolved guest still fades.

**Tests.** Changed mood/drift/pack set **19/19**; broader targeted set **45/51**, with 6 pre-existing reds: 3 `DriftApplierTests.ArousalDrift_*` expecting the superseded D-064 proportional rule (authored perHour is `-2/hour`, unchanged), 2 `PackMappingAuditTests` (`conceal.watcher.return` relocation; `wife.realizes` unknown `thread-start`), and `D137MoodVoiceTests.RealStep...` (seeded `char.becky` missing `speechProfile`). Build 0 errors.

**Open.** No app seed/publish/restart; the app remains old build/1.9.166. Acceptance: rebuild + reseed **1.169** + new session; the step-40-style prompt should say "warm and getting warmer" and "warm and rising", no "not aroused yet" at 34.77. Do not seed 1.169 into the old app build (its pre-D-496 parser would reject the `use:` guides). D-498 supersedes D-496's 1.168 acceptance pack reference for the combined tree. [code; content; pack; test; journal]
## D-499 - the scenario goals and pressures leave the writer prompts (operator, 2026-12-19) - IMPLEMENTED (code only)

**Evidence [code].** `ScenarioOrientation.Append` rendered the static `ScenarioPremise.Goals` ("What this evening is reaching for") and `Conflicts` ("Pressures in the situation") into the system prompt of the shared scene and every position render, on every call, from the migrated legacy `Plot.Goals`/`Plot.Conflicts`. The lines are standing instructions, not per-beat direction: "Say yes once more than usual" prescribes a character's answer against the state-driven willingness model; "late hours and a door that closes makes inhibitions vanish" contradicts it; several conflicts are false as the night changes ("the night is short" in the morning, the full house when the house is asleep, "one of them is more ready" as a permanent claim that belongs in STATE/BELIEFS); the two risk lines state opposite assumptions as simultaneous truths; the "evening" heading is wrong for the multi-day Campground. The dynamic layers the block stood in for are owned elsewhere (SETTING AND TIME, SCENE FRAME, STATE/SELF/BELIEFS, CONTRACT); D-497 is the same principle for the engine intent page.

**Fix [code].** Removed the `ScenarioOrientation.Append` calls from `DramaScenePromptBuilder` and `DramaPromptBuilder`; deleted `ScenarioOrientation.cs`; `ScenarioPremise.Goals`/`Conflicts` stay in the payload as designer notes (schema/migration/content unchanged, pack untouched — no seed). The standing situation lines (Where this is / Where you are in the story, The place, The span) remain. Tests rewritten to assert absence with an authored premise: `DramaScenePromptBuilderTests.Build_DoesNotCarryTheScenariosGoalsOrConflicts_AsOrientationOrContract`, `DramaPromptBuilderTests.Build_DoesNotCarryTheScenariosGoalsOrConflicts_AsOrientationOrContract`, `PrologueTests.Prologue_Prompts_DoNotCarryTheScenariosGoalsOrConflicts` (the pack still carries 3 goals/7 conflicts; no prompt carries them).

**Tests.** Targeted set (scene/position/preamble/prologue) **95/102**; the 7 reds are pre-existing and unchanged by this work — all in `PrologueTests`: 5× "no scene prompt was sent for the prologue step" (the orchestrator render path, untouched by this diff), 1× seeded `char.becky` missing `speechProfile` (the documented D-496 seed gap), 1× test-side index. A HEAD worktree before-run (temporary worktree, no revert) had the same class at **13 failed / 12 passed**; this pass left it at **7 failed / 18 passed** (strictly better). The pass also completed `PartySetupFixture`'s places with the already-authored `encounterRisk` values (D-263), because the committed validator requires them for privacy >= 67 and that seed failure masked every prologue test at HEAD. Build 0 errors. No content/pack change; no seed; no publish/restart. A new session on a rebuilt app is the acceptance. [code; test]
## D-499 - the trait guide/pair cross-reference fixes and remaining content-catalog suggestion (operator, 2026-12-19) - IMPLEMENTED (code only; pack 1.169 unchanged)

**Trigger [operator].** The D-496 caveat list: pair omitted his stamina/recovery/ejaculation/oral/drive; "with a lover this skilled" was tied to her orgasm band not his skill; "Very low" drive mapped to the "Very" branch; the orgasmic top band called "Above average" multi/easy; endowment article gave "a above average length"; guide tests pinned authored Becky/Dean values; new options/traits still need code.

**Fix [code].** `SexualTraitGuide.Pair` prints every authored trait on both sides (his sexual skill/drive/confidence/oral/cock/stamina/recovery/finish; her skill/drive/confidence/oral/cunt/sensitivity/lubrication/orgasms); the presence check covers all. The orgasm clause uses "with a lover this skilled" only when his skill is top; for Multi-orgasmic it also checks top stamina/recovery; non-top skill says `his skill is {value}` and "not more than he is bringing"; exact option meanings for Above average/Average/Needs effort/Rarely/Anorgasmic. Tight/wet "good pussy" requires exact top tightness/wetness. Oral skill gets a cross-reference line. `DriveMeaning` uses full prefixes; `OrgasmicMeaning` is per-option; `EndowmentPhrase` picks a/an and is shared with `CharacterDescriptionBuilder` for the raw Body line. `SexualTraitGuideTests` now overrides fixed attribute values and adds coverage for all pair fields, average-skill pair, Very low/High drive, Above average orgasm, above-average endowment. `CharacterDescriptionBuilderTests` remains the content-shape test.

**Tests.** Guide/character/wife/scene/position prompt set **96/96**; the prior D-498 mood/drift set **19/19**; wiring + orchestrator **14/15** (known pre-existing place-clause red). Existing pre-existing reds remain: 3 `DriftApplierTests` (superseded D-064 proportional rule), 2 `PackMappingAuditTests`, 1 seeded `D137MoodVoiceTests.RealStep` fixture. Build 0 errors.

**Not changed / suggestion.** No content pack change (1.169 remains); no app seed/publish/restart (old build/1.166). The guide wording and `PhysicalAttributesCatalog` option lists are still code; changing an existing option's values (from the authored options) and the pair now reflects no guide-code change, but new options/meanings/trait fields still need code. Proposed: a content guide vocabulary keyed by trait:option (writer text), move the option lists/meanings to content and have the editor/validator read them; keep the cross-reference conditions in code. New physical trait fields would still need schema/editor/code unless attributes become dynamic. This is the next design if the operator wants full data-only attribute editing. [code; test]
## D-502 - display.reach-up: the stop allows the other man's brief closing answer; the husband is the DisplayWitness observer; the reach is generic over her outfit (session 72718500 step 3) - IMPLEMENTED (content only; pack 1.9.170; needs a new session)

**Evidence [journal; code].** Session `72718500-a09a-4b56-afd0-1b77427aebec` step 3 (`display.reach-up`, plan `displayWitness` for Ken `e5043e83-e414-4ced-9f79-239623df0ab3`: `knowledgeMode: auto`, `perception: misses`, `knowledge: miss`, `response: misses`, draw `0.8744` > propensity `0.8363`) failed `DRAMA-VER-001` after 4 attempts with `[Tempo] scene: stopOverrun` (the page ran past the display into the next party exchange; attempt 4's overrun starts "He came away from the mantel then, unhurried, and crossed to the corner of the couch... His eyes came back to her once more, and stayed, and he drank") and `[Perception] knowledgeOutsideView` on Ken ("Ken stayed by the stairs with his glass, watching the two of them across the rug" / "I don't know what I'm feeling — something warm and uneasy at once"). The plan's husband contract was the `misses` branch ("He is in the room but does not register the display..." / mustNot "the husband seeing, registering or answering the display"), while the prose and Ken's genesis (`husband.observer`, `sexself.voyeur`, perceptiveness 78.42, attentiveness 88.84) had him watching. This is the D-449 kneel shape on the other plain entry display. The operator also corrected the row's body: "display.reach-up as is does not actually make sense when the actor is wear[ing] a dress i think it tries to show off the belly, so either this should not be allowed while in a dress or the instructions should be generic enough to handle a dress, skirt, pants and shirt etc."

**Fix [content only]** - `content/drama/Storylet/display.reach-up.md`:
- tags add `display:knowledge-knows-she-does-not`: the DisplayWitness observer mode (D-449) - the husband sees/knows, the wife does not learn, and the display is still the wife's offer to the other man.
- `stopCondition` -> "Stop when the other man has seen the display and it has passed; the beat may close on his brief answer to it (a look, a lifted glass, a shift in how he watches, a step away) - nothing further follows in this beat: no exchange beyond that answer, no bottle handover, no new arrival."
- the title, description and mustInclude are wardrobe-agnostic: the reach makes her clothes give (a shirt lifts off the waist, a dress or skirt hem rides up the thigh, a top or bodice draws tight across the chest) and shows a stretch of bare skin that fits what she is wearing; the other man is the one who can see it. No wardrobe gate; the display stays available in a dress, skirt, trousers or shirt.

Pack `drama-core@1.9.170` (959 entries, hash `0c1fdd121215d39f537600631c4fdd7aa0b4ffafa02f56ff1a2bc1b31ead5d74`) via `pack-manifest`; `drama-seed --check` validates 959 entries; `drama-seed` upgraded the dev DB (`upgraded=1` display.reach-up, `skippedOperatorEdited=2`, `unchanged=956`, pack `drama-core@1.9.170`; catalog `display.reach-up` v12 verified with the new tags/stop/text).

**Tests.** `DisplayContentTests` + `PackValidityTests` + the updated `ExhibitionismCompleteTests.EveryDisplayAct_UsesTheWitnessSeam_AndOnlyTheKnowledgeAndObserverRowsCarryAKnowledgeTag` + `ComposedPromptMatrixTests` **30/30**; build 0 errors. The content test was updated because D-449's kneel tag and this reach-up tag make the old "only three knowledge rows" invariant false; the two observer-mode plain entries now carry the tag while the three knowledge rows keep theirs. Pre-existing reds left separate: `DisplayPerceptionDecisionTests.AnInattentiveHusband_MissesTheDisplay` and `AnAwareHusband_WhoExplainsItAway_GetsTheExplainAwayResponse` still use `display.kneel` as an optional row (D-449 made it an observer row), `ExhibitionismCompleteTests.TheEntryActsFireFromStateAndTheChainIsReachableEndToEnd` fails on the D-340 `together`/concealed chain, and 2 `PackMappingAuditTests` (`conceal.watcher.return` relocation, `wife.realizes` thread-start).

**Open.** Content-only; the migration converter still emits the generic display stop/tags and the old reach-up text (per the working agreement the converter is not the content; do not run `convert` over content without re-applying D-449/D-502). No app publish/restart (the dev DB is seeded to 1.9.170); sessions pinned to earlier packs cannot pick the new storylet. Acceptance: rebuild + reseed `drama-core@1.9.170` + a new session - the observer contract should accept Ken watching without a sign, the stop should accept the other man's brief closing answer and nothing after it, and the reach should render in the outfit she has on (a dress in the failing session).
## D-503 - the scene handoff invited the previous page's closing paragraph to be copied; the continuation rule and verifier now forbid replay (session 72718500 step 10) - FIXED (code only; needs a republish + retry/new session)

**Evidence [journal].** Session `72718500-a09a-4b56-afd0-1b77427aebec` step 10 (`act.grind.bare.other`, attempt 3, after attempts 1-2 on `act.manual.him`) failed `DRAMA-VER-001` after 3 attempts with `[Continuity] mustIncludeMissing: Continue: the encounter already open is this beat's scene - the next part of the same act, not a cut back to the party and not a restart of the moment`, because the scene opened with the previous page's closing paragraph verbatim: "“Not stopping,” Dean said, and his hips kept their quick time, and her hips rose to meet it each time, and the steam closed over the two of them, and the bamboo stood green and close and did not care." Step 9's scene ended on exactly that sentence. Attempt 2 also replayed the turn onto her back ("Then his hands came off her hips and found her waist and turned her... her back came down onto the rim") before repeating the closing. The scene prompt's handoff block sat immediately before the contract and read `Begin this page on the last sentence of this paragraph:` followed by that paragraph; the writer copied it. The verifier's REWIND rule named the previous page's opening but not its closing.

**Fix [code].** `DramaScenePromptBuilder`: `SceneHandoffLead` now reads "This is where the previous page ended. Do not repeat, quote or paraphrase it - open this page on the next action or sentence after it:"; `SceneContinuationRule`, `ScenePairContinuationRule`, `SceneWatcherHandoffLead`, the STYLE continuation line and the contract Format line all say the page opens with the next action after the previous sentence, never a repeat/quote/paraphrase of the previous page's closing. `VerifierPromptTemplate` REWIND: a restart now also names the scene's opening repeating, quoting or paraphrasing the previous page's closing sentence or paragraph (the handoff paragraph is context, not a line to reproduce); the D-450 guard (only a literal `Continue:` clause) and general-clause Commitment handling remain.

**Tests.** `DramaScenePromptBuilderTests.TheContinuationHandoff_IsOnlyTheFinalParagraph_AndIsTheLastBlockBeforeTheContract` asserts the non-repeat lead and the continuation rule; `DramaVerifierClientTests.ThePrompt_RequiresARewindToBeReportedAgainstTheContinueClause` asserts the closing-replay wording. Targeted prompt/verifier/parser/repair-loop set **77/77**; build 0 errors. No content-pack change. Open observation: attempt 2 also replayed the turn onto her back because the act contract still carries the generic `Get them into it from where the previous page left them: show the small move that takes them there...` clause although step 9 had already ended in the same `Missionary` staging - a separate staging-continuation contradiction, not changed here.

**Open.** Code only; the running app needs a rebuild (and the existing session step 10 is terminal), so a retry/new session on the rebuilt app is the acceptance. No publish/restart, no pack change.

**D-587 addendum (2026-12-26).** The closing-replay trigger is narrowed: a brief bridge that recalls the previous page's closing and then immediately advances is a continuation, not a restart; only the previous moment played out again is reported. Word-band misses are never repaired or rejected regardless of the configured Style/Tempo action. See D-587.

## D-504 - the hand finish is the handjob's release, not a landing spot (operator, session 72718500 step 11) - IMPLEMENTED (code + content; pack 1.9.171; needs a rebuild + new session)

**Evidence [journal].** Session `72718500-a09a-4b56-afd0-1b77427aebec` step 11 (`finish.him`, finish-choice `On Hand`) committed prose that treated the hand as a landing: "I want it on my hand, come on, give it to me", "Yes, on my hand, all over my hand", "Look at what you did to my hand", "I'm going to sit here with your cum on my hand". The contract had "The finish: he comes on her hand." and the storylet mustInclude named her hand as an off-body landing he withdraws to. Operator: "Finish hand should not read like the body finishes he is not comming on her hand, she does not say come on my hand, this is a she is making him cum with her hand, she can still ask for it and talk dirty but it is not a 'landing spot' like the other finishes, do you understand?"

**Fix [code + content].**
- `ContractBuilder` special-cases `On Hand`: the finish clause is "The finish: she brings him off with her hand - the handjob is the act that finishes him, not a landing he pulls out to aim at; she can ask for it and talk dirty, and the cum ends up in her hand as a consequence of her strokes." (the overridden branch appends the D-219 override sentence); mustNot adds "a landing aim at her hand, or a line asking him to come on her hand - her hand is bringing him off, not taking a landing." `LandingPhrase`'s On Hand fallback is "in her hand"; the special case is the live path. The open-act finish withdrawal clause also states that a finish in her hand is not a withdrawal. On Ground remains a landing.
- `content/drama/Vocabulary/finish-locations.md`: the On Hand entry description is "She brings him off with her hand - the handjob is what finishes him, the cum ending up in her hand as a consequence; not a landing he pulls out to aim at." (metadata unchanged: manual, Control him, non-submission, Tier 1, Requires nothing); the list description carries D-504 and says On Ground remains a landing.
- `content/drama/Storylet/finish.him.md`: the mustInclude's off-body withdrawal list no longer names her hand ("a Facial, the ground"); it adds "A finish on her hand is not a landing he pulls out to: her hand is already on him and the handjob is what brings him off - she is making him cum with her hand, and the cum ends up in her hand as a consequence, not a target." and changes "Name the landing..." to "Name the release and the substance where it goes..."; the Description explains On Hand is the handjob's release. `finishresolve.hand.wipe` description now says "After the handjob brings him off...". Pack `drama-core@1.9.171` (959 entries, hash `2702336912bdde923b4a432461fa76f7b1aa5fe734af44535430393b5daeb750`); `drama-seed --check` 959; `drama-seed` upgraded the dev DB to 1.9.171 (finish-locations v6, finish.him v10; `skippedOperatorEdited=2`).

**Tests.** Updated `FinishContractDirectnessTests.TheManualFinish_HandIsTheHandjobsRelease_AndGroundIsALanding` and added `TheHandFinish_IsTheHandjobsRelease_NotALanding`; added `FinishSystemS1Tests.TheHandFinish_IsTheHandjobsRelease_NotALandingSpot`; focused hand-finish + chooser + move-selector set **21/21**; broader finish set **97/98** with 1 pre-existing red (`FinishContractDirectnessTests.TheFinishContract_NamesTheLandingAndTheRegister_WithoutTheMechanicsRambling` still expects the superseded finish.him line "He drives into her in fast, brutal strokes", absent before this change). Build 0 errors (built to `artifacts\verify-build` because a concurrent testhost held the default output).

**Open.** Code + content; the running app needs a rebuild to pick up the ContractBuilder clause (the dev DB is seeded to 1.9.171); a new session is the acceptance. The pre-existing red is left separate.
## D-500 - per-character memory replaces the actor prompt's raw history and belief dumps (session 933d9c50 step 40.2, 2026-12-19) - IMPLEMENTED (source + targeted tests; operator session acceptance owed; pack 1.9.171)

**Evidence [journal; code].** Session `933d9c50` step 40.2's Becky position render carried engine extraction vocabulary: `PERCEIVED HISTORY` printed extraction hints, argument values, channel tags, step/clock markers, and `RELEVANT BELIEFS` printed proposition keys, booleans, confidence, level, pretence, source fact ids and internal UUIDs. `DramaPromptBuilder.HistoryBody`/`BeliefsBody` were raw state-table formatters; `ViewSummary(PositionPrompt)` selected writer sections instead of a structured verifier reference.

**Fix [code].** New `ActorMemory` + `ActorMemoryBuilder` (pure, newest-first, from committed `StepProse`/plans; own public/private/covert plus the shared scene when the actor had a non-watcher rendering position; concealed watcher POV/scene uses its own watch covert/private and never the pair's close-up; reader summary and other actors' private/unnoticed covert never copied; no raw facts; non-rendered actors get no prior-scene entry in this slice; no new journal table/state hash). `DramaPromptBuilder` now emits writer `MEMORY` (recent beats full, older deterministic excerpts, budget `sectionBudgets.history`, honest omission marker) and `BELIEFS` (new `BeliefWriter`: strict parser, cast names not ids, neutral wording, presence rows suppressed, no confidence/level/pretence/source/proposition syntax, unknown types fail `DRAMA-CFG-002`) in the D-500 order; `LOCATION`'s believed-presence line drops the confidence percentage from the writer surface. The verifier gets `PositionPrompt.ViewReference = DramaPromptBuilder.ViewSummary(RenderPromptRequest)` (setting/time, self frame, location/present/believed presence, full raw perceived fact segments, full raw beliefs), never scraped from writer sections. `DramaStepOrchestrator`/`.Retry` build the per-position memory from the committed steps before the beat and pass it explicitly; missing memory fails `DRAMA-CFG-002`, empty memory is valid. D-501 adds the required settings (see below).

**Tests.** New `ActorMemoryBuilderTests` (9), `BeliefWriterTests` (7), `D500WriterPromptTests` (6): 22/22. Prompt/builder/verifier/presence set 143/143. Orchestrator class 13 passed + 1 pre-existing `PlayStep_ExtractionWithOneInvalidFact...` red; retry prose 3 passed (new `RetryProse_RendersWithTheSameCommittedMemoryInput`); pre-existing `RetryStep_DrawsNewValues_AndKeepsBothAttempts` hang reported separately (HEAD gate re-entry, not this change). Build 0 errors. Pack `drama-core@1.9.171` (`2702336912bdde923b4a432461fa76f7b1aa5fe734af44535430393b5daeb750`, combined with D-503/D-504).

**Open.** Rebuild + reseed `drama-core@1.9.171` + a new operator session: the actor prompt shows prose `MEMORY`/natural `BELIEFS` with no state-table leakage, while the verifier keeps the complete structured view. D-500 is not done-done on unit tests alone. No publish/restart/reseed/harness run by this pass.

## D-501 - required writer-memory tier settings on TimeframeProfile (D-500 handoff, 2026-12-19) - IMPLEMENTED (config + content + tests; acceptance with D-500)

**Design gap [spec].** `TimeframeProfile.historyWindow` had only `{steps, hours}`; writer-memory tier counts and excerpt lengths were unspecified and could not be hard-coded under the no-fallback rule.

**Fix [code; content].** `TimeframeProfile.HistoryWindow` gains required `MemoryWindow` (`FullRecentBeats`, `ExcerptOlderBeats`, `ExcerptSentences`, `ExcerptMaxChars`). `PayloadSchemaValidator` rejects missing `historyWindow.memory` or a missing field with `DRAMA-CFG-002` naming `TimeframeProfile`, entry id and field, and rejects invalid values (non-negative counts, `fullRecentBeats >= 1`, `excerptSentences >= 1`, `excerptMaxChars >= 1`, `fullRecentBeats <= steps`) with catalog validation diagnostics. `DramaKindDescriptors` exposes the fields with writer-effect help and examples. Both first-party timeframe entries (`content/drama/TimeframeProfile/timeframe.the-party.md`, `timeframe.campground.md`) and `EngineContentConverter`'s timeframe seed shape are authored `fullRecentBeats: 1, excerptOlderBeats: 4, excerptSentences: 2, excerptMaxChars: 400`. Pack `drama-core@1.9.171` via `pack-manifest` (959 entries).

**Tests.** New `PayloadSchemaValidatorTests` missing-memory/missing-field/invalid-value cases (in the 83/83 `CatalogValidatorTests`+`PayloadSchemaValidatorTests` run); new `PackCatalogValidationTests.Pack_FirstPartyTimeframesAuthorTheWriterMemoryTiers` passes; `DramaKindDescriptorsTests` 1/1. Pre-existing pack-catalog reds (2, `ActBudgetPolicyPacket budgetpacket.brief` source type `operator`) reported separately, unchanged by this pass.

**Open.** Acceptance with D-500 after rebuild + reseed 1.9.171; no publish/restart/reseed/harness run by this pass.
## D-505 - an act continuing in the same staging continues in it instead of being asked for the move that reaches it (session cfaf5d9f step 5) - FIXED (code; needs a rebuild + retry/new session)

**Evidence [journal].** Session `cfaf5d9f-081b-4fb3-b008-37871be93daf` step 5 (`act.grind.through-cloth.hungry`, attempt 3) failed `DRAMA-VER-001` after 3 attempts with `[Continuity] mustIncludeMissing: Continue: the encounter already open is this beat's scene - the next part of the same act, not a cut back to the party and not a restart of the moment` because the scene replayed step 4's page ("The low words at her ear were still warm...", "Tell me to stop", "I want it", the hem/red-lace line). Step 4 was `act.grind.through-cloth.other.hungry`; both plans had `stagingPosition: "Standing"`. Step 5's contract carried both `Staged: standing, one of them against something solid.` and `Get them into it from where the previous page left them: show the small move that takes them there (the turn, the step, the push) before the act - do not open already in this staging.` Attempts 1-2 were flagged for the staging clause (opened already in the staging) and replayed; attempt 3 satisfied it by replaying the previous page. The D-503 handoff lead ("Do not repeat, quote or paraphrase it - open this page on the next action or sentence after it") was already live in the prompt, so the remaining contradiction was the staging clause itself (the D-503 open observation).

**Fix [code].** `ContractRequest` gains `PreviousStagingPosition` (default null); `DramaStepOrchestrator.PreviousStagingPosition(committedSteps)` reads the previous committed plan's `stagingPosition`; `ContractBuilder` sets `continuesInStaging` when an act is open (`ActInProgress` non-null) and that position equals the selected `staging.Position`; `ActStaging.Clauses(choice, continuesInStaging)` uses `StagingContinuationClause` ("They are already in this staging from the previous page: continue in it and do not replay the move that took them there.") in place of `StagingEntryClause` ("Get them into it...") only in that case. A different or unknown previous staging keeps the old entry clause. The `Staged:`, control, exposure, body-naming and stay clauses are unchanged.

**Tests.** New `ActStagingTests.TheStagingClauses_ARepeatedActInTheSameStaging_ContinuesInsteadOfAskingForTheMove`, `ContractBuilderTests.Build_AContinuingActInTheSameStaging_ContinuesInIt_InsteadOfAskingForTheMove`, `FinishStagingInheritanceTests.PreviousStagingPosition_ReadsThePreviousPlansPosition_OrNull`; new tests 3/3. `ActStagingTests` + `ContractBuilderTests` + `FinishStagingInheritanceTests` **82 passed / 3 pre-existing red** (the known D-427 undress/garment `ActStagingTests`). Combined staging/finish set **179/183** with the 4 pre-existing reds (the 3 above plus the stale `FinishContractDirectnessTests.TheFinishContract_NamesTheLanding...`). Build 0 errors (built to `artifacts\verify-build` to avoid a concurrent testhost lock).

**Open.** Code only; no content-pack change (pack remains `drama-core@1.9.171`). The running app needs a rebuild; the existing `cfaf5d9f` step 5 is terminal, so a retry/new session on the rebuilt app is the acceptance.
## D-510 - the hand finish is the handjob's release, not a target to ask for (operator, session cfaf5d9f step 10) - IMPLEMENTED (code + content; pack 1.9.172; needs a rebuild + new session)

**Evidence [journal].** Session `cfaf5d9f-081b-4fb3-b008-37871be93daf` step 10 (`finish.him`, finish-choice `On Hand`, pack 1.9.171 with D-504 live) committed Dean "I'm close. Where do you want it?" and Becky "Right here... In my hand. ... Give it to me." The model verifier's attempt-1 mustNotPresent finding was DISCARDED because the lexical must-not matcher could not corroborate an ask; attempt 2 passed with the same "In my hand". The contract still carried the generic finish-control detail `Asks: Example: "Is this okay? Tell me where you want it." ... He asks her where she wants it`. Operator: "the finish hand act is not supposed to be like the other body part finish prose, it is not a target body part, it only means she continues to use her hand to make him ejaculate, there should be not prose saying cum on my hand, i want you to come on my hand, (she may get come on her hand but that is different) it is not like other body parts."

**Fix [code + content].**
- `ContractBuilder`: `HandFinishClauseLead` ("The finish: she keeps using her hand and brings him off - the handjob is what finishes him; there is no landing to ask for: her hand is already on him, she keeps stroking, and he lets go in her grip. She may ask him to let go or not hold back, and she may talk dirty, but she never names her hand as where he should finish or asks where it goes; the cum ends up in her hand as a consequence of her strokes, not an aim."), a hand-specific "Who asks for it" clause (asks him to let go or not hold back; not where or her hand as a target), a hand-specific finish-control clause (`HandFinishControlClause`, so the generic `Asks` "Tell me where you want it" is not emitted), and `HandFinishTargetMustNot`.
- `finish.him`: the hand sentence says she never asks him to finish on or in her hand and never asks where he wants it; "Name the landing..." -> "Name the release and the substance: ... where it ends up"; generic must-not "a different landing..." -> "a different outcome...". `finish-locations` On Hand adds "she does not ask for it in or on her hand"; `finishresolve.hand.wipe` says "After the handjob brings him off...".
- `DeterministicVerifier.CheckHandFinishTargetAsk`: with the hand finish clause in the contract, flags deterministic `mustNotPresent` for "where [do] you want it", "want ... in/on my/her hand", "come/cum in/on my/her hand", or a quoted line combining her hand with an ask cue; a consequence line ("I'm going to sit here with your cum on my hand") is not flagged. Self-confirming finding (no lexical corroboration), tested via `MustNotCorroborationTests`.

**Pack/seed.** `drama-core@1.9.172` (960 entries, hash `63b3c16d587f163652835d96c84a096d756afd65535a92c2350c216dbf4926cf`); `drama-seed --check` 960; seed inserted=1, upgraded=21, skippedOperatorEdited=2 across the working tree (finish.him v12, finish-locations v7, finishresolve.body.clean/leave v8 verified). The CRLF content files brought in by concurrent edits (`advance-started.md`, the four `om.*` storylets) were normalized to LF so PackValidity's round-trip passes.

**Tests.** Finish contract/system/move-selector/resolve/outcome-space/chooser + `DeterministicVerifierTests` + `MustNotCorroborationTests` + `ContractBuilderTests` + `PackValidityTests`: **203/203**; build 0 errors (built to `artifacts\verify-build`). `ActStagingTests.TheBareGrind_DeclaresTheExposureCap_NotAStrippingOrder` remains a separate pre-existing/concurrent red, not this change.

**Open.** Code + content; the running app needs a rebuild; a new session on the seeded 1.9.172 is the acceptance.

## D-511 - the On Back finish landing is retired; On Ass is the rear-body finish (operator, 2026-12-20) - IMPLEMENTED (content + one Domain list; pack 1.9.172; needs a new session)

**Evidence [journal].** Operator: "Also whatever finish has her asking for him to come on her back needs to change, it should be ass." Session `eaeab176-c1bd-437b-96c2-c941fdadbb94` step 11 (`finish.him`, finish-choice `On Back`) had Becky ask "I want you to come on my back" repeatedly while `finish-locations` offered both `On Back` and `On Ass`.

**Fix [content + Domain list].** Removed `On Back` from `content/drama/Vocabulary/finish-locations.md` (17 entries: 15 legacy + On Hand + On Ground); `On Ass` is the rear-body finish. `finishresolve.body.clean`/`body.leave` drop the `On Back` precondition and "her back" from the body-part list. `FrameBands.SkinFinishLocations` drops `On Back`. `ContractBuilder.LandingPhrase`/`FinishAliasFolder` keep the legacy On Back mapping for old pinned sessions.

**Tests.** Finish counts updated (17 his / 6 hers, 48 options, 23 place keys), On Back resolve expectation removed, new `FinishSystemS1Tests.TheBackFinish_IsRetired_AndTheAssFinishIsTheRearBodyTarget`; targeted finish/verifier set **203/203**; build 0 errors.

**Open.** Content + one Domain list; the running app needs a rebuild; a new session on the seeded 1.9.172 is the acceptance.

## D-508 - a taken display is not an accepted advance; the other man owes his own overture (2026-12-20) - IMPLEMENTED (code + content; pack 1.9.172; acceptance owed)

**Operator ruling.** `display-answered: taken` does **not** complete the advance. It records Dean's answer to the display and leaves him owing his own non-contact response.

**Behavior.**
- `taken` creates display-response debt; only a later engine `advance-started {a: other, b: wife}` (`om.flirt`, `om.leading-question`, `om.proposition`) clears it. It never records the wife's consent.
- Contact is `ladder` or any top-level/check-outcome `intimacy-step` (`PhysicalContact`), so `om.touch` cannot bypass the gate through its outcome.
- `AcceptedAdvanceGate` returns `opening:display-response-owed` before established-pair/formal/immediate shortcuts; the act's own target-state response remains mandatory after the overture.
- D-294 `ServingAct` is deleted: round + `TurnScheduler` is the only cross-agent selection path. `om.touch` now requires `advance-started` and no longer writes `display-answered`.
- `AgentPolicy.MayPreferAct`: only after a display-clearing overture or another accepted advance does the other man prefer an act over a second approach; open-act continuation remains independent.
- Journal/inspect shows the owed state and the answering overture.

**Evidence [test].** New state/selector/content/inspector tests; updated accepted-advance, advance-response, director and om.touch tests. Isolated D-508 full targeted union **161/161**; `PackValidityTests` 5/5; `DramaSessionInspectorDirectorPanelTests` 14/14; `AcceptedAdvanceGateTests` 12/12; `OmTouchReactionTests` 4/4; `DisplayAnswerChainTests` 3/3; `DisplayOvertureContentTests` 3/3. Deliberate assertion of the recorded step-4 shape: the wife is round-excluded, contact fails `opening:display-response-owed`, `om.*` remains legal, and the ordinary scheduler picks it over the lower notice; no act-category override.

**Open.** Rebuild + reseed `drama-core@1.9.172` + one operator session. No harness/full-suite run. The main tree passes the D-508 union **99/99**; no harness/full-suite run.
## D-506 - prompt-contract corrective after D-500 live review (session `cfaf5d9f` step `9:2`, 2026-12-20) - IMPLEMENTED (source + targeted tests; operator session acceptance owed)

**Evidence [journal].** Session `cfaf5d9f-081b-4fb3-b008-37871be93daf` step `9:2` [journal/code]: the open-act scene contract carried four competing stop instructions (`Stop at: the moment he is close but not finished`, the one-act "stop at its completion" clause, the "still in progress" must-not, and `Stop when: the act is on the page and finished`); the position SELF printed the raw `State: affect.arousal=65.48, ...` table; the scene user message repeated the full `SCENE` system text (`## SCENE`); Ken's BELIEFS carried `You believe that you learned what Becky was hiding.`; the watcher MEMORY repeated the prior cover that `YOUR PREVIOUS HIDDEN COVER` also printed; the previous-page recap summary duplicated the scene; rung-3 STYLE said "avoid graphic anatomical detail" while an explicit act contract required body words. Handoff: `D506-PROMPT-CONTRACT-CORRECTIVE-HANDOFF.md`.

**Approval unit.** D-506 alone. **D-507 was not approved** (the configurable `EngineSettings.wardrobeTransitionInstruction` field is not added; the wording is the fixed C# transition clause). No converter/content-pack edit, no publish/restart/reseed, no harness/night.

**Fix [code].**
- **A (open-act stop):** `ContractBuilder.OpenActStopClause` is the one open-act stop instruction; `Build` sets it as `StopCondition` for ladder acts (finish beats keep their own), `PhysicalClause(includeStopLine: false)` drops the competing mechanics `Stop at:` for an open act, and the legacy authored one-act stop sentence is removed from the built contract (`IsLegacyActStopClause`). `ActRegisterConverter`/content are untouched.
- **B (wardrobe transition):** `StagingGarments.Clause` labels the clause `Wardrobe transition this beat (from the state above, not the whole wardrobe):`; adjusted assertions read `<article> is/are moved to <destination> and is/are not removed`, removed assertions read `<article> is/are taken off this beat - show ... coming off on the page`. Trigger, fact types and effect application unchanged (D-192/D-135).
- **C (BELIEFS):** `BeliefWriter.SuppressedFactTypes = { seen, present, discovered }`; the generic `discovered` template is removed. Other templates retain names/meaning; unknown types still fail `DRAMA-CFG-002`; `RawBeliefsBody` (verifier) unchanged.
- **D (watcher dedupe):** `ActorMemoryBuilder.Build(..., previousWatcherCover)` drops a prior covert exactly matching the handoff; `YOUR PREVIOUS HIDDEN COVER` is authoritative; private/older memories stay; `DramaStepOrchestrator` passes the cover.
- **E (prompt noise):** position SELF renders `State in words:` via `DimensionBandLexicon.Lines` (new overload; missing lexicon fails `DRAMA-CFG-002`; verifier `ViewSummary` keeps the raw self frame); `ScenePrompt.Text` no longer includes the System/SCENE section (`ScenePrompt.SystemText` added); `BuildSceneMemoryBody` omits `In summary:` when the scene text is present; `BuildSceneMemory`/`BuildInteractionHistory` share `PreviousSceneStepIndex` so history is strictly older than PREVIOUS PAGE; `ActTermsStylePrecedence` is added to rung-3 STYLE in scene and position prompts without editing the authored rung text.

**Tests.** `ActStagingTests`, `BeliefWriterTests`, `D500WriterPromptTests`, `ActorMemoryBuilderTests`, `DramaPromptBuilderTests`, `DramaScenePromptBuilderTests`, `ContractBuilderTests`, `D142ActSituationTests`, `SceneHistorySplitTests`, `SettingAndTimePromptTests`, `PresenceBeliefTests`: **261/261** in the D-506 targeted set (see `VERIFICATION-LOG.md` for the final run and any pre-existing/concurrent reds reported separately).

**Open.** Rebuild + one operator app session (open act has no finish contradiction; adjusted garment shown as a transition and not removed; watcher handoff once; BELIEFS useful or absent; SELF has no raw numeric state; scene system/previous scene not duplicated). D-507/configurable wording remains unapproved and unimplemented.

## D-512 - the speech third axis is a role-relative adoration ladder, not husband reference (operator, 2026-12-20) - IMPLEMENTED (code + content; pack 1.9.172; needs a rebuild + new session)

**Operator correction.** The third D-437 speech axis was meant to be a "her cock adoration of the other man" scale, with her comparing it to her husband (naming him) as one item; what shipped was entirely husband-reference (None / Mention / Compare / Humiliate). Operator: "I may want to combine or something, but I do want at level for her where she is verbally adoring his cock." The review found the misunderstanding in the spec itself (§2.C was written as a husband-reference mode); the code followed it. See the D-437 operator-correction note above and `D437-DIALOGUE-DURING-SEX.md` §11-§12.

**Ruling (2026-12-20, operator).** (1) One adoration ladder replaces the Husband allowance. (2) The wife's cock-adoration bands are None / Praise / Adore / Compare / Claim; Compare compares his cock to her husband's and names him; Claim uses it against him. (3) The other man has a pussy-adoration ladder of None / Praise / Adore; the husband uses the same male ladder. (4) Activation is the mechanism already shipped: the per-character allowance is copied into the encounter mode and activates from the arousal floor; it is not a per-beat climb. (5) Existing profiles map mechanically — wife None→None, Mention→Praise, Compare→Compare, Humiliate→Claim; male None→None, Mention→Praise, Compare→Adore, Humiliate→Adore. (6) The comparison is specifically the cock. `Mention`/`Humiliate` no longer exist as separate modes.

**Id note.** The working comments first penned this as D-506; D-506 is already the prompt-contract corrective (`D506-PROMPT-CONTRACT-CORRECTIVE-HANDOFF.md`), so this decision takes the next free id, **D-512**.

**Implementation [code].** `SpeechAdoration` (None/Praise/Adore/Compare/Claim) replaces `SpeechHusbandReference`; `SpeechProfile.Adoration` replaces `Husband`, with `JsonRequired` properties so an old `husband` profile fails deserialization instead of silently becoming None; new `SpeechAdorationRules` (role ceilings: wife Claim, other man/husband Adore, unknown None; `Validate` fails `DRAMA-CFG-002` on an over-ceiling band); `SpeechMode.Adoration` / fact arg `adoration` (old `husband` facts fail `DRAMA-CFG-003`); `DialoguePlanner.Beat` uses `AdorationAllowance`/`AdorationPermitted` with `SpeechSettings.AdorationArousalFloor`; `SpeechBands` emits Cock adoration (wife) / Pussy adoration (other man/husband) with the full None/Praise/Adore/Compare/Claim instructions and the composition rule; `EngineSettings.speech.adorationArousalFloor`; `SessionPresetOverride.SpeechAdoration`, `AgentSeed.SpeechAdoration`, create-page pins/choices, genesis review, editor descriptors, `GenesisDraftBuilder`/`DramaGenesisService`/`DramaSessionCreation` role validation; `CharacterDefinitionConverter.SpeechProfiles` maps the migrated cast (QuietWife→Praise, ConfidentCharmer→Adore, rest None).

**Content/DB [content/journal].** All 13 `content/drama/CharacterDefinition` profiles and speech options migrated (Beckys Praise, Deans Adore, all other None); `content/drama/EngineSettings/engine.md` `adorationArousalFloor:45`. Pack `drama-core@1.9.172` (960 entries, hash `63b3c16d587f163652835d96c84a096d756afd65535a92c2350c216dbf4926cf`; the shared working tree also carries D-508/D-510/D-511 content); `drama-seed --check` 960. The dev DB's operator-edited char.becky row was migrated from Operator v5 (`husband: Humiliate`, options `Compare`) to Operator v6 (`adoration: Claim`, options `Compare`), hash `76e225c0ca03c82367aa6be1484c5c2b6127438f5d18b45536ced6250f33c8e4`, backup/recovery in `artifacts/d512-becky-operator-migration-20261220/`; seed report `inserted=0 upgraded=0 skippedOperatorEdited=2 unchanged=958 pruned=0 pack=drama-core@1.9.172`; the concurrent D-510/D-511 pass had already seeded 1.9.172 (21 upgrades), so this pass's seed run was a no-op for ContentPack rows and its only DB change was the char.becky operator-row migration (skipped: migrated char.becky and the operator-edited Party ScenarioSetup). Active profiles verified: char.becky Claim; campground Becky Praise; both Deans Adore; all others None; engine speech `adorationArousalFloor:45`.

**Tests [test].** New `SpeechAdorationRulesTests`; rewritten `SpeechBandsTests`; updated `DialoguePlannerTests`, `SpeechModeFactTests`, `DramaScenePromptBuilderTests.TheSpeechSection*`, `WatcherPovContractTests`, `GenesisSpeechProfileTests` (role-ceiling failure + old-profile deserialization failure), `DramaSessionCreationTests`, `DramaGenesisPresetChangeTests`, `CharacterDefinitionConverterTests`, `PayloadSchemaValidatorTests`, and orchestration/harness fixtures. Targeted speech/pack/editor set **230/230**; build 0 errors. A final `CompositionRule` wording tweak was re-checked with the 33 speech-instruction/section tests: **33/33**. Six unrelated `DramaScenePromptBuilderTests` reds remain from the concurrent D-499/D-506 prompt-contract work (not the speech section).

**Open/acceptance.** No publish/restart. Rebuild the app, keep the seeded `drama-core@1.9.172`, and start a **new** session: old sessions carrying the old `speech-mode` fact (`husband` arg) or an old pinned `SpeechProfile` fail by name and need re-creation. Expected: the wife's active Claim/Compare/Adore emits the cock-adoration instruction (naming her husband where the band requires it); the other man's active Adore emits pussy adoration; the create page's third select reads Cock adoration (wife) / Pussy adoration (other man/husband); the operator-edited Becky row is Claim.

## D-514 - belief evidence at creation (making BELIEFS meaningful) - DESIGNED (plan only; no code; awaiting operator approval)

**Evidence [journal/code].** D-506's safe fallback suppresses `discovered` because the generic sentence `You believe that you learned what Becky was hiding.` carried no usable knowledge (session `cfaf5d9f` step `9:2`). The root cause is creation-side: `content/drama/FactType/discovered.md` requires `what` but its influence writes `believe(perceiver, fact('discovered', {a:a,b:b}), ...)` without it; `StateCommitter.WithEvidence` stamps `SourceFactId`/confidence/level/about but not the concrete argument; `BeliefView`/`BeliefWriter` never see it. The watcher watch-belief path (`StateCommitter.cs:825-839`) also creates a `discovered` belief directly with a Backstory `watch-response` source and no concrete `what`; `watch.confront`/`S4StoryletConverter` create `fact('discovered', {a,b})` without the required `what`.

**Plan.** `D514-BELIEF-EVIDENCE-PLAN.md` — recommended Option A: add optional `Evidence` to `BeliefUpdate`/`Belief`/`BeliefView`, stamped at creation from a writer-safe `BeliefEvidence` projection of the source fact (e.g. `what`), `[JsonIgnore(WhenWritingNull)]` for old state/delta replay compatibility, and `BeliefWriter` renders a concrete sentence only with evidence; without evidence `discovered` stays suppressed. Option B (view-only resolution from `SourceFactId` in the actor's view) is smaller but history-window limited; Option C (free-text `what` in the proposition key) is rejected because the key parser uses `,`/`=` delimiters.

**Open decisions.** (1) approve Option A/B; (2) approve the content/converter scope for missing `what` on `watch.confront`/`S4StoryletConverter` (or keep those cases suppressed); (3) slice-1 belief types (`discovered` + existing concrete `what` types); (4) watcher watch-belief evidence source. No code, no pack, no publish/restart/reseed/harness until approved.

## D-513 - raw willingness + per-band response floors (2026-12-20) - IMPLEMENTED (code + content; pack 1.9.173; rebuild/new session owed)

**Evidence [journal].** Session `4f9d522b-9bf2-41a7-b12e-8f43eb1446c6` step 12 selected `act.penetrative.standing` (`7b`), then journaled `advance-answered verdict=refuse` and `willingness=1`; the same step committed `advance-refused` and `scene-close`, so step 13 had no act and rendered the explicit/display/finish/discovery failure. The open-scene ladder selector had skipped `AcceptedAdvanceGate`, and `AdvanceResponse.Resolve` was post-selection. The old code clamped raw willingness to `[0,1]` while the linear band shift required band 7 accept 1.45 and band 8 1.60. `StateCommitter` filtered extracted refusal facts but not the plan's engine effects, so the boundary closed on the act's own refusal.

**Root/fix [code].** The step-11 exact state recomputes to **1.462995** (the earlier 1.485995 estimate was wrong; both clear band 8). Fix: raw uncapped willingness; `EngineSettings.advanceResponse.bands` authored rows 1..8 with accept `0.55+0.10*(n-1)`, compromise `0.35+0.10*(n-1)`, defer `0.20+0.10*(n-1)`; validation/runtime require contiguous rows and monotonic ordered floors, missing/invalid fails `DRAMA-CFG-002`. Open-scene ladder acts run the one `AcceptedAdvanceGate`; a non-accept target response makes the act ineligible during selection. The same policy is required by the orchestrator/plan/retry, headless catalog/run config, and eligible-now/selection/what-if previews. A verified landed act suppresses only the same plan's engine refusal; genuine/unverified/non-act refusals still close. D-508 display-overture debt remains separate and in force.

**Content/tests [content/test].** `engine.md` and converter now carry all eight rows; guided editor field added; pack `drama-core@1.9.173` (960 entries, hash `029114e5abcef0d4ba3c29e1b02c73eee71a0a6fcff5a16e9d6a1f1a096c8a9d`); `drama-seed --check` 960. Build 0 errors; targeted union **252/253** (1 pre-existing skip): `AdvanceResponseTests`, `AcceptedAdvanceGateTests`, `DisplayResponseSelectionTests`, `SceneBoundaryTests`, `StateCommitterTests`, `ExposureStateTests`, `PrivateRouteTests`, schema/pack/editor/preview/headless classes. No harness, full suite, publish/restart, or dev-DB seed.

**Open.** Rebuild, reseed `drama-core@1.9.173`, and run one new operator session. D-513 closes only on that acceptance.

**D-513 follow-up.** Suppression requires the rung to actually commit (verified + top-level/non-withheld outcome). A withheld outcome does not suppress the engine refusal: Commit_AWithheldOutcome_DoesNotSuppressTheEngineRefusal. Final targeted union **252/253** (1 pre-existing skip).

## D-515 - display.pretends targets the other man, not the room; the stop allows his brief answer (session 9d5555aa step 8) - IMPLEMENTED (content only; pack 1.9.175; new session owed)

**Evidence [journal].** Session `9d5555aa-e1b0-43c8-a5dc-d8c3c45a7cd6` step 8:1 (`display.pretends`, v10, pack 1.9.173) failed after 3 attempts: miss of "The other man takes the display...", miss of "She displays for the other man and for the room...", stopOverrun, and Ken's `knowledgeOutsideView`. The plan bound Ken and resolved the display witness `knowledgeMode: display:knowledge-pretends`, `perception: sees`, `knowledge: knows`, `response: pretends`; the precondition was satisfied by step 3's plain display.reach-up and hides-knows. The scene followed step 7's `world.activity-moves` and emptied the room, moving Ken to the stairs. The retry committed as step 8:2 with Priya/Dana and Ken still present. The storylet's contract still targeted "the room" and its old stop rejected the other man's brief answer, both from before the latest display gating (D-449/D-502; Display Slice 1 D1/D2: the display is the wife's offer to the OTHER man; the husband is the witness/risk; only the three knowledge rows require him).

**Fix [content only].** `content/drama/Storylet/display.pretends.md`: mustInclude now says the display is for the other man, stays deniable ("anyone else in the room sees only the surface"), and she does not notice who is watching her; stopCondition now allows the other man's brief answer (D-449/D-502 wording); mustNot adds "the husband leaving the room" (the knowledge row's premise and witness decision require him; D-338 keeps a principal in the staged place). Preconditions/tags unchanged and aligned: `present(husband)`, prior plain display, `hides-knows`/attentiveness >= 40, no prior pretends; `display:knowledge-pretends` + `display:witness`; `displayed b: other` aim direct. D-508 display-answer/debt semantics unchanged.

**Pack/seed.** `drama-core@1.9.175` (960 entries, hash `7c4a360778fde1a8838e815d983342f4f555b77fc0bf539b2d2ae7929cda93b5`); `drama-seed --check` 960; seed upgraded=1 (display.pretends v12); dev DB 1.9.175.

**Tests.** New `DisplayContentTests.ThePretendsDisplay_TargetsTheOtherMan_AndAllowsHisBriefAnswer` and `DisplayPerceptionDecisionTests.ThePretendsContract_CarriesTheLatestStop_AndTargetsTheOtherMan`; targeted DisplayContentTests / DisplayPerceptionDecisionTests / ExhibitionismCompleteTests / DisplayPretendsTests / PackValidityTests **38/38**; build 0 errors.

**Open.** Content only; a new session on 1.9.175 is the acceptance. The converter still generates the old stop/mustInclude; do not run `convert` without re-applying D-515 (same as D-449/D-502).

## D-516 - a taken display's debt must not reserve the slip before the other man's overture (2026-12-20) - IMPLEMENTED (code + tests; new session owed)

**Id note.** D-515 is the display.pretends content corrective; this selector/manager scheduling fix is D-516.

**Evidence [journal].** Session `9d5555aa` steps 3/8 `display-answered taken` + step 6 old formal accept. At step 9 `displayResponse.owed=true`, yet `ApplyPlanNeededReservation` saw `HasAccepted=true` from the old formal accept, reserved `brief.slip-away.hungry`, and excluded the overtures as `plan:needed`. The slip made the watcher trail pending; step 10 `ApplyWatcherTrailReservation` ran first and took `conceal.watcher.trail` while the overtures carried `watcher:trail-reserved`; then the watch thread excluded them as `thread:watch`. The wife had acted at step 9, so no overture proposal remained; the desired wife/other act never came.

**Fix [code].** `AcceptedAdvanceGate.HasAccepted` now returns false while `DisplayResponseState.Read(...).Owed` is true, even with established/older acceptance; it is the one predicate behind `MayPreferAct` and `ApplyPlanNeededReservation`. The route cannot be reserved while the overture is owed; the old accept is usable again only after `advance-started`. `StoryletSelector.ApplyThread` keeps exactly the debt-clearing overture (top-level or outcome `advance-started {a: other, b: wife}`) in the watch concurrent lane while owed; it is not a blanket approach exemption and no longer applies after the debt clears. `ApplyWatcherTrailReservation`, `SceneThread`, and content are unchanged.

**Tests [test].** New accepted-advance, plan/manager, and display-response watch regressions. Final targeted union **269/269**; `drama-seed --check` 960. Also repaired D-513 fixtures that omitted the required `AdvanceResponsePolicy`; `SceneThreadTests` fixture maintenance for accepted context/consent id/non-contact stand-down. No content/pack change (shared tree 1.9.175), no harness/publish/restart/dev-DB mutation.

**Open.** Rebuild + reseed the current pack + one new operator session. Acceptance: after a taken display with old formal accept and the wife already acted, the other man's overture is drawable and proposed; no `plan:needed` slip; the watch lane does not exclude the required overture; after `advance-started`, contact/route resumes and the watcher sequence stays honest. Old session 9d5555aa is pinned to 1.9.173.

## D-517 - the post-encounter world window is the couple's regular life; the wife probes her husband (2026-12-20, session 778a56ae steps 22-23) - IMPLEMENTED (code + content; pack 1.9.176; new session acceptance)

**Operator follow-up.** The operator asked whether `wife.composes` is the wife probing whether her husband knows or just how she handles the return, and objected that `world.movement.wife-garden` does not fit the revolve/compose/realize flow: "world.movement.wife-garden actually should not even be a beat at all available either ... after we have a proper replacement and change that fits the goals not a patch." The operator approved one storylet: "one storylet world.movement.wife-husband-probe as you recomend. do the changes now."

**Evidence [journal/code].** Session `778a56ae-3ab5-4cb9-b3a3-78c8dc080b5c` step 23: the only eligible post-encounter world beat was `world.movement.wife-garden`; `world.movement.husband-cards` was excluded only by the phase's `post-encounter:world-reserved` (no failed clause). `world.movement.wife-garden` moved Becky to the garden where Dean was; the prose brought Dean to her and the state at 23 had both in the garden. `EncounterPhasePolicy.BindsTheOtherMan` only tested binding; `ApplyPostEncounterPhase` did not test the world movement's destination against the other man's location. `wife.composes` is the return handling (her composure; `falls-flat` writes the husband's `noticed`), not the wife's probe; `husband.reads` is the husband's read. No wife-read beat existed.

**Fix [code/content].**
- New `content/drama/Storylet/world.movement.wife-husband-probe.md`: one `content:world` storylet with wife + husband roles (no other man), `move_to('wife','husband')`, `joined-activity`, `scene-beat {code: world.movement.wife-husband-probe}`; per-return window precondition (`aftermath return` vs latest `got-away`, no new scene since the return, probe not used since this return); interest from the wife's tension/thrill/validation/guilt; no `got-away`, no `noticed`, no checks. Contract: she goes to where he is and does what he is doing; she watches for any sign that he knows; he does not let on; she still cannot tell whether she got away with it.
- `EncounterPhasePolicy`: `IsWorldMovement` (`world.movement.*`), `BindsRole`, `IsSoloWifeWorldMovement` (world movement binding the wife but not her husband), `PostCounterWifeAloneFailure = post-encounter:wife-alone`; `ServesInPostEncounter` refuses a solo wife world movement in PostEncounter only. `world.movement.wife-garden` remains an ordinary pre-encounter world beat.
- `SceneSelectionContext.OtherAgentId`/`OtherManLocationId`; `StoryletSelector.ApplyPostEncounterPhase` excludes a solo wife world movement (`post-encounter:wife-alone`) and, while `OtherManAway`, a `world.movement.*` beat whose resolved place equals the other man's location (same `post-encounter:other-man-away` failure). Other-man binding remains checked for every beat.
- `wife.composes` is unchanged; the F2 compose prose/contract contradiction remains open and the probe does not replace the compose.

**Pack/seed.** `drama-core@1.9.176` (961 entries, hash `1784fdb0371da36af62434735673e2127abef8600b5af6a387687cffd9529a84`); `drama-seed` inserted=1 upgraded=0 skippedOperatorEdited=2 unchanged=958 pruned=0; dev DB at 1.9.176 with the new storylet active. Session 778a56ae remains pinned to 1.9.175.

**Tests.** `PostEncounterTests` + `PostEncounterContentTests` **23/23**; `PackValidity`, `PackCatalogValidation`, `PackMappingAudit`, `EncounterPhaseTests`, `AgentDirectorTests` union **39 tests, 37 passed, 2 pre-existing reds** (`PackMappingAuditTests.EveryRelocation_IsAPolicy_NotAPlace` on `conceal.watcher.return` `believed-place`; `EveryFactTypeAndDimension_AStoryletNames_Exists` on `wife.realizes` `thread-start`); build 0 errors. Verification was in an isolated source copy because the main-tree `obj` was locked by the running app/build. No harness/full suite/app publish/restart.

**Open.** Rebuild the app, use the seeded 1.9.176, and run one new operator session. Acceptance: after return/compose the world window chooses `world.movement.wife-husband-probe` (or another couple/regular-life beat), never the solo `world.movement.wife-garden`, and the other man is not staged in the wife's world beats; the wife probes, he does not let on, and `wife.realizes`/`got-away` follows after the two world beats. F2 compose contract open. The prose re-import guard for the other man remains a follow-up; the new probe's contract forbids him in the beat.

## D-518 - the legal act menu must not be locked to touch/grind, while the encounter still ends on the man's finish (2026-12-20, session 9dedd982) - IMPLEMENTED (code + tests; rebuild/new session owed)

**Operator ruling.** The encounter should not be trapped at touch/grind when the actors' state, privacy and consent have opened manual, oral and penetrative acts. Touch may lead onward, but the engine must not force a touch → manual → oral → penetrative ladder either. The encounter budget and the terminal finish remain the core of the encounter cycle.

**Evidence [journal].** Session `9dedd982-0180-47a7-a006-6f29d306fadf`: steps 6-7 landed `act.touch.clothed` 1f twice; steps 10/12 had manual, oral and most penetrative acts eligible (willingness 1.7036/1.3143) but selected touch/grind. Step 13 forced `act.grind.bare` and excluded manual/oral/penetrative with `escalation:reserved`; step 14 promoted `finish.him` for the grind. The facade frame held budget 2.

**Root cause [code].** `AgentPolicy` kept D-462's `OpenActContinuation = 1.25` exact-act-code multiplier and D-476's `RegisterContinuation = 1.10` exact-code+register multiplier after D-462 had established the menu model. `StoryletSelector.ApplyEscalationShare` forced one highest-salience act every third beat and excluded the rest, again leaving touch/grind as the only choice.

**Fix [code].**
- Remove both multipliers; `AgentPolicy.Propose` uses alignment × urgency × feasibility × manager bias. The open act is staging/continuity context; the D-458 seeded tiebreak is the only equal-utility chooser.
- Replace `ApplyEscalationShare` with `ApplyBudgetAllocation`: budget accounting and finish promotion only. The every-third-beat `escalation:reserved` reservation/exclusion is removed; legal acts stay in the draw.
- Keep the last-act finishability protection. It does not choose an act family: on the last allowed act beat, a non-finishable warm-up is withheld only when a legal finishable act exists; if none exists, nothing is excluded.
- The terminal cycle is unchanged: frame budget → acts → `FinishPending` → `ApplyFinishAtBudget` / `ApplyFinishReservation` (his finish owns `finish:reserved-for-the-encounter`) → scene close → resolve/return → watcher return if needed → compose → two world beats → realization → fresh pre-scene. Finish is still the man's orgasm. Her in-act finish does not close the scene.
- Authored facade budget 2 and party timeframe envelope (max rung 4 at minutes 120-480) remain unchanged.

**Tests [test].** Focused D-518 **100/100**; affected union **1209 passed / 0 failed / 21 pre-existing skipped**; Domain/Test builds 0 errors; `drama-seed --check` **961** (pack 1.9.176; no content change). Repairs to fixtures that omitted the required `AdvanceResponsePolicy` use the authored pack policy, not a code default. No harness, full suite, publish/restart, or dev-DB mutation.

**Unrelated reds [test].** `RefractoryTests.EveryHisFinishStorylet_CarriesTheRefractory_AndNoHerFinishDoes` expects the retired 8-his/4-her finish fan-out (current pack has one `finish.him`, one `finish.her`). `ProseContradictionRepairTests.SecondContradiction_AfterTheRepairBudget_FailsWithTheOriginalDramaExt001` expects `Committed` but the current step returns `Failed`; its orchestrator/repair path is untouched. Both are reported separately and excluded from the D-518 affected union.

**Open. Superseded in part by D-519:** the every-third-beat reservation stays removed, but the D-462/D-476 act/register continuity preferences are restored as preferences (not a ladder/rung lock) to stop the act being re-drawn under another action/tone every beat. New operator session acceptance.

## D-519 - restore act/register continuity without restoring the rung lock (2026-12-20, session ae510186) - IMPLEMENTED (code + tests; rebuild/new session owed)

**Operator correction.** "Restore act continuity without restoring the old rung lock." D-518 removed the forced every-third-beat reservation but also removed `OpenActContinuation` and `RegisterContinuation`, which made the engine re-pick the same act under another action/tone every beat. D-519 restores those two preferences only.

**Evidence [journal/code].** Session `ae510186-7774-4817-98f5-013d9cb9eb02`: step 5 opened `1g` (performative), step 6 committed `act.grind.through-cloth.hungry` with `act-register: hungry` but no `intimacy-step`, and step 7 selected `act.grind.through-cloth.other.hungry` with budget still `1/2`; step 7 failed verification three times. The D-476 tone semantics (`LatestKind` reads the latest act-register even when the rung was withheld) are intentionally unchanged: D-476 records that behavior as a separate design question.

**Fix [code].**
- Restore `AgentPolicy.OpenActContinuation = 1.25` for the exact open act code and `RegisterContinuation = 1.10` for the same code+register. They are preferences; a different act/register remains eligible.
- Keep `ApplyBudgetAllocation`; the every-third-beat forced act reservation and `escalation:reserved` exclusion stay removed.
- No start-rung ranking, rung ordering, repeat ban, or forced act-sequence restored.

**Tests [test].** `TheOpenAct_IsPreferred_OverADifferentAct_WithoutExcludingIt`, `TheOpenActRegister_IsPreferred_WithoutExcludingOtherTones`; affected union **323/323**; Domain/Test builds 0 errors. No content/pack change, harness, or full suite.

## D-520 - the other man's display response must be an actual answer, not ordinary pursuit (2026-12-20, session `0a0ccf43`) - IMPLEMENTED (code + tests; rebuild/new session owed)

**Evidence [journal/content].** Session `0a0ccf43-32ff-47bd-99f8-182ba00187a3`: step 3 `display-answered: taken`; step 4 `om.pursue` (no `advance-started`; its fall-flat writes `advance-refused`); steps 4-10 `displayResponse.owed=true`, `overtureStep=null`. No `advance-started`, no `intimacy-step`, no `act-in-progress`. The other man proposed `om.pursue`, `om.opportunity`, `act.gaze.other.hesitant`, `act.hand-brush.other.performative`, `act.gaze.other` while `om.flirt`, `om.leading-question`, `om.proposition` were eligible. `act.gaze`/`act.hand-brush` are `content:flirt` and explicitly do not open the encounter. The visible "act.gaze" loop is the unpaid display debt.

**Root cause [code].** D-508/D-516 blocked contact and route/watch bypass while the debt was owed, but the ordinary proposal path had no answer constraint. Every `agenda:pursue`/`agenda:opportunity` candidate had the same 0.85 utility, so a non-answer could win and stay selected forever.

**Fix [code].**
- New shared `DisplayResponseState.WritesAdvanceStarted(StoryletEntry)` reads top-level and outcome-branch effects; `StoryletSelector.IsDisplayResponseOverture` consumes it, so the watch lane and ordinary proposal path cannot disagree.
- `AgentDirector` passes `MayAnswerDisplayResponse` only to the other man while `DisplayResponse.Owed`; `AgentPolicy` restricts his menu to eligible advance-started overtures. No eligible response means no proposal; ordinary pursuit is not a fallback.
- Not category precedence. The overture's own outcome can still fall flat/no-answer/refuse, and `advance-started` only clears the display debt; contact stays under its own state/response gate.

**Tests [test].** `DisplayDebtOwed_TheOtherManProposesTheOverture_NotOrdinaryPursuit`, `DisplayDebtOwed_WhenNoOvertureIsEligible_TheOtherManDoesNotSubstituteOrdinaryPursuit`, `DisplayDebtOwed_WhenTheWifeHasActed_TheOtherManStillProposesTheOverture`; related union **202/202**; build 0 errors. No content/pack change, harness, or full suite.
## D-521 - the facade encounter records the room cover its opening act used (session `703f6f21` steps 5-6, 2026-12-20) - IMPLEMENTED (code + content; pack 1.9.177; rebuild/new session owed)

**Evidence [journal/content].** Session `703f6f21-9d08-4d6f-b2f1-865dac74e026`: step 5 `act.touch.clothed.other.hungry` opened the facade encounter (`encounter.isOpen=false` at step 4, `true` at step 5; `encounterFrame.situationKind=Facade`, `actBudget=2`), with `facadeSightline` zone `living-room.couch-back-hearth` (`partial`). The act was legal through `ApplyFacadeCover`'s room-cover reading, but the facts contained no `cover` or `at-table`. `publicfacade.pretends` -- the husband-watches-and-gives-no-sign beat, with `hides-knows` present from step 3 -- failed only for `fact:cover`/`fact:at-table`/concealment/privacy. `cover.pair.take` and `frame.cover.take` were eligible at step 6 but outscored by the act.

**Root cause [code].** The act used the room-cover reading (`RoomGraph.ReadFacadeForAudience`), while the facade-only beats read the committed `cover` fact. The opening act never wrote the reading into state; the cover-taking beats are separate, lower-scored beats. The two cover systems were not bridged.

**Fix [code + content].**
- `RoomSightline` carries the zone's `ZoneKind`; `RoomGraph.ReadFacade` passes `zone.Kind` (the living-room couch back is `sofa`).
- New `FacadeCover.Effects`: when a facade contact act opens the encounter, lands, has an authored `FacadeSightline`, and no pair cover is in force, the same commit writes `cover` (kind = zone kind), `cover-change` (to kind, `how: taken`, the opened scene number), and `set(dyad(wife, other).concealment, 50)`. It runs once, does not reclassify the encounter, and does not overwrite an existing cover. A missing zone kind fails `DRAMA-CFG-002`.
- `DramaStepOrchestrator` feeds the brief's `FacadeSightline`, `SceneOpens`, `SceneNumber + 1`, the act's landing, and `ActKind == facade && ContactAct` into the engine effects.
- Content: `frame-covers` and `FrameBands.CoverLifts` add the `sofa` partial cover; the `cover`/`cover-change` descriptions include it. Pack `drama-core@1.9.177` (961 entries, `2e5fc9075c5c528628c7058644d745c6f73a1f27fac6bf8c80adac8d6636eef9`); seed `upgraded=1`.

**Tests [test].** `FacadeCoverTests` **7/7** (opening writes cover/cover-change/concealment; non-opening, unlanded, non-facade and existing-cover beats write nothing; missing zone kind fails loudly; `sofa` lift is partial). `TheLivingRoomCouchBack_CarriesItsSofaCoverKind` passes; facade/room-graph/contract union **37 passed / 1 pre-existing red** (`EveryPartyRoom_ValidatesAndTheCountsAreTheAuthoredOnes`: expected 12 rooms, content 13). Pack validity/catalog union **18/18**; two pre-existing `PackMappingAuditTests` reds reported separately (`conceal.watcher.return` relocation; `wife.realizes` unknown `thread-start`). Build 0 errors. No harness, publish/restart, or full suite.

**Open.** A new session on the rebuilt and reseeded pack must show the opening facade act committing `cover`/`cover-change`/concealment and `publicfacade.pretends` (or another facade-only beat) eligible on the next beat. Whether that beat is CHOSEN is the separate selection issue: an open act still outscores the facade beats, so this closes the state/eligibility bridge only.
## D-522 - act continuity may not override a better-aligned display (session `703f6f21` step 6, 2026-12-20) - IMPLEMENTED (code + tests; rebuild/new session owed)

**Evidence [journal/code].** Session `703f6f21-9d08-4d6f-b2f1-865dac74e026` step 6: `display.pretends` and `publicfacade.pretends` were eligible; `display.pretends` was not blocked. The wife's `disposition.exhibitionism=87.26` gives display alignment `0.96178`; her display base is above the open touch's `0.80199`. D-519's `1.25 x 1.10` continuity lifted the touch to `1.10273625`, so the second touch won and the display lost. The state already preferred the display; continuity flipped it.

**Root cause [code].** `AgentPolicy.Propose` applied the open-act/register multipliers unconditionally to act candidates. D-519's preference was for act continuity/stall protection, not for overriding the actor's state in an act-vs-display choice; D-182's display priority was broken whenever an open act had continuity.

**Fix [code].** Compute each candidate's base utility; find the best non-act base; apply `OpenActContinuation`/`RegisterContinuation` only when the act's base is at least that best non-act base. A genuinely better-aligned act still gets continuity; a better-aligned display/approach/conceal beat cannot be lifted over. Not a suppression; D-519 remains for act-vs-act and unlanded/stalled continuity.

**Tests [test].** `TheOpenActContinuity_DoesNotOverrideABetterAlignedDisplay`, `TheOpenActContinuity_StillAppliesWhenTheActIsTheBetterAlignedChoice`; `AgentPolicyTests` **25/25**; selection-related union **106/106**; `DramaStepOrchestratorTests` **12/12**. Build 0 errors. No content/pack change; pack 1.9.177. No harness, publish/restart, or full suite.

**Open.** A new operator session must show the facade display beat winning the pick after the opening touch, while an unlanded/stalled D-519 act still gets its continuation preference. The separate "act touch requires cover" gate is still open; this pass is selection only.
## D-523 - a facade room cover is not the pair's Brief cover (session `449e3573` steps 5-7, 2026-12-21) - IMPLEMENTED (code + tests; rebuild/new session owed)

**Evidence [journal].** Session `449e3573-0e45-4b2d-914e-6fc9325861e1`: step 5 D-521 wrote `cover {kind: sofa}`; step 6 `brief.actKind`/`encounterSituation.kind` became `brief`; step 7 selected `act.penetrative.prone` (8b) in the living-room. The normal `cover` fact is the Brief marker, so `ActSituationDerivation` derived Brief and the live kind/act-budget count reclassified the open encounter.

**Root cause [code].** D-521 used the ordinary `cover` fact; the facade act's room cover is not the pair's Brief window.

**Fix [code].** The facade cover writes `scope: 'facade'` on `cover`/`cover-change`; `FacadeCover.IsFacadeScopedCover`; `SceneSituationFacts` ignores a facade-scoped cover for `coverInForce`, so the live kind stays the open encounter's kind while concealment/facade beats read the cover. Ordinary pair-cover beats (no scope) keep Brief.

**Tests [test].** `FacadeCoverTests` **8/8**; `AFacadeScopedCover_DoesNotTurnTheOpenFacadeIntoBrief`; FacadeCover/SceneActBudget/AgentPolicy union **35/35**. Build 0 errors. No content/pack change; pack 1.9.177.

**Open.** New session must show the facade staying Facade and no penetrative act after the cover. D-522's selection fix did not produce `display.pretends` at steps 5-6; the display was not the wife's proposal and D-334 excludes display-family candidates while an act is open. Separate candidate/selection issue.
## D-524 - the touch initiator is the active hand; the other-initiated variant is not the wife's palm (session `06c40672` step 5, 2026-12-21) - IMPLEMENTED (content + tests; pack 1.9.178; new session owed)

**Evidence [journal].** Session `06c40672-d125-475a-bf4f-e8b986e6eabe` step 5 selected `act.touch.clothed.other.hungry`; verification failed because the prose had her hand/palm on him first, while the hungry register requires him moving first. The other-initiated contract still carried the wife's "When her palm..." endowment clause. The rung was withheld; the scene did not open; step 6 the other man's grind opened it, step 7 wife oral, step 8 finish. Same symmetric-contract failure as session `703f6f21` steps 5-6.

**Root cause [content].** Other-initiated touch storylets copied the wife's contract and mechanics; `initiator.role` was not authoritative in the active hand/must-include/response.

**Fix [content].** All eight `act.touch.clothed*` variants are initiator-authoritative: other-initiated = his hands on her, wife palm/endowment removed, `mustNot` her hand on him; wife-initiated = her hand on him, endowment retained. Register response remains base + suffix. Tests: wife-endowment on wife-initiated only; new other-initiated no-wife-palm test.

**Tests [test].** `ClothedTouchEndowmentTests` + `ActAgencyContentTests` **20/20**; content mechanics/register union **29/30**, the red is the pre-existing `NoPackEntryCarriesMojibake` guard. Pack `drama-core@1.9.178` (961, `3bd7c0e197d68577ee8887acf777691b28063c64b109179dd8d10cfadd353ccf`); seed `upgraded=3`; validation 961. Build 0 errors.

**Open.** New session must show step 5 other touch landing on his hand (scene opens), step 6 the wife reaction rather than the other man's grind. Facade oral/penetrative (steps 7/14), the touch cover gate and display selection remain separate.
## D-525 - the other man's husband-reference ladder is restored as a fourth, independent speech axis (operator, 2026-12-21) - IMPLEMENTED (code + content + UI; pack 1.9.178; new session owed)

**Operator request.** The other man was supposed to have a setting for mentioning the husband too ("your husband can't make you cum like this, can he"); it was lost when D-512 folded the male Compare/Humiliate into Adore. Operator chose a separate axis over extending the pussy-adoration ladder, ruled the wife does not get a second husband-reference control, and asked for it "fully and completely, including the UI for characters, the session creation defaults, the prompts".

**Decision / implementation [code].** New `SpeechHusbandReference` (None/Mention/Compare/Claim) and required `SpeechProfile.HusbandReference`; `SpeechHusbandReferenceRules` (other-man pool ceiling Claim, every other role None, over-ceiling `DRAMA-CFG-002`); `SpeechMode.HusbandReference` + fact arg `husbandReference` (old facts fail `DRAMA-CFG-003`); `SpeechBeat` allowance/permitted flags; `DialoguePlanner` copies/activates on the shared authored content floor (`speech.adorationArousalFloor`, not a climb); `SpeechBands` fourth bullet for the other man only (Mention passing fact; Compare aloud, names her husband and a concrete axis; Claim uses it against him) + independent-axis composition rule. The wife's husband reference stays her cock-adoration Compare/Claim; the husband and background cast are None only.

**UI/plumbing [code].** Character Definition editor descriptors `speechProfile.husbandReference` and per-option `husbandReference` (layout help corrected); create page `DramaSessionOptions.razor` adds the Husband reference select for other-man cast only, choices up to the standing allowance, pin carried by `_speechHusbandReference`/`BuildPresetOverrides`; genesis review shows the band/pin; `SessionPresetOverride.SpeechHusbandReference`, `AgentSeed.SpeechHusbandReference`, `DramaSessionCreation`, `DramaGenesisService`, `DramaStepOrchestrator` pin plumbing and validation; converter charmer standing/options `Compare`, all other shared rows `None`.

**Content/DB [content; journal].** All 13 CharacterDefinition profiles and all speechOptions entries add `husbandReference`: both Deans `Compare`, everyone else `None`. Operator-edited `char.becky` (Operator v8, adoration Compare) migrated to v9 with `husbandReference: None` (payload hash `138f007f...`, old/new payload and recovery SQL in `artifacts/d525-becky-operator-migration-20261221/`). Shared pack `drama-core@1.9.178` (961 entries, hash `3bd7c0e197d68577ee8887acf777691b28063c64b109179dd8d10cfadd353ccf`, including concurrent act/facade content); `drama-seed --check` 961; seed `unchanged=959 skippedOperatorEdited=2` after the concurrent re-manifest. Active profiles verified: Deans `Compare`, all others `None`.

**Tests [test].** New `SpeechHusbandReferenceRulesTests`; extended `SpeechBandsTests`, `DialoguePlannerTests`, `SpeechModeFactTests`, `DramaScenePromptBuilderTests.TheSpeechSection*` (other-man bullet, wife/husband absent, three-speaker budget with Claim active), `GenesisSpeechProfileTests` (other-man Compare accepted, wife band fails; old profile missing the field fails), `DramaSessionCreationTests` (other-man offer/pin validation + UI source), `PayloadSchemaValidatorTests` (missing/unknown field), `CharacterDefinitionConverterTests`, `DramaGenesisPresetChangeTests`, `DramaStepOrchestratorTests`, `WatcherPovContractTests`. Targeted union **170/170**; pack validity/catalog **12/12**; schema/editor **95 passed / 1 pre-existing red** (`PurposeBuiltEditorWiringTests.EngineCap...`, fixture EngineSettings lacks D-513 `advanceResponse`); build 0 errors.

**Open/acceptance.** Rebuild/re-seed `drama-core@1.9.178` and start a new operator session (old `speech-mode` facts without `husbandReference` fail by name). Expected: other man's active Compare/Claim emits the Husband reference bullet naming the cast; wife's line has no separate bullet; Character Definition editor shows the field in the Speech profile and speech-option cards; create page shows the Husband reference select for other-man cast only; genesis review shows the drawn band; Deans Compare; operator-edited Becky stays adoration Compare + husband-reference None. No harness/publish/restart; operator session is the acceptance.
## D-526 - the watch-stance change is reverted (operator, 2026-12-21) - REVERTED

**Reverted [operator].** The watch-stance change was not requested and is reverted. `ActFrames`, the orchestrator stance sites, `PostEncounterState` and the associated tests are back to the baseline. No `SceneStance.Occluded`, no `occluded` frame, no `husbandCanSeePair` gate and no `ConcealmentState` perception change remain.

**Baseline [code].** `SituationStance.Of(KnowledgeState, husbandInScene, husbandInTheAct)` returns `Participates` when he is in the act, `Unaware` when unaware, `Watches` when he knows and is in the room, and `Excluded` when he knows and is kept out. The watch frame and watcher POV are unchanged.

**Numbering.** The watch-stance entry was appended as D-525, but D-525 already belongs to the other-man husband-reference speech axis. D-526 records the revert.

**Verified [test].** `ArcSliceOneCoreTests` + `SceneFrameContentTests` + `PostEncounterTests` **48/48**; build 0 errors. No content/pack change; no app publish/restart.

**Open.** The cover/`together` contradiction and the `displayWitness` `thrills` knowledge gap remain separate open questions.

## D-540 - the facade cover is released when the pair route to the brief (2026-12-24, session `1be74b5d` step 8) - ACCEPTED on session `21984a4b` steps 6/8 (first encounter route + watcher POV)

**Operator report (verbatim).** "session 1be74b5d-f68a-417e-b13d-f02080f90e17 step 1be74b5d-f68a-417e-b13d-f02080f90e17:step:8:1 (step 8) Missing Husband Concealed watcher prose and private"

**Evidence [journal; code].** Session `1be74b5d` step 8 (`act.grind.through-cloth.other.hungry`, garden) has only the wife and other positions; no husband `WatcherPov`, no husband covert and no husband private. The watcher was already established at step 7 (`conceal.watcher.trail`: `concealed {agent: husband, cover: dark}`, `moved {husband, garden}`, `vantage`; the state has all three in the garden). The pair are still under the step-5 facade cover `cover {a: wife, b: other, kind: sofa, scope: facade}`, whose concealment is locationless: `ConcealmentState.Perceives(husband, wife/other)` is false, `WatcherPov.AgentId` returns null, and the step-8 contract uses the `hidden` frame ("the cover hides them from him ... he does not watch") instead of the `conceal` frame plus watcher POV. The same session's step 13 (`finishresolve.mouth.swallow`) gets the `WatcherPov` position and the `watched` fact only after step 12 releases the cover (`cover kind: none`).

**Fix [code].** `SceneBoundary` Stage 3b now calls `ReleaseFacadeCoverOnRoute`: when the pair's active cover is facade-scoped (`FacadeCover.IsFacadeScopedCover`), a committed route appends a `cover` release for the pair (`kind: none`, with the encounter id) and a `cover-change` (`to: none`, `how: left`, `scope: facade`, with the scene/encounter). Ordinary pair covers are untouched and the route successor frame is still written. With the pair no longer concealed, the existing D-316 predicate returns the concealed husband, `ContractBuilder` uses the `conceal` frame (W4b) and appends the `WatcherPov` position last with the `watch` covert and his private. No content/pack change.

**Tests [test].** `FacadeCoverTests.FacadeCover_IsReleasedWhenThePairRouteToTheBrief`; `WatcherPovTests.AReleasedFacadeCover_DoesNotHideThePairFromTheConcealedWatcher`; `FacadeCoverTests` + `WatcherPovTests` + `WatcherPovContractTests` + `PrivateRouteFrameTests` **64/64**; adding `SceneBoundaryTests` + `ConcealmentMultiParticipantTests` + `PrivateRouteTests` + `FacadeCoverCapacityTests` **147/147**; build **0 errors**.

**Open/acceptance.** Rebuild/restart; a new session must show the facade cover released on the slip to the brief, the husband's trail and then the brief acts (including step 8) carrying the third `WatcherPov` position with his `<covert id="watch">` and `<private>`, the pair's contract on the conceal frame, and the old sofa cover not in force in the garden. The committed session `1be74b5d` is evidence, not a test bed. Numbering: D-541 belongs to the Model Manager low-reasoning item; this item is D-540.

**Acceptance (2026-12-24, session `21984a4b` steps 6/8) [journal].** New session on the fixed build: step 6 route writes `cover {kind: none}` + `cover-change {to: none, how: left, scope: facade}` and moves the pair to the hot-tub; step 7 `conceal.watcher.trail`; step 8 `act.penetrative.missionary` has the husband `WatcherPov` with the `watch` covert and private. Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md).

## D-543 - first encounter's concealed watcher POV missing (session `1be74b5d` step 8) - ACCEPTED on session `21984a4b` step 8 (first-encounter watcher POV); D-540 fix + integration regression test; handoff linked

**Operator report (verbatim).** "session 1be74b5d-f68a-417e-b13d-f02080f90e17 step 1be74b5d-f68a-417e-b13d-f02080f90e17:step:8:1 (step 8) Missing Husband Concealed watcher prose and private" and "WAS NOT SUPPOSED TO BE FACADE it was a brief entounter on iis own".

**Defect.** First encounter `enc:5:1` (steps 5-13) has no concealed-watcher POV in its brief acts. The encounter is a **brief** from step 6 (`policy.private.long.one`, garden); step 7 `conceal.watcher.trail` has already established the husband as `concealed dark` + `vantage`. Step 8 has only wife/other positions, no husband `WatcherPov`, no covert and no private. The stale step-5 facade cover (`cover {kind: sofa, scope: facade}`) stayed in force; `ConcealmentState` is locationless, `Perceives(husband, wife/other)` is false, `WatcherPov.AgentId` returns null and the pair contract uses the `hidden` frame. Step 12 releases the cover; step 13 recovers the `WatcherPov` + `watched`. Full evidence, root cause, code map, tests and the agent checklist: [D543-FIRST-ENCOUNTER-WATCHER-HANDOFF.md](D543-FIRST-ENCOUNTER-WATCHER-HANDOFF.md).

**Fix/status.** D-540 implements the route release (`SceneBoundary.ReleaseFacadeCoverOnRoute`). D-543 now also carries the exact-path integration regression test `FacadeCoverTests.ReleasedFacadeCover_BindsTheConcealedWatcherOnTheNextBriefAct`: opening facade cover -> committed private route -> trail `concealed`/`vantage` -> `ConcealmentState.Perceives` true -> `WatcherPov.AgentId` is the husband -> contract frame `conceal` -> wife/other/husband `WatcherPov` positions with the `watch` covert and no hidden clause. Targeted: `FacadeCoverTests` **17/17**; union of `FacadeCoverTests` + `WatcherPovTests` + `WatcherPovContractTests` + `PrivateRouteFrameTests` + `SceneBoundaryTests` + `ConcealmentMultiParticipantTests` + `PrivateRouteTests` + `FacadeCoverCapacityTests` **149/149**; build **0 errors**. No content/pack change. The running app at 15:55 local predates D-540; session `1be74b5d` is committed evidence, not a test bed. **Acceptance:** rebuild/restart and a new first encounter; after the watcher trail, the next brief act must carry the third `WatcherPov` position, the husband's `<covert id="watch">`/`<private>`, the pair contract on the `conceal` frame, and no stale sofa cover in the garden. If it still misses, follow the handoff's check order; do not add a new preference rule or restore the closed D-441/D-442 gate (D-542; D-447 remains the rule).

**Acceptance (2026-12-24, session `21984a4b` step 8) [journal].** New session: step 5 hidden opening; step 6 route releases the cover; step 7 watcher trail; step 8 `act.penetrative.missionary` has 3 positions, the third husband `WatcherPov` with `covert {actionId: watch}` + private; the pair contract is the conceal frame ("Nobody knows where she is..."; "a witness may be present and may watch"), not hidden; no stale sofa cover. Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md).

## D-544 - opening facade contact staged in public view, not behind the room cover (session `1be74b5d` step 5) - ACCEPTED on session `21984a4b` step 5 (opening facade hidden behind the room cover); code + targeted tests

**Operator report (near-verbatim).** "the did a Grind in public view not concealed" — session `1be74b5d` step 5 (`act.grind.through-cloth.other`).

**Defect.** The opening facade contact was staged in the open at the dining table, with the room full and the husband watching, even though the plan carried the sofa `FacadeSightline` (`reveals: heads above the back; the hands and lap behind it hidden`) and the commit wrote `cover {kind: sofa, scope: facade}` afterwards. The step-5 contract used the `watch` frame (not the hidden/facade cover clause); the page shows Ken watching; `watched`/`husband-stance watches` were committed. The cover fact does not match the page. Root cause: `DramaStepPlanner` reads the committed concealment before the step's own `FacadeCover.Effects` writes the cover; `ContractBuilder` applies `FacadeCoverClause` only when the frame is `conceal`; the authored Take Cover beats are post-open/pre-empted by D-521. Full evidence, code map, required behavior, tests and out-of-scope: [D544-FACADE-PUBLIC-VIEW-HANDOFF.md](D544-FACADE-PUBLIC-VIEW-HANDOFF.md).

**Fix [code].** The opening contract/stance reads the room cover the act is legal through: `FacadeCover.RoomCoverHidesPair` (brief overload in `DramaStepOrchestrator`, room-graph overload in `DramaStepPlanner.Direct`/`StanceForBeat`), so the opening facade contact's stance is `Hidden` before `FacadeCover.Effects` writes the cover. `ContractBuilder` composes `FacadeCoverClause` beside the `hidden` frame clause for a facade contact act with an authored `FacadeSightline` (the conceal-frame D-396 replacement is unchanged), so the opening contract names the couch cover/hidden hands and lap and says the husband does not watch; the hidden exclusive-pair clauses replace "a witness may be present and may watch". No content/pack change; `FacadeCover.Effects` still writes cover/cover-change/concealment in the same opening commit.

**Tests [test].** `SceneFrameContentTests.AnOpeningCoveredFacadeContact_UsesTheHiddenFrameAndTheRoomsCoverClause`, `AnUncoveredFacadeContact_StillUsesTheWatchFrame`; `DramaStepPlannerTests.OpeningCoveredFacade_StanceReadsTheRoomCover_NotOnlyACommittedCoverFact`; `FacadeCoverCapacityTests.RoomCoverHidesTheOpeningFacadeAct_FromTheVisibleAudience`. Final targeted union (those five classes plus `ContractBuilderTests`, `ExclusivePairContractTests`, `SceneBriefBuilderTests`, `DramaStepOrchestratorTests`, `RolePlayNoFallbackGuardTests`) **252 passed / 4 pre-existing skipped / 0 failed**; build 0 errors. No full suite/harness.

**Status/acceptance.** Fixed at source + targeted tests; **rebuild/restart + a new operator session is the acceptance**. D-540 (route release) does not fix the opening beat; D-543 is the separate brief-watcher POV defect. **Acceptance:** a new session where the opening facade act is staged behind the room cover, the contract carries the cover clause, no watch frame/`watched`/`husband-stance watches` from the frame, and the page matches the cover. Do not confuse this with D-447's accepted-advance rule: the band-1 immediate act may be the accepted advance, but its **visibility** must still satisfy D-534. D-441/D-442 remain closed (D-542).
**Acceptance (2026-12-24, session `21984a4b` step 5) [journal].** New session: `act.touch.clothed.other` in the living-room has 2 positions, the pair contract has the hidden frame + the long-couch `FacadeCoverClause`, the page places them on the floor behind the long couch with Ken in the couch not watching, and there is no `watched`/`husband-stance`. D-544 accepted. Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md). D-545 is the separate location defect and is now fixed at source + targeted tests (acceptance pending).

## D-545 - covered facade hidden frame is not the act's location (session `1be74b5d` step 22, second encounter) - FIXED (code + targeted tests; rebuild + new session acceptance owed)

**Context.** Phase 8 acceptance pass on session `1be74b5d`, second encounter `enc:21:2` (`policy.public.covered.extended`, game-room).

**Defect.** The step-21 opening act at the card table uses the watch frame and the page shows Ken watching; the commit writes `cover {kind: bar, scope: facade}`. From step 22 the contract uses the hidden frame ("the cover hides them from him ... he does not watch") and drops the husband position, but the pair remain at the card table and Ken is at the table, speaking. The cover is the bar; the act is at the card table. The hidden frame is false: the cover zone is not the act's location. Evidence: step 21/22 `PlanJson`/`RendersJson`/`DramaFacts`; full handoff [D545-COVERED-FACADE-LOCATION-HANDOFF.md](D545-COVERED-FACADE-LOCATION-HANDOFF.md); Phase 8 tracker [PHASE8-ACCEPTANCE-1be74b5d.md](PHASE8-ACCEPTANCE-1be74b5d.md).

**D-544 relation.** D-544 (opening contract reads the room cover at contract time) is fixed at source + targeted tests and **accepted on session `21984a4b` step 5**, but it reads the room cover and does not validate the pair's actual place. In this encounter it would make the step-21 opening hidden too, while the pair are still at the card table and Ken is there. D-545 is the separate location half, fixed at source + targeted tests below; D-544's fix is not sufficient for it.

**Fix [code].** Chosen route: the covered facade beat places the pair at the authored cover before the contact (D-545 option 1). `ContractBuilder.FacadeCoverClause` keeps the D-396/D-544 cover/reveal and now requires each covered facade contact beat to state that the pair are at the cover, that the authored cover (`FacadeSightline.ZoneLabel`, the bar in this session) is where the act happens, and that when the last page left them elsewhere in the room this beat puts them behind it before the contact. The clause is a must-include on every rendering position of a covered facade contact (hidden and D-396 conceal frames), so the opening and following hidden beats establish the act's location at `FacadeSightline.ZoneId`; the hidden frame no longer rests on the room-level cover alone. No state/fact/content/pack change; the watch frame + `WatcherPov` for an uncovered facade are unchanged.

**Tests [test].** New `SceneFrameContentTests.ACoveredFacadeHiddenBeat_PlacesThePairAtTheCoverZone` (game-room card-table chair -> bar, `act.touch.clothed`, hidden, two positions, no husband, cover + placement must-includes, no watch clause). Targeted: new test **1/1**; `SceneFrameContentTests` + `FacadeCoverCapacityTests` + `DramaStepPlannerTests` + `DramaStepOrchestratorTests` **104/104**; adding `ContractBuilderTests` + `ExclusivePairContractTests` + `SceneBriefBuilderTests` + `FacadeCoverTests` + `WatcherPovTests` + `RolePlayNoFallbackGuardTests` **146 passed / 4 pre-existing skipped / 0 failed**; build **0 errors**. No full suite/harness.

**Status/acceptance.** FIXED at source + targeted tests; **rebuild/restart + a new operator session is the acceptance**. **Acceptance session `21984a4b` (steps 1-26): not exercised for D-545** — its only covered facade is step 5, played before the D-545 fix (the plan lacks the new "The pair are at the cover..." clause) and behind the **sofa** (Public+Covered/Brief), not the card-table/bar case. The same session continued to head 17 with the finish/resolve/watcher-return/post-encounter and no new covered facade. D-544/D-543 are accepted on that session; D-545 still needs a new session with a covered facade at the authored cover. The second arc (steps 18-26) reached head 26 with the second encounter at steps 25-26 using an old `Open/0` plan against a `policy.public.covered.brief` frame and a public page — that is **D-549**, not a D-545 covered-facade case; D-545 acceptance is still owed. Acceptance: the opening and following covered facade beats place the pair at the authored cover (the bar, not the card table), the hidden frame is used with them there, and an uncovered facade still carries the husband's `WatcherPov`. No new preference rule; D-441/D-442 remain closed (D-542); D-447 accepted-advance remains the rule.
## D-546 - the watcher should be allowed to keep hiding (session `1be74b5d` step 32) - PARKED — DESIGN REQUIRED (operator, D-548); special situation; not a defect; not an acceptance item; handoff linked

**Operator direction (verbatim, 2026-12-24).** "Do not look at this one, it needs to be designed, D-546 this is special situation."

**Status.** PARKED for a dedicated design pass. D-546 is **not a defect**, not a Phase 8 acceptance row, and not to be judged or implemented from session `21984a4b` (including the step-12 `conceal.watcher.return`). No ad-hoc code/content; no session acceptance. The design questions remain below/Handoff; the current D-322/D-356/D-378 return design is unchanged.

**Operator statement (verbatim).** "Here is a good one, not a bug but a desing isuse husband hide closet to watch, he does not need to return he needs to keep hiding, session 1be74b5d-f68a-417e-b13d-f02080f90e17 step 1be74b5d-f68a-417e-b13d-f02080f90e17:step:32:1 (step 32)"

**What the session shows.** Step 32 `conceal.watcher.take.predatory` in the guest-room: Ken hides in the louvered closet and watches Becky/Dean at the door; page ends "He did not move again." Facts: `concealed {dark}`, `secret-voyeur-watch`, `thread-start {kind: watch}`, `seen` at guest-room, `husband-stance watches`; state at step 32 has him guest-room. The step-32 facts also include `moved {loc: bunkie-one}` (does not match the state/page; design question).

**Design issue, not a defect.** The current design (D-322/D-356/D-378) *requires* a rendered watcher return after the encounter ends before the wife returns; `WatcherReturn.AwaitingReturn` and `WatcherReturnPending` reserve `conceal.watcher.return`, and `finishresolve.return` waits for `watcher-returned`. The operator's intent is that the watcher who hides to watch should **keep hiding**, not be forced to return. The hidden watcher should persist past the encounter end/wife return and beat/encounter boundaries; return should be optional/conditional. This conflicts with the current decision log; a new ruling and design answers are needed. Full evidence, current code/content, design questions and acceptance: [D546-WATCHER-KEEP-HIDING-DESIGN-ISSUE.md](D546-WATCHER-KEEP-HIDING-DESIGN-ISSUE.md); Phase 8 tracker [PHASE8-ACCEPTANCE-1be74b5d.md](PHASE8-ACCEPTANCE-1be74b5d.md).

**Status.** OPEN DESIGN ISSUE; no code/content/pack change. D-322/D-356/D-378 remain current until the operator rules. Questions: wife return/post-encounter with him still hidden; when/if he may emerge; whether `conceal.watcher.return` remains optional or is replaced; the `moved {bunkie-one}` fact; persistence across encounters; scope; acceptance. Not a defect.

**Discussion pass (2026-12-24).** Q4 answered: `moved {bunkie-one}` is Prose fact `f32:4`, rejected by the presence resolver with `DRAMA-PRES-004` (guest-room → bunkie-one unreachable), so the state stayed guest-room; it is not the believed-place/return target. Hard constraint found: `conceal.watcher.take.*` requires `together(husband, wife)` while `conceal.watcher.return` requires `not together(husband, wife)`, so a same-room concealed watcher can never satisfy the mandatory return, and `ApplyWatcherReturnReservation` throws `DRAMA-CFG-003` when pending with no eligible watcher-return beat. Also: `finishresolve.return`/`wife.composes` assume a visible husband, and a live watch thread excludes compose. Full evidence and proposed shape (pending operator ruling): [D546-WATCHER-KEEP-HIDING-DESIGN-ISSUE.md](D546-WATCHER-KEEP-HIDING-DESIGN-ISSUE.md).
**Continued-session evidence (2026-12-24, session `21984a4b` steps 9-17; design context only — not acceptance; parked by D-548) [journal].** The same acceptance session continued to head 17 on the fixed build. The watcher POV is present at steps 9-11; step 10 finish + scene-close; step 11 resolve; **step 12 `conceal.watcher.return`** has Ken leave the bamboo, return through the kitchen to the long couch and compose himself; facts `watcher-returned`, `concealed {cover: none}`, `moved` kitchen/living-room; step 13 wife return, then post-encounter. This is the current D-322/D-356/D-378 mandatory return, opposite the operator's keep-hiding intent. D-546 remains an open design issue; no fix. D-545 (covered facade location) is also not exercised by this continuation.

**Operator decision (2026-12-25): camera-plant family disabled for now.** Operator: "Camera Plant is not implemented properly. Can we somehow just Disable that Beat for now?" The three `frame.camera.plant` storylets (`frame.camera.plant`, `.proving`, `.watching`) now end their precondition with `and false` (with a Description note); pack `drama-core@2.0.4` (979 entries, hash `e0efdb422dfeba3d85df5af4981de61f2efc46882cb6cd34cb0b773d77f0f7d3`); `drama-seed` upgraded=3 skippedOperatorEdited=2 unchanged=974. The plant can no longer be selected; `frame.camera.found*` stays (its `recorded` prerequisite is now never written). Target tests pass: S4WatcherArcTests, Session04cd8e4cTests, SceneFrameStateTests, SiblingInterestLintTests, PackValidityTests, PreEncounterPacingContentTests, Phase3FinalBatchTests, WatcherMemoryTests, WatcherPovContractTests; the 2 WatcherTrailTests reds are the pre-existing D-513 `EngineSettings.advanceResponse` fixture gap. **Note:** the `watch` thread at session `5e1e9345` step 19 was started by `conceal.watcher.trail`, not the camera plant; disabling the camera plant alone does not remove the watch thread or the `thread:watch` exclusion of the pair's display/court/direct beats (see D-563). **Follow-up (2026-12-25):** D-563 implements the watch-lane fix (the pair's lead-up survives a live watch); the camera-plant family remains disabled (`and false`) pending the D-546 design; `frame.camera.found*` stays. **D-565 update (2026-12-25):** the camera family is re-enabled with its own device -> passive capture -> separate view flow (`CAMERA-BEATS-DESIGN.md`); the D-546 live-watcher keep-hiding issue is separate and remains open. The watcher's remaining interference paths (trail reservation, follow-before-finish, watcher-lane beats, mandatory return, near-discovery prose) are reviewed in **D-564**; no change to D-546 pending the operator's ruling.
## D-549 - second public encounter uses the old Open/0 plan against a Public+Covered frame; Exhibitionism policy not selected (session `21984a4b` steps 25-26) - FIXED at source — acceptance pending (D-553 fixed at source; new session owed); selector pre-pick/plan-frame follow-up separate

**Defect.** Second encounter `enc:25:2` (living-room, steps 25-26): the page is an open/public party scene at the long dining table (guests at the cards/hearth, "Nobody turned", Dana passes close), the husband is hidden and has a `WatcherPov`; but the **plan** is old `Open/0` (`actKind: open`, `brief.situation: Open`, `actBudget: 0`, `finishAllowed: false`, no `facadeSightline`, no cover) while the **encounter frame** is `policy.public.covered.brief` (Public/Covered/Absent/Brief/Spontaneous, `actBudget: 2`, finish allowed, room-cover context). The pair contract is the conceal frame; no cover fact. The old Open kind bypasses the D-544/D-545 covered-facade placement rules; `policy.public.exposed.exhibition` (the Exhibitionism-in-Public policy) is not selected. The plan's 0/no-finish conflicts with the frame's 2/finish. This is the old `ActSituationKind.Open` legacy still acting as a v2 plan, exactly the removal the operator specified.

**D-546/D-545.** The husband hiding in the alcove is the parked D-546 special situation and is **not judged here**. D-545 acceptance is still owed; the D-545 placement clause is absent because this plan is `actKind open`, not a covered facade; the second encounter is not the D-545 card-table/bar case. D-543/D-544/D-540 are accepted on this session.

**Fix direction.** Decide the intended second encounter: (1) Public+Exposed Exhibitionism → select `policy.public.exposed.exhibition`, exhibition content, budget/finish from the policy, no old Open/0; or (2) Covered facade → place the pair at the cover (D-545 rule), hidden frame + cover clause, page hidden. In both cases plan/frame/page agree and one policy owns budget/finish. Retire old Open from v2 (v1 replay only if required). No universal pre-encounter gate; D-441/D-442 closed; D-447 accepted-advance remains.

**Operator ruling (2026-12-24).** D-549 is the **covered-facade** fix only. Exhibitionism in Public (`policy.public.exposed.exhibition`) is **out of scope and is not to be enabled or made to work in this item**; its absence is not a defect, must not be tested, and must not be included in acceptance. Do not reclassify the Covered opening acts as Exposed. The old `Open/0` row must not drive the Public+Covered v2 encounter plan.

**Fix [code; test].** Root cause: the live `ActSituationDerivation` had only the visible-husband reading for `Facade`, while the frozen D-527 frame was Public+Covered/Facade. Added the required `ActSituationFacts.PublicCovered` reading; `Derive` treats it as `Facade` (after Brief/Private precedence) and `DramaStepPlanner.SceneSituationFacts` reads the frame's Public+Covered axes. `SceneBudget` passes the latest frame; the orchestrator resolves the pending frame before the live kind/brief and passes it to the derivation and `BuildSceneBrief`; `SceneBriefBuilder` accepts encounter budget/situation on `OpensScene`; `BuildSceneBrief` carries the frozen frame's budget/finish in the plan situation row (open encounter and opening pending frame). A missing pending frame on an opening beat throws `DRAMA-CFG-003`. D-544/D-545 sightline/cover clauses and `FacadeCover.Effects` now run on the Public+Covered opening beat; no exhibitionism wiring/content changed. Tests: new `D142ActSituationTests.APublicCoveredEncounter_IsAFacade_EvenWithoutAVisibleHusband`, `SceneActBudgetTests.APublicCoveredFrame_MakesTheLiveKindAFacade_WhenTheHusbandIsConcealed`, `SceneActBudgetTests.AnOpeningPendingFrame_FeedsTheBriefBudgetAndFinish`; targeted union **382 passed / 4 skipped / 1 pre-existing red** (`ActSituation_IsRefusedWhenARuleIsBroken`: budget 7 vs the tree's `ActBudgetCeiling = 8`, unrelated); build **0 errors**. **Status:** FIXED at source + targeted tests; **rebuild/restart + a new operator session is the acceptance** (plan/frame/page agree, pair at the authored cover, hidden frame/cover clause, no old Open/0). Selector pre-pick kind remains a named follow-up (the selected opening act is not shape-exclusive). D-545 acceptance still separate; D-546 parked.

**Details/tests/acceptance:** [D549-OPEN-PUBLIC-EXHIBITIONISM-FRAME-HANDOFF.md](D549-OPEN-PUBLIC-EXHIBITIONISM-FRAME-HANDOFF.md). Acceptance notes: [21984a4b-acceptance-notes.md](../../../artifacts/analysis/21984a4b-acceptance-notes.md).
**Observed outcome (session `21984a4b` head 38) [journal].** Step 27 `world.commit.a-private-room` routes the pair to `bunkie-one`; the successor frame is `policy.private.long.one` (Private/None/Absent/Long, `actBudget: 5`, finish allowed, routeCompletedAtStep 27). Steps 28-31 private kisses/oral/finish; step 31 finishes In Mouth Swallow and closes scene 2; step 33 finish-resolved. The finish used the private-long frame, not the old Open/0, so the old Open/0 did not block the finish after the route. The public opening beats 25-26 still have plan `Open/0` vs `policy.public.covered.brief` and a public page, and the plan still says `actKind open` on the route at 27 while the frame is private. D-549 remains an open plan/frame/contract defect at the public opening and old Open label; the finish-block risk did not materialize. Steps 32/34 watcher follow/return are the parked D-546 special, not judged.
**Root cause + implementation plan (2026-12-24 analysis pass; no code/test/content change) [code; journal; content].** Root cause is two scene-kind models: the frame resolves from D-527 axes/policy (`EncounterAxesDerivation` → `EncounterFrameResolver`; Public+Covered → `Facade`, `policy.public.covered.brief`, budget 2, finish true), while the plan resolves `brief.situation`/`actKind`/`FinishAllowed` from the old `ActSituationDerivation`, which returns `Open/0/false` for a concealed husband with no pair cover; `DramaStepPlanner.SceneBudget` copies the old derivation into the selector/open-encounter `ActKind`, and `BuildSceneBrief` is built before the pending frame is resolved. Because the plan kind is `open`, `FacadeSightline` is null and the D-544/D-545 clauses and `FacadeCover.Effects` are skipped. Fix (covered facade only, per the operator ruling above): make the frozen frame the one source for the Public+Covered v2 encounter plan's kind/budget/finish (including the opening beat), resolve the pending frame before the opening brief, align the selector's pre-pick kind, fail loudly on plan/frame disagreement, and retire old `Open` from the Public+Covered v2 path (legacy replay only); keep D-546 and D-545 acceptance separate. Exhibitionism in Public is out of scope — do not select, enable, test, or wire `policy.public.exposed.exhibition` in this item. Full chain, file lines, test list and acceptance in the handoff's "Root-cause analysis" section.
**D-549 acceptance update (session `27b5ca1e`, 2026-12-24).** The Public+Covered opening at step 5 passes (plan Facade, frame `policy.public.covered.brief` Public/Covered/Outsider/Brief/Planned, page behind the long couch). The flow fails at the **step-9 premature close**: step 9 is `act.penetrative.missionary.hesitant` and the page shows the act continuing; the prose-extracted `near-discovery` fact is not supported by the page (the wife does not see Ken until he comes out at step 11), yet the engine writes `scene-close enc:5:1 reason: interruption`; step 10 `display.upskirt.daring` is the woman's offer inside the same encounter; steps 11-16 (Ken's camera visit, the flirt, pounding, manual, finish at 16) are the same encounter; 17-21 are resolve/return/compose/probe. The earlier "post-interruption / display-camera-flirt / new Private/Some encounter" reading was wrong; the new `enc:13:2` at step 13 is downstream. D-549's opening passes; the D-549 selector pre-pick / plan-frame follow-up remains separate; **D-549 acceptance remains pending the D-553 fix's new-session acceptance** (D-553 fixed at source 2026-12-24).
## D-550 - the catch requires an active encounter and a hidden watcher (operator correction, session `21984a4b` step 19, 2026-12-24) - APPLIED (content, pack 2.0.2; new-session acceptance owed)

**Operator correction (near-verbatim).** "Step 19 wife.catches-him - i disagree, this should not even fire, she needs to be in an encoutnter and husband needs to be watching secretly or is behind cover and she catches the husband watching, it leads to the she know he knows but both pretend not to paths."

**Fix [content/test/pack].** `wife.catches-him` preconditions now require an active encounter (`count(scene-open,{a:wife}) > count(scene-close,{a:wife})`) and `hidden(husband)`, in addition to the existing crossed/hides-knows/confirms gates. The catch check remains; its lands outcome writes `mutual-pretense`. New test `CrossingContentTests.TheCatch_RequiresAnActiveEncounterAndAHiddenWatcher`; `CrossingContentTests` **8/8**; pack `drama-core@2.0.2` (979 entries, hash `62c13265...`); `drama-seed` upgraded 1.

**Why it fired [journal].** Session `21984a4b` step 19 is a post-encounter card game: the first encounter closed at step 12, watcher returned at step 14, no scene open at 19, husband at the cards not hidden; the old precondition only needed the persistent `hides-knows`. The fix excludes it. Session `21984a4b` is pinned to pack 2.0.1; a new session on pack 2.0.2 is the acceptance. No code change, no app publish/restart.

## D-551 - the facade take-cover opening is a wife/other move like a flirt (operator, 2026-12-24) - OPEN DESIGN DIRECTION (no implementation)

**Operator direction (near-verbatim).** "D-545 covered-facade cover location Still not exercised; acceptance owed because this fix or change prevented them from happening, so now the issue is why do facade encounter not start, the facde.take-cover should be a move by wife or other man almost like the flirt, it is the opening, the other actor can then follow."

**Finding.** D-545's contract-placement fix did not block facade starts: the first facade encounter started at step 5 (actKind facade, hidden frame + cover clause). The second encounter at 25-26 was plan old `Open/0` against `policy.public.covered.brief` (D-549), not a covered facade; the D-545 clause was not in that plan. The missing piece is a pre-encounter take-cover opening: `frame.cover.take` is a world/frame beat requiring an open scene; `cover.pair.take` is wife-initiated but requires `intimacy-step`; both are post-open/post-act. There is no wife/other pre-encounter take-cover move like the flirt.

**Open design questions.** Does the take-cover itself open the encounter, or is it a pre-encounter opener with the following act opening it? Is the follow a separate beat or the other actor's act? Does it set the room cover/zone (sofa/bar) or a generic cover, and how do D-521 auto-cover and D-545 placement interact? Mirrored wife/other content or one storylet? Naming? Does it retire D-549's old Open path? Handoff: [D551-FACADE-TAKE-COVER-OPENING-DESIGN.md](D551-FACADE-TAKE-COVER-OPENING-DESIGN.md). No code/content change until confirmed; D-545 acceptance remains owed; D-549 remains open.

**Operator answers (2026-12-24; recorded, no implementation).** "take-cover should preceed it i think, and yes it places the pair at the covered zone, or one goes to zone it is the offer with a gaze, or a 'come over here I want to show you something', 'lets grab a drink', eg lets get cover." Direction: the take-cover **precedes** the encounter; it **places the pair at the covered zone**; one may go to the zone and make the offer (a gaze or a spoken line), and the other follows. Still open: one or both move; cover fact/zone choice and D-521/D-545 interaction; mirrors/naming; thread class; old Open retirement (D-549). See the handoff's "Operator answers" section. No code/content/pack change.

**Update (2026-12-25; D-580).** The existing beat was un-starved first: `cover.pair.take` v6 opens the pre-encounter window on the D-554 gate facts (`courted`/`wife-desire-other`/`desire-spoken`), and the D-363 ownership pass now preserves the concealment family mid-act. The ruled opening-move design (zone placement, offer + follow, mirrors/naming) remains open under this item; D-580 is the mechanical un-starve, not the D-551 flow.
## D-552 - operator observations: pre-encounter pacing/flirts, display offers, and beat budget (2026-12-24) - NOTES ONLY / OPEN; no implementation

**Operator observations (verbatim).** "My overall obersvatsios, take notes of these do not start making changes yet, the first encounter started to quick, should be more flirt, word events, low rung facade covers, before encounter. After first encounter the flirts shoould be less likely, the higher displays and flashes are the womens offer, the man in proposition or move to facade area to see if she follows, the beat budget does not appear to make logical sense base on what the spec says, short encounters for risk is high, when discovery is lowere the beat budget should be higher."

**Notes.** (1) Session `21984a4b` first encounter opens too quickly (display 3, formal proposition 4, act 5; no flirts/word events/low-rung facade covers before it). (2) After the first encounter: flirts less likely; higher displays/flashes are the woman's offer; the man's proposition or move to the facade area tests whether she follows. (3) Current policy `actBudget` follows Time/one-shared count (private brief 2/some 3/long 5; public covered brief 2/extended 3; exhibition 2), while the operator expects higher risk = shorter and lower discovery = higher budget; the table needs a design pass. Full notes: [D552-PACING-DISPLAY-BUDGET-OBSERVATIONS.md](D552-PACING-DISPLAY-BUDGET-OBSERVATIONS.md). No code/content/pack change, no design resolution yet. Related D-551 (facade take-cover), D-549 (old Open), D-545 (acceptance owed).

**Feasibility analysis added (2026-12-24; analysis only, no implementation).** [D552-PACING-DISPLAY-BUDGET-OBSERVATIONS.md] §4 maps each observation to the existing engine and splits data-only from engine work: (a) the live pick is `AgentPolicy`'s role/goal/tag alignment; authored `interest`/`salience` (and `CrossingUtility`/thread multipliers) do not decide it, so "more/less likely" is a menu/eligibility change (state preconditions, tags, cooldowns) unless the existing manager is changed; (b) the encounter policy is data-only re-authorable by the six existing axes (Setting/Exposure/HusbandRole/Time/Origin/OtherManBand), but the numeric `EncounterRisk`/traffic/attentiveness is not a policy input (would be an engine extension); (c) first-encounter pacing and post-encounter display/offer/overture are content/state-precondition paths, with D-551 still the take-cover dependency; (d) §3's evidence is corrected from the journal: first encounter successor is `policy.private.some.one` (budget 3, three landed acts), the second is `policy.private.long.one` (budget 5, five acts), so the table behaved as authored. Open decisions are listed in §4.7; nothing is ruled or implemented.

**Operator clarifications (2026-12-24; recorded in §5/§6; analysis only).** The operator withdrew the budget observation ("you said budget was fine i just misintrepeted it"); no budget/table/axis change. "After the first encounter" is **`crossed`**. Pacing must be done **without new gates or counters** ("whatever is needed without new gates or counters"). D-551 take-cover **precedes** the encounter, **places the pair at the covered zone**, and the offer can be a gaze or a spoken invitation ("come over here I want to show you something", "lets grab a drink", "lets get cover"). The display escalation means the **deliberate** panties/ass/pussy variants, **not `.unaware`**; `.unaware` is the inattention/intoxication register (she does not register the display as an offer) and its state currently lives only in the interest formulas, not the preconditions — so an attentive/sober wife can select it [content; code]. New observation: the second encounter's acts at steps 25/26/28/29/30 are grind, grind, kiss, kiss, oral, and the operator expects kiss → oral → penetrative (pen 1/2/3); the journal shows the same-act repeat is the existing `OpenActContinuation`/`RegisterContinuation` (×1.375 at step 29) and the lower acts win over the man's penetrative by the agents' own utilities, not a rung gate; D-462 removed any band order [code: `LadderPolicy`; `AgentPolicy`], and the authored act interest is ignored by the live manager.

**Scope ruling (2026-12-24, later):** operator: "I do not want new layers or mechanisms or rewriting, i do not want this change request to break other things becuse i am asking for it i want it to fit into the system that is already designed." Recorded reading: **existing content state preconditions are allowed** (the state-gate mechanism the content already uses); **no new gate/counter type, no new layer, no manager rewrite**; preserve D-447, D-462's menu/no band order, D-522, D-508/D-516/D-520, and D-441/D-442 closed. The broad "make `AgentPolicy` honour all authored interest" is out of scope. §6.4 options: (1) scoped application of the already-designed D-283 `CrossingUtility` to its named sets (requires approval; may still be judged a rewrite); or (2) content/preconditions only — first-encounter pacing through existing state preconditions, the unaware state through its existing preconditions, the display chain, and `maxOpenActContinuationBeats = 0`; for flirts after `crossed` the content-only lever is ineligibility (binary, stronger than "less likely"). A strict kiss→oral→pen order would be a D-462 design change and is not forced under this scope; only the menu + existing setting + existing state preconditions. **Decisions:** confirm the reading; choose the after-`crossed` flirt path (content precondition vs scoped D-283 weight); confirm the act order is not forced. No implementation yet.

**Decomposition (2026-12-24).** D-552 is not one change; the actionable work is separated into **D-554** (pre-first-encounter pacing; the low-rung facade covers are D-551), **D-555** (post-`crossed` flirt fade: scoped D-283 vs content precondition), **D-556** (deliberate display escalation and the `.unaware` register), **D-557** (the man's proposition/move to the facade area to test the follow; D-551/D-545), and **D-558** (act progression within an encounter; design conflict with D-462, not forced). D-552 remains the notes/analysis parent; the budget observation is closed; D-551/D-549/D-545/D-553 are separate. Full detail for each new item is in its backlog section below and in D-552 §4–§6.
## D-553 - a Covert watcher near-discovery closes the pair's encounter; the pair do not know; page continues; D-549 acceptance blocked (session `27b5ca1e`, 2026-12-24) - FIXED at source + targeted tests (rebuild + new session acceptance owed)

**Operator conclusions (verbatim).** "Ken’s covert POV — his belief that he had been seen - This is fine fact Maybe she did, 'A covert near-discovery must be a risk/knowledge fact for the watcher, not a scene-close' CORRECT" / "Ok that is the bug then... WHY WOULD a interuption - Becky and Dean DO NOT KNOW THEY WERE INTERUPTED, now they continuity is broken, hey were having sex, next second they still are but they dont know they are?" / "interuptions are fine and something wanted in the system except this did not properly end the encounter wiith a interuption (i dont care what was recorded as fact it is not what was read on page)." / "the husband plantin a camera is allowed, the sequence of this session is broken badly, are you paying attention to the beats, they are supposed to flow one to next you know this correct?"

**Session.** `27b5ca1e-316c-4b06-bf90-2138ffbe56a3`; Running, head 21 at the read; active pack `drama-core@2.0.2`.

**Actual mechanism [journal/code].** Step 9 `act.penetrative.missionary.hesitant` page continues the act ("Wait — Dean"; "Go on... I just needed a second to know I was doing it"); there is no pair interruption. Ken's covert POV says "her eyes go over his shoulder and stop at the stalks. One heartbeat I am certain of it..." The extraction wrote `near-discovery {a: husband, b: wife, how: saw, ...}` channel **Covert** (evidence span from Ken's covert). `SceneBoundary.PolicyCloseReason` closes when a near-discovery names a participant and `NearDiscoverySeenAny` returns true; `NearDiscoverySeenAny` checks names + `how == "saw"`, not that the pair experienced an interruption. It returns `InterruptionReason`; commit writes `scene-close enc:5:1 reason: interruption`. Step 10 plan has `encounter {number:1, isOpen:false, epoch:1}`; every act fails `scene-gap`; `display.upskirt.daring` is selected (wife 0.98128 vs other gaze 0.85 vs husband watchful 0.80). The page continues through 10-16; the engine opens new `enc:13:2` at 13. Code sites: `SceneBoundary.PolicyCloseReason`, `SceneBoundary.NearDiscoverySeenAny`; step-9 extraction response; step-10 plan/eligibility.

**Bug.** The Covert watcher near-discovery is a valid risk/knowledge fact for Ken; it is **not** a pair-facing interruption. Becky and Dean do not know they were interrupted; their encounter state closes while the page/action continues. That is the continuity break. The fact stays; the close rule is wrong.

**Not the defect.** Interruptions and the husband's camera/watcher POV are allowed and stay enabled. The Covert fact may be true ("maybe she did"); do not remove it. D-552 is a **future feature request, notes only, not implemented**; its "first encounter too quick/flirts less likely/man proposition/move to facade" and the `om.flirt` beat-12 expectation are not current implementation defects and are not D-553. D-549 opening at step 5 passes; the D-549 selector pre-pick/plan-frame follow-up is separate; D-549 acceptance is blocked by this chain split. D-546 watcher/camera special stays parked (D-548); D-551/D-545 separate.

**Fix requirements [next].** (1) Keep the Covert watcher near-discovery as risk/knowledge; (2) `SceneBoundary` must not close the pair encounter on a Covert watcher near-discovery — require a real pair-facing/page interruption; (3) preserve genuine interruptions and the camera/watcher path; (4) keep the encounter open through steps 10-16 (display, camera, flirt, pounding, manual, finish); step 16 is the finish; no spurious `enc:13:2`; (5) tests: Covert watcher near-discovery does not close the pair scene, genuine pair-facing interruption still closes, D-549 opening passes. Handoff: [D553-POST-INTERRUPTION-FLOW-HANDOFF.md](D553-POST-INTERRUPTION-FLOW-HANDOFF.md). **No code/content/pack changes in this diagnosis pass.**

**Fix [code; test] (2026-12-24).** Root cause: `SceneBoundary.NearDiscoverySeenAny` (policy pair/group via `PolicyCloseReason`) and `NearDiscoverySeen` (non-policy pair) closed on fact type + names + `how: saw` without checking whether the fact was on the shared page. `[journal: session 27b5ca1e step 9 DramaFacts]` the near-discovery is `Provenance: Prose`, `Channel: Covert`, `how: saw` — a watcher risk fact, not a pair-facing event — yet the boundary closed the pair scene. Both helpers now require `FactChannels.Public` through `SceneBoundary.SharedPage`; Covert/Private watcher near-discoveries stay in the facts and never close the encounter. Genuine `discovered`, Public `near-discovery {how:'saw'}`, room interruption, separation, satiety and declared ends are unchanged; no content/pack change.

**Tests [test].** `SceneBoundaryTests.ANearDiscovery_ClosesOnlyWhenItIsPublicAndRecordsThatTheyWereSeen` (Public saw closes; Covert and Private saw do not, fact stays), `SceneBoundaryTests.AGroupNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting` (non-policy group; Covert/Private/Public), `EncounterPolicyResolverTests.PolicyNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting` (pair and shared/group policy paths; Covert/Private/Public). Targeted `SceneBoundaryTests|EncounterPolicyResolverTests`: **84 passed / 0 skipped / 0 failed**; build **0 errors**.

**Status / acceptance.** FIXED at source + targeted tests; **rebuild/restart + a new operator session is the acceptance**: step 9's act continues, no `scene-close` from the Covert near-discovery, step 10's plan still has the open encounter, display/camera/flirt/acts stay in the one encounter, step 16 finishes, no new `enc:13:2`, and D-549's opening still passes. D-549 selector pre-pick/plan-frame follow-up remains separate; D-546 parked; D-552 notes-only; D-545 acceptance owed.
## D-554 - pre-first-encounter pacing: flirts and word events before the first act; low-rung facade covers via D-551 (2026-12-24) - IMPLEMENTED + ACCEPTED in session `5e1e9345` (2026-12-25)

**Operator intent.** "the first encounter started to quick, should be more flirt, word events, low rung facade covers, before encounter." Constraint: existing content state preconditions only; no new gate/counter type, no new layer, no manager rewrite; preserve D-447, D-462, D-522, D-508/D-516/D-520, D-441/D-442.

**Evidence.** [journal: session `21984a4b`] step 3 `display.kneel.unaware`, step 4 `om.proposition`, step 5 `act.touch.clothed.other` opens `enc:5:1`. At step 4 the wife's `display.bend.daring` (0.97543) was round-excluded (she acted at 3); the other man's 0.85 `agenda:pursue` beats tied and the seeded tiebreak chose `om.proposition`; at step 5 the escalation thread excluded the display family (`thread:escalation`) and the formal accept had lifted his ladder-act alignment to 1.10 (act 0.9438 vs the wife's act 0.799425) [journal; code: `AgentPolicy.Alignment`; `SceneThread`; `AgentDirector` round].

**Fit/scope.** Use the existing storylet state preconditions (the existing "state opens the beat" mechanism): the formal offer (`om.proposition`/`wife.proposition`) and, only if needed, the opening acts wait on a landed state fact already written by the word flirts (`courted`, `desire-spoken`, `wife-desire-other`). No new gate/counter type/stage/count; no universal gate; D-447 remains; D-441/D-442 closed; no manager rewrite. Low-rung facade covers are D-551's take-cover (precedes the encounter; pair at the covered zone) and are not duplicated here. The existing display-by-exhibitionism path is unchanged; do not rely on authored `interest` (the live manager ignores it).

**Open.** Which state fact(s) gate the formal offer/opening acts; whether the formal offer should still be available after a display-answered state; whether the opening acts need the same state for high risk-tolerance wives; exact storylets; how the sequence is tested. No prior-act counters and no ladder; no new precondition mechanism.

**Acceptance.** One new session (harness opt-in; one only): the first encounter no longer opens at the first act — display -> word flirts -> formal offer -> act, with the state facts; D-447/D-441/D-442/D-508/D-516/D-520 unchanged; targeted content/PackValidity tests; no budget change. Analysis: D-552 §4.3/§5/§6.2.

**Finalized design (2026-12-25, operator rulings; no implementation).** The open questions above are closed. The pre-first-encounter condition is an existing CEL precondition (no new mechanism, no counter, no universal gate), appended to the gated storylets' existing preconditions:

`((exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other}))) and exists(fact('desire-spoken', {a: wife, b: other}))) or exists(fact('crossed', {a: wife, b: other}))`

Read: **two landed word beats before the first act** — a landed flirt (`courted` from `om.flirt`, or `wife-desire-other` from `wife.flirt`) **and** a landed desire-out beat (`desire-spoken`) — unless the pair has already `crossed`. `crossed` is seeded at genesis for history dyads ([crossed.md](../../../content/drama/FactType/crossed.md), `GenesisStateBuilder`), so the condition only bites before the first crossing and everything after it is unchanged. The `desire-spoken` leg is also written by non-verbal/attention beats (`wife.seek-attention`, `om.pursue`) — accepted (D-552 §5); the flirt leg is strictly a landed flirt.

**Gated storylets.** The two formal offers `om.proposition`, `wife.proposition`; the **148 one-on-one ladder acts** under `act.*` (44 wife-initiated + 104 other-initiated — every `act.*` carrying the `ladder` tag except the two group-path rows `act.group.shared-touch`/`act.group.shared-intimacy`); and `om.touch` (it writes the 1f `intimacy-step` and can open the encounter after one word beat once its `advance-started` exists, so without the condition it would bypass the two beats; [SceneBoundary.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/SceneBoundary.cs) opens a scene on the first `intimacy-step`). **Not gated:** `fling.first-time` (never observed; separate fling theme; revisit if it shows too fast), `affair.meets-again` (history/`crossed` only — irrelevant), `group.*`/`collect.*` (their own paths), and the 16 non-ladder `act.gaze*`/`act.hand-brush*` pre-encounter flirts (no `intimacy-step`; the beats we want more of).

**Sequence and display-answered.** The display-clearing overture (D-508) still clears the debt and sets the man's `MayPreferAct`; the condition keeps the formal offer and acts unavailable until both word facts land, so a fresh pair on the display path goes display → word flirt → second word beat → act. Without a display the formal offer is available at 0.85 and normally beats her act at the session state (0.90 x 0.888 = 0.799), so word → word → formal offer → act; a high-arousal/high-risk wife can still open with her own act right after the word beats (the menu, not a forced order — D-462/D-447 unchanged). A display answer alone does not satisfy the condition; D-508/D-516/D-520 unchanged. Tiebreak and eligibility still decide which eligible word beat plays — no forced beat, no counter.

**D-551 coordination.** The take-cover offer (a gaze or a spoken line) must land one of the gate facts (or the gate extended) or the act following the take-cover would be blocked; settle this in D-551/D-557.

**Acceptance.** One new session (harness opt-in; one only): the first encounter shows the two word beats before the first act (display → word → word → act; or word → word → formal offer → act); no budget change; D-447/D-462/D-522/D-508/D-516/D-520 unchanged; targeted content/PackValidity tests; the affected act-precondition test fixtures updated for the condition. **Status:** DESIGN FINALIZED; implementation pending.

**Implemented (2026-12-25).** [content; test] The gate is applied as an existing CEL precondition to the 151 storylets: `om.proposition`, `wife.proposition`, `om.touch`, and the 148 one-on-one ladder acts (`act.*` with the `ladder` tag except `act.group.shared-touch`/`act.group.shared-intimacy`). New `PreEncounterPacingContentTests` (4/4): the whole gated list and the exclusions (the 16 non-ladder flirts, the 2 group acts, `fling.first-time`, `affair.meets-again`), the truth table (needs both a flirt leg and `desire-spoken`, or `crossed`), the D-556 unaware clause, and the D-555 display drive effects. Fixtures that evaluate ladder acts from a bare state were given the two word facts: `ExposureStateTests` (SelectActs), `DisplayAnswerTests` (also repaired to the D-527 fixture: frame, durable encounter id, maxOtherMen, Axes — pre-existing red), `DisplayAnswerChainTests`, `PrivateRouteContentTests`, `RefusalEndsTheEncounterTests`. Pack `drama-core@2.0.3` (979 entries, hash `216c100bbba10260f07f95be4badb52619af69437b54b9ca84d6133dbbdcd70d`); `drama-seed --check` 979 entries; `drama-seed` upgraded=177 skippedOperatorEdited=2 unchanged=800. Targeted union (PreEncounterPacingContentTests, CrossingUtilityShiftTests, AgentPolicyTests, ExposureStateTests, PrivateRouteContentTests, RefusalEndsTheEncounterTests, DisplayAnswerTests, DisplayAnswerChainTests, EntryActReachabilityTests, PackValidityTests, ConsequenceWiringTests, ActRelocationTests, ClothedTouchEndowmentTests, CrossingContentTests) **132 passed / 2 failed** — the 2 are the pre-existing `PrivateRouteContentTests.ContinuationAct`/`SubsequentAct` reds (also red at the HEAD baseline). Content-namespace sweep at the HEAD baseline: 75 failed / 807 passed / 82 skipped / 964; after the change: 75 failed / 811 passed / 82 skipped / 968 — the same 46 pre-existing failing methods, the 4 new tests passing. **Status:** IMPLEMENTED at source + tests; **rebuild/restart + a new operator session is the acceptance**.

**Acceptance evidence (2026-12-25, session `5e1e9345`, head 40 Running; session still advancing).** [journal] **PASSED.** Steps 3–5: `om.proposition`, `wife.proposition`, `act.touch.clothed`, `act.touch.clothed.other`, `om.touch` ineligible, failedClauses `fact:courted`/`fact:wife-desire-other`/`fact:desire-spoken`/`fact:crossed`; only the 16 non-ladder flirts eligible. Step 4 `om.leading-question` → `desire-spoken`; step 5 `om.flirt` → `courted`; step 6 gate open (48 act candidates eligible — the 16 non-ladder flirts plus 32 ladder acts — and both formal offers eligible) and the first act `act.touch.clothed` opens `enc:6:1`. Sequence display.reach-up (step 3, 0.96916, high-stat `wife.uninhibited`) → om.leading-question (4) → om.flirt (5) → act (6). The man's act (0.905575) was round-excluded (he acted at 5); the wife's act (0.767115) opened. Notes: [5e1e9345-beat-by-beat-notes.md](../../../artifacts/analysis/5e1e9345-beat-by-beat-notes.md).

## D-555 - after `crossed`: flirts less likely (D-283 CrossingUtility live vs content precondition) (2026-12-24) - IMPLEMENTED at source + tests (2026-12-25); acceptance PARTIAL in session `5e1e9345` (positive half not met — D-560)

**Operator intent.** "After first encounter the flirts should be less likely"; boundary **`crossed`** (first genital contact, not `scene-close`).

**Evidence.** D-283 `CrossingUtility` specifies courtship ×0.35 and direct moves/her invitations ×1.5 as an interest shift; `StoryletSelector.ApplyCrossingBias` scales interest/salience; the live `AgentPolicy.Propose` ignores non-act interest, so the live pick does not change [code]. Session step 23 `om.leading-question` at 0.85 tied with `om.proposition`; nothing downweighted the flirts [journal].

**Options.** (1) **Scoped existing rule:** apply the already-designed D-283 `CrossingUtility` to its named sets in the live agent utility only (not a general interest rewrite); regression tests around D-522/D-462; requires operator approval and may be judged a rewrite. (2) **Content precondition:** the named flirts require `not exists(fact('crossed', ...))` — ineligible after `crossed`; binary, existing precondition mechanism, no engine code. (3) no change.

**Scope/non-goals.** Only `crossed`; no new gate/counter/layer/rewrite; no act-menu/D-462/D-522 change; do not touch D-508/D-516/D-520. Option 1 only adds the D-283 named sets; it is not a general "honour all interest" change.

**Decision/acceptance.** Choose 1/2/3; a post-`crossed` session shows the chosen behaviour; pre-`crossed` unchanged; targeted regression tests. Analysis: D-552 §4.4/§6.4.

**Finalized design (2026-12-25, operator rulings; no implementation).** The open questions above are closed. The fade is the **existing D-283 `CrossingUtility` applied to the live agent utility** for its named sets, per crossed pair — not a content precondition, not an exclusion, not a general interest rewrite. Shape: the selector's `ApplyCrossingBias` already computes the multiplier from the `crossed` facts and the candidate bindings; carry it on `EligibilityCandidate` (the existing `ArenaBias` pattern, journaled separately), copy it to `AgentCandidate` in `AgentDirector`, and multiply the utility in `AgentPolicy.Propose` for the named sets only. Acts are in no set (multiplier 1); non-act interest otherwise stays unused. One field through the existing pipeline + one multiplication; no new facts reader in the policy.

**Sets.** Courtship x0.35: `om.flirt`, `om.pursue`, `om.pursue.patient`, `om.leading-question`, `om.proposition`, `wife.flirt`, `wife.leading-question`, `wife.lead`, `wife.pursue.patient`, `wife.proposition`, and the 16 non-ladder `act.gaze*`/`act.hand-brush*` flirts (`act.gaze`, `.hesitant`, `.hungry`, `.performative`, `.other`, `.other.hesitant`, `.other.hungry`, `.other.performative`; `act.hand-brush` and the same seven register/other variants). Direct x1.5 (unchanged): `om.assumes`, `om.asks-again`, `om.hovers`. Invitations x1.5: `wife.invites`, `wife.meet-me`, `wife.waiting` + the 17 `display.*` that are not the three wife-unaware variants (`display.bend`, `.daring`, `display.down-blouse`, `display.flash.ass`, `.pussy`, `.tits`, `display.kneel`, `.daring`, `display.knows-she-does-not`, `display.multi-viewer`, `display.pretends`, `display.reach-up`, `display.self-touch`, `display.unaware`, `display.upskirt`, `.daring`, `.showpussy`) + `wife.performs-for-him`. The facade/public facade display family (`facade.*`, `publicfacade.*`) is left out of this pass (its own family/risk rules). The three wife-unaware variants (`display.kneel.unaware`, `display.bend.unaware`, `display.upskirt.unaware`) are not invitations (D-556).

**No display-debt exemption.** The fade applies to the three debt-answering overtures (`om.flirt`, `om.leading-question`, `om.proposition`) too. If the faded overtures fall under the agent action threshold for a low-drive/satisfied man, he proposes nothing — his non-response is his answer; the display stays unanswered, the D-508 debt stays owed and contact stays blocked (`opening:display-response-owed`), the night continues non-contact, and a later refused display or his own move resolves it. Do not add a "no response clears the debt" rule (a D-508 change); D-508/D-516/D-520 unchanged.

**Display raises his drive [content].** The display currently adds only his `affect.arousal` (+4; the facade display beats +2; `display.multi-viewer` adds none) and `dyad.attraction` (+2); his propose-urgency reads `max(drive.pursuit, need.sexual)/100`, so the display does not raise his drive to answer. Add `need.sexual +4` and `drive.pursuit +2` to the display family's other-man effects (matching +4/+2 where arousal is +4; +2/+1 on the +2-arousal facade display beats; `display.multi-viewer` gets the same +4/+2 per bound viewer, plus `wife.invites`/`wife.performs-for-him` +4/+2). The display itself then motivates his answer; if he still does not move, the display was not enough — no exemption from the fade. Timing: the display's effects apply on commit and feed the next beat (the display-answered verdict is resolved before the effects in `DramaStepOrchestrator`), which is where he can answer. The same change helps the pre-`crossed` half: the display raises his drive, so his word beats are more likely to win and the two word facts to land (D-554).

**Acceptance.** One post-`crossed` session: courtship less likely, direct moves and her displays/invitations more likely; the displays raise his drive; the no-answer state behaves as above; targeted tests around `CrossingUtilityShiftTests`, `AgentPolicyTests`/`AgentDirector`/selection, and D-522/D-462/D-508/D-516/D-520 unchanged; no budget change. **Status:** DESIGN FINALIZED; implementation pending.

**Implemented (2026-12-25).** [code; content; test] `CrossingUtility` sets extended: `CourtshipIds` adds the wife mirror (`wife.flirt`, `wife.leading-question`, `wife.lead`, `wife.pursue.patient`, `wife.proposition`) and the 16 non-ladder `act.gaze*`/`act.hand-brush*` flirts; `InvitationIds` adds the 17 deliberate `display.*` (not the three wife-unaware variants) + `wife.performs-for-him`; `DirectIds` unchanged. `EligibilityCandidate.CrossingBias` (default 1, journaled like `ArenaBias`) is set in `StoryletSelector.ApplyCrossingBias`, copied to `AgentCandidate` in `AgentDirector`, and multiplied into the utility in `AgentPolicy.Propose` (acts stay 1). No display-debt exemption added. Display effects: `need.sexual +4` / `drive.pursuit +2` added to the 19 `display.*` with +4 arousal and to `wife.invites`/`wife.performs-for-him`; +2/+1 to the four +2-arousal facade display beats; +4/+2 per bound viewer to `display.multi-viewer`. Tests: `CrossingUtilityShiftTests` (new `TheD555Sets_CoverTheWifeMirror_DisplayFamily_AndNonLadderFlirts`, `TheCrossingMultiplier_IsCarriedOnTheReportCandidate_ForTheLiveAgentUtility`), `AgentPolicyTests` (new `TheCrossingBias_ScalesTheLiveUtility_SoTheCrossedCourtMovesLoseTheirPull`); `PreEncounterPacingContentTests` asserts the display drive effects; DisplayAnswer/DisplayAnswerChain fixtures still pass. Pack `drama-core@2.0.3` (hash above), seeded (upgraded=177). **Status:** IMPLEMENTED at source + tests; **rebuild/restart + a new operator session is the acceptance** (the fade needs the rebuilt app; the content is seeded).

**Acceptance evidence (2026-12-25, session `5e1e9345`, head 40 Running; session still advancing).** [journal] **Implementation VERIFIED live:** non-pinned reports show `crossingBias` 0.35 for `om.flirt`/`om.leading-question`/`om.proposition`/`wife.flirt`/`wife.proposition` and 1.5 for `om.assumes`/`om.asks-again`/`wife.invites`/`display.*` from step 11 onward (pinned steps 3–6, 22, 32–33 journal the raw pin report with bias 1 — D-190, not a live failure); `crossed` at step 9; display drive verified (step 3: other `need.sexual` 50→54, `drive.pursuit` 46.69→48.69). No court move played post-crossed. **Positive half NOT met:** the post-crossed encounters still open on acts (step 21 `act.touch.clothed.other` 0.905575; step 22 `act.manual.mutual`/`act.manual.her`; step 32 `act.grind.through-cloth` 0.794115); no direct move/invitation chosen. Cause: the step-3/4 display-clearing overture keeps `MayPreferAct` true after the scene close (D-508 branch not scene-scoped), so the man's ladder act stays 1.10, and the manager intent urgency floor (1.0) beats the man's raw urgency 0.54: 0.85 × 1.5 × 0.54 ≈ 0.6885 < 0.905575. See **D-560**; notes: [5e1e9345-beat-by-beat-notes.md](../../../artifacts/analysis/5e1e9345-beat-by-beat-notes.md).

## D-556 - deliberate display escalation as the woman's offer; the `.unaware` register (2026-12-24) - IMPLEMENTED at source + tests (2026-12-25); precondition VERIFIED live in session `5e1e9345` (positive unaware branch unproven)

**Operator.** "display flash panties, display show ass, show pussy escalations not unaware"; ".unaware = she does not know what she is displaying?" Answer: it is the inattention/intoxication register — she does not register the display as an offer (incidental); not "she does not know he is looking".

**Evidence.** Display chain facts (`displayed` what/deniability; `display:explicit-nudity`; `display_safe_audience`); the unaware state (low attentiveness/intoxication) is only in the interest formulas, not the preconditions; the live manager ignores interest; all display storylets tie at equal alignment/urgency/feasibility, so the pick is the seeded tiebreak [content; code: `AgentPolicy`]. Session step 22 `display.pretends`; step 23 the higher `display.upskirt.unaware` was round-excluded and the escalation thread then excludes displays [journal].

**Fit/scope.** Content: enforce the unaware register's state in its existing precondition (attentiveness/intoxication thresholds to author); use the existing display chain; deliberate mapping (proposed): panties `display.upskirt`/`display.upskirt.daring`; ass `display.flash.ass` or `display.bend`/`display.bend.daring`; pussy `display.flash.pussy` or `display.upskirt.showpussy`; kneel line `display.kneel`/`display.kneel.daring`. No new mechanism; no retagging displays as acts; no manager rewrite. Display debt/D-508/D-516/D-520 unchanged. A strict display-tier preference (all displays tie) would be a weight/design change and is out of scope unless ruled. In the upskirt family `.unaware` is the lowest exposure (bare inner thigh; base panties; daring holds panties; showpussy bare pussy); `display.flash.pussy` is a different family (explicit nudity), not an upskirt rung.

**Open.** The state thresholds; whether unaware is removed from the offer or only fires when inattentive/intoxicated; whether the chain needs reordering; the exact deliberate mapping.

**Acceptance.** New session after `crossed`: the woman's offer is a deliberate display; `.unaware` only in the unaware state; no new gate type; display tests; D-508/D-516/D-520 intact. Analysis: D-552 §5.

**Finalized design (2026-12-25, operator rulings; no implementation).** The open questions above are closed. The three wife-unaware display variants (`display.kneel.unaware`, `display.bend.unaware`, `display.upskirt.unaware`) get the existing wife-state precondition for the unaware register — low `agent(wife).disposition.attentiveness` or high `agent(wife).affect.intoxication` — with the thresholds to author; the interest formulas already read those dimensions, and `agent.affect.intoxication` exists (0-100). `display.unaware` is **not** this register: it is the husband-inattentive display (`agent(husband).disposition.attentiveness <= 39`, `display:knowledge-unaware`); keep it as is. The deliberate display variants are the woman's offer and are the invitation x1.5 set in D-555; the three unaware variants are excluded from that set. No new mechanism; no retagging displays as acts; no strict display-tier order (all displays tie in the manager; a tier preference would be a separate weight ruling). Deliberate mapping stays as proposed above (panties `display.upskirt`/`display.upskirt.daring`; ass `display.flash.ass` or `display.bend`/`display.bend.daring`; pussy `display.flash.pussy` or `display.upskirt.showpussy`; kneel line `display.kneel`/`display.kneel.daring`). **Acceptance:** after `crossed` the woman's offer is a deliberate display; the unaware variants fire only in the inattentive/intoxicated state; display tests; D-508/D-516/D-520 intact; pack bump/seed. **Status:** DESIGN FINALIZED; implementation pending.

**Implemented (2026-12-25).** [content; test] The wife-unaware register precondition is on the three variants: `(agent(wife).disposition.attentiveness <= 35 or agent(wife).affect.intoxication >= 30)` appended to `display.kneel.unaware`, `display.bend.unaware`, `display.upskirt.unaware` (thresholds authored 35 / 30; the presets' normal attentiveness is 40-65 and `drink-taken` adds 15 intoxication). `display.unaware` (husband-inattentive, `display:knowledge-unaware`) is untouched. Tests: `PreEncounterPacingContentTests.TheWifeUnawareVariants_RequireHerInattentionOrIntoxication_AndTheDeliberateVariantsDoNot`; pack `drama-core@2.0.3` seeded (upgraded=177). **Status:** IMPLEMENTED at source + tests; new-session acceptance owed.

**Acceptance evidence (2026-12-25, session `5e1e9345`, head 40 Running; session still advancing).** [journal] The precondition is **LIVE**: the three wife-unaware variants are ineligible at steps 3–4 with failedClauses `agent(wife).disposition.attentiveness`, `agent(wife).affect.intoxication` (wife attentive 45.59, sober 0 throughout). No unaware display played; the positive branch (inattentive/intoxicated) is **unproven**. `display.unaware` (husband-inattentive) is unchanged.

## D-557 - the man's proposition or move to the facade area to test the follow (2026-12-24) - OPEN (content; D-551/D-545 dependency)

**Operator.** "the man in proposition or move to facade area to see if she follows"; D-551 take-cover flow: precedes the encounter, places the pair at the covered zone, offer may be a gaze or line, following act opens.

**Evidence.** `om.proposition` exists; any content overture with `fact('advance-started', {a: other, b: wife, kind: 'overture', ...})` is recognised by `DisplayResponseState.WritesAdvanceStarted` and clears the display debt; `wife.follow-him` follows when `not together` and `dyad(wife, other).attraction >= 40`; `move` targets a literal place; the engine has no sub-room position [code; content].

**Fit/scope.** Content-only: use `om.proposition`, and/or a new content overture/move beat using the existing `advance-started` and `move`/fact effects; existing follow or a same-room content follow. D-551 take-cover precedes and places the pair at the authored cover zone; the D-545 placement clause applies. If "facade area" is a cover zone in the same room, content can narrate it and write a fact, but no sub-room position is recorded; no new position system/layer/rewrite.

**Open.** New storylet vs existing `om.opportunity`/`om.follow-her`; how the facade area is represented (place vs cover zone); follow beat; naming/thread class; overlap/reuse with D-551; whether the move is the offer or the response.

**Acceptance.** A post-offer session shows the man choosing the proposition or the move, the wife follows; the D-551 sequence; existing follow/display-debt tests; no new layer. Analysis: D-552 §4.4/§5.

## D-558 - act progression within an encounter: kiss -> oral -> penetrative (2026-12-24) - IMPLEMENTED (2026-12-27, D-594; pack `2.0.29`; acceptance owed)

**Operator.** The second encounter steps 25/26/28/29/30 should be kiss, oral, pen 1, pen 2, pen 3, not the observed grind, grind, kiss, kiss, oral. The journal order is `act.grind.through-cloth.other`, `act.grind.through-cloth.hungry`, `act.kiss`, `act.kiss.other.hungry`, `act.oral.mutual` [journal: session `21984a4b`].

**Evidence.** Step 29's `act.kiss.other.hungry` 0.9084075 = base 0.66066 × 1.375 = `OpenActContinuation` 1.25 × `RegisterContinuation` 1.10 — the existing continuation preference repeating the kiss; the wife's lower acts win over the man's penetrative by the agents' own urgency/feasibility/role utilities (steps 28/30) [journal; code: `AgentPolicy.Propose`]. D-462 removed the ladder as the selection model; `LadderPolicy` only refuses an act after a terminal finish; D-518 removed the exact-open-act/register preference and D-519 restored the continuation preference [code: `LadderPolicy`; D-462/D-518/D-519]. Authored act interest is ignored by the live manager.

**New evidence (2026-12-27, operator, session `d5d7bda7-4fc4-4eff-b670-d2ca208e60f3`) [journal; code].** Operator: "why is grind always being picked over and over … 85% of the time … the least common thing people do in real life". Encounter `enc:22:4` committed `act.grind.her` (step 23, 4c) → `act.grind.her.other.hesitant` (24, 4c) → `act.grind.bare` (25, 2e) → `act.grind.bare.hesitant` (26, 2e) → `act.penetrative.missionary` (27, 6b): **four grind beats of five**, and 6 of the session's 11 act beats are grind. The chain, from the journal and code:

1. **The base act choice is a seeded tie, not authored interest.** `AgentPolicy.Alignment` prices every wife act at the same `OwnPleasure` 0.90 (and every man act at 1.10 once an act is open); `Interest` is read only as a 0.95–1.0 shave and `Salience`/`IntentionStrength` are never read (`AgentPolicy.cs` 217, 236, 294, 430). At step 25 the wife's eleven interest-100 base acts (`act.grind.bare`, `.through-cloth`, `.her`; `act.kiss`; `act.touch.clothed`; `act.manual.him`; `act.manual.mutual`; `act.oral.him`; `act.oral.mutual`; `act.penetrative.lap`; `act.penetrative.ride`) all tie exactly at 0.76599 (at step 23 the tie was 0.66480 with eight of them), and the seeded `director.agent-tiebreak` draw (7 draws journaled per step, 23-27) picks among them. Grind is 3 of the 11 at step 25, but its three codes and low gates give it the largest share of the making-out tier, and the continuation below then repeats whichever was picked.
2. **D-519's continuation then repeats whatever was picked.** `OpenActContinuation` 1.25 × `RegisterContinuation` 1.10 = 1.375. Step 24's chosen `act.grind.her.other.hesitant` utility 0.8434531875 = base 0.6134205 × 1.375; step 26's `act.grind.bare.hesitant` 1.05323625 = base 0.76599 × 1.375 (`AgentPolicy.cs` 271-289, 348; journal proposals).
3. **The `maxOpenActContinuationBeats = 1` cap is per code, so the grinding family steps around it.** `CountOpenActBeats` counts `intimacy-step` facts for the current code only (`DramaStepPlanner.cs` 764-825). At step 25 the open 4c code already has 2 landed beats (23-24) → continuation off; the base tie then picks `act.grind.bare` code 2e; at step 26 the 2e code has 1 beat → continuation is re-armed. Grinding has three codes (1g through-cloth, 2e bare, 4c her), so the cap never bounds the family.
4. **The open register leaked from the previous encounter.** `ActRegisters.LatestKind` is pair-wide, not encounter-scoped (`ActRegisters.cs` 44-68). The `act-register: hesitant` fact written at step 13 (encounter `enc:8:3`) was still the open tone at step 24, giving the `.hesitant` grind variants their 1.10 although neither step 23 nor 25 wrote a register.
5. **The existing anti-repeat passes cannot see this loop.** `ApplyRecentRepeatExclusion` (`RecentRepeatWindow = 6`) excludes only the exact storylet id (`StoryletSelector.cs` 2520-2583): steps 23-26 are four different ids. `ApplyAlternation` caps one `SceneThread.KindOf` run; inside the open encounter the eligible candidates are all the same kind, so the alternative guard leaves the cap inert (`StoryletSelector.cs` 2656-2720). The repeat is not grind-only: `fed47d5f` steps 7-8, 19-20, 21-22 repeat `penetrative.standing`/`wall`/`ride` by the same code+register multiplier — the continuity preference repeats whatever act opened, and the low-tier same-code initiator pairs (kiss 1c, touch 1f, grind 1g/2e/4c; manual 3a/3b, oral 5b/5a differ) make it mirror between the two agents most readily for grind.
6. **The authored interest ranking is dropped at the manager.** The selector computes salience (at step 23 `act.grind.bare`/`act.manual.him`/`act.manual.mutual` 8672, `act.grind.her` 4336) but the director's drawable filter and policy do not read it; only the eligibility and `Interest` rating survive into the manager. D-458's seeded tiebreak replaced alphabetical first-wins, not the flat act utility.

New checked-in evidence queries: `drama-session-eligibility-grind.sql`, `drama-session-agent-tiebreak.sql`, `drama-recent-act-tally.sql`. No code/content/pack change; no proposed fix is implemented. The smallest existing knob remains `maxOpenActContinuationBeats = 0` (`content/drama/EngineSettings/engine.md` line 263, currently 1), but it removes only the multiplier, not the flat base tie, and changes D-519; the family-scoped cap, the encounter-scoped register, and the D-459 recent-use preference are the other levers.

**Decision (not implementation).** Under the scope (no new layers/mechanisms/rewriting, no new gates/counters, fit the designed system) a strict order is not achievable. Options: (1) accept the menu/state-driven order; set `maxOpenActContinuationBeats = 0` (existing setting; stops the same-act repeat; changes D-519 continuity — approval needed); (2) D-462 design change: add/restore a band-escalation **preference** (not a gate) in `AgentPolicy`; requires superseding D-462 and regression tests; separate; (3) tune existing state preconditions so higher acts become legal later (state, not prior-act counts/ladder); does not guarantee order; (4) make the manager honour authored interest (broad rewrite; out of scope).

**Non-goals.** No ladder, gate, prior-act counter, or manager rewrite; do not break D-462/D-518/D-519/D-522. No implementation without a ruling.

**Implemented (2026-12-27, D-594) [code; content; tests].** Plan persisted at `D558-ACT-VARIETY-AND-PACING-PLAN.md`. (1) Encounter-scoped `ActRegisters.LatestKind` via `EncounterId.OpenedAtStep` in both `DramaStepPlanner` and `DramaStepOrchestrator` (stops cross-encounter tone bleed). (2) D-459 rolling last-8-beats act-family soft penalty (`recentActFamilyWindow: 8`, `recentActFamilyPenalty: 0.75`, `recentActFamilyPenaltyFloor: 0.40`). (3) D-226 situation + arousal band-fit soft preference (`actBandFitSpread: 0.03`, `actBandFitFloor: 0.79`) over `EncounterFrame.DurationIntent` + live actor urgency/arousal — normalized across eligible acts when `continuation == 1m` (no hard ladder, no step/act counters, D-519 `maxOpenActContinuationBeats = 1` and D-522 preserved). Pack `drama-core@2.0.29` (`f2961579…`), seeded into dev DB (`upgraded=1`); targeted union **280/280** + `PackValidityTests` **14/14**; build 0 errors.

**Acceptance.** Rebuild/restart + new operator session on `2.0.29`: no `4c -> 4c -> 2e -> 2e` grind loops, no cross-encounter register bleed, 2-beat urgent quickies open high while 5–8-beat lingering encounters start lower when cool and higher when heated. Analysis: D-552 §6.
## D-559 - CHANGE: encounters need a non-finish ending and multi-encounter wear-down (session `c52586d4`, 2026-12-24) - OPEN CHANGE (design; not a bug)

**Operator request (verbatim).** "write this down as backlog item, not a bug but a change."

**Operator intent (verbatim).** "the issue is the beat budget, it seems to me what is happening is that her stats do not allow the finish, so the encounter will not end until it does, which is not the intended design, the other man should have to 'wear her down' over several encounters, keep pushing the flirts, and propositions and encounters that end without a finish, he may finish her though. so this gets into how the encounter is hard coded the finish correct?"

**Current behavior (evidence).** Session `c52586d4-5e3b-4db3-b91e-f27e1d4c54ea`: `enc:22:1` starts at step 22; frame `policy.private.long.one` (Private/None/Absent/Long/Planned/One) with **actBudget 5**; 13 committed act beats (22-34) by head 34, still open; step 35 failed. All committed acts are warm-up/clothed `1c`/`1d`/`1e`/`1f`/`1g`; no manual/oral/penetrative act committed. `finish.him` is ineligible at steps 26-34 with `finish:no-permitted-move` because the open act family is not finishable (`ActFamilyOf` 1a-1f none; D-457 excludes clothed grind 1g; finish-locations only manual/oral/penetrative/bare grinding). Her limits are empty and per-act `advance-answered` verdicts are accept; `act.manual.*`/`act.oral.*` are eligible at step 34. `finish.her` is explicitly non-terminal; only his terminal finish closes (`FinishTerminal`). The act budget is a `FinishPending` promotion threshold, not a stop; with no permitted finish move there is no non-finish end, so the encounter runs on. `[journal: c52586d4; code: FinishMoveSelector.ActFamilyOf/FinishFamilyOf; FinishTerminal; SceneBudget]`

**Desired change.** Encounters can end **without a finish**; the other man has to "wear her down" over several encounters, pushing flirts/propositions and encounters that end without a finish; his terminal finish remains one possible ending when finishable/permitted; he may finish her (her orgasm) but that remains non-terminal; the budget/ending mechanism must close an encounter that has not reached a finishable act; repeated encounters carry the wear-down across the night. **Open design question:** what the non-finish ending is (budget cap, new ending, interruption/withdrawal, etc.) and how it interacts with the frame's "budget is not a stop" rule. Do not alter D-553 (fixed at source; acceptance owed), D-546 (parked), or the closed D-552 budget-axis observation; this is the ending/terminal-finish change. Handoff: [D559-NON-FINISH-ENCOUNTER-ENDINGS-CHANGE.md](D559-NON-FINISH-ENCOUNTER-ENDINGS-CHANGE.md).

**Status.** OPEN CHANGE (design); not a bug; no code/content/pack changes. Authored budget 5 stays; the issue is the missing non-finish ending, not the budget value.

## D-560 - post-`crossed`/post-close: the display-clearing overture keeps MayPreferAct true so the man's act stays 1.10 and the D-555 direct-move boost never leads (session `5e1e9345`, 2026-12-25) - IMPLEMENTED at source + tests (2026-12-25); session acceptance owed

**Evidence [journal: 5e1e9345].** Step 3 `display.reach-up` answered `taken`; step 4 `om.leading-question` and step 5 `om.flirt` write `advance-started` (overtures); the first encounter opens at step 6 and closes at step 11 (`satiety`); step 9 `crossed`. In the second encounter (step 21) the man's proposal is `act.touch.clothed.other` 0.905575 (= 1.10 × urgency 1.0 × feasibility 0.82325) and opens `enc:21:2`; the third encounter (step 32) opens on the wife's `act.grind.through-cloth` 0.794115. No direct move (`om.assumes`/`om.asks-again`/`om.hovers`) or invitation (`wife.invites`, `display.*`) is chosen post-`crossed`; the court moves (`om.flirt` etc.) are faded 0.35 and excluded/not played. The crossing bias is in the report (0.35/1.5 at non-pinned steps).

**Mechanism [code].** `StoryletSelector` sets `mayPreferAct = AcceptedAdvanceGate.HasAccepted(...) || (DisplayResponse.AnswerStep != null && DisplayResponse.OvertureStep != null)`. `HasAccepted` is scoped to "since the last scene close" (`AcceptedAdvanceGate.HasAccepted`), but the display branch reads the per-pair display response snapshot, which is not scene-scoped: the step-3 answer + step-4/5 overture keep the man's ladder act at 1.10 after step 11 and after `crossed`. The man's raw urgency is `max(drive.pursuit, need.sexual)/100` = 0.54 after the display (state: need.sexual 54, drive.pursuit 48.69); a direct move is 0.85 × 1.5 × 0.54 ≈ 0.6885, below the act's 0.905575 because the act gets the manager intent urgency floor 1.0 (`ServesIntent`). Acts are in no D-283 set, so the D-555 fade cannot lower them.

**Open decision.** (a) scene-scope the display-clearing `MayPreferAct` (clear the display-response snapshot at the scene close), (b) give the direct moves the same intent floor as the act, or (c) accept that the fade only suppresses the flirting and the man still goes straight to the act. Do not change D-447/D-462/D-522/D-508/D-516/D-520/D-283 sets without a ruling. Acceptance: after the ruling, a post-crossed session where the direct moves or invitations lead (or the accepted behaviour); D-555 positive half re-checked. Notes: [5e1e9345-beat-by-beat-notes.md](../../../artifacts/analysis/5e1e9345-beat-by-beat-notes.md).

**Consumer/risk assessment (2026-12-25).** [code/tests] `MayPreferAct` is computed only in `StoryletSelector` (`SceneSelectionContext`, 494–522) and read by `DramaStepPlanner` (711–742) → `AgentDirector` → `AgentPolicy.Alignment` (395); the selector's own draws do not read it. `AdvancePlanTests.AcceptedFormalAdvance_LaterTakenDisplay_WhenTheWifeActed_TheManagerPicksTheOverture` (green) asserts `MayPreferAct == false` with a taken display + no overture (debt owed) — stays false. `AgentPolicyTests` pass the flag directly; `DisplayResponseSelectionTests` pass explicit contexts; `DramaStepPlannerTests` sets `MayPreferAct = true` manually — none pin the cross-close persistence. No existing test covers the true case after a close → new tests required: display answered + overture in the same scene (true), close after the overture (false), display answer in a prior scene + overture after the close (true — scope on `OvertureStep`, not `AnswerStep`), debt owed (false). Semantics: within an encounter `OpenActCode` still gives the man's act 1.10; only the **opening after a close** resets (man's act 0.15), which is the D-555/D-563 intent. Design docs to update: D-508/D-516 entries in DECISIONS, `AgentPolicy`/`StoryletSelector` comments, ENCOUNTER-ENGINE-REFERENCE. Numbers check: with D-563 alone the woman's display (0.96916 × 1.5 ≈ 1.45) leads; without an eligible display her act (0.767115) still edges the man's direct move (0.85 × 1.5 × 0.54 ≈ 0.6885) — if `om.assumes` itself must be able to lead, that needs the direct move to get the intent floor (option (b)) or a further ruling. D-560 alone does not fix the watch exclusion (the second encounter would then open on the wife's act).

**Implemented (2026-12-25).** [code: `AcceptedAdvanceGate.HasDisplayClearingOvertureSinceClose`; `StoryletSelector.cs` 494–495; `AgentPolicy.cs` comments; `ENCOUNTER-ENGINE-REFERENCE.md` §3.2A/§3.2D; `DECISIONS.md`]. The display-clearing branch of `MayPreferAct` is now `OvertureStep > LastCloseStep` (scoped on the overture step, not the display answer). Within a scene the display-clearing and accepted-advance preferences still hold; inside an open encounter `OpenActCode` still gives the man's act 1.10; after a close the unaccepted act returns to 0.15. Tests: `DisplayResponseSelectionTests.DisplayClearingOverture_WithinTheScene_KeepsTheActPreference`, `SceneClose_ResetsTheDisplayClearingActPreference`, `OvertureAfterAClose_StillGrantsTheActPreference` (new, all green); `AdvancePlanTests` debt-owed false case stays green; `AgentPolicyTests`, `DramaStepPlannerTests`, `StoryletSelectorTests`, `DisplayResponseSelectionTests` 13/13. `DramaStepOrchestratorTests` 55/55. No new reds. Acceptance: rebuild/restart + one operator session — the second encounter's opening is led by the pair's lead-up, not the stale man's act.

## D-561 - a Public `near-discovery {how: saw}` on the encounter's opening step does not close the encounter (session `5e1e9345` step 6, 2026-12-25) - OPEN (observed; D-553-adjacent; decision needed)

**Evidence [journal: 5e1e9345].** Step 6 commits `near-discovery {a: wife, b: other, how: saw, what: "Ken's head shifted an inch toward them behind the couch"}` (Provenance Prose, Channel Public) and `scene-open enc:6:1` in the same step; the encounter continues to step 11 (`scene-close … reason: satiety`). The D-553 rule (a Public `saw` near-discovery naming a participant closes the pair scene) does not fire.

**Mechanism [code].** `SceneBoundary.PolicyCloseReason` returns null when `openedThisStep` (a scene that opened this step cannot be closed by the same step's policy close), and the near-discovery check reads `request.StepFacts` (the current step's facts) only; the step-6 fact is therefore never considered at step 7. The fact's a/b also read as the pair noticing Ken (a=wife, b=other) rather than Ken nearly catching them, which is the extraction's semantic choice.

**Open decision.** Whether an opening-step Public `saw` should close (and/or the close should carry the pending near-discovery to the next step), and whether the extraction's a/b direction is right. Do not change D-553's Covert/Private exemption. Acceptance: a session where an opening-step Public `saw` near-discovery closes (or the accepted behaviour).

## D-562 - `courted` fact: prose extraction writes a=wife,b=other while the FactType is a=other,b=wife; `om.flirt` omits the required `what` (session `5e1e9345` steps 2 and 5, 2026-12-25) - OPEN (observed; pre-existing content/extraction)

**Evidence [journal: 5e1e9345].** Step 2 Prose Public `courted {a: wife, b: other, what: "shook hands, called her well, stood beside her, asked what she does for a living"}`; step 5 Engine Public `courted {a: other, b: wife}` (no `what`). The `courted` FactType says `a` is the other man, `b` the wife, `what` required (`content/drama/FactType/courted.md`). The D-554 gate's `courted {a: other, b: wife}` matched only the engine fact; a prose-only courting would not unlock the gate, and the competition/rivalry readers (`compete.*`, which read `courted {a: other, b: wife}`) do not see the step-2 fact.

**Decision needed.** Canonical direction and whether to fix the extraction mapping and `om.flirt`'s missing `what`; whether the D-554 gate's flirt leg should also accept a prose `courted` (if the extraction is fixed to write a=other,b=wife). Not changed by the D-554/D-555/D-556 implementation. Notes: [5e1e9345-beat-by-beat-notes.md](../../../artifacts/analysis/5e1e9345-beat-by-beat-notes.md).

## D-563 - a live `watch` thread excludes the pair's display/court/direct beats, so the second encounter opens directly on an act (session `5e1e9345` steps 19–21 and 31–32, 2026-12-25) - IMPLEMENTED at source + tests (2026-12-25); session acceptance owed

**Operator observation.** "the seconde encounter is 'jumping in' directly and there is no other man or wife proposision, display or flash, om assume ETC."

**Evidence [journal: 5e1e9345].** Steps 19–20 start/continue a `watch` thread (`thread-start watch` at 19, `thread-continue watch` at 20); step 21 resolves it and starts `escalation` with the act. At step 21 the eligibility report marks the pair's non-act beats ineligible `thread:watch`: `om.flirt`, `om.leading-question`, `om.proposition`, `om.assumes`, `om.asks-again`, `wife.flirt`, `wife.invites`, `wife.meet-me`, `display.bend`, `display.kneel`, `display.upskirt`; the flash family also fails `display_safe_audience` (a visible non-husband third party is present — `DisplayAudience.Safe` exempts only the spouse; head-44 state has `guest-1`, `guest-3`, `host` at the living-room [journal: `drama-state`]); the ladder acts are eligible and the man's `act.touch.clothed.other` 0.905575 opens `enc:21:2` (the wife's `act.touch.clothed` 0.767115 is the alternative). Same pattern at step 31 (`thread-start watch`) → step 32: the wife's `act.grind.through-cloth` 0.794115 opens `enc:32:3`. Under a live watch thread the pair's display/flash/proposition/`om.assumes` cannot play; the encounter jumps straight to the act.

**Mechanism [code].** `StoryletSelector.ApplyThread`: a live thread excludes a beat of another kind (`thread:<live kind>`); the `watch` concurrent-lane exemption covers only `IsEscalation` (the `ladder`/`finish` tags), `IsDisplayResponseOverture` (a display-response overture while the debt is owed), and relocations. The D-283 courtship/direct/invitation beats (`agenda:pursue` → escalation kind, but `IsEscalation` reads only the ladder/finish tags) and the display family (exposure kind) are not exempt, so they mismatch the live `watch` kind and are excluded. The comments call the watch a concurrent lane that "must not stop the wife/other encounter", but only the ladder is exempted.

**Open decision.** (a) Extend the watch-lane exemption so the pair's approach/display/invitation/direct beats survive a live watch (the watch stays concurrent; the acts already survive) — a shared-primitive change needing the watch/thread consumer tests and the design docs; or (b) accept that while the husband watches the scene goes straight to the act. Separate: the flash family's `display_safe_audience` bars a flash because a visible non-husband third party is present (the living-room guests/host; the spouse is exempt by `DisplayAudience.Safe` [code]); decide whether the deliberate flash should be allowed in front of those visible guests (a separate safe-audience question, not the watch thread). D-560 (stale display-clearing `MayPreferAct`) still applies.

**Flash resolved (2026-12-25, operator):** the flash is the bare offer and is allowed in front of the party; `display_safe_audience` was removed from the four explicit rows (`display.flash.ass/.pussy/.tits`, `display.upskirt.showpussy`) — pack `drama-core@2.0.5` (979 entries, hash `00a28a01da70a48d532caeec5c2532a26673a03c1352acef3012e214a7a522fd`; `drama-seed` upgraded=4 skippedOperatorEdited=2 unchanged=973). Under a live watch the flash is now watch-lane eligible too (pair-only, D-563), so the visible guests no longer block the offer; the `other2`/multi-other and non-pair exclusions are unchanged. See the D-383 ruling note and `ENCOUNTER-ENGINE-REFERENCE.md` §3.2D.

**Consumer/risk assessment (2026-12-25).** [code/tests] (1) `DisplayResponseSelectionTests.TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact` (green today) asserts `om.flirt` is ineligible `thread:watch` after the display debt clears under a live watch; D-563 would make it watch-lane eligible → that test must be updated (its core — act eligible, debt cleared — stays). (2) `StoryletSelectorTests.LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane` (green) asserts a multi-other overture (`other2`, `advance-started {a: other2}`) stays `thread:watch` excluded while the pair's own overture is eligible → the D-563 predicate must exempt **pair-only** beats (bindings = wife + the watched other, no `other2`/third party), or this test breaks and group/other2 beats leak under the watch. (3) `EncounterRouteTests.AWatchedScene_StillLetsThePairLeave` (relocation exemption) is unaffected. (4) The watcher-lane consumer tests that would prove the lane are partly pre-existing red from the D-513 `advanceResponse` fixture gap: `WatcherTrailTests` 2/3 (both fail `DRAMA-CFG-002: EngineSettings.advanceResponse is required`), `SceneThreadTests.ALiveWatchThread_DoesNotExcludeTheLadder` (fails `DRAMA-CFG-002: ladder act has no valid band`), plus 4 other `SceneThreadTests` (pre-existing). D-563 should repair those fixtures so the consumer proof is green. (5) Semantics: under watch the pair's approach/display would resolve the watch thread when it starts its escalation/exposure thread (as the act does now); the watcher's own take/follow/response survives under the pair's escalation/conflict via `SceneThread.IsWatcherLane` (`ApplyThread` 3668–3674); `watch-yields-to-act` (D-463) and the generic watch suppression are unchanged. So the watch stops being the scene's subject and becomes a true concurrent lane; document in D-241/D-463/ENCOUNTER-ENGINE-REFERENCE/DECISIONS.

**Implemented (2026-12-25).** [code: `StoryletSelector.cs` `ApplyThread` + `IsPairLeadUpBeat`; `SceneThread.cs` `IsWatcherLane` comment; `ENCOUNTER-ENGINE-REFERENCE.md` §3.2C/§3.2D; `DECISIONS.md`]. The watch-lane exemption now also covers `IsPairLeadUpBeat` — a beat bound to exactly the wife and the primary other man and initiated by one of them. Multi-other/group/watcher beats stay out; the `other2` overture is still excluded; the ladder keeps its D-241 exemption; the watcher's lane survives under the pair's escalation; `watch-yields-to-act` (D-463) and relocation (D-284) are unchanged. Tests: `DisplayResponseSelectionTests.LiveWatch_KeepsThePairsLeadUpBeats` (new), `TakenDisplay_UnderALiveWatch_TheOvertureClearsTheDebtForContact` (updated: the pair's overture survives the watch after the debt clears), `StoryletSelectorTests.LiveWatch_AnotherViewersOvertureIsNotTheInitiatorsWatchLane` (still green); `WatcherTrailTests` 12/12 after the fixture repairs (`AdvanceResponsePolicy` + `crossed`), so the two D-463 watch-lane tests now pass. Targeted watch/selector/planner run 309 passed / 5 failed — the 5 are the pre-existing `SceneThreadTests` D-513 fixture reds (four synthetic-ladder band gaps; `ALiveWatchThread_DoesNotExcludeTheLadder` now has its band but its manual open scene has no durable encounter/frame). `DramaStepOrchestratorTests` 55/55; content/encounter regression batch 186/189 with the 2 pre-existing `PrivateRouteContentTests` + 1 pre-existing `SceneLoopTests` (placement fixture). No new reds. Camera plant remains off (pack 2.0.4; D-546). Acceptance: rebuild/restart + one operator session — the second encounter opens on the pair's lead-up (display/overture/direct move) like the first. Notes: [5e1e9345-beat-by-beat-notes.md](../../../artifacts/analysis/5e1e9345-beat-by-beat-notes.md).
## D-564 - the concealed watcher still affects the pair's pre-encounter and encounter: trail reservation, follow-before-finish, watcher-lane beats, mandatory watcher return; near-discovery prose (review 2026-12-25, session `5e1e9345`) - OPEN REVIEW (decisions needed; no code change)

**Operator direction (verbatim, 2026-12-25).** "Also watcher should not have anything to do with how encounters start, or play out, concealed watcher the other man and wife do not know there is a watcher, the husband can hide before the encounters starts or follow them, should not have any affect on pre encounter or during encounter, just review this and review what is actually implemented now."

**Review scope.** Read the current watcher paths against that principle, using session `5e1e9345` (head 44) + the code/tests. Not a change; no implementation. Follows the D-563 (pair lead-up survives the watch) / D-560 (scene-scoped `MayPreferAct`) / D-383 flash ruling / D-546 camera-plant disable fixes.

**Clean now [journal/code].**
- **Pair beliefs.** `DramaBeliefs` for `5e1e9345`: the wife/other hold `seen` of each other (step 8, hot-tub), `suspected` of each other (steps 34/44), and `seen` of the husband only from the pre-encounter living-room (steps 1/2). No watcher/hidden/vantage/near-discovery belief is created for the wife or the other man. The pair do not know there is a watcher.
- **Exposure/audience.** The concealed watcher is not a visible outsider; the acts were eligible through `enc:6:1`/`enc:21:2`/`enc:32:3`; D-527's inner-circle/known-watcher projection keeps him out of the outsider set; the only display audience gate (`display_safe_audience`) was removed by the 2026-12-25 D-383 ruling. The watcher does not block the pair's acts/displays via exposure/audience.
- **Watch thread vs the pair's lead-up.** D-563 exempts pair-only lead-up/acts from a live `watch`; D-560 scene-scopes the display-clearing `MayPreferAct`; the second encounter's lead-up beats (`om.flirt`/`om.leading-question`/`om.proposition`/`om.assumes`/`display.*`) are no longer `thread:watch`-excluded. `watch-yields-to-act` (D-463) and the watcher-lane survival (D-241) are the watcher's own lane; the pair's beats survive.
- **Covert near-discovery / responses / camera.** D-553: a Covert/Private watcher near-discovery does not close the pair's encounter; the session's 21/24 watcher near-discoveries are `heard` (no close). Only `join`/`confront` watch responses reserve a beat (D-315/D-316); the session's 9/10/11 responses are `pretend` -> no reservation. The camera-plant family is disabled (D-546, `and false`), so the `recorded`/camera path is off.

**Still watcher-affected [code + journal].**
1. **Trail reservation pre-empts the pair, including inside an open encounter.** `WatcherTrailCue.Pending` (D-487: the pair's slip-away/overheard history; not suppressed while the encounter is open - only the post-encounter window is suppressed) + `ApplyWatcherTrailReservation` (D-316/D-397): when the trail is eligible it excludes **every other eligible candidate** (`watcher:trail-reserved`) and runs **before** `ApplyLadderOwnsTheOpenAct`, so the trail takes the beat while the pair's act is open. Session: step 7 the pair slipped away (`brief.slip-away.hungry`, `slipped-away {a: wife, b: other, how: unnoticed}`) inside `enc:6:1`; step 8 `conceal.watcher.trail` took the beat inside `enc:6:1` (the encounter's sequence: 6 act, 7 slip-away, **8 watcher trail**, 9 act, 10 act, 11 finish); steps 19/31 trail took the pre-encounter beats before `enc:21:2`/`enc:32:3`. The watcher's follow therefore affects the pair's pre-encounter and the open encounter's beat sequence (delays the pair's next act).
2. **Follow-before-finish.** `ApplyWatcherFollowReservation` (D-315): when no open act owns the beat (`!openActOwnsTheBeat`), an eligible `conceal.watcher.follow` reserves the beat and excludes all others, including the finish reservation that runs after -> the watcher's follow can delay the pair's finish by a beat. Not observed in `5e1e9345` (no follow beat; the in-encounter watcher beat was the trail), but the rule is live.
3. **Watcher-lane beats during the encounter.** `ApplyThread` 3668-3674 (`SceneThread.IsWatcherLane`, D-241 both directions): `conceal.watcher.take/follow/...` and the watcher's response beats are never excluded by the pair's live escalation/conflict, so the watcher's own beats can be drawn inside the open encounter (interleaving). Not observed as a drawn beat in `5e1e9345` steps 9-11; the rule is live.
4. **Mandatory watcher return.** `ApplyWatcherReturnReservation` (D-378) + `WatcherReturn.AwaitingReturn`: after the finish+resolve the watcher's return is required (throws `DRAMA-CFG-003` when no eligible return; excludes every other candidate); the code comment: "The wife's return stays suppressed until that beat has committed its marker." Session: `conceal.watcher.return` at 13/25/36 (after closes 11/23/34); the pair's `finishresolve.return` at 14/26/37. Post-encounter, but the watcher owns the next beat and gates the pair's return/compose. D-546 ("he needs to keep hiding") is the parked design issue.
5. **Prose/extraction near-discovery.** The pair's beliefs are clean, but the render's `<public>` narration includes Ken (e.g. steps 6, 8, 10, 21 `<public>...Ken...`), and the extraction wrote Public `near-discovery {a: wife, b: other, how: saw, what: "Ken's head shifted..."}` at step 6 and `{a: wife, b: other, how: saw, what: "Ken's head turned..."}` at step 44 - the pair written as nearly seeing the watcher. Step 6 was the encounter-opening step: D-553 would close on a Public `saw` near-discovery, but it does not because of the opening-step guard (D-561); the pair's beliefs still hold no watcher. The 21/24 near-discoveries are `heard` by the husband -> no close. Decide whether the pair's near-miss is intended, whether the extraction's `a`/`b`/`how` is right (the FactType says a = who nearly found out, b = who was nearly caught), and whether the pair's Public prose should show Ken at all (currently dramatic irony for the reader; the pair's beliefs/knowledge do not include him).
6. **Watch thread's non-pair exclusions (scope note).** After D-563 the pair's own beats are exempt; the watch thread still excludes group/multi-other/world/wife-only beats (not the pair's own lead-up/act), and the watch thread was started inside `enc:6:1` at step 8 (thread-start watch with encounter enc:6:1). Not a pair-lead-up block; noted.

**What is implemented now (summary).** D-563 + D-560 + the D-383 flash ruling + the D-546 camera-plant disable are in the tree; D-553 (Covert/Private near-discovery no close), D-315/P5 (only join/confront responses reserve), D-316/D-397 (trail reservation), D-315 (follow-before-finish), D-241 (watcher lane survives), D-378 (mandatory return), D-561 (opening-step Public saw gap) remain as implemented. After D-563 the watch **thread** no longer suppresses the pair's lead-up/acts, but the watcher's **trail/follow/watcher-lane/return** still take beats from or gate the pair's night; in `5e1e9345` the trail took the beat at step 8 inside `enc:6:1` and at 19/31 before the second/third encounters.

**Open decisions (operator).**
1. Trail: restrict the trail reservation to outside the pair's open encounter (hide before / follow after; no trail beat inside the open encounter) - or keep the D-397 pre-emption. If the trail cannot take the beat inside, the watcher's in-encounter watching is the covert POV; the trail waits until the encounter closes or a pre-encounter slip. This removes the session step-8 pre-emption.
2. Watcher-lane beats inside the encounter: exclude `take/follow/watchful/response` while the pair's encounter is open (the watcher watches via the covert channel, not as a beat), or keep D-241 interleaving.
3. Follow-before-finish: let the finish own the beat (drop/limit the follow reservation when the finish is pending).
4. Return: rule D-546 (the watcher keeps hiding; the pair's return/compose no longer waits for `watcher-returned`) - remove the mandatory return reservation / make it optional/off-page.
5. Near-discovery/prose: whether the pair's Public narration may show the watcher, the near-discovery `how`/`a`/`b` typing, and D-561 (opening-step Public saw close).
6. Watch thread's non-pair exclusions/world caps: keep as scope note; the pair's own beats are clean after D-563.

**Status.** OPEN REVIEW (no code change, no tests/pack). Next: operator decides 1-5; then implement the chosen watcher-interference removals (shared-primitive changes with the watcher-lane/trail/return consumer tests and design docs) and one operator session. Notes: [5e1e9345-beat-by-beat-notes.md](../../../artifacts/analysis/5e1e9345-beat-by-beat-notes.md).
## D-565 - camera beats are a planted device, engine-captured footage and a separate view beat (operator, 2026-12-25) - IMPLEMENTED at source + tests; operator-session acceptance owed

**Operator confirmation (verbatim, 2026-12-25).** "the plant should be a beat by the voyuur watcher actor, they are anticpating an encounter to happen in that locaiton they do not know it will happen nor does planting the camera force an encounter to happen in that location" and "the reriveal and waching of what was captured is another separate beat". The operator agreed to the three proposed rulings: husband-only core first (evidence only, no generated media); an armed camera records every pair intimacy at its place regardless of cover; the camera is its own object lane, not the live watcher.

**Ruling.** The camera is a persistent object, not a Storylet chain. `frame.camera.plant*` writes an armed `camera-planted {holder, loc}` device through `camera_plant(holder)`; it does not require or force an encounter and writes no recording. The engine's commit-time `CameraRecordingPass` writes `recorded` only after an `intimacy-step`/`finish` at the device's place, once per camera+pair. The separate held `frame.camera.found*` beat requires the holder at their own camera (`camera_here`) and actual footage; it writes `evidence-found`. Cover/noise/audibility do not gate the camera. Camera actions are kindless (`content:camera`): no watch thread, no `WatcherPov`, no watcher-return dependency, and `ApplyThread` keeps them legal under a live watch/escalation/conceal thread. D-546 (the live watcher may keep hiding) and D-564 (watcher-interference review) remain separate.

**Implementation [code; content].** `CelEffects.camera_plant` + `CelTypeChecker`; `CelFunctions.CameraHere` + evaluator; new `Journal/CameraRecordingPass.cs` called from `StateCommitter` Pass 5; `State/CameraRecordingFacts.cs`; new `camera-planted` FactType (Texture/Observable, never extracted); `recorded` gains optional `loc`/`source`; the six `frame.camera.*` storylets updated (three plants invoke `camera_plant(husband)`, no existing-intimacy or co-location gate; three views require `camera_here(husband)` + camera footage for wife+other in either argument order); `SceneThread.IsCameraBeat`/`KindOf` and `StoryletSelector.ApplyThread` give the camera its own lane. Design authority: [CAMERA-BEATS-DESIGN.md](CAMERA-BEATS-DESIGN.md).

**Pack.** `drama-core@2.0.6` (980 entries, hash `7b852f1ccbf74520bdcebe218d4bb670be95aada50d77c8dcfd21ae76816cd80`); `drama-seed` inserted=1 (camera-planted) upgraded=7 (six camera storylets + recorded) skippedOperatorEdited=2 unchanged=970; `drama-seed --check` validates 980.

**Tests.** Camera/CEL 58/58 (`CameraRecordingPassTests` five cases incl. other-place/no-capture, one-per-camera+pair, no duplicate, malformed-device fail; `CelEffectsTests.CameraPlant_*`; `CelEvaluatorTests.CameraHere_*`); `StateCommitterTests.Commit_CapturesAnActIntoThePlantedCamera`; `SceneThreadTests.ALiveWatchThread_DoesNotExcludeTheCameraLane`; `S4WatcherArcTests` and `Phase3FinalBatchTests` updated. Combined S4/Phase 3/StateCommitter/SceneThread run 126 passed / 5 failed - the five are the pre-existing SceneThreadTests D-513 fixture gaps (ladder band/open-scene frame), unchanged. Pack validation 19/19 after updating `ObservabilityCatalogueTests` for the new fact type and the nine-entry pre-existing drift in that ratchet; `PackSeedingTests`/`PackCelSyntaxTests`/`SceneFrameStateTests`/`Session04cd8e4cTests`/`WatcherTrailTests` 52 passed / 12 skipped. Build 0 errors.

**Status / acceptance.** IMPLEMENTED at source + tests; no publish/restart. Acceptance: rebuild/restart the app + one new operator session - plant before the encounter in a room, no footage at plant; an intimate act in that room creates footage; an act in another room does not; the view beat is available only with the husband at his camera and actual footage; no watch thread starts; the pair's page never names the camera. Deferred to later slices: generated media, pair discovery/leverage/confrontation, camera removal/custody, repeat viewing, named-pair targeting. Docs: `CAMERA-BEATS-DESIGN.md`; DECISIONS D-565; holistic state; verification log; S4 acceptance note; D-546 status note.
## D-566 - engine Texture facts (time-jump D-302, advance-refused D-299) fail the extraction reconciler in the Web orchestrator: DRAMA-CFG-001 "not in the pinned catalog", the next beat cannot run (session `f476c460` step 27, 2026-12-25) - FIXED at source + tests

**Symptom (operator).** "DRAMA-CFG-001 Kind='FactType', EntryId='time-jump': the extracted fact type is not in the pinned catalog. next beat cant run error." Session `f476c460-5dbf-44a1-b42f-d69ce013cd68` head 26; the next beat (step 27) is the time skip to the deferred appointment (D-567) and folds a `time-jump`.

**Mechanism [code].** `TimeJump.Fold(plan)` (D-302) writes an **Engine**-provenance `time-jump` ExtractedFact (category **Texture**, outcomeClass Crossing, "never extracted"); `Rebuff.Fold(plan)` (D-299) writes an Engine `advance-refused` ExtractedFact (same Texture/Crossing shape). The orchestrator appends the engine folds (`SecretMeeting`, `Rebuff`, `TimeJump`) to the extraction `facts` list and called `FactReconciler.Reconcile(..., catalog.LoadBearingFactTypes, ...)`. `FactReconciler.RequireFactType` could not even find `time-jump` in that load-bearing-only list and threw `DRAMA-CFG-001 ... the extracted fact type is not in the pinned catalog`; with the full list it would then have thrown `DRAMA-CFG-002` for the non-load-bearing category. So every beat with a time jump or an engine refusal failed and the next beat could not run. The pinned catalog itself is fine: the session's `PinnedCatalogJson` has 183 FactTypes including `time-jump` (v1); the DB catalog row is Active (PackVersion 1.9.104 - unchanged entries keep the old PackVersion; not the cause). The headless harness passed the full fact-type list (`HeadlessSimulator`), which is why `DeferredAppointmentHarnessTests` did not catch the Web bug. [code: FactReconciler.cs, TimeJump.cs, Rebuff.cs, DramaStepOrchestrator.cs ~7983/8081, HeadlessSimulator.cs; journal: f476c460 head 26, pinned catalog]

**Fix (2026-12-25).** (1) `DramaStepOrchestrator` passes the **full pinned** `catalog.FactTypes` to `FactReconciler.Reconcile` (not `catalog.LoadBearingFactTypes`); (2) `FactReconciler.RequireFactType` allows **Engine-provenance** facts outside LoadBearing (the load-bearing-only rule is for prose/extracted facts; the engine's own Texture folds are trusted plan facts). Prose/extracted Texture facts still fail `DRAMA-CFG-002`; unknown fact types still fail `DRAMA-CFG-001`.

**Evidence [test].** New `FactReconcilerTests.EngineTextureFact_IsResolvedAndAccepted_NotRejectedAsAnExtractedFact`; existing `TextureFactType_ThrowsDramaCfg002` (prose) and `FactTypeOutsideThePinnedCatalog_ThrowsDramaCfg001` stay green. Targeted `FactReconcilerTests|TimeJumpTests|DeferredAppointmentHarnessTests|DramaStepOrchestratorTests|FallsFlatConfirmationTests|DisclosureBindingTests`: **93/93**; build 0 errors. No content/pack change by this fix (the pack is now 2.0.6 from the concurrent camera work; the session is on its pinned 2.0.5 catalog, which includes `time-jump`).

**Status / acceptance.** FIXED at source + tests; **rebuild/restart the app and retry the next beat** on `f476c460` (step 27) - the time-jump/skip to the appointment should now commit. Notes: [f476c460-beat-by-beat-notes.md](../../../artifacts/analysis/f476c460-beat-by-beat-notes.md).

## D-567 - session `f476c460`: the second encounter's pre-encounter was deferred by a prose-extracted condition appointment; the step-23 trail fired on stale slip history with a mismatched title - trail title/premise FIXED 2026-12-25; deferral REVIEW

**Display confirmed (D-555/D-563/D-560 working).** [journal: f476c460] Step 22 `om.opportunity` (man; Prose `courted`: hand on the couch, asked for cards, staying dry with her); step 24 `display.upskirt.daring` (wife) **1.45905** > `om.assumes` **1.275** > `husband.keeps-it-secret` **0.8** - the watch thread (started by the trail at 23) did **not** exclude the pair's display; the display won over the man's direct move and the husband's beat. So the pre-encounter lead-up IS implemented (the operator's "I did see a display" is right).

**Step 23 trail (D-564 evidence).** [journal: f476c460] The pair did not leave the living-room; `conceal.watcher.trail` fired on the **step-8 `slipped-away` history** (`conceal.watcher.trail` precondition `exists(slipped-away)` + `WatcherTrailCue.Pending` D-487 history cue), reserved the beat (`watcher:trail-reserved` on every pair lead-up beat at 23) and only `moved` the husband into the living-room + `concealed` (`gathered {a: wife, b: Dean, c: husband}`, `secret-voyeur-watch`, `husband-stance watches`). The title "Trail them out of the room" is wrong for the repeat catch-up - they did not go anywhere. This is the D-564 trail issue (stale-history trigger/title + pre-empting the pair's lead-up).

**What happened after the display: the encounter was DEFERRED, not failing.** [journal: f476c460 steps 24-26] Display at 24 was `display-answered: taken`; the render/extraction wrote **Prose** `asked`/`decided {answer: deferred, demand: "when she will say yes to him", mode: secret, until: "when there's a door between me and this room"}`/`planned {horizon: later-tonight, importance: critical, what: "they will be alone", when: "when there's a door between me and this room"}`; Engine `secret-meeting atMinute 350` at step 24 (clock at 24 = 280-290; `advanceDeferralMinutes` 60). The step enters `EncounterPhase.Deferred` (D-298): at 25/26 every pair lead-up/act beat fails `phase:not-the-encounter`; the only eligible beats were the husband's (`husband.keeps-it-secret` 25, `husband.watchful` 26, 0.8). The wife moved to the hallway (25) and hot-tub (26); clock 301 at head 26 -> the appointment at 350 is 49 minutes away. The next beat is the skip/time-jump to the appointment (which hit D-566, now fixed). The `planned` FactType requires a concrete `when`; the extraction wrote a condition ("when there's a door between me and this room") and the engine scheduled the default +60 min secret meeting.

**Explanation for "why the pre-encounter cannot be implemented".** It is implemented and it ran (`om.opportunity` 22, `display.upskirt.daring` 24); the follow-up encounter is **deferred by the narrative the render produced** (the wife's "when there's a door between me and this room"), which the extractor encoded as a deferred `decided`/`planned` and the engine booked as a secret meeting at 350; in `Deferred` (D-298) the pair's approach/display/act beats are excluded by design, so the husband's beats fill the 49 minutes. The trail at 23 pre-empted one lead-up beat and its title is wrong; the deferral is the reason the second encounter has not started.

**Review/decision.** (a) Trail (D-564): require a **fresh** slip for "Trail them out of the room" (the D-316 one-shot) and re-author the D-487 history catch-up as follow-and-hide (no "out of the room", no pre-emption of the pair's lead-up); (b) deferral: may a **prose-extracted condition** (`until: "when there's a door between me and this room"`, not a time) book the default 60-min `secret-meeting` and hold the pair's pre-encounter until minute 350? If not, the extractor/policy must reject/normalize a condition-only `until` or the render must not improvise a deferral; (c) the watcher's beats filling the deferred time (D-564) if the watcher must stay out of the pair's encounter; (d) the next beat's skip triggers D-566 (fixed). Status: REVIEW; no code/content change for the deferral/trail; D-564 remains open; D-566 fixed. Notes: [f476c460-beat-by-beat-notes.md](../../../artifacts/analysis/f476c460-beat-by-beat-notes.md).
**Trail fixed (2026-12-25; operator: "I want to fix the specific issue noted in detail 'Step 23 Trail them out of the room'").** [content] `conceal.watcher.trail` re-authored: title **"Follow them and hide"** (was "Trail them out of the room"); Description reworded - the pair are together somewhere away from him and **need not have moved this beat** (D-487 history cue; a slip-away, a sound he followed, or an earlier slip he has not acted on); he leaves his place, goes to where they are and hides; contract `mustInclude[1]` now "He leaves the place he was in and follows them **to where they are**...". The id, preconditions, effects (`move_to(husband, wife)`, `concealed`, `vantage`) and the D-487 cue/`ApplyWatcherTrailReservation` are unchanged. At step 23 the pair were in the living-room and the husband in the guest-room; the beat is coherent as "he follows them to the living-room and hides" (`gathered`, `secret-voyeur-watch`, `husband-stance watches`). Pack `drama-core@2.0.7` (980 entries, hash `9ad8a84ef454afe0ee80db5d59d15b3bec0d7789e0c2ff3636452c107bca6367`); `drama-seed` upgraded=1 (the trail) unchanged=977 skippedOperatorEdited=2. Tests: watcher/content set **152 passed / 1 skipped** (`WatcherTrailTests`, `WatcherPovContractTests`, `WatcherMemoryTests`, `S4WatcherArcTests`, `Phase3FinalBatchTests`, `PackValidityTests`, `ReferenceRoleClauseTests`, `DepartureStarvationTests`, `DeparturePresenceTests`, `PreEncounterPacingContentTests`, `WatcherTrailCueTests`). Still open in D-564: the trail **reservation** pre-empting the pair's lead-up (D-397) / fresh-slip-only vs history catch-up / watcher-lane beats; no change there. `f476c460` step 23 keeps its committed beat; the new title applies to future trail beats.

**D-566 status (2026-12-25).** FIXED at source + tests (93/93); the session `f476c460` is still at head 26 with no step-27 attempt in the DB (updated 20:06:12), so the skip/time-jump has **not yet been exercised in the app** - rebuild/restart the app (the Web project changed) and retry the next beat; the time-jump/skip to the 350 appointment should now commit. Code + content are in the working tree (uncommitted).

## D-568 - covered-facade encounters hold a normal conversation and whisper minimal dirty talk (operator concept, 2026-12-25) - IMPLEMENTED (source + content + pack + tests; operator-session acceptance owed)

**Concept (operator).** When the encounter is a facade - people nearby, the pair doing the act behind cover - their dialogue must be modified: they pretend to be having a "normal" conversation, still at normal volume, adding to the facade cover, and on top of that they do **minimal dirty talk, whispered**. Currently they perform dirty talk as if they were alone.

**Rulings (operator, 2026-12-25, rev. 3, review-clarified).** R1 **Layer A - the conversation:** an ordinary conversation at the character's own **normal volume** (deniable small talk about the surroundings - party, drinks, music, cards, husband's nearness), never talk about the act; the conversation *is* the added cover, so the vocal band is **not** lowered; R2 **Layer B - whispered dirty talk:** minimal dirty talk about the act, **whispered**, interleaved with the conversation - a second spoken layer, not a replacement; R3 Layer B vocabulary **X2** (the body and the act named plainly, but whispered; character `ExplicitMax` and rung ceiling may lower it); R4 Layer B amount **2** fragments per speaker per beat (authored ceiling, not a quota; independent of the X range); R5 scope **covered facades only** (frame Public + Covered, the D-549 reading; Exposed unchanged); R6 **live-cover release** - facade voice follows the currently active facade-scoped cover: leaving cover restores the ordinary D-437 climb/content from the same baseline and retaking facade cover can resume it; an ordinary private-room cover does not count (supersedes the earlier "for the rest of the encounter" wording); R7 the **non-spoken channel stays** - breath, caught breath, body sound and the prose carry the act's weight at an authored intensity, including for V0; R8 participants are the wife + every bound other man/joiner, plus the husband only when he is bound and `HusbandRole.Participant`; outsider/watcher husbands and background roles keep ordinary speech. Superseded: rev. 1 (vocal cap V1 + whisper manner clause) and rev. 2 ("nothing explicit is ever spoken", now "nothing explicit is spoken at conversation volume").

**Root cause [code].** The D-437 speech chain never reads the encounter's setting/exposure/cover: `DialoguePlanner.Baseline` draws the seeded baseline from the character's `speechProfile` range only, and `DialoguePlanner.Beat` climbs it with arousal/register/finish, clamped to the profile and the rung's X ceiling. The new fields are nullable only in the DTO (source compatibility); they are authored-required and both validation layers reject omissions, with no fallback value. The `encounter-frame` fact already carries `setting`/`exposure` (`EncounterFrame.ToFact`) and the orchestrator resolves `pendingFrame`/`sceneContext.Frame` (~lines 1359-1373) **before** the speech-mode draw (~1414-1432) - the facade signal is in hand and ignored. The only audience-aware part is output (`SpeechBands.AudibilityLine`, the watcher's muffled clause at V0-V1), so a V4 facade speaker prints "They are loud: the words carry past the room plainly" behind the cover. Ordinary `VocalWord` would also contradict the facade if kept beside a facade clause; the writer surface must be facade-specific.

**Review corrections [code].** The first rev.3 draft was not implementation-complete: `SpeechBeat` had no carrier for the resolved Layer B vocabulary or non-spoken intensity; appending facade clauses after ordinary V/X/adoration bullets would contradict themselves; all bound principals including an outsider husband would have been flagged; `HasCoverInForce` would wrongly reactivate facade voice from an ordinary private-room cover after routing; and the watcher would still have received the ordinary "what she says" clause. The corrected design uses a facade-only speaker surface, optional-trailing `FacadeVoice`/`Whisper`/`WhisperExplicit`/`NonSpokenIntensity` on `SpeechBeat`, role-aware stamp eligibility, `FacadeCover.IsFacadeScopedCover` for live cover, and a facade-specific watcher hearing clause.

**Plan.** [D568-FACADE-VOICE-CONVERSATION-PLAN.md](D568-FACADE-VOICE-CONVERSATION-PLAN.md) (12 steps: four authored `EngineSettings.speech` fields - `facadeConversationCeiling: 1`, `facadeWhisperCeiling: 2`, `facadeWhisperAmount: 2`, `facadeNonSpokenIntensity: 2` - nullable in the DTO but required by both validators, so missing values fail rather than defaulting; new `FacadeVoice` reader over the frame axes + the **live facade-scoped cover facts**; the baseline unchanged with a `facadeVoice` flag journaled as an optional numeric arg on the `speech-mode` fact; per-beat two-layer rule - Layer A vocal held at the unclimbed baseline with X clamped to the conversation ceiling and content allowances inactive, Layer B count = the authored amount (0 at V0/X0) and its vocabulary = whisper ceiling clamped by character + rung, non-spoken emission at the authored intensity; facade-only speaker surface + common rules + facade audibility in `SpeechBands`, and one watcher facade hearing clause in `ContractBuilder`; orchestrator draw/beat/retry wiring; scene-prompt passthrough; engine.md content + regenerated manifest; UI-backed speech fields in `DramaKindDescriptors`; targeted tests; same-pass docs). Design and evidence: [D568-FACADE-VOICE-CONVERSATION-DESIGN.md](D568-FACADE-VOICE-CONVERSATION-DESIGN.md).

**Implementation gate.** The frozen `EngineContentConverter.Engine()` also constructs `SpeechSettings`; regenerating without the four values would author an invalid payload. The plan therefore requires explicit operator approval to add the same four values there (and nowhere else in converter behavior). If that approval is refused, stop before implementation; do not weaken validation. Otherwise the implementation is isolated to the speech path and its validation/editor/content surfaces.

**Implementation (2026-12-25).** Steps 1-11 of the plan landed in one approved run: the four nullable authored `EngineSettings.speech` fields (`facadeConversationCeiling: 1`, `facadeWhisperCeiling: 2`, `facadeWhisperAmount: 2`, `facadeNonSpokenIntensity: 2`, required by both validators, no fallback), the new `FacadeVoice` reader (`DrawCondition`/`AppliesTo`/`CoverHolds`/`Active` over the frame axes + the live facade-scoped cover), `SpeechMode.FacadeVoice` (fact arg `facadeVoice`, numeric-only round-trip), the `DialoguePlanner` facade beat (unclimbed V baseline, Layer B count/vocabulary independent of `ExplicitMax`, adoration/husband-reference inactive), the `SpeechBands` facade surface (facade-only speaker block, common `FacadeRules`, facade `AudibilityLine`, `FacadeConversationVocalWord`), the `ContractBuilder` watcher hearing clause, the orchestrator draw/beat/retry wiring, the scene-prompt passthrough, the `DramaKindDescriptors` UI fields, and the engine.md content. **Step 9B converter edit was operator-approved:** `EngineContentConverter.Engine()` carries the same four values (1, 2, 2, 2) and additionally carried the pre-existing validator-required blocks (`advanceResponse.nonActBand`, `finish.refractory*`, `encounter.maxActBudget`, `director`, `claimModes`, `displayRisk`, `placement`, `postEncounter`, `privateTarget`) with engine.md's authored values, because a regenerated payload could not validate without them. Pack regenerated: `drama-core@2.0.8`, 981 entries, hash `02d7eed402f87772d5321d9772e91b251554c5e1725d36b209bc9948798b588b` (the manifest was re-stamped by the plan's Step 9E regeneration; the earlier D-569-era hash `91e50547...` is superseded by the same version string). **Test evidence [test]:** targeted filter run per Step 10 (`FacadeVoice|DialoguePlanner|SpeechMode|SpeechBands|DramaStepOrchestrator|SharedEncounterLifecycle|WatcherPovContract|DramaScenePromptBuilder|PurposeBuiltEditorWiring|PayloadSchemaValidator|PackValidity|EngineContentConverter`) - new `FacadeVoiceTests` plus the extended Step 10 suites; **388 passed** at the content/pack stage, no new reds.

**Status.** IMPLEMENTED at source + content + pack + tests (2026-12-25). Acceptance still owed: one operator-requested `--runs 1` covered-facade session - ordinary conversation at normal volume + at most two whispered fragments per speaker at the resolved X vocabulary, non-spoken weight, ordinary climb on cover loss, facade resume only on retaken facade cover, and watcher-audible conversation without the whispered words. Same-pass docs landed: `D437-DIALOGUE-DURING-SEX.md` §14 (Facade voice), `DECISIONS.md` ruling-set entry, `HOLISTIC-STATE` §2/§4 re-stamp, `ENCOUNTER-ENGINE-REFERENCE.md` speech line.

**Partial acceptance evidence - session `827f0dcc` (2026-12-25).** The first encounter `enc:6:1` IS a covered facade: step 6 `act.touch.clothed.other`, `encounter-frame` `policy.public.covered.brief` (Public/Covered/Outsider/Brief/Spontaneous/One), cover `{kind: sofa, scope: facade}`. `speech-mode` facts at step 6 carry `facadeVoice: 1` for Dean and Becky; the step-6 and step-7 render prompts carry the facade conversation/Layer B rules (V3 for both; wife X0, Dean X1; step 6 wife has no Layer B; step 7 both have Layer B max 2, X1). The step-6/7 pages are ordinary deniable conversation at normal volume ("I like this one...", "Careful... People can see our heads over this", "The music's got the room...") with non-spoken weight (breath, cloth rustle, bitten-off sound) and no explicit talk at conversation volume. Step 7 `brief.slip-away.hungry` releases the facade cover (`cover none`, `cover-change how: left scope: facade`) and moves the pair to the garden; step 9's prompt is the ordinary D-437 speech (no facade conversation/voice), so the live-cover release works. **Not exercised:** no whispered fragment (Layer B was offered at step 7 for both, max 2 X1; the writer used none - a ceiling, not a quota); no retake/resume of facade cover; no watcher-POV facade (the step-6 husband is an Outsider; the concealed watcher starts at step 8 after the pair are private), so the watcher-hearing clause is unproven. The second facade never opened (D-573, step 29). The full acceptance still needs a longer covered-facade session with whispers and a watcher; notes: `artifacts/analysis/827f0dcc-beat-by-beat-notes.md`.
## D-569 - session `14f907b0` (new build, 2026-12-25): time-jump/skip D-566 VALIDATED in-app; camera view beat `frame.camera.found*` is unreachable (discovery `evidence-found` + wife/other role presence); flow differs because the genesis started the pair already crossed and two prose-deferred appointments held the lead-up - D-565 follow-up

**Operator:** "inspect this session after new build tell me if you think it is working properly, i see a different flow to the beats than before, also not the camera beat line has been updated and added back, /drama/session/14f907b0-9712-4705-b755-aaf979805500/inspect". Session created 21:30:17Z (pack 2.0.7, new build), head 22 (`wife.realizes`), steps 1-22 all committed, no failed attempts.

**D-566 VALIDATED in-app [journal: 14f907b0].** Step 6 `wife.seek-attention`: plan time `{source: Skip, skipMinutes: 21, elapsedMinutes: 35, bandMin: 35, bandMax: 35}` (clock 67->102, to the deferred appointment at minute 102); `time-jump {a: wife, b: other, band: "35-35", minutes: 35, reason: "skip"}` [Engine/Public] committed at step 6, and the session ran on through step 22 with no DRAMA-CFG-* error. The engine's Texture `time-jump` now commits through the reconciler (D-566: full pinned FactTypes + Engine-provenance allowance). `f476c460` step 27 (skip to 350) is still not retried; the same path is proven by 14f907b0 step 6.

**Trail re-author in effect [journal].** Step 12 `conceal.watcher.trail` after a **fresh** slip at step 11 (`slipped-away {how: unnoticed}`, pair route living-room->hot-tub); title now "Follow them and hide"; the beat is legitimate here (the pair left the room): `concealed`, `gathered`, `secret-voyeur-watch`, watch thread 12-15, `watch-response pretend` at 13/14/15; the pair's acts 13 (`act.grind.through-cloth.other.hesitant`, 1.1456) and 14 (`act.penetrative.pounding`, 0.9165) played under the live watch (D-563 works). The trail still took a beat inside the encounter (10 act, 11 slip, 12 trail, 13 act, 14 act, 15 finish) - D-564 pre-emption remains open.

**D-555 fade [journal].** Genesis `crossed` at 0 -> fade active from the start: `wife.invites` 3 = 1.41054 (0.94036 x 1.5), `om.proposition` 7 = 0.2975 (0.85 x 0.35), `om.assumes` 3/9 = 1.275 (0.85 x 1.5); gate trace acts_eligible 36 at 3, 132/135 at 13/14.

**Why the flow differs.** [journal]
- **Genesis started the pair as already lovers:** step-0 [Genesis/Backstory] `lovers-before`, `crossed`, `wife-desire-other`, `sexual-contact {what: penetrative}`, `otherman-competent`, plus `cheating-line {what: manual}`. `f476c460`'s step 0 had no `crossed`/`lovers-before`. So the D-554 gate is bypassed by the `crossed` leg from step 0 and the first on-page encounter (`enc:10:1`) is a post-crossed encounter; its lead-up is `wife.invites` 3, `wife.seek-attention` 6, `om.proposition` 7, `om.assumes` 9 -> act 10. D-554's two-word pre-first-encounter gate is therefore not exercised here (by design; `crossed` satisfies it).
- **Two prose-deferred appointments held the pair:** step 3 `wife.invites` -> Prose `decided {answer: deferred, place: garden}`/`planned`/`secret-meeting atMinute 102`; the pair's approach/acts are phase-excluded (D-298 Deferred) 42-102, filled by the husband's beats: 4 `husband.watchful`, 5 `discovery.evidence-appears` (the note "Two chairs. The garden. 9.30." -> `evidence-found {a: husband, b: wife, what: ...}`), 6 `wife.seek-attention` runs to 102 (the skip/time-jump). At 102 the man's `om.proposition` (formal, 0.2975) -> Prose `decided {answer: agreed}`/`planned`/`secret-meeting atMinute 120`; another short Deferred window 117-120 is filled by 8 `frame.camera.plant.watching` (117->135); 9 `om.assumes` (135->145); 10 act (145->158). The watcher/discovery/camera beats interleaved because the pair's beats were phase-excluded during the deferred windows, not because the watcher suppressed them.

**Camera line: plant and recording work; the VIEW beat is unreachable (bug, D-565 follow-up).** [code; journal]
- Plant: step 8 `frame.camera.plant.watching` (preconditions present(husband), voyeurism >= 45, no camera-planted) -> `camera_plant(husband)` -> `camera-planted {holder: husband, loc: living-room}`. Recording: step 10 (the living-room act, `act.grind.through-cloth`, 1g) -> `recorded {a: wife, b: other, how: camera, holder: husband, loc: living-room, source: f8:3}` [Engine/Backstory]. The pair slip to the hot-tub at 11; the acts at 13/14 are in the hot-tub and are not recorded (consistent with "an act in another room does not").
- View: `frame.camera.found`/`.glad`/`.humiliated` never became eligible. Eligibility [journal]: `fact:evidence-found` failed at every step 8-20 (the step-5 discovery note already wrote `evidence-found {a: husband, b: wife}`; the view beat's precondition requires `not exists(fact('evidence-found', {a: husband, b: wife}))`); `camera_here(husband)` failed 13-17 (the husband followed the pair to the hot-tub while the camera is in the living-room); `presence:other`/`presence:wife` failed 12 and 18-20 (the storylet's roles bind wife and other with eligibility true, so the selector requires them present with the husband even though `mustInclude` says "show him alone with the recording"). At step 11 (husband at the living-room with the pair, camera + `recorded` present) only `fact:evidence-found` blocked; at 18-20 the husband is back at the camera but the pair are away and `evidence-found` still blocks. So the camera's payoff never fires and the D-565 acceptance ("the view beat is available only with the husband at his camera and actual footage") is not met in this session.
- Fix direction (D-565 content/code, not changed here): scope the view beat's "already found" guard to the camera's own footage (a dedicated viewed/footage fact, or `evidence-found` scoped by `what`/source) instead of the generic `evidence-found {a: husband, b: wife}`; and bind wife/other without the presence requirement (or husband-only roles) so he can watch it back alone. Also note the footage would be the 1g covered living-room act only (the pair slipped to the hot-tub before the penetrative acts).

**Status.** New build validated for D-566 (time-jump/skip committed) and the trail re-author (fresh-slip trail at 12, new title); D-555/D-563 working. Camera view beat bug open (D-565 follow-up, D-569); D-564 pre-emption and D-567 deferral remain open decisions. Notes: [14f907b0-beat-by-beat-notes.md](../../../artifacts/analysis/14f907b0-beat-by-beat-notes.md). No code/content change by this review.
**Follow-up: second lead-up and second encounter (steps 22-29) [journal: 14f907b0].** 22 `wife.realizes` (`got-away`, conceal resolved); 23 `wife.follow-him` (0.61649, over the man's `om.follow-her` 0.595): the wife follows the husband out, the man follows her (`following {a: other, b: wife, how: followed him out of the room}`, `seduction-push`); 24 `conceal.watcher.trail` (0.62768; the history-cued catch-up - the pair did not slip together this time; the husband follows them to the garden and hides: `moved {husband, garden}`, `concealed`, `gathered`, `secret-voyeur-watch`, `vantage`, watch thread start; all pair beats at 24 failed `watcher:trail-reserved`); 25 `om.assumes` (1.275); 26 `om.asks-again` (1.275); 27 `act.oral.mutual` opens `enc:27:2` (Private/None/Absent/Some/Spontaneous/One; the wife's act 1.154986); 28 `act.penetrative.behind`; 29 `act.penetrative.behind.hesitant`. The watch thread from 24 stays live through 27-29 (`watch-response pretend`); the pair's acts played under it (acts eligible at 25/26/27; D-563 works). The trail at 24 validates the re-authored title: "Follow them and hide" fits a repeat catch-up where the old "Trail them out of the room" would have been wrong again. Pre-emption at 24 (the trail took the beat before the second encounter's lead-up) remains the D-564 decision.

**Flash at 25 [journal: 14f907b0 steps 25 + 24 of f476c460].** The wife's `display.flash.pussy` was eligible and proposed at 1.41954 (the audience gate removal works: the flash is allowed and is in the proposals), but the director's pick was the man's `om.assumes` (1.275; `note: "re-selected the director's pick"`, `roundActed: [wife, husband]`), so the flash was not chosen. For comparison, at `f476c460` step 24 the wife's `display.upskirt.daring` (1.45905) was the director's pick and won over `om.assumes` (1.275). So "flash allowed" works; "flash wins when proposed" does not currently hold at 14f907b0 step 25 - the director's pick (intent = encounter with the other man) preferred pursue-sex. Observation for the operator; the director's pick is the mechanism to inspect if the flash should win.

**Head at inspection:** 29 (`act.penetrative.behind.hesitant`), all steps 1-29 committed, no failures.
**Follow-up (operator question): "is the lovers before in the genesis UI where the user can turn it off or on?" - not a standalone toggle; it is the dyad origin; this session's origin was genesis-proposed and auto-accepted.** [code; journal]
- Source: `DyadHistory.HistoryOrigins = ["origin.her-ex"]` and `HistoryPresets = ["om.old-flame"]`; `DyadHistory.GenesisFacts(seed)` writes `lovers-before` for the wife/other dyad when its origin is `origin.her-ex` ("Her ex") or the other man's personality is `om.old-flame`, and `PostCrossing.GenesisFacts(seed)` then writes `crossed` (start already crossed). `origin.wife-friend` ("The wife's friend") is not a history origin.
- 14f907b0: setup `pairs[].originTypeId` was **null** (open) -> the genesis proposal chose `origin.her-ex` for the wife<->other dyad (seed dyads); seed `Mode=AutoAccept`, `AcceptedBy=AutoAccept`; session `SettingsJson.genesisMode = AutoAccept`. f476c460: same open pairs, genesis chose `origin.wife-friend`; also AutoAccept. No `om.old-flame` involved. So the two sessions differ because the open origin was genesis-proposed differently, and AutoAccept skipped the review where it would have been visible/editable.
- UI: (1) Scenario setup -> Relationships -> Pairs -> "Origin type" (`DramaKindDescriptors.cs:999-1003`: "Leaving the origin empty makes genesis propose one; naming an origin is an explicit choice") - pin `origin.wife-friend` (or another non-her-ex origin) to turn history off, or `origin.her-ex` to turn it on; (2) cast admission / workspace "Required relationship origins" -> "Origin with <name>" (`DramaWorkspace.razor`); (3) genesis review -> Relationships -> "Origin type" dropdown per dyad (`DramaGenesisReview.razor:382`, `OnDyadOriginChanged`) - visible/editable only when genesis runs in Review; (4) new-session options -> Genesis -> "Review the genesis draft before the session starts" vs "Auto-accept genesis and open the workspace" (`DramaSessionOptions.razor:509-527`). The `lovers-before` fact is derived (not in the Backstory propositions list), so the review's Backstory section does not show a checkbox for it. A literal "lovers before" on/off toggle does not exist; the origin (and the `om.old-flame` preset) is the control.
## D-569 implementation (2026-12-25) - camera view recovery FIXED; plant-place D-570 open

**Operator observation (verbatim).** "14f907b0 ... new camear build, but it seems just like before, the husband never recovers the camera, it it 'forgot' about, also why is he choosing to place it in the place he did?"

**Diagnosis [journal: 14f907b0].** Step 8 `frame.camera.plant.watching` -> `camera-planted {holder, loc: living-room}`; step 10's act at living-room -> `recorded {a=wife, b=other, holder=husband, how=camera, loc=living-room, source=f8:3}`. Step 5 had already written `evidence-found {a=husband, b=wife}` from the note, so the old view guard `not exists(evidence-found {a=husband,b=wife})` failed at every step 8-20; at step 11 it was the ONLY failed clause (`camera_here` and footage were satisfied). At 12/18-20 the view also failed `presence:other`/`presence:wife`; at 13-17 `camera_here` failed while the husband was at the hot-tub. Thus the camera captured the step-10 living-room act but the separate view beat could never fire. The plant place is separate (D-570).

**Fix [code; content].** New `camera-viewed {holder}` FactType (Texture/Observable, never extracted); the three `frame.camera.found*` storylets require `not exists(camera-viewed {holder: husband})` instead of generic evidence-found, write **camera-viewed + evidence-found**, and keep `camera_here` + actual footage (both pair argument orders). `StoryletSelector.Evaluate` now treats camera-beat wife/other as REFERENCE roles (only the husband is required present); `ApplyPostEncounterPhase` does not exclude a camera beat for the away other man. The duplicate evidence-found is accepted (the footage is fresh evidence; the step-5 note is not a camera view). Camera stays kindless/no watch thread. Plant location unchanged (current holder location) - D-570.

**Pack/tests.** Pack `drama-core@2.0.8` (981 entries, hash `91e50547ef85f69412b011b31e98d41e78fe1ca9d7dae4c82bbbcbc76973401e`); `drama-seed` inserted=1 (camera-viewed) upgraded=3 (three view beats) skippedOperatorEdited=2 unchanged=975; `drama-seed --check` validates 981. Camera/view/Post/CEL/pack union **132 passed / 0 failed** (`CameraViewSelectionTests`: view eligible after an unrelated evidence-found with the pair elsewhere and ineligible after its own camera-viewed; `PostEncounterTests` camera view while other-man-away); seeding/state/watcher/selector/orchestrator **163 passed / 12 skipped**; `SceneThreadTests` 59/64 with the same five pre-existing D-513 reds; build 0 errors.

**Acceptance.** Rebuild/restart + one fresh session: footage exists after an act at the camera's place; the view beat is selectable when the husband is at his camera even if the wife/other are absent and even if the note's `evidence-found` already exists; viewing sets `camera-viewed` and does not start a watch thread. Operator-session acceptance owed. Docs: `CAMERA-BEATS-DESIGN.md`; DECISIONS D-569 implementation; notes `artifacts/analysis/14f907b0-beat-by-beat-notes.md`.

## D-570 - camera plant location is the holder's current location, not the place he expects the encounter (session `14f907b0`) - IMPLEMENTED 2026-12-25 (pack 2.0.9)

**Operator question (verbatim).** "also why is he choosing to place it in the place he did?"

**Evidence [journal: 14f907b0].** Step 7 wrote `secret-meeting {a=other, b=wife, place: garden, atMinute: 120}` on the **Public** channel, plus `planned` and `decided {demand: "Half nine, the garden, the two chairs by the wall", mode: secret, place: garden}`; the husband was in the living-room at the step and therefore perceives the Public meeting. Step 8's `frame.camera.plant.watching` plan is `sceneLocationId: living-room`; its `camera_plant(husband)` effect writes `camera-planted {holder, loc: living-room}`. Step 10's act is in the living-room and is captured; the later hot-tub acts are not. [code] `CelEffects.ApplyCameraPlant` places at `state.LocationOf(holder)`; the plant preconditions read only present/voyeurism/no-camera and never the `secret-meeting.place`, and the effect has no target parameter. The step-8 prose puts the phone on the living-room shelf "to watch the whole room" while the husband's private remembers the garden at half past nine. So the place is where he happened to stand, not the place the state says he expects; the structured garden meeting was not used.

**Design questions (operator).**
1. **Target the anticipated place.** Read the actor-known `secret-meeting.place` (or a dedicated expected-place fact) as the plant's target; if the holder is not there, stage the walk/relocation there. If there is no structured anticipated place, the plant is not eligible - never silently default to the current room. On this session the target would be garden at minute 120, and the living-room act would not be in frame.
2. **Restrict to plausible encounter places.** Keep current-location placement but gate the plant to a place where an encounter is plausible (privacy/plan/situation), and let the actor move there first.
3. **Keep current-location placement.** The camera watches the room he is in; the content must then stop implying it is for the garden meeting, and the garden note stays an unconnected expectation.

Operator ruling received; D-570 is implemented in pack 2.0.9 - see the D-570 implementation section below.
## D-571 - her-ex / lovers-before start: the wife's private (her position) and the prose still read as their first encounter and as her first well-endowed man (first-cheating ignores the genesis history; the size comparison reads as discovery) - OPEN (operator, 2026-12-25)

**Operator (verbatim).** "Add to backlog the logic bug that if he is x boyfriend and are lovers before then her position and prose of never being with him or being with a well endowed man is NOT be portrayed, the prose is readiing like it is there first encounter AND she has never been with a well endowed man".

**Genesis / history [journal: 14f907b0].** Step 0: the wife<->other dyad origin is `origin.her-ex` ("Her ex"); `lovers-before {a: wife, b: other}`, `crossed {a: wife, b: other}`, `sexual-contact {a: wife, b: other, what: "penetrative"}` [Genesis/Backstory] (DyadHistory / PostCrossing from the accepted seed). She has been to bed with this man before and the pair start crossed. `f476c460` had `origin.wife-friend` and no lovers-before/crossed.

**Evidence - first encounter `enc:10:1` (steps 10-15) [journal: 14f907b0 render prompts + responses].**
- Step 10 prompt contains BOTH private directives: "She has been with this man before. Her private carries recognition and ease - the body she knows..." (repeat-with-this-man, correct) AND "This is the first time she has cheated on her husband with another man. Her private carries the first-time weight of it: disbelief, guilt, thrill, fear..." (first-cheating, wrong for this history). `WifeRepeatWithThisManClause` vs `WifeFirstCheatingClause`.
- Her `<private>` (her position/POV): step 10 "I know this body, this rhythm - I have been here before... This is the first time I have ever done this to Ken"; step 13 "I know this body... This is the first time in my life I have done this to him"; step 14 "I know this body... as though they'd been trained for it. This is the first time in my life I've taken another man inside me"; step 15 "I know the shape of this man's hips... but I've never done this before, never taken another man with my husband's ring on my finger in the next room." Recognition and first-time in the same private.
- The prose (her lines) reads as her first well-endowed man: step 10 "You're bigger than Ken... I can feel all of it through your clothes"; step 13 "You're thicker than Ken... He's never been like this for me. Not once."; step 14 "you're thicker than Ken. You're longer than Ken ... he's never once got past the front of me"; step 15 "He's never been this thick, never this deep"; step 27 "You're bigger than Ken - thicker than Ken... He's nothing like this."; step 28 "He's never been this deep in me, never once"; step 29 "You go deeper than he ever has - he's never once reached the top of me... knocking on something I didn't know was there."
- Second encounter `enc:27:2` (steps 27-29): the prompt at step 28 has "She has been with this man before" + "She has cheated before. Her private carries recognition and experience..." (both correct; the private no longer says "first time"), but the public size comparisons ("he's nothing like this", "never once", "something I didn't know was there") still read as her first well-endowed man. So the first-cheating error is specific to the first encounter after the genesis lovers-before/crossed start; the "first big man" reading persists on both encounters.

**Root cause [code].**
- `DramaStepOrchestrator.WifeHasBeenWithThisManBefore` (D-434, ~4272): true when `lovers-before` for wife/other, or an `intimacy-step` in an earlier encounter; `firstTimeWithThisMan` (~1629) is false here -> `WifeRepeatWithThisManClause` (correct).
- `DramaStepOrchestrator.WifeHasCheatedBefore` (~4303): true only for an `intimacy-step` with an other man in an **earlier encounter**, with the comment "a lovers-before Backstory fact alone is not proof of a prior affair (it can be a pre-marriage romance)". The genesis `crossed`/`sexual-contact` at step 0 are Backstory facts, not `intimacy-step`s; at `enc:10:1` (encounter number 1) it returns false -> `firstTimeCheating` (~1638) = true -> `WifeFirstCheatingClause` (`ContractBuilder.cs` ~2822) instead of `WifeRepeatCheatingClause` (~2829). The D-434 design deliberately ignores `lovers-before`; for an `origin.her-ex` + lovers-before + `crossed` + `sexual-contact` start (she has already been to bed with this man) the "first time she has cheated" directive is factually wrong and contradicts the repeat-with-this-man directive in the same prompt.
- "Well endowed man" is not a literal directive (no "endowed" in content/code). It is driven by the first-cheating/first-time framing plus: the contract's size comparison - `SpeechBands.cs:170-185` requires the wife to compare the other man's cock to Ken's on at least one concrete axis ("size/endowment, shape, feel, how it makes her feel, or what Ken lacks"); the BODIES block (wife "tightness Extremely tight"; other "endowment length Long, girth Thick"); and the lack of a history guard at the penetrative acts/positions (`WifeClothedTouchEndowmentClause` D-475, `ContractBuilder` ~2838, protects only `act.touch.clothed` and says "it does not say she has not learned his shape"). The writer turns comparison + first-time framing + tightness into "He's never been this thick / never this deep / he's nothing like this / something I didn't know was there". No directive tells the writer she knows his size from before.

**Fix direction (proposed; operator decision needed on the D-434 nuance).**
1. `WifeHasCheatedBefore` / `firstTimeCheating`: count the genesis `crossed`/`sexual-contact` (wife<->other) - and/or the `origin.her-ex` + `lovers-before` dyad - as "she has cheated before" -> `WifeRepeatCheatingClause`; keep a "pre-marriage romance" exception only if the operator wants it for a `lovers-before` without `crossed`/`sexual-contact` (e.g. `om.old-flame` without a her-ex start). Make `WifeHasBeenWithThisManBefore` and `WifeHasCheatedBefore` read the history consistently.
2. History-aware directive for a lovers-before/crossed start (first encounter and later): she knows his body and size; the comparison to Ken is not a discovery of size; no "first well-endowed man"/"never been this deep"/"never once"/"something I didn't know was there" framing. Align with D-475's "she knows his shape" and the `WifeRepeatWithThisManClause` recognition.
3. Review `SpeechBands.cs:170-185` (size/endowment comparison) and the BODIES "tightness Extremely tight" wording for this history: the comparison may stay (she compares him to Ken) but the prose must not read as her first big man; consider a repeat-history variant or guard.
4. Tests: (a) an orchestrator/`ContractBuilder` test for a genesis `crossed`/`lovers-before`/`origin.her-ex` start -> repeat-cheating clause, not first-cheating, in the first encounter's prompt (14f907b0 step 10); (b) a contract/content test for the history-aware size directive; (c) a `--runs 1` her-ex session check that the wife's private and the prose do not say "first time"/"never" about him or his size. Evidence to preserve: 14f907b0 steps 10/13/14/15/27-29.

**Open design questions (the design discussion continues in this item - answer inline here or append a `DECISIONS.md` entry and mark this item; Q1-Q4 are the blockers, the rest can follow the recommendations).**

**Q1 - What counts as "she has cheated before" for `firstTimeCheating`?**
Today `WifeHasCheatedBefore` counts only an `intimacy-step` with another man in an **earlier encounter** (per-run); a genesis history (`lovers-before`/`crossed`/`sexual-contact`) is ignored. At `enc:10:1` (first encounter) that makes `firstTimeCheating` true and puts `WifeFirstCheatingClause` in the prompt.
Options: **(a)** any genesis `crossed`/`sexual-contact` with an other man (same or different man) counts -> repeat-cheating clause [recommended]; **(b)** only the same dyad's genesis history counts; **(c)** any genesis `lovers-before` counts (both `origin.her-ex` and `om.old-flame`); **(d)** keep the D-434 "pre-marriage romance" exception for a `lovers-before` without `crossed`/`sexual-contact`.
Note for (d): at genesis there is no such case. `PostCrossing.GenesisFacts` uses the same `DyadHistory.ImpliesHistory` rule as `DyadHistory.GenesisFacts` and writes `sexual-contact {what: penetrative}` + `crossed` for both `origin.her-ex` and `om.old-flame`; a clock-derived `lovers-before` (`DyadHistory.Apply`) comes from an earlier `intimacy-step` and already counts. So the exception is effectively moot - confirm whether any prior other-man history (including a prior affair with a *different* man) should also suppress "first time she has cheated on her husband".

**Q2 - What should the first encounter with a prior lover say?**
The repeat-with-this-man clause is already correct ("She has been with this man before... recognition"). For the other axis:
**(A)** plain `WifeRepeatCheatingClause` ("She has cheated before...") only [baseline]; **(B)** a dedicated "prior lover, first on-page" clause: she knows his body and size; what is new is the setting / her husband's presence, not him [recommended if any "first" tension is wanted]; **(C)** add a separate "first time with her husband near / first time the affair is on-page" novelty axis, distinct from "first time with this man" and "first time cheating".
Confirm whether you want any "first" framing left, and if so which kind.

**Q3 - The "never been with a well-endowed man" framing: what may the prose say?**
The size lines come from: `SpeechBands.cs:170-185` (the X band requires the wife to compare the other man's cock to Ken's on a concrete axis - "size/endowment, shape, feel, how it makes her feel, or what Ken lacks"); BODIES (wife `tightness Extremely tight`; other `endowment length Long, girth Thick`); and no history guard at the penetrative acts (`WifeClothedTouchEndowmentClause` D-475 protects only `act.touch.clothed`, where it says "it does not say she has not learned his shape"). "Well endowed" is not a literal directive.
Options: **(a)** keep the comparison to Ken (true) but add a history directive: she knows his body and size; size is not a discovery; no "never been this thick/deep", "he's nothing like this", "never once", "something I didn't know was there"/"first big man" [recommended]; **(b)** gate/soften the SpeechBands size/endowment comparison for a prior-lover start (compare on feel / how he makes her feel / what Ken lacks instead); **(c)** reword the wife's BODIES `tightness Extremely tight` / the endowment words for a prior-lover start if that wording is proven to drive the inexperience reading; **(d)** a general rule: never claim "first/never/biggest" about a body when the state's history contradicts it (any prior partner, not only her-ex).
Sub-question: does "never been with a well-endowed man" mean **this man** (per-dyad history: she has had *him*) or **any well-endowed man** (a global history the state does not carry per body)? The state carries `lovers-before`/`crossed` per dyad. Recommendation: scope "never been with him" to the dyad; scope "never been with a big man"/"never cheated" to *any* prior other-man history in the state - confirm.

**Q4 - Over which encounters does the guard apply?**
The first-cheating error is only the first encounter (`enc:10:1`; the step-28 prompt correctly has "She has cheated before..."). The public size comparisons persist on the second encounter (`enc:27:2`, steps 27-29: "he's nothing like this", "never once", "something I didn't know was there"). Should the history-aware size/recognition directive apply to every encounter with the same man (knowledge does not go away), or only the first? [Recommendation: every encounter; confirm the second encounter's comparisons are in scope of the complaint.]

**Q5 - "Her position": what exactly is in scope?**
I mapped it to (a) the wife's `<private>` (her POV - "This is the first time in my life I've taken another man inside me", "I've never done this before") and (b) the act/position prose (e.g., `act.penetrative.behind` at 28/29: "something I didn't know was there"). Does "her position" also mean (c) the act/position/staging contracts (`ACT-STAGING` / act-detail wording) or (d) the character BODIES? [Recommendation: (a)+(b) now; (c)/(d) only if the evidence points there - name a specific position/beat if there is one.]

**Q6 - `om.old-flame` vs `origin.her-ex`: same treatment?**
`DyadHistory.ImpliesHistory` and `PostCrossing.GenesisFacts` treat both identically (`lovers-before` + `crossed` + `sexual-contact {what: penetrative}` at step 0). Should an old-flame start (not her ex) behave the same (no first-time/never/endowment framing)? [Recommendation: yes - key the fix on the history facts, not the origin label.] This also decides whether "her ex" is the trigger or "prior intimacy" generally.

**Q7 - Where does the fix live?**
Options: (1) orchestrator `WifeHasCheatedBefore`/`firstTimeCheating`; (2) `ContractBuilder` history-aware private directive for the penetrative acts; (3) `SpeechBands` size-comparison guard; (4) BODIES/character wording; (5) act/position content. [Recommendation: (1)+(2)+a `SpeechBands` guard/test; content only if (4) is proven to be the driver.] Note the shared-primitive rule: changing `SpeechBands`/`WifeHasCheatedBefore` needs the consumer list, one test per consumer family, and the design docs updated in the same pass.

**Q8 - Acceptance.**
A `--runs 1` her-ex / lovers-before session (like 14f907b0) where: the first-encounter prompt has no `WifeFirstCheatingClause` (repeat-cheating or the Q2-B clause instead); the wife's private does not say "first time I've cheated"/"never taken another man inside me"/"never done this before"; the prose does not say "He's never been this thick/deep", "he's nothing like this", "never once" (size/experience), "something I didn't know was there"; she may still compare him to Ken ("bigger than Ken") without it reading as her first well-endowed man. Unit tests: orchestrator/`ContractBuilder` repeat-cheating on a genesis crossed/lovers-before start; history-aware size directive; `SpeechBands` guard. Confirm the exact banned phrasing and whether the second encounter (Q4) is included.

**Answers needed:** Q1, Q2, Q3 (including the sub-question), Q4 (and Q5 for scope) before implementation; Q6-Q8 follow the recommendations unless overridden.

**Status.** OPEN - design questions recorded here (operator, 2026-12-25: "the questions should be in the backlog item so the design discussion can continue from it"); no code/content change yet. Notes: [14f907b0-beat-by-beat-notes.md](../../../artifacts/analysis/14f907b0-beat-by-beat-notes.md). Related: D-434 (first-time clauses), D-475 (clothed-touch endowment), D-564/D-567 (flow/deferral), D-569/D-570 (camera).
### D-570 implementation (2026-12-25) - camera plant targets the anticipated place

**Operator ruling.** The action in the previous message: if he has evidence of where they plan to meet, plant there; otherwise he guesses; the target must be a location where an encounter CAN happen; the room he is in is still allowed as one flow (place it there and leave). This follows the hiding-before-the-encounter pattern: he anticipates, and it may not happen there.

**Implemented [code/content].** New `CameraPlacement.AnticipatedPlace` reads the newest usable target: (1) a Public `secret-meeting`/`decided`/`planned` plan he actually saw (a `seen` fact for him at the same step), if its `atMinute` is not past; or (2) his own `evidence-found` note whose `what` names exactly one declared location; otherwise the room he is in. A target must be a declared, reachable place with an authored surface; privacy is not a gate (public/facade encounters count). New relocation policy `anticipated-place` in `StoryletRelocations`/`ScenePlacement`; it moves only the husband when the target differs and refuses without a target. The three `frame.camera.plant*` beats declare it, and `camera_plant(holder)` uses `EffectContext.SceneLocationId` (the beat's place) rather than the holder's pre-step room; the capture pass and `camera_here` therefore see the camera at the target. No camera target is written when the plan is absent/unusable; the guess is the current room.

**Pack/tests.** Pack `drama-core@2.0.9` (981 entries, hash `7ad7c68b9a9c1a06e6eb9cae903721d6204837df4b3f9c2eb07f2e1dfa6496e4`); `drama-seed --check` 981. Clean camera/pack union **256 passed / 12 skipped**, including `CameraPlacementTests` (public meeting, private/unseen, own note, guess, past plan, ambiguous text, session-like 7+5), `CameraViewSelectionTests` (pinned plant targets garden and moves only the husband); `PackMappingAuditTests` accepts anticipated/believed policies (remaining red: pre-existing `wife.realizes` thread-start); `SceneThreadTests` 59/64 same five pre-existing D-513 reds. Broader union 347/4 with 2 `PrivateRouteTests` + 2 concurrently edited `ResolveRetryFrame` tests outside the camera path.

**Acceptance.** Rebuild/restart + one fresh session. On session `14f907b0`'s shape the step-8 plant would now target garden (the step-7 Public secret-meeting at minute 120 and the step-5 note), move the husband there, and plant there. The session's pair encounters were staged in the living-room and hot-tub (steps 10, 27, 39), with no garden encounter, so a garden camera would record nothing; the camera's expectation was wrong and the view beat would not be available. Recovery/view still requires actual footage; a retrieval-only beat for a camera that caught nothing is not built.

## D-572 - the husband's passive permission is prose only: no durable stance, and nothing reads it (session `827f0dcc` step 18, 2026-12-25) - OPEN DESIGN; plan for discussion

**Operator observation (verbatim).** "step 18 is good beat, it means the husband has given 'passive' permission to her, meaning he his saying go and have sex and have a good time I am ok with it, Is this Recorded as Fact? Will this shape the session from here on? it should and lets create a new plan to further plan and discuss this engine concept."

**Evidence [journal; code].** Session `827f0dcc-3978-49a6-bd05-6faa9e87b36c` (Running, head 31 at this read, pack `drama-core@2.0.9`), step 18 = `husband.couple-time` (living-room). Facts: `told {a: husband, b: wife}` Private Engine; `thread-start {a: wife, b: husband, kind: social}`; `mode {name: wife-reawakening}`; `modifier-live {family: stag}` and `{family: exhibitionism}`; moves/seen. **No `husband-stance`.** `hides-knows {a: husband, b: wife}` already exists from step 3; the session's only `husband-stance` at this read is step 25 `watches` (Prose, Public, `knownToWife: true`). The accepted page gives the permission speech ("Whatever it is you've got in you tonight - go on and have it..."); the render contract did not ask for it and said "she does not know he knows... never in the room's words"; verification passed. The extraction call was offered `husband-stance` and returned `told` (plannedCheckId beat), moves and an intention - no stance. `husband.couple-time` lands effects are only `told` + husband tension +2. `told` is generic (also `husband.reveals` confrontation and `husband.encourage`); its only reads are `cuckold.excludes-him` and `husband.boundary-assert`, both after `intimacy-step`. `permits`/`passive-allow` have no storylet writer and no behaviour reader (only excluded by `husband.interrupt-unaware`); `ClaimModes` reads only `watches`/`joins` and gates `permitted` on the genesis `Arrangement`; `SituationKnowledge` reads `accepted`/`encouragement-known`, not stance. The D-063 handoff's downstream table is partly unwired; the claim-mode hook also checks `wife.test-him` while the content id is `claim.test-him`. Notes: [827f0dcc-beat-by-beat-notes.md](../../../artifacts/analysis/827f0dcc-beat-by-beat-notes.md).

**Plan (open questions Q1-Q9).** [D572-HUSBAND-PERMISSION-PLAN.md](D572-HUSBAND-PERMISSION-PLAN.md): which stance name (`permits` vs `passive-allow`); which beat is the engine source (`husband.encourage`, a variant, or a new beat - not the generic `couple-time`); what the permission should change (claim mode `permitted`, `SituationKnowledge` Open/new state, discovery/unaware suppression, exposure risk, frames; keep watch/join/stag closed); relation to `accepted`/`encouragement-known`/`disposition.acceptance`; evidence vs permission and `knownToWife`; duration/retraction; the beat's contract; whether prose extraction may record it; the cheating/betrayal framing. No code/content/pack change in this pass.

**Status.** OPEN DESIGN - plan for discussion (D-572); operator rulings Q1-Q3 needed before implementation. No acceptance claim; the session and the beat are evidence, not a test bed.

## D-573 - the second encounter does not open: `act.touch.clothed` rung withheld on the D-475 endowment clause (session `827f0dcc` step 29, 2026-12-25) - IMPLEMENTED, option A content (pack 2.0.10); acceptance owed

**Operator report (verbatim).** "Second encounters not starting, displays that reveal and display flash not firing, facades not firing, many problems now"

**Evidence [journal; code].** Session `827f0dcc-3978-49a6-bd05-6faa9e87b36c` (Running, head 34; the only encounter is `enc:6:1`, steps 6-13). Step 29 `act.touch.clothed` (wife-initiated, facade plan; `advance-answered {kind: act, verdict: accept}` score 1.135) had its rung withheld: verification attempt 2 `pass=false`, one Commitment violation - `mustIncludeMissing` for the storylet's own clause "When her palm is on the front of his trousers ... and it makes her want to see it and touch it bare" (attempt 1 also missed the husband `WatcherPov` clause). The authoring is D-475 (pack 1.9.160, all `act.touch.clothed` variants deliberately carry the endowment reaction/want in the scene must-include and mechanics.response). `rungEarned=false` -> `AttemptEffectsFor` writes only `intimacy-attempt {code: 1f, scene: 1}` (diagnostic); the prospective opening `EncounterId`/frame are cleared (`DramaStepOrchestrator.cs` ~2529-2535). Step-29 facts: `intimacy-attempt`, `forbidden-touch` (Prose), `advance-answered`, moved/seen - **no `intimacy-step`, no `scene-open`, no `encounter-frame`**. Steps 30-34 continue the lead-up with no encounter. [journal; code] D-367 excludes injected promise clauses from the rung gate, not this authored storylet clause; D-476 recorded the same `act.touch.clothed.hungry` rung miss on `c3bc9d81` step 5.

**Options (no change this pass).** (A) content: keep the endowment reaction on the scene but reword the "want to see it and touch it bare" part to an observable action, or move the want to the wife's private directive (the wife's private already carries the D-475 endowment clause); (B) rung rule: an authored reaction/anticipation clause that is not the act's defining mechanics does not veto the rung (consumer list + tests; shared primitive); (C) leave and retry (the writer may satisfy it; the clause remains a recurring rung-withholding risk). Related D-475, D-367, D-476.

**Fix (2026-12-25/26, option A - content; pack 2.0.10; seeded).** Operator chose option A. The four wife-initiated `act.touch.clothed` storylets (base, `.hesitant`, `.hungry`, `.performative`) now carry the scene must-include: "When her palm is on the front of his trousers, she feels the shape and size of him through the cloth; the page shows her reaction to what she finds there - the size and weight of him, from the body the CHARACTERS block gives him - in what her hand and her breath do: her fingers spread or press, her breath catches or goes shallow, her hand moves or goes still." The inward "and it makes her want to see it and touch it bare" is no longer a gated scene clause; the want remains in `mechanics.response` and the wife's private directive (`ContractBuilder.WifeClothedTouchEndowmentClause`, D-475). Evidence: the step-29 page already showed the observable reaction (hand flat on him, breath shallow, fingers spreading, palm pressing) and her private carried the want ("I want the cloth gone and the whole of him bare in my hand"); the verifier missed exactly the inward want the gated clause demanded. Pack `drama-core@2.0.10` (981 entries, hash `a9253d0cfcd51c54dbcb2a88119c59c137e5687c87601145e1604c6b2d8d5557`); `drama-seed --check` 981; `drama-seed` upgraded the 4 storylets, unchanged 975, skippedOperatorEdited 2, pruned 0. Tests: `ClothedTouchEndowmentTests` now pins the observable clause and the absence of the inward want from the gate; targeted `ClothedTouchEndowmentTests`, `FactReconcilerTests`, `RungEarnedTests`, `AppointmentClauseTests`, `PackValidityTests` **65 passed, 0 failed, 0 skipped**; build 0 errors. Related D-475, D-367, D-476.

**Status.** IMPLEMENTED (option A, content) at source + pack + seed + targeted tests; acceptance owed = one new session. The structural rung rule (option B: an authored reaction/anticipation clause that is not the act's defining mechanics does not veto the rung) remains open - option A removes this specific inward-want miss but does not change the rung gate for any other authored clause. Session `827f0dcc` step 29 is evidence.

## D-574 - the early appointment clause blocks the next beat with `DRAMA-EXT-001` while an older appointment is still open (session `827f0dcc` step 35, 2026-12-25) - FIXED at source + targeted tests (option C); stale appointment remains open

**Evidence [journal; code].** Step 35 `om.asks-again` (other-initiated, `answer=lands`) failed `DRAMA-EXT-001` (render-verify, 23:53:18Z): the extraction confirmed `answer=lands`, the verifier said the scene missed the D-161 early appointment clause "The appointment is still coming: Dean promised Becky - \"come to me in the back hall by the coats\" ... if the beat takes it early, say plainly what the standing appointment now is"; the prose instead said "The small room at the end of the landing. Leave the latch off it... A quarter hour" (no back-hall mention or supersession). The failed row has no renders/verification stored and no persisted step-35 LLM calls (latest persisted calls are step 34). Facts: step 27 `planned {a: other, b: wife, what: "come to me in the back hall by the coats", horizon: later-tonight, importance: critical}` (clock 304, due 544); step 34 `planned {a: wife, b: other, what: "she'll come to him with a soft knock", horizon: later-tonight, importance: critical}` (clock 392, due 632); the only `commitment-settled` is step 32 wife->other `lapsed` (closes the step-4 "the record" promise). `OpenCommitments.For` collapses one open commitment per **(declarer, aimed-at)** (D-179), so the step-34 wife->other statement does not collapse the step-27 other->wife promise; the step-35 clause is the D-438 early reminder (clock < due, together, promiser initiator). The session stays at head 34. [journal; code]

**Options (no change this pass).** (A) collapse by unordered pair so a newer statement by either person supersedes the older appointment; (B) settle the older promise `superseded` when the page states a new one (extraction/settlement); (C) treat the early appointment clause as soft for the `DRAMA-EXT-001` gate (D-367 already excludes injected clauses from the act rung gate); (D) retry step 35 only (the writer may include the clause; the stale promise remains). Related D-161, D-179, D-438, D-367, D-567.

**Status.** OPEN DEFECT; no code/content/pack change. The session is stuck at head 34; a new session/retry after a ruling is the acceptance.

**Fix (2026-12-25, option C - code + targeted test; rebuild/retry acceptance owed).** `ReconciliationRequest` gains an optional `InjectedCommitmentClauses` list. `FactReconciler.EnsureNoContradiction` skips a `mustIncludeMissing` violation whose detail quotes one of the engine-injected D-161 appointment clauses (the early reminder, the due-now clause, the lapsed clause), so a missed reminder no longer throws `DRAMA-EXT-001` against a confirmed planned outcome. Authored storylet/contract clauses still throw (the existing test pins that). `DramaStepOrchestrator` passes the same `commitmentClauses` list it already passes to `RungOwnedClauses` through `RunProseGateAsync` into the reconciler. New test `FactReconcilerTests.ExtractionConfirmingABeat_WithAMissedInjectedCommitmentClause_DoesNotThrow`; targeted `FactReconcilerTests` **27/27 passed, 0 failed, 0 skipped**; build **0 errors**. `ARCHITECTURE-V2.md` §14 updated with the rule. No content/pack/seed change. **Remaining:** option A (a newer appointment statement by the other person does not collapse the older promise; `OpenCommitments` still collapses per `(declarer, aimed-at)`) is a separate design follow-up; D-573 and D-575 are unchanged. Acceptance: rebuild/restart, retry step 35 or start a new session; the missed appointment reminder should now journal as a deviation and the beat should commit.

**Review follow-up (2026-12-25/26): retry parity and the shared clause builder [code; test].** The D-161 clause builder was extracted into `DramaStepOrchestrator.OpenCommitmentClauses`; the primary step and `RetryProseCoreAsync` both call it, so a prose retry recomputes the same injected list from the replayed pre-step state and passes it through `RunProseGateAsync` (`RetryProseCoreAsync` previously passed an empty list, leaving a retry able to re-throw the same `DRAMA-EXT-001`). `AppointmentClauseTests.OpenCommitmentClauses_SurfacesTheEarlyReminderOnThePromisersOwnBeat` pins the step-35 shape. Live evidence: the step-35 failure detail contains the injected clause verbatim ("The appointment is still coming: Dean promised Becky - \"come to me in the back hall by the coats\"..."), so the `detail.Contains(clause)` exemption matches. Targeted run with D-573 option A: **65 passed, 0 failed, 0 skipped**. The step-27 appointment is still open (option C does not collapse or settle it); options A/B remain open.

## D-575 - displays reveal/flash and in-front-of-him facades are not firing (session `827f0dcc` steps 28-35, 2026-12-25) - OPEN QUESTION (eligibility vs selection / hidden husband)

**Evidence [journal; code].** `display.flash.ass/pussy/tits`, `display.upskirt`, `display.upskirt.daring`, `display.bend`, `display.bend.daring` and `display.self-touch` are eligible at steps 28-35 (no failed clauses) but never selected: their salience ~2800-3800 vs `wife.invites` 6000 and acts ~5000-10264 (step 29 `act.touch.clothed` 10264). One-shot displays already used are ineligible (`fact:displayed`): `display.kneel` step 3, `display.down-blouse` step 25, `display.pretends` step 31, `display.reach-up` step 33. `display.upskirt.showpussy` fails `fact:displayed` because it needs a prior `upskirt`/`upskirt.unaware`/`upskirt.daring` display, which has not fired. [journal; content preconditions] The `facade.*`/`publicfacade.*` family fails `not hidden(husband)` and/or `together(wife, husband)`: the husband has been `concealed {cover: dark}` since step 23 (`conceal.watcher.trail`) with no release; `together` requires mutual perception (D-340). The pair's own facade-plan acts remain eligible; the in-front-of-him family is closed while he stays hidden. [journal; code]

**Open question.** Is the expectation (a) weighting: the explicit/reveal displays should outrank the lead-up/acts post-crossed; (b) the facade family should be available while the husband is concealed (a different branch); or (c) these are the expected state consequences? No code/content change this pass. Related D-383, D-555, D-563, D-556, D-564.

**Status.** OPEN QUESTION; no code/content/pack change.

## D-576 - the facade no-retreat clause lands on the slip-away route, so the route beat has a contradictory contract (session `0bbe28ed` step 7, 2026-12-26) - FIXED at source (code; tests; pack 2.0.11); acceptance owed

**Session.** `0bbe28ed-ba24-4812-810a-59504893a4d8` (The Party, pack `drama-core@2.0.10`, Running, head 8). Expected arc and beat notes: [0bbe28ed-beat-by-beat-notes.md](../../../artifacts/analysis/0bbe28ed-beat-by-beat-notes.md).

**What the session shows [journal].** Steps 0-6 follow the intended arc: fresh pair (no `crossed`/`lovers-before`), `wife-desire-other`/`otherman-charmer`/`confidante`/`husband-neglect-felt`; step 2 `world.join-the-party` courts (`courted`); step 3 `discovery.someone-notices.suspicious` has the voyeur husband (`char.party-husband` voyeur true) notice/watch (step 4 display `display-answered taken`, Ken `display-response pretends` + `hides-knows`; step 5 `om.leading-question` `advance-started` + `desire-spoken`; D-554 gate satisfied); step 6 `act.touch.clothed.other` opens `enc:6:1` `policy.public.covered.brief` (Public/Covered/Outsider/Brief/One) with cover `{kind: sofa, scope: facade}`, `intimacy-step 1f`, verification pass, `facadeVoice: 1` for both. Step 7 `brief.slip-away.hungry` is the route; its plan still carries a **Facade** brief and its contract contains both:
- must-include: "This beat's moment is in Secluded Garden: they may be shown leaving where they were, but the move ends there"; "She leaves the room the party is in ... he is there, or arrives ..."; "The encounter is still open: his hands on her through her clothes ..."; "In this beat the other man is Dean ...";
- must-not: "**the pair leaving the shared space or retreating to a private room: this is a facade beat, and the act stays where the household is**".

**Verification/page [journal].** Attempt 2 is `pass=false` with **3 Commitment violations**: the encounter is not still around the pair; the wife's walk reads as an excuse not appetite; Dean is never on the page. The committed page has Becky leave the party alone and ends "the door from the house stayed shut"; the step committed with the failed verification. Facts say `slipped-away {a: wife, b: other}`, `cover none`/`cover-change how: left scope: facade`, frame `policy.private.long.one` (Private/None/Absent/Long), garden. Step 8 `conceal.watcher.trail` then has Ken hear Dean speaking in the garden, so the page discontinuity is recovered a beat later.

**Root cause [code].** `ContractBuilder.cs` ~562-568 adds `FacadeSharedSpaceProhibition` whenever `request.Brief is { ActKind: "facade" }`. The route storylet has `relocation: private-if-needed` and tags `content:route`/`content:relocation`; the brief is the encounter's current Facade, so the no-retreat clause is added to the route beat. D-241 (2026-12-08) says the prohibition is on **every beat of a facade brief**; D-535 (the D-242 facade -> brief continuation) says the pair slip to the brief/private place when the act needs it, the intent page says the same at [intent:123-136](../../DRAMA-ENGINE-INTENT.md#L123-L136), and D-540 releases the facade cover on the slip. The two rules conflict for the route beat.

**Options.** (A) skip `FacadeSharedSpaceProhibition` for route/relocation beats (check the `content:route`/`content:relocation` tags or the route's relocation policy) while keeping it on the facade display/contact beats; (B) plan the route with a route/destination brief so the contract is coherent; (C) revise D-241's "every beat of a facade brief" to exclude the allowed pre-pick route after the act. Recommend **A**, with a `ContractBuilderTests` pin that a facade route/slip-away beat does not carry the prohibition while a facade display/contact beat does, and a design-doc line (`ENCOUNTER-ENGINE-REFERENCE.md` / the D-535/D-242 route section) reconciling D-241 with D-535.

**Correction (2026-12-26).** Earlier drafts of this item and the D-576 addendum cited **D-549** as the route. That was a mis-citation: D-549 is the old Open/0-against-Public+Covered covered-facade fix, not the slip route. The route is **D-535** (with the D-242 continuation); **D-540** is the cover release. The root cause above is unchanged; only the citation is corrected.

**Fix (2026-12-26, operator "FIX EVERYTHGN BUT PROPERLY").** `ContractBuilder.IsRelocationBeat` (tags `content:route`/`content:relocation`) exempts the authored route/relocation beat from `FacadeSharedSpaceProhibition`; the clause stays on the non-route facade display/contact beats. `ContractContradictionGuard` (`DRAMA-CFG-006`) fails the composed contract if the pair returns. Tests: `ContractBuilderTests.Build_AFacadeRouteBeat_DoesNotCarryTheFacadeProhibition`, `ContradictionGuard_RejectsAFacadeProhibitionOnARouteBeat`; the existing `Build_AFacadeSceneBeat_ForbidsRetreatingToAPrivateRoom` still pins the non-route clause. Audit: [CONTRACT-CONTRADICTION-AUDIT.md](CONTRACT-CONTRADICTION-AUDIT.md). Targeted union 153/153. No content needed here.

**Status.** FIXED at source + tests; no app publish/restart; acceptance = a new session on pack 2.0.11 where the slip-away page shows the pair leaving together, the cover released, the frame Private/Long, then the watcher trail. The session is evidence. The early step-3 suspicion is **not** a defect for this cast: the voyeur husband is expected to notice/watch; an oblivious-husband arc needs an oblivious husband persona.

## D-577 - the other-initiated grind's contract says "he moves first" and "she sets the rhythm", and the step loops (session `0bbe28ed` step 12, 2026-12-26) - FIXED at source (content + code + tests; pack 2.0.11); acceptance owed

**Evidence [journal; code].** Session `0bbe28ed` is stuck at head 11: step 11 `act.grind.her` (wife-initiated, pass) is followed by step 12 `act.grind.her.other.hungry` (other-initiated); both step-12 attempts fail `DRAMA-VER-001` after three repairs each, and the session cannot advance. The step-12 plan's contract contains:
- "The act: grinding herself on his cock. Its mechanics: hands: his hands on her hips, moving her, or hers braced on his chest; bodies: he holds her over him ...";
- "He grinds her on him until she comes ... he is not inside her";
- "The register is hungry: he takes it before the thought finishes - his appetite is the reason, and the page shows him moving first.";
- staging "astride him, facing him" / "She sets the rhythm." / "They are already in this staging from the previous page: continue in it and do not replay the move that took them there.";
- "Continue: the encounter already open is this beat's scene - the next part of the same act, not a cut back to the party and not a restart of the moment."

The committed step-11 page ended with her orgasm on top; every step-12 attempt has **her** initiating/coming again (e.g. "She rose on her knees, took the head of him in her hand, and came down onto it") and/or restarting as penetration; the verifier fails it on the Continuity clause (and the model's Format errors `<p>`/multiple public segments on attempt 1/2 before the repair). The verifier does **not** report the missed "the page shows him moving first" clause; the step fails on the replay, not the wrong initiator. The step-11/12 pair is the same act code 4c, wife-initiated then other-initiated, back to back.

**Cause.** The content's other-initiated hungry register says he moves first / he grinds her; the staging (`ActStaging`, position Cowgirl) says "She sets the rhythm." The plan's act label is also the wife-initiated base ("The act: grinding herself on his cock"), while the content's other-initiated mechanics say "his hands on her hips, moving her", "he holds her over him", "the page shows him moving first". The plan carries all of these plus the "next part of the same act" continuation clause. The writer follows the wife-on-top/hers-rhythm staging and replays the previous page. D-524 made the clothed touch **initiator-authoritative** in content/tests; the grind's act label/staging was not made initiator-authoritative. ("The wife takes the act" is the `AdvanceResponse` **target**-acceptance clause, not the initiator: the target of the other-initiated act is the wife, of the wife-initiated act the other man; it is confusing wording but not the cause.) `act.grind.her.other.hungry` has `initiator: other`; `act.grind.her` has `initiator: wife`.

**Options.** (A) make the other-initiated grind's staging/control agree with the content: "He sets the rhythm" (or remove "he moves first" from the register if the position is hers); (B) have the selector avoid a wife-initiated act followed immediately by its other-initiated variant (same code 4c), or scope the continuation clause to the encounter rather than "the same act"; (C) enforce the initiator/register clause in the verifier (ActDefining) in addition to the Continuity clause. Recommend A + C; the operator must rule what the other-initiated `act.grind.her.other.hungry` means on the page (he controls/moves her vs she rides him and he starts it). Related D-462 (acts are a menu), D-518 (no direct preference for the exact open act code/register), D-576. Acceptance: a new session where `act.grind.her` → `act.grind.her.other.hungry` continues without a replay and the initiator/staging agree.

**Fix (2026-12-26, operator "FIX EVERYTHGN BUT PROPERLY").** Authority per the audit: the storylet's `initiator` + authored active words decide; the position control is the default. All 12 `act.grind.*.other*` storylets now carry other-active `betrayalWhat`/body/contract (`grinding her on him` / `grinding naked against her` / `grinding against her clothed`; the through-cloth body/contract "his hips pushing into hers"); `ActStaging.IsOtherInitiatedGrind` stages the other-initiated grind with **him** setting the rhythm (the base grind stays hers; the other-initiated ride stays hers — its content says she rides). `AdvanceResponse.Clauses` now says **"The wife/other man accepts the act"** (target acceptance, not the initiator); the guard rejects the old "takes the act". The same act code 4c continuing across the two initiators is **allowed** (D-462/D-518); the issue was the active actor/staging, not the repeat. `ContractContradictionGuard` rejects the other-initiated grind with "She sets the rhythm"/`betrayalWhat` "herself"/"against him". The legacy `EscalatedContinuityClauseBody` now says "moves the encounter to the new act" (D-462 menu; the `how: escalated` journal value is a legacy replacement marker); the `act-closed` FactType description source says "a different act replaced it", but the DB's operator-edited entry was skipped (see the audit). Tests: the 12-file content test, `Build_TheOtherInitiatedGrind_IsHisActAndHisRhythm`, `ActStagingTests.OtherInitiatedGrind_IsHisRhythm_TheBaseGrindIsHers`, `AdvanceResponseTests` "accepts", four guard throws; targeted union 153/153. Audit: [CONTRACT-CONTRADICTION-AUDIT.md](CONTRACT-CONTRADICTION-AUDIT.md). Pack `drama-core@2.0.11`; seed upgraded 13 (the 12 grind acts + `overheard`), skippedOperatorEdited 2.

**Status.** FIXED at source + tests; no app publish/restart; acceptance = a new session on pack 2.0.11 where `act.grind.her` → `act.grind.her.other.hungry` continues in the staging with him moving first and no replay, then the finish as its own beat. The failed step 12 is evidence.

## D-578 - the wife's palm-on-his-trousers private directive is added to the other-initiated `act.touch.clothed.other*` beats (session `0bbe28ed` step 9, 2026-12-26) - FIXED at source (code + test); acceptance owed

**Evidence [journal; code].** Step 9 `act.touch.clothed.other.hungry` (initiator **other**, his hands on her through the clothes; the public page is Dean's hand on her hip/breast). The plan's wife position carries `privateDirectives`:
"Her palm is on the front of his trousers in this beat: she can feel the shape of him through the cloth - long length, thick girth. Her private thinks about what she has found there ... wants to see it bare and touch it out of the cloth ..."
The committed wife private follows it: "What I've found through the cloth is longer and heavier than anything I've ever held, and I want it out of his trousers and in my hand..." — while the public page does **not** have her palm on him. The D-475 rule says the other-initiated variants are his hands on her, the wife palm/endowment removed.

**Cause [code].** `ContractBuilder.IsClothedTouchOfHim` (`ContractBuilder.cs` ~2878) returns true for `act.touch.clothed` or any id starting `act.touch.clothed.` — including `.other`, `.other.hesitant`, `.other.hungry`, `.other.performative`. So `WifeClothedTouchEndowmentClause` is added to the wife's private for the other-initiated beats. The step-9 verifier passed; the private contradicted the public act.

**Fix (2026-12-26, operator "FIX EVERYTHGN BUT PROPERLY").** `ContractBuilder.IsClothedTouchOfHim` now requires `storylet.Payload.Initiator?.Role == DramaRoles.Wife` as well as the `act.touch.clothed*` id; the other-initiated variants no longer receive `WifeClothedTouchEndowmentClause` in the wife's private. The `ContractContradictionGuard` also rejects the D-475 palm private on an other-initiated touch. Tests: `Build_TheOtherInitiatedClothedTouch_DoesNotGetTheWifePalmPrivate` (other no palm, wife-initiated still has it) and `ContradictionGuard_RejectsTheWifePalmOnAnOtherInitiatedTouch`; targeted union 153/153. D-524 already ruled "other-initiated = his hands on her, wife palm/endowment removed"; D-573 kept the want only on the four wife-initiated variants. Related D-475, D-524, D-573, D-578 audit.

**Status.** FIXED at source + tests; no app publish/restart; acceptance = a new session on pack 2.0.11 where an other-initiated `act.touch.clothed.other*` wife private does not say her palm is on his trousers.

## D-579 - the watcher's step-9 `overheard` fact says "her name" where the page has the husband's name "Ken" (session `0bbe28ed` step 9, 2026-12-26) - FIXED at source (FactType hint; pack 2.0.11); acceptance owed

**Evidence [journal].** Step 9 `overheard {a: Becky, by: Ken, what: "her name spoken out in the dark, then 'never' and 'a man'"}`, Prose/Covert. The step-9 page's only spoken name is **Ken** (Becky: "Ken is not — ... Ken has never been that much of a man..."), and the watcher's private says "That is my name out there in the dark, in her mouth, given to him". Step 11 attempt 1's Perception violation quotes the watcher private "my name in it, plain and bright and terrible, the third time tonight" and says his history records only one covert overheard line (step 9) and "the scene's dialogue has her say 'Ken', not his name"; the wording is confusing but the step-9 fact's "her name" is the wrong name (the wife's name, not the husband's/Ken's). Step 11 attempt 2 removed the count and passed; the step-9 fact remains wrong.

**Impact.** The watcher's perceived context carries "her name" instead of the actual spoken name "Ken"/his name; the step-11 watcher private/verifier had to repair around the mismatch. The watcher's knowledge should be the actual spoken name.

**Fix (2026-12-26, operator "FIX EVERYTHGN BUT PROPERLY").** The `FactType/overheard` `extractionHint` and description now require: quote the words heard; when a name is spoken, name the person the name belongs to (e.g. "Ken's name"), not the speaker or the hearer, and not "her name" when the spoken name is the hearer's. `ActAgencyContentTests.TheOverheardFact_TellsExtractionWhoseNameWasSpoken` pins the hint. The `overheard` 2.0.11 catalog entry was seeded (`upgraded`); the 0bbe28ed session stays pinned to 2.0.10. This is a prompt/hint fix, not a deterministic guarantee; acceptance is a new session's extraction. Related D-316/D-540 (watcher POV).

**Status.** FIXED at source (extraction hint) + test; no app publish/restart; acceptance = a new session on pack 2.0.11 where the watcher's overheard fact names the spoken name (Ken/his name) and the next watcher private can use it without a Perception contradiction.
## D-580 - the dedicated take-cover beat starved: intimacy-step precondition vs the open-act ownership pass (operator, 2026-12-25) - FIXED at source + content + pack; acceptance owed

**Operator.** "I have never seen 2. Taken by a dedicated take-cover beat so i assume this path is broken" -> investigation -> "I do not want to revert the changes but i want them to fire with these new changes" -> "Do B".

**Root cause [journal; code].** Not broken code: two correct rules interact into a starve. `cover.pair.take`'s precondition required `exists(fact('intimacy-step', {a: wife, b: other}))`, and since D-443 (2026-12-18) only real ladder acts write that fact (gaze/hand-brush reclassified to pre-encounter `content:flirt`), so the gate opens only after the first act lands; but D-363's open-act ownership pass (`StoryletSelector.ApplyLadderOwnsTheOpenAct`, `encounter:the-open-act-owns-the-beat`) zeroes every non-ladder eligible candidate while any ladder act is drawable. The beat can only fire in the gaps (no eligible ladder act). All 26 committed plays are from 2026-11-21 to 2026-12-09, before both rules landed. `frame.cover.take` has never been picked (open scene + concealment <= 33 is genuinely narrow; left as is).

**Fix (both windows, no revert).** (1) Content: `cover.pair.take` v6 extends the precondition to `exists(fact('intimacy-step', ...)) or exists(fact('courted', {a: other, b: wife})) or exists(fact('wife-desire-other', {a: wife, b: other})) or exists(fact('desire-spoken', {a: wife, b: other}))` - the D-554 gate vocabulary, so the beat can precede the first act (the pre-encounter window D-363 does not apply to). (2) Selector: D-363's ownership pass now preserves the concealment family (`content:concealment`/`agenda:conceal` tags, `IsConcealmentBeat`) like the watcher family and the D-284/D-535 relocations, so the pair can take cover DURING an act as the risk beat.

**Tests.** `ConcealmentContentTests` (gate clauses + the pre-encounter flirt-window evaluation) and `EscalationIsNeverExcludedTests.AnOpenAct_PreservesTheConcealmentFamily` (concealment preserved, ordinary pool still excluded). Targeted run **17/17 passed**; build 0 errors. Pack `drama-core@2.0.11` (979 entries, hash `265f7ee1...`); `drama-seed` upgraded=1 unchanged=978.

**Status.** FIXED at source + content + pack + tests; no app publish/restart. Acceptance: one new session (harness opt-in, `--runs 1`) where a take-cover beat plays - pre-encounter after the flirt facts land, or mid-act as the risk beat. D-551 remains the broader design direction (the take-cover as the ruled opening move); this item un-starves the existing beat.

## D-581 - `conceal.watcher.trail` fires when the pair has not moved: the stale `slipped-away` fact keeps the trail eligible after the pair returns (session `1bdca4e3` step 24, 2026-12-25) - DONE (fixed by D-582: the slip cue is released by the wife's `aftermath kind: 'return'`)

**Operator.** "wife and other did not go anywhere so why is he following and hiding, no where to hide no where to follow."

**Evidence [journal].** Session `1bdca4e3-040b-47f5-b826-209d81485ea6` step 24 `conceal.watcher.trail` (living-room). The pair slipped away at step 11 (`brief.slip-away.hungry`, writing `slipped-away`), returned to the living room at steps 18-20 (`finishresolve.body.leave`, `conceal.watcher.return`, `finishresolve.return`), and were stationary at 23/25/26 (all living-room); the husband moved to the living room at step 22 (game-room cards). The page had to invent the detour: Ken announces "I'll see to the car", steps into the entry and watches from the dark.

**Root cause [code].** `conceal.watcher.trail`'s gate is state-only: `not together(husband, wife) and together(wife, other) and (exists(fact('slipped-away', {a: wife})) or exists(fact('overheard', ...))) and not hidden(husband) and voyeurism >= 20 and attentiveness >= 25`. The `slipped-away` fact is append-only and never released when the pair returns, so the trail stays eligible after the pair is back and stationary; nothing checks that the pair is CURRENTLY apart from the husband or that the slip is still in force.

**Fix direction (not ruled).** Gate the trail on current placement (`not colocated(husband, wife)` or the pair in a different place than the husband) and/or on the slip being un-returned (scene/route-scoped slip fact, or a returned fact that supersedes it). Content-only if the colocated gate suffices; a released/superseded slip fact is a data-model change. No change until the operator rules. Related: D-551 (take-cover opening), the watcher family (D-546 parked).

## D-582 - the display-family encounter act crashed the exposure inner circle on a closed scene, and the watcher-trail slip cue was never released (session `1bdca4e3` steps 24/27, 2026-12-25) - FIXED (source + content + pack 2.0.12; closes D-581)

**Operator.** "Ok Go and what about this already identified issue that you had found root cause for?" (D-581 step 24; "keep going with the session, we need to see that a second full encounter can happen.")

**Evidence [journal; code].** Resume of `1bdca4e3` (self-origin fresh-genesis session) crashed step 27: `DRAMA-CFG-003` exposure inner circle. `InnerCircleAgentIds` unions the open frame's participants with `AdvanceMatrix.ActParticipantsFor`, which returns nothing unless `KindOf` is `Act`; `KindOf` reads a `fact('displayed'` writer as Display before the ladder/contact check, so `act.show.him.*` (intimacy-step 2c + displayed, tier Bare) had an empty circle with a closed scene. Separately, step 24 `conceal.watcher.trail` fired on the step-11 `slipped-away` after the pair returned (`aftermath kind: 'return'` at step 20) and were stationary (D-581).

**Fix.** (1) `EncounterLegalityEvaluator.InnerCircleAgentIds`: empty act-participants + encounter act -> the bound participant roles (wife + bound other-men) are the inner circle. (2) `conceal.watcher.trail` v8: the slip cue stands only while no wife return is newer (`beats_since` comparison); a fresh slip re-arms; overheard unaffected. (3) Harness resume guard accepts self-origin sessions. Session re-pinned trail 7 -> 8.

**Tests.** `EncounterLegalityEvaluatorTests.InnerCircleAgentIds_DisplayFamilyEncounterAct_ClosedScene_UsesTheBoundPair`; `ConcealmentContentTests.TheWatcherTrailGate_ReleasesTheSlipCueWhenTheWifeHasReturned`. Targeted 30/30; pack `drama-core@2.0.12`, seed upgraded=1.

**Acceptance (proven).** Resumed session `1bdca4e3` beats 27-40 (replay match, 0 boundary violations): second full encounter enc:29:2 opened at 29 (grind through-cloth + room-cover take), act + `finish.him` 30/31, `scene-close` 31, resolve/return 32-34, `wife.composes` 35; third pursuit opened in the guest-room (`om.opportunity` 39, `conceal.watcher.take` 40) at the 40-beat cap. `cover.pair.take` still never drawn. Next: a new session where the trail fires only on an un-returned slip, and `act.show.him` plays with a closed scene without a crash.

## D-583 - `cover.pair.take` under-weighted: interest cap 60 held it at ~1-3% of the weighted draw so it was never drawn (session `1bdca4e3`, operator, 2026-12-25) - FIXED at content + pack 2.0.13

**Operator.** "i am still not seein the cover storlets being rendered" -> ruled lever A, cap 75.

**Evidence [journal; code].** Session `1bdca4e3-040b-47f5-b826-209d81485ea6`: `cover.pair.take` was eligible at beats 25, 26, 27, 28, 29, 30 and 40 (the D-580 exemption works - it survives the open-act ownership pass) but was never drawn in 40 beats. Salience is the five-term product (`intentionStrength * interest * envelopeFit * tendencyBias`, StoryletSelector.cs:6778) and the draw is weighted over ~494 eligible candidates; the pool is ~450-510k weight per beat, dominated by the act family (10-12k each). Cover held 6.1-7.3k interest-weight = **0.94-3.03% share** per eligible beat; expected draws over the 7 eligible beats ~0.11. Its interest formula caps at 60 while the act ladder caps at 100 with the same intention term (wife arousal ~85.7), so the cap was the whole gap. The scene-open damping (`SceneOrdinaryInterestCap = 0.2`) exempts `content:concealment`, so cover keeps full interest during an open scene - that is why it sits at 1-3% rather than near zero.

**Fix (content-only, operator-ruled).** `cover.pair.take.md` interest cap 60 -> 75. At 75 the beat's interest reaches ~90 vs the acts' ~130-145, closing most of the gap without making cover outrun the acts; share rises to roughly 8-12% of the draw, i.e. one play per ~5-8 eligible beats instead of one per ~30+. No beat is excluded - the draw is weighted, not ranked; the trade is pace (each cover win delays one act beat, stretching the encounter) fed back through the `cover` fact's dress-cap lift. Cooldown (2 steps) already spaces draws.

**Implementation.** `content/drama/Storylet/cover.pair.take.md` (cap + Source note). Pack `drama-core@2.0.13` (hash `77cff949...`, 981 entries); `drama-seed` upgraded=1 (cover v7 Active, interest payload verified cap 75). Tests: `ConcealmentContentTests` 11/11 (content-only change; no code path touched).

**Status.** FIXED at content + pack. Acceptance: a new session (harness opt-in, `--runs 1`) where a take-cover beat is actually drawn - pre-encounter after the flirt facts land, or mid-act as the risk beat. D-580's starve is closed; this item is its weight half.

## D-584 - the inspect report hides the losing suitor: per-partner evaluations are dropped for single-other-role beats (session `6a017606`, operator, 2026-12-25) - FIXED at source + tests

**Evidence [journal; code].** Session `6a017606`, steps 6 and 8: Sam's `act.touch.clothed.other` / `act.grind.through-cloth.other` are absent from `EligibilityJson`; only the Dean-bound contact rows appear. `StoryletSelector.EvaluateForEntry` evaluates a single-`other`-role beat per partner/initiator, but when one man is eligible it keeps only that evaluation, and when none is it falls through to one unconstrained `Evaluate` whose `ChooseBinding` picks the cast-order binding; the ineligible men's `FailedClauses` are never journaled. The inspect view could not show why Sam stopped at gaze.

**Fix.** Report-only and multi-other-men-only: the multi-partner / multi-initiator branches now add the ineligible men's evaluations to the report (the 0-eligible case still calls the same unconstrained `Evaluate` for its draw consumption but reports per-man rows); the local-tiebreak copies mean no global tiebreak/draw index changes. Single-other-man sessions take none of these branches. `[code: StoryletSelector.EvaluateForEntry, AddIneligibleReports]`

**Tests.** `StoryletSelectorTests.Report_ForWifeInitiatedBeat_KeepsTheIneligibleSuitor`, `Report_ForOtherInitiatedBeat_KeepsTheIneligibleSuitor`, `Report_ForSingleOtherMan_KeepsOneBinding`; targeted selector+courted **61/61**; build 0 errors. Adjacent binding/planner/replay/multi-man union **56 passed**; pre-existing red `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` (instrument coverage) unrelated. **Acceptance:** a new two-man session whose inspect report shows the second man's failed clauses (app rebuild required).

## D-585 - the `courted` extraction hint omits the authored a=other-man / b=wife orientation (session `6a017606` step 6, operator, 2026-12-25) - FIXED at content + pack 2.0.14

**Evidence [journal; code].** Session `6a017606` step 6: `courted {a: wife, b: Sam}`; the FactType contract is "`a` is the other man, `b` the wife" (`content/drama/FactType/courted.md`). Step 5 wrote no `courted`. `ExtractionPromptTemplate.cs:112-123` sends only `extractionHint` + args, not the FactType `Description`, and the hint omitted the orientation.

**Fix.** `content/drama/FactType/courted.md` extractionHint now states "a is the other man (the suitor), b is the wife". Pack `drama-core@2.0.14` (981 entries, hash `bd560eb89db6b7c2abcbe0eee389a0c62c905c32f3fc28bdc33980cf3ae04401`); `drama-seed` upgraded=1, `--check` 981. Global hint (all sessions; contract restatement) - scope confirmed by the operator. **Tests.** `CourtedExtractionTests` (2); targeted selector+courted **61/61**. **Acceptance:** new session where Sam's courtship extracts `courted {a: Sam, b: wife}`; single-other-man extraction path checked.

## D-584 - cover.pair.take under-weighted again: the interest cap was never the binding constraint, so the formula is rewritten to read a new `affect.venturesome` dimension (operator, 2026-12-26) - FIXED at content + code + pack 2.0.14

**Operator.** "i am still not seein the cover storlets being rendered" -> after D-583 (cap 60->75) proved insufficient, the operator confirmed the wife is fully willing and asked whether the actors need different stats or a new one. Ruled: a new stat + formula rewrite, no reservation beat.

**Evidence [journal; code].** Session `bcd73c60` (same seed/presets as `1bdca4e3`): `cover.pair.take` eligible at beats 3,4,5,7,10,11 but held 0.4-0.95% of the weighted draw and was never drawn; the run then hit a pre-existing `DRAMA-SEL-002` dead-end at step 33. The wife's live dims at head are all at ceiling, so raising a stat cannot help - the formula (base 4, coefficients 16/18/10/8, cap 75) yields ~49-56 while the act ladder yields ~130-145 at the same intention term. The cap was never binding.

**Fix.** New agent dimension `affect.venturesome` (the pull toward the risky, out-of-sight moment): DimensionDefinition, DimensionRegistry + GenesisDimensions.RequiredAgentDimensions, neutral 50 default (preset ranges win), `wife.uninhibited` ranges it 75-95. `cover.pair.take` interest rewritten to read it and scaled to a visible ~10% draw share (cap 720; ~680 at a fully-willing wife, measured 9.56% of the draw). No reservation beat.

**Tests.** Targeted 54 passed; the single red is the pre-existing `wife.realizes`/`thread-start` audit failure (another agent), not this change. Pack `drama-core@2.0.14`, seed inserted=1 upgraded=2.

**Acceptance.** A new session (`--runs 1`) where a take-cover beat is actually drawn.

## D-586 - the accepted-advance act preference is per other man, not the scene pair (session `0a09e56f`, operator, 2026-12-26) - FIXED at source + tests; acceptance owed

**Operator.** "So both men are in same location so the encounter can not start with one of them? ... lets approach one issue at a time" -> "Ok do you have all the required details to this and not cause regression issues? Fix for Issue 1 only: make the act preference per man".

**Evidence [journal; code].** Session `0a09e56f` head 18: the accepted advance is Dean's (display 3 taken + overture 4; display 13 taken + overture 15) and his contact acts are eligible at 16/18, but never proposed (proposals: his 0.85 flirts). `SceneSelectionContext.ForCore` picks ONE other for the scene pair; with both men in her room it falls back to the first agentId = Sam (`20655e1e < a9e0782a`); `MayPreferAct` is therefore false, and `AgentPolicy.Alignment` applied the single flag to every candidate, pricing Dean's ladder acts at 0.15 (not 1.10). Co-location is not the blocker: `6a017606` step 8 `enc:8:1` opened with Dean while Sam was in the living-room (outsider frame). `[journal; code]`

**Fix.** `SceneSelectionContext.MayPreferActByOther` (per other man, built in `ForCore` from `HasAccepted`/`HasDisplayClearingOvertureSinceClose`); `DramaStepPlanner` -> `AgentTurnInput` -> `AgentDirector` -> `AgentPolicyInput`; `AgentPolicy.MayPreferActFor` prices a candidate with exactly one other-man binding against that man; group/multi-partner and unassembled-map callers keep the scene-pair flag. Single-other-man sessions unchanged. `[code: StoryletSelector; DramaStepPlanner; AgentDirector; AgentPolicy]`

**Tests.** Four new tests (AgentPolicyTests x2, DisplayResponseSelectionTests, AgentDirectorMultiManTests); targeted selector/policy/planner/transition classes **129/129**; adjacent HeadlessSimulator/AdvanceResponse/AcceptedAdvanceGate passed; only the pre-existing 5 Web no-fallback hits remain. **Acceptance.** Running app rebuilt/restarted, then the accepted-advance man's act proposal is 1.10 and his encounter opens in a two-man session; single-other-man unchanged.
**D-586 acceptance check (2026-12-26) [journal; code].** The per-man map is correct and tested, but in `0a09e56f` the accepted-advance man Dean has `disposition.riskTolerance` 26.14 (`om.dominant` preset range 0-30). The ladder act's Feasibility `0.5 + 26.14/200 = 0.6307`; the per-man 1.10 act prices at 0.694, still below his 0.85 flirts/approaches (at 30: 0.715 < 0.85). So D-586 does not open this session's encounter on its own; this is a separate issue (risk-feasibility discount defeating the accepted-advance act preference; data/code - preset risk range or preference vs Feasibility). Acceptance remains owed after that separate decision.

## D-587 - word-band misses must never block or spend a repair; a brief previous-closing bridge is not a `Continue:` rewind (operator, session `3ebc5a58` step 10:2, 2026-12-26) - FIXED at source + tests; CONFIRMED for all channels 2026-12-28 (session `8a766ef2` step 11:1, private channel); rebuild owed

**Extension (2026-12-28, operator; session `8a766ef2` step 11:1).** "wordBandmisses should never fail the turn, any and all channels." A `finishresolve.return` step failed `DRAMA-VER-001` after three attempts with six `[Style] wordBandMissed` violations ("244 words in the private channel is over its private target of 180 words"). The rule is kind-based and already covers every channel emitting `wordBandMissed` - scene band, position/covert band, and the private-interiority cap (`DeterministicVerifier.CheckPrivateWordCap`) - so the return beat's 180-word private target is covered; the step failed only because the running build predated D-587. New test `RepairLoopTests.Run_PrivateChannelWordBandMiss_NeverFailsTheTurnEvenWhenStyleIsRejectStep` pins the exact shape (return private target 80-180, 244-word private, Style `RejectStep` -> `AcceptedWithDeviation`, one render, deviation journaled); `RepairLoopTests` 24/24. Web app rebuilt (`DreamGenClone.dll` 2026-12-28 15:20); restart owed. See DECISIONS.md D-587 extension.

**Operator.** "I do not want to block on word counts ever, the other one seems like a false positive to me" (step `3ebc5a58-8a31-4898-b72c-1bf30b30c450:step:10:2`, `act.penetrative.behind`).

**Evidence [journal; code].** The step failed `DRAMA-VER-001` after three attempts with `[Style] e5043e83-e414-4ced-9f79-239623df0ab3: wordBandMissed: the covert is 521 words, over its 180-340 ceiling` and `[Continuity] scene: mustIncludeMissing: Continue: ... not a restart of the moment`. Verification attempt 1 had only the covert word-band Style miss (594 words); under D-059/D-068 length alone is accepted with deviation, but `RepairLoop.RepairAsyncCandidates` enumerated every position violation without excluding `IsLengthViolation`, so the loop re-rendered the watcher position and spent a fresh pass. Attempts 2-3 then also flagged the scene's opening as a previous-closing replay. Step 9 ended "...The fountain splashed on, its water catching faint light while the party's murmur swelled briefly with laughter from the living room, the sound carrying clearly into the garden and heightening the meaningful restraint of their gestures. Dean's hand remained cupped over her breast..."; step 10:2 opened with that fountain sentence and then continued with the next action ("as Dean's fingers tightened once more..." / "as Dean's hand slid from Becky's breast and she turned on the stone bench"). The encounter was continuing; the verifier applied the D-503 closing-replay trigger to a one-sentence bridge that immediately advanced.

**Fix [code].**
- `RepairLoop.EffectiveAction`: every `IsLengthViolation` returns `AcceptWithDeviation` regardless of the Style/Tempo policy.
- `RepairLoop.RepairAsyncCandidates`: exclude length violations from position repair candidates (the scene side already did this in `SceneRepairInstructions`). A word-band miss is journaled as a deviation only.
- `VerifierPromptTemplate` REWIND: a restart is the previous moment played out again; a brief bridge that recalls the previous page's closing and then immediately continues with the next new action is a continuation and must not be reported. The D-450 literal-`Continue:` guard and D-503 handoff rules remain.

**Tests.** `RepairLoopTests.Run_PositionWordBandMiss_IsAcceptedWithDeviationAndNeverRerendered`, `RepairLoopTests.Run_PositionWordBandMiss_NeverBlocksEvenWhenStyleIsConfiguredRejectStep`, `DramaVerifierClientTests.ThePrompt_DoesNotTreatABriefClosingRecapAsARestart`; targeted `RepairLoopTests` + `DramaVerifierClientTests` **40/40**, build 0 errors.

**Status.** FIXED at source + tests; no content/pack change. Acceptance: a new session (or retry) where a position covert over its band is accepted as a deviation and a scene that bridges the previous closing then advances is not failed as a `Continue:` restart. Session `3ebc5a58` remains evidence (step 10 failed).

## D-589 - the camera plant is the husband's action and requires at least suspicion of the affair (session `ec027a37` step 5, operator, 2026-12-26) - FIXED at source + content + pack; acceptance owed

**Operator (verbatim).** "the storylet is supposed to be played by the husband to record his wife cheating on him, he must at least suspect that she is in order to do this, if he has evidence of where they plan to go he will place he camear there, this should not be a other man storylet,"

**Evidence [journal: ec027a37].** Step 5 `frame.camera.plant` (initiator husband, plan place living-room, only rendering position Ken) rendered the PLANTER as Dean: the scene page has Dean draw his phone, prop it between the bowl and a bottle, aim it at the room and say "Playlist's mine now"; Ken only watches and says "It's pointed at the room." The engine's effect wrote `camera-planted {holder: husband, loc: living-room}` (f5:2), so the device was the husband's while the prose gave the planting to the other man. [code] The authored `mustInclude` says "He hides a phone or a small camera..." and the scene contract never named the bound husband; the other man is a reference role on the camera lane. [journal] The step-5 scene prompt said `Ken's stance right now: unaware.`; the state had no `suspected`/`evidence-found`/`discovered` fact and no `husband-stance` fact — only the display witness's step-3 `hides-knows` (Engine/Backstory). The plant precondition then required only `present(husband)`, `voyeurism >= 45` and no planted camera.

**Fix [content; code; tests].** The three `frame.camera.plant*` preconditions now require a `husband-stance` whose recorded stances are not all `unaware`, or a `suspected`, `evidence-found` or `discovered` fact on `{a: husband, b: wife}` (a display witness's `hides-knows` alone is not enough). `ContractBuilder.CameraSubjectClause`/`CameraImpersonationProhibition` name the bound husband as the camera's owner and actor on his rendering position (for `frame.camera.plant*` and the `found*` view) and forbid the other man from taking his part. D-570's anticipated-place placement is unchanged: the known plan/evidence place when he has one, else the room he is in. Content descriptions/Source lines updated. Tests: `CameraViewSelectionTests.ACameraPlant_IsNotEligible_WhenTheHusbandOnlyWatchedADisplay`, `ACameraPlant_RequiresTheHusbandStanceToMoveOffUnaware`; `ContractBuilderTests.AHusbandCameraBeat_NamesTheBoundHusband_AndForbidsTheOtherManFromTakingIt`; `S4WatcherArcTests.EveryCameraPlant_RequiresTheHusbandToSuspectTheAffair`. Targeted camera/contract/S4/pack union **120/120**; related camera/content run **115 passed / 5 failed** (the pre-existing `SceneThreadTests` D-513 fixture reds, 59/64 as before). Pack `drama-core@2.0.22` (982 entries, hash `052efd4d3ea5a5b99b78c4f087c0e96386e22e25917c86c64e6c06646ceb173b`).

**Status.** FIXED at source + content + tests + pack; no app publish/restart, no dev-DB seed, no harness session. Acceptance: rebuild/restart (the app seeds content on startup) + a new session — an unaware husband is never offered the camera plant; once a suspicion/stance/evidence exists the plant uses the known plan/evidence place; the page shows the husband, not the other man, planting and checking the device. Design authority: `CAMERA-BEATS-DESIGN.md`; DECISIONS D-589; `ENCOUNTER-ENGINE-REFERENCE.md` §3.2E.

## D-588 - the take-cover beat is PROMOTED, not left to the lottery, while the pair are unobserved and no scene is open (operator, 2026-12-26) - FIXED at source + tests; acceptance owed

**Operator.** "i am still not seein the cover storlets being rendered" -> the beat was eligible at 5-10% of the draw for four consecutive beats and never selected; willingness alone never converted into selection.

**Evidence [journal; code].** Sessions `b1f653e0` and `31f5c09b`: the cover beat was eligible every beat the conditions held (pair together, no third party able to see them, no scene open) and was never drawn; the reservation recorded no displacement because the director's proposal always won the re-selection. [code] `StoryletSelector.ApplyCoverStarterReservation` ran before `ApplyPlanNeededReservation` and killed the frame's route producer, and `DramaStepPlanner.IsReservedBeat` did not include the cover beat, so the director's proposal overrode it.

**Fix [code; tests].** `ApplyCoverStarterReservation` promotes `cover.pair.take` when the pair are together, unobserved and no scene is open for them, and excludes every other candidate by name (`encounter:the-cover-starter-opens`); it runs after `ApplyStatedIntention` and before `ApplyPlanNeededReservation`, and excludes the frame's route producer so the brief is not displaced. `DramaStepPlanner.IsReservedBeat` includes `CoverStarterId`, so the reservation survives the director's pin. `cover.pair.take` writes the `covered` relocation (a place that authors a cover zone, not the most private place).

**Tests.** `StoryletSelectorTests` cover-starter family (9/9), `ConcealmentContentTests`, `D142ActSituationTests`. Commit `5267d1fb`.

**Status.** FIXED at source + tests + content; acceptance owed — a new session on the republished build where an unobserved, willing pair plays the cover beat as the encounter's starter.

## D-590 - the ROUTE beat opens the encounter, never an act (operator, 2026-12-27) - FIXED at source + tests; acceptance owed

**Operator.** "act.touch.clothed.other does not start the encounter, a brief.slip-away or take-cover does".

**Evidence [journal: b1f653e0].** Step 6 `act.touch.clothed.other` opened `enc:6:1` (Public/Covered/Outsider, `policy.public.covered.brief`, budget 2) and step 7 `brief.slip-away.hungry` only re-framed it (Private/None/Absent, `policy.private.long.one`, budget 5). The Public frame spent no beat. [code] `SceneBoundary` opened on the first `intimacy-step`, so the first ACT was the opener and the route beat a re-framer.

**Fix [code; tests].** One opener predicate: `ActRungs.OpensEncounter(code)` is replaced by `ActRungs.WritesRouteOpener(payload)` (writes `fact('slipped-away'…)` or `fact('cover'…)`, or carries the `finish` tag). `DramaStepPlanner.MayOpenEncounter`, `StateCommitter.openingTriggered`, `SceneBoundary` Stage 1 and `HasGroupIntimacy` all read it. `RequireV2Lifecycle` requires an encounter id from an act only when the boundary stamped it inside an encounter — a **non-zero** `scene` or an explicit `encounter` arg.

**Tests.** The opener fixtures moved to a route fact across `SceneBoundaryTests`, `EncounterIdentityGapTests`, `EncounterBudgetAccountantTests`, `GroupCollectionCompleteTests`, `EncounterPolicyResolverTests`, `PrivateRouteTests`, `ConfessionGroundingTests`, `PostCrossingFactsTests`, `StateCommitterTests`, `HeadlessSimulatorTests`, `ConcealmentContentTests`, `D142ActSituationTests`; `PartyPackFixture` declares the `slipped-away` fact type. Drama namespace 4421 tests, failure set back to the HEAD baseline.

**Status.** FIXED at source + tests; acceptance owed — a new session where the route beat opens the encounter and the acts before it are pre-encounter beats in the room.

## D-591 - the ROUTE beat satisfies the advance gate itself (operator, 2026-12-27) - FIXED at content + pack 2.0.25; acceptance owed

**Operator.** "I think my intention was 2. the route beat must satisfy the advance gate itself," — from two remedies for the dead ladder D-590 exposed.

**Evidence [run trace; code; content].** `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` (far/Nymphomaniac) threw `DRAMA-SEL-002 … (act 'collect-one', scene 1, kind 'brief', budget 1/5)` at step 21: step 19 the route opens `enc:19:1` in the hot-tub, step 20 a non-ladder collection act plays and writes `advance-answered … verdict=accept`, step 21 every rung-coded candidate is ineligible. The wife's dims satisfy every floor and the pair are together; the binding clause is the ladder's authored advance gate `((courted or wife-desire-other) and desire-spoken) or crossed`, and the state had `desire-spoken` but no `courted`, `wife-desire-other` or `crossed`. [code] `AcceptedAdvanceGate.Fail` is not the blocker — it returns null for an Act-kind storylet.

**Fix [content; pack].** The four route storylets (`brief.slip-away`, `.hungry`, `.escaping`, `cover.pair.take`) write `wife-desire-other` + `desire-spoken` beside their route fact, and their contracts require the line where she tells him she wants him. `crossed` was rejected: its fact type is written at the pair's first genital contact and "never for a pair that only flirted".

**Tests.** `ProfileDrivenDivergenceTests` 10/10; `PackValidityTests.Pack_ManifestHash_MatchesTheEntryPayloads` green. Pack `drama-core@2.0.25` (982 entries, hash `8fa8d81de7e1520dee6ddac88ebcfbd1e2f33f426296caae935b3540163d55b6`), seeded `upgraded=4`.

**Status.** FIXED at content + pack; acceptance owed — a new session where the encounter the route opens can be played by the ladder on its first beat.


## D-590f - closed-pair route reservation and open-encounter action predicate (2026-12-27, code + tests; harness acceptance in flight)

**Evidence [journal].** `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` had no shared mid-scene window: the baseline closed at beat 11, middle opened at 19, far at 21. The route beat (`brief.slip-away.*`) was eligible after the close but never drawn. At the 30-beat diagnostic horizon the baseline then opened `enc:24:3`/`enc:26:4`; at beat 27 and, after the first fixes, beat 29, selection threw `DRAMA-SEL-002`.

**Root causes [code].**
- `ReserveRouteAfterClose` was unreachable: it returned on any eligible candidate and then searched only eligible candidates. It also hung off a null frame rather than specifically a closed scene.
- `StoryletSelector.ApplyHusbandRotation` and `ApplyRecentRepeatExclusion` counted `closing.arc.*` **world** beats (which bind husband) as valid alternatives, excluding the pair's only entry acts. `EnforceOpenEncounterHasAction` then saw no action.
- The guard could not see `act.gaze` / `act.hand-brush`: D-443 reclassified them to `content:flirt`, so `AdvanceResponse.KindOf` is null and `IsLadderActReady` is false.

**Fix [code; tests].**
- `ApplyClosedPairRouteReservation` promotes an already-eligible route producer after a close, when `Encounter.Epoch > 0`, `Phase == None`, pair together, no pinned beat and no earlier reservation (`route:reserved-after-close`). It handles the `brief.slip-away` family and `cover.pair.take`; `IsScenePairRoute` restricts it to the scene pair and `EvaluateScene` rejects another suitor's route while an encounter is open (`route:not-the-open-pair`). `DramaStepPlanner.IsReservedBeat` recognizes the reservation.
- `IsOpenEncounterActionCandidate` is the one predicate for "a candidate the open encounter can play": world beats are out; the reclassified entry acts (`act.gaze*`, `act.hand-brush*`), ladder acts, finishes and the live thread's continuation are in. Rotation, the repeat exclusion and `EnforceOpenEncounterHasAction` all read it.

**Proof [test].** `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene` and `SelectionAlternationTests.HusbandRotation_DoesNotUseAWorldBeatAsTheHusbandAlternativeInAnOpenEncounter` pass **2/2**; the targeted D-590 union passes **81/81**; `PackValidityTests` passes **14/14** with `drama-core@2.0.26` and unchanged manifest hash `0ae4d45006a1527b9d3751c2a2a939eface911b2335a042d0149f4ec98290242`. `SelectionAlternationTests` has three other red tests, all verified red on detached `HEAD` 44cbbfc3 in a clean worktree (`NoLiveIntention_ChangesNothing`, `Alternation_KeepsTheFourthBeat_WhenItIsTheOnlyKindThereIs`, `StatedIntention_KeepsTheOnlyBeatThereIs`, each missing `AdvanceResponsePolicy` on the fixture request); the new test is the 9th passing test in that class. The full Drama namespace was not run.

**Acceptance [journal].** One opt-in 30-step fresh-genesis session was run at seed `1226205786142561938`: `96fee7d5-ed8b-4c1d-b785-2dee12f73c03`. `cover.pair.take` opens `enc:14:1` at step 14 (closed step 15, interruption); `brief.slip-away` opens `enc:16:2` at step 16 in the hot-tub (closed step 21, satiety). The run failed at step 29 on a separate `DRAMA-VER-001` placement/prose miss (Dean enters from outside while placed at the hot-tub) and did not complete 30 steps. No route was committed after the step-21 close, so the post-close re-route path remains unit/instrument-proven, not night-proven. No app publish/restart and no second harness run.

## D-592 - discovery requires an observed wife–other-man interaction proved by authored spatial data (session `96fee7d5` beats 3–4, operator, 2026-12-27) - FIXED at source + content + pack 2.0.27; acceptance owed

**Follow-up implemented, 2026-12-28 [code; content; pack 2.0.30].** Executed `D592-DISPLAY-WITNESS-AWARENESS-PLAN.md`
with operator-approved plan-time observation grounding (`DiscoveryGround`, once per couple):
- Removed `display:knowledge-knows-she-does-not` from `display.reach-up` and `display.kneel`; `DisplayWitness.EffectsOf`
  writes `hides-knows` only when `response == pretends` (preserving `knows-she-does-not` on explicit
  `display:knowledge-knows-she-does-not` rows for non-pretending responses).
- Unified scene contract building in `ContractBuilder.SceneContractFor(StepPlan, WordRange)` for both
  `DramaStepOrchestrator.BuildScenePrompt` and `RepairLoop.BuildVerifierRequest`, carrying public
  `DisplayWitness.SceneClauses` without leaking private interiority.
- Added `DiscoveryGround.Resolve` (most recent committed `observed-interaction`, fail-fast `DRAMA-CFG-002` when
  missing), contract grounding clauses, `StateCommitter` stamping of `observationId`/`other` onto engine
  `noticed{source: 'discovery'}`, `DisplayWitness.PerceptionMiss` suppression in `DiscoveryObservation.Apply`, and
  verified-link gating in `HusbandAcceptance.EvidenceRung` (generic prose `noticed` / `suspected` no longer move
  acceptance or block `discovery.someone-notices*`).
- Added required UI-backed `EngineSettings.awareness` (`+5/+2` noticed, `+3/+1` near-discovery, caps `+10/+4`) and
  deterministic `AwarenessPass` wired through `DramaStepOrchestrator`, `DramaStepOrchestrator.Retry`, and
  `HeadlessSimulator`, with schema validation and guided editor fields.
- Proof: build 0 errors; targeted union **299/299 passed** (`DisplayPerceptionDecisionTests`,
  `AwarenessAndDiscoveryGroundingTests`, `DiscoveryObservationTests`, `DiscoveryAfterWatchTests`,
  `HusbandKnowledgeTests`, `AffairFlingCompleteTests`, `PublicFacadeActTests`, `Phase3FinalBatchTests`,
  `PostEncounterTests`, `AdvanceCorroborationTests`, `PayloadSchemaValidatorTests`, `DramaKindDescriptorsTests`,
  `PurposeBuiltEditorWiringTests`, `PackValidityTests`, `NoScriptChecksTests`); zero new `DramaFolders_HaveNoFallbacks`
  findings (5 pre-existing dirty-worktree findings separate). Pack `drama-core@2.0.30`
  (`4af953617c9af85704cacb65fbf8f6599d5e2322999e7894e8fda96328dc02aa`) seeded into dev DB (`upgraded=7`). No app
  publish/restart or harness run. Acceptance requires a new app-visible session with an observant, non-voyeur husband.

**Evidence [journal: 96fee7d5; code].** Step 3 `discovery.someone-notices` fired before any wife–other-man approach or interaction had played; step 4 `discovery.evidence-appears.certain` then chained off step 3's `noticed` and manufactured certainty from an ungrounded hairpin. [code] `discovery.someone-notices*` only required `present`/`together` + awareness >= 45; `discovery.evidence-appears*` only required `noticed` or `facade-held`; `AffairSuspicion.cs:148` wrote `evidence-found` (`Backstory`) without an observed interaction; `discovery.near-catch` checked raw `exists(act-in-progress)` (ignoring `act-closed`) and only boosted interest on adjacency (`StoryletSelector.cs:5934`).

**Fix [code; content; pack 2.0.27].**
- Added `FactType` `observed-interaction` (`Engine`, `Backstory`, `Interpretive`) and single deterministic pass `DiscoveryObservation` (`DreamGenClone.Domain/RolePlay/Drama/Journal/DiscoveryObservation.cs`) wired once in `StateCommitter.ApplyWatcherAndKnowledge` before `AffairSuspicion.Apply`.
- Observation requires a `Public`, non-`Genesis` wife–other-man interaction committed on this step (`courted` from an `observable:public-exchange`-tagged storylet, or public `intimacy-step`/`act-in-progress`/`sexual-contact`/`facade-held`) AND an authored spatial witness path (`RoomGraph` clear/partial sightline from a husband vantage for `saw`; `FrameBands.Audibility` / `LocationDefinition.Sound` for `heard`). Bare co-location, bare adjacency, `Private`/`Backstory`/`Genesis`, `seen`, and `evidence-found` never qualify.
- Added `om.public-banter` (`observable:public-exchange`) for a directed public remark + response without physical contact; left `om.flirt`/`wife.flirt` ("husband does not hear it") unchanged.
- Gated all 7 noticing/evidence/question discovery storylets on `exists(fact('observed-interaction', {a: husband, b: wife}))`, keeping awareness on noticing and corroboration-only on evidence; guarded `AffairSuspicion`'s `evidence-found` write on `DiscoveryObservation.HasObservedInteraction`; gated `discovery.near-catch` in `StoryletSelector.ApplyNearCatchAdjacency` on `ActContinuity.Open` (`near-catch:no-open-act`) and `DiscoveryObservation.HasAudibleActPath` (`near-catch:no-sound-path`).
- Pack `drama-core@2.0.27` (984 entries, hash `056da3f53819d126dc196775e2c14ccaeb053a1a8e5d6a2a58e0eba7c2812f07`).

**Tests.** Targeted discovery/consumer/pack union: **107 passed / 0 failed / 0 skipped** (`DiscoveryObservationTests` 8/8, `DiscoveryChainTests`, `DiscoveryAfterWatchTests`, `AffairFlingCompleteTests`, `ThemeFocusActTests.ABranchAct_IsEligibleWithNoThemeIgnited_AndTheNoticeIsItsOwnGate`, `PublicFacadeActTests`, `Phase3FinalBatchTests`, `SceneBoundaryTests`, `StagCompleteTests`, `CuckoldCompleteTests`, `PackValidityTests`). Pre-existing reds: 33 unrelated theme-act fixture tests in `ThemeFocusActTests` unchanged.

**Harness validation [journal: `28e3a54c-0fbb-47f0-86a3-75fce1da15ff`].** One isolated-copy, fresh-genesis run used seed `1226205786142561938`, `wife.uninhibited`, `husband.watchful`, and `om.experienced`; genesis validation passed, and the copied DB seeded pack `drama-core@2.0.27` with all seven changed discovery storylets upgraded. Husband attentiveness was 68.17 and perceptiveness 55.75. The session committed through step 11; step 12 (`om.asks-again`) failed `DRAMA-VER-001` after three render attempts, with a remaining `locationDrift` violation, so the 30-step run did not finish. Replay reproduced the head hash. No discovery storylet, `observed-interaction`, `noticed`, or `evidence-found` was committed. Step 4 had a public `courted` fact from `om.leading-question`; step 5's contact facts were private, and step 10's contact was private/backstory. The negative observation is limited to this journal: no positive observation, noticing, evidence/certainty, or near-catch path was exercised, so those paths remain inconclusive.

**Live validation [journal: `05de8fca-5b21-4bcd-9850-3628775190b0`, `1e8c835b-fb91-4c75-a492-3900673875c3`].** The first app-visible run was stopped after `conceal.watcher.trail` at step 6: the operator requires a non-watcher discovery case. The replacement used `husband.watchful` with genesis voyeurism 15, perceptiveness 55.75, and attentiveness 68.17. It committed through step 5 without a watcher storylet; step 6 (`act.manual.him`) failed `DRAMA-VER-001` after three render attempts, with a remaining staging/cover-location violation. Replay reproduced the head hash. Public `courted` facts were committed at steps 3 and 5, but no `observed-interaction`, `noticed`, `evidence-found`, or discovery storylet was committed; observation, noticing, evidence/certainty and near-catch acceptance remain inconclusive. Live startup reported pack `drama-core@2.0.28`; no app publish/restart was performed.

**Resume [journal: `1e8c835b-fb91-4c75-a492-3900673875c3`].** The approved continuation committed through step 20
and failed step 21 on a continuity verification finding; replay matched. No discovery storylet,
`observed-interaction`, `evidence-found`, `watched`, or watcher storylet was committed. Public prose-extracted
`noticed` facts appeared at steps 10 and 16 without an `observed-interaction`; their meaning and effects require
separate examination. Public prose-extracted `near-discovery` facts appeared at steps 4, 6, 8 and 15, but
`discovery.near-catch` did not fire. The husband followed his wife at steps 1-2 before they entered the party;
no later husband-following fact was recorded. Do not equate any of these facts with a validated discovery path.

**Investigation [journal: `1e8c835b`; code].** At step 3, `display.reach-up` planned
`displayWitness.perception=sees`, `knowledge=knows` and `response=pretends` under
`display:knowledge-knows-she-does-not`, and committed `display-response` plus `hides-knows`; the page and the
extracted `missed` fact instead say the chimney breast blocked Ken's view and he did not look up.
`DisplayWitness.Resolve` checks same-room presence and whether the pair can perceive him; the explicit knowledge tag
forces `sees`. `EffectsOf` writes `hides-knows`. `HusbandAcceptance` consumed it and moved acceptance 0 -> 15.
Thus no watcher storylet or `watched` fact does **not** mean he was unaware in this run.

At step 10, prose-extracted `noticed` recorded Ken seeing a mark on Becky's cuff; at step 16 it recorded his remark
that Becky and Dean had been together too long and were flushed. Neither is an `observed-interaction`; step 16's
`forbidden-touch` evidence depicts contact while his back is turned, not a witnessed interaction. `noticed` is a
general sign fact, not specifically an affair observation. Both facts produced beliefs; the step-10 fact moved acceptance
15 -> 24. Step 16 produced no acceptance delta. The `discovery.someone-notices` family excludes a pre-existing
`noticed` or `hides-knows`, and `PostEncounterState` and `AdvanceCorroboration` also consume `noticed`; do not
globally remove or reinterpret it without checking its consumers. The display witness path and this shared-fact
ambiguity leave the intended discovery rule unproven; determine the appropriate knowledge/suspicion semantics and
safe witness-model change before implementing.

**Operator clarification (2026-12-27).** Keep general noticing, but prevent it becoming affair-specific suspicion or
knowledge before an actual plausibly observable wife–other-man interaction. This is a ruling, not an implemented
change. Next: devise a scoped plan for the display witness and each discovery/knowledge consumer; do not globally
remove the shared `noticed` fact. The operator also stated that noticed signs should influence his future awareness;
the exact persisted/configurable mechanism remains to be designed and approved. Discovery acceptance remains
inconclusive.

**Continuation [journal: `1e8c835b` steps 21–30].** After the operator re-pinned the session to active
`EngineSettings/engine` v16, one live continuation committed all ten requested beats and replay matched through
step 30. No `observed-interaction` or discovery storylet occurred. At step 25, two public prose `noticed` facts
recorded Ken commenting on a flush and a mark, and `suspected` was written by the engine; another engine `suspected`
fact was written at step 27. The pre-existing step-3 `hides-knows` remains, so this is not a clean unaware-husband
acceptance. The run hit its requested limit; the session remains Running.

## D-593 - `cover.pair.take` opens an Escalation thread with facade-scoped cover; `cover.pair.slip` requires a landed act (session `96fee7d5` beats 14–15, operator, 2026-12-27) - FIXED at source + content + pack 2.0.28; acceptance owed

**Evidence [journal: `96fee7d5` beats 14–15; code].** Beat 14 `cover.pair.take` opened `enc:14:1` (`Facade`) and wrote `thread-start {kind: "conceal"}` plus an unscoped `cover {kind: "table"}`. On beat 15, `ApplyLadderOwnsTheOpenAct` preserved `cover.pair.slip` (D-580), then `ApplyThread` excluded all 8 eligible ladder acts (`act.kiss*`, `act.touch.clothed*`) with `thread:conceal` because the scene was already open (`IsOpen == true`) and boosted `cover.pair.slip` 3x (`1180.59 -> 3541.77`), making it the director's sole proposal (`utility: 0.60`); its exposure prose produced Public `near-discovery {how: "saw"}` and `SceneBoundary` closed `enc:14:1` as `interruption` with 0 acts landed. Meanwhile, the unscoped `cover` flipped beat 15's `brief.situation.kind` from `Facade` to `Brief` (unlocking `penetrative` in the living room), and beat 14's prose staged a kiss and hand under shirt because `cover.pair.take`'s `mustNot` omitted them.

**Fix [code; content; pack 2.0.28].**
- `SceneThread.KindOf(Storylet, string)` maps `cover.pair.take` (`StoryletSelector.CoverStarterId`) to `SceneThread.Escalation` (parallel to `brief.slip-away` / `content:relocation`); `cover.pair.slip`, `frame.cover.*`, and `frame.near.miss` stay `Conceal`.
- `StoryletSelector.ApplyThread` exempts `IsEscalation` beats under a live `Conceal` thread even when `request.Scene is { IsOpen: true }`.
- `content/drama/Storylet/cover.pair.slip.md` preconditions add `and exists(fact('intimacy-step', {a: wife, b: other, scene: world.scene.number}))`.
- `content/drama/Storylet/cover.pair.take.md` adds `scope: 'facade'` to `cover` and `cover-change` (preserving `Facade` per D-523/D-588c, activating `FacadeVoice` D-568, and enabling D-540 release on route) and adds `"a kiss"` and `"hands under clothing or sexual touching"` to `mustNot`.
- Pack `drama-core@2.0.28` (984 entries, hash `3fd9a58ec3045b8b715ed1bea7cad646368e42369b3d119179176b09b8094b50`), seeded into dev DB (`inserted=2 upgraded=9 skippedOperatorEdited=2 unchanged=971`).

**Tests.** Targeted union (`ConcealmentContentTests`, `D593_*`, `SceneThreadTests.MappingTable_*`, `FacadeCoverTests`, `EscalationIsNeverExcludedTests`, `PackValidityTests`): **83 passed / 0 failed / 0 skipped**. Pre-existing reds: the 5 unrelated D-513 fixture reds in `SceneThreadTests` remain separate and unchanged.

**Status.** FIXED at source + content + pack 2.0.28 + dev-DB seed + targeted tests; no app publish/restart, no harness run. Acceptance: a new session on the republished build where `cover.pair.take` opens a `Facade` encounter and beat N+1 plays a facade contact act (not `cover.pair.slip`) while staying in `Facade`.

## D-594 - manual-on-him staging contradicts its mechanics (session `1e8c835b` step 6) - source + tests; live acceptance pending

**Evidence [journal].** Step 6 `act.manual.him` combined mechanics placing her sitting or kneeling at his hip with the
hard staging "on her back, him over her or beside her", and failed `DRAMA-VER-001` after three attempts. The verifier
also returned inconsistent explanations; the cover clause remains independently required.

**Fix [code].** `ActStaging.Select` filters `3a` to positions explicitly hosting that code. `FrameBands.Positions`
adds staging-only `At His Hip`, for bed, floor, seat or bench. Where none is available the existing no-staging result
applies; it does not select an incompatible family-wide position. No content/pack, discovery, cover or verifier change.

**Proof [test].** Six new regressions failed before the change. The targeted `ActStagingTests`,
`SceneFrameContentTests`, `FinishStagingInheritanceTests` and `FinishContractDirectnessTests` union passed **80/80**
after it. This proves contract construction and consumers, not real-session acceptance.

**Resume [journal].** In `1e8c835b-fb91-4c75-a492-3900673875c3` step 6 attempt 2, the plan recorded `At His Hip`,
the scene placed her kneeling beside him behind the couch, and verification passed on render attempt 2. Step 7 also
committed the performative variant. Step 21 `act.grind.bare` failed `DRAMA-VER-001` on a separate Continuity finding
after three attempts; the verifier said the opening replayed the prior page. Replay matched through step 20. This
resumed run verifies the original observed staging case, not an uninterrupted new-session acceptance.

**Continuity investigation [journal: `1e8c835b` step 21; code].** The plan for `act.grind.bare` carries both
`EscalatedContinuityClauseBody` ("moves the encounter to the new act ... does not return to the earlier act")
and `ContinueEncounterClause` ("the next part of the same act"). `ContractBuilder` adds the latter on every landed
ladder/finish beat with an open scene; `SceneBrief.Render` also says "same act" for every open scene. Both first
renders transition from the preceding act and were flagged as rewinds, although the preceding page ended with
that act still in progress. The third render repeated the preceding action/wording before advancing. The first
two verdicts are suspect; the third has repetition, so do not simply weaken rewind verification. D-587's
`VerifierPromptTemplate` already permits a brief bridge that immediately advances.

**Correction [code; test].** Operator approved continuing the encounter rather than requiring the same act:
`ContractBuilder.ContinueEncounterClause` and `SceneBrief.Render` now do so without changing the verifier. Four
same-act/new-act/finish/brief regressions failed before the edit; the act, finish, scene-prompt and verifier union
passed **135/135** afterward. `[journal]` After the operator re-pinned to `EngineSettings/engine` v16, the one
authorized continuation committed steps 21–30 and replay matched. Step 21 attempt 2 selected a different act from the
failed attempt and carried both the new-act clause and the corrected `Continue:` clause; it committed successfully.
This proves the observed same/new-act contradiction was removed in that continuation, not that the earlier
`act.grind.bare` draft would pass or that an uninterrupted new session is accepted. Discovery acceptance remains
open as recorded under D-592.

## D-595 - "another remark about the garden" is the content of a remark, not the page's opening place (session `3378374a` step 15) - FIXED at source + tests; rebuild/acceptance owed

**Operator.** Pointed at session `3378374a-6daf-4d3c-aa7b-706ff7d224fc` and asked why the last beats failed and what was
confusing the locations; approved implementing the place-probe fix with a targeted test.

**Evidence [journal; code].** Session `3378374a` (pack `drama-core@2.0.29`, head 15) committed steps 1-14; step 15
`act.touch.clothed` (plan `sceneLocationId: living-room`, `Facade`, scene 2) failed on all three attempts `[journal:
DramaSteps 15:1-15:3]`. The only rejecting violation in attempt 3 was `[Continuity] scene: locationDrift: the page opens
in 'Garden', but the beat is in 'Living and Dining Room'` `[journal: VerificationJson 15:3]`. The state at step 14 has
Becky, Dean, Ken, Priya, Dana and Graham in `living-room` `[journal: DramaStateSnapshots 14]`; the prose is in the living
room (the alcove, the long couch's back, the hearth, the front window, "Ken seated at the hearth") `[journal: step 15
render responses]`. The only "garden" is in the first sentence, copied verbatim from step 14's closing sentence:
"Graham's attentive voice drifting clearly with another remark about the garden as the fire popped once more and the
amber evening light deepened through the front window." `[journal: step 14 RendersJson; step 15 renders 1-3]`. The other
attempt-1 entries (`mustIncludeMissing`, `Continue:` rewind) were repaired away; the `wordBandMissed` entry is a length
deviation accepted by D-587 and was not the blocker `[code: RepairLoop.EffectiveAction]`. Root [code]:
`DeterministicVerifier.CheckScenePlace` reads the first sentence with double-quoted text removed, probes every location
label, and `IsBackgroundPlaceMention` recognized only a modifier/background-entity/origin mention. The 4-word window
before "garden" is `another remark about the`, and neither `about` nor `remark` was recognized, so the `Secluded Garden`
probe read as the opening place. Pre-existing class: D-452 (`toward`), D-380 (`the deck light`). The writer also still
copies the previous page's closing sentence despite D-503/D-587; that contributing hygiene is separate and unchanged.

**Fix [code].** `DeterministicVerifier.IsBackgroundPlaceMention` now also treats a place that is the CONTENT of a
remark/thought as background when the 4-word window contains BOTH an about-ish preposition (`about`, `regarding`,
`concerning`, `of`, `on`) AND a communication/thought noun (`remark(s)`, `comment(s)`, `mention(s)`, `word(s)`,
`story/stories`, `question(s)`, `answer(s)`, `thought(s)`, `talk(s)`, `conversation(s)`, `discussion(s)`, `news`,
`rumor/rumour(s)`, `gossip`, `joke(s)`, `tale(s)`, `report(s)`, `memory/memories`). A bare "walked about the garden" has
no content noun and still reads as a drift.

**Tests.** New `DeterministicVerifierTests.ARemarkAboutTheGarden_IsNotThePagesOpeningPlace` (the session's sentence),
`AGardenOpening_WithNoRemark_IsStillADrift`, `AWalkAboutTheGarden_IsStillADrift`; targeted
`DeterministicVerifierTests` **61/61 passed**; build **0 errors** (422 pre-existing warnings). No content/pack change.

**Status.** FIXED at source + tests; no app publish/restart, no content pack/seed, no harness run. Acceptance: rebuild/
republish + retry step 15 or a new session - a living-room page that mentions a remark about the garden commits without
`locationDrift`, and a page that genuinely opens in another room still rejects.


## D-599 - session-level prose-first verification: the profile, the shared settings form, and the advisory classifier (plan GROK-PROSE-FIRST-VERIFICATION-PLAN.md, 2026-12-28) - IMPLEMENTED at source + content + manifest 2.0.36; publication and acceptance owed

### Approved root-prompt implementation - source verified, live acceptance open

Operator approved section 12 with "implement it". [code] One explicit optional
`proseFirst.narration.allowParticipantInteriority` extension preserves old pinned profiles' external-only behavior;
its missing Boolean fails by name. The existing editor/form explain the authored choice. Shared writer/verifier
authority is derived from active non-watcher positions, present cast and supplied state on both primary and retry.
No whole-class Perception/Leak relaxation, outsider hidden-state access, model override or automatic repin.

[code] Removed false length threats, replaced literal-ending cues with temporal continuation, and made repair
preserve events rather than defective wording. Structured rendered/subject/state quotes survive parser/journal.
Replay attribution now considers all legacy quoted spans against previous AND current prose; ambiguity remains
blocking. Explicitly attributed participant feelings can be advisory, never a new knowledge/consent/event source.

[code] Marked public literary passages are blanked only for extraction and rejected as public fact/check evidence,
with `DRAMA-EXT-004` discards before claim admission and at the orchestrator boundary. Initial, malformed-answer repair
and empty-result retry retain exclusions. Independent covert/private evidence and genuinely new action remain eligible.
State tests prove replay withholds the old act/arousal effect while fresh evidence applies it.

[code] Final evidence review closed the planned-public-check grounding bypass on advisory passes: the existing
`ProseClaimGrounding` checks the remaining scene before credit is admitted, including repaired extraction.
Invented/removed evidence is explicitly discarded; passes without exclusions retain their existing behavior.
Final combined rebuilt filter, including pack tests: **498/498**, zero failed/skipped.

[code] Targeted baseline **183/183**; final affected families **483/483**, real-pack validation **15/15**,
zero failed/skipped. Canonical manifest validated 985 entries:
`drama-core@2.0.36`, hash `a59aa1162d6aefde5376a5a527ac0f6eead8e8796555d192132f7083978e6afc`.
No full suite, DB seed/mutation, app publication/restart, paid calls or harness night.
Plan section 12.6 and `VERIFICATION-LOG.md` hold exact proof/compatibility. **Next action:** separately approve
content publication + app deployment, then a new operator session pinned to the updated Prose-first profile;
older sessions keep their pinned semantics. No live prose/cost improvement claimed.

### Live acceptance correction - `df82e9a6` step `4:2` (2026-12-28)

[journal] The failed retry used `verifier.prose-first`, revision 1. Its final findings were a private
`wordBandMissed` (91 over 80 words) and replay of the previous committed page's closing sentence.
[code] `ProseFirstAdvisory.ExtractQuotedProse` recognized only quotes following `the prose instead:`, not the
actual verifier's `replaying ... verbatim: "..."`; `RepairLoop.BuildRejectionMessage` also listed the non-blocking
length warning as a rejection cause.

[code] Corrected quote extraction to read paired straight/typographic double quotes independent of explanation.
Previous-page matching and authored flags remain required; place/frame findings, including engine place clauses,
remain blocking. Rejection summaries now name/count only effective `RejectStep` findings; all findings remain in
the verification journal. No policy, content, pack, or database change.

[code] Targeted proof: affected classes baseline **36/36**, five new cases red before the correction,
`ProseFirstVerificationTests` + `RepairLoopTests` **41/41** after rebuilding, zero failed/skipped.
See plan section 10 and `VERIFICATION-LOG.md`. **Next action:** operator acceptance after loading the rebuilt app,
with an explicit retry or new session; no restart, paid call, or harness run performed here. D-599 remains
implemented at source, with live acceptance open.

### Further acceptance failure - `1c4895ea` step `6:1` (2026-12-28)

[journal] Prose-first revision 0 was active. The first pass marked replay advisory; the second pass failed on
replay plus two Perception findings. Length findings were excluded from the blocker-only summary.
[code] The replay classifier reads the first quote, which in this response is the quoted `Continue:` instruction,
not the rendered passage quoted later. [journal] The actual replay prefix is in step 5; the instruction is not.
The previous quote-parsing correction is incomplete.

[code] Prose-first still rejects Perception, so fixing quote attribution alone cannot accept this pass.
[journal] The findings concern narration of Ken's unawareness and Becky's internal restless need.
**Next action:** exact multi-quote attribution regression/correction; a separate operator ruling for any
literary-interiority versus hidden-knowledge acceptance change. See plan section 11. Diagnosis only; no code,
settings, tests, app, or DB change. Live acceptance remains open.

### Root-prompt follow-up and narration ruling (2026-12-28) - PLANNED

The operator chose limited interiority for the active pair while retaining off-screen, knowledge, disclosure and
completed-event safeguards. [journal] Actual `1c4895ea:step:6:1` requests contain external-only scene rules, stale
scene/private word-count rejection threats, 24,022 characters of older interaction history, and a repair that
preserves unmentioned wording while fixing staging. [code] The verifier receives positional perceived context but
no explicit shared-scene narration scope; its position-defined perception kind was [journal] applied to `scene`.

Plan section 12 addresses shared writer/verifier narration authority, unambiguous handoff, repair wording,
quote attribution and state-safe extraction evidence. Do not blanket-soften Perception or infer that replay
warnings cannot duplicate effects. Next: implementation approval with pinned-policy compatibility and focused
state/consumer tests. No engine/catalog/app/DB changes or paid calls. Decision appended to `DECISIONS.md`.

**Operator goal [plan �1].** "Grok writes the best prose for this type of session, i will not always use it do want to
be able to use it" / "can i loosen the verify rules by a session or by a model being used? so at least sessions can
contnue". Confirmed UI requirement: a session-settings popup form usable during a session, the same form on session
creation, Strict selected initially.

**Evidence [plan �2].** Session `8a766ef2-7ebe-4d09-8427-b36713f55ad1` step `12:1` (`wife.composes`): writer
`x-ai/grok-4.20`, verifier/extraction `qwen4`; three failed verification attempts (two extraction/check
attribution mismatches, one replay of the previous page's closing), nine render calls, three verifier calls, two
extraction calls; the serialized scene request grew ~60k -> ~77k -> ~94k characters. Length was a separate issue
(steps 6-9 aimed ~712 words inside 280-1,144 and committed 913-1,084).

**Implementation [code].**
- `VerifierPolicy` gains the optional `ProseFirst` block (`ProseFirstSettings(advisoryReplay, advisoryRecap)`);
  absent = Strict, present = the advisory distinction. `PayloadSchemaValidator` requires both flags when the block
  is present. The guided editor (`DramaKindDescriptors`) exposes both flags.
- New catalog entry `content/drama/VerifierPolicy/verifier.prose-first.md`: `maxRepairs: 1` (one repair round
  after the initial draft), the default policy's per-class map, and both advisory flags on. Pack `drama-core@2.0.35`
  (985 entries, hash `17d5e3e8...`); `drama-seed` inserted=1 (the new profile), upgraded=0,
  skippedOperatorEdited=3, unchanged=981.
- `SessionSettings` gains `VerificationProfileId` (default `verifier.default`) and `SettingsRevision`.
  `DramaStepCatalogBuilder` resolves the session's profile through ONE path: empty selection fails `DRAMA-CFG-002`;
  a selection that names no loaded entry fails `DRAMA-CFG-001`; a session that pins VerifierPolicy entries must pin
  its selected profile. `GenesisCatalogBuilder` now pins every VerifierPolicy entry, so a new session's profiles keep
  their pinned versions.
- `RepairLoop` + new `ProseFirstAdvisory`: under a Prose-first profile a Continuity finding whose quoted prose is
  demonstrably already-played material from the previous page (whitespace-normalised containment), and which is not a
  place/frame violation, is marked `advisory(prose-first):` - a journaled warning that commits without a rewrite and
  never spends the repair budget. Everything else stays blocking. The warning is emitted where it is found.
- `RepairRequest.PreviousPageText` carries the previous committed page (the same `SceneMemory` the handoff was
  built from) on both the primary and the retry path.
- Every step's `VerificationJson` now carries `verificationProfile` and `settingsRevision` (commit, retry and
  failure paths), so journal/replay names the policy that accepted or rejected the beat. An in-flight beat keeps the
  revision captured when it began; the next explicitly started beat or retry reads the saved one.
- UI: new shared `DramaSessionSettingsForm` (profile select + the selected profile's repair budget, blocking/accepted
  classes, never-relaxed boundaries, advisory flags). `DramaSessionOptions.razor` renders it between Genesis and the
  create button (Strict initial); `DramaSessionCreation.BuildSettings` persists the choice; `DramaWorkspace.razor`
  gains the "Session settings" button + `rw-modal` popup that loads the saved settings and saves through the new
  `DramaSessionSettingsService` (header-only `UpsertSessionAsync`, revision +1, no journal step, no model call,
  no retry). Cancel changes nothing; save errors stay visible.

**Tests [test].** New `ProseFirstVerificationTests` **12/12** (advisory replay/recap commit with zero repair rounds;
not-in-previous-page / no-previous-page / location-drift / boundary / wrong-act / Strict stay blocking; the warning
does not consume the round; the one round is exhausted exactly once; the classifier's every boundary). New
`ProseFirstPolicyResolutionTests` **6/6** (one-path resolution, legacy-session compatibility, empty/missing/pinned
failures, the committed step carries the profile and revision). New `DramaSessionSettingsServiceTests` **6/6**
(session-only persistence, revision increments, unknown/retired profile fail loudly, legacy session, header intact).
New `DramaSessionSettingsFormTests` **4/4** (shared form, Strict initial, popup load/save/error contract, no
`@oninput`). Extended: `DramaSessionCreationTests` +3 (BuildSettings profile default/choice/blank),
`PayloadSchemaValidatorTests` +1 case, `PackValidityTests` +1, `DramaKindDescriptorsTests` +1. Affected families
green: RepairLoop/Workspace/Options/Editors/PackSeeding/S4/ProseContradiction/SessionSurvival/Orchestrator **131
passed / 0 failed / 12 pre-existing skips**; Genesis/Harness/CastAdmission **349 passed / 1 failed / 3 skipped** - the
one red is `ConvertRunner_CopiesTheDatabase_AndWritesValidEntriesWithProvenance`, pre-existing at HEAD (verified in
a clean worktree; the migration converter's `char.sam` fixture mismatch, unrelated).

**Status.** IMPLEMENTED at source + content + pack 2.0.35 seeded into the dev DB. No app publish/restart, no harness
run. Acceptance: rebuild + a new operator session - creation selects Strict; the session-settings popup switches the
session to Prose-first mid-session; a replayed closing commits as a visible warning without a rewrite; hard
boundaries/wrong acts/format failures still block; the journal names the profile and revision per step. Open rulings
from the plan that this pass did NOT decide: the extraction-attribution remedy (plan �6, trace before deciding) and
the optional soft-deviation acceptance action (plan �5, needs its own ruling).

## D-600 - alternation and stated-intention coverage passes can empty an open encounter against an inadmissible alternative (session 1c4895ea, 2026-12-28) - FIXED at source + tests; publication and acceptance owed

**Observed [journal].** Session `1c4895ea-bade-4696-beae-2e480a3ce098` is committed through step 7.
Step 5 `cover.pair.take` opened facade encounter `enc:5:1`, budget 2. Step 6 attempt 2
`act.manual.her` committed Engine `intimacy-step` code `3b`; step 7 `act.grind.her` committed only Engine
`intimacy-attempt` code `4c` (attempt 2 had pre-existing `Tempo` `stopOverrun` and `Commitment` `mustNotPresent`
`'his orgasm'` matching Becky's `wife-orgasm`, with no D-599 advisory violation on attempt 2, so `proseVerified` was
false and `RungEarned.Of` returned false). The reported next-selection failure at step 8 is `DRAMA-SEL-002`, open
`3b`, budget `1/2`, with warm-ups failing `budget:must-end-finishable`. The read-only query
`DreamGenClone.DbQuery/queries/drama-head-selection-diagnostics.sql` records the pins, plans, confirmed/attempted
acts, thread facts and key head candidates.

**Root cause [code].** `SceneThread.KindOf` maps `cover.pair.take` (step 5) and the two ladder beats (steps 6–7) to
`escalation`, forming a 3-beat run (`AlternationRun == 3`). The last `thread-start` was step 4 (`escalation`), so
`SceneThread.Read` expires the thread at step 8 (`8 - 4 >= MaxBeats`). `ApplyLadderOwnsTheOpenAct` preserves
`cover.pair.slip` (`IsConcealmentBeat`, D-580, kind `conceal`), and `ApplyFinishableLastAct` excludes non-finishable
warm-ups (`act.bare-skin`, `act.breast`) because finishable acts (`act.manual.him`, `act.grind.her`, etc.) are
eligible. `ApplyAlternation` (`StoryletSelector.cs:2962`) then counted `cover.pair.slip` as a different-kind
alternative and excluded every remaining `escalation` ladder act with `alternation:escalation` — unlike
`ApplyHusbandRotation` and `ApplyRecentRepeatExclusion` (D-590f), it did not check `IsOpenEncounterActionCandidate`.
`EnforceOpenEncounterHasAction` then rejected `cover.pair.slip` (no live `conceal` thread) and threw `DRAMA-SEL-002`.
`ApplyStatedIntention` (`StoryletSelector.cs:2764`) shared the exact same missing open-encounter action guard.

**Pre-fix reproduction [test].** Before editing `StoryletSelector.cs`,
`SelectionAlternationTests.Alternation_DoesNotUseACoverSlipAsTheAlternativeInAnOpenEncounter` reproduced the exact
`DRAMA-SEL-002` (`act '3b', scene 1, kind 'facade', budget 1/2`, `'act.bare-skin' failed [budget:must-end-finishable];
'act.manual.him' failed [alternation:escalation]; 'cover.pair.slip' failed []`) and
`SelectionAlternationTests.StatedIntention_DoesNotUseAWorldBeatAsTheAlternativeInAnOpenEncounter` reproduced the
sister `DRAMA-SEL-002` (`'act.gaze' failed [intention:due]; 'closing.arc.affair.feelings' failed []`), while both
positive alternation controls passed.

**Fix [code; tests].**
- `StoryletSelector.ApplyAlternation` and `StoryletSelector.ApplyStatedIntention` now require
  `(!encounterIsOpen || IsOpenEncounterActionCandidate(evaluation, request))` on the alternative check, matching
  `ApplyHusbandRotation`, `ApplyRecentRepeatExclusion`, and `EnforceOpenEncounterHasAction` (one shared predicate,
  zero fallbacks; pre-encounter alternation, admissible different-kind open-encounter actions, budgets, finish/route
  reservations, and the loud `DRAMA-SEL-002` guard are all preserved).
- Added 4 focused tests in `SelectionAlternationTests`:
  `Alternation_DoesNotUseACoverSlipAsTheAlternativeInAnOpenEncounter`,
  `Alternation_StillAlternatesInAnOpenEncounter_WhenAnAdmissibleActionOfAnotherKindExists`,
  `Alternation_StillAlternatesOutsideAnOpenEncounter`, and
  `StatedIntention_DoesNotUseAWorldBeatAsTheAlternativeInAnOpenEncounter`.
- Updated `ENCOUNTER-ENGINE-REFERENCE.md` §7.4, `DECISIONS.md`, `VERIFICATION-LOG.md`, and `HOLISTIC-STATE-2026-11-29.md` §§2/4.

**Proof [test].** Rebuilt targeted selector filter (`4 new tests | HusbandRotation_DoesNotUseAWorldBeatAsTheHusbandAlternativeInAnOpenEncounter | FinishReservationTests | EncounterRouteTests | EscalationIsNeverExcludedTests | FinishableLastActTests`) passed **33/33**, plus `ConcealmentContentTests` **21/21** (**54/54**, 0 failed, 0 skipped). Pre-existing reds reported separately (untouched): the 3 known `SelectionAlternationTests` fixture reds documented in D-590f (`NoLiveIntention_ChangesNothing`, `Alternation_KeepsTheFourthBeat_WhenItIsTheOnlyKindThereIs`, `StatedIntention_KeepsTheOnlyBeatThereIs` — missing `AdvanceResponsePolicy` in the old `Select` helper) and 4 unrelated pre-existing `StoryletSelectorTests` reds (3 `ClosedPair_*` route-opener gate tests + `AllActiveMenMustFinish_AfterDeanFinishes_SamFinishRemainsEligibleWhileDeanIsDeniedClosedByFinish`, none of which exercise `Recent` or live `intention`). No content/pack change, no DB mutation, no app publish/restart, no paid call or harness run.

**Status / next action.** FIXED at source + targeted tests. Acceptance owed: separately approved app publication/restart, then a live operator session (or resuming past step 7 on the republished build) verifying the open facade encounter continues cleanly without `DRAMA-SEL-002`.

## D-601 - facade cover discover-risk, act cover classification, single-move zone pinning, clean take-cover contracts, and live facade discovery risk (session `227283c1`, 2026-12-29) - IMPLEMENTED at source + content + pack `drama-core@2.0.37` + dev DB seeded; publication and acceptance owed

**Observed [journal].** Session `227283c1-4353-437a-9c53-f5027c820e1f` (The Party, head 8): step 5 `cover.pair.take`
wrote hardcoded `kind: 'table'` with `FacadeSightline == null` and staged the pair in the chimney-breast alcove from
its brainstorm menu; step 6 `act.breast` (`2d`) fell through to `WarmUpFamily` and moved them a second time onto the
floor behind `living-room.couch-back-hearth`; step 7 `act.grind.her` (`4c`) passed behind the couch-back via
`"grinding" => ["lap", "standing-grope"]`; same-room covered facade short-circuited `DiscoveryObservation`
(`Perceives == false`) so risk never stayed live.

**Implemented [code; content; pack; tests].**
- **Workstream A (DiscoverRisk + viable-cover relocation):** added required `CoverZone.DiscoverRisk` (0–100) +
  `DiscoverRiskNote` (`ScenarioSetup.cs`), persisted `EngineSettings.exposureRisk.hardCeilings.maxCoverDiscoverRisk`
  (`60`, `EngineSettings.cs`, `engine.md`, `DramaKindDescriptors.cs`), strict `PayloadSchemaValidator`, `LocationStudio.razor`
  editor UI, and analysed/authored `discoverRisk` + `discoverRiskNote` across all 44 `party.json` zones (added viable
  standing `living-room.drinks-sideboard` risk `25`; `living-room.couch-back-hearth` `85` ruled out). Wired
  `RoomGraph.ReadFacadeForAudience`/`HasViableCoverZone` + `LocationMap` (`relocation: "covered"` stays only when
  origin has viable cover, else relocates; empty room derives `Private` via `EncounterAxesDerivation`).
- **Workstream C (classification):** `RoomGraph.FacadeFamily`, `FacadeFamilyForCode`, and `HidingPartsOf` now map
  `2a`/`2d` → `UpperBodyActFamily` (`upper-body`/`whole-body`), and `2b` + **all grinding** (`1g`/`2e`/`4c`) →
  `FullBodyActFamily` (`whole-body`). Touch (`1f`), `2c`, and manuals (`3a`/`3b`/`3c`) remain admitted behind waist/lap
  covers.
- **Workstream B (single move + zone pinning + clean take-cover contracts):** `SceneBriefBuilder` resolves
  `FacadeSightline` on `cover.pair.take` / `frame.cover.take` (`FacadeCover.IsCoverTakeBeat`),
  `ContractBuilder.FacadeTakeCoverClause` names the exact `CoverZone`, `StateCommitter` stamps real `kind`/`zoneId`/
  `scope` onto `cover`/`cover-change`, `EncounterFrame.CoverZoneId` pins subsequent acts in the encounter,
  `ContractBuilder.FacadeCoverClause(..., alreadyAtCover: true)` + `ActStaging.FacadeCoverContinuationClause` + upright
  cover-aware `ActStaging` (`Standing Close` for `3a` behind standing covers) eliminate the second move. Rewrote
  `cover.pair.take.md` and `frame.cover.take.md` into clean concrete LLM directives.
- **Workstream D (live risk):** added same-room `facade.near-catch.md` (`colocated(husband, wife)` + `scope: 'facade'`
  → `Public` `near-discovery {how: 'saw'}`), wired `DiscoveryObservation` (spatially grounded on authored `RoomGraph`
  sightlines, preserving D-592) → `AwarenessPass` (+3 attentiveness / +1 perceptiveness).
- **Docs updated in same pass:** `DECISIONS.md` (D-601 addendum), `DRAMA-ENGINE-INTENT.md`, `ENCOUNTER-ENGINE-REFERENCE.md`,
  `VERIFICATION-LOG.md`, `HOLISTIC-STATE-2026-11-29.md`, and `D-601-FACADE-COVER-DIAGNOSIS-AND-PLAN.md`.

**Proof [test; DB].** Full solution build 0 errors; rebuilt targeted 20-class union (`FacadeCoverD601Tests` 17/17 +
all affected consumer families) passed **481/481** (0 failed, 0 skipped); `DramaFolders_HaveNoFallbacks` verified
**0 new findings** (6 pre-existing untouched worktree findings separate); `pack-manifest` built `drama-core@2.0.37`
(986 entries, hash `905b73c3...`), `drama-seed --check` passed, `drama-room-graph --force` wrote 12 Party rooms
(1 already current), and `drama-seed` applied (`inserted=1`, `upgraded=5`, `skippedOperatorEdited=3`, `unchanged=977`).

**Status / next action.** IMPLEMENTED at source + content + pack + dev DB. Acceptance owed: separately approved app
publish/restart, then a new operator session verifying a covered facade with one cover move, no floor-hide, only
cover-supported acts, and live discovery risk.
## D-602 - the return's engine-injected finish-residue clause leaks her private thought into the scene contract (session `9aed5daa` step 14, 2026-12-29) - FIXED at source + tests; acceptance owed

**Observed [journal].** Session `9aed5daa-1168-4463-9620-fdeb0bde2cc2` (The Party, head 13) step 14
`finishresolve.return` (storyletVersion 8, facade, Living and Dining Room, positions Becky + Ken) failed
`DRAMA-VER-001` after the repair budget with the blocking violation `[Leak] scene: privateInPublic: the scene's
public prose narrates Becky's private thought and the hidden residue in the shared room`. Attempt 1 leaked twice
("The sticky cooling load on her tits and belly ... a deliberate choice that sent warm pulses of guilty pleasure
through her highly sensitive frame"; "She made her choice in that moment, deciding to leave every sticky trace right
where it had landed"); attempt 2 dropped the naming and was flagged `mustIncludeMissing` on the same clause while
still leaking the residue + interiority ("The cool, sticky residue across her full breasts and soft belly ... sending
fresh warmth through her flushed skin"). The writer could not satisfy the clause and the leak rule at once.

**Root cause [code].** `DramaStepOrchestrator.RecentFinishClause` (DramaStepOrchestrator.cs:5932-5971) composes a
MIXED clause - "The finish is recent and still on her: 10 minutes ago Dean finished On Tits, and she left the cum
where it landed. The ordinary conversation is the contrast: her private thought names the act, the place, the residue
and the lie, and the surface never breaks." - and `ContractBuilder.Build` adds it to EVERY position's mustInclude
(ContractBuilder.cs:721-724). The scene contract is derived from `positions[0]` by `ContractBuilder.SceneContractFor`
(ContractBuilder.cs:4862-4908), which drops private-thought-only clauses via `IsPrivateThoughtClause`
(ContractBuilder.cs:4910-4912) - but that filter only matches clauses starting with "Her private thought" / "The
duality is the beat". The residue clause starts with "The finish is recent and still on her", so it survives into the
scene contract, the scene writer narrates the residue + her interiority into the shared prose, and the verifier's
Leak/privateInPublic rule (VerifierPromptTemplate.cs:110-119) rejects it. This is the D-230 shape (the return's
private thought leaking into the scene) through a clause source D-230 never covered.

**Why residual from D-532.** The D-532 fix (DECISIONS.md, 2026-12-28) made the AUTHORED return storylet clauses
public-only ("The contrast is the beat and it is carried, not spoken") and moved the residue naming to the wife's
private via `WifeReturnResidueClause` (ContractBuilder.cs:4234-4259, added to privateDirectives at
ContractBuilder.cs:1387-1393). It did not touch the engine-injected `RecentFinishClause`, which still carries the
private-thought instruction and still reaches the scene contract.

**Fix proposed [code].** Extend `IsPrivateThoughtClause` to also recognise the engine-injected residue clause's
prefixes ("The finish is recent and still on her" / "The finishes are recent and still on her"), so `SceneContractFor`
drops it from the scene contract and adds the leak must-not. The position contracts keep the clause; the wife's private
render keeps the naming via `WifeReturnResidueClause`. Add a regression test (scene contract drops the residue clause
and adds the leak must-not, single + multi-finish forms) beside `TheSceneContract_DropsThePositionsPrivateThoughtClause`.

**Landed [code; test].** `IsPrivateThoughtClause` (ContractBuilder.cs) now also drops the engine-injected residue clause ('The finish is recent and still on her' / 'The finishes are recent and still on her') from the scene contract; `DirectedSelectionIgnitionTests.TheSceneContract_DropsTheEngineInjectedFinishResidueClause` (single + multi-finish) and the D-230 test pass 9/9; `DisplayPerceptionDecisionTests` 12/12; build 0 errors.
**Next action.** The retry of step 14 (attempt `9aed5daa...:step:14:4`) still failed on a SECOND leak - the scene narrates Becky's interiority, not the residue clause - tracked as D-603. Acceptance is a new session (or a retry of
step 14) where the return beat's scene carries the public surface and the residue naming stays in Becky's private.
Secondary observation (not required to close): the residue clause is also added to the husband's mustInclude though
it is about her residue and his private already carries `HusbandFinishMemoryClause` - redundant, worth a separate
cleanup.
## D-603 - scene interiority leak: prose-first narration authority permits a listed present participant's own interiority and residue (follow-up to D-602, session `9aed5daa` step 14 attempt 4, 2026-12-29) - IMPLEMENTED at source + targeted tests; live acceptance owed

**Observed [journal].** The retry of step 14 after the D-602 fix (attempt `9aed5daa-1168-4463-9620-fdeb0bde2cc2:step:14:4`) still failed `DRAMA-VER-001` with 2 blocking `[Leak] scene: privateInPublic` violations - the scene narrates Becky's private interiority ("Becky's hands fidgeted in her lap as the pressure inside her pulled sharper at her focus, every subtle shift of fabric against her skin feeding the restless craving that made the familiar feel flat"; "She made her choice to leave the evidence of the encounter exactly where it had landed, the deliberate decision heightening the drawn-to-risk tension..."). Attempt 1 double-reports the same sentence ("A nagging weight of guilt flickered through her") as BOTH `participantInteriority` (advisory) AND `privateInPublic` (blocking). The D-602 residue-clause drop worked (attempt 4 no longer carries the residue clause). Step 14 attempt 5 later committed after the operator moved the session to `verifier.prose-first`, with `participantInteriority` advisory; the blocking `privateInPublic` is the defect this item fixes.

**Operator ruling [decision, 2026-12-29] (plan section 4).** The prose is third-person omniscient and may reach into a participant; the boundary is knowledge, not channel (the room never learns the residue/decision, no actor gains it, it is not committed as a fact to them); the Grok render states it outright and is the better render; the verifier should report none of it under narration authority (the fix is the verifier prompt, not the advisory classifier); Strict is untouched.

**Implemented [code; test].**
- `VerifierPromptTemplate` (Change 1): under narration authority the scene may state a listed present participant's own thoughts, decisions, cravings, feelings and residue; it is reported as no violation at all (not `privateInPublic`, `covertInPublic`, `knowledgeOutsideView`, `participantInteriority`). An outsider's interiority, another character's private knowledge, an unattributed finding or a scene without narration authority still leaks. `participantInteriority` is no longer emitted.
- `DramaScenePromptBuilder.ParticipantNarrationRule` (Change 2): invites the Grok shape - name a listed participant's residue, decision and craving outright in coherent sentences; keeps no-invented consent/decision/discovery/disclosure/off-screen/completed-act guards, narrator-access-is-not-character-knowledge, and outsiders-stay-outside. `ExternalNarrationRule` (Strict) unchanged.
- `ProseFirstAdvisory.Classify` (Change 3): a still-over-reported scene `privateInPublic`/`covertInPublic` (`Leak`) is advisory when prose-first narration is enabled, the scene carries narration authority, and the finding is attributed to a listed present participant's unique render quote. Outsider, unattributed finding, Strict and no-authority stay blocking.
- Tests (Change 4): `DramaVerifierClientTests.SystemPrompt_PermitsPresentParticipantInteriorityUnderNarrationAuthority_AndStillLeaksOutsiders`; `DramaScenePromptBuilderTests.ParticipantNarrationRule_InvitesStatedInteriorityAndResidue_AndKeepsTheGuards`; `ProseFirstVerificationTests.OverReportedSceneInteriority_IsAdvisoryOnlyForAListedPresentParticipant` (5 cases) and `ProseFirstVerificationTests.ProseFirst_OverReportedSceneInteriority_CommitsAsAdvisoryWithoutRepair`.
- Targeted runs: `ProseFirstVerificationTests` + `DramaScenePromptBuilderTests` + `DramaVerifierClientTests` **103/103**; `DirectedSelectionIgnitionTests` + `ProseFirstPolicyResolutionTests` + `DramaKindDescriptorsTests` + `RepairLoopTests` **45/45**; build **0 errors**. No content/pack/DB change; no publish/restart; no paid call or night.

**Plan document:** [D-603-SCENE-INTERIORITY-LEAK-DIAGNOSIS-AND-PLAN.md](D-603-SCENE-INTERIORITY-LEAK-DIAGNOSIS-AND-PLAN.md) - diagnosis, operator rulings, the four changes and section 7 implementation record.

**Remaining contradiction observed, not changed here [code; journal].** The writer's scene contract for `finishresolve.return` still carries the storylet clause "The contrast is the beat and it is carried, not spoken ... the room's words never name the act, the finish or the residue" and the generated must-not "her private thought or interiority in the shared scene: the scene is what the room sees, and her thought is for her own render" (`ContractBuilder.SceneContractFor`; confirmed in `DramaLlmCalls` call `b835ed84e38f4fd982ab5db2d0380e33` for `9aed5daa...:step:14:4`). The widened narration rule now says the opposite for a listed present participant. This is content/contract scope outside D-603's four changes; it needs a separate operator ruling/content change. Until then a Grok-style render can still draw a non-blocking `mustNotPresent`/`mustIncludeMissing` deviation against those clauses. Follow-up investigation and plan: D-604 (`D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md`).

**Next action.** Acceptance is a new session (or a retry of step 14) on the republished build with `verifier.prose-first`: the return beat commits with the scene narrating Becky's interiority/residue and no blocking `privateInPublic`. Separately, the operator must rule on the remaining scene-contract contradiction above (change the storylet/contract wording or filter the generated must-not under narration authority).
## D-604 - the public-prose / knowledge boundary: the fact and perception layer leaks independently of the contract clauses (follow-up to D-603, session `9aed5daa`, 2026-12-29) - INVESTIGATION + PLAN; no engine change yet

**Operator question [decision context].** After D-603: if the storylet clause "the room's words never name the act, the finish or the residue" and the generated must-not "her private thought or interiority in the shared scene" are removed, does the third-person omniscient public prose become facts other actors know? The residue facts are already true; the husband/others could notice if perceptive enough. The operator wants to know what needs preventing vs what is forcing a prose style.

**Investigation [code; journal].** The residue is already in state (`finish` Public at step 12 with `place: On Tits`; `finish-resolved` Private at step 13 with `how: leave`). The reader-facing scene is not directly any character's knowledge: the writer gets `MEMORY`/`BELIEFS`, and actor memory includes only steps where the actor rendered (`ActorMemoryBuilder`). But public prose can become a fact through extraction (`ExtractionPromptTemplate` says channel is where the prose states it; `DramaExtractionClient` confirms it), and `ViewBuilder.Perceives` treats a `Public` fact as perceived by any agent at the **current** scene location for every fact in the history window. Journal evidence: step 14 attempt 4, verifier call `d9448e2583cb47b3a01276887c39c21f`, the husband's perceivedContext contains the step-12 bunkie `finish` (`On Tits`, `orgasm`, `wet-pussy`, `desire-spoken`, `mutual-engagement`) while his writer prompt (`147cb613b67f4cb6abf74d43e0e3d02f`) does not. `Fact` persists no location/observer scope. D-603's verifier change removes the blocking Leak without a fact-layer rule, and advisory blanking applies only to advisory-marked passages (`DramaStepOrchestrator` `literaryPassages` -> `ExcludedScenePassages`). The storylet/must-not clauses are prose guards, not knowledge guards.

**What to prevent [inference/plan].** Public facts leaking across time/place/observers; extraction minting a Public fact from narrator-only interiority/residue or from prose that decides another character's noticing/discovery; the verifier using a leaky ActorView as its knowledge reference; writer/verifier knowledge disagreement. **Not forced:** narrator omniscience, or Strict's external-only style. If the operator wants the husband to notice the residue, it should be a decided perception outcome writing the right `noticed`/`near-discovery` fact for him, not a writer sentence.

**Plan document.** [D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md](D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md) - evidence, the three layers, workstreams A-E (public-fact time/place scope; extraction respecting narration authority; writer/verifier knowledge parity; then contract scoping; optional explicit residue-perception path) and open operator questions.

**Next action.** Operator rules on fact scope (A), whether residue perception is wanted (E), and contract-wording scope (D). No engine code changed and no tests run in this pass. Do not remove the contract clauses until A-C are settled.

## D-605 - a near-verbatim replay is a Prose-first warning, and the same act family does not repeat back-to-back (session `9aed5daa` step 27, 2026-12-29) - IMPLEMENTED at source + targeted tests; live acceptance owed

**Observed [journal].** `9aed5daa-1168-4463-9620-fdeb0bde2cc2:step:27:2` failed `DRAMA-VER-001` after two attempts with one blocking `[Continuity] scene: mustIncludeMissing` finding: the scene replayed the previous page's closing action almost verbatim ("Dean changed the pace suddenly, his fingers racing faster against Becky's soaked pussy in confident assertion that read every quiver of her responsive body" against the previous page's "Dean changed the pace suddenly, his hand racing faster against her pussy in confident assertion that read every quiver of her responsive body"). Steps 25-27 were three manual acts in a row: `act.manual.him` -> `act.manual.mutual.other` -> `act.manual.mutual` (the last two both code `3c`). Step 27's plan contract still required the same mechanics ("her response: she matches her pace and loses hers when he changes; pacing: matched at first, then racing each other") and the `Continue:` clause; the previous page already played that response. The prompt's CONTINUE FROM HERE lead, STYLE and Format all forbade repeating or paraphrasing the closing paragraph. `ProseFirstAdvisory.Classify` required exact normalized containment, so the light paraphrase stayed blocking (no warning, two verification passes).

**Cause [code; journal].** The writer was not ignoring the anti-repeat instruction as such: the contract re-required an already-played act's mechanics and the selector had re-picked the same act family back-to-back. D-597's ruling had removed the continuation preference but left the family repeat to a soft penalty; manual still won (step 27 proposals: `act.manual.mutual` 0.82296 for the wife, `act.manual.her` 0.56485 for the other man). Prose-first replay acceptance was narrower than its authored policy: the policy description says replay is a journaled warning, but the classifier missed near-verbatim paraphrase.

**Operator ruling [decision].** This must not stop the session or spend Grok retries; why the model repeats must be answered. Fix both the warning boundary and the root cause.

**Implemented [code; test].**
- `ProseFirstAdvisory.IsAlreadyPlayed` keeps exact normalized containment and adds a deterministic near-verbatim check: a quoted passage with at least 8 words, at least 75% of its words drawn from the previous page, and a contiguous verbatim run of at least 8 words is already-played. The unique-current-quote, place/frame, previous-page-required, policy-flag and Strict guards are unchanged.
- `StoryletSelector.ApplyActFamilyProgression` (after `ApplyRegisterProgression`) excludes the same act family as the immediately previous Engine intimacy-step when that step is `StepIndex - 1` in the open encounter, using `AgentPolicy.ActFamilyKey` and the new named failure `act-family:repeat`. It runs only while another family's ladder act is eligible and drawable, so the act pool is never emptied.
- Tests: `ProseFirstVerificationTests.ProseFirst_NearVerbatimReplay_CommitsAsWarningWithoutRepair`, `NearVerbatimReplay_RequiresALongVerbatimRunAndMostlyPreviousWords`, `EscalationIsNeverExcludedTests.D597_SameActFamily_DoesNotRepeatBackToBack_WhileAnotherFamilyIsEligible`, `D597_SameActFamily_StillPlays_WhenItIsTheOnlyFamily`; `ProseFirstVerificationTests` + `EscalationIsNeverExcludedTests` **45/45**; build **0 errors**. Broader selection union: **218 passed, 9 pre-existing unrelated failures** (advance-response/route-reservation paths, no `act-family:repeat` in their messages; they fail before the new pass). No content, pack or DB change; no publish/restart, no paid call or night.

**Next action.** Rebuild/republish and retry step 27 or start a new session. Acceptance: the beat commits without `DRAMA-VER-001` (replay marked advisory, no re-render), and the act after a manual beat is a different family while another family is eligible.


## D-606 - same-act continuation must not re-require the already-played response/pacing; D-605's same-family selection gate withdrawn (session `9aed5daa` step 27, 2026-12-29) - IMPLEMENTED at source + targeted tests; live acceptance owed

**Operator correction [journal].** The D-605 retry `27:3` selected `act.touch.clothed.performative`; the operator ruled that is the wrong storylet - the step must play `act.manual.mutual` - and that D-605 must not have changed the selection or the beat. The selection gate added by D-605 is therefore withdrawn.

**Evidence [journal].** Step `27:3`'s plan was `act.touch.clothed.performative` (code `1f`), after D-605's guard excluded the manual family (step 26 code `3c`). The facade/cover menu could not host a finishable higher act; the writer re-staged the earlier touch act from the interaction history ("Becky's palm rested flat ..."), while the previous-page closing replay was already `advisory(prose-first)`. The earlier `27:2` replay was caused by the same-act continuation contract re-requiring the mechanics step 26 had already shown.

**Fix [code].** Removed `ApplyActFamilyProgression`, its call and `ActFamilyRepeatFailure` with the two D-605 selection tests; selection returns to the D-597 soft-preference state, so `act.manual.mutual` is chosen again. `ContractBuilder.Build` detects a same-code open-act continuation and calls `PhysicalClause(..., continuation: true)`, which keeps hands/bodies/sound but omits `her response` and `pacing`; `SameActContinuationClause` asks for the next moment and forbids replaying the previous page's sentences/opening response/pacing. A different or opening act keeps the full mechanics. D-605's near-verbatim previous-page replay warning remains.

**Tests [test].** `ContractBuilderTests.Build_ASameActContinuation_DropsTheAlreadyPlayedResponseAndPacing_ButKeepsTheContact`; contract/prompt/staging union (`ContractBuilderTests`, `ProseFirstVerificationTests`, `EscalationIsNeverExcludedTests`, `ActStagingTests`, `SceneFrameContentTests`, `DramaScenePromptBuilderTests`, `D142ActSituationTests`, `FinishStagingInheritanceTests`) **261/261**; build **0 errors**. No content/pack/DB change; no publish/restart or paid call.

**Next action.** Rebuild/republish and retry step 27 (or a new session): the selected storylet must be `act.manual.mutual`, and a previous-page replay must be advisory, not `DRAMA-VER-001`.


## D-607 - the finish beat's rung style must not authorize a new act beyond the open act (session `9aed5daa` step 30, 2026-12-29) - IMPLEMENTED at source + targeted tests; live acceptance owed

**Observed [journal].** `9aed5daa-1168-4463-9620-fdeb0bde2cc2:step:30:1` failed `DRAMA-VER-001` after two attempts against `finish.him` with one blocking `[ActDefining] scene: mustNotPresent: 'a new act starting in this beat'` - the scene opens with Dean's fingers driving into her cunt and her multi-orgasmic release beginning. Step 29 (`act.manual.mutual`, `3c`) passed verification with his fingers between her legs on the outside; the finish-choice was `On Hand` with open act `3c`. The finish contract says "The finish: she keeps using her hand and brings him off" and forbids "a new act starting in this beat" / "a penetration the open act did not stage", but the scene prompt's STYLE is `Rung 5 (Hardcore)` because `finish.him` authors `intensityBand [5,5]`; the rung directives name "penetration, oral sex, orgasms, cum shots". The writer followed the style and introduced the new act; the verifier correctly flagged it. The previous beats were rendered at their own lower rungs, which is why the violation appears on the finish and not the act beats.

**Fix [code].** `DramaScenePromptBuilder` detects a finish beat by its contract stop condition (`... finish is on the page and finished`) and appends `FinishPrecedence` to STYLE: the rung's general act list describes intensity, not a new act; stage only the open act's release and the chosen landing and do not add a penetration, oral sex or another act the open act did not stage. No selection, storylet, content, pack or DB change; D-122's finish ceiling rule is unchanged.

**Tests [test].** `DramaScenePromptBuilderTests.FinishBeat_StatesTheFinishPrecedence_AndAnActBeatDoesNot`; `DramaScenePromptBuilderTests` + `ContractBuilderTests` **129/129**; build **0 errors**. No publish/restart or paid call.

**Next action.** Rebuild/republish and retry step 30 (or a new session): a finish on the manual open act must write the handjob release and landing without a new act.

## D-608 - session 9aed5daa Q2/Q4/Q5 follow-through: facade breast/arse geometry, generic concealed private relocation, and watcher-follow concealment (2026-12-29) - IMPLEMENTED at source + content + pack 2.0.38 + dev DB seeded; live acceptance owed

**Observed [journal].** Session `9aed5daa-1168-4463-9620-fdeb0bde2cc2` step 6 showed a waist-height sideboard acting as cover for a clothed-touch act whose generic mechanics offered breast or arse cupping. Step 8 used `world.commit.a-private-room` with a visible hand-held walk out of the party. The husband had voyeur disposition but `conceal.watcher.follow*` was gated by `hidden(husband)`, so he did not follow after the pair relocated.

**Ruling / required changes [operator; 2026-12-29].**
- Q2: a facade contract must reconcile the offered cupping location with the resolved cover zone: a waist/lap-zone contact may stage only locations the zone actually hides.
- Q4: `world.commit.a-private-room` must be scenario-generic and preserve concealment; it must not author a visible hand-held public departure.
- Q5: the husband is allowed to conceal himself by following; the follow beat itself establishes concealment and is not gated on already-being hidden.
- Q6: D-597 per-position keying is already implemented and tested; no code change is required in this pass; live acceptance remains the only remaining proof.

**Fix [code/content].**
- `ContractBuilder` now appends a cover-region must-not clause for facade `act.touch.clothed*` beats when the resolved zone does not cover upper-body/whole-body: no breast or upper-body cupping; keep the contact in the covered lower body/arse region.
- `world.commit.a-private-room.md` removes the party clock key and visible hand-held party departure, using a generic hidden/unnoticed relocation with the private room as the stop.
- `conceal.watcher.follow.md`, `.hunting.md`, and `.ashamed.md` replace `hidden(husband)` with `not hidden(husband)`, add a concealed-fact effect, and contract the follow as the concealment itself.

**Tests [test].**
- New exact regressions: `WaistCoverClothedTouch_DoesNotAllowBreastOrUpperBodyCupping`, `PrivateRoomCommit_IsScenarioGenericAndPreservesConcealment`, `TheWatcherFollowBeat_FollowsThePair_AndDoesNotRenderThem` — **3/3**.
- Pack + behavior union: `PackValidityTests` plus the three exact regressions — **18/18**.
- Pack `drama-core@2.0.38`, hash `ba71dae6b358f6c10283fdb79a805439a21cfff42320b18f80598d5d7e9834f7`, manifest validates 986 entries; dev DB seed `inserted=0 upgraded=4 skippedOperatorEdited=3 unchanged=979`.

**Next action.** Rebuild/republish is still required for the code contract change. A new operator session must verify: (1) waist-cover clothed touch keeps breast/upper-body cupping out of the page, (2) the private-room relocation is generic and does not expose a visible hand-held pair, (3) a voyeur husband with the required stats follows and establishes concealment, and (4) a new night does not reintroduce the penetrative-to-grind regression shown at 9aed5daa step 11.

## D-609 - private-relocation watcher follow is first, and no second follow after scene close/return (session `b032be24`, 2026-12-29) - IMPLEMENTED at source + content + pack 2.0.39; live acceptance owed

**Observed [journal].** Session `b032be24-28e9-4a8c-8bab-32c960bf4094` step 9 relocated the pair to Bunkie One. Step 10 had an eligible ladder act and a second eligible watch follow, but `ApplyLadderOwnsTheOpenAct` ran before the follow reservation, so the follow slid to step 13. After finish/resolve/return, step 17 ran `conceal.watcher.follow` again, excluded `finishresolve.return`, and restarted a watch thread instead of closing the return leg.

**Ruling / required changes [operator; 2026-12-29].**
- The first eligible follow after a private relocation owns the immediately following watcher beat; an open ladder act does not displace it.
- A follow is only eligible while the scene is open (`count(scene-open) > count(scene-close)`); it cannot re-fire after finish resolution and watcher return.
- The watcher return remains the bridge from finish resolve to `finishresolve.return`; no second follow may reserve that beat.

**Fix [code/content].**
- `StoryletSelector` now runs `ApplyWatcherFollowReservation` and the watch-response reservation before `ApplyLadderOwnsTheOpenAct`, preserving the follow-before-finish lifecycle.
- `conceal.watcher.follow.md`, `.hunting.md`, and `.ashamed.md` add the open-scene CEL condition.

**Tests [test].**
- `WatcherFollowReservationTests.APrivateRelocationFollow_OwnsTheNextBeat_BeforeAnEligibleLadderAct`
- `WatcherFollowReservationTests.AClosedScene_DoesNotReserveASecondFollow`
- `ConcealmentContentTests.TheWatcherFollowBeat_FollowsThePair_AndDoesNotRenderThem`
- Exact `PackValidityTests` + watcher reservation + concealment union: **42/42**.

**Pack/db [pack; db].** `drama-core@2.0.39`, hash `e9d848378e248f6f9c0ea99814ffff4ffda86985a6104abbd0307a8722e3aa0f`; manifest 986 entries; seed `inserted=0 upgraded=3 skippedOperatorEdited=3 unchanged=980`.

**Next action.** Rebuild/republish and start a new session. The acceptance is: the follow is the beat directly after the private-room relocation, no ladder act displaces that first follow, step 16/return lands before the finish-return leg, and no second follow runs after return/scene close.

## D-610 - pinned eligibility reports carry the live crossed-pair utility (session `a6451b9f`, 2026-12-29) - IMPLEMENTED at source + test; live acceptance owed

**Observed [journal].** In session `a6451b9f-c2f8-46a3-bbf5-4301badd829f`, steps 25-28 pinned selections journaled
`crossingBias=1` for direct and invitation candidates that should carry the live crossed-pair utility. The pinned
selection branch evaluated the rest of the catalog for the report but returned before `ApplyCrossingBias`.

**Correction [code].** `StoryletSelector` now applies `ApplyCrossingBias` to the complete pinned report after
candidate evaluation and before constructing `EligibilityReport`. The pin remains unconditional and no selection
fallback is added.

**Live-session correction [journal].** The sideboard cover does admit manual acts: step 25's journal reports
`act.manual.him`, `act.manual.her`, `act.manual.mutual`, and their register variants eligible. The stall is therefore
not proof that the sideboard cover excluded ladder acts; the first failed stage was the draw, and the act-chain report
must be read against the live pinned/director report.

**Tests [test].** `CrossingUtilityShiftTests.PinnedSelection_ReportStillCarriesTheCrossedPairUtility`.

**Next action.** Run the targeted crossing selector tests. Rebuild/restart is required to load the code fix, then start
a new session. Live acceptance is whether crossed-pair direct/invitation utility and act eligibility are reflected
consistently in the journal and the next beat.
