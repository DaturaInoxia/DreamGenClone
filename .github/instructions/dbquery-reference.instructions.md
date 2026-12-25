---
applyTo: 'DreamGenClone.DbQuery/**,docs/db-schema.md,helpers/dbq*.ps1,.github/instructions/dbquery-reference.instructions.md'
description: 'DB query tool reference: schema, dispatcher commands, critical rules, and example workflows for the permanent SQLite query project.'
---

# DreamGenClone DB Query Tool — Complete Reference

The complete schema of every table is checked in at [`docs/db-schema.md`](../../docs/db-schema.md) (columns, types,
PK, defaults, FKs, indexes, `CREATE TABLE` DDL). Read it, or call `helpers/dbq.ps1 schema <TableName>`; never
introspect the database with a throwaway Python/sqlite3 script. `helpers/dbq.ps1 queries [filter]` lists the
checked-in `.sql` files with their purpose.

## Project Location & Run Command
```
dotnet run --project DreamGenClone.DbQuery -- <command> [args...]
```
DB path (relative to workspace root): `DreamGenClone.Web/data/dreamgenclone.dev.db` (or `DREAMGEN_DB=<path>` for a
harness/run copy). The project README is `DreamGenClone.DbQuery/README.md`.

## Running Without Confirmation Prompts (REQUIRED — always use this)

VS Code prompts for confirmation when the agent triggers a `run_in_terminal` command directly. To avoid this, **always call the pre-existing helper scripts** — VS Code treats scripts the user owns as trusted and does not prompt.

### Primary: PowerShell wrapper scripts in `helpers/`

#### `helpers/dbq.ps1` — any dispatcher command
```powershell
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 tables
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 schema Sessions
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 session <id>
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 adaptive <id>
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/turns.sql <sessionId>
```

#### `helpers/dbq-session.ps1` — full RP session analysis (preferred for debugging)
Runs **all** standard queries for a session in one call:
```powershell
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq-session.ps1 -SessionId <guid>
```
Outputs: session overview, turns, adaptive state, character snapshots, stat delta breakdowns, theme scores, theme tracker, candidate evaluations, gate evaluations, phase transitions, semantic analysis state, semantic evidence applied, debug event timeline, prompt HARD CONSTRAINT presence check.

#### Ad-hoc SQL against a session ID
Checked-in queries live in `DreamGenClone.DbQuery/queries/` and use `{{id}}` for the session ID placeholder. Pass it as the second arg to `sql`:
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/evals.sql <sessionId>

List them with their purpose: `helpers/dbq.ps1 queries [filter]`.

### Pre-baked query files (`DreamGenClone.DbQuery/queries/`)

| File | Description |
|---|---|
| `session-overview.sql` | Name, type, schema, updated |
| `turns.sql` | All turns ordered by index |
| `adaptive-state.sql` | Phase, scenario, interaction counts, SemanticStepSucceeded |
| `char-snapshots.sql` | Full CharacterSnapshotsJson (stat values, LastStatDeltas, timestamps) |
| `stat-deltas.sql` | SemanticStatDeltaBreakdownsJson |
| `theme-scores.sql` | All themes ordered by score |
| `theme-tracker.sql` | PrimaryTheme, SecondaryTheme, rule, turn counts |
| `evals.sql` | All candidate evaluations with full score breakdown |
| `gates.sql` | Gate evaluation debug events |
| `phase-transitions.sql` | Phase transition history |
| `semantic-analysis.sql` | Per-interaction per-character semantic analysis results |
| `semantic-applied.sql` | SemanticInferredEvidenceApplied debug events (signals, theme deltas, stat deltas) |
| `debug-events.sql` | All debug events timeline (kind, actor, summary) |
| `prompt-hard-constraints.sql` | Which prompts contain HARD CONSTRAINT stat text |

### VS Code task fallback
Three tasks in `.vscode/tasks.json` also call the scripts (for manual runs):
- **`dbq`** — interactive args prompt → runs `helpers/dbq.ps1`
- **`dbq-sql`** — prompts for file path → runs `helpers/dbq.ps1 sql`
- **`dbq-session`** — prompts for session GUID → runs `helpers/dbq-session.ps1`

## CRITICAL RULES
- **DO NOT rewrite Program.cs** for each task. It is a permanent dispatcher. (Permanent capability additions to the dispatcher are fine.)
- For ad-hoc SQL: write a `.sql` file in `DreamGenClone.DbQuery/queries/` and use the `sql` command.
- After any migration that changes the schema: run `helpers/dbq.ps1 schema-export`, review the `docs/db-schema.md` diff, and run `helpers/dbq.ps1 schema-verify`.
- Use `{{id}}` placeholder in .sql files; it is replaced by the second arg. For a text id such as a session GUID, quote it in the SQL (`'{{id}}'`); an unquoted substitution is parsed as SQL tokens.
- **Agents ARE allowed to run data updates** against the dev DB. The `sql` command opens the dev database **ReadWrite**. Write a single-statement `.sql` file and run it:
  - `SELECT` / `WITH` / `PRAGMA` / `EXPLAIN` / `VALUES` → prints result rows (read path).
  - `UPDATE` / `INSERT` / `DELETE` / `REPLACE` (and DDL) → executes **transactionally** and prints `Rows affected: N`.
  - One statement per `.sql` file.
- When a purpose-built named mutation command exists for the change (they validate their target and guard against concurrent edits), prefer it over raw `sql`.
- Only ever mutate `dreamgenclone.dev.db` — the tool targets it. Never write to the git-tracked `dreamgenclone.snapshot.db`. For destructive or bulk changes, back up the dev DB (copy to a `.bak`) first and confirm the target row set with a `SELECT` before the `UPDATE`/`DELETE`.
- Named mutation commands must validate their target, run transactionally, and fail without partial changes when required data is missing or ambiguous.
- Each query uses a fresh SQLite command and reader, so no reader is reused across commands.

## Dispatcher Commands

| Command | Args | Description |
|---|---|---|
| `tables` | — | List all tables |
| `schema [table]` | optional table name | Column info for one table; with no arg, lists all tables |
| `schema-export [file]` | optional output path | Regenerate `docs/db-schema.md` (default) from the live schema |
| `schema-verify [file]` | optional input path | Exit non-zero when `docs/db-schema.md` no longer matches the live schema |
| `queries [filter]` | optional name filter | List the checked-in `queries/*.sql` files with their leading `--` description |
| `sessions` | — | List 20 most-recent sessions (id, type, name, schema, updated) |
| `session <id>` | sessionId | Sessions row + full adaptive state |
| `adaptive <id>` | sessionId | Adaptive state detail row |
| `themes <id>` | sessionId | Theme scores ordered by score DESC |
| `evals <id>` | sessionId | Latest 10 candidate evaluations |
| `transitions <id>` | sessionId | Phase transition history (20) |
| `turns <id>` | sessionId | Recent turns (20) |
| `debug <id>` | sessionId | Recent debug events (20) |
| `completions <id>` | sessionId | Scenario completion history |
| `formula <id>` | sessionId | Formula version refs |
| `scenario <id>` | scenarioId | Scenario + ScenarioDefinitions row |
| `gate-profiles` | — | Narrative gate profiles list |
| `gate-rules <themeId>` | themeId | Gate rules for a theme |
| `theme-profiles` | — | RPThemeProfiles + all theme assignments |
| `rp-themes <profileId>` | profileId | Themes assigned to a profile |
| `drama-evidence-export <outputDir> [--compact] <sessionId> [more...]` | output dir, session ids; compact optional | Read-only allowlisted D-527 evidence. `--compact` writes the small **Git-transport** pack: pack/operator/catalog inventory, group facts, cast-only state projections and session metadata, with no journals/snapshots/LLM payloads (use this for remote review). Full mode also writes selected session journal rows (plans, facts, deltas, snapshots, beliefs) with LLM timing/byte counts and non-prompt debug summaries; full prompts, model responses, debug metadata and provider/credential tables are never selected. Writes a checksummed manifest; output directory must be absent or empty. |
| `b100-analyzer-configure` | — | Idempotently assign direct DeepSeek Flash and complete settings to the B-100 scene-beat analyzer |
| `b137-krea2-configure` | — | Idempotently register Krea 2 (Krea-2 Turbo) as a local ComfyUI TextOnly generation model (family 6 / dialect 5) and seed its 12-row scene-LoRA catalog. Looks the local ComfyUI provider up by name and fails fast if absent. Additive only: never repoints a FunctionModelDefault, never enables/binds the model as the default |
| `qwen21-lora-catalog-configure` | — | Idempotently seed the Qwen-Image-2.1 scene-LoRA catalog (family `QwenImage21`). Inserts missing rows only (`ON CONFLICT DO NOTHING`), never overwrites an operator-edited row, and backfills a blank `TriggerToken` for rows that declare one. Also prints why the few-step accelerators (LightX2V Lightning, Viggle Turbo, the extracted Turbo LoRA) are NOT catalogued: an envelope belongs to the model row, and each accelerator needs a fixed sigma schedule plus cfg 1.0 |
| `qwen21-uncensored-configure` | — | Idempotently register the November-2026 Qwen-Image-2.1 NSFW checkpoints (Noct Q Anime V1, ChatR Labs Uncensored Omni step 90000 int8) as local ComfyUI image models: family 5 / dialect 3, with the `NativeMultiReference` qualification carrying DiT, text encoder, VAE, reference budget/ceiling and the author's sampler envelope. Rows are written **UNQUALIFIED on purpose** (no local proof render exists yet) so the resolver refuses them by name until an operator completes one render and flips `Qualified`. Additive only |
| `sql <file> [id]` | file path, optional id | Run a single-statement SQL file (dev DB ReadWrite); `{{id}}` → arg. SELECT/WITH/PRAGMA prints rows; UPDATE/INSERT/DELETE runs transactionally and reports rows affected |

## Key Tables & Columns

```

SelectedNarrativeGateProfileId | SelectedWillingnessProfileId | HusbandAwarenessProfileId
ActiveScenarioId | ActiveVariantId
SemanticStepSucceeded | SemanticDeltaBreakdownsJson | SemanticStatDeltaBreakdownsJson
CharacterSnapshotsJson | CharacterLocationsJson | CharacterLocationPerceptionsJson
ThemeMachineSnapshotJson | InteractionsSinceCommitment | InteractionsInApproaching
ScenarioCommitmentTimeUtc | LastEvaluationUtc | UpdatedUtc
```

### RolePlayV2ThemeScores  (PK: SessionId, ThemeId)
```
SessionId | ThemeId | ThemeName | Intensity | Score | Blocked
IsScenarioCandidate | NarrativeFitScore | CompletionCooldownInteractions
BreakdownJson | SuppressedHitCount | LastCandidateEvaluationTimeUtc | UpdatedUtc
```

### RolePlayV2CandidateEvaluations  (PK: Id INTEGER)
```
SessionId | EvaluationId | ScenarioId | StageAWillingnessTier | StageBEligible
FitScore | UnpenalizedFitScore | Confidence | TieBreakKey | Rationale | EvaluatedUtc
CharacterAlignmentScore | NarrativeEvidenceScore | PreferencePriorityScore | DetailsJson
```
Note: FitScoreMultiplier and SuccessorCausalityBoost are in DetailsJson, not top-level columns.

### RolePlayV2PhaseTransitions  (PK: TransitionId)
```
SessionId | FromPhase | ToPhase | TriggerType | EvidencePayload | ReasonCode | OccurredUtc
```

### RolePlayV2Turns  (PK: TurnId)
```
SessionId | TurnIndex | TurnKind | TriggerSource | InitiatedByActorName
InputInteractionId | OutputInteractionIdsJson | OutputInteractionCount
StartedUtc | CompletedUtc | Status | FailureReason | UpdatedUtc
```

### RolePlayDebugEvents  (PK: Id)
```
SessionId | CorrelationId | InteractionId | EventKind | Severity | ActorName
ModelIdentifier | ProviderName | DurationMs | Summary | MetadataJson | CreatedUtc
```

### RolePlayV2CompletionMetadata  (PK: Id INTEGER)
```
SessionId | CycleIndex | ScenarioId | PeakPhase | ResetReason | StartedUtc | CompletedUtc
```

### RolePlayV2FormulaVersionRefs  (PK: Id INTEGER)
```
SessionId | CycleIndex | FormulaVersionId | Name | ParameterPayload | EffectiveFromUtc | IsDefault | CreatedUtc
```

### NarrativeGateProfiles  (PK: Id)
```
Id | Name | IsDefault | CreatedUtc | UpdatedUtc
```

### RPThemeNarrativeGateRules  (PK: Id)
```
Id | ThemeId | SortOrder | FromPhase | ToPhase | MetricKey | Comparator | Threshold
```

### RPThemeProfiles  (PK: Id)
```
Id | Name | IsDefault | CreatedUtc | UpdatedUtc
```

### RPThemeProfileThemeAssignments  (PK: Id)
```
Id | ProfileId | ThemeId | Tier | SortOrder | IsEnabled | Weight
```

### RPThemes  (PK: Id)
```
Id | ProfileId | Label | Description | Category | Weight | IsEnabled | NarrativeGateProfileId | CreatedUtc | UpdatedUtc
```

### Scenarios  (PK: Id)
```
Id | Name | PayloadJson | UpdatedUtc
```

### ScenarioDefinitions  (PK: Id)
```
Id | Label | Description | Category | Weight | VariantOf | IsScenarioDefining
Keywords | DirectionalKeywords | StatAffinities | ScenarioFitRules | PhaseGuidance
IsEnabled | CreatedUtc | UpdatedUtc
```

### StatWillingnessProfiles  (PK: Id)
```
Id | Name | Description | TargetStatName | IsDefault | ThresholdsJson | CreatedUtc | UpdatedUtc
```

### RolePlayV2PairwiseStats  (PK: SessionId, SourceCharacterId, TargetCharacterId)
```
SessionId | SourceCharacterId | TargetCharacterId | StatsJson | UpdatedUtc
```

### RolePlaySemanticInteractionAnalysisState  (PK: Id)
```
SessionId | InteractionId | CharacterId | Status | ErrorMessage | ResultJson
CreatedUtc | UpdatedUtc | AnalyzedUtc
```

### RolePlayV2SemanticEvents  (PK: Id INTEGER)
```
SessionId | InteractionId | EventId | Confidence | MappingId | Direction
ThemeTargetsJson | ProcessedUtc
```

### RPThemeSemanticEventMappings  (PK: Id)
```
Id | ThemeId | EventId | Direction | Delta | ConfidenceMin | ConfidenceMax
ReasonCode | AttributionKey | SortOrder
```

### RPThemeMachineDefinitions  (PK: DefinitionId)
```
DefinitionId | ThemeId | MachineKey | Version | Name | IsActive | IsSeeded | CreatedUtc | UpdatedUtc
```

### RPThemeMachineStates  (PK: StateId)
```
StateId | DefinitionId | StateCode | Label | IsInitial | IsTerminal | SortOrder
```

### RPThemeMachineTransitions  (PK: TransitionId)
```
TransitionId | DefinitionId | FromStateCode | ToStateCode | Priority
TriggerType | GateConfigJson | BlockReasonCode | IsEnabled | CreatedUtc | UpdatedUtc
```

### RolePlayV2ThemeMachineDiagnostics  (PK: EventId)
```
EventId | SessionId | ThemeId | MachineKey | DefinitionVersion | EventType
FromStateCode | ToStateCode | TransitionId | ReasonCode | PayloadJson | OccurredUtc
```

### RolePlayV2ThemeTrackerMeta  (PK: SessionId)
```
SessionId | PrimaryThemeId | SecondaryThemeId | ThemeSelectionRule
ObservedTurnCount | SelectionMinimumTurns | RecentEvidenceJson | UpdatedUtc
```

### RolePlayV2ScenarioHistory  (PK: Id)
```
SessionId | ScenarioId | CompletedAtUtc | InteractionCount
PeakThemeScore | PeakDesireLevel | AverageRestraintLevel | Notes
```

### Other Tables (less frequently queried)
```
AppMetadata | BackgroundCharacterProfiles | BaseStatProfiles
ClimaxBeatEntries | DatabaseBackups | FunctionModelDefaults | HealthCheckResults
HusbandAwarenessProfiles | ParsedStories | Providers | RegisteredModels
RoleDefinitions | RolePlayStatKeywordCategories | RolePlayStatKeywordRules
RPFinishFacialTypes | RPFinishHisControlLevels | RPFinishLocations
RPFinishReceptivityLevels | RPFinishTransitionActions
RPFinishingMoveMatrixRows | RPPositions | RPSteerPositionMatrixRows
RPThemeAIGuidanceNotes | RPThemeFitRuleClauses | RPThemeFitRules
RPThemeGuidancePoints | RPThemeImportIssues | RPThemeImportRuns | RPThemeKeywords
RPThemePhaseGuidance | RPThemeRelationships | RPThemeStatAffinities
RPThemeStatDecayOverrides | RPThemeSuccessorLinks
ScenarioEngineSettings | StyleProfiles | Templates | ThemeCatalog
ThemePreferences | ThemeProfiles | ToneProfiles
StoryAnalyses | StoryCollectionMembers | StoryCollections | StoryRankings
StorySummaries | UserStoryRatings
RolePlayV2DecisionOptions | RolePlayV2DecisionPoints
RolePlayV2ConceptInjections | RolePlayV2UnsupportedSessionErrors
```

## NarrativePhase Values (enum)
`Reset | BuildUp | Approaching | Committed | Climax`

## FitScore Calculation (ScenarioSelectionService.cs)
```
UnpenalizedFitScore = (CharAlign×charW + NarrEvid×narW + PrefPri×prefW) × 100
gateAdjustedScore   = gate.Passed ? weightedScore : weightedScore × gateFailPenaltyMultiplier
boostedScore        = gateAdjustedScore + SuccessorCausalityBoost  (capped 0–100)
FitScore            = boostedScore × fitScoreMultiplier  (1.0 = no cooldown penalty)
Penalty             = UnpenalizedFitScore − FitScore  (≥ 0)
```
FitScoreMultiplier and SuccessorCausalityBoost are stored in DetailsJson in the DB.

## Example Workflow: Inspect a Session
```powershell
# Full analysis in one command (preferred):
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq-session.ps1 -SessionId <guid>

# Or run individual queries:
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 session <id>
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/theme-scores.sql <id>
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/evals.sql <id>
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/phase-transitions.sql <id>
```

## Example: Ad-hoc SQL
```powershell
# Write custom query to a file, then run it
# Use {{id}} in the .sql file — replaced with the second arg
powershell -ExecutionPolicy RemoteSigned -File helpers/dbq.ps1 sql path/to/query.sql <optionalId>
```
