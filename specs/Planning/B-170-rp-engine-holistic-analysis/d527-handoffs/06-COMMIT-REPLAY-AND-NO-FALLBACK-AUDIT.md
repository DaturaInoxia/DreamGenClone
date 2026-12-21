# D-527 Specialist Handoff 06 — `StateCommitter` Decomposition, Replay Integrity, Extraction Identity & Full No-Fallback Audit

**Status:** PROPOSED (second-pass red-team handoff; no implementation authorised).
**Addresses:** Finding D (`I-527-D` — live `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` 190-hit audit!),
`I-527-F` (extraction participant-identity corruption proved in `evidence-d527/group-facts.json`!), Challenges #7 & #9,
`I-41` (`RetryStepAsync` deadlock), `I-50`, `I-53`, and D-514 `Belief.Evidence`.

---

## 1. Live `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` Audit (`I-527-D`, `[code]`)

Executed read-only on `development` (`2026-12-21`):
```powershell
dotnet test DreamGenClone.Tests --nologo --filter "FullyQualifiedName~RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks"
```
**Result: FAIL — `190` offenders across `52` Drama files** (`106 F1`, `6 F2`, `14 F4`, `32 F5`, `32 F6`).
**Guard discipline (`00-IMPLEMENTATION-ENTRY-GATE.md` C6):**
- NEVER move any Drama hit into legacy `rp-fallback-debt.json`.
- Treat the 190-hit scan as an **engineering signal**, NOT a design-scoring rubric: fix genuine Bucket 1/2 behavior defaults in **Phase 0C** (separate from the encounter architecture rewrite), refine `FallbackScanner` ONLY where a syntactic rule is demonstrably wrong (Bucket 5: bool→decimal `FactArgs`, sort keys, frequency counters), and route `DirectorPanelView`/`DramaNightView` historical-row reads through an **explicit documented v1-compatibility reader** rather than a blanket "UI is exempt" rule! Every hit classifies into one of five explicit buckets:

### Bucket 1 — Genuine Runtime Behavior Fallbacks & Silent Defaults (~42 hits — MUST FIX in Phases 0–5!)
| File & Line(s) `[code]` | Hit | Why It Violates No-Fallback & Exact Fix |
|---|---|---|
| `AffairPlacement.cs:172` | `place.EncounterRisk ?? 0m` | Silently treats missing room risk as 0! Require authored `EncounterRisk` on private places (`DRAMA-CFG-002`). |
| `ContractBuilder.cs:366, 937, 2487, 2888` | `ActFrames.ById("conceal") ?? frame`; **`WardrobeOf(Other) ?? WardrobeOf(Husband)`**; `WatcherControl ?? AgentControl.Engine` | Line 937 silently substitutes the **husband's wardrobe** when the other man's wardrobe is missing! Remove all four fallbacks; read explicit bound participant wardrobe & required control. |
| `DriftApplier.cs:168` | `["other"] = otherMan ?? agent.AgentId` | Silently binds `other` to self! Skip `other`-referencing drift only when no other man exists (explicit predicate), never bind self. |
| `AgentPolicy.cs:275, 289, 296, 315` | Missing `exhibitionism -> 0m`, `Urgency` dims `-> 0m`, **`riskTolerance -> 50m`**, hardcoded `0.80m : 0.20m` | Require dimensions via explicit config (`EngineSettings.director`), fail `DRAMA-CFG-002` when required dim is missing. |
| `AdvanceResponse.cs:93, 337, 346` | `BandOf(code) ?? 1`; `catch(DRAMA-CEL-003)` couple fallback; `TryDyad -> 0m` | Require valid band on acts, check `HasCouple` explicitly without `catch`, require seeded dyads (`DRAMA-CFG-002`). |
| `OpeningSituation.cs:88, 93`, `AffectMood.cs:148`, `PostEncounterState.cs:324`, `RegisterClause.cs:73`, `PostCrossing.cs:676`, `DramaStepOrchestrator.cs:6259, 9042` | 8 silent `Dims.TryGetValue(...) ? value : 0m` readers | Replace with required `RequireDim` (or explicit documented-absence nullable return like `DialoguePlanner.Beat`, never silent `0m`!). |
| `ClaimModes.cs:97, 103, 104, 115`, `DisplayRisk.cs:84, 94`, `FinishRefractory.cs:14`, `AffairPlacement.cs:253` | Hardcoded behavioral scoring weights & refractory formula in C# | Move into UI-backed `EngineSettings` subsections (or authored CEL). |
| `SceneBriefBuilder.cs:112, 116, 157`, `SceneBrief.cs:267-284` | `EncounterActBudget ?? budgetMax`, `EncounterSituation ?? Situation` | Retire legacy `Situation` fallback once `EncounterFrame` v2 is the single source (Phase 2). |
| `DramaStepOrchestrator.cs:4279, 4801, 6679, 7907` | `OpenSceneLocation ?? wifeRuntime.LocationId`; `[wife, chosen ?? coLocated ?? others[0]]`; `LandedSubject ?? Positions[0]`; `place?.UndressLimit ?? "full"` | Retire with `ActiveEncounterRegistry`, `EncounterBinder`, and deletion of dead `EncounterManager` param! |
| `PostEncounterState.cs:100`, `WifeCharacterKnowledge.cs:41`, `PostCrossing.cs:292, 297` | `other ??= agent` / `other ??= b/a` | Replace with explicit `EncounterParticipantSet` / bound finishing man IDs! |
| `FinishMoveSelector.cs:222, 304, 307, 312` | Legacy `TrySelect` `catch(DRAMA-CFG-004)` + legacy tier-weighted `Select` | Retire legacy `Select`/`TrySelect` once historic tests are migrated with approval. |
| `DramaPromptBuilder.cs:718, 719, 1562, 1563, 1676` & `DeterministicVerifier.cs:701, 707` | `PrivateWordTarget ?? ContractBuilder.PrivateWordTarget`, `PrivateSentenceTarget ?? DefaultPrivateSentenceTarget` | Require explicit private word/sentence targets from authored `TempoBounds`/`EngineSettings` on every position contract. |

### Bucket 2 — Silent Journal Corruption Catches (6 hits — MUST FIX in Phase 0!)
- `DramaStepOrchestrator.cs:3704, 3940, 4173, 4211, 4243, 4466` (`F4`, `catch (JsonException)` returning `null`/`false`) → replace with strict parse throwing `DRAMA-JRN-001` naming step index & column!

### Bucket 3 — Offline Legacy Migration Converters (9 hits — NOT runtime, D-002!)
- `ConcealmentStoryletConverter.cs:321, 425`, `DisplayStoryletConverter.cs:555`, `FrameStoryletConverter.cs:204, 208, 388`, `S4StoryletConverter.cs:279, 454, 519`. Per D-002, migration converters are offline generation tools, not runtime RP paths; exclude `Infrastructure/RolePlay/Drama/Migration/` from runtime fallback scanning (with explicit reason in `FallbackScope` — NOT in `rp-fallback-debt.json`!) or remove `??` literals if converters are ever reopened.

### Bucket 4 — Legitimate Infrastructure / Diagnostic / Replay-Compatibility Boundaries (~18 hits)
- `DramaStepOrchestrator.cs:2989, 3000, 3011` (D-192 operator-ruled optional non-blocking summary LLM timeout).
- `DramaContentSeeder.cs:260, 359` (batch validation collector throwing `DRAMA-SEED-004`, and D-077 active-row invalid-payload pruner).
- `DramaFinishMoveChooser.cs:179` (`catch (JsonException)` converting malformed LLM JSON into named `DRAMA-FINISH-001`).
- `StepProse.cs:221, 286` (explicit v1 `renders[]` → v2 `scene` read-only journal compatibility per `DATA-MODEL §8`).
- `DirectorPanelView.cs:562`, `DramaNightView.cs:343` (read-only UI inspector projection over pre-D-178 / pre-D-006 historical journal rows).

### Bucket 5 — Syntactic Scanner False Positives (~115 hits — NOT fallbacks!)
The regex/AST scanner (`FallbackScanner`) currently flags non-fallback C# idioms:
- `EncounterFrame.cs:92, 96, 97` (`frame.FinishAllowed ? 1m : 0m` — mandatory `FactArgs` bool→decimal encoding!).
- `DirectorPanelView.cs:506` (`.OrderBy(c => c.EligibleAfter ? 1 : 0)` — boolean sort key!).
- `RoomGraph.cs:314`, `DramaStepOrchestrator.cs:5433` (`counts.TryGetValue(...) ? count + 1 : 1` — frequency counter!).
- `Math.Max(0, ...)`, `Math.Clamp(index, 0, count - 1)`, `Math.Max(salience, 1m)` reservation floor (`StoryletSelector.cs:326, 2175, 4312, 4583, 4858, 4912, 4981`, `AgentPolicy.cs:233`, `PostEncounterState.cs:223`, `GarmentClaimGrounding.cs:77`, `DramaPromptBuilder.cs:1187, 1206, 1360`, `ExposureRisk.cs:60, 65, 67`).
- Optional override application (`pin?.Vocal ?? mode.VocalBaseline`, `DramaStepOrchestrator.cs:3204-3207`), log string formatting (`:7987-7990`), and diagnostic label helpers (`PayloadSchemaValidator.cs:179`, `ActStaging.cs:92`).
- **Required fix (Phase 0 / DQ-13):** fix ALL Bucket 1 & Bucket 2 hits in code, AND refine `FallbackScanner` rules so `DramaFolders_HaveNoFallbacks` becomes a **genuinely green, high-signal CI guard** (zero false positives, zero hidden Bucket 1/2 leaks!).

### C# Behavioral Constants Inventory (123 `public const` across `Director/` & `Journal/`, Challenge #7)
Every constant is classified into exactly one of three tiers:
1. **Structural Invariants (KEEP in C#):** `DayCycle.MinutesPerDay = 1440`, `SceneBoundary.NoScene = 0m`, `SceneThread.NoScene = 0`, `DimensionBandLexicon.MidFloor = 34m / HighFloor = 67m`, `StoryletSelector.WorldIntentionStrength = 1m`.
2. **Authored Content (MOVE to `Storylet` / `EncounterPolicy` / CEL):** per-storylet `budgetCost`, `EncounterPolicy` budgets/floors/finish policies, `DisplayWitness` thresholds if authored per rule.
3. **UI-Backed Persisted Behavior Controls (MOVE to `EngineSettings` subsections with validator + guided editor + seed):** all remaining ~117 numeric tuning parameters across `AgentPolicy`, `AdvanceResponse`, `FinishMoveSelector`, `FinishSelectionPolicy`, `PostEncounterState`, `CompletionCheck`, `StoryletSelector`, `SceneThread`, `ThemeArc`, `ThemeIgnition`, `DisplayRisk`, `DisplayWitness`, `FacadeCover`, `CrossingUtility`, `StopPointPolicy`, `SituationModifiers`, `WatcherPass`, `HusbandAcceptance`, `PostCrossing`, `BeatBookkeeping`, `AwakeningDrift`, `Anticipation`, `AffairSuspicion`, `Rebuff`, `SecretMeeting`, `DyadHistory`.

---

## 2. Extraction Participant-Identity Integrity (`I-527-F`, Challenge #9)

**Verified live journal proof (`[journal: evidence-d527/group-facts.json & cast-*.json]`):**
- Session `020dc906` step 19 committed `Prose`/`Public` `group-act {a: "4a3e..." (Becky), b: "a9e0..." (Dean), c: "4a3e..." (Becky!)}` — **self-duplicated Becky as both `a` and `c`** while the prose described Ken!
- Session `4f1b1890` step 17 committed `Prose`/`Public` `group-act {a: "4a3e..." (Becky), b: "e504..." (Ken), c: "other2"}` — a legacy pre-E1 role-named id (`cast-4f1b1890.json` had `AgentId: "other2"`), showing how easily prose extraction can emit role names as agent IDs!

**Hard binding rules (implemented in `ExtractionClaimGate`, Pass 1 of `StateCommitter`):**
1. **Load-bearing encounter/participant identity facts** (`scene-open`, `scene-close`, `encounter-frame`, `encounter-joined`, `encounter-left`, `group-scene`, `intimacy-step`, `finish`) are **100% engine-authored from `StepPlan.RoleBindings`** — prose extraction can NEVER mint or alter participant membership!
2. **Role-placeholder rejection (`DRAMA-EXT-002`):** any prose-extracted `Agent`-typed argument equal to a role keyword (`wife`, `husband`, `other`, `other2`, `other3`, `background`, `guest`) when not an explicit session cast ID is rejected by name in `FactRejections`!
3. **Distinct-participant rejection (`DRAMA-EXT-003`):** any prose-extracted multi-agent fact type marked `distinctAgents: true` (`group-act`, `intimacy-step`, `finish`, `crossed`, `kissed`, `desire-spoken`, `asked`) whose resolved `Agent`-typed args repeat the same `AgentId` (`a == b`, `a == c`, or `b == c`) is rejected by name in `FactRejections` (never committed, step survives)!

---

## 3. 9-Pass `StateCommitter` Decomposition & Replay Guarantee

Decompose `StateCommitter.cs` (2,003 lines) into **9 pure passes** behind versioned `CommitContext` +
`PlanCommitDirective` (eliminating 19-arg positional `CommitInput`, raw CEL substring outcome inference, 4 silent
extraction filters, and 4 redundant `BuildState` rebuilds):

1. `ExtractionClaimGate` (withheld interpretive keys, unknown agents, role placeholders, distinct-agent check `DRAMA-EXT-003`, stance regression, `PlanCommitDirective.IsAuthoritativeAct` guard — **all drops logged in `FactRejections` + `CommitStep`**)
2. `EffectComposer` (Stage 0 relocation/arena moves, Stage 1 storylet/outcome/extra effects honoring `VerifiedRungEarned`, Stage 2a `FactType.Effects`, `FactArgs` normalization)
3. `PresenceIntegrityPass` (`PresenceResolver`, `GatheredIntegrity`, `ParticipantPlacementIntegrity`)
4. `PerceptionAndBeliefPass` (Stage 2b fact influence + **D-514 `BeliefEvidence.Extract` from actor-perceived facts ONLY** + Stage 2c `SightingWriter` using participant-set `ConcealmentState`)
5. `WatcherAndKnowledgePass` (`WatcherPass` + D-514 watched-act evidence for watcher pretence belief, `AffairSuspicion`, `HusbandAcceptancePass`, `PostCrossing.Apply`, `BetrayalPass`)
6. `WorldProjectionPass` (`ArenaPass`, `GroupPass`, `Milestones`, `Cooldowns`, and **operator-ruled restored `ArcRecognizer`**: feed prior `state.Arcs` into `Recognize`, persist `recognition.Arcs`, emit recognition changes; never selection)
7. `SceneLifecyclePass` (`SceneBoundary.Apply` participant-set open/join/leave/`FinishPolicy` close + `EncounterFrame` v2 + joiner `speech-mode` + Stage 6a-prelude `WatcherReturn.Decide`)
8. `PostEncounterAndBookkeepingPass` (split `PostCrossing.ReleaseFinisher` vs `ReleaseEncounterEnd`, `MarkUnfinished`, `AwakeningDrift`, `BeatBookkeeping`, `Anticipation`, `DyadHistory`, `DayCycle` reading `EngineSettings.commit`)
9. `StateComposer` (single final `Compose` + **unchanged `StateCommitter.ApplyDelta`**!)

### Byte-identical replay & old-session policy
- `Belief` & `BeliefUpdate` add `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Evidence = null` as trailing optional parameter → **existing snapshots/deltas serialize byte-identically (SHA-256 `StateHash` unchanged!)**.
- `DramaSessions.EngineSchemaVersion` (`DEFAULT 1` for existing sessions, `2` for new sessions after Phase 7 cutover): v1 sessions replay and inspect byte-identically via `DramaReplayer`/`JournalReplay`; `PlayStepAsync`/`RetryStepAsync`/`RetryProseAsync` on a v1 session fail fast with **`DRAMA-MIG-001`** (no silent rebinding!).
- **Restored ArcRecognizer replay contract (DQ-11 RULED):** `DramaState.Arcs` is part of the canonical state and is populated at commit with `state.Arcs` as the prior input to `Recognize`; `StateCommitter` persists `recognition.Arcs` in the result/state. Old v1 snapshots have no `arcs` member: replay/inspection preserves their bytes (they must not be "upgraded" by inventing histories), and v1 live continuation is blocked by `DRAMA-MIG-001` pending the explicit v1 policy. A v2 commit must fail fast if required recognition config is missing; it must never use an empty-list fallback. `CastPresence.PrincipalsOffStage` at the live call site passes the real post-step arcs; `CompletionCheck` receives real `state.Arcs` and the pinned recognizers.
- Phase 0 also fixes the live `RetryStepCoreAsync:746` semaphore deadlock (`I-41`) by calling internal `PlayStepCoreAsync`.
