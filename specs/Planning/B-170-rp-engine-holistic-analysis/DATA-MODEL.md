# B-170 - Drama Engine Data Model (planning deliverable P1)

## Proposed D-527 expansion - dynamic session cast & mid-session admission (2026-12-23, NOT YET IMPLEMENTED; pending `DQ-14..DQ-18`)

- `[spec: d527-handoffs/09-DYNAMIC-CAST-AND-SITUATION-HARNESS.md]` Planned Phase 5/6 additions (downstream of the strict
  Phase 0C gate; no runtime schema change landed yet):
  - `DramaStepKind.CastAdmission` (`IDramaJournalStore.cs`) commits a mid-session new-actor introduction as an immutable
    journal step (never mutating committed state in place).
  - `DramaJournalDelta` and `StateDelta` gain an optional trailing `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`
    `CastAdmissionDelta? CastAdmission = null` (`AddedCastMembers`, `AddedAgents`, `AddedDyads`, `AddedReasons`,
    `AddedPairs`, `AddedPresetRefs`, `AddedSpeechProfiles`). Steps without an admission serialize to byte-identical JSON
    and SHA-256 `StateHash`.
  - Step-0 `DramaSessionRecord.ResolvedSetupJson` stays immutable; `DramaStepPlanner.OrderParticipants` reads effective
    cast order at step `k` as `ResolvedSetupJson.Cast` plus committed `CastAdmission` members through step `k`, keeping
    exact 1:1 bijection for both historical replay (`< m`) and post-admission steps (`>= m`).
  - `/roleplay/create` other-man add/remove modifies only the new session's `ResolvedSetupJson`, `SessionSettings.AgentControl`,
    and `SessionSettings.PresetOverrides` — never the active catalog `ScenarioSetup` entry.

## D-527 Window 1 implementation re-stamp - 2026-12-21

- `[code]` When opening a pair-originated encounter, `SceneBoundary.OpeningThirdParticipants` rejects a present
  other-man role binding with a blank identity as `DRAMA-CFG-003`; an absent extra role stays absent. This does not
  establish that every participant source is complete.
- `[code]` `SceneBoundary.BoundaryFact` requires the caller's explicit list of extra participants; null is rejected
  rather than converted to a pair. This validates list presence, not the completeness of its contents.
- `[code]` Must-not deviation diagnostics preserve a model verdict's quote and explicitly record no attributed clause
  when the quote does not uniquely identify one; hard-class findings retain their existing repair path.
- `[code]` `DramaStepPlanner.Direct` forwards each eligibility candidate's concrete bindings unchanged to the agent
  director; missing required initiator bindings are `DRAMA-CFG-002`, not a cast-order substitution.
- `[code; test]` The agent-director journal records the display response on the actual turn, without a separate
  override; per-viewer response data remains separate. Director/headless tests passed 36/36; live acceptance remains open.
- `[code; test]` Commit preparation requires a selected storylet and retains that selection's bindings and exact
  draws; an unsuccessful selection reports its original eligibility diagnostic instead of preparing partial data.
  Headless, preview-parity and orchestrator tests passed 59/59; live acceptance remains open.
- `[code; test]` `PairAlone` derives concealment from the supplied state's committed facts; an independent concealment
  override is no longer accepted. The visibility/scene-brief filter passed 39/39 after correcting an obsolete
  act-effect fixture; live acceptance remains open.
- `[code; test]` A landed betrayal record requires its authored act words; a selected scene floor requires its
  recorded words. Missing words fail explicitly instead of being replaced by the gravity band. Historical inspection
  is unchanged. The betrayal/commit/disclosure test filter passed 57 with 20 pre-existing skips.
- `[code; test]` A finish move's direct and alias limit tags are considered together: any matching hard limit
  excludes the move, regardless of tag or list order. Soft-only limits retain the existing decision behavior.
  `FinishMoveSelectorTests` and `FinishOutcomeSpaceTests` passed 35/35; live acceptance remains open.
- `[code; test]` Extraction positions require non-null `CovertPrivateText`; an explicit empty string is valid.
  `DramaExtractionClient` rejects null with `DRAMA-CFG-002` naming step and agent, and uses the same resolved garment
  reader text for grounding and adjudication. Extraction consumer tests passed 32/32; live acceptance remains open.
- `[code; test]` Invalid JSON syntax in a model extraction answer is reported as an unreadable answer to the existing
  one-repair path; if repair is also unreadable, `DRAMA-EXT-003` records the miss. Missing request/config remains an
  error. `Extract_MalformedJson_UsesExistingRepairPath` and `Extract_MalformedJsonAfterRepair_ReturnsJournalableUnusableAnswer`
  passed; live acceptance remains open.
- `[code; test]` Live `SceneBoundary.PairState` validates durable v2 lifecycle identities; empty history is valid,
  but a missing or malformed required identity fails explicitly. `LegacyPairState` is a separately named historical
  reader, not an absence-based version switch; it reads facts through the requested head inclusive.
  `PairState_ExplicitLifecycleCompatibilityRejectsMixedOrMissingV2Identity` and
  `LegacyPairState_HistoricalHeadExcludesFutureBoundariesAndActs` cover this in source; running-session acceptance remains open.
- `[code]` `PrologueAspectProgress.ForStep` preserves the input `ContractSet` metadata while changing position
  clauses; the builder's garment assertion list is required at orchestration, with empty distinct from null.
- `[code]` A pair-originated `scene-open` with additional participants is tracked as a group within that step, so a
  same-step `scene-close` retains the participant set and act closures read stamped scene/encounter identities.
- `[code]` Room interruption uses `coverZones` only after a complete graph check; a missing list at that point fails
  `DRAMA-CFG-003`. An absent graph and an explicitly empty zone list are not the same stored state.
- `[code]` An uncorroborated engine-clause diagnostic names the matching first-position contract clause; a missing
  match fails `DRAMA-CFG-003`, rather than attributing the report to another clause.
- `[code]` Hand-finish beat contracts require the matching must-not alongside the must-include; verifier validation
  rejects its absence with `DRAMA-CFG-003` instead of inventing a contract clause.
- `[code]` `ScenarioSetup.MaxOtherMen` is a required 1..9 persisted scenario field.
- `[code]` `CoverZone.MaxCoveredParticipants` is required positive capacity.
- `[code]` `DramaSessionRecord.EngineSchemaVersion` gates live continuation; v1 remains replay/inspect-only.
- `[code]` `EncounterParticipantSet` and `EncounterParticipantDeriver` provide explicit membership/observer primitives; live registry transport remains Phase 2.
- `[code; test]` Phase 3 adds the pinned `encounter-joined` FactType (`encounter`, `scene`, concrete `agent`, wife `by`,
  authored `path`). An `advance:join` storylet must author a non-empty `joinPath` (`DRAMA-CFG-002`); committed join
  facts must name the encounter wife and a path (`DRAMA-CFG-003`). Refusal/defer/compromise answers remain
  `advance-answered` facts and do not create membership. Evidence: `CatalogValidatorTests`,
  `PayloadSchemaValidatorTests`, `AdvanceResponseTests`, `EncounterIdentityGapTests`; pack `drama-core@1.9.180`
  (972 entries, hash `ebfb376c989a53db53317587824677b18e95cb722d346d693126e2049629db5e`).
- `[code; test]` I-59: `StepPlan.RouteRelocation` and `RouteApplied` describe encounter-owned routes only. A
  pre-encounter private relocation commits its movement without a route or an invented `EncounterId`; a real route
  still requires durable identity and cannot repeat. `DramaStepOrchestratorTests.PlayStep_PreEncounterPrivateRelocation_CommitsMovementWithoutEncounterRoute`
  and `PlayStep_OpenEncounterPrivateRoomRoute_PersistsSuccessorFrameWithDurableIdentity` cover both paths.
- `[code]` Normal and watcher positions take control from the session's `SessionSettings.AgentControl` map, not the
  setup's cast-control flag. Missing or invalid control fails `DRAMA-CFG-002`; an absent watcher needs no entry.
- `[code]` A blocked exposure-gate result must carry its failure reason, and a spark CEL result must be numeric.
  Invalid inputs fail `DRAMA-CFG-002` rather than becoming a generic label or zero.
- `[code]` A durable `EncounterId` in a committed plan serializes as `{"value":"enc:<step>:<scene>"}` and reads
  through `EncounterId.Parse`; malformed or noncanonical values are rejected, not substituted.
- `[code]` Exposure context resolves the scenario environment through `SceneBriefBuilder.SelectEnvironment`, with no
  optional alternate source. Open-commitment collapse preserves an absent optional target as null, not an empty key.
- `[code]` An authored sightline's source must resolve to a vantage and its destination to a vantage or cover zone;
  `RoomGraph.Describe` reports invalid endpoints as `DRAMA-CFG-002`. A missing sightline is not a blocked sightline.
- `[code]` `AgentDirector` checks consumed display families only when the storylet actually names a family; it does
  not substitute an empty family.
- `[code]` Claim-mode planning reads its six required wife dimensions and situation effects read present actors'
  required dimensions from seeded agent state via `RequiredDimension.Read`. Missing inputs fail `DRAMA-CFG-002`;
  a stored zero is valid, and an absent optional husband is not fabricated.
- `[code]` `advance-started` recognition requires the explicit authored initiator role and matches its complete
  role token; `other2` is not `other`. Missing or blank role fails `DRAMA-CFG-002`.
- `[code]` Writer memory uses configured `TimeframeProfile.historyWindow.memory.excerptOlderBeats` directly after
  validating it is nonnegative; negative values fail explicitly and zero is valid.
- `[code]` `EngineSettings.exposureRisk.stateBonus.maxTiers` is required to be nonnegative; `ExposureRisk.Of` rejects
  an invalid negative value with `DRAMA-CFG-002` rather than clamping it to zero.
- `[code]` `PayloadSchemaValidator` requires `exposureRisk.stateBonus.maxTiers` to be present in authored JSON;
  omission fails `DRAMA-CFG-002`, while explicitly authored zero is valid.
- `[code]` `AffairPlacement.Ambient` requires each dimension it reads from a present agent; a missing dimension fails
  `DRAMA-CFG-002` and an authored zero remains zero.
- `[code]` `AffairContext` represents an absent other man by two null dimensions; present zero values participate in
  the pair average. Partial or out-of-range risk inputs fail `DRAMA-CFG-002` rather than being clamped.
- `[code]` A present null `encounter-frame.encounter` value fails `DRAMA-CFG-003` naming the fact and argument;
  historical decimal and canonical v2 string identities keep their existing representations.

| Field | Value |
|---|---|
| Status | **DRAFT 2026-11-03.** The operator accepted the B-193 spec the same day (O-19), so sections 4-7 follow it. The S2 subset (marked **[S2]**) freezes at gate G1, once the V1 verdict is known. Everything else is entity-level and is detailed by the slice that introduces it |
| Authority | Below `ARCHITECTURE-V2.md` and `../B-193-character-relationship-genesis-model/DESIGN-SPEC.md`; above every `SLICE-Sx.md` / `TASKS-Sx.md`. A conflict with ARCHITECTURE-V2 is resolved there first (section 25 change control) |
| Readers | Implementation agents for S2-S9; reviewers |
| Conventions verified against | `SqlitePersistence.InitializeAsync` (one `CREATE TABLE IF NOT EXISTS` block; ids `Guid.NewGuid().ToString()`; timestamps `DateTime.UtcNow.ToString("o")`), `FunctionModelDefaults` (function stored by enum **name**), `IRolePlayStateRepository.StartTurnAsync` / `CompleteTurnAsync`, `SceneImageTurnResolver` (the narrative interaction is the one whose `ActorName` is `"Narrative"`) |

---

## 0. Conventions

| Topic | Rule |
|---|---|
| Storage | SQLite through raw `SqliteConnection`, like every existing repository. Drama DDL is appended to the `SqlitePersistence.InitializeAsync` block in one clearly marked section (`-- Drama Engine (B-170)`). No ORM |
| Ids | Session, step, call, and fact ids: `Guid.NewGuid().ToString()`. Catalog entry ids: lowercase dotted slugs, unique per kind (`ladder.1c.first-kiss`, `om.charmer`). Agent ids inside a session: the scenario setup's cast slug (`becky`, `dean`, `husband`, `guest-1`) |
| Time | Wall-clock columns: ISO-8601 UTC (`"o"`). Story time: integer **clock minutes since the session start** (`world.clock.minute`); hour and day are derived from the timeframe's start |
| Numbers | Every CEL number and every state value is `decimal` (no `double` anywhere in Domain Drama code: determinism, I-04). Values are rounded at commit to the registry precision (`DimensionDefinition.precision`, seeded 2) |
| JSON | `System.Text.Json` with one shared `DramaJson.Options`: camelCase, no indentation, enums as strings, dictionaries serialized in ordinal key order (state uses `SortedDictionary`). The state hash is SHA-256 over this canonical UTF-8 JSON, lowercase hex |
| Randomness | Counter-based SplitMix64: `streamSeed = SplitMix64(sessionSeed XOR Fnv1a64(streamName))`; draw *i* = `SplitMix64(streamSeed + (i + 1) * 0x9E3779B97F4A7C15)`; uniform value = `(decimal)(draw >> 11) / 9007199254740992m`. Each stream keeps its next index in state; every draw is journaled (stream, index, value, purpose) |
| Enums in DB | Stored as their **name** (TEXT), like `FunctionModelDefaults.FunctionName` |
| Fail fast | A required row, entry, or field that is missing throws a `DramaConfigurationException` carrying a diagnostic code from section 12. No `??` defaults, no `catch { }` (I-01, guard test B-176) |
| Layering | Domain types: `DreamGenClone.Domain/RolePlay/Drama/` (pure). Ports and DTOs: `DreamGenClone.Application/RolePlay/Drama/`. Repositories, importers, LLM clients: `DreamGenClone.Infrastructure/RolePlay/Drama/`. Orchestrator, projector, prompt builder: `DreamGenClone.Web/Application/RolePlay/Drama/` |

## 1. Entity map (whole ontology, entity level)

| Entity | Owner | Kind | Slice | Persisted in |
|---|---|---|---|---|
| Catalog entry (all kinds, section 3) | Content pack / operator | Versioned config | S2+ | `DramaCatalogEntries` |
| Content pack state | Seeder | Bookkeeping | S2 | `DramaContentPackState` |
| Drama session | Engine | Session header | S2 | `DramaSessions` (+ legacy `Sessions` row) |
| Genesis seed | Genesis | Session input | S2 | `DramaGenesisSeeds` |
| Step (journal entry) | Journal | Append-only | S2 | `DramaSteps` |
| LLM call | Journal | Append-only | S2 | `DramaLlmCalls` |
| State snapshot | Journal | Derived | S2 | `DramaStateSnapshots` |
| Fact | Journal | Projection | S2 | `DramaFacts` |
| Belief (head) | Journal | Projection | S2 | `DramaBeliefs` |
| Arc instance | State | Derived, descriptive | S2 | Inside the state snapshot |
| World object | State | Runtime | S5 | Inside the state snapshot |
| Interrogation index | W7 | FTS5 | S7 | `DramaViewIndex` (FTS5, entity level only) |
| Reader transcript | Projector | Compatibility | S2 | Legacy `Sessions.PayloadJson` interactions + `RolePlayV2Turns` |
| Model assignment per Drama role | Model Manager | Config | S2 | Legacy `FunctionModelDefaults` rows |

## 2. SQLite schema [S2]

### 2.1 `DramaCatalogEntries`

```sql
CREATE TABLE IF NOT EXISTS DramaCatalogEntries (
    Kind TEXT NOT NULL,
    EntryId TEXT NOT NULL,
    Version INTEGER NOT NULL,
    Scope TEXT NOT NULL,              -- 'Global' | 'Scenario:<scenarioId>'
    Status TEXT NOT NULL,             -- 'Active' | 'Retired'
    Origin TEXT NOT NULL,             -- 'ContentPack' | 'Operator'
    PackVersion TEXT NULL,            -- set when Origin = 'ContentPack'
    Title TEXT NOT NULL,
    Description TEXT NOT NULL,        -- plain-language runtime effect (I-17)
    SourceJson TEXT NOT NULL,         -- provenance (I-17), section 10.2
    PayloadJson TEXT NOT NULL,        -- kind schema, section 3
    PayloadHash TEXT NOT NULL,        -- SHA-256 of the canonical payload
    CreatedUtc TEXT NOT NULL,
    CreatedBy TEXT NOT NULL,          -- 'seeder:<packVersion>' | 'operator' | 'import:<fileName>'
    PRIMARY KEY (Kind, EntryId, Version)
);
CREATE INDEX IF NOT EXISTS IX_DramaCatalogEntries_Kind_Scope_Status
    ON DramaCatalogEntries (Kind, Scope, Status);
```

- A version is immutable. Editing writes `Version + 1` with `Origin = 'Operator'`; retiring writes a new version with
  `Status = 'Retired'`. The **current** entry for new sessions is the highest version of `(Kind, EntryId)`; it is
  usable only when its status is `Active`.
- Scope inheritance (A-20): a `Scenario:<id>` entry with the same `(Kind, EntryId)` as a `Global` entry overrides it
  for that scenario. The resolver returns the winning entry **and** its source; `DramaConfigResolved` records both.
- Seeder rule (R-5): insert a pack entry when `(Kind, EntryId)` is absent; when the current version has
  `Origin = 'ContentPack'` and a different `PayloadHash`, insert a new version; when the current version has
  `Origin = 'Operator'`, skip it and report it. The seeder never updates or deletes rows.

### 2.2 `DramaContentPackState`

```sql
CREATE TABLE IF NOT EXISTS DramaContentPackState (
    PackId TEXT NOT NULL PRIMARY KEY,     -- 'drama-core'
    PackVersion TEXT NOT NULL,
    PackHash TEXT NOT NULL,
    AppliedUtc TEXT NOT NULL,
    ReportJson TEXT NOT NULL              -- {inserted:[], upgraded:[], skippedOperatorEdited:[], unchanged:n}
);
```

### 2.3 `DramaSessions`

```sql
CREATE TABLE IF NOT EXISTS DramaSessions (
    SessionId TEXT NOT NULL PRIMARY KEY,  -- = RolePlaySession.Id (legacy Sessions row exists too)
    ScenarioId TEXT NOT NULL,
    Status TEXT NOT NULL,                 -- 'Genesis' | 'Ready' | 'Running' | 'Completed' | 'Failed'
    SeedValue INTEGER NOT NULL,           -- 64-bit session seed
    PinnedCatalogJson TEXT NOT NULL,      -- {kind: {entryId: version}}
    SettingsJson TEXT NOT NULL,           -- section 4.4 SessionSettings
    ResolvedSetupJson TEXT NOT NULL DEFAULT '', -- projected ScenarioSetup snapshot; empty = legacy active-setup path
    HeadStepIndex INTEGER NOT NULL,       -- -1 before genesis is accepted
    HeadStateHash TEXT NULL,
    ProjectionStepIndex INTEGER NOT NULL, -- last step projected to the transcript (section 9)
    CompletionJson TEXT NULL,             -- basins per arc instance + closing storylet, when Completed
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
);
CREATE INDEX IF NOT EXISTS IX_DramaSessions_Scenario ON DramaSessions (ScenarioId);
```

`ResolvedSetupJson` is additive (`ALTER TABLE ... DEFAULT ''`). Empty means a pre-bridge session and
uses the legacy active-setup path; the location bridge never rewrites an existing session.

### 2.4 `DramaGenesisSeeds`

```sql
CREATE TABLE IF NOT EXISTS DramaGenesisSeeds (
    SessionId TEXT NOT NULL PRIMARY KEY,
    Status TEXT NOT NULL,                 -- 'Draft' | 'Accepted'
    Mode TEXT NOT NULL,                   -- 'Review' | 'AutoAccept' | 'Interview'
    SeedJson TEXT NOT NULL,               -- GenesisSeed, B-193 DESIGN-SPEC section 8.4
    DiagnosticsJson TEXT NOT NULL,        -- GEN-xxx list
    AcceptedBy TEXT NULL,                 -- 'Operator' | 'AutoAccept'
    AcceptedUtc TEXT NULL,
    DerivedFromSessionId TEXT NULL,       -- pinned seed source
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
);
```

A `Draft` seed may be replaced until it is accepted; an `Accepted` seed is immutable and its step-0 journal entry
exists (I-19).

### 2.5 `DramaSteps` (the journal)

```sql
CREATE TABLE IF NOT EXISTS DramaSteps (
    StepId TEXT NOT NULL PRIMARY KEY,
    SessionId TEXT NOT NULL,
    StepIndex INTEGER NOT NULL,           -- 0 = genesis
    Attempt INTEGER NOT NULL,             -- 1.. ; failed attempts keep their own rows
    Status TEXT NOT NULL,                 -- 'Committed' | 'Failed' | 'Truncated'
    Kind TEXT NOT NULL,                   -- 'Genesis' | 'Moment' | 'TimeSkip' | 'Closing'
    ParentStepId TEXT NULL,
    InputJson TEXT NOT NULL,              -- classified intake (Continue | FreeTextSteer | PickedStorylet | OperatorAgentAction | Command)
    PlanJson TEXT NULL,                   -- StepPlan (ARCHITECTURE-V2 section 9)
    IntentionsJson TEXT NULL,             -- derived intentions per agent at selection time (observability)
    EligibilityJson TEXT NULL,            -- eligible set with salience terms and the draw
    DrawsJson TEXT NOT NULL,              -- RngDraw[]
    RendersJson TEXT NULL,                -- StepProse { scene, positions: PositionProse[] } + close text (older rows: renders[] + close; still read)
    VerificationJson TEXT NULL,           -- VerifierResult per attempt
    FactsJson TEXT NULL,                  -- committed facts (section 6.3)
    DeltasJson TEXT NULL,                 -- {path: {before, after}}
    ClockStart INTEGER NULL,
    ClockEnd INTEGER NULL,
    StateHashBefore TEXT NULL,
    StateHashAfter TEXT NULL,
    FailureJson TEXT NULL,                -- {code, message, details}
    TurnId TEXT NULL,                     -- RolePlayV2Turns.TurnId once projected
    CreatedUtc TEXT NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS UX_DramaSteps_Committed
    ON DramaSteps (SessionId, StepIndex) WHERE Status = 'Committed';
CREATE INDEX IF NOT EXISTS IX_DramaSteps_Session ON DramaSteps (SessionId, StepIndex, Attempt);
```

- Truncation (I-09) sets `Status = 'Truncated'` on committed steps after the edited index (S6); rows are never
  deleted by the engine.

### 2.6 `DramaLlmCalls`

```sql
CREATE TABLE IF NOT EXISTS DramaLlmCalls (
    CallId TEXT NOT NULL PRIMARY KEY,
    SessionId TEXT NOT NULL,
    StepId TEXT NOT NULL,
    Role TEXT NOT NULL,                   -- AppFunction name (section 11)
    Purpose TEXT NOT NULL,                -- 'render:<agentId>' | 'repair:<agentId>:<n>' | 'verify' | 'close' | 'extract' | 'genesis' | 'genesis-repair'
    Attempt INTEGER NOT NULL,
    ModelIdentifier TEXT NOT NULL,
    ProviderName TEXT NOT NULL,
    RequestJson TEXT NULL,                -- {system, user, temperature, topP, maxTokens, thinking}; NULL after compaction
    ResponseText TEXT NOT NULL,           -- raw output; never compacted (replay source, I-04)
    ParsedJson TEXT NULL,
    DurationMs INTEGER NOT NULL,
    CreatedUtc TEXT NOT NULL,
    CompactedUtc TEXT NULL
);
CREATE INDEX IF NOT EXISTS IX_DramaLlmCalls_Session_Step ON DramaLlmCalls (SessionId, StepId);
```

### 2.7 `DramaStateSnapshots`

```sql
CREATE TABLE IF NOT EXISTS DramaStateSnapshots (
    SessionId TEXT NOT NULL,
    StepIndex INTEGER NOT NULL,
    StateHash TEXT NOT NULL,
    StateJson TEXT NOT NULL,              -- DramaState, section 6
    CreatedUtc TEXT NOT NULL,
    PRIMARY KEY (SessionId, StepIndex)
);
```

A snapshot is written for step 0 and every `EngineSettings.snapshotEveryK` committed steps (seeded value 1 in S2).
Loading the head = latest snapshot + replay of `DeltasJson` for later steps.

### 2.8 Projections: `DramaFacts`, `DramaBeliefs`

```sql
CREATE TABLE IF NOT EXISTS DramaFacts (
    FactId TEXT NOT NULL PRIMARY KEY,
    SessionId TEXT NOT NULL,
    StepIndex INTEGER NOT NULL,
    FactTypeId TEXT NOT NULL,
    ArgsJson TEXT NOT NULL,
    Provenance TEXT NOT NULL,             -- Engine | Prose | Steer | Operator | Genesis | Rationalization
    Channel TEXT NOT NULL,                -- Public | Covert | Private | World | Backstory
    Truth INTEGER NOT NULL,               -- 1 = true in the world; 0 = the content of a lie
    ClockMinute INTEGER NOT NULL,
    IsMilestone INTEGER NOT NULL,
    PlannedCheckId TEXT NULL,
    EvidenceSpan TEXT NULL
);
CREATE INDEX IF NOT EXISTS IX_DramaFacts_Session_Type ON DramaFacts (SessionId, FactTypeId, StepIndex);

CREATE TABLE IF NOT EXISTS DramaBeliefs (
    SessionId TEXT NOT NULL,
    HolderId TEXT NOT NULL,
    PropositionKey TEXT NOT NULL,         -- section 5.6
    BelievedValue INTEGER NOT NULL,
    Confidence TEXT NOT NULL,             -- decimal as invariant-culture text
    Level INTEGER NOT NULL,               -- 0..2
    AboutAgentId TEXT NULL,
    Pretence TEXT NOT NULL,               -- None | Conceal | Feign
    SourceFactId TEXT NULL,
    StepIndex INTEGER NOT NULL,
    PRIMARY KEY (SessionId, HolderId, PropositionKey)
);
```

Both are rebuildable from the journal (a DbQuery command `drama-rebuild-projections <sessionId>` proves it).

### 2.9 Legacy touch points (approved; listed in `SLICE-S2.md`)

| Touch point | Change | Why |
|---|---|---|
| `RolePlaySession` (`DreamGenClone.Web/Domain/RolePlay/RolePlaySession.cs`) | New property `EngineKind` of new enum `RolePlayEngineKind { Legacy = 0, Drama = 1 }` | A-13 routing. Every pre-existing session is legacy by definition, so the enum's zero value is the correct reading of old payloads, not a substitute; new sessions always set it explicitly |
| `RolePlaySessionStatus` | Add `Completed = 2` (set only by the Drama Engine) | A-17 |
| `RolePlaySessionsList.razor` | Route Drama sessions to the Drama workspace; show `Completed` | A-13 |
| `AppFunction` | Append `DramaRender`, `DramaNarrativeClose`, `DramaVerifier`, `DramaExtraction`, `DramaGenesis`, `DramaContentConversion` (S2); `DramaOutline` (S4); `DramaInterrogation` (S7) | Section 11 |
| `FunctionModelDefaults` rows | Seeded per section 11 | A-33 |
| `IRolePlayStateRepository` | Used (not changed) by `CompatibilityProjector` only: `StartTurnAsync` + `CompleteTurnAsync` | A-27; the isolation test allows this one dependency |
| Scene-image narrative context | Engine-neutral port for the explicitness input the image prompt builders read from `AdaptiveState.CurrentPhase` (section 9.3) | E12 |

## 3. Catalog kinds and payload schemas

Notation: `Cel<T>` is a CEL expression string of type `T`; `?` = optional (absent is meaningful and documented, never
defaulted); `[]` = list. Every payload also has the row-level `Title`, `Description`, and `SourceJson`.

### 3.1 Kinds by slice

| Kind | Purpose | Slice | Editor (EDITORS-S2) |
|---|---|---|---|
| `DimensionDefinition` | Registry of every state path | S2 | Guided form |
| `FactType` | Fact schema, effects, influence | S2 | Guided form |
| `Storylet` | Situations | S2 | Purpose-built |
| `ArcRecognizer` | Milestones and basins | S2 | Purpose-built |
| `ReasonDefinition` | Reasons to transgress | S2 | Guided form |
| `DriftRule` | Time-based effects | S2 | Guided form |
| `BoundaryRule` | Hard content boundaries | S2 | Guided form |
| `IntensityRung` | Heat directives per rung | S2 | Guided form |
| `TimeframeProfile` | Clock, span, ceiling envelope | S2 | Guided form |
| `TempoBounds` | Clock advance and word bands per tempo | S2 | Guided form |
| `VerifierPolicy` | Repair limit and per-class policy | S2 | Guided form |
| `TendencyBundle` | Session biases over storylet tags | S2 | Purpose-built |
| `EngineSettings` | Engine-wide settings | S2 | Guided form |
| `WritingStyle` | Prose style directives | S2 | Guided form |
| `RoleDefinition` | Roles and their agenda families | S2 | Guided form |
| `CharacterPreset` | B-193 layer presets | S2 (Party) / S3 | Purpose-built |
| `CharacterDefinition` | A character across scenarios (identity ref, presets, hard limits) | S2 | Purpose-built |
| `OriginType` | B-193 section 5 | S2 | Guided form |
| `CompatibilityRule` | B-193 section 6 | S2 | Guided form |
| `GenesisRule` | Need / affect seeds, contradictions, requirements | S2 | Guided form |
| `Vocabulary` | Tag lists (sexual tags, attraction tags, agenda tags, arc-direction lexicon, leak lexicon) | S2 | Guided list editor |
| `ScenarioSetup` | The scenario's Drama section (scope `Scenario:<id>`) | S2 | Scenario editor's Drama section only |
| `SessionPreset` | Tendencies + caps bundles | S4 | entity level |
| `PositionRule` | Position / finish vocabularies + CEL selection | S4 | entity level |
| `WorldObjectDefinition`, `ScheduleDefinition` | World model depth | S5 | entity level |

`MilestoneKind` (named in ARCHITECTURE-V2 section 18) is folded into `ArcRecognizer.milestones`: milestone ids are
unique per recognizer and storylets reference `(recognizerId, milestoneId)`.

### 3.2 Payload schemas [S2]

```text
DimensionDefinition {
  path: string                          // "need.attention", "dyad.trust", "intimacy.frequency", "location.privacy"
  owner: Agent | Dyad | Couple | Location | World | Session
  type: Number | Enum | Bool
  min?: decimal, max?: decimal, precision?: int      // required when type = Number
  enumValues?: string[]                               // required when type = Enum
  symmetric?: bool                                    // required when owner = Dyad
  overflow: Clamp | Reject                            // what add() does at the bounds
  writableBy: (Effect | Drift | Genesis)[]            // validator scope
  label: string, help: string, example: string
}

FactType {
  category: LoadBearing | Texture
  observability: Observable | Interpretive   // amended 2026-11-10: required. Observable names an event prose can show;
                                             // Interpretive names a reading of a scene. Only Observable may reject a
                                             // step as a prose-originated load-bearing fact (ARCHITECTURE-V2 section 14)
  outcomeClass?: Crossing | Disclosure | Perception | Commitment | Presence   // required when LoadBearing
  args: { name: string, type: Agent | Location | Proposition | Tag | Number | Text, required: bool }[]
  effects: CelEffect[]                                // bindings: the args
  influence: { perceiver: AnyPerceiver | <argName>, effects: CelEffect[] }[]   // applied only to perceivers (ARCHITECTURE-V2 section 10)
  milestoneCandidate: bool
  extractionHint: string                              // one line for the extraction prompt
}

Storylet {
  initiator: { role: string } | { world: true }
  intention?: { predicate: Cel<bool>, strength: Cel<decimal> }   // required unless initiator.world
  roles: { name: string, eligibility: Cel<bool>, renders: bool, order: int }[]
  participantSpec?: {
    otherMen: {
      mode: None | Exact | AtLeast | AllCurrent
      min: int, max?: int
      scope: AnyEligiblePool | CurrentEncounterOnly | OutsideCurrentEncounter
      symmetricSlots: bool, requiresJoinConsent: bool
    }
    husband: Optional | RequiredAbsent | RequiredOutsider | RequiredKnownWatcher | RequiredParticipant | RequiredPresent
    allowInSharedEncounter: bool
    budgetCost: int
  }   // D-527 Phase 6: required by validation for group.*, compete.*, rival.*, act.group.*, display.multi-viewer, and om.ask-to-join; also required when groupScene = true
  preconditions: Cel<bool>
  interest: Cel<decimal>                              // may read recent.* (only here)
  tags: string[]                                      // tendency:*, agenda:*, content:*, class:*
  checks: {
    id: string, class: OutcomeClass, subjectRole: string, propensity: Cel<decimal>,   // 0..1
    outcomes: { id: string, effects: CelEffect[], contract: { mustInclude: string[], mustNot: string[] },
                endsEncounter: bool }[]
  }[]
  effects: CelEffect[]                                // applied on commit regardless of outcome
  contract: {
    mustInclude: string[], mustNot: string[], stopCondition: string,
    covertActions: { id: string, actorRole: string, description: string,
                     noticing: { observer: <roleName> | AnyPresent, propensity: Cel<decimal> }[] }[]
  }
  tempo: string                                       // TempoBounds entry id
  intensityBand: { min: int, max: int }
  cooldown: { minutes?: int, steps?: int, scope: Storylet | Binding | { tag: string } }   // at least one of minutes / steps
  milestones: { recognizerId: string, milestoneId: string, onOutcome?: string }[]
  closesBasins?: string[]                             // closing storylets only: "<recognizerId>:<basinId>" or "<recognizerId>:unnamed"
  participantSpec?: {                                 // D-527 Phase 6: authored metadata; [code] current binder does not consume it
    otherMen: {
      mode: None | Exact | AtLeast | AllCurrent
      min: int, max: int                               // 0..9; None = 0/0; Exact = 1 or 2; AtLeast/AllCurrent = 1..max
      scope: AnyEligiblePool | CurrentEncounterOnly | OutsideCurrentEncounter
      symmetricSlots: bool                             // true only for Exact(2)
      requiresJoinConsent: bool
    }
    husband: Optional | RequiredAbsent | RequiredOutsider | RequiredKnownWatcher | RequiredParticipant | RequiredPresent
    allowInSharedEncounter: bool
    budgetCost: int
  }
}

ArcRecognizer {
  roles: { name: string, eligibility: Cel<bool> }[]
  milestones: { id: string, label: string, repeatable: bool, factPattern: Cel<bool> }[]
  episode?: { start: string /*milestone id*/, end: Cel<bool> }                    // re-entrant episodes
  basins: { id: string, label: string, ending: string /*O-15 ending id*/, predicate: Cel<bool>, closingTags: string[], ambient?: bool }[]   // >= 2; ambient defaults false (terminal)
  unnamedBasin: { label: string, closingTags: string[] }                          // required (O-15)
}

ReasonDefinition {
  subjectRole: string
  entry: Cel<bool>, exit: Cel<bool>                   // different predicates = hysteresis (A-24)
  progress: { factTypeId: string, condition?: Cel<bool>, amount: Cel<decimal> }[]
  driftPerHour?: Cel<decimal>
  // 2026-11-23: `crossingSupport` is REMOVED. No runtime read it (crossing propensity is the state-driven resistance
  // gate), so the field was dead config; the operator deleted it rather than keep a mechanism the engine does not have.
}

DriftRule {
  owner: Agent | Dyad | Couple
  applies: Cel<bool>                                  // bindings: self | a, b
  perHour: CelEffect[]                                // scaled by elapsed clock hours
}

BoundaryRule {
  scope: Global | { scenario: string } | { character: string }
  kind: Tag | Predicate | Lexicon
  tags?: string[], predicate?: Cel<bool>, lexicon?: string[]
}                                                      // applied at selection, steer intake, verification, extraction (always all four, I-06)

IntensityRung {
  rung: int                                           // 1..n, unique
  label: string
  directives: { scene: string, prose: string, voice: string, tone: string, focus: string, heat: string }
  rulesOfThumb: string[]
  avoid: string[]
  imageNarrativePhase: string                         // section 9.3: the legacy image-explicitness input for this rung
}

TimeframeProfile {
  start: { dayIndex: int, minuteOfDay: int }
  spanMinutes: int
  endBehavior: Close | OfferExtend
  intensityEnvelope: { fromMinute: int, toMinute: int, maxRung: int }[]          // permits, never commands (A-41)
  historyWindow: {
    steps: int, hours: int,
    memory: { fullRecentBeats: int, excerptOlderBeats: int, excerptSentences: int, excerptMaxChars: int }  // D-501; required, no default
  }
}

TempoBounds {
  minMinutes: int, maxMinutes: int, jitterPercent: int,
  wordTarget: { min: int, max: int }
}

VerifierPolicy {
  maxRepairs: int
  perClass: { Crossing | Disclosure | Perception | Commitment | Presence | Style | Tempo | Format | Leak | Boundary : RejectStep | AcceptWithDeviation }
  deterministic: { wordBandTolerancePercent: int, absentNameCheck: bool, covertLeakCheck: bool }
}

TendencyBundle {
  tagWeights: { tag: string, weight: decimal }[]      // weight multiplies salience; capped by session tendencyInfluence
  recognizers: string[]                               // arc recognizers this tendency cares about (inspector, summary)
  scenarioDistinction?: string                        // migrated note shown in the editor
}

EngineSettings {                                      // one Global entry 'engine'; scenario entries may override fields
  snapshotEveryK: int
  promptRetentionSteps: int
  suggestionsTopK: int
  tendencyInfluenceCap: decimal                       // 0..1
  genesisClickSpread: decimal
  maxRepairsGenesis: int
  sectionBudgets: { system: int, self: int, location: int, history: int, beliefs: int, contract: int, style: int, format: int }   // characters
  channelFormat: { publicTag: string, covertTag: string, privateTag: string }                                                   // A-35
  modelSeeds: { role: string, temperature: decimal, topP: decimal, maxTokens: int, thinking: string }[]                         // section 11
  autoPlay: { maxSteps: int }
  sessionDefaults: { tendencyInfluence: decimal, crossingPropensityScale: decimal, intensityFloor: int, intensityCeiling: int,
                     genesisMode: Review | AutoAccept }                     // pre-fills on session creation; seeded genesisMode = Review (O-12)
  advanceResponse: {                                                        // required for advances; no runtime formula/floor/interval fallback
    bands: { band: int, acceptFloor: decimal, compromiseFloor: decimal, deferFloor: decimal }[]  // contiguous, monotonic floors
    formula: { baseScore: decimal, differenceScale: decimal, libidoWeight: decimal, arousalWeight: decimal,
               attractionWeight: decimal, conscienceWeight: decimal, boundaryWeight: decimal, privacyWeight: decimal,
               guiltWeight: decimal, wifeReceptivityWeight: decimal, wifeAttentionWeight: decimal,
               wifeMarriageDissatisfactionWeight: decimal, otherPursuitWeight: decimal, otherTrustWeight: decimal,
               otherStakesWeight: decimal, otherAttentionWeight: decimal }
    deferralMinutes: int                                                     // required positive story-clock interval
  }
}

WritingStyle { directives: string[], perspective: string, tense: string, avoid: string[] }

RoleDefinition {
  roleId: string                                      // wife | husband | other-man | background
  agendaTags: string[]                                // agenda families this role can initiate
  transgressionAgendaTags: string[]                   // the subset that is about the transgression (NS-3)
  presetLayers: (Personality | SexualSelf | Marriage | Circumstance)[]
  dimensionRanges: { path: string, min: decimal, max: decimal }[]                  // role-wide bounds the presets must sit inside
}

CharacterPreset {
  layer: Personality | SexualSelf | Marriage | Circumstance
  roles: string[]
  ranges: { path: string, min: decimal, max: decimal }[]
  traitTags?: string[], attractions?: string[]
  desires?: { pool: { tag: string, weight: decimal }[], count: { min: int, max: int } }
  fantasies?: { pool: { tag: string, weight: decimal }[], count: { min: int, max: int } }
  softLimits?: string[]
  couple?: { types: string[], frequency: Range, variety: Range, initiativeBalance: Range,
             satisfaction: { role: string, range: Range }[], love: { role: string, range: Range }[],
             commitment: { role: string, range: Range }[], resentment: { role: string, range: Range }[] }  // layer = Marriage
  voice?: string
}

CharacterDefinition {
  identity: { source: LegacyCharacterTemplate | ScenarioCharacter | Persona, ref?: string }
  presets: { personality: PresetOptions, sexualSelf: PresetOptions, circumstance?: PresetOptions }
  narrow?: { path: string, min: decimal, max: decimal }[]                          // must sit inside every option's ranges
  hardLimits: string[]                                // explicit; [] is valid (GEN-006)
  statedFacts: PropositionSeed[]
  voice: string
}

OriginType {
  ranges: { access: Range, familiarity: Range, stakes: Range,
            trustWithHusband?: Range, closenessWithHusband?: Range, power?: Range }
  discoveryChannels: string[]
  impliedRelations: { label: string, relation: string }[]                         // off-screen backstory people
  backstoryFacts: { factTypeId: string, args: object }[]                          // e.g. prior intimacy for 'her ex'
}

CompatibilityRule { applies: Cel<bool>, effects: { dimension: string, amount: Cel<decimal> }[] }   // bindings a, b

GenesisRule {
  ruleKind: NeedSeed | AffectSeed | Contradiction | Requirement
  target?: string, value?: Cel<decimal>              // NeedSeed / AffectSeed (binding self)
  predicate?: Cel<bool>, code?: string, message?: string, resolutions?: string[]   // Contradiction / Requirement
}

Vocabulary { listId: string, entries: { key: string, label: string, description: string }[] }

ScenarioSetup {                                       // scope Scenario:<id>; one entry per scenario
  timeframeId: string, writingStyleId: string
  maxOtherMen: int                                    // required 1..9; cast above capacity fails and is never truncated
  cast: { agentId: string, characterDefinitionId: string, role: string,
          control: Engine | OperatorChoice, principal: bool, statedFacts: PropositionSeed[],
          voyeur?: bool }[]                           // voyeur is set on the resolved session snapshot, not authored
  pairs: { a: string, b: string, originTypeId?: string, statedFacts: PropositionSeed[] }[]   // absent origin = genesis proposes it
  couples: { a: string, b: string, marriage: PresetOptions, stated?: { type?: string, frequency?: decimal } }[]
  arrangement?: string                                // absent = chosen at session creation or proposed by genesis
  locations: { id: string, label: string, legacyLocationId?: string, privacy: decimal, adjacent: string[],
               description: string, voyeurDescription?: string, isDramaOnly?: bool }[]
  startPresence: { agentId: string, locationId: string }[]
  openingStoryletIds: string[]
  tendencies: { tendencyId: string, weight: decimal }[]                           // pre-filled on session creation
  boundaryRuleIds: string[]
  sessionDefaults?: { intensityFloor?: int, intensityCeiling?: int }             // scenario override of EngineSettings.sessionDefaults (A-20)
}
```

For a non-facial-feed finish-resolve storylet rendered with a watcher, `contract.mustInclude` must contain a
nonblank authored action. `ContractBuilder` reports a missing action as `DRAMA-CFG-002`; it does not invent one.

**D-527 Phase 6 participant binding rules (operator-approved 2026-12-22).** `participantSpec` is optional on
unrelated storylets; on the families listed above, every nested field except `otherMen.max` is required. `None` uses
`min: 0, max: 0`; `Exact` uses `min >= 1` and `max = min`, and supports at most two other men; `AtLeast` and
`AllCurrent` use `min >= 1` and may omit `max` for an unbounded authored scope. If `max` is present on either, it must
be at least `min`. `budgetCost` must be positive. These are payload/schema constraints; they do not claim that runtime
dynamic binding, join lifecycle, or participant-wide response has been implemented.

`CastMember.voyeur` is derived at session creation from the scenario character's encounter profile
(`HiddenVoyeur` or `EncounterStats["Voyeurism"] > 45`) and stored in `ResolvedSetupJson`; it is not
authored in the active base setup. `voyeurDescription`/`isDramaOnly` are the location-bridge fields.

`Range` = `{ min: decimal, max: decimal }`. `PropositionSeed` = `{ factTypeId, args, truth, channel: Backstory }`.
`PresetOptions` = `{ options: { presetId: string, weight: decimal }[] }` with at least one option; one option means the
preset is fixed, several mean genesis draws one per session on stream `genesis.sample` (shown and changeable on the
review screen). There is no implicit option list.

## 4. Agents, dyads, couples, and session settings [S2] (B-193)

### 4.1 Agent

```text
AgentRuntime {
  agentId, role, control (Engine | Operator), principal: bool, displayName, characterDefinitionId,
  locationId,
  dims: SortedDictionary<path, decimal>             // need.*, disposition.*, drive.*, sex.libido, affect.*, circ.*
  enums: SortedDictionary<path, string>
  desires: string[], fantasies: string[], limits: { tag, hard }[], attractions: string[], traitTags: string[]
}
```

`dims["disposition.voyeurism"]` is ordinary sampled state. The Drama voyeur-prompt gate is the
scenario character's encounter profile (`HiddenVoyeur` / `Voyeurism > 45`), snapshotted as
`CastMember.Voyeur`; do not read the dimension for that gate.

### 4.2 Dyad and couple

```text
DyadRuntime {                                       // key "a|b" for directed dims; symmetric dims under the ordinal-sorted key
  a, b, originTypeId?, dims: SortedDictionary<dim, decimal>
}
CoupleRuntime {                                     // key = ordinal-sorted "a|b"
  a, b, type, frequency, variety, initiativeBalance, satisfaction: SortedDictionary<agentId, decimal>
}
```

### 4.3 Reasons, beliefs, arcs

```text
ReasonTrack { agentId, reasonId, progress: decimal, active: bool }
Belief { holderId, propositionKey, believedValue: bool, confidence: decimal, level: 0..2, aboutAgentId?, pretence, sourceFactId? }
ArcInstance { instanceId, recognizerId, bindings: {role -> agentId}, episode: int, milestones: {milestoneId -> factId}, basin? }
```

### 4.4 Session settings (`DramaSessions.SettingsJson`)

```text
SessionSettings {
  tendencies: { tendencyId, weight }[]              // chosen at creation (pre-filled from ScenarioSetup)
  tendencyInfluence: decimal                         // <= EngineSettings.tendencyInfluenceCap
  crossingPropensityScale: decimal                   // A-11b session control
  intensity: { floor: int, ceiling: int, pin?: int }
  agentControl: { agentId -> Engine | Operator }
  arrangement: string
  genesisMode: Review | AutoAccept
  autoPlay: bool
}
```

Every field is required at creation; the session-creation page pre-fills them from the scenario setup (tendencies,
`sessionDefaults` overrides) and `EngineSettings.sessionDefaults`, and shows the source of each (A-20).

## 5. Dimension registry and CEL [S2]

### 5.1 S2 registry

The agent, dyad, and couple dimensions marked "S2" in B-193 DESIGN-SPEC section 3, plus:

| Path | Owner | Type | Notes |
|---|---|---|---|
| `location.privacy` | Location | Number 0-100 | From the scenario setup |
| `world.clock.minute` | World | Number | Read-only (written by the world advancer) |
| `world.clock.hour`, `world.clock.day` | World | Number | Derived, read-only |
| `session.crossingPropensityScale`, `session.tendencyInfluence` | Session | Number | Read-only from settings |
| `reason(<agent>, '<id>').progress` / `.active` | Agent | Number / Bool | One path family per `ReasonDefinition` |

There is no path for a step count, a turn count, a phase, or an arc position (NS-1, I-18).

### 5.2 Grammar

```text
expr     := cond
cond     := or ( "?" expr ":" expr )?
or       := and ( "or" and )*
and      := not ( "and" not )*
not      := "not" not | cmp
cmp      := sum ( ( "==" | "!=" | "<" | "<=" | ">" | ">=" | "in" ) sum )?
sum      := prod ( ( "+" | "-" ) prod )*
prod     := unary ( ( "*" | "/" ) unary )*
unary    := "-" unary | postfix
postfix  := primary ( "." ident ( "(" args? ")" )? )*
primary  := number | string | "true" | "false" | list | object | ident ( "(" args? ")" )? | "(" expr ")"
args     := arg ( "," arg )*
arg      := ( ident ":" )? expr
list     := "[" ( expr ( "," expr )* )? "]"
object   := "{" ( ident ":" expr ( "," ident ":" expr )* )? "}"
```

Numbers are decimal literals; strings use single quotes. Division by zero is a runtime error (`DRAMA-CEL-003`).

### 5.3 Path roots and bindings

| Root | Meaning |
|---|---|
| `agent(x).<dim>` | Agent dimension; `x` is a binding |
| `dyad(x, y).<dim>` | Dyad dimension (direction x -> y; symmetric dims either order) |
| `couple(x, y).<item>` | Couple item (`type`, `frequency`, `satisfaction(x)`) |
| `reason(x, 'id').progress` / `.active` | Reason track |
| `belief(h, 'factType', {args}).confidence` / `.value` / `.level` | Belief of holder `h` |
| `location(x).privacy` | Location of agent `x` |
| `world.clock.*` | Story time |
| `session.*` | Session controls |
| `recent.tension`, `recent.tag('t')` | Rhythm of the last `EngineSettings` window of beats - **Interest only** |
| `arc(x).milestone('id').achieved` | **Arc recognizers and closing storylets only** |

| Context | Bindings in scope |
|---|---|
| Storylet (intention, preconditions, interest, checks, effects) | Its role names; `World` storylets: none |
| Arc recognizer | Its role names |
| Reason | `self` |
| Drift rule | `self` (Agent) or `a`, `b` (Dyad, Couple) |
| Compatibility rule | `a`, `b` |
| Genesis rule | `self` (seeds) or `cast` (contradictions: `cast.role('wife')`) |
| Fact-type effects | The fact's args by name |

### 5.4 Functions

| Function | Type | Meaning |
|---|---|---|
| `min`, `max`, `clamp(x, lo, hi)`, `abs` | decimal | Arithmetic |
| `exists(pattern)` | bool | A committed fact matches `pattern` |
| `count(pattern)` | decimal | Number of matching facts |
| `since(pattern, none: n)` | decimal | Clock minutes since the latest match; `n` when none - **the explicit `none:` argument is required** (validator rule V-009) |
| `together(x, y)` | bool | Same location |
| `alone(x, y)` | bool | Same location and nobody else present |
| `sees(o, s)` | bool | S2: `together(o, s)`; S5: B-169 line of sight when geometry exists |
| `present(x)` | bool | Not off stage |
| `overlap(list1, list2)` | decimal | Count of common tags |
| `has(list, tag)` | bool | Tag membership |
| `spouse(x)` | binding | The agent married to `x`; a runtime error when `x` has none - guard with `married(x)` |
| `married(x)` | bool | `x` is in a couple |

A fact pattern is `fact('factType', {arg: value, ...})`; unspecified args match anything.

### 5.5 Effects

| Effect | Meaning |
|---|---|
| `set(path, value)` | Assign (registry `writableBy` must include the context) |
| `add(path, amount)` | Add; `overflow` decides clamp or reject at the bounds |
| `believe(holder, pattern, value: bool, confidence: n, level: k, pretence: 'None')` | Belief update |
| `fact('type', {args}, channel: 'Public')` | Commit a fact (provenance = the step's) |
| `milestone('recognizerId', 'milestoneId')` | Record a milestone fact |
| `cooldown(key, minutes: n)` / `cooldown(key, steps: n)` | Repetition suppression (the only allowed counter use, A-40) |
| `move(x, 'locationId')` | Presence change |

### 5.6 Proposition key

`<factTypeId>(<arg>=<value>,...)` with args in ordinal name order, for example
`kissed(a=becky,b=dean)`. Used by beliefs and by `exists` caching.

### 5.7 Static validator rules

| Rule | Check | NS |
|---|---|---|
| V-001 | Unknown path or function | - |
| V-002 | Type mismatch | - |
| V-003 | `recent.*` outside `Storylet.interest`; `arc(...)` outside arc recognizers and closing storylets | NS-1 |
| V-004 | Storylet without initiator; non-`World` storylet without intention | NS-2 |
| V-005 | Arc recognizer with fewer than two basins or no `unnamedBasin` | NS-4 |
| V-006 | Contract text matching the `arc-direction-lexicon` vocabulary | A-43 |
| V-007 | Reference to an unknown entry (role, storylet, fact type, rung, tendency, preset, origin type, vocabulary tag) | - |
| V-008 | Preset range outside the registry or the role range; `min > max` | - |
| V-009 | `since(...)` without `none:` | - |
| V-010 | Effect on a path whose `writableBy` excludes the context | - |
| V-011 | A character's hard limit listed in a preset (hard limits belong to characters only) | O-16 |
| V-012 | Scenario coverage: every principal agent can initiate at least two agendas, at least one outside `transgressionAgendaTags` | NS-3 |
| V-013 | Scenario setup has a starting cast and every bound role is filled | O-14 |
| V-014 | Every legacy source referenced in `SourceJson` names a table + row id, a corpus file + section, or a `generated:` method | I-17 |

## 6. Runtime state [S2]

### 6.1 `DramaState`

```text
DramaState {
  sessionId, stepIndex,
  clock: { minute: int },
  agents: SortedDictionary<agentId, AgentRuntime>,
  dyads: SortedDictionary<key, DyadRuntime>,
  couples: SortedDictionary<key, CoupleRuntime>,
  reasons: SortedDictionary<"agentId|reasonId", ReasonTrack>,
  beliefs: SortedDictionary<"holderId|propositionKey", Belief>,
  facts: Fact[] (append order),
  arcs: ArcInstance[] (descriptive; never read by selection),
  cooldowns: SortedDictionary<key, { untilMinute?: int, untilStep?: int }>,
  rng: SortedDictionary<streamName, nextIndex>,
  arrangement: string,
  completion?: { basins: { instanceId -> basinId }, closingStoryletId }
}
```

For a present agent or couple, `AffectMood`, `OpeningSituation`, and `RegisterClause` read the required dimension
from the genesis-seeded `agents`/`dyads` state. A missing required dimension or couple dyad fails with
`DRAMA-CFG-002`, naming the owner and field; zero is a valid stored value, not a missing-value substitute.
An actually absent role retains its no-clause behavior.

`PostEncounterState`, `PostCrossing`, and `StoryletSelector` likewise require the agent dimensions their decisions
read from seeded state. A missing required dimension fails `DRAMA-CFG-002`; an absent husband is a separate,
explicit no-husband case and does not invent husband dimensions.

### 6.2 RNG streams

`genesis.sample`, `genesis.click`, `director.select`, `director.tiebreak`, `checks`, `noticing`, `world.jitter`,
`schedule` (S5). A new stream name is a data-model change.

### 6.3 Fact

```text
Fact { factId, factTypeId, args: SortedDictionary<string, string|decimal>, provenance, channel, truth: bool,
       clockMinute, stepIndex, isMilestone, plannedCheckId?, evidenceSpan? }
```

## 7. Genesis seed [S2]

Stored in `DramaGenesisSeeds.SeedJson` exactly as B-193 DESIGN-SPEC section 8.4. Step 0 (`Kind = 'Genesis'`) holds:
`InputJson` = the genesis request (mode, pinned versions, seed value), `DrawsJson` = every `genesis.*` draw, the
`DramaGenesis` calls in `DramaLlmCalls`, `FactsJson` = backstory and stated facts (`Channel = 'Backstory'`,
`Provenance = 'Genesis' | 'Scenario' | 'Operator'`), `StateHashAfter` = the hash of the initial `DramaState`.

The app-visible harness pins a new accepted seed from its source session, then explicitly uses the session service's
active-catalog repin. It plays only if the resulting runtime pins equal the source session's runtime pins; the accepted
seed retains its original pins. A mismatch fails before play and leaves the new session id available for inspection.

The genesis LLM output schema (validated, GEN-009):

```text
GenesisProposal {
  origins: { a, b, originTypeId, rationale }[],
  backstory: { factTypeId, args, rationale }[],
  couples: { a, b, type, rationale }[],
  arrangement?: { id, rationale },
  climate: string                                  // one paragraph shown on the review screen
}
```

## 8. Journal records [S2]

```text
StepInput { kind: Continue | FreeTextSteer | PickedStorylet | OperatorAgentAction | Command, text?, storyletId?, agentId?, command? }
RngDraw { stream, index, value, purpose }
EligibilityReport { candidates: { storyletId, bindings, eligible, failed: string[] /*which predicate*/, intentionStrength, interest, envelopeFit, tendencyBias, salience }[], drawn }
RenderRecord { agentId, public, covert: { actionId, text }[], private, callIds: string[] }
// RendersJson (ARCHITECTURE-V2 12.1a: the scene render is the step's only writer of the public channel, so the shared
// scene is stored ONCE and a position keeps only its own material):
StepProse { scene: string, positions: PositionProse[], close?: string }
PositionProse { agentId, public?, covert: { actionId, text }[], private, callIds: string[] }
// public is present only when it is the position's OWN text: an operator position's input, or a position's own public
// when the scene render produced no text. An engine position whose public is the shared scene carries no public.
// Backward compatibility: rows written before this payload store { renders: RenderRecord[], close? } (the scene repeated
// as every engine position's public). StepProse.Parse recognises that shape (a top-level `renders` array and no `scene`)
// and reads it: scene = the first render's public, a render keeps its public only when it differs (operator, or a failed
// scene render), close = the old close. A legacy payload that is itself malformed is still DRAMA-CFG-002: this is
// compatibility for already-stored data, not a fallback/default.
VerificationRecord { attempt, pass, violations: { agentId, class, evidence }[] }
```

## 9. Compatibility projection [S2] (A-27, I-11)

### 9.1 Mapping

| Drama | Legacy | Values |
|---|---|---|
| Committed `Moment` / `Closing` step | One `RolePlayTurn` | `StartTurnAsync(sessionId, turnKind: "DramaStep", triggerSource: <input kind>, initiatedByActorName: <initiator display name or "World">, inputInteractionId: <operator input interaction or null>)` then `CompleteTurnAsync(sessionId, turnId, outputIds, succeeded: true)` |
| Each position | One `RolePlayInteraction` | `InteractionType.Npc` (engine agent) or `User` (operator agent); `ActorName` = display name; `Content` = reader text (9.2); `GeneratedByCommand = "DramaRender"`; model fields from the call |
| The close | One `RolePlayInteraction` | `InteractionType.System`, `ActorName = "Narrative"` (what `SceneImageTurnResolver` and the beat analysis look for), `GeneratedByCommand = "DramaClose"` |
| Genesis, time skips | No interaction | Time skips show as clock markers in the Drama workspace only |

Interactions are appended to `RolePlaySession.Interactions` and saved through `ISessionService.SaveRolePlaySessionAsync`.
`DramaSteps.TurnId` and `DramaSessions.ProjectionStepIndex` record the link.

### 9.2 Reader text

Public text first, then each covert segment as its own paragraph, then the private text as one paragraph in
`*...*`. The Drama workspace renders channels from the journal (styled); the legacy text exists for the image
pipeline, export, and debug tools.

**D-500 character memory is not journaled (2026-12-19).** A character's writer-facing `MEMORY` is a pure derived
projection of already-committed `StepProse` rows plus their plans (own public/private/covert and the shared scene when the
character had a non-watcher rendering position; the reader summary and other actors' private/unnoticed covert are never
copied). It adds no journal column, no new table, no `StateCommitter` stage, and no state-hash/replay input. The verifier
keeps the complete structured view reference (raw perceived facts and raw beliefs) separately; the writer's condensed
memory never replaces it.

### 9.3 Image explicitness

The scene-image prompt builders take the legacy `NarrativePhase` from `AdaptiveState.CurrentPhase` as their
explicitness input. Drama sessions have no adaptive state, so S2 adds an engine-neutral port (Application layer)
`ISceneImageNarrativeContext.GetExplicitnessPhaseNameAsync(sessionId, interactionId)`: the legacy implementation
returns the adaptive state's phase name; the Drama implementation returns `IntensityRung.imageNarrativePhase` of the
rung the step was rendered at. The image handler parses the name into the legacy enum (an invalid name fails fast), so
Drama code never references `NarrativePhase`. The implementation is chosen by `RolePlaySession.EngineKind` (session
routing, I-10). No legacy adaptive-state rows are written for Drama sessions.

### 9.4 Ordering and failure

The journal commit is the source of truth; the projection runs after it and is idempotent (keyed by `StepId`). A
projection failure emits `DramaProjectionFailed`, leaves `ProjectionStepIndex` behind `HeadStepIndex`, and blocks the
next step until a projection catch-up succeeds (it never alters the journal).

## 10. Content pack format

### 10.1 Layout

```text
content/drama/
  pack.json                          { packId, packVersion, createdUtc, entryCount, packHash }
  README.md                          what the pack is, how it is produced and seeded
  <Kind>/<entryId>.md                one entry per file
```

### 10.2 Entry file

````text
---
kind: Storylet
entryId: ladder.1c.first-kiss
scope: Global
title: First kiss
---

## Description
Plain-language runtime effect (I-17).

## Source
- legacy: ClimaxBeatEntries#<id> (stage 1, sub-beat c)
- generated: conversion prompt tools/drama-conversion/prompts/ladder-stop-conditions.md v1 (DeepSeek flash, call <id>)

## Payload
```json
{ ... kind payload, section 3.2 ... }
```
````

The parser reads the front matter (`key: value` lines), the `## Description` and `## Source` sections, and exactly one
fenced `json` block under `## Payload`. `SourceJson` = the source list as structured items
(`{type: legacy|corpus|generated, ref, detail}`). The same format is used for the editors' markdown import and export.
`packHash` = SHA-256 over the sorted entry hashes; the seeder records it in `DramaContentPackState`.

## 11. Model Manager rows [S2]

- New `AppFunction` members are appended (names are stored, so existing rows are unaffected).
- The Drama seeder inserts a `FunctionModelDefaults` row for each Drama function that has none: `ModelId` copied from
  the `RolePlayGeneration` row (DeepSeek flash, O-5); `Temperature`, `TopP`, `MaxTokens`, and `ThinkingMode` from
  `EngineSettings.modelSeeds` for that role. If `RolePlayGeneration` has no row, seeding fails with
  `DRAMA-SEED-002`. Existing rows are never changed. Each insert is logged and reported.
- Per-model limits (`.github/instructions/model-evaluation.instructions.md`) apply: `maxTokens` per role must fit
  DeepSeek flash's output ceiling, and thinking is controlled with DeepSeek's own parameter shape.

## 12. Diagnostic codes

| Code | Meaning |
|---|---|
| `DRAMA-CFG-001` | Required catalog entry missing (names kind, id, scope) |
| `DRAMA-CFG-002` | Required field missing or invalid in an entry |
| `DRAMA-CFG-003` | Required Model Manager row missing for a Drama function |
| `DRAMA-CEL-001` | Parse error (entry, field, position) |
| `DRAMA-CEL-002` | Type or path error (validator) |
| `DRAMA-CEL-003` | Runtime error (division by zero, `spouse()` of an unmarried agent) |
| `DRAMA-SEL-001` | No eligible storylet (with the eligibility report) |
| `DRAMA-BUD-001` | Prompt section over budget (names the section) |
| `DRAMA-FMT-001` | Channel format still invalid after repairs |
| `DRAMA-VER-001` | Verifier rejected after the repair limit (`RejectStep` policy) |
| `DRAMA-EXT-001` | Extraction contradicts the verifier |
| `DRAMA-EXT-003` | Extraction answer unreadable after its one repair; treated as silence and its unconfirmed lands outcome withheld (journaled record, not a failed step) |
| `DRAMA-BND-001` | Boundary blocked (selection, steer, verification, or extraction) |
| `DRAMA-JRN-001` | Replay state-hash mismatch |
| `DRAMA-PRJ-001` | Projection failed |
| `DRAMA-SEED-001` | Content pack entry invalid |
| `DRAMA-SEED-002` | `RolePlayGeneration` has no Model Manager row to copy |
| `GEN-001` .. `GEN-011`, `GEN-W01`, `GEN-W02` | Genesis (B-193 DESIGN-SPEC section 8.3) |

**D-501 (2026-12-19):** `TimeframeProfile.historyWindow.memory` and its four fields are required. A missing block or field
is `DRAMA-CFG-002` naming `TimeframeProfile`, the entry id and the field; an invalid value (negative, below its minimum,
or `fullRecentBeats` above `historyWindow.steps`) is the usual catalog validation diagnostic (`DRAMA-SEED-001`).

## 13. Debug events [S2]

Written through `IRolePlayDebugEventSink` (`RolePlayDebugEvents`): `EventKind` as named, `CorrelationId` = `StepId`,
`MetadataJson` as below.

| EventKind | MetadataJson |
|---|---|
| `DramaStepStarted` | `{stepIndex, input}` |
| `DramaConfigResolved` | `{kind, entryId, version, scope, source}` |
| `DramaWorldAdvanced` | `{clockStart, clockEnd, tempo, draw}` |
| `DramaIntentionsComputed` | `{agents: {agentId: {agendaTag: strength}}}` |
| `DramaStoryletSelected` | `EligibilityReport` |
| `DramaCheckResolved` | `{checkId, subject, propensity, terms, draw, outcome}` |
| `DramaContractIssued` | `{agentId, contract}` |
| `DramaRenderCompleted` | `{agentId, callId, durationMs, channels: {public, covert, private} lengths}` |
| `DramaVerifierResult` | `VerificationRecord` |
| `DramaRepairAttempt` | `{agentId, attempt, violations}` |
| `DramaProseDeviation` | `{class, policy, evidence}` |
| `DramaExtractionResult` | `{facts, reconciliation}` |
| `DramaFactCommitted` | `{factId, factTypeId, args, provenance, channel}` |
| `DramaBeliefChanged` | `{holderId, propositionKey, before, after}` |
| `DramaMilestoneRecorded` | `{recognizerId, milestoneId, factId}` |
| `DramaArcRecognized` | `{instanceId, recognizerId, bindings, basin?}` |
| `DramaSteerApplied` | `{text, target, rationalization?}` |
| `DramaBoundaryBlocked` | `{ruleId, stage, evidence}` |
| `DramaGenesisCompleted` | `{mode, acceptedBy, diagnostics, stateHash}` |
| `DramaProjectionFailed` | `{stepIndex, error}` |
| `DramaStepCommitted` | `{stepIndex, stateHash, durationMs, calls}` |
| `DramaStepFailed` | `{stepIndex, code, message}` |

## 14. Retention

- `DramaLlmCalls.RequestJson` is compacted (set to NULL, `CompactedUtc` set) for steps older than
  `EngineSettings.promptRetentionSteps`; prompts can be rebuilt from the journal and the pinned catalogs.
- `ResponseText`, the journal, and snapshots are kept (replay).
- The snapshot DB refresh includes the Drama tables (`docs/db-snapshot-setup.md`).

## 15. Freeze list for G1

Frozen at G1 (changes after G1 go through ARCHITECTURE-V2 section 25): sections 0, 2, 3.2 (S2 kinds), 4, 5, 6, 7, 8,
9, 10, 11, 12, 13. Entity-level items (section 1 rows for S4+) are detailed by their slices.
