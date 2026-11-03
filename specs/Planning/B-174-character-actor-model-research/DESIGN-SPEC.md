# B-174 — Character Actor Model: Decision + Design Spec

| Field | Value |
|---|---|
| Backlog | B-174 |
| State | `designed`; AMENDED in round 4 (2026-11-03) |
| Parent epic | B-170 (`specs/Planning/B-170-rp-engine-holistic-analysis/README.md`) |
| Gate | RP-engine change gate — no code until plan + operator confirmation |
| Decision | **Option B (hybrid: actor-as-data + RAG + chat) — ADOPTED** |
| Inputs consumed | B-170 README (component map, 22-slot inventory, Part 6 A1, Part 7, Part 9b B2/A1/A4/A9/B6); `DESIGN-QUESTIONS-2026-11-02.md` §C + §F.7; `REVIEW-cross-model-2026-11-03-r3.md` (A1, B6); backlog B-174; B-058, B-034, identity docs (precedent only); live tree verification of every cited file |
| Outputs produced | This `DESIGN-SPEC.md` (event + perception-row semantics, actor-memory design, 3-mode interrogation surface, budgets, decision record, cross-gate contracts, config inventory + acceptance criteria) |
| Dated | 2026-11-03 |

---

## Round-4 amendments (ACCEPTED 2026-11-03 - binding where they conflict with the body)

Source: `specs/Planning/B-170-rp-engine-holistic-analysis/REVIEW-architecture-2026-11-03-r4.md`; binding
architecture: `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` (the Drama Engine).

Option B stands. These changes apply:

1. **Knowledge-scoped rendering (H3).** Section 2.4's "narrative close renders common knowledge only" is replaced
   by render channels (public / covert / private) and per-actor views. The close is reader-only and omniscient;
   character prompts never include the reader transcript or the close. Per-actor history comes from the Drama prompt
   builder's perceived-history section, not from the legacy slot 9.
2. **Perception rows become truth-valued beliefs (H8).** `PerceptionRow` evolves into `Fact` + `Belief`
   (ARCHITECTURE-V2 section 9): the believed value may be false (lies, alibis), confidence, level 0..2, pretence, and
   a source fact. Perception comes from channels + presence/line-of-sight + seeded noticing checks + told/lied facts;
   evidence objects arrive in S5.
3. **Turn-path cost (H4).** "+0 LLM calls on the turn path" is corrected: load-bearing extraction runs synchronously
   inside the step as one batched call; perception updates from channels and presence are deterministic at commit.
4. **Retrieval (M9).** Interrogation retrieval uses SQLite FTS5 over actor views + summaries first. The embedding
   provider, vector store, and indexing jobs in section 9 are deferred until a measured recall gap; the embedding
   controls in section 12.1 leave the S7 scope.
5. **Ceilings are configuration.** "<= 500 output tokens", top-k, and chunk budgets are configuration values, never
   literals.
6. **Failure modes (L2).** Section 13 row 1 is reclassified: a dropped load-bearing extraction is a reconciliation
   failure (a planned outcome without confirmation is flagged; a prose-originated fact follows the deviation
   policy), not "correct denial".
7. **Provenance.** `CharacterEvent` becomes `ExtractedFact` / `Fact` with provenance `Engine`, `Prose`, `Steer`,
   `Operator`, `Genesis`, or `Rationalization`; `DirectorScheduled` maps to `Engine`.
8. **Snapshot isolation.** Interrogation reads the last committed journal step.
9. **Facade mode** uses beliefs + pretence from the unified social-state model (W3).
10. **Emotion continuity** lives in the unified social state, not in "stats + a relationship model".

---

## 0. Evidence base (every claim verified against the current tree)

This section is the self-contained verification record so the decision can be reviewed without
re-reading the epic.

| # | Claim | Verified at |
|---|---|---|
| E1 | Per-actor prompt identity exists: `ActorProfile` record (Kind/ActorName/ActorRole/PresentCharacterIds/AllCharacterIds/**PerspectiveMode**/IsVoyeurPath); `ActorProfileResolver` maps `ContinueAsActor`→5 kinds (Player, NpcPresent, NpcNonPresent, Narrative, Custom), fail-fast on unknown actor | `DreamGenClone.Web/Application/RolePlay/Prompts/ActorProfile.cs:10-26`; `.../ActorProfileResolver.cs:12-195` |
| E2 | `PerspectiveMode` defaults to `FirstPersonInternalMonologue` and is resolved from the scenario roster post-construction | `ActorProfile.cs:19`; `RolePlayContinuationService.cs:617-627` |
| E3 | Actor-scoped memory exists: `SessionMemorySlot` filters encounter summaries to `s.CharacterId == actorName` (OrdinalIgnoreCase); the Narrative variant synthesises all perspectives | `.../Prompts/Slots/SessionMemorySlot.cs:55-61` |
| E4 | Behavioral frames + stat-state texts are per-character ("who you are" / "current state"), Slot 13, filtered by actor presence | `.../Prompts/Slots/BehavioralFramesSlot.cs:43-85, 167-253`; context keys `CharacterBehavioralFrames`/`CharacterStatStateTexts` at `PromptBuildContext.cs:102-113` |
| E5 | Character-level decision points exist, with a **5-minute context cooldown** and pending/applied/deferred state | `RolePlayEngineService.cs:31` (`DecisionPointContextCooldown = 5 min`); decision logic `:2099-2388`, trigger `:4917-5020` |
| E6 | The existing chat is a **system-help assistant**, not character chat: `RolePlayAssistantChatThread` (Id/Title/Messages) on the session | `DreamGenClone.Web/Domain/RolePlay/RolePlaySession.cs:284-291`; `AssistantChats` list `:197` |
| E7 | Semantic inference extracts canonical events via LLM with schema `{eventId, confidence, actorName, targetCharacterName, evidenceSpan}` | `.../SemanticEventInferenceService.cs:61-72` |
| E8 | Actor selection is an LLM "narrative director" + scoring fallback; its prompt already references line-of-sight ("out-of-scene characters observing the scene (line-of-sight or proximity) remain eligible") | `.../ActorSelectionService.cs:54-68, 158-193` |
| E9 | B-169 line-of-sight is a deterministic, pure, no-LLM 2D aperture resolver (`SpatialViewResolver`, max propagation depth 2, in-frame/behind/off-frame/impossible) | `DreamGenClone.Domain/RolePlay/Spatial/SpatialViewResolver.cs:22-25`; per-actor `ActorViewTexts(ViewContext, VantageName)` at `.../Application/RolePlay/Spatial/ActorViewTextResolver.cs:10`; rendered as `View:` in `CurrentLocationSlot.cs:57-59` |
| E10 | **RAG is greenfield.** Grep for `Embedding`/`Vector`/`RAG`/`SemanticSearch`/`Pinecone`/`Qdrant`/`pgvector` returns only incidental matches (`PRAGMA`, `System.Numerics.Vector3`, `WanCameraEmbedding`, unrelated docs). No embedding/vector/search infra exists. | grep across repo (this session) + round-2 review B2 |
| E11 | Prompt budget machinery: `PromptBudgetEnforcer` has a full trim-priority table but its `Enforce` is **currently a passthrough** ("Budget enforcement disabled — full prompt always sent"); fail-fast on `MaxPromptChars <= 0` is in the builder | `.../Prompts/PromptBudgetEnforcer.cs:22-44`; `RolePlayPromptBuilder.cs:67-71` |
| E12 | `MaxPromptChars` default has drifted: code constant is **80000** (`RolePlayPromptOptions.RecommendedInitialMaxPromptChars`), `RecommendedInitialContextWindowTurns = 8`; the epic's "35000" is stale and `appsettings.Development.json` overrides to 40000 | `DreamGenClone.Infrastructure/Configuration/RolePlayPromptOptions.cs:15,18`; `appsettings.Development.json:7` |
| E13 | The semantic/summary **background job-queue pattern** exists: `EncounterSummaryJobHandler : IBackgroundJobHandler` with `BackgroundJobTypes.EncounterSummaryEnhancement`, `IBackgroundJobQueue.TryEnqueueAsync(DurableBackgroundJob)`, dedupe keys, retry-once (2 attempts) | `.../EncounterSummaryJobHandler.cs:15-45, 411-484`; `SceneAssetImageEditCompilationService.cs:82,572` (`DurableJobLane`, `EnqueueAsync<TPayload>` dedupe pattern) |
| E14 | Dedicated model slots exist (`AppFunction` enum): `RolePlaySemanticAnalysis`, `RolePlaySummaryEnhancement`, `RolePlayLocationDetection`, `RolePlayActorSelection`, `RolePlaySteering`, `RolePlayEncounterDetection`, resolved via `IModelResolutionService.ResolveAsync`, fail-fast on `ModelResolutionException` | `DreamGenClone.Domain/ModelManager/AppFunction.cs:16-27` |
| E15 | Interactions are stored inline in `Sessions.PayloadJson` with per-item `ActorName`/`Content`/`InteractionType`/`IsExcluded`/`OccurredUtc` (no separate id column); summaries are in `RolePlayV2EncounterSummaries` | `ActorProfileResolver.cs:149-157`; `SessionMemorySlot.cs:47-50`; B-058 §Phase 1-2 |

**Drift note to the operator (E12):** the epic/README quote "seeded 35000" for `MaxPromptChars`,
but the code constant is now 80000 with a dev override of 40000. Non-blocking for this spec; the
budget is config-backed either way. **E11 is the more consequential finding:** the enforcer is a
no-op today, so W7/W8 must not assume trimming is active when sizing prompt real estate for
knowledge-scoped rendering (see §7).

---

## 1. Executive decision

**Option B (hybrid: actor-as-data + RAG + chat) is adopted.** The recommendation in design-doc §C
holds against the code and the hard requirements, and Option A fails a *specific, named* criterion
— **bounded per-turn cost under the "unlimited cast" requirement** — not a preference. Option B
makes knowledge asymmetry a *data* property (perception rows) with a structural render path that
already has all its seams in the tree (E1–E4, E9), and it satisfies the interrogation goal with a
bounded **1 retrieval + 1 LLM call** per message (E13's job-queue pattern supplies indexing).
Option A (persistent LLM agents) is rejected because (a) it adds N agent "think/reflect" LLM calls
per turn on top of the ~7 auxiliary calls + N responses + narrative close, and N is **unbounded**
under requirement 6 (unlimited cast), so cost does not merely grow — it has no ceiling; (b) each
agent's private state is a hidden, non-replayable variable, violating E16 (seeded-RNG determinism)
for the very layers that must be deterministic; and (c) memory divergence between independent
agents contradicts the "scenes need cross-character consistency" constraint that the batch-turn
generator exists to enforce (design doc C.4). Option C is rejected on the merits as in the brief
§3 (leaks knowledge across characters). The concrete evidence for B over A is tabulated in §6 and
§11.

---

## 2. Actor Model architecture (three pieces)

The Actor Model is **three pieces**, none of which is a persistent agent:

```
PerceptionModel   (per-character knowledge state, updated from events + line-of-sight + told + evidence)
ActorMemory       (RAG index over perception-filtered interactions, composed with existing summaries)
CharacterChatService (interrogation surface: retrieve actor's evidence -> persona prompt -> 1 completion)
```

The **scene generator stays the WORLD**: one prompt per actor response + one narrative close
(unchanged — the per-actor prompt build in `RolePlayContinuationService` already exists, E1/E2).
Actors are **data**, not processes.

### 2.1 `CharacterEvent` (canonical fact — the shared input)

```
CharacterEvent {
  Id: Guid
  SessionId: string
  TurnIndex: int               // generation turn the fact belongs to
  SimTime: SimClockTime?       // NULL until B-173 lands; then clock-anchored (ASSUMED from B-173, §12)
  EventId: string              // canonical semantic event id (existing config catalog, e.g. "otherman-seduction")
  ActorCharacterId: string     // performer/undergoer  (from SemanticInferredEvent.actorName)
  TargetCharacterId: string?   // affected party       (from SemanticInferredEvent.targetCharacterName)
  Confidence: decimal [0,1]
  EvidenceSpan: string         // source text span
  Source: EventSource          // Inferred | DirectorScheduled | LineOfSight
  InteractionId: string?       // originating RolePlayInteraction when Inferred
  LocationNodeId: string?      // where it happened (line-of-sight anchor)
  CreatedUtc: DateTime
}
```

`EventSource.Inferred` is populated directly from `SemanticEventInferenceService.InferAsync`
(E7 — the schema is a strict superset of the existing `SemanticInferredEvent`, adding provenance,
location, and the turn/clock index). `DirectorScheduled` is the event-generator/director path
(W4/W2 — a "happening" the director scheduled, still a *fact*, still subject to perception).
`LineOfSight` is a synthesized fact for "X was present at/visible during Y" when no semantic event
fired but the resolver proves co-visibility.

### 2.2 `PerceptionRow` (who knows what — the asymmetry)

```
PerceptionRow {
  Id: Guid
  SessionId: string
  CharacterId: string          // the perceiver (canonical Character.Id, NOT display name — B-169 rule)
  EventId: Guid                // FK -> CharacterEvent
  Channel: PerceptionChannel   // Participant | LineOfSight | Told | EvidenceObject
  Known: bool                  // false = a "denial/miss" row (present but did not register) — optional
  Confidence: decimal [0,1]    // degree of certainty (suspicion-vs-certainty is W8's extension)
  AcquiredTurnIndex: int
  AcquiredSimTime: SimClockTime?
  SourceInteractionId: string? // the interaction where knowledge was conveyed (Told / EvidenceObject)
  CreatedUtc: DateTime
}

enum PerceptionChannel { Participant, LineOfSight, Told, EvidenceObject }
```

**W8 extension surface (reserved, NOT implemented by B-174):** `PropositionId` (proposition
keying), `BeliefLevel` (0..3 first/second/third-order), `SuspicionLevel` (replaces the flat
`Confidence` with a 0..1 belief intensity), and `PerformativeStance` (shows-knows / hides-knows /
probes / feigns-innocence) — per design doc F.7. B-174 pins the **first-order** semantics; W8
layers the epistemic recursion on top of the exact rows defined here.

### 2.3 Input channels (how a row is produced)

| Channel | Producer | Rule |
|---|---|---|
| `Participant` | semantic inference | `CharacterEvent.ActorCharacterId` and `TargetCharacterId` always get a row (they were in the event) |
| `LineOfSight` | B-169 `SpatialViewResolver` | for every `CharacterEvent` with a `LocationNodeId`, resolve each co-located actor's view; a `DirectWitness`/in-frame result for the event's anchor → row (`InFrame`/`ViaOpeningId`, never `BehindCamera`/`OffFrame`/`Impossible`) |
| `Told` | semantic inference / new `told` events | dialogue where A conveys a fact to B → B gets a `Told` row for the conveyed `EventId` (authored `reveal`/`confession`/`telling` events; the taxonomy is config-backed per E14/F.6) |
| `EvidenceObject` | event generator (W4) / director | a physical-evidence event (a text, a smell, an object) targeting B → B gets an `EvidenceObject` row for the underlying fact |

**This is what makes ignorance structural.** The husband has no `PerceptionRow` for the affair
until a channel produces one; therefore his POV prompt (next section) and his chat answers
(Section 4) cannot contain it — not because prose asks nicely, but because the data does not exist
for him.

### 2.4 Knowledge-scoped rendering (round-3 A1)

- **POV (position) prompts** render epistemic facts from **that actor's** perception rows only
  (what THEY know/believe). Affected slots: CharacterData (5), StagedDirections/history enrichment
  (9), SessionMemory (10).
- **Narrative close** renders **common knowledge only** — an event is common knowledge iff every
  actor present at its turn/location has a `Participant` or `LineOfSight` row for it (plus
  explicitly public `DirectorScheduled` world facts: weather, mundane schedule, locations).
- `CommonKnowledge` is a **computed flag**, not an authored field: `IsCommonKnowledge(e) = every
  present actor ∈ perceptionRows[e.Id]`.

This is a pure extension of the existing renderer (E1–E4): the slots already filter by
`ActorProfile` and actor identity; they gain a *perception* predicate in addition to the identity
predicate. The close already renders as a `Narrative` variant (`ActorProfileResolver` returns
`Kind = Narrative`, E1); it switches from "synthesise all perspectives" to "intersection only".

---

## 3. Actor memory design (RAG index + existing summaries)

### 3.1 Composition with `SessionMemorySlot`

Two tiers coexist, with a hard ownership split:

- **Summaries (existing, unchanged):** `RolePlayV2EncounterSummaries` → `LlmSummary` prose,
  already per-actor (E3). This is the *high-level, time-compressed* memory (encounter/arc/milestone
  meaning and emotional texture).
- **Index (new):** fine-grained `RolePlayInteraction.Content` chunks, embedded and **filtered by
  perception** so each actor's index holds only the interactions they could know.

The retrieval for a chat answer combines **both**: the actor's own summary tier is always attached
(cheap, high-signal), and the top-k embedded chunks supply the specific evidence for the question.
No redundancy: summaries answer "what did this stretch mean to you", chunks answer "what exactly
happened / what did you see".

### 3.2 What gets indexed vs summarized

| Material | Path | Why |
|---|---|---|
| Encounter/arc/milestone meaning | **Summarized** (`SessionMemorySlot` tiers) | compressed emotional/durable memory |
| Raw interaction chunks (the evidence) | **Indexed** (embedded) | fine-grained recall for interrogation |
| Director/world facts (scheduled events, locations) | **Indexed** as `DirectorScheduled` chunks tagged `CommonKnowledge` | interviewable "what was going on" |
| Chunks outside the actor's perception | **Not indexed for that actor** | the asymmetry, enforced at write time |

Indexing rule: on each completed turn, chunk every new interaction (and new perception rows) and
embed; each chunk is tagged with the **set of characters whose perception covers it**. A character's
index is the union of chunks they cover, plus their `Told`/`EvidenceObject` row chunks. The
perception filter is applied **at index write time**, so retrieval can never leak.

### 3.3 Indexing jobs — reuse the existing semantic/summary job-queue pattern

Verified pattern (E13): `EncounterSummaryJobHandler : IBackgroundJobHandler`, enqueued via
`IBackgroundJobQueue.TryEnqueueAsync(new DurableBackgroundJob { Type = BackgroundJobTypes.X, ... })`
with a dedupe key (`"enc-summary:{sessionId}:{summaryId}"` in B-058; `"actor-memory:{sessionId}:{interactionId}:{chunkIdx}"`
here), `DurableJobLane` for isolation, and retry-once (2 attempts, `EnhanceRecordAsync` at
`EncounterSummaryJobHandler.cs:411-484`). The new `ActorMemoryIndexingJobHandler` is a drop-in
`IBackgroundJobHandler` on the same queue — **zero LLM calls on the turn's critical path**; indexing
is fire-and-forget exactly like encounter enrichment today.

---

## 4. Interrogation surface (three answer modes)

One surface (`CharacterChatService`), one retrieval + one completion per message, three prompts.

**Budget per message (identical for all three modes):** **1 retrieval** = 1 query embedding + top-k
cosine over the actor-scoped (or session) index; **1 LLM completion** ≤ 500 output tokens. No
background calls, no state mutation.

| Mode | Retrieval scope | Prompt (persona header + scope directive) |
|---|---|---|
| **Omniscient (default)** | full session index (all actors + shared narrative + director facts) | "You are {CharacterId}. You may draw on the FULL session — everything that happened, including events you were not present for. Answer freely, in character." |
| **Perception-scoped** | actor-scoped index only (their perception rows + summaries) | "You are {CharacterId}. Answer ONLY from what you personally witnessed, did, or were told. If your memory does not contain it, say so in character." |
| **FACADE** | actor-scoped index (same retrieval as perception) | "You are {CharacterId}, answering as you would PERFORM in-session. Preserve your pretence: do not reveal what you are hiding. Draw only on what you know." |

**Snapshot isolation (hard rule):** interrogation reads a consistent snapshot of the **last
completed turn** — never mid-turn state, never the turn currently being generated. B-173 defines
what "last completed turn" means under the clock (ASSUMED, §12); B-174 pins the *interface* as a
monotonic `CompletedTurnIndex`/snapshot marker that all perception rows, summaries, and chunks are
versioned against.

**Read-only canon + inject-as-steer (round-3 B6, decided):** answers never mutate world/perception/
memory state. The operator may explicitly convert an answer (or a fact from it) into a steering
directive via an "inject as steer" action — routing into the existing `/steer` / staged-direction
paths — keeping the epistemic model authoritative.

---

## 5. Cost / latency budgets (A vs B)

### 5.1 Per turn (scene generation)

| Path | Calls on the critical path | Ceiling |
|---|---|---|
| **Baseline today** | ~7 auxiliary (actor selection, ordering, semantic inference, auto-steer, location detection, decision points) + N actor responses + 1 narrative close | N = `SceneContinueBatchSize` (default 3) |
| **Option B** | **unchanged** — perception rows are deterministic joins (E7/E9), memory indexing is background (E13) | +0 LLM calls on the turn path |
| **Option A** | baseline + N agent "reflect/plan" calls per turn (+ divergence reconciliation) | N unbounded under unlimited cast → **no ceiling** |

Latency: Option B adds only the in-process cost of computing perception rows (a few SQLite joins +
the pure `SpatialViewResolver`, already O(anchors) in-memory, E9) — negligible vs. any LLM
round-trip. Option A adds N model round-trips per turn (parallelised or not, it is N extra
generation calls).

### 5.2 Per chat message

| Mode | Retrieval | Completion | Hard ceiling |
|---|---|---|---|
| **B (all 3 modes)** | 1 embedding + top-k ≤ 20 chunks (≤ ~4k tokens injected) | 1 completion ≤ 500 out tokens | retrieval ≤ 100ms in-process SQLite / ≤ 500ms remote embed; completion ≤ 60s wall (maxTokens-bounded) |
| **A** | agent loop: unbounded tool calls + index reads | agent loop | unbounded |

**Contrast against the ~7-auxiliary-call baseline:** B holds the turn flat and spends exactly
1 retrieval + 1 LLM per chat message; A compounds N per turn and is unbounded per chat. This is the
specific failure named in §1.

---

## 6. Cross-actor consistency + emotion continuity

- **The batch-turn generator stays the WORLD** (design doc C.4). One prompt per actor response +
  narrative close means a single shared world state is rendered N+1 times, each render scoped by
  perception (Section 2.4). Cross-actor consistency is a *property of one shared state*, not of N
  agents agreeing.
- **Emotion continuity lives in DIRECTOR STATE, not agent state.** Between turns, the persistent
  emotional ground truth is: stat snapshots (`CharacterStatProfileV2`, E4), the relationship model
  (W3, future), director arc state, and the actor's own summaries (E3). Actors are **stateless**
  between turns: every turn their "memory" is recomputed from that shared state.
- **What breaks if actors are stateful (Option A):** each agent's private emotion/memory is a
  hidden variable → (a) divergence (two actors remember the same event differently, contradicting
  each other), (b) non-replayability (E16), (c) drift from the director's authoritative state.
- **What breaks if actors are stateless (Option B): nothing**, because continuity is data — the
  actor's next response reads the same perception rows + summaries + stats the previous one left in
  the DB.

---

## 7. Replayability / determinism

| Layer | Deterministic? | Basis |
|---|---|---|
| Perception-row computation | **Deterministic** | pure function of (events, line-of-sight resolver E9, told/evidence rows) — no RNG, no LLM |
| Memory indexing | **Deterministic** | embedding is deterministic for a fixed model + input; retrieval ranking is cosine (deterministic); the *embedding provider/model* is pinned config |
| World sim / event generator | **Deterministic given seed** | seeded RNG (E16) — the seed is persisted config; same seed + same inputs = same sim ledger |
| Prose | **Sampled** | session temperature (default 0.7), plus LLM sub-decisions (semantic inference, actor selection, decision points) — these are *already* the variation sources (epic 2.8) |

The RAG index does not threaten replay because it is a **derived cache**: the source of truth is the
interaction/event/perception rows; the index can be rebuilt deterministically from them. LLM
sub-decisions that *feed* perception (semantic inference confidence, actor/target assignment) are
sampled, but once a perception row is committed it is stable data — replay determinism is asserted
over the committed rows, not over the sampling that produced them.

---

## 8. Per-character dynamic reactions

"Reactions are per-character and dynamic" (Q3 core) requires, for **Option B**:

1. **Perception** — the reaction is a function of the actor's `PerceptionRow`s for the triggering
   event (do they even know it happened?). No perception row → no reaction (the husband does not
   react to an affair he has not perceived).
2. **Disposition** — the actor's behavioral frame / personality (E4) shapes *how* they react (a
   confrontational husband vs. a probing one).
3. **Stats** — `CharacterStatProfileV2` (Desire/Restraint/Dominance/Loyalty/SelfRespect) modulate
   reaction intensity and direction.

The reaction is **computed per event at render time** from (perception × disposition × stats),
never scripted: the director may schedule the *pressure/event*; the *reaction* emerges from the
actor's data (design doc E3 Option B). This is satisfied because the actor's response prompt is
assembled from their data each turn (E1–E4 + Section 2.4). Option A would satisfy it too, but by
embedding the reaction in mutable agent state, which reintroduces the divergence/replay problems
(§6/§7) for no fidelity gain the operator actually requires (the operator's goal is *interviewing*
characters, not autonomous agent loops — brief §1).

---

## 9. RAG build-out scope

| Concern | Decision | Sizing under E14 (config-surface contract) |
|---|---|---|
| **Embedding provider** | UI-backed + DB-persisted provider/model selection. Follow the existing model-slot pattern (E14): a new `EmbeddingProviderConfig` (provider kind: local OpenAI-compatible `/embeddings` endpoint or local embedding model via LM Studio; model id; dimensions). **No hardcoded default — missing config fails fast.** | 1 config screen reusing the Model Manager picker pattern; 3 fields |
| **Vector storage** | SQLite-first: `ActorMemoryChunks` table (`Id, SessionId, ActorId, ChunkText, EmbeddingJson, SourceInteractionId, TurnIndex, SimTime, PerceptionScope, ChunkIdx`) with in-process cosine over the actor-scoped subset. No `pgvector`/server dependency (repo is SQLite-everything). Brute-force cosine is fine at per-actor ≤ 10k chunks; an ANN index (e.g. sqlite-vec) is a *later tuning knob*, not first-slice. | 1 new table (additive `CREATE TABLE IF NOT EXISTS` + index on `(SessionId, ActorId)`) |
| **Indexing jobs** | `ActorMemoryIndexingJobHandler : IBackgroundJobHandler` on the existing queue (E13), dedupe key, retry-once, `DurableJobLane` for isolation | 1 handler; no new infra |
| **Retrieval tuning** | top-k, similarity floor, per-message chunk budget, per-actor chunk cap — all DB-persisted + UI-backed | 4 numeric controls on one settings surface |

All of it is sized to the E14 "every new control is DB-persisted + UI-backed" rule with no new
server process and no hardcoded runtime default.

---

## 10. Decision record

| Option | Verdict | Evidence | Rejected because |
|---|---|---|---|
| **A — persistent LLM agents** | Rejected | N×LLM/turn compounding on ~7-aux baseline; unbounded under unlimited cast (req 6); agent state = hidden, non-replayable variable (E16); memory divergence vs. batch-generator consistency (C.4) | Fails **bounded cost + replayability + cross-actor consistency** simultaneously |
| **B — hybrid (actor-as-data + RAG + chat)** | **Adopted** | all seams exist (E1–E4, E9, E13); asymmetry becomes data; chat = 1 retrieval + 1 LLM/message; deterministic perception/index; turn cost flat | — |
| **C — status quo + transcript chat** | Rejected | persona header over shared transcript leaks cross-actor knowledge (violates the premise) | brief §3, on the merits |

The one-line evidence for the decision: *B makes ignorance a data property with zero incremental
per-turn LLM cost and a bounded 1-retrieval + 1-LLM chat, and it reuses seams that already exist
(per-actor memory E3, line-of-sight E9, the job queue E13), while A has no cost ceiling under the
unlimited-cast requirement and breaks seeded-RNG replay (E16).*

---

## 11. Cross-gate interface contracts

### 11.1 EXPORT for W8 (epistemic + pretence model)

W8 consumes the **first-order semantics** B-174 pins and extends them:

- `CharacterEvent` schema (§2.1) — the fact layer W8 keys propositions against.
- `PerceptionRow` schema (§2.2) — `CharacterId × EventId × Channel × Confidence`; W8 adds
  `PropositionId`, `BeliefLevel` (0..3), `SuspicionLevel`, `PerformativeStance` (F.7).
- **Knowledge-scoped rendering contract** (§2.4) — POV renders per-actor epistemic facts; the close
  renders `IsCommonKnowledge` only; slots 5/9/10 + close are the affected surfaces.
- **FACADE retrieval contract** (§4) — FACADE = perception-scoped retrieval + a stance header; W8
  owns the stance model and supplies the header.

B-174 does **not** implement belief levels, suspicion, pretence stances, or branch outcomes — those
are W8's, layered on the exact rows above.

### 11.2 EXPORT for B-175 (milestone evaluator)

B-175's evaluator consumes the **evidence bundle** = `CharacterEvent` (+`Confidence`,
`ActorCharacterId`/`TargetCharacterId`, `EvidenceSpan`, `Source`, timestamps) **joined with**
`PerceptionRow`s (who knows it, via which channel). This gives B-175: confidence floors, actor/target
matching, corroboration, retraction windows, and — critically — the **perception-scope check** its
brief requires ("crossing = wife's private knowledge; discovery = husband's perception rows").

### 11.3 ASSUME from B-173 (clock) and B-169 (spatial) — clean interfaces, no waiting

- **From B-173:** a `SimClockTime` type, a monotonic **"last completed turn" snapshot marker**, and
  clock-anchored event timestamps. B-174 keeps `TurnIndex` as the working index and holds
  `SimTime`/`AcquiredSimTime` as nullable until B-173 lands; the mapping rule is "turn index →
  clock duration" (B-173 Q8). No blocking — the interfaces are abstract duration units now.
- **From B-169:** `SpatialViewResolver.Resolve` / `describe_view` output (`InFrame`/`BehindCamera`/
  `OffFrame`/`Impossible`, `ViaOpeningId`), and the canonical `Character.Id` identity + per-actor
  vantage (`ActorViewTexts`). B-174 consumes these read-only; it does not re-derive geometry.

B-173 and B-175 run in parallel: the contracts above are expressed so neither side needs the other
finished — B-174 names the *semantics*, B-173 names the *time units*, B-175 names the *fusion*.

---

## 12. Config-surface inventory + acceptance criteria

### 12.1 New controls (all DB-persisted + UI-backed, no-fallback)

| Control | Type | Surface |
|---|---|---|
| Interrogation answer mode (omniscient / perception / facade) | per-thread choice | chat UI toggle |
| Embedding provider + model id + dimensions | `EmbeddingProviderConfig` | Model-Manager-style screen |
| Retrieval top-k | int | settings |
| Retrieval similarity floor | decimal | settings |
| Per-message chunk budget | int | settings |
| Per-actor chunk cap | int | settings |
| Indexing enable + lane | flag + enum | settings |
| Perception channel enable flags (line-of-sight / told / evidence-object) | flags | settings |
| RNG seed persistence (E16) | already required by Layer 1 | session config |

### 12.2 Measurable acceptance criteria

1. **Chat (perception mode):** a character's answer contains **no knowledge outside its perception
   model** — verified by an eval corpus of "did X ever know Y" probes with a grader asserting no
   leaked fact (E17 draft).
2. **Chat (omniscient mode, default):** answers **may cover the full session**, including events the
   character was not present for.
3. **FACADE:** the answer preserves the character's pretence (does not reveal what it is hiding)
   while still being grounded in its perception-scoped index.
4. **Knowledge-asymmetry structural:** the husband's POV prompt contains zero affair facts until a
   `PerceptionRow` exists for him; the narrative close contains zero private facts
   (`IsCommonKnowledge` only). Snapshot-tested against the 22-slot output.
5. **Replay determinism:** same seed + same inputs → identical committed perception rows, memory
   index, and sim ledger (prose may vary) — asserted over the committed rows, not the sampling.
6. **Snapshot isolation:** interrogation never reads mid-turn state (test: fire a query during a
   generation batch, assert it resolves to `CompletedTurnIndex`).
7. **Cost ceiling:** a chat message performs exactly 1 retrieval + 1 completion (instrumented); the
   scene turn performs zero incremental LLM calls for perception/memory.

---

## 13. Failure-mode walkthrough (brief §5 question coverage)

| Failure | Mitigation |
|---|---|
| Semantic inference drops an affair event (parse-fail, E7) | perception row simply never exists → the husband *structurally* cannot know; this is the correct NTR behavior (denial), not a bug |
| Embedding provider unconfigured | fail-fast, no hardcoded default (E14/no-fallback); interrogation surface reports "configure an embedding provider" instead of silently degrading |
| Index drifts from source rows | the index is a derived cache (§7); a rebuild job (same queue, E13) regenerates it deterministically from events/perception rows |
| Two actors' memories contradict | impossible under B — one shared event/perception store, scoped renders (vs. Option A's divergence) |
| FACADE leaks the pretence | the stance header is a prompt directive, subject to the same leak risk as today's prose; mitigation is the *structural* perception scope (it can only reveal what it knows) — the W8 stance model is the durable fix |
| Unlimited cast blows the vector store | per-actor chunk cap + top-k budget (§9) bounds storage and retrieval; no unbounded growth |
