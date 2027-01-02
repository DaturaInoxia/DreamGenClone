# AGENTS.md — read this before working in this repository

These are the entry rules for any agent (or harness, or human) working on the **Drama RP engine**. They are
mandatory, and they are deliberately short. Domain rules (no git restore, no fallbacks for gate values, etc.) live in
`.github/copilot-instructions.md` and still apply.

## The mandatory first read

Before **any** Drama-engine work — analysis, diagnosis, implementation, a night, a report — read:

```
specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md
```

It is the single entry point: where the system stands, what is in flight (and therefore unproven), the organised
backlog, the document map, the per-session validation checklist, and the plan. If a newer `HOLISTIC-STATE-*.md`
exists, read the newest.

**Then read `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-ENGINE-INTENT.md`.** It is the north star for the
engine and the agents that design it — the genre, the encounter as the goal, the warm-up ladder, the manager's pick as
the law, the gates-are-routes rule. It is **not a writer-prompt block** (D-497): the prose scene and position templates
carry the contract, state, scene context and style, not the engine's design rationale. Where the code, a design doc or
a night disagrees with the intent page, **the page is right.**

## The roadmap

All new planning, design, feature and bug documents for code agents go under `specs/Planning/ROADMAP/`. Read its
`README.md` and `CONVENTIONS.md` before creating or working one (D-632).

## The decision log

`DECISIONS.md` at the repository root is the operator's **running decision log** — the theme axes, the `om.*`
pricing, the arousal/libido model, the migration-code rule, the display/encounter decisions. Read it with the holistic
page before any Drama work. It is **append-only**: when a decision changes, add a new entry and mark the old one
superseded; never rewrite history. Where it conflicts with a design doc or the code, the decision wins until the
operator changes it.

## The database (SQLite) — the schema is already known

The working database is `DreamGenClone.Web/data/dreamgenclone.dev.db` (the sanitized, git-tracked copy is
`dreamgenclone.snapshot.db`). The permanent database project is **`DreamGenClone.DbQuery`**; run it through
`helpers/dbq.ps1` (it sets the working directory and avoids prompts):

| call | what it gives you |
|---|---|
| `helpers/dbq.ps1 tables` | every table name |
| `helpers/dbq.ps1 schema <TableName>` | that table's columns, types, NOT NULL, defaults, PK |
| `helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/<file>.sql [id]` | run a checked-in `.sql` file (SELECT/WITH/PRAGMA prints rows; a write runs in one transaction); `{{id}}` is replaced by the optional arg |
| `helpers/dbq.ps1 queries [filter]` | list the checked-in queries with their one-line purpose |
| `helpers/dbq.ps1 schema-export` / `schema-verify` | regenerate / drift-check `docs/db-schema.md` after a migration |
| `helpers/dbq.ps1 drama-steps --session <id>` (and `drama-state`, `drama-replay`, `drama-rebuild-projections`) | Drama journal inspection |

The **complete schema** of every table — columns, types, PK, defaults, foreign keys, indexes and the
`CREATE TABLE` DDL — is checked in at **`docs/db-schema.md`** (its generated header carries the current table count).
Read it (or call `schema`) instead of introspecting.
A harness run's copy is queried by setting `DREAMGEN_DB=<path>` before any call. New one-off SQL goes in a
`.sql` file under `DreamGenClone.DbQuery/queries/` with a leading `--` description; named, repeatable changes go in
the dispatcher (`DreamGenClone.DbQuery/Program.cs`), never in a throwaway script.

**Do not write a throwaway Python/sqlite3 script to list tables, discover columns or read the schema.** All DB access
goes through `DbQuery` (or its `sql` files); the roster is below and the columns are in the doc.

All tables: ActorVantages, AppMetadata, ApprovedMediaDerivatives, ApprovedSceneFrameDecisions,
BackgroundCharacterProfiles, BaseStatProfiles, CharacterBodyCards, CharacterIdentityAngleAttempts,
CharacterIdentityAngles, CharacterIdentityBodyViews, CharacterIdentityBuildSteps, CharacterIdentityBuilds,
CharacterIdentityLinks, CharacterIdentityStepPlans, CharacterImageIdentityPacks, CharacterLoraArtifacts,
CharacterLoraCurationPolicies, CharacterLoraDatasetMembers, CharacterLoraDatasets,
CharacterLoraTrainingAttempts, CharacterLoraTrainingJobs, CharacterLoraTrainingProfiles, CharacterProfiles,
CharacterWardrobeLinks, ClimaxBeatEntries, CompiledMediaBriefs, CompiledMediaRequests, DatabaseBackups,
DramaBeliefs, DramaCatalogEntries, DramaContentPackState, DramaFacts, DramaGenesisSeeds, DramaLlmCalls,
DramaSessions, DramaStateSnapshots, DramaSteps, DurableBackgroundJobs, FunctionModelDefaults,
HealthCheckResults, HusbandAwarenessProfiles, IdentityStrategyBindings, ImageCompilerProfiles, ImageRunCells,
ImageRuns, ImageStagingProfiles, ImageSuiteCells, ImageSuites, ImageWorkflowPromptTemplates,
MediaCapabilityCells, MediaCapabilityProfiles, MediaEditCompilationAttempts, MediaEditPromptRevisions,
MediaEditSessions, MediaEditStoreMigration, NarrativeGateProfiles, OrderedMediaReferenceBindings,
ParsedStories, PhaseRuleOfThumb, PoseLibraries, PosePresets, ProducedImages, ProductionAttempts,
ProductionDerivatives, ProductionIntentSnapshots, ProductionReviewDecisions, ProductionWorkloadItems,
ProductionWorkloads, PromptTestRuns, Providers, RPFinishFacialTypes, RPFinishHisControlLevels,
RPFinishLocations, RPFinishReceptivityLevels, RPFinishTransitionActions, RPFinishingMoveMatrixRows,
RPFinishingMoveMatrixRows_Archived, RPFinishingMoveMatrixRows_Archived_v2, RPPositions,
RPSteerPositionMatrixRows, RPSteerPositionMatrixRows_Archived, RPThemeAIGuidanceNotes, RPThemeFitRuleClauses,
RPThemeFitRules, RPThemeGuidancePoints, RPThemeImportIssues, RPThemeImportRuns, RPThemeKeywords,
RPThemeMachineDefinitions, RPThemeMachineStates, RPThemeMachineTransitions, RPThemeNarrativeGateRules,
RPThemePhaseGuidance, RPThemeProfileThemeAssignments, RPThemeProfiles, RPThemeRelationships,
RPThemeSemanticEventMappings, RPThemeSemanticStatMappings, RPThemeStatAffinities, RPThemeStatDecayOverrides,
RPThemeSuccessorLinks, RPThemes, ReferenceBootstrapBatches, ReferenceBootstrapLocationProfiles,
ReferenceBootstrapLocationReferences, ReferenceWorkflowSettings, RegisteredModels, RoleDefinitions,
RolePlayDebugEvents, RolePlaySemanticInteractionAnalysisState, RolePlayStatKeywordCategories,
RolePlayStatKeywordRules, RolePlayV2AdaptiveStates, RolePlayV2CandidateEvaluations,
RolePlayV2CompletionMetadata, RolePlayV2ConceptInjections, RolePlayV2DecisionOptions,
RolePlayV2DecisionPoints, RolePlayV2EncounterSummaries, RolePlayV2FormulaVersionRefs,
RolePlayV2PairwiseStats, RolePlayV2PhaseTransitions, RolePlayV2ScenarioHistory, RolePlayV2SemanticEvents,
RolePlayV2ThemeMachineDiagnostics, RolePlayV2ThemeScores, RolePlayV2ThemeTrackerMeta, RolePlayV2Turns,
RolePlayV2UnsupportedSessionErrors, ScenarioDefinitions, ScenarioEngineSettings, Scenarios,
SceneAssetImageEditCompilationAttempts, SceneAssetImageEditPromptRevisions, SceneAssetImageEditSessions,
SceneAssetImages, SceneAssets, SceneBeatAnalysisAttempts, SceneBeatCatalogueEntries, SceneBeatCatalogues,
SceneBeatDialogueCues, SceneBeatProductionAttempts, SceneBeatProductionPlans, SceneBeatSoundCues,
SceneImageAttemptRetentionPolicies, SceneImageBeatAnalyses, SceneImageEditCompilationAttempts,
SceneImageEditPromptRevisions, SceneImageEditSessions, SceneImageProductionGroups, SceneImagePrompts,
SceneImageReferenceAssets, SceneImages, SceneLoras, SceneMomentDiscoveryAttempts,
SceneMomentEnrichmentAttempts, SceneMomentEnrichments, SceneMomentLocationLinks, SceneMomentSets,
SceneMoments, SceneVideoCoveragePlans, SceneVideos, Sessions, SpatialAnchors, SpatialExteriorZones,
SpatialOpenings, SpatialPathStops, SpatialPaths, SpatialPlans, SpatialRooms, SpatialVantages,
StatResistanceProfiles, StatWillingnessProfiles, SteeringGenerationRecords, StoryAnalyses,
StoryCollectionMembers, StoryCollections, StoryRankings, StorySummaries, StyleProfiles, Templates,
ThemeCatalog, ThemePreferences, ThemeProfiles, ToneProfiles, UserStoryRatings, WardrobeLeanRules,
_RPThemeSemanticEventMappingsBackup, _ScenarioBackup, _backup_FunctionModelDefaults_SceneImagePreprocessor,
sqlite_sequence.

## Then follow the rule for the job

| job | read | authority |
|---|---|---|
| Orientation | the holistic page, §1–§3 | — |
| Diagnosing an issue | the page to find the id, then the item's section in `DRAMA-BACKLOG.md` (or the archived-item index, which names the archive) | the item's evidence (session id, test, file) |
| Analysing prose | the page for what is already known, then the session | the **session journal/render** — a night can contradict the page, and the night wins |
| Analysing a night beat by beat (a beat landed, the operator walks a session, or a night's alignment/continuity is in question) | the skill `.agents/skills/drama-night-analysis/SKILL.md` (intake, component flow, the operator's arc, the fix protocol), then the session | the **session journal/render** and the operator's expectation |
| Implementing a work item | the item's handoff (`D122-ACT-CHAIN-HANDOFF.md`, `D123-ACTS-HANDOFF.md`, or the item section), the relevant subsystem section of `ENCOUNTER-ENGINE-REFERENCE.md` (when the work touches the encounter), and the code sites | the spec, not the page |
| Cast-parity or variety work (D-136*, F-003, D-137, OM wiring, the second other man, funnel audit, divergence tests) | the item's section, then `specs/Planning/B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` — read its RULING LOG before anything, the tail of its SESSION LOG (§7) to resume where the last session stopped, and append your log entry in the same pass (not logged = not done) | the plan + the operator's ruling (agents propose options; the operator decides) |
| Reporting | — | cite the session id / test name / file line — **never the page** |

## What the page is not

- It is **not evidence**. It is an index. Never cite it as proof.
- It is **not a specification**. It carries no implementation detail.
- It is a **snapshot**. When anything lands or a night contradicts it, update the item **and** the page's §2/§4 in the
  same pass. An index that is not re-stamped becomes the next stale document — which is the problem it exists to solve.

## Tag every claim (mandatory)

Every factual claim about the engine, the content or a session carries one of these tags, in the same line or
immediately before it:

- `[code]` — I read it in the implementation (name the file/function).
- `[journal]` — I queried it from the session DB (name the session/step/fact).
- `[inference]` — I have not verified it; do not treat it as fact.

A claim without a tag is unverified and must not be presented as evidence. If you cannot tag it, do not say it. When
you catch yourself guessing, say `[inference]` and stop, or verify it and re-state it with the right tag.

## Working agreements for this area

- **The migration/converter code is not the content.** Content/theme work edits `content/drama` only. Do **not** edit
  the migration converters/catalogs (`ThemeFocusActConverter`, `ThemeBundleCatalog`, `ThemeConversionCatalog`,
  `TendencyBundleConverter`, `ConvertRunner`, the scenario/character converters) unless the operator explicitly asks for
  the migration source. The migration generates the pack from the legacy DB; editing it for a content change makes the
  pack and the source diverge and the system unreadable. Before touching code, confirm the layer: a data task is data,
  and the pack is the source.
- **No git restore / checkout -- / reset --hard / stash.** Forward-only edits.
- **No fallbacks or default values for gate/state inputs.** If a value is missing, fail loudly.
- **No guessing.** If a task leaves a decision undecided, stop and ask; never pick a value and call it done.
- **Verify before you claim.** Before saying a thing needs fixing, find it in the code; before saying it is fixed,
  verify the result (the build, the test, the journal). A claim without evidence is a defect.
- **Code change = design doc change.** When a code change corrects a behaviour, the design documents the agents read to
  verify the design are updated **in the same pass** — the intent page, the component map, the relevant handoff/design
  doc (e.g. `ACT-STAGING`), and the backlog item. A correction that is only in the code will be reverted by the next
  agent who reads the stale doc. The doc is the authority the next change is measured against.
- **Staging never contradicts the act.** The act owns the contact; the staging owns the position/exposure, derived
  from the act's identity (a lap act is a lap, not "on her back"), and the one-act clause never reads as the climax
  (see `ACT-STAGING-AND-NEXT-CONTENT-PASS.md` §1b). A contract with two contradictory instructions is a defect.
- **A shared primitive changes only with its consumers.** A predicate, guard, selector exclusion, verifier class or
  contract clause that more than one family reads (`together`, `hidden`, the place check, the move guard, the covert
  target, ...) is changed only with: the consumer list (grep), one test per consumer family that fails if the old
  behaviour was load-bearing there, and the design doc that describes it updated in the same pass. A filter on the
  changed file is not that proof: on 2026-12-13 a perception change to `together` (D-340) silently broke the follow's
  place gate, and the watcher fired every beat for seven beats (session `ce96016a`) because no test asserted the gate.
- **One instruction, one scope.** Do not touch the app (publish/restart), the tests, or the tree beyond what was asked.
  If the asked change needs more, say so and ask first.
- **A defect closes only where observed.** Unit < orchestrator < a real night. "Tests pass" is not "fixed".
- **Targeted tests only — never the full suite.** Run only the test(s) that prove the change, a `--filter` on the changed
  class/namespace/test name (e.g. `dotnet test DreamGenClone.Tests --no-build --nologo --filter
  "FullyQualifiedName~FinishMoveSelector"`); report any pre-existing reds separately. The full suite is slow and its
  noise hides the change's own reds.
- **The harness is opt-in — single-session default (DQ-17 = A).** Do not run the SessionHarness (the `drama-create`
  nights, the seeded runs) unless the operator explicitly asks to include it. For ad-hoc checks, run **exactly one
  session** (`--runs 1`); no unapproved multi-seed sweeps. When explicitly authorized by the operator, named situation
  suites (1 run per named situation) and paired A-vs-B preset comparisons (2 runs: A vs B, same seed) are permitted.
  The harness is a validation aid, not the default proof; the operator's own app session is the acceptance.
- **A live harness write needs a Medium-integrity harness exe.** Before any live run, check
  `icacls DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.exe`: it must not print
  `Mandatory Label\Low Mandatory Level`. A Low-labeled exe launches at Low integrity, cannot write the Medium-integrity
  dev DB, and SQLite reports `Error 8: 'attempt to write a readonly database'` while reads and copy runs still work.
  Rebuild to a Medium output directory; never lower the DB's permissions or label. Full run instructions live in
  `DreamGenClone.SessionHarness/README.md` (§ "Integrity preflight before a live write").
- **One night per claim.** When a night is the evidence, report the session id, the beats that mattered, and the
  observation verbatim.
- **Do not renumber backlog items.** New items take the next free number; the implementer and the verifier share the
  same file.
- **Not logged = not done.** When you stop work — finished, blocked, or interrupted mid-step — leave the trail the
  next session needs in the same pass: the item's status, the evidence (test / night id / file line), and the exact
  next action. For cast-parity/variety work that trail is the plan's §7 SESSION LOG; for any other Drama work it is
  the backlog item + the HOLISTIC-STATE re-stamp.

## Where the rest lives

| document | role |
|---|---|
| `specs/Planning/B-170-rp-engine-holistic-analysis/ENCOUNTER-ENGINE-REFERENCE.md` | **the canonical safe-change reference**: encounter start/identity, effective act budget, ladder, finish, resolve, watcher and non-watcher returns, render/verify/extract/commit pipeline, extension seams, and symptom-to-owner recovery map — read before changing any encounter subsystem |
| `specs/Planning/B-170-rp-engine-holistic-analysis/ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md` | **the gathered selection spec** (2026-12-29): how an encounter act is chosen — the full `TrySelect` pass order with every exclusion reason, the salience and agent-utility formulas with every multiplier, the eligibility gate family, the cooldown data model and authored values, the `EngineSettings.director` knobs, the manager's pick vs. the report, and the document/code contradictions found while gathering — read before changing the selection pipeline |
| `specs/Planning/B-170-rp-engine-holistic-analysis/ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` | **proposed D-379**: the encounter frame and authored budget policy (situation, intent, location/privacy, opportunity, state, continuity, start-rung preference); fixes D-227's Brief 2 → 8 override and one-time private routing |
| `specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-BACKLOG.md` | the live item ledger — evidence, sections, statuses, and an index of archived ids; closed and session-history sections live in `DRAMA-BACKLOG-ARCHIVE-2026-Q4.md` |
| `DECISIONS.md` | the operator's running decision log — read it with the holistic page; append-only |
| `specs/Planning/B-170-rp-engine-holistic-analysis/NEEDS-A-NIGHT-MATRIX.md` | the 16 items provable only by a night |
| `specs/Planning/B-170-rp-engine-holistic-analysis/D122-ACT-CHAIN-HANDOFF.md` | the act-chain brief |
| `specs/Planning/B-170-rp-engine-holistic-analysis/D123-ACTS-HANDOFF.md` | the act-detail/bodies brief |
| `docs/drama-code-analysis/findings/F-003-preset-rendering.md`, `docs/drama-code-analysis/findings/F-014-role-state-asymmetry.md` | the two current analyses (husband preset/noticing; wife-only state) |
| `specs/Planning/B-170-rp-engine-holistic-analysis/VERIFICATION-LOG.md` | every verification, searchable by item |
| `specs/Planning/B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` | the all-cast parity/variety program: goal, binding decision protocol, phases A–G, DECISION QUEUE, RULING LOG |
| `.github/copilot-instructions.md` | the repository's non-negotiable rules |
| `docs/db-schema.md` | **the complete SQLite schema**: every table, column, type, PK, default, FK, index and `CREATE TABLE` DDL (generated; verify with `helpers/dbq.ps1 schema-verify`) |
| `DreamGenClone.DbQuery/README.md` | the permanent database project: how to run it, discover the schema, and add a query or named command |
| `DreamGenClone.SessionHarness/README.md` | how to run the opt-in harness — the live app-visible session commands, the Windows integrity-label preflight (a Low-labeled harness exe gives SQLite's misleading "readonly database" error), and the main-machine rule |
