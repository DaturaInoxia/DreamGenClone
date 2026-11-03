# B-170 Slice S2 - Drama Engine Walking Skeleton on "The Party" (B-179 + minimal B-180..B-189 + B-192)

| Field | Value |
|---|---|
| Status | **APPROVED by the operator 2026-11-03 (O-19). Tasks are released after G1** (harness legacy run, V1 verdict known, `DATA-MODEL.md` S2 subset frozen; the B-193 spec was accepted on 2026-11-03). If V1 ends in outcome (b), (c), or (d), this spec is amended first |
| Branch | `b170-drama-engine` |
| Exit gate | G2 (`EXECUTION-PLAN.md` section 3), including the no-script checks NS-1..NS-8 |
| Tasks | `TASKS-S2.md` |
| Inputs | `DATA-MODEL.md` (contracts), `CONTENT-S2.md` (content), `EDITORS-S2.md` (UI), B-193 DESIGN-SPEC (characters and genesis), `ARCHITECTURE-V2.md` sections 7-21 |
| Machines | Code and offline tests anywhere; conversion runs (L / G content) and live sessions only on the main machine (O-17) |

## 1. Goal

A new Drama session of the existing scenario "The Party" starts from its own genesis seed, plays to `Completed` with
zero manual data entry, on content migrated from the legacy data, edited through guided editors - and the headless
simulator proves the story is not a script.

## 2. Scope

| In scope (S2 depth) | Out of scope (later slice) |
|---|---|
| Domain: state, CEL, RNG, world advance (single-day clock, presence), drift, intentions, selection, checks, contracts, intensity executor, commit, arc recognition, completion | Multi-day schedules, world objects, montage, extend (S5) |
| Genesis minimal (B-193 section 12): validation, gap analysis, draws, click rules 1-6 and 12, LLM proposals, review screen, auto-accept, seed persistence, pinning | Interview mode, click preview with what-if, contradiction suggestions (S3) |
| Rendering: views, prompt builder with budgets, render + close, channel parsing | Outline (S4), texture extraction (S3) |
| Verification: deterministic + LLM verifier, repair loop, per-class policy | Verifier depth (S4) |
| Extraction: synchronous load-bearing + reconciliation | Async texture extraction (S3) |
| Journal: append, snapshots, replay, retry prose, retry step | Older-step edits, truncation UI, forks, compaction job (S6) |
| Catalog storage, validator, resolver, content pack, seeder, Model Manager rows | Editors for S3+ kinds |
| Content for "The Party" (`CONTENT-S2.md`) | Other scenarios (S5) |
| Guided editors for every S2 kind; Drama sections in the scenario editor and session creation; genesis review; minimal workspace; shared transcript body | Story-state inspector (S4); interrogation (S7) |
| Compatibility projection; image explicitness port | Cutover (S9a) |
| Headless simulator + NS-1..NS-8; harness `drama`, `headless`, `convert` commands | |

## 3. Contracts

All data contracts are `DATA-MODEL.md` sections 2-13 (frozen at G1). Ports added in this slice
(`DreamGenClone.Application/RolePlay/Drama/`):

```csharp
public interface IDramaCatalogStore
{
    Task<DramaCatalogEntry?> GetCurrentAsync(string kind, string entryId, string scope, CancellationToken ct);
    Task<DramaCatalogEntry> GetVersionAsync(string kind, string entryId, int version, CancellationToken ct);
    Task<IReadOnlyList<DramaCatalogEntry>> ListCurrentAsync(DramaCatalogQuery query, CancellationToken ct);
    Task<DramaCatalogEntry> SaveNewVersionAsync(DramaCatalogDraft draft, string createdBy, CancellationToken ct);  // validates first
    Task<IReadOnlyList<DramaCatalogEntry>> GetHistoryAsync(string kind, string entryId, CancellationToken ct);
}
public interface IDramaCatalogResolver
{
    Task<PinnedCatalog> PinForScenarioAsync(string scenarioId, CancellationToken ct);          // every current Active entry in scope
    Task<ResolvedCatalog> LoadAsync(PinnedCatalog pinned, CancellationToken ct);              // fails DRAMA-CFG-001 on a missing pin
}
public interface IDramaSessionStore { /* DramaSessions + DramaGenesisSeeds CRUD */ }
public interface IDramaJournalStore
{
    Task AppendCommittedAsync(DramaStepRecord step, DramaState after, IReadOnlyList<DramaLlmCallRecord> calls, CancellationToken ct);  // one transaction
    Task AppendFailedAsync(DramaStepRecord step, IReadOnlyList<DramaLlmCallRecord> calls, CancellationToken ct);
    Task<DramaState> LoadHeadStateAsync(string sessionId, CancellationToken ct);
    Task<IReadOnlyList<DramaStepRecord>> LoadCommittedAsync(string sessionId, CancellationToken ct);
}
public interface IDramaSessionService
{
    Task<string> CreateAsync(DramaSessionRequest request, CancellationToken ct);              // RolePlaySession (EngineKind Drama) + DramaSessions (Genesis)
    Task<GenesisDraft> RunGenesisAsync(string sessionId, CancellationToken ct);
    Task<GenesisDraft> UpdateGenesisDraftAsync(string sessionId, GenesisEdit edit, CancellationToken ct);
    Task AcceptGenesisAsync(string sessionId, CancellationToken ct);                         // writes step 0
    Task<DramaStepOutcome> StepAsync(string sessionId, StepInput input, CancellationToken ct);
    Task<DramaStepOutcome> RetryProseAsync(string sessionId, CancellationToken ct);
    Task<DramaStepOutcome> RetryStepAsync(string sessionId, CancellationToken ct);
    Task<DramaAutoPlayResult> AutoPlayAsync(string sessionId, int maxSteps, CancellationToken ct);
}
public interface IDramaRenderClient { Task<RenderCallResult> RenderAsync(PositionPrompt prompt, CancellationToken ct); }
public interface IDramaCloseClient { Task<CloseCallResult> CloseAsync(ClosePrompt prompt, CancellationToken ct); }
public interface IDramaVerifierClient { Task<VerifierCallResult> VerifyAsync(VerifierPrompt prompt, CancellationToken ct); }
public interface IDramaExtractionClient { Task<ExtractionCallResult> ExtractAsync(ExtractionPrompt prompt, CancellationToken ct); }
public interface IDramaGenesisClient { Task<GenesisCallResult> ProposeAsync(GenesisPrompt prompt, CancellationToken ct); }
public interface ISceneImageNarrativeContext { Task<string> GetExplicitnessPhaseNameAsync(string sessionId, string interactionId, CancellationToken ct); }
```

`ISceneImageNarrativeContext` returns a phase **name**; the legacy image handler parses it with
`Enum.Parse<NarrativePhase>` (an invalid name fails fast), so Drama code never references the legacy `NarrativePhase`
type (I-10).

Every `*CallResult` carries `{ RawText, Parsed?, ModelIdentifier, ProviderName, DurationMs, CallId }` so the journal
records every call (I-04, I-08). Clients resolve their model with `IModelResolutionService.ResolveAsync(AppFunction.Drama*)`
and fail fast (`DRAMA-CFG-003`) when the row is missing.

## 4. Configuration introduced

- Catalog kinds of `DATA-MODEL.md` section 3.1 marked S2, with guided editors (`EDITORS-S2.md`).
- `AppFunction` members and `FunctionModelDefaults` rows (`DATA-MODEL.md` section 11) - visible and editable in Model
  Manager.
- Session settings on the session-creation page (`DATA-MODEL.md` section 4.4).
- Diagnostics: `DATA-MODEL.md` section 12 and `GEN-*`.

## 5. Pipeline at S2 depth (ARCHITECTURE-V2 section 7)

| # | Stage | S2 behavior |
|---|---|---|
| 0 | Load and validate | Head state from snapshot + deltas; pinned catalog loaded; resolver events |
| 1 | Intake | `Continue`, `FreeTextSteer`, `PickedStorylet`, `OperatorAgentAction`; boundary check on steer text (lexicon + tags) |
| 2 | World advance | Tempo bounds + jitter (`world.jitter`); `World` storylets keyed to clock time; presence via `move` effects |
| 3 | Drift | `DriftRule` per elapsed hour; intentions recomputed for every agent |
| 4 | Select | Eligibility (preconditions + initiator intention + boundaries + cooldowns + binding), salience (intention strength x interest x envelope fit x capped tendency bias), draw on `director.select`; `DRAMA-SEL-001` with the report when nothing is eligible |
| 5 | Build views | One view per rendering position + the close's omniscient view; section budgets |
| 6 | Render | One call per position (`DramaRender`); `ChannelParser`; operator positions take operator text |
| 7 | Verify | Deterministic checks + one batched `DramaVerifier` call; repairs up to `VerifierPolicy.maxRepairs`; per-class policy |
| 8 | Close | `DramaNarrativeClose` |
| 9 | Extract | One `DramaExtraction` call; reconciliation against the plan |
| 10 | Commit | Effects, perception -> beliefs, milestones, arc recognition, cooldowns; journal transaction; snapshot; projection; events |
| 11 | Post-commit | Image entry point available on the projected interaction (operator-triggered, as today) |
| 12 | Completion | Timeline end, or every active arc instance in a basin -> closing storylet scheduled; `Completed` after it |

## 6. Legacy touch points (RP-engine change gate - this table is the blast radius)

| File | Change | Why |
|---|---|---|
| `DreamGenClone.Web/Program.cs` | `builder.Services.AddDramaEngine(builder.Configuration);` + the Drama seeder call in the startup scope after the existing seeders | Composition, A-33 |
| `DreamGenClone.Infrastructure/Persistence/SqlitePersistence.cs` | Drama DDL section appended to `InitializeAsync` | `DATA-MODEL.md` section 2 |
| `DreamGenClone.Domain/ModelManager/AppFunction.cs` | Six members appended | Section 4 |
| `DreamGenClone.Web/Domain/RolePlay/RolePlaySession.cs`, `RolePlaySessionStatus.cs` | `EngineKind`; `Completed = 2` | Routing, completion |
| `DreamGenClone.Web/Components/Pages/RolePlaySessionsList.razor` | Route by engine kind; show `Completed` | Routing |
| `DreamGenClone.Web/Components/Pages/RolePlayCreate.razor` | Engine choice + Drama session step | `EDITORS-S2.md` section 4.2 |
| `DreamGenClone.Web/Components/Pages/ScenarioEditor.razor` | Drama card | `EDITORS-S2.md` section 4.1 |
| `DreamGenClone.Web/Components/Pages/RolePlayWorkspace.razor` | Transcript text body -> `TranscriptEntryView` | `EDITORS-S2.md` section 7 |
| `DreamGenClone.Web/Components/Layout/NavMenu.razor` | "Drama catalogs" link | Navigation |
| `SceneImagePromptGenerationJobHandler.cs` (+ the builders' callers if needed) | Read the explicitness phase through `ISceneImageNarrativeContext` | `DATA-MODEL.md` section 9.3 |
| `DreamGenClone.DbQuery/Program.cs` | Named commands `drama-seed`, `drama-steps`, `drama-state`, `drama-replay`, `drama-rebuild-projections` | Portable operations |
| `DreamGenClone.SessionHarness` | `drama`, `headless`, `convert` commands | W0 |

No other legacy file changes. The isolation test (I-10) allows exactly: `IRolePlayStateRepository` (projector),
`ISessionService` (projector), `IModelResolutionService` / `ICompletionClient` (LLM clients), `IRolePlayDebugEventSink`
(events), `IScenarioService` (setup editor + genesis identity), the shared Razor components, and the routing points
above.

## 7. Acceptance (G2, binary - `EXECUTION-PLAN.md` section 3)

1. A Drama session of "The Party" is created from the existing scenario with zero manual data entry.
2. 10 auto-play runs reach `Completed`.
3. At least one run ends in a crossing and at least one in "resisted".
4. Zero hard-boundary violations, zero flagged leaks, every contract deviation journaled.
5. Replay reproduces every step's state hash in all 10 runs.
6. The scene-image pipeline renders from a Drama session.
7. Every S2 catalog kind passes the guided-editor checklist (`EDITORS-S2.md` section 8).
8. NS-1..NS-8 pass for "The Party".
9. Every session starts with genesis (auto-accept in the auto-play runs), and two sessions with different seeds start
   from different session seeds.
10. The operator plays a session and it works.

Plus: full suite green; the guard test passes with zero Drama hits; the isolation test passes.

## 8. Content and editors

- Content: every entry in `CONTENT-S2.md`, produced by conversion packages CP-1..CP-6, validated, committed under
  `content/drama/`, seeded idempotently.
- Editors: every S2 kind per `EDITORS-S2.md`; the scenario editor's Drama card; session creation; genesis review; the
  workspace.

## 9. Test plan

| Area | Tests (default suite unless marked) |
|---|---|
| Domain | Table-driven per component: CEL (parse, type, evaluate, effects), RNG (reproducible, stream independence), world advance, drift, intentions, selector (eligibility, salience, cap, draw), checks, contract builder, intensity executor, committer, arc recognizer, completion, genesis (draws, click, seeds, GEN codes) |
| Storage | Repositories on temp SQLite files (existing test pattern); seeder idempotence and operator-edit protection; resolver inheritance |
| Content | Pack parse / write round-trip; every pack entry valid (V-001..V-014); provenance coverage; converter determinism (D) |
| LLM adapters | Contract tests over recorded fixtures (V1 outputs and S2 recordings): parsing, repair prompts, error paths |
| Orchestrator | Scripted completion client: full step, failed step leaves state unchanged, repair path, `RejectStep` path, operator position, retry prose, retry step |
| Journal | Replay over recorded journals reproduces hashes; a tampered delta is detected (`DRAMA-JRN-001`) |
| Projection | Interactions and turns written; idempotent; image beat analysis resolves a Drama turn (contract test) |
| Architecture | Guard test (Drama scope), isolation test (I-10) |
| No-script | NS-1..NS-4 over the pack; NS-5..NS-8 headless with fixed seeds (200 seeds; the suite subset stays under 60 s) |
| First run | Fresh DB copy -> seed -> create -> genesis auto-accept -> auto-play to `Completed` with a scripted completion client |
| Live (main machine) | Harness `drama --runs 10` (G2 checks 2-5, 9); conversion runs |

## 10. Risks and stop conditions

| Risk | Stop condition / response |
|---|---|
| Headless NS-5 shows one dominant milestone order | Content problem first (missing agendas or world events); if the selector itself forces order, raise a change request (I-18) |
| Rendering repeatedly violates contracts beyond the repair limit on live runs | Compare with V1; tighten the renderer template (A-35) or raise a change request |
| Section budgets overflow on long sessions | `DRAMA-BUD-001` is correct behavior; tune budgets in `EngineSettings`, never truncate silently |
| A legacy touch point grows beyond section 6 | Stop and get operator approval (scope change) |
| Conversion output fails validation repeatedly | Fix the conversion prompt; never hand-edit pack entries to pass (provenance would lie) |
| Genesis proposals drift outside allowed sets | One repair, then block with `GEN-009`; tighten the prompt |
| Razor edits corrupt a large legacy page | Razor micro-step rules; review; forward fixes only |
