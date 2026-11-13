# B-170 Slice S2 - Tasks

Spec: `SLICE-S2.md`. Contracts: `DATA-MODEL.md` (section numbers below are DATA-MODEL sections unless stated).
Content: `CONTENT-S2.md`. UI: `EDITORS-S2.md`. Characters and genesis: B-193 DESIGN-SPEC. **Released after G1.**

## 0. Rules for every task

- Template fields (`IMPLEMENTATION-HANDOFF.md` section 7) are given compactly: each row names the files, the contract
  section, the tests, and the done condition; the phase notes give the behavior rules and diagnostics. Anything not
  stated is not decided by the coding agent: stop and ask.
- Drama folders follow `.github/instructions/drama-engine.instructions.md`: Domain code is pure (no I/O, no clock, no
  `Random`, no `double`), no fallbacks (the guard test's Drama scope is zero tolerance), every decision emits its
  debug event (section 13).
- Folders: Domain `DreamGenClone.Domain/RolePlay/Drama/<Area>/`; ports `DreamGenClone.Application/RolePlay/Drama/`;
  Infrastructure `DreamGenClone.Infrastructure/RolePlay/Drama/<Area>/`; Web `DreamGenClone.Web/Application/RolePlay/Drama/<Area>/`;
  UI `DreamGenClone.Web/Components/Pages/Drama*.razor` and `Components/Shared/Drama/`; tests
  `DreamGenClone.Tests/RolePlay/Drama/<Area>/`.
- Done when (every task): build green; full suite green (28 excused skips); guard and isolation tests green; listed
  tests added; no literal defaults; listed events emitted.
- Tasks marked **main** run live AI and execute only on the operator's main machine (O-17).

## Phase 2.0 - Verify seams

| Task | Title | Depends | Tier | Create / modify | Tests | Done when |
|---|---|---|---|---|---|---|
| T-S2-00 | Verify every seam S2 relies on and record it | G1 | strong | `specs/Planning/B-170-rp-engine-holistic-analysis/S2-SEAMS.md` | - | The file confirms (with file:line) or corrects: `IRolePlayStateRepository.StartTurnAsync` / `CompleteTurnAsync`; `ISessionService.SaveRolePlaySessionAsync`; `SceneImageTurnResolver` narrative detection; the image builders' phase input; `RolePlaySessionsList` routing points; the `SqlitePersistence` DDL insertion point; Model Manager listing of new `AppFunction` members; `RolePlayCreate` and `ScenarioEditor` insertion points; the NarrativePhase enum names used by `IntensityRung.imageNarrativePhase`. Any contradiction with `DATA-MODEL.md` goes to change control before 2.1 |

## Phase 2.1 - Foundations (Domain)

| Task | Title | Depends | Tier | Create / modify | Contract | Tests | Done when |
|---|---|---|---|---|---|---|---|
| T-S2-01 | Module scaffolding, DI extension, isolation test | 00 | cheap | `Web/Application/RolePlay/Drama/DramaServiceCollectionExtensions.cs` (`AddDramaEngine`), `Program.cs` (one call), `Tests/Architecture/DramaIsolationTests.cs` | `SLICE-S2.md` section 6 allow-list; ARCHITECTURE-V2 section 22.2 legacy type list | Drama code referencing a listed legacy type fails; legacy code referencing `*.Drama.*` outside the routing allow-list fails | Both directions enforced |
| T-S2-02 | Canonical JSON and state hash | 01 | cheap | `Domain/.../Drama/State/DramaJson.cs`, `StateHasher.cs` | section 0 (JSON, hash) | Round-trip; key order independence; decimal formatting invariant; known-vector hash | Tests green |
| T-S2-03 | Counter-based random streams | 01 | cheap | `Domain/.../Drama/Random/RandomStreams.cs`, `RngDraw.cs` | section 0 (Randomness), 6.2 | Known vectors; same seed + stream + index = same value; streams independent; every draw recorded | Tests green |
| T-S2-04 | State records | 02 | cheap | `Domain/.../Drama/State/*.cs` | sections 4, 6 | Construction, immutability (`with`), hash stability | Tests green |

## Phase 2.2 - CEL (B-182)

| Task | Title | Depends | Tier | Create / modify | Contract | Tests | Done when |
|---|---|---|---|---|---|---|---|
| T-S2-05 | Lexer, parser, AST with error positions | 01 | strong | `Domain/.../Drama/Cel/{CelLexer,CelParser,CelAst}.cs` | 5.2 | Table: every grammar rule, precedence, errors with line/column (`DRAMA-CEL-001`) | Tests green |
| T-S2-06 | Registry, contexts, type checker (V-001, V-002, V-003, V-009, V-010) | 05 | strong | `Cel/CelTypeChecker.cs`, `Cel/CelContext.cs`, `Catalog/DimensionRegistry.cs` | 5.1, 5.3, 5.7 | Unknown path, wrong type, `recent.*` outside Interest, `arc(...)` outside recognizers, `since` without `none:`, write to read-only path | Tests green |
| T-S2-07 | Evaluator (decimal) and functions | 06, 04 | strong | `Cel/CelEvaluator.cs`, `Cel/CelFunctions.cs` | 5.4 | Every function; `alone`/`together`/`sees`; `spouse` on unmarried -> `DRAMA-CEL-003`; division by zero | Tests green |
| T-S2-08 | Effects executor -> deltas | 07 | strong | `Cel/CelEffects.cs`, `State/StateDelta.cs` | 5.5 | `set`/`add` with Clamp and Reject; `believe`; `fact`; `milestone`; `cooldown`; `move`; deltas exact | Tests green |

## Phase 2.3 - Storage, validation, seeding

| Task | Title | Depends | Tier | Create / modify | Contract | Tests | Done when |
|---|---|---|---|---|---|---|---|
| T-S2-09 | Drama DDL | 01 | cheap | `Infrastructure/Persistence/SqlitePersistence.cs` (marked section) | 2.1-2.8 | `InitializeAsync` twice on a temp DB; every table and index exists | Tests green |
| T-S2-10 | Catalog store + pack-state repository | 09 | cheap | `Infrastructure/.../Drama/Persistence/{DramaCatalogStore,DramaContentPackStateRepository}.cs` | 2.1, 2.2; `IDramaCatalogStore` | Versions immutable; current = highest; retire; history; scope query | Tests green |
| T-S2-11 | Session, seed, journal, call, snapshot, projection repositories | 09, 04 | cheap | `Persistence/{DramaSessionStore,DramaJournalStore}.cs` | 2.3-2.8; `IDramaSessionStore`, `IDramaJournalStore` | Committed append is one transaction; unique committed index; head load = snapshot + deltas; failed attempts kept | Tests green |
| T-S2-12 | Payload records + per-kind schema validation | 06 | cheap | `Domain/.../Drama/Catalog/Payloads/*.cs`, `Catalog/PayloadSchemaValidator.cs` | 3.2 | One valid and one invalid sample per kind | Tests green |
| T-S2-13 | Catalog validator (V-001..V-014) | 12, 06 | strong | `Catalog/CatalogValidator.cs` | 5.7 | One failing fixture per rule with the exact message | Tests green |
| T-S2-14 | Content-pack reader / writer | 12 | cheap | `Infrastructure/.../Drama/Catalog/ContentPackFormat.cs` | 10 | Round-trip byte-identical; malformed front matter / two JSON blocks rejected; pack hash | Tests green |
| T-S2-15 | Seeder + Model Manager rows + `AppFunction` members + DbQuery `drama-seed` | 10, 14 | strong | `Infrastructure/.../Drama/Seeding/DramaContentSeeder.cs`, `AppFunction.cs`, `Program.cs` (startup call), `DreamGenClone.DbQuery/Program.cs` | 2.1 seeder rule, 11 | Insert / upgrade / skip-operator-edit / unchanged; missing `RolePlayGeneration` row -> `DRAMA-SEED-002`; existing Model Manager rows untouched | Tests green; startup log shows the report |
| T-S2-16 | Catalog resolver (scope inheritance, pinning) | 10 | cheap | `Web/Application/RolePlay/Drama/Catalog/DramaCatalogResolver.cs` | 2.1 inheritance; `IDramaCatalogResolver` | Scenario override wins and reports its source; missing pin -> `DRAMA-CFG-001`; `DramaConfigResolved` emitted | Tests green |

## Phase 2.4 - Content conversion (B-192; `CONTENT-S2.md`)

Rules: converters are deterministic and write pack files under `content/drama/`; L / G runs go through the harness
`convert` command on DeepSeek flash (`DramaContentConversion`) on the main machine; every output is validated before it
is written; nothing is hand-edited. A package's pack entries are committed only after phase 2.9's NS checks pass.

| Task | Title | Depends | Tier | Create / modify | Tests | Done when |
|---|---|---|---|---|---|---|
| T-S2-17 | Harness `convert` command | 14, 15 | strong | `DreamGenClone.SessionHarness/Convert/*`, `tools/drama-conversion/README.md` | Dry run with a fake client writes valid entries with provenance | Command documented |
| T-S2-18 | CP-1 deterministic converters (rungs, styles, rules-of-thumb map, roles, boundaries, the 48 legacy event types) | 14 | cheap | `Infrastructure/.../Drama/Migration/{ToneProfileConverter,StyleProfileConverter,RoleConverter,BoundaryConverter,EventTypeConverter}.cs` | Fixtures from the snapshot rows; byte-identical re-run (R-5) | Entries in `content/drama/` |
| T-S2-19 | CP-1 L: rules of thumb rewritten to moment-level notes; missing event descriptions (**main**) | 17, 18 | strong | `tools/drama-conversion/prompts/rules-of-thumb.md` | V-006 passes on outputs | Entries written |
| T-S2-20 | CP-2 ladder: D structure + L stop conditions (**main** for L) | 17, 13 | strong | `Migration/LadderConverter.cs`, `prompts/ladder-stop-conditions.md` | 32 entries; preconditions read only `intimacy-step` facts and state; crossing checks on the listed codes | Entries written |
| T-S2-21 | CP-3 presets and characters (D range rule + L text dimensions) (**main** for L) | 17, 13 | strong | `Migration/PresetConverter.cs`, `prompts/presets-from-profiles.md`, `prompts/character-definitions.md` | Range rule table tests; every listed profile id in provenance | `CONTENT-S2.md` 3.14-3.15 entries |
| T-S2-22 | CP-4 tendencies, situations, recognizers (**main**) | 17, 13 | strong | `Migration/TendencyConverter.cs`, `prompts/situations-from-guidance.md`, `prompts/recognizers.md` | V-003/V-004/V-005/V-006 on outputs; every guidance row and note id in provenance | 3.3 tendency situations, 3.4, 3.12 |
| T-S2-23 | CP-5 party world, agendas, knowledge, consequences, closings, cast, timeframe, setup (**main**) | 17, 13 | strong | `prompts/party-world.md`, `prompts/agendas.md` | V-012, V-013; envelope covers the span; every basin has one closing | 2, 3.3 rest, 3.9, 3.17 |
| T-S2-24 | CP-6 reasons, drift, genesis rules, origins, click rules, vocabularies, dimensions, engine settings, verifier, tempo (**main** for L) | 17, 13 | strong | `prompts/reasons.md`, `prompts/vocabularies.md`, generators in `Migration/` | V-001..V-014 | 3.1, 3.5, 3.6, 3.10, 3.11, 3.16 |
| T-S2-25 | Pack-level tests: validity, provenance coverage, determinism | 18-24 | cheap | `Tests/RolePlay/Drama/Content/{PackValidityTests,ProvenanceCoverageTests,ConverterDeterminismTests}.cs` | As named | All green |

## Phase 2.5 - Genesis minimal (B-189; B-193 section 8)

| Task | Title | Depends | Tier | Create / modify | Contract | Tests | Done when |
|---|---|---|---|---|---|---|---|
| T-S2-26 | Genesis domain: validation, gaps, option draws, sampling, click, need/affect seeds, GEN-001..011 | 08, 13 | strong | `Domain/.../Drama/Genesis/*.cs` | B-193 8.1 steps 1-5, 8.3; DATA-MODEL 7 | Each GEN code on a crafted setup; hard limits copied unchanged over 50 seeds; no cast invention; same seed = same draft | Tests green |
| T-S2-27 | `DramaGenesis` client + proposal schema + one repair | 26 | strong | `Infrastructure/.../Drama/Llm/DramaGenesisClient.cs`, prompt template | 7 (`GenesisProposal`) | Recorded-fixture contract tests; out-of-set proposal -> repair -> `GEN-009` | Tests green |
| T-S2-28 | Genesis service: draft, edit, accept, auto-accept, pin; step 0; `DramaGenesisCompleted` | 26, 27, 11 | strong | `Web/.../Drama/Genesis/DramaGenesisService.cs` (part of `IDramaSessionService`) | 2.4, 7 | Accept writes step 0 + snapshot; accepted seed immutable; pinned seed reproduces the step-0 hash | Tests green |

## Phase 2.6 - World, social state, director (B-188, B-187, B-186 minimal)

| Task | Title | Depends | Tier | Create / modify | Contract | Tests | Done when |
|---|---|---|---|---|---|---|---|
| T-S2-29 | World advancer: tempo bounds, jitter, clock, `World` storylet keying | 08, 03 | cheap | `Domain/.../Drama/World/WorldAdvancer.cs` | ARCH 16; 3.2 `TempoBounds`, `TimeframeProfile` | Bounds respected; jitter inside band; overnight step | Tests green |
| T-S2-30 | Drift and intentions | 08 | cheap | `Domain/.../Drama/Social/{DriftApplier,IntentionCalculator}.cs` | 3.2 `DriftRule`, `Storylet.intention`; event payload 13 | Per-hour scaling; intentions from own state only | Tests green |
| T-S2-31 | Storylet selector + eligibility report | 30, 03 | strong | `Domain/.../Drama/Director/StoryletSelector.cs` | ARCH 11 items 1-3, 5, 8; 8 `EligibilityReport` | Eligibility table; salience terms; tendency cap; boundaries filter; cooldowns; `DRAMA-SEL-001` | Tests green |
| T-S2-32 | Check resolver, contract builder, intensity executor | 31 | strong | `Director/{CheckResolver,ContractBuilder,IntensityExecutor}.cs` | ARCH 11 items 4, 9; 3.2 `IntensityRung`, `TimeframeProfile` | Propensity terms; noticing; envelope clamp; operator caps | Tests green |
| T-S2-33 | State committer, arc recognizer, completion | 32 | strong | `Domain/.../Drama/Journal/StateCommitter.cs`, `Director/ArcRecognizer.cs`, `Director/CompletionCheck.cs` | ARCH 7 stages 10, 12; 3.2 `ArcRecognizer` | Perception -> belief before influence; milestones recorded; basins; unnamed basin; closing scheduling | Tests green |

## Phase 2.7 - Views, rendering, verification, extraction (B-183, B-185, B-180 minimal)

| Task | Title | Depends | Tier | Create / modify | Contract | Tests | Done when |
|---|---|---|---|---|---|---|---|
| T-S2-34 | View builder | 33 | strong | `Domain/.../Drama/Rendering/ViewBuilder.cs` | ARCH 12.1-12.2 | A covert action absent from a non-noticing observer's view; history window by steps and hours | Tests green |
| T-S2-35 | Prompt builder with section budgets + renderer template | 34 | strong | `Web/.../Drama/Prompts/DramaPromptBuilder.cs`, templates as `EngineSettings` / pack entries | ARCH 12.3; 3.2 `EngineSettings.sectionBudgets`, `channelFormat` | Section order; budget overflow -> `DRAMA-BUD-001` naming the section | Tests green; prompt text reviewed against V1 results |
| T-S2-36 | Render and close clients | 35 | cheap | `Infrastructure/.../Drama/Llm/{DramaRenderClient,DramaCloseClient}.cs` | `SLICE-S2.md` section 3 | Recorded fixtures; missing model row -> `DRAMA-CFG-003` | Tests green |
| T-S2-37 | Deterministic verifier, LLM verifier client, repair loop, policy | 36 | strong | `Domain/.../Drama/Verification/DeterministicVerifier.cs`, `Infrastructure/.../Llm/DramaVerifierClient.cs`, `Web/.../Drama/Orchestration/RepairLoop.cs` | ARCH 13; 3.2 `VerifierPolicy` | Each violation class; repair limit; `RejectStep` vs `AcceptWithDeviation` journaled | Tests green |
| T-S2-38 | Extraction client and fact reconciler | 36 | strong | `Infrastructure/.../Llm/DramaExtractionClient.cs`, `Domain/.../Drama/Extraction/FactReconciler.cs` | ARCH 14 | Planned outcome unconfirmed -> withheld deviation (silence is not a contradiction, 2026-11-10); unreadable extraction answer after one repair -> silence (`DRAMA-EXT-003`) with withheld outcome; prose-originated load-bearing fact -> policy; contradiction with verifier -> `DRAMA-EXT-001` | Tests green |

## Phase 2.8 - Orchestration, journal, projection (B-181, B-179)

| Task | Title | Depends | Tier | Create / modify | Contract | Tests | Done when |
|---|---|---|---|---|---|---|---|
| T-S2-39 | Step orchestrator (stages 0-12, atomic commit, failed-step journal) | 28, 33, 37, 38, 11 | strong | `Web/.../Drama/Orchestration/DramaStepOrchestrator.cs`, `DramaSessionService.cs` | ARCH 7; `IDramaSessionService` | Scripted completion client: success, failure leaves state unchanged, repair, reject, operator position | Tests green |
| T-S2-40 | Replay, retry prose, retry step; DbQuery `drama-steps`, `drama-state`, `drama-replay`, `drama-rebuild-projections` | 39 | strong | `Web/.../Drama/Journal/DramaReplayer.cs`, `DbQuery/Program.cs` | ARCH 15; 2.5-2.8 | Replay hashes match; tampered delta -> `DRAMA-JRN-001`; retry prose keeps the plan; retry step draws new values | Tests green |
| T-S2-41 | Compatibility projector + engine kind + `Completed` + sessions-list routing | 39 | strong | `Web/.../Drama/Projection/CompatibilityProjector.cs`, `RolePlaySession.cs`, `RolePlaySessionStatus.cs`, `RolePlaySessionsList.razor` | 9; 2.9 | Interactions and turn written once (idempotent); close `ActorName = "Narrative"`; projection failure blocks the next step | Tests green |
| T-S2-42 | Image explicitness port | 41 | cheap | `Application/RolePlay/ISceneImageNarrativeContext.cs`, legacy + Drama implementations, `SceneImagePromptGenerationJobHandler.cs` | 9.3 | Legacy session unchanged (same phase); Drama session returns the rung's phase name; invalid name fails | Tests green |
| T-S2-43 | Debug events for every S2 kind | 39 | cheap | `Web/.../Drama/Events/DramaDebugEvents.cs` | 13 | One test per event kind asserting payload fields | Tests green |

## Phase 2.9 - Headless simulator and no-script checks (A-44)

| Task | Title | Depends | Tier | Create / modify | Tests | Done when |
|---|---|---|---|---|---|---|
| T-S2-44 | Headless simulator (Domain, pure) + harness `headless` command | 33 | strong | `Domain/.../Drama/Headless/HeadlessSimulator.cs`, `DreamGenClone.SessionHarness/Headless/*` | Same seed = same run; plans treated as rendered with planned facts committed | Report lists milestone orders, basins, stalls, never-reached storylets |
| T-S2-45 | NS-1..NS-8 tests | 44, 25 | strong | `Tests/RolePlay/Drama/NoScript/NoScriptChecksTests.cs` | NS-1..NS-4 over the pack; NS-5..NS-8 with 200 fixed seeds (subset tuned to keep the suite under 60 s) | All pass on the Party pack; failures name the cause (content vs engine) |

## Phase 2.10 - Guided editors (B-182; `EDITORS-S2.md` sections 1-3, 8)

Razor tasks follow the razor-editing micro-step rules and get a stronger-model review.

| Task | Title | Depends | Tier | Create / modify | Tests | Done when |
|---|---|---|---|---|---|---|
| T-S2-46 | Framework components (browser, entry editor, fields, picker) | 16 | cheap + review | `Components/Shared/Drama/{DramaCatalogBrowser,DramaEntryEditor,DramaField*,DramaPicker}.razor` | Descriptor-driven rendering smoke tests via services | Components compile; no raw ids rendered |
| T-S2-47 | CEL editor + plain-language renderer | 46, 06 | strong | `Web/.../Drama/Editors/CelPlainLanguage.cs`, `Components/Shared/Drama/CelExpressionEditor.razor` | Renderer table tests ("Becky's attention need is above 60") | Live validation messages shown |
| T-S2-48 | Preview services + panel (eligible now, selection simulator, propensity, headless what-if, used by, resolved value) | 44, 31, 46 | strong | `Web/.../Drama/Editors/Previews/*.cs`, `DramaPreviewPanel.razor` | Service tests over a fixture snapshot | Each preview available per `EDITORS-S2.md` |
| T-S2-49 | Version history + markdown import / export | 46, 14 | cheap | `VersionHistoryPanel.razor`, `MarkdownImportExport.razor` | Diff service tests; import validates and diffs | Revert creates a new version |
| T-S2-50 | Descriptors for every S2 kind + checklist tests | 46 | cheap | `Web/.../Drama/Editors/DramaKindDescriptors.cs`, `Tests/.../Editors/DramaEditorChecklistTests.cs` | Every field has help and a resolvable example; references use pickers; CEL fields use the CEL editor; templates exist | Checklist tests green |
| T-S2-51 | Purpose-built: Storylet, ArcRecognizer, TendencyBundle | 47, 48, 50 | strong + review | `Components/Shared/Drama/{StoryletEditor,ArcRecognizerEditor,TendencyEditor}.razor` | Section rendering per `EDITORS-S2.md` 3.1-3.3 | Operator walkthrough at the S2 demo |
| T-S2-52 | Purpose-built: CharacterPreset, CharacterDefinition | 47, 48, 50 | strong + review | `Components/Shared/Drama/{PresetEditor,CharacterDefinitionEditor}.razor` | Hard limits locked outside the definition editor | Operator walkthrough |
| T-S2-53 | Catalog pages + nav link | 51, 52 | cheap | `Pages/DramaCatalog.razor`, `Pages/DramaCatalogEntry.razor`, `NavMenu.razor` | Route tests (resolvable) | Pages reachable |

## Phase 2.11 - Session UI (`EDITORS-S2.md` sections 4-7)

| Task | Title | Depends | Tier | Create / modify | Tests | Done when |
|---|---|---|---|---|---|---|
| T-S2-54 | Scenario editor Drama card | 50, 16 | cheap + review | `ScenarioEditor.razor` (new card after "Story Direction"), `Components/Shared/Drama/ScenarioDramaSetupCard.razor` | Setup save creates a version; validation messages | Legacy editor behavior unchanged |
| T-S2-55 | Session creation: engine choice + Drama step | 28, 54 | cheap + review | `RolePlayCreate.razor`, `Components/Shared/Drama/DramaSessionOptions.razor` | Required engine choice; invalid setup blocks; values show sources | Creates a Drama session and routes to genesis |
| T-S2-56 | Genesis review page | 28, 52 | strong + review | `Pages/DramaGenesisReview.razor` | Accept disabled on errors; re-roll changes only its section | B-193 8.2 complete |
| T-S2-57 | Shared transcript body extraction | 01 | strong + review | `Components/Shared/TranscriptEntryView.razor`, `RolePlayWorkspace.razor` (text body only) | Component markup equals the removed block for a `Normal` segment | Legacy transcript unchanged |
| T-S2-58 | Drama workspace + Drama auto-play loop | 39, 57, 41 | strong + review | `Pages/DramaWorkspace.razor`, `Web/.../Drama/Orchestration/DramaAutoPlay.cs` | Auto-play stops at `Completed` or the step limit; failure shows its code | `EDITORS-S2.md` section 6 complete |

## Phase 2.12 - Integration and G2

| Task | Title | Depends | Tier | Create / modify | Tests | Done when |
|---|---|---|---|---|---|---|
| T-S2-59 | First-run test (offline, scripted completion client) | 25, 39, 28 | strong | `Tests/RolePlay/Drama/FirstRun/FirstRunTests.cs` | Fresh DB -> seed -> create -> genesis auto-accept -> auto-play -> `Completed`; zero manual input | Green in the default suite |
| T-S2-60 | Image pipeline contract test on a Drama session | 41, 42 | cheap | `Tests/RolePlay/Drama/Projection/ImagePipelineContractTests.cs` | `SceneImageTurnResolver` resolves the Drama turn; beat analysis input built; explicitness phase from the rung | Green |
| T-S2-61 | Boundary rejection and replay tests over recorded journals | 40, 37 | cheap | `Tests/RolePlay/Drama/{Boundaries,Replay}/*.cs` | Steer violating a boundary rejected at intake; prose violation rejected; replay matches | Green |
| T-S2-62 | Harness `drama` command + live G2 runs (**main**) | 58, 59 | strong | `DreamGenClone.SessionHarness/Drama/*` | 10 auto-play runs; report covers G2 checks 2-5 and 9 | Report attached to G2 evidence |
| T-S2-63 | G2 evidence, operator play test, backlog updates | 45, 53, 56, 60, 61, 62 | strong | `EXECUTION-PLAN.md` (G2 evidence), backlog rows B-179..B-189, B-192 | - | G2 checks 1-10 true and the operator signs |
