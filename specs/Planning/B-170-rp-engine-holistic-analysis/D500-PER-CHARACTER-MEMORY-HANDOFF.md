# D-500 — Per-character memory replaces the actor prompt's raw history and belief dumps

**Status:** implemented 2026-12-19 as D-500 + D-501 (source + targeted tests); the operator app session after rebuild + reseed `drama-core@1.9.171` is the acceptance. No publish/restart/reseed/harness run was performed. D-501 is the required settings extension discovered during design.
**Date:** 2026-12-19
**Approval unit:** D-500 only when the operator selects **D-500 alone** below; otherwise D-500 + D-501.
**Evidence:** session `933d9c50-9c60-4383-85e2-93586da283a3`, step 40.2 Becky position render `[journal]`.
**Not approved by this document:** app publish/restart, DB migration/reseed, harness/night runs, or any change to the
running web app. The implementation agent must not perform any of those.

---

## 1. The defect and its classification

`PERCEIVED HISTORY` and `RELEVANT BELIEFS` are the raw state/verifier tables, not writer material. The live Becky
prompt contains extraction hints, numeric speech-mode payloads, engine bookkeeping facts, proposition keys, booleans,
confidence numbers, source fact ids and internal UUIDs. It is unreadable as memory and contaminates the character's
voice with the engine's extraction vocabulary `[journal: 933d9c50 step 40.2]`.

### Classification

- **IMPLEMENTATION BUG / IMPLEMENTATION GAP** for the prompt rendering and the missing writer-facing sections.
  `ARCHITECTURE-V2 §12.2-12.3`, `CONTEXT-AND-MEMORY.md §3/§7`, and rule 7 require an actor prompt to be built from that
  actor's view, not from a raw serialization of it. Decision A (`CONTEXT-AND-MEMORY.md §7`) already requires
  per-character memory.
- **DESIGN GAP** for adding the *new memory tier counts and excerpt lengths* to persisted `TimeframeProfile` data if
  they do not already exist. `ARCHITECTURE-V2 §7 stage 5`, `§12.2-12.3`, `DATA-MODEL §3.2`, the no-fallback rules, and
  CONTEXT-AND-MEMORY §4 call for required configurable thresholds but do not specify their final names/values.
  The operator must authorize that shape. No implementation agent may invent a value or a fallback.

### Operator decision required before the full rollout mode

| option | what ships | blast radius | recommendation |
|---|---|---|---|
| **D-500 alone** | last experienced beat in full + natural beliefs; no older memory tiers | smallest; honestly less continuity | acceptable interim only |
| **D-500 + D-501 (recommended)** | last beat full + configured older excerpt tiers + natural beliefs | one timeframe payload extension and all first-party seed data; requires reseed | **proper fix; preserves continuity** |

The plan below covers both. An agent given D-500 + D-501 must implement both as one approval unit.

---

## 2. The desired writer contract (the thing being built)

The writer must receive:

1. **A `MEMORY` section** — what this character personally experienced, in prose:
   - the most recent committed beat they actually perceived, in full, including all relevant channels available to them;
   - then a configured number of older beat excerpts, condensed deterministically;
   - the writer is told to use memory for continuity and voice, not to reprint it.
2. **A `BELIEFS` section** — a short plain-language list of what this character currently thinks:
   - names and places, not ids;
   - ordinary language certainty;
   - `seen`/presence rows remain in `LOCATION` through `BelievedPresence`, not duplicated here;
   - no booleans, level numbers, confidence numbers, pretence, source ids, or proposition syntax.
3. **No state-table leakage in the writer prompt.** The following fragments must not appear anywhere in a position
   prompt:
   - `ExtractionHint` text (`A character says...`, `Extracted when...`, `Never extracted...`);
   - fact type ids and proposition keys;
   - `FactId`, `SourceFactId`, `AboutAgentId`, internal UUIDs;
   - `(confidence ...`, `, level `, ` = true/false`, ` [private]`, ` [covert]`, ` [backstory]`;
   - `(step N @ clock)` markers.

The **verifier still needs the complete structured permitted view**. It must not be reduced to the writer's condensed
memory, and the writer must not be given the verifier's raw context. These are two projections of the same view.

---

## 3. Verified current architecture `[code]`

| concern | current owner | verified fact |
|---|---|---|
| position prompt assembly | `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs` | emits `PERCEIVED HISTORY` via `HistoryBody` and `RELEVANT BELIEFS` via `BeliefsBody` |
| raw history | `HistoryBody` / `FormatFact` | uses `FactType.ExtractionHint`, argument values, channel tags, step and clock |
| raw beliefs | `BeliefsBody` | prints proposition key, bool, confidence, level, internal ids, pretence, source fact id |
| human presence belief | `AppendBelievedPresence` | already writes "You believe ... is at ..." in `LOCATION` |
| verifier view reference | `ViewSummary(PositionPrompt)` | selects Anchor/Self/Location/History/Beliefs from the writer sections and passes it to `RenderRequest` |
| render journal | `StepProse` / `PositionProse` | scene stored once; per-position public/covert/private/calls stored in `DramaSteps.RendersJson` |
| view building | `ViewBuilder.Build` / `BuildView` | builds from committed state plus current step facts; has all perception decisions at hand |
| prompt construction call site | `DramaStepOrchestrator.BuildRepairPositions` | already receives `committedSteps`, `views`, plan positions, `clockMinute` |
| replay | `DramaReplayer` / `DramaState` | state replay is snapshot + deltas only; prose remains in `DramaSteps.RendersJson` |
| memory plan | `CONTEXT-AND-MEMORY.md` | decision A: per-character, rule-7-clean memory; raw history "is fed facts, not prose" |

**Implementation consequence:** memory does not belong in `StateCommitter`. Prose is accepted during repair and
journaled afterward; `StateCommitter` only applies facts/effects `[code: DramaStepOrchestrator.cs render/commit
stages; StateCommitter.cs]`. Adding memory to the committed state hash/replay would be a much wider architecture
change and is explicitly out of scope.

---

## 4. Implementation architecture

### 4.1 One canonical view, two projections

Do not mutate `ActorView.PerceivedHistory` into prose and do not delete the raw data from the verifier's reach.

Implement two explicit projections:

- **writer projection:** human memory and human belief lines, plus CONDENSED prose memory;
- **verifier projection:** the complete existing structured permitted view, including raw facts and beliefs, which is
  what `ViewSummary` is meant to supply.

The verifier projection may be rendered by a separate method (for example `ViewReferenceBody` / `BeliefReferenceBody`)
using the structured `ActorView`. It is *not* produced by scraping the writer sections. The current raw `FormatFact`
and a raw belief formatter may remain **only** on that verifier path.

Rationale: the verifier needs to compare a render against the complete permitted view. Removing the raw facts from
`ViewSummary` would allow private knowledge leaks and is not an improvement.

### 4.2 Memory record: a pure derived record, no new persistence

Add a pure rendering record in `DreamGenClone.Domain/RolePlay/Drama/Rendering/`:

```text
ActorMemory {
  AgentId: string
  Entries: MemoryEntry[]                 // newest first or oldest first is an implementation choice, but fixed + tested
}

MemoryEntry {
  StepIndex: int
  ClockMinute: int
  SceneText: string?                    // only if the actor perceived public/scene
  OwnPublicText: string?                // own operator/own public material
  CovertTexts: string[]                 // only covert segments this actor authored or noticed
  PrivateText: string?                  // only the actor's own
  PerceivedHighlights: string[]         // deterministic prose for meaningful perceived facts, if needed at all
}
```

Exact field names may follow code style, but the ownership rules below are mandatory:

- **own private:** only this actor's `PositionProse.Private`;
- **own public:** the actor's `PositionProse.Public` where present;
- **shared scene public:** only if the actor was present/perceiving that scene;
- **covert:** only the actor's own covert, or a segment the actor's `ActorView`/noticing proves it noticed;
- **reader `Summary`:** never a character memory source;
- **other actors' private/covert:** never copied;
- **facts:** not printed raw. They are a means to decide important public/per-character content. A first version may
  omit fact-only highlights entirely rather than produce another fact log.

Memory is built from already-committed `StepProse` rows plus the current `ActorView`/prior-step view data. It is
**not** built from the reader transcript, another actor's prompt, or an omniscient close.

### 4.3 Memory eligibility is based on the journal plan + view, not on prose presence alone

A scene text in a prior step's `RendersJson` does not prove every current character saw it. The memory builder must
prove perception, using the same data and rules as `ViewBuilder`.

Implement one deterministic helper that, for each candidate prior committed step:

1. parses strict `StepProse`;
2. reads that step's plan positions to identify the actor (`PlanJson`);
3. If the actor was a position in that step:
   - include its own public/private and its own covert;
   - include the shared scene public when the step had a public scene and the actor's position existed in the step
     (positions receive the scene they perceived under ARCHITECTURE-V2 §12.1a);
   - for `WatcherPov`, use the actor's own watch covert/private, not the shared scene close-ups;
4. If the actor was NOT a position, include prior public/private material only when a rebuilt prior `ActorView` for
   that actor proves it was perceived. Do not infer perception from current presence alone.
5. Covert material is included only when the prior view/noticing source permits it.

**Simplification allowed without a scope change:** the first slice may limit full-memory entries to steps where the
actor actually had a rendering position. For non-rendered steps, rely on natural beliefs and current `LOCATION`.
This is a deliberate narrower slice, not a fallback: it must be explicit in tests and docs, and it must not pretend
non-rendered perceptions were remembered. The operator may request the broader prior-view implementation instead.

### 4.4 Tiering and condensation

- **Last experienced beat:** full text, in a fixed readable order: public/own public, covert (if any), private.
- **Older entries:** deterministic excerpts, not LLM summaries in this slice.
  - choose a sentence-boundary excerpt (first N sentences) with a deterministic truncation marker;
  - never call an LLM from this code path;
  - never let the excerpt look like the current moment.
- **No literal defaults.** If `steps`/`hours`/tier counts or excerpt lengths exist in configuration, use them. If not,
  D-501 is required before tiering may be added; until then ship the last-beat + natural-beliefs slice only.
- Bounds must be checked against `sectionBudgets.history` (writer memory) and `sectionBudgets.beliefs` as appropriate.
  Over-budget must fail with the existing `DRAMA-BUD-001`, naming the section. Never silently truncate an over-budget
  full current memory. Existing deterministic trimming means old entries may be omitted with an honest marker.

### 4.5 Natural-language beliefs

Add a writer-facing belief renderer, separate from the raw verifier formatter. Required behavior:

- suppress `seen(...)` and other presence proposition rows because `AppendBelievedPresence` owns that writer surface;
- parse the proposition key with a strict parser;
- resolve agent ids/args to `ActorView.CastNames`;
- resolve location ids to authored `ScenarioSetup.Locations[].Label`;
- render templates by fact type id (or category). Unknown writer-relevant proposition type must fail with a named
  `DRAMA-CFG-002` diagnostic, not print the raw key;
- certainty language must come from **configured** `Level` semantics. Do not invent an interval mapping in code. If no
  authored meaning exists, use a neutral wording that does not pretend numeric precision only after operator approval
  of the wording (e.g. "You believe ...");
- `BelievedValue == false`: render a natural negative ("You think X is no longer ..."), not `= false`;
- keep null/present-unknown/believed-location lines in `LOCATION`;
- the writer must not receive pretence flags, source fact ids, confidence decimals, or internal ids.

If a meaningful proposition cannot be rendered without leaking internals, omit it from the writer surface only after
an explicit per-type decision is recorded. Do not silently drop all non-`seen` beliefs.

### 4.6 Prompt section order and request contract

Position prompt order:

```text
SYSTEM -> CONTRACT -> SETTING AND TIME -> SELF -> [known characters] -> LOCATION
-> BODIES -> MEMORY -> BELIEFS -> STYLE -> OUTPUT FORMAT
```

- Rename heading `PERCEIVED HISTORY` to `MEMORY`; retain `RELEVANT BELIEFS` only if it is now natural language,
  otherwise rename to `BELIEFS`.
- `DramaPromptSection.History` may remain the enum identity to limit blast radius, but `ViewSummary` must no longer
  selectively scrape writer sections. If an enum rename is touched, update order tests.
- Extend `RenderPromptRequest` with explicit memory input. Do not hide a database/journal lookup inside
  `DramaPromptBuilder` (it is pure).
- Extend the current factory/wiring so the prompt builder receives an `ActorMemory` for every position. Missing
  required memory input must fail explicitly rather than be treated as an empty memory for every beat. An
  actually-empty memory at a first rendered beat is valid; missing object is not.

### 4.7 Verifier `ViewSummary` contract

Replace section scraping with a structured view reference.

Either:

1. change `ViewSummary` to accept the `ActorView` and render the canonical verifier reference; or
2. keep `ViewSummary(PositionPrompt)` but add a separate verifier-specific section list that is not the writer list.

Preferred option is (1), but changing the call signature across tests/verifier fixtures is in scope. The output must
contain:

- setting/time;
- self frame (the same permitted data as before);
- current location and present agents;
- believed-presence facts;
- all perceived fact segments (raw but complete, including step/channel metadata) needed by the verifier;
- all beliefs (raw but complete).

`hasHiddenVantage` in `RepairLoop` currently checks `prompt.ViewSummary` for a string. Preserve the hidden-vantage
material in the verifier reference, or move the check to an explicit structured property with matching tests. Do not
break that behavior accidentally.

The verifier prompt's `perceivedContext` shape remains unchanged (`VerifierPromptTemplate.cs`).

---

## 5. Exact file touch map

### New files

- `DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemory.cs`
  - pure memory records.
- `DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemoryBuilder.cs`
  - deterministic per-agent memory builder from committed `StepProse`/plans + perception-scoped input.
- `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/BeliefWriter.cs` (or equivalent)
  - strict natural-language belief renderer.
- `DreamGenClone.Tests/RolePlay/Drama/Rendering/ActorMemoryBuilderTests.cs`
- `DreamGenClone.Tests/RolePlay/Drama/Prompts/BeliefWriterTests.cs`
- `DreamGenClone.Tests/RolePlay/Drama/Prompts/D500WriterPromptTests.cs`

### Modified files (engine)

- `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs`
  - writer memory/beliefs; preserve/split verifier reference; view summary API; section order.
- `DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs`
  - only if needed to expose perception helpers/authoritative filters; do not stop building raw verifier facts.
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs`
  - build per-position memory from `committedSteps` + current view; supply to `RenderPromptRequest`; verifier reference.
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/RepairLoop.cs`
  - only if `ViewSummary` signature or hidden-vantage lookup changes.
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.Retry.cs`
  - ensure retry restores the same memory inputs/verifier inputs; do not let retry diverge.
- `DreamGenClone.Tests/RolePlay/Drama/Prompts/DramaPromptBuilderTests.cs`
- `DreamGenClone.Tests/RolePlay/Drama/Rendering/ViewBuilderTests.cs` (only if view helper changes)
- `DreamGenClone.Tests/RolePlay/Drama/Verification/RepairLoopTests.cs` (hidden vantage / ViewSummary contract)
- `DreamGenClone.Tests/RolePlay/Drama/Orchestration/DramaStepOrchestratorTests.cs` (operator path + retry)

### Modified files (D-501 configuration extension; only if selected)

- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/TimeframeProfile.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/Editors/Previews/DramaPreviewSnapshot.cs` (if payload previewed)
- `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/EngineContentConverter.cs` only if this is the authoritative
  migration source for the timeframe seed shape. Never hand-edit generated pack output.
- `content/drama/TimeframeProfile/timeframe.the-party.md` and `content/drama/TimeframeProfile/timeframe.campground.md`
  only through the canonical content source/regeneration path. First confirm whether these files are generated; if they
  are generated, update the source and regenerate rather than editing output.
- pack manifest/version through the normal pack builder.
- `DreamGenClone.Tests/RolePlay/Drama/Catalog/CatalogValidatorTests.cs` (or correct validator test file)
- `DreamGenClone.Tests/RolePlay/Drama/Content/PackSeedingTests.cs` and the real-pack tests impacted by the payload.

### Docs (same pass, mandatory)

- `CONTEXT-AND-MEMORY.md`: mark implemented behavior, correct the stale "history is empty" premise, record writer vs
  verifier split and deterministic excerpt approach.
- `PROMPT-SECTIONS.md`: position order/status/changelog and MEMORY evidence.
- `ARCHITECTURE-V2.md` §12.2/12.3: writer prose memory vs verifier structured view reference; rule 7 remains intact.
- `DATA-MODEL.md` §3.2 / §9.2 / §12 as applicable: memory payload/settings and no new journal table.
- `DRAMA-BACKLOG.md`: D-500 and D-501 statuses/evidence; do not renumber.
- `HOLISTIC-STATE-2026-11-29.md` (or newest `HOLISTIC-STATE-*.md` if present): §2/§4 re-stamp.
- `VERIFICATION-LOG.md`: targeted tests results.
- `ISSUES.md`: classify and add issue rows before implementation begins.
- `DECISIONS.md`: append operator decision and implementation entry; append-only, never rewrite.

---

## 6. D-501 — required settings extension (design decision)

Current `TimeframeProfile.historyWindow` is `{steps, hours}` `[code]`. That defines the fact window but nothing about
writer memory tier counts/excerpt lengths. Under the repo's no-fallback rule, those cannot be hard-coded.

### Proposed operator-approved shape (names may be refined before implementation)

```text
historyWindow: {
  steps: int,
  hours: int,
  memory: {
    fullRecentBeats: int,        // number of recent experienced beats kept in prose (minimum 1)
    excerptOlderBeats: int,      // number of older experienced beats carried as excerpts (0 allowed)
    excerptSentences: int,       // deterministic sentences per older excerpt (>=1)
    excerptMaxChars: int         // hard bound; overflow diagnostics
  }
}
```

Required validation:

- all fields required, no missing-field default;
- non-negative counts; `fullRecentBeats >= 1`, `excerptSentences >= 1`, `excerptMaxChars >= 1`;
- `fullRecentBeats <= steps`;
- total memory budget still uses `EngineSettings.sectionBudgets.history` (not a new budget kind);
- natural belief certainty wording uses existing `Belief.Level` semantics only; do not add numeric config unless
  operator selects that scope;
- editor field help explains the writer effect with examples.

Every first-party timeframe payload and every test fixture must be explicitly authored with these values. There is
no fallback for third-party/legacy payloads: loading a timeframe without `memory` throws `DRAMA-CFG-002` naming
`TimeframeProfile`, the entry id, and `historyWindow.memory`.

**If D-501 is not approved:** implement only the last-beat memory slice with no older tiers, and keep the raw history
removed. Do not invent a fixed "last N" or excerpt length.

---

## 7. Acceptance tests (must fail on the old code)

### Prompt leak tests

- A position prompt containing 400 facts no longer contains `Extracted when`, `Never extracted`, `speech-mode`,
  `intimacy-step`, `(step `, `[private]`, `[covert]`, UUID-shaped ids, ` = true`, ` = false`, `, level `, or
  `source f`.
- The writer prompt contains `## MEMORY` and natural belief lines.
- The writer prompt does not contain the verifier heading/body when a distinct verifier reference is produced.
- A real fixture built from a session-like set of internal facts proves engine bookkeeping is excluded.

### Memory ownership tests

- Actor A's own private/covert appears in A's memory and never in B's.
- B receives a shared public scene only when the perception oracle says B perceived it.
- A concealed watcher's memory uses its own watch covert/private, not the pair's close-up scene.
- Reader `Summary` is never present in any character memory.
- No other character's private text appears through past `StepProse` reconstruction.
- A non-rendered actor is not falsely given the prior scene in the simplified slice.
- Replay determinism: building memory for the same committed row set twice yields byte-identical output.

### Verifier preservation tests

- `ViewSummary` still contains every raw fact/belief class it contained before for the fixture.
- Private/public/covert leak tests remain green.
- `HasHiddenVantage` still detects hidden-vantage context after the refactor.
- A prompt-level test proves writer memory can be condensed while the verifier still sees the full permitted view.

### Config tests (D-501)

- Missing `historyWindow.memory` fails `DRAMA-CFG-002` naming the timeframe entry and field.
- Invalid negative/threshold values fail with catalog validation diagnostics.
- The real party/campground timeframes load the values; pack validation does not use code defaults.
- Prompt over-budget returns `DRAMA-BUD-001` naming the memory section.

### Regression / operator path

- Existing `DramaPromptBuilderTests` section order updated to the new position order.
- `DramaStepOrchestratorTests` proves the full operator path supplies memory to every prompt.
- Retry path preserves the same memory input (no silent omission).
- No fallback scan/reasoning: a missing memory object is a diagnostic, not an empty section.

---

## 8. Execution order for the implementing agent

1. Read `AGENTS.md`, newest holistic state, `DRAMA-ENGINE-INTENT.md`, `DECISIONS.md`, this handoff,
   `ARCHITECTURE-V2 §12`, `DATA-MODEL §3.2/9.2`, `CONTEXT-AND-MEMORY.md`, `PROMPT-SECTIONS.md`,
   `.github/instructions/drama-engine.instructions.md`, and the no-fallback instructions.
2. Verify the live facts at the cited code locations before editing. If the tree has moved materially, stop and report.
3. Add ISSUES.md classifications for the raw prompt bug and the settings design gap (D-501). Confirm the IDs D-500 and
   D-501 are still free; if not, take the next free IDs and report the substitution.
4. Obtain/verify the operator's selection: **D-500 alone** or **D-500 + D-501**.
5. Implement `ActorMemory` + builder + tests first.
6. Implement natural belief writer + tests.
7. Split writer prompt sections from verifier view reference; keep `ViewSummary` complete.
8. Wire orchestrator/retry/operator path; no hidden lookup inside prompt builder.
9. Implement D-501 config/schema/editor/content/seed changes if selected.
10. Update design docs and backlog/decision logs in the same pass.
11. Build: `dotnet build DreamGenClone.Tests --no-restore` (or the smallest covering build).
12. Run only targeted tests, not the full suite. Suggested filters/classes (run together using the repo's runner):
    - `ActorMemoryBuilderTests`
    - `BeliefWriterTests`
    - `D500WriterPromptTests`
    - `DramaPromptBuilderTests`
    - `ViewBuilderTests` (only if touched)
    - `RepairLoopTests`
    - `DramaStepOrchestratorTests`
    - `CatalogValidatorTests`, `PackSeedingTests`, real pack tests if D-501 selected
13. Report build and exact targeted test counts. Report pre-existing reds separately, with evidence; never claim an
    unrelated failure was caused by this change without a before/after baseline.
14. Stop. Do not publish, restart, reseed, run a harness, or start a night.

---

## 9. Blast radius and explicit non-goals

**In scope:** position prompt only; pure parsing/rendering; orchestrator/retry wiring; verifier reference separation;
D-501 payload/editor/seed if selected; docs/tests.

**Out of scope (stop and ask before touching):**

- scene-prompt `INTERACTION HISTORY` / `SCENE MEMORY` (separate D-174 surface);
- `StateCommitter`, `DramaState`, journal state hashes, journals, replay/delta schema;
- database schema/new tables;
- LLM summarization calls or model resolution;
- encounter selection/director/gate/contract logic;
- reader transcript/projection behavior;
- migration converters except the specific timeframe seed source if D-501 requires it;
- legacy RP;
- any content pack value unrelated to `historyWindow.memory`;
- app publish/restart/reseed/harness/night.

**Compatibility caution:** older `RendersJson` rows supported by `StepProse.ParseLegacy` must remain readable. Do not
remove that compatibility path; it is already-stored data support, not a runtime fallback.

**Acceptance closure:** targeted tests prove the prompt contract. An operator app session on a rebuilt+reseeded app
is required to close D-500 as "fixed"; do not label the item `done done` on unit tests alone.

---

## 10. Operator decision record to append after acceptance of this handoff

Append to `DECISIONS.md`:

```text
### D-500 - actor prompt memory is writer-facing, not the state tables (2026-12-19)

Approved <D-500 alone | D-500 + D-501>. The position prompt's PERCEIVED HISTORY/RELEVANT BELIEFS raw fact/belief
dumps are replaced by per-character prose memory and natural-language beliefs. The verifier retains the complete
structured view reference separately. Reader summary and other characters' private/unnoticed covert text never enter
character memory. <D-501 values approved here: ...>. Acceptance requires a real operator session after rebuild and
reseed. No harness run is part of this approval.
```

## 11. D-506 addendum (2026-12-20) — semantic beliefs and watcher dedupe

D-506 (session `cfaf5d9f` step `9:2`) corrected two D-500 writer-memory defects without changing the D-500 architecture:

- **BELIEFS need semantic value.** `BeliefWriter.SuppressedFactTypes` is now the explicit named suppression set:
  `seen`/`present` stay with LOCATION's believed-presence lines, and `discovered` is suppressed because the belief
  proposition carries only the agents, not the concrete `what` the character learned. The generic
  `You believe that you learned what X was hiding.` template was removed; other belief templates retain their names and
  meaning, and unknown types still fail `DRAMA-CFG-002`. The verifier's `RawBeliefsBody` is unchanged and remains
  complete.
- **Watcher dedupe.** `ActorMemoryBuilder.Build` accepts `previousWatcherCover` and drops an exactly matching prior
  covert from MEMORY, because `YOUR PREVIOUS HIDDEN COVER` is the authoritative one-paragraph handoff. The watcher's
  private and older memories remain; the verifier view reference is unchanged. Applies to `WatcherPov` and conceal
  Scene positions.
- **Evidence:** `BeliefWriterTests` (suppression + meaningful beliefs), `ActorMemoryBuilderTests` (dedupe keeps
  private/older memories), `D500WriterPromptTests` (watcher handoff once, no raw numeric SELF state), `DramaPromptBuilderTests`.
- **Still owed:** the operator app session after rebuild (D-506 acceptance). No pack change, no publish/restart/reseed
  is part of D-506.
