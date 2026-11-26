# ENCOUNTER LESSONS — the legacy encounter mechanism as a reference for the Drama scene boundary

**Status:** read-only analysis, 2026-11-19 (rev 3). No product code, content, pack file or `FINISH-SYSTEM-DESIGN.md`
was changed; this file is the only write.
**Question (operator, verbatim intent):** the legacy code already implements encounter start and end. It is not
directed to be used or copied — it is a reference: *what not to do, and what problems it has solved that the current
design has not accounted for yet.*
**The boundary this document audits against.** The design now states it as **decision 10** (`FINISH-SYSTEM-DESIGN.md:37`,
§A.1 `:50-104`, §B.2 `:506-513`, S1 `:1258-1261`): a scene **opens** on the first `intimacy-step` for a pair when no
scene is open; **closes** on separation, a satiety predicate, an interruption fact, or a beat that declares the end;
**the clock is never read**; the engine writes `scene-open {a,b,scene}` / `scene-close {a,b,scene,reason}` at the commit
stage and owns the identity `world.scene.number`, which every `finish` carries as `scene=<n>` so counting is per scene
(decision 9). An earlier framing derived the boundary from a story-tick gap; the operator rejected time-based
boundaries outright — "the concept of each beat taking a set amount of time is not a good design, and i do not want to
build on it further with dependencies" — and no part of this document recommends, evaluates or depends on a temporal
rule. The clock appears once, in §B.7, only as a note that it is *not* an anchor.
**Method:** every file named in the brief was read in full, and `EncounterStart|EncounterEnd|IsEncounterActive|
CurrentEncounterNumber|GlobalEncounterCount|EncounterDetectionResult|CharacterEncounterState` was grepped across the
solution (331 matches / 40 files). Every `file:line` below exists in the tree on 2026-11-19.
**Notation:** *legacy* = the RP engine (`DreamGenClone.Web/Domain/RolePlay`); *the design* = `FINISH-SYSTEM-DESIGN.md`
as amended by decisions 8-10; *the decision* = the evented boundary above.

---

## 0. Verdict

| # | Lesson | Legacy answer | The design today | Call |
|---|---|---|---|---|
| 1 | A retried step must not open/close twice | derived predicate + re-entry guard | **stated** ("idempotent", §A.1 `:64`) but no test bound to the commit path | **adopt the property; pin it** (§B.1) |
| 2 | A second start while open must not count | `IsEncounterActive` guard, `BlockedByGuard` | rule stated; **the guard predicate and its scope are not written** | **adopt: pair-scoped fact count** (§B.2) |
| 3 | A scene-scoped number must be anchored at the open | reset the length counter at start | **solved by decision 9** (`scene: world.scene.number`); no length notion remains, and none is needed | **adopt; the anchor lesson is why decision 9 is right** (§B.3) |
| 4 | An **inferred** boundary needs a threshold, a fallback and false-positive suppressors; an **evented** one does not | LLM detector + 0.70 + keyword gate + minimum length + reactivation | **evented** (four triggers, engine-written) | **right choice; the legacy machinery is the receipt** (§B.4) |
| 5 | The scene identity must survive replay | interaction range, persisted and reset (four columns) | `world.scene.number`; **the plumbing is 6 sites, 2 named** | **adopt the identity; make it derived or list all six** (§B.8) |
| 6 | Satiety is a state, not an event | collapsed into an inferred "completed" | `SceneSatiety.Expr` — but its default reads a dimension no beat writes | **fix the predicate before S1** (§B.5) |
| 7 | The encounter is the unit of memory | summary record + job + prompt + knowledge gate | nothing: a closed scene keeps its facts and nothing else | **measure later; do not copy** (§B.6) |
| 8 | The time-skip machine exists to serve the inferred detector | four legs + interlude | no skip mechanism | **avoid: it has no purpose without the detector** (§B.7) |
| 9 | Two formulas for one number | `CurrentEncounterNumber` is both an id and a count | one identity, one writer | **avoid: do not let the identity become a count** (§C.2) |
| 10 | An index into a mutable list is a bug waiting | two conventions, one off-by-N, in the tree today | facts carry their own identity | **adopt the fact, avoid the index** (§C.4) |

The three sentences that matter. **The legacy mechanism is a 6-column, 11-field, 5-enum, 2-service machine built to
answer "is a scene open?" — and nearly all of it exists because the answer was *inferred from prose*.** **The design has
already made the correct structural choice: an evented boundary, written by the engine at commit, with the identity in
the fact rather than a reset counter.** **What is left is plumbing and guards — and the two places where the design's
own prose and its own code facts disagree (the satiety predicate, the identity's read path).**

---

## A. What the legacy mechanism is, precisely

### A.1 The state: eleven members, six persisted columns, three interaction stamps

`DreamGenClone.Domain/RolePlay/AdaptiveScenarioState.cs`:

| Member | Type | Durable? | Default | Role |
|---|---|---|---|---|
| `GlobalEncounterCount` | int | **column** (`RolePlayStateRepository.cs:1289-1294`) | 0 | cumulative count of *completed* encounters; never decremented (`:144-149`) |
| `CurrentEncounterNumber` | int | **column** (`:1245-1250`) | 0 | 0 = inactive; otherwise "the active encounter's id" — and after a boundary it is also "completed + 1" (`:156-163`) |
| `TurnsInCurrentEncounter` | int | **column** (`:1251-1256`) | 0 | user turns in the current encounter; the minimum-length input (`:165-169`) |
| `CurrentTimeSkipPhase` | enum (5) | **column** (`:1263-1273`, with a backfill) | `None` | `None/CloseScene/AdvanceTime/AftermathCoupleInteraction/ScenarioInterlude` (`:402-438`) |
| `IsEncounterActive` | bool | **column** (`:1306-1314`) — but `[JsonIgnore]` (`:187`) | false | "the single authoritative gate for encounter tracking" (`:182-188`) |
| `CurrentEncounterStartInteractionIndex` | int | **column** (`:1296-1304`, the "B-059 Issue 1" comment) | 0 | index into `session.Interactions` where this encounter began; **reset to 0 after every boundary** (`RolePlayEngineService.cs:6064-6067`) |
| `LastEncounterEndInteractionIndex` | int | no (`[JsonIgnore]`, `:325`) | 0 | staging value used once, at the boundary (`:320-326`) |
| `LastEncounterStartDetection` | `EncounterDetectionResult?` | no (`[JsonIgnore]`, `:191`) | null | the full prompt/response of the last start inference, for the panel |
| `LastEncounterBoundaryDetection` | `EncounterDetectionResult?` | no (`[JsonIgnore]`, `:195`) | null | same, for the boundary |
| `CharacterEncounterStates` | `Dictionary<string, CharacterEncounterState>` | no (`[JsonIgnore]`, `:283`) | empty | per-character participation, two tiers (`:360-381`) |
| `EncounterSummaries` | `List<EncounterSummaryRecord>` | separate table | empty | the memory unit (`:269-274`) |
| **`LastEncounterEvidenceSpan`** | — | column kept, field **removed** | — | B-058 Phase 5.3 retired it; the column is documented dead (`:298-303`, migration `RolePlayStateRepository.cs:1275-1285`) |

Interaction-level stamps (`DreamGenClone.Web/Domain/RolePlay/RolePlayInteraction.cs`): `WasInSexScene` (:79),
`WasEncounterStart` (:88), `EncounterNumberAtCreation` (:113), `InteractionIndexInEncounter` (:118),
`ExplicitnessLevelAtCreation`. **Three of these are written and never read** (§C.7).

### A.2 Lifecycle

```
              ┌──────────────────────────────────────────────────────────────┐
              │ INACTIVE   IsEncounterActive=false, CurrentEncounterNumber=0 │
              └───────┬──────────────────────────────────────────────────────┘
   (1) a LEXICAL gate says this interaction has sexual content (RolePlayEngineService.cs:3632)
       + an LLM says "started" + conf ≥ 0.70
                            ▼
              ┌──────────────────────────────────────────────────────────────┐
              │ ACTIVE     Number = Global+1, StartIdx = Interactions.Count, │
              │            TurnsInCurrentEncounter = 0 (§ 5832-5845)         │
              └───────┬──────────────────────────────────────────────────────┘
   (2) each interaction while active: TurnsInCurrentEncounter++ only for User turns (3651-3662)
       each interaction while active: an LLM is asked "is it over?" (5872)
         guards: phase≠Reset, no skip pending, actor keyworded as having sex (5874-5899)
         then: conf ≥ 0.70 → minimum turn length → the quoted evidence must contain a keyword (5947-6015)
                            │
   (3) the LLM says "completed" ▼
              ┌──────────────────────────────────────────────────────────────┐
              │ CLOSING    CurEncounter++, Global++, Active=false, Turns=0,  │
              │            timeSkip=CloseScene|ScenarioInterlude, states.Clear│
              │            (§ 6026-6042)  save (§ 6044)                      │
              │            write EncounterCompletion records (6046-6062)     │
              │            StartIdx = 0 (§ 6064-6067)                         │
              └───────┬──────────────────────────────────────────────────────┘
   (4) next overflow turn: injects a directive and advances the leg (1590-1765)
       CloseScene → [AftermathCoupleInteraction] → AdvanceTime → ScenarioInterlude → None
                            │
   (5) AdvanceTime → None in a non-Climax phase re-arms:
       StartIdx = Interactions.Count, IsEncounterActive = true (1706-1712)
                            │
                            ▼
              ┌──────────────────────────────────────────────────────────────┐
              │ ACTIVE again — no inference, no evidence, no threshold        │
              └──────────────────────────────────────────────────────────────┘

   side exits: Climax entry forces ACTIVE with Number = Global+1 (§ 5402-5407)
               leaving Climax forces INACTIVE and Number = 0 (§ 5414-5419)
               session reload restores the five lifecycle fields (§ 3548-3571, 3594-3599)
```

### A.3 Six write sites, and that is the whole lifecycle

| # | Site | `RolePlayEngineService.cs` | Writes |
|---|---|---|---|
| 1 | start detection (semantic) | 5678-5870 | Number = Global+1 (5832-5835), StartIdx = `Interactions.Count` (5837), Turns = 0 (5843), Active = true (5844), `WasEncounterStart` (5845) |
| 2 | start **fallback** (explicit keywords after a boundary) | 5790-5829 | StartIdx, Turns = 0, Active = true — **no detection, no confidence** (5799-5811) |
| 3 | Climax entry | 4754-4775, 5402-5407 | StartIdx only if 0 (`BlockedByGuard` otherwise, 4772), Number = Global+1, Turns = 0, Active = true |
| 4 | boundary detection | 6020-6067 | Number++, Global++, Active = false, Turns = 0, skip leg, states cleared, save, summaries, **StartIdx = 0** |
| 5 | time-skip AdvanceTime → None | 1706-1712 | StartIdx = `Interactions.Count`, Active = true |
| 6 | leaving Climax | 5414-5419 | Number = 0, Active = false, Turns = 0 |

A seventh path rewrites all five around a replay/rebuild (`3548-3553`, `3567-3571`, `3594-3599`) because the replay
loop "returns new state objects that lose … encounter tracking fields" (`3588-3589`).

### A.4 The start detector

* **Called from** `UpdateStateAndDetectEncounterAsync` (`3639`), *after* a **lexical** gate (`3632`) and only for
  non-`System` interactions.
* **Guards:** no inference service (`5684`), no committed theme (`5685`), already active **or** a time-skip leg
  pending (`5687-5689`).
* **Input:** a context window of up to `max(12, ContextWindowSize)` interactions *before* the current one
  (`5696-5705`), and the current text as `InteractionText`.
* **Ask:** one `SemanticEventInferenceService.InferAsync` call, `AllowedEventIds = ["encounter-started"]`, with an
  EventDescription that explicitly excludes flirtation and non-erogenous touch (`5720-5723`).
* **Threshold:** `RolePlayMemory:EncounterStartConfidenceThreshold`, required, `(0,1]`, fail-fast
  (`RolePlayMemoryOptions.cs:60`, `RolePlayMemoryOptionsRegistration.cs:17-21`; value `0.70` in
  `appsettings.json:158`). Until B-171 this was `?? 0.70m` in code (backlog.md:261).
* **Failure modes:** inference throws → warn + debug event + return (`5727-5753`); non-success → warn + return
  (`5755-5769`); no event above threshold → **the keyword fallback** (`5790-5829`).
* **The fallback's condition is a bug shape worth naming:** `CurrentEncounterNumber > 0 && HasExplicitSexualActivityContent`
  (`5799-5800`). `CurrentEncounterNumber` is still non-zero after a boundary (it was `++`d and only reset by leaving
  Climax), so this path is "after a boundary, if the prose is explicit, re-activate the *same* number and move the
  start index forward" — silently, with no confidence and no detection record. It is the B-082 stuck-encounter fix
  (`5792-5798`).

### A.5 The end detector

* **Called** at the end of every turn (deferred to the end of a multi-actor batch so all POVs land in the range,
  `3674-3680`, `1796-1800`).
* **Guards:** not `Reset` (`5874`), service + theme present (`5875-5876`), no skip pending (`5879`),
  `IsEncounterActive` (`5887`), and — only when the adaptive flag is on — the acting character is `IsHavingSex`
  (`5896`, a lexical heuristic).
* **Ask:** one inference call, `AllowedEventIds = ["encounter-completed"]`, description = climax (male orgasm
  required) **or** interruption (`5914`).
* **Gate 1 — confidence** ≥ `EncounterEndConfidenceThreshold` (0.70).
* **Gate 2 — minimum length:** for multi-encounter themes only, `TurnsInCurrentEncounter < minTurns` returns
  (`5985-6003`), where `minTurns` is the *resolved span/turn budget* of the current scene direction
  (`ResolveBeatStyleTurnBudget`, `4115-4121`).
* **Gate 3 — keyword hard-gate on the evidence span** (`6005-6015`): the LLM's quoted evidence must contain one of
  `orgasm|climax|cum|ejaculat|spent|finished|release|creampie|pulse|throb|shudder|collapse|gasp|pant|catch.*breath|
  interrupt|startle|freeze|caught|walk in|separate|hide|slip away|pull out|withdraw` (`274-282`). A keyword path on
  *interaction content* was deliberately removed because it "falsely matched every explicit sexual interaction"
  (`MultiEncounterTimeSkipTests.cs:838-873`).
* **Then** the mutation block (`6020-6067`) and the summary write (§A.7).

### A.6 Participation tracking, two tiers

`CharacterEncounterState` (`AdaptiveScenarioState.cs:360-381`) carries `IsHavingSex` (sync lexical heuristic, set at
`3646`) and `IsHavingSexConfirmed` (async LLM, set by the semantic job at
`SemanticInteractionAnalysisJobHandler.cs:299-320`). It gates the end detector (`5896`), the scene-image participant
resolver (`SceneImageParticipantResolver.cs:163-165`), and the knowledge gate (`IntimateBehavioralTextBuilder`). The
dictionary is **not persisted**; it is rebuilt per turn and cleared at every boundary (`6042`).

### A.7 The memory unit and its job

* **The record** (`DreamGenClone.Domain/RolePlay/EncounterSummaryRecord.cs`): one row **per character per boundary**,
  with `SummaryType ∈ {PhaseMilestone, ArcCompletion, EncounterCompletion}` (`:3-8`), `EncounterNumber`,
  `DetectionEvidence`, `StartInteractionIndex`, `EndInteractionIndex`, `TemplateSummary`, `LlmSummary`,
  `EnrichmentPrompt` (`:40-95`).
* **Written synchronously** at the boundary for every allowed character (`6124-6191`); the allowed set is
  `CharacterSnapshots ∪ {PersonaName} ∪ active scenario cast` (`6124-6140`).
* **The template** is built from the encounter's *interactions text* when present, else the detection evidence, capped
  at 800/240 chars (`EncounterSummaryService.cs:213-242`).
* **The job:** one `EncounterSummaryEnhancement` background job per record, dedupe key
  `enc-summary:{sessionId}:{summaryId}` (`6180-6189`), payload = `{SessionId, CycleIndex, SummaryId, SummaryType}`
  (`EncounterSummaryJobPayload.cs:1-21`). It resolves an LLM, builds an 8-dimension first-person memory prompt
  (`EncounterSummaryJobHandler.cs:319-409`), and persists `LlmSummary` capped by
  `MaxLlmSummaryChars` (default 4000, `RolePlayMemoryOptions.cs:44-53`).
* **The prompt side** (§A.9) then injects the result as "Recent Encounter Memories".

### A.8 Persistence and migration

Six `RolePlayV2AdaptiveStates` columns are pure encounter bookkeeping (`RolePlayStateRepository.cs:1289-1314`), added
one ticket at a time: `CurrentEncounterNumber`, `TurnsInCurrentEncounter`, `CurrentTimeSkipPhase` (+ a `TimeSkipPending`
backfill, `:1269-1272`), `GlobalEncounterCount`, `CurrentEncounterStartInteractionIndex` ("B-059 Issue 1", `:1296-1304`),
`IsEncounterActive` ("`gates per-interaction counter/stamping and re-entry guard`", `:1306-1314`). Five more columns were
added to `RolePlayV2EncounterSummaries` (`SqlitePersistence.cs:1822-1842`: `EncounterNumber`, `DetectionEvidence`,
`StartInteractionIndex`, `EndInteractionIndex`, `EnrichmentPrompt`). Save/load ordinals are hand-numbered (`:434-449`,
`:535-541`, `:739-741`, `:810-822`), so the column order *is* the schema contract.

The clobber problem is solved by a **field-scoped save**: the background semantic job must call
`SaveAdaptiveStateSemanticFieldsAsync` and never the whole row, because the full save "must never touch
pipeline-managed columns … leaving all pipeline fields intact so the foreground engine's phase transitions and turn
counts are never overwritten by a background job" (`SemanticInteractionAnalysisJobHandler.cs:329-336`). That is B-057's
race, and its fix is a second save method.

### A.9 The prompt side: what actually reaches a prompt

| Consumer | Receives | Evidence |
|---|---|---|
| Scene/continuation prompt — `SessionMemorySlot` | only records whose `LlmSummary is not null`; three tiers by `EncounterNumber`; renders `Session Memory: / Character Memories: / Recent Encounter Memories: / Recent Milestones:` | `SessionMemorySlot.cs:47-50, 68-133` |
| Scene/continuation prompt — `InjectSessionMemoryBlock` | the same records but via `ActiveSummary` (**template fallback**) | `RolePlayContinuationService.cs:1429-1490` |
| Knowledge gate | `HasEncounterCompletionForCharacter` flips a behavioural constraint from "has not yet experienced him intimately" to "full perspective + comparison" | `IntimateBehavioralTextBuilder.cs:174-201, 254-269`; `RolePlayContinuationService.cs:2029-2047` |
| Aftermath injector | `ActiveSummary` of the most recent `EncounterCompletion` | `AdaptiveScenarioState.cs:298-303` (comment) |
| Enrichment prompt | encounter number, scene location, the interaction range text, previous summaries — **not** the boundary confidence or evidence | `EncounterSummaryJobHandler.cs:319-409` |
| Engine directives | the *phase* (`CloseScene`/`AdvanceTime`/interlude) produces a prose instruction; the encounter number never appears in it | `1645-1719` |

**The boundary never reaches a prompt as state.** It reaches it as (a) prose directives, (b) memory prose, (c) a
behavioural constraint about what she knows. There is no "encounter number" or "is active" in any prompt; only the
*number appears inside memory text* (`Encounter {summary.EncounterNumber} ({summary.CharacterId})`, `SessionMemorySlot.cs:117`).

### A.10 What the tests pin, and what they only mirror

| Test | Pins | Honest assessment |
|---|---|---|
| `MultiEncounterTimeSkipTests.cs:304-337` `isNewEncounterStart_False_During_AdvanceTime_Retry` / `..._True_When_Phase_Is_None` | the retry predicate | **mirror** — the predicate is re-implemented in the test (`:315-317`), it does not call production code |
| `:380-402` `EncounterLengthGuard_MeasuresFromEncounterStart_NotFromLastBoundary` | the anchor lesson | **mirror** — asserts the hand-written sequence, not `TryDetectEncounterStartAsync` |
| `:611-680` `UniversalEncounter_*` | the counter arithmetic | **mirror** — three tests assert the arithmetic they themselves perform |
| `:838-873` `GlobalEncounterCount_OnlyIncrements_ThroughLLMPath_EvidenceSpan` | that content keywords do not bump the counter | **mirror**, but documents a real removed path |
| `:887-902` | — | the test's own copies of `HasRecentUserInstruction` and `ContainsEncounterCompletionKeywords`, with the comment "must stay in sync with the implementation" |
| `ScenarioInterludeTests.cs:22-61` | `ResolvePromptPhase` (real production method) | **real, direct** |
| `ScenarioInterludeTests.cs:88-203` | the boundary-advance branch | **mirror** (`:90` says "Mirrors the boundary-advance branch") |
| `ScenarioInterludeTests.cs:314-355` | `ScenarioInterlude` survives a DB round-trip | **real, integration** |
| `EncounterSummaryServiceTests.cs:57-126` | template content per summary type | **real** |
| `EncounterSummaryJobHandlerReasoningTests.cs:108+` | the reasoning-aware path and the length cap | **real** (handler, stub client) |
| `EncounterEnrichmentPromptTests.cs:17-66` | the 8 prompt dimensions | **re-typed prompt** — `BuildPromptViaReflection` is a hand copy of the production string; it can pass while production drifts |
| `EncounterEnrichmentPromptTests.cs:69-96` | range indexing ignores excluded interactions | **real** (reflection into `BuildEncounterCompletionPrompt`) |
| `RolePlayMemoryOptionsValidationTests.cs:30-54` | the two thresholds fail fast, naming the key | **real** |

**This is the most transferable single lesson in the file:** six of the tests that "encode the hard-won lessons"
re-implement the logic they guard. The anchor bug and the retry bug are documented in prose by tests that would not
fail if the production code regressed. The design's boundary pass must be pinned against `DramaStepOrchestrator`
(§D.2).

---

## B. Problems the legacy mechanism exposes that the design has not yet accounted for

### B.1 Idempotency — "idempotent" is stated as an adjective, not as a mechanism

**Problem.** If the boundary writer runs more than once for one story moment, the open/close sequence corrupts: two
opens (the second scene has no close), or a close for a scene a retry reopened.

**Legacy.** It has this problem because its detector is *not* a committed step: it runs per interaction, on every
turn, and can re-run after a failure. Its answer is a derived predicate plus a guard, not a key:
`IsEncounterActive || CurrentTimeSkipPhase != None → return` (`:5687-5689`), and the `isNewEncounterStart` shape
(`CurrentEncounterNumber > 0 && TurnsInCurrentEncounter == 0 && phase == None`).

**Pinned by.** `MultiEncounterTimeSkipTests.cs:304-337`, and only as a mirror.

**The design today.** It says the open is "**idempotent**, so a retried step does not open a second" (§A.1 `:64`) and
the S1 pass "writes `scene-open`, **once** (a retried step sees the open scene and does not open a second)" (`:86-87`).
That is a *property*, not a mechanism: nothing in the text says how the pass knows it is a retry, and the step does
not carry that knowledge — **the retry is a new attempt of the same `StepIndex`** (`DramaStepOrchestrator.cs:154-156`,
`NextAttemptAsync:2720-2732`), so "sees the open scene" is only true *if* the previous attempt committed, which it did
not (a failed attempt is journaled as failed and never applied, `:2561-2574`). The two cases are different and the text
conflates them:

| Case | What actually happens | What the pass must do |
|---|---|---|
| attempt 1 **failed** before commit | no `scene-open` exists; attempt 2 re-runs the plan | open **once**, in attempt 2 — the idempotency comes from "there is no open scene", not from memory |
| the commit succeeded but the **projection** lagged | the step is re-projected, not re-committed (`:144-152`) | write **nothing**; the boundary facts came with the commit |
| **contradiction repair** re-renders | same attempt, one commit at the end (`:671-714`) | write once |

**Why the engine is already most of the way there.** Facts are authored in the commit and their ids come from the
step: `CreateFactIdSequence(stepIndex)` returns `f{stepIndex}:{n}` (`:2551-2559`), the commit is a single pure call
(`StateCommitter.Commit`, `:889-890`, appended at `:1168`). So a boundary written at commit **cannot** double-write
for the same step: the second write would reuse the same fact id.

**Smallest fix.** Keep the writer inside `StateCommitter.CommitCore` (the design says so), and add the one thing the
text lacks: **a guard on the fact store** — before writing an open, assert no scene is open *for the pair* (§B.2), and
before writing a close, assert one is. Then add the test that the design does not have: fail an attempt after
planning, retry, and assert exactly one `scene-open` in the committed journal; then drain the projection and assert
still one. This is the direct descendant of `isNewEncounterStart_False_During_AdvanceTime_Retry`, bound to the real
commit path instead of a copy of the predicate.

### B.2 Double start — the rule is stated, the guard predicate is not

**Problem.** The open condition must not fire again while a scene is open. Legacy's start predicate ("this
interaction contains sexual content") is true on every sexual beat, so without a guard every beat is a new encounter.

**Legacy.** `IsEncounterActive` is the guard (`:5687-5689`), and the Climax-entry path has a *second* guard for the
same thing — "only capture when no encounter has started yet (guard prevents clobbering the index)" — with a
`BlockedByGuard` log (`:4757-4774`). Two guards for one invariant is the shape of a bug that was hit twice.

**Pinned by.** No production test; the `B059 … BlockedByGuard` source line is the scar (`:4772`).

**The design today.** "the first intimacy-step for the pair **when no scene is open**" (`:64`) — correct as a rule, but
**the predicate for "no scene is open" is never written**, and it is not free, because the identity is **global** while
the close is **per pair**:

```
# what the pass must evaluate, from the facts it is already reading
sceneOpenFor(a,b) := count(fact('scene-open',  {a,b})) > count(fact('scene-close', {a,b}))
openGuard          := count(fact('scene-open',  {a,b})) == count(fact('scene-close', {a,b}))
closeGuard         := count(fact('scene-open',  {a,b})) == count(fact('scene-close', {a,b})) + 1
```

Two `count()` calls over facts already in state (`CelFunctions.cs:68-72`). Without the pair in the pattern, a
`world.scene.number`-style global check ("is a scene open?") would let pair A's open suppress pair B's, and would make
a close unattributable — which is exactly what `scene-open {a,b,...}` exists to prevent. The design's *facts* are
pair-scoped (`:506-513`); only the *identity* is global (decision 10), and that is a deliberate, documented trade for
the one-pair-per-scene case (`:103-104`).

**Smallest fix.** Write the predicate into §A.1 next to the rule, and use it in the pass instead of an
"is a scene open?" flag. A test: two pairs in one session (a group scene's aftermath), pair A closes and pair B's
scene stays open. Cheap, and it is the only thing that proves the scope is right.

### B.3 Anchor — the design's per-scene count is the correct fix for the legacy bug, and the lesson is why

**Problem (legacy).** "How much has happened in this scene?" measured from the last boundary inherits the idle stretch
before the scene, so a scene that begins later can close on its first beat.

**Legacy.** `TurnsInCurrentEncounter` is zeroed at the **start** (both start paths), with a comment that states the bug
verbatim:

> "Reset the encounter-length counter at the START of the encounter, not only at the boundary that ends one … if it
> were only reset on a boundary it would instead measure 'turns since the previous boundary', so an encounter
> beginning several turns after the last one would immediately satisfy the minimum and close in a single turn."
> — `RolePlayEngineService.cs:5803-5809`, repeated at `:5838-5843`

A second, independent bug in the same block: the counter counted *generated interactions*, and "a single multi-actor
turn satisfies" four of them, "so encounters could never be held across turns"; it now counts **user turns** only
(`:5890-5903`, `:3651-3662`). Two definitions of "length" in one field.

**Pinned by.** `MultiEncounterTimeSkipTests.cs:380-402` (mirror).

**The design today — solved, and for the right reason.** Decision 9 replaces every scene-scoped count with
`count(fact('finish', {scene: world.scene.number}))`, which is anchored by construction: the `scene` arg is stamped
from the scene's own open, so there is no "reset" to get wrong and no "last boundary" to inherit from. The her-finish
first/subsequent ladder (`:266-269`), the intensity formula's escalating/diminishing terms (`:1730-1749`), and the
analyser all read it. **The legacy anchor lesson is the argument for decision 9, not against it.**

Two things the lesson still asks for, and the design does not say:

1. **What "length" means now, and that it is reporting only.** With an evented boundary there is no length *input* —
   which is the correct answer, and it should be written down so nobody reintroduces one: a scene's size is **beats**
   (`ΔStepIndex` between open and close) and **acts** (`intimacy-step`/`finish` facts inside it), derived by the
   analyser, never a CEL input and never a stored counter.
2. **The one anchor that is deliberately *not* scene-scoped, and must stay that way:** the refractory predicate
   `since(fact('finish', {a: other}), none: 9999)` (`:170-171`) is per-pair across scenes — a cooldown does not reset
   because a scene closed. If someone "fixes" that to `scene: world.scene.number`, refractory would reset every scene
   and the two-finishes-in-a-night claim dies. One sentence in the design prevents it.

**Test (the design has no equivalent today):** a two-scene run whose **second** scene's first her-finish takes the
*first*-finish branch (`set`, not `add`) — the exact case the legacy bug produced, expressed in scenes rather than
turns.

### B.4 Boundary quality — an inferred boundary needs a detector; an evented one needs reliable events

**Problem.** If "the scene is over" is inferred from prose, the engine needs a probabilistic detector and its whole
support geometry. If it is declared by an event, the question changes: *are the events real, and is the close
idempotent?*

**Legacy.** It inferred. The inference prompt is the best evidence of how ambiguous the surface is:

> "The mere mention of sex, a sexy comment, building tension, or a brief non-erogenous touch (shoulder, arm, hand, hip,
> waist) is NOT enough — actual sexual contact must have occurred" — `RolePlayEngineService.cs:5722`

**Which of its guards exist only because the boundary was inferred, and whether an evented boundary needs them:**

| Legacy guard / part | Why it exists | Needed now? |
|---|---|---|
| semantic start detector + 0.70 threshold (`:5678-5773`) | decide whether prose crossed from flirtation into sex | **no** — the `intimacy-step` fact is the crossing |
| lexical pre-gate before the LLM call (`:3632`) | don't pay for inference on every interaction | **no** |
| end detector + 0.70 threshold (`:5872-5947`) | decide whether prose says it is over | **no** — the four triggers are facts/state |
| evidence-span keyword hard-gate (`:6005-6015`) | keep the model from asserting an event the text does not show | **no** — a fact is its own evidence |
| `IsCharacterHavingSex(actor)` gate (`:5896`) | don't ask about a character outside the encounter | **no** — the fact names the pair |
| minimum-length turn guard (`:5985-6003`) | an inferred boundary fires early and on vibes | **no** — and with no length input there is nothing to suppress (§B.3) |
| reactivation keyword fallback (`:5790-5829`) | a missed transition would freeze the machine | **no** — if nothing is open, the next intimacy beat opens |
| four-leg time-skip + interlude (`:1576-1765`) | manufacture the non-sexual gap the **start** detector needs to see | **no** — §B.7 |
| `DetectionEvidence` / `LastEncounterEvidenceSpan` (`EncounterSummaryRecord.cs:42-48`) | the boundary left no typed trace, only a quotation | **no** — `scene-close.reason` is typed; the prose is in the journal |
| per-character summary as the only memory (`:6106-6214`) | nothing else recorded that a scene had happened | **no** — the facts are the record |

Read the right column top to bottom: **the entire legacy mechanism except one guard is a cost of inference.** Six
bug-fix tickets, eleven state members, six columns and two services collapse to "write a fact when an event is
committed" once the boundary is evented — which is what decision 10 does.

**The design today.** Evented, with the four triggers at `:64-68` and `:509`. Three of the four are already facts in
the pack (`left`/`moved` ⇒ `not together`; `near-discovery`/`boundary-asserted`/`advance-refused`;
`EndsEncounter` at `Storylet.cs:23`). The fourth — **satiety — is a state, not an event**, and it is where legacy
inference had genuine value: it could end a scene when nothing happened. The design's answer is an authored predicate
(`SceneSatiety.Expr`), which is the right shape; §B.5 is about its contents.

**Where inference was needed for something events cannot give us — the honest list:**

| What inference could do | Why events do not | Our answer |
|---|---|---|
| end a scene when the tension dies with no incident | "spent" is a state; there is nothing to observe | `SceneSatiety.Expr` — **but see §B.5: its default has a dead term** |
| quote the moment it ended, for the aftermath beat | it had no typed trace | the prose is journaled per step; `scene-close.reason` carries the typed why |
| recognise an emotional ending ("she pulls away inside herself") | that is a fact in our model | `boundary-asserted` / `self-reclamation` / `advance-refused` exist; content must commit them (coverage, not mechanism) |

So the residual is **content coverage**, not engine capability: a scene that nothing ends stays open, and that is a
diagnostic (an analyser warning) rather than a reason to reintroduce a detector.

### B.5 Satiety — the predicate is authored as "content", placed in code, and half of it is dead

Three separate defects in one predicate, all visible from the design's own text and the design's own evidence.

**1. It is called content-authored and placed in code.** Decision 10 says "**satiety** — a content-authored state
predicate" (`:37`); §A.1 says "one authored state predicate (`SceneSatiety.Expr`, **beside the engine's constants**)"
(`:71-72`); S1 says "One `SceneSatiety.Expr` **constant** beside `FinishBands`" (`:1261`). Those are three different
provenances. The design has a precedent for exactly this shape — `FinishBands`: one constant set, a vocabulary that
documents it, and a unit test binding the two (§B.6 of the design). Either satiety is that, or it is pack data; it
cannot be "content-authored" and a code constant at once.

**2. Its second conjunct is always true, because his arousal is never written.** The default is

```
agent(wife).affect.arousal <= 20 and agent(other).affect.arousal <= 20
```

and the design's own §A.4 says of the same dimension: *"`agent(other).affect.arousal` is written by **zero**
storylets (verified: 0 hits for `agent(other).affect.arousal` across 145 storylets; the wife's appears in 63)"*
(`:190-192`). So the term is **inert for the whole session**: genesis samples `affect.arousal` once
(`GenesisDraftBuilder.SampleDimensions`, `:423-450`; the dimension is writable by `Genesis` in the pack), and after
that no beat moves it. The predicate is therefore a constant in the second conjunct, and which way it fails depends on
the seed the operator never chose:

| his seeded arousal | what the predicate actually does |
|---|---|
| ≤ 20 | reduces to **her arousal alone** — `and` is transparent, "both spent" is not implemented |
| > 20 | the conjunct is permanently false, so the **arousal clause can never fire** — the scene closes only on oversensitivity or another trigger |

Either way, the design's own argument applies unchanged: *"A gate on a never-written dimension is a guaranteed
ineligibility"* (`:193-194`) — here it is a guaranteed ineligibility *or* a guaranteed transparency, decided by a genesis
draw. S4 plans the first "his state" writes (`:1180-1182`), which is the earliest the term can mean what it says.

**3. "and" vs "and/or".** Decision 10 says the predicate is a *content-authored* thing; §A.1's default joins the two
arousal terms with `and`, and decision 10's prose says "both below an authored arousal floor and/or her oversensitivity
above an authored ceiling". The `and` is the safe reading (spent is conjunctive); the `and/or` is not, and with an
inert male term an `or` is worse still: `agent(other).affect.arousal <= 20 or <her term>` is **true on the first step
of every scene** whenever his seed is ≤ 20, so the scene would close as soon as it opened.

**Legacy comparison.** Legacy's end description required the **male** to orgasm ("the female orgasming alone does NOT
end the encounter; the male must reach ejaculation", `:5914`) — it was careful about exactly the asymmetry the default
currently gets wrong.

**Smallest fix, before S1.** Write the predicate once, in the pack, and state which terms are live at which stage:

```
# SceneSatiety — authored (pack), evaluated by the engine boundary pass
# S1-S3: the her-side predicate alone, because agent(other).affect.arousal has no writer until S4
agent(wife).affect.arousal <= 20 or agent(wife).affect.oversensitivity >= 75

# S4, once his-state writes land: the intended "both spent" clause, scoped to the arousal term only
(agent(wife).affect.arousal <= 20 and agent(other).affect.arousal <= 20)
or agent(wife).affect.oversensitivity >= 75
```

and pin it with the test pattern the design already uses for `FinishBands`: the documented value equals the
evaluated constant, and a step at (wife arousal 25, oversensitivity 0) does not close while a step at (20, 0) does.
One test also kills the dead-term class: assert that every dimension the predicate reads has at least one writer in
the pack (the design already computes such reachability for the finish family).

### B.6 The closed scene keeps nothing — decide that, do not default into it

**Problem.** A scene boundary that keeps nothing means the engine can say a scene ended but not what happened in it.
Legacy treats the encounter as the unit of memory in four linked places.

**Legacy.** `EncounterSummaryRecord` per character per boundary → template + async LLM enrichment → injected as
"Recent Encounter Memories" → and used as a **knowledge gate** (pre-encounter she cannot describe his body;
post-encounter she compares him to her husband: `IntimateBehavioralTextBuilder.cs:174-201, 254-269`). The memory is a
real behavioural input, not decoration.

**Cost, measured in the legacy's own tickets.** One enrichment call per character per boundary, asynchronous, so
timing decides whether the next prompt sees it:

> "The enrichment job is async — it may complete AFTER the next turn's prompt is built … **Status: Won't fix — by
> design**" — `specs/028-encounter-start-detection/fix-plan.md:101-109`

plus the 4000-char cap that exists because a 35K reasoning dump "ballooned the Recent Encounter Memories slot to 81K
chars" and the prompt to 149K (`RolePlayMemoryOptions.cs:44-53`), plus four contamination findings in one session
(`debug-findings-5902dc74.md:60-107, 169-186`).

**The design today.** Facts are the memory, and prose memory is thin by construction: the writer sees the previous
step's scene + close (`DramaStepOrchestrator.cs:1499-1527`) and a history window of `{steps: 12, hours: 6}`
(`timeframe.campground.md`; `ViewBuilder.cs:306-340`). There is no summary mechanism and the design proposes none —
correctly, for this sub-system: everything it must remember is a fact (`first-finish`, the per-scene finish count,
`arc.affair`'s `count(intimacy-step) >= 3`).

**Is it a gap?** Not for the finish sub-system, and the answer does not depend on time. What the scene boundary now
leaves behind is: **two facts, a reason, and the `scene` stamp on every finish inside it** — and that is *more* than
legacy's identity (which left an index range that needed resetting). The one thing it does not leave is prose recall,
and the design's honest position is that prose recall is not this sub-system's job.

**Smallest fix.** Say it in the design as a decision (three lines, §D.2 change 3), so the next reviewer does not
"complete" it by adding a summary job. If a prose memory is ever wanted, it is an artifact generated on request or in
a maintenance pass — never on the step path, never a gate.

### B.7 The time-skip machine exists to serve the inferred detector

**Problem.** Legacy's time-skip machine has four legs. Why? Because its start detector only fires on a **non-sexual →
sexual transition** — the state machine's own comment says it outright:

> "the semantic 'encounter-started' detector only fires on a non-sexual→sexual TRANSITION. After an encounter boundary
> … if the model continues with explicit sexual content instead of a non-sexual gap, the detector correctly reports
> 'no transition' — but the state machine would then freeze (no new start → no boundary → no aftermath). Re-activate
> the encounter via the explicit keyword heuristic in that specific post-boundary case." — `RolePlayEngineService.cs:5792-5798`

So the interlude is not a narrative feature; it is **a manufactured non-sexual gap so the detector can see a
transition.** Four bugs came with it: both directives firing in one turn (`debug-findings-5902dc74.md:9-22`), the
aftermath firing three interactions late (`:25-39`), the interlude skipped when the user was steering
(`RolePlayEngineService.cs:1616-1634`), and the state needing synchronous persistence between legs (B-057).

**The design today.** There is no transition to detect: a `scene-open` fires on the first intimacy-step after a close,
because "no scene is open" is a fact, not a transition. **The interlude therefore has no purpose** — there is no gap to
manufacture and nothing to re-arm. What remains is not temporal but structural: *what closes a scene when nobody
leaves and no interruption lands?* Content satiety (§B.5) or an explicit end. If neither fires, the scene stays open,
and that is a coverage problem with a diagnostic — not a reason to bring the machine back.

### B.8 The identity is the right shape, but its plumbing is six sites, not two

**Problem.** A scene identity that content reads must be *readable* and must *survive replay*. Legacy's identity was an
index into a mutable list; it needed four columns and two restore paths (§C.3). The design replaces it with
`world.scene.number` — the right idea — but the design names two of the six places it must exist.

**What the design names** (§B.1.1 `:429-442`): a `DimensionDefinition` payload, and "one line in
`DimensionRegistry.Resolve` under the existing `world` root (`path is "scene.number"`)".

**What the code actually requires** (verified in the tree):

| # | Site | Why it is required | Named in the design? |
|---|---|---|---|
| 1 | `content/drama/DimensionDefinition/*` | the payload; `DimensionOwner.World` exists (`PayloadEnums.cs:10`) and `writableBy: []` is legal (the validator requires the field, not a non-empty list, `PayloadSchemaValidator.cs:208-209`) | **yes** |
| 2 | `DimensionRegistry.Resolve` | otherwise V-001 rejects the path: `"world" => path is "clock.minute" or "clock.hour" or "clock.day"` (`DimensionRegistry.cs:74`) | **yes** |
| 3 | `DramaState` | there is no field to hold it: the state has `WorldClock Clock` only (`DramaState.cs:35`), and `WorldClock` is `{ Minute }` (`:4`) | no |
| 4 | `ICelState` + `StateCelView` | the evaluator reads through the view; `StateCelView` exposes `ClockMinute` only (`:47`) | no |
| 5 | `CelEvaluator.EvaluateWorld` | **it is a separate hardcoded switch** that throws for any path but the clock: `_ => throw RuntimeError($"unknown world path '{path.DottedPath}'.")` (`CelEvaluator.cs:434-443`) | no |
| 6 | `StateCommitter.Compose` | the delta applier's `switch (path.Root)` has cases for agent/dyad/couple/reason and `default: throw RuntimeError($"delta path '{update.Path}' has no committer for root '{path.Root}'.")` (`StateCommitter.cs:606-676`) | no |

Sites 3-6 are the difference between "the content has a number" and "the content reads a number that replay
reproduces". Site 5 is the one that bites first: the registry change makes the path *valid*, and the evaluator then
throws at evaluation — a runtime error inside a precondition, which the design itself notes the selector does not
catch (`:367-370`).

**Smallest fix — the cheaper identity is a derived one.** The number does not have to be stored:
`world.scene.number := count(fact('scene-open'))` at evaluation time. That needs sites 2 and 5 only (and site 4 if the
count is not readable from the view), has no state, no delta, no replay question, and is exactly as much an identity as
the stored version — a scene's number *is* how many scenes have opened. It also cannot desynchronise, which is the
design's own stated reason for preferring an identity over a reset counter (`:78-80`). If the stored form is kept
instead, sites 3-6 must be in S1's file list, and the S1 "Scene identity" test must include a **replay** of a session
with two scenes (the current test says "replaying a step does not open a second scene", which is a different
assertion).

### B.9 A finish committed with no open scene is undefined

**Problem.** `finish` is `Observable` and extraction-reachable; the design's extraction rules stop it from guessing
`place`/`act`/`register`/`scene` (`:460-463`), but nothing stops an extracted `finish` in a step with **no open
scene** (a prose finish after the pair separated, or a first beat that the ladder did not open). The boundary pass
stamps "the current `scene` number" (`:87-88`) — and there is none.

**Legacy.** It had the same shape: the reactivation fallback (`:5799-5811`) could re-enter an encounter without a
start detection, so the "start" and the first sexual content were not the same moment, and the start index had to be
corrected twice (B-059 Issue 1, `BlockedByGuard`).

**Two concrete holes, both cheap to close:**
1. **stamp value when no scene is open** — `0` (and the analyser reports "finish outside a scene" as a deviation), or
   the pass opens a scene for a finish too. Pick one; a **null/0 stamp read by `count(fact('finish', {scene: 0}))`
   would silently count every orphan finish as scene zero.**
2. **a step that both opens and finishes** — the pass's internal order is load-bearing: increment `world.scene.number`
   and write `scene-open` **before** stamping `scene` on the step's finishes (`:86-88` says (iii) then (iv); make it
   normative and test it). A step that commits an `intimacy-step` and a `finish` together is legal content (a finish
   on the opening rung), and the stamp must be the new number, not the previous one.

**Smallest fix.** One sentence for the stamp, one ordering sentence, and two assertions in the S1 identity test.

### B.10 Visible failure — credited, with one addition

Legacy's decline paths are logs (`:5727-5769, 5999-6014`), and its two explanatory fields are `[JsonIgnore]` (`:191,
:195`), so after a reload the panel cannot explain yesterday's session. **The design is already better:** it puts a
typed `reason` on the close (`:509`) and the commit journals every fact with provenance, step and clock
(`StateCommitter.cs:36-56`). The one addition worth making: the analyser must print a scene section for **every** run,
not just runs with finishes, and it must name the reason — otherwise a scene that ends by separation and a scene that
never ended look the same in a transcript.

### B.11 Legacy problems the design already avoids (recorded so they are not re-imported)

| Legacy problem | Why the design does not have it | Evidence |
|---|---|---|
| An encounter is "active" before any sexual content (AdvanceTime → None re-arms at the instruction turn, so the encounter includes the non-sexual opening; the end detector cannot fire until a sexual keyword appears) | the open is the intimacy fact committed by the step itself | `RolePlayEngineService.cs:1710-1712`, `:5896` |
| A threshold in code with a hidden default (`?? 0.70m`) | no threshold at all — the boundary is evented | backlog.md:261 (B-171) |
| A boundary that only *suggests* closure via a prose directive, so length is not controlled (2–10 turns) | the close is a committed fact; the engine can suppress eligibility on it | backlog.md:136 (B-085); `RolePlayEngineService.cs:1645-1719` |
| Two memory renderers with different filters (`LlmSummary != null` vs `ActiveSummary`) | one fact store | `SessionMemorySlot.cs:47-50` vs `RolePlayContinuationService.cs:1467-1490` |
| A counter that gates an outcome (the 0.70 single-event gate) | facts and state only | backlog.md:265 (B-175: "the baseline NOT to repeat") |
| A session-wide scene-ness (`CharacterEncounterStates.Clear()` at every boundary) | the facts are pair-scoped (only the identity is global) | `RolePlayEngineService.cs:6042`; design `:506-513` |

### B.12 The table the operator asked for

| # | Problem | Legacy solution (file:line) | Test that pins it | The design today | Smallest fix |
|---|---|---|---|---|---|
| 1 | Retried step opens/closes twice | re-entry guard `RolePlayEngineService.cs:5687-5689`; `isNewEncounterStart` predicate | `MultiEncounterTimeSkipTests.cs:304-337` (mirror) | "idempotent" stated as a property (`:64`) | guard on the fact store + a test that fails an attempt, retries, drains, and counts one `scene-open` (§D.2 change 2) |
| 2 | Second start while open | `IsEncounterActive`; `BlockedByGuard` at Climax entry `:5687-5689, 4772` | none (log line only) | rule stated; **guard predicate unstated**; close is per pair, identity global | `count(open) == count(close)` for the pair before an open; two-pair test (§D.2 change 1) |
| 3 | Anchor / scene-scoped numbers | reset at start `:5803-5809, 5838-5843`; user-turn redefinition `:3651-3662` | `MultiEncounterTimeSkipTests.cs:380-402` (mirror) | **solved by decision 9**; no length input remains | write down that length is reporting only, and that refractory stays per-pair across scenes; two-scene first-finish test |
| 4 | Boundary quality | semantic detector + 0.70 + keyword gate + minimum length + reactivation `:5678-6003` | none possible (B-059/B-082/B-085) | evented, four triggers, engine-written | no detector; content coverage for a scene nothing ends; analyser warning (§D.2 change 3) |
| 5 | Satiety | collapsed into the inferred "completed"; required the **male** to orgasm (`:5914`) | none | `SceneSatiety.Expr` — code constant called content-authored, male term inert (no writer after genesis), `and`/`and/or` | author it in the pack, drop the male term until S4 writes his arousal, one dimension-writer reachability test (§D.2 change 3) |
| 6 | Scene identity plumbing | index persisted, reset, restored in two places `:5837, 6067, 3548-3599` | handler-only | 6 code sites needed, 2 named | derive `world.scene.number` from `count(fact('scene-open'))` (2 sites) or list all 6 (§D.2 change 1) |
| 7 | Finish with no open scene | reactivation path + start-index correction `:5799-5811, 4761-4774` | none | undefined | stamp `0` and report the orphan; state the open-before-stamp order (§D.2 change 2) |
| 8 | Scene as memory unit | summary + job + prompt + knowledge gate `EncounterSummaryRecord.cs`, `EncounterSummaryJobHandler.cs:319-409` | `EncounterSummaryServiceTests`, `…ReasoningTests` | nothing: a closed scene keeps its facts | decide it (three lines), then a panel artifact at most (trigger §D.3) |
| 9 | Interludes | four legs built to manufacture a non-sexual gap for the start detector `:1576-1765, 5792-5798` | `ScenarioInterludeTests.cs` | no skip mechanism, no transition to detect | nothing — the machine has no purpose |
| 10 | Two formulas, one number | `Global+1` ×2, `++`, `0` `:5834, 5404, 6027, 5416` | mirrors only | one identity, one writer | do not let the identity double as a count (§C.2) |
| 11 | Index into a filtered list | two conventions in the tree `:6143-6148` vs `:323-328` | handler only | not applicable | record as a non-goal (§C.4) |
| 12 | Silent failure | log-only paths; results lost on reload | panel only | `reason` on the close | analyser prints a scene section every run (§B.10) |

---

## C. What not to do

### C.1 Do not infer the boundary — and the one place inference had real value

The decision removes the inference rather than out-arguing it, which is the strongest form. The legacy record:

* **One inference call per turn while active, plus one per turn with sexual keywords** (`:3639`, `:3679`).
* **Two required thresholds**, no code default, validated at startup with `.ValidateOnStart()` and a message naming
  the key (`RolePlayMemoryOptionsRegistration.cs:15-22`; `RolePlayMemoryOptionsValidationTests.cs:30-54`).
* **A fallback path** that re-activates an encounter on explicit keywords with no detection at all (`:5799-5811`).
* **Failure modes that are logs** (`:5727-5769, 5999-6014`).
* **A recorded decision not to repeat it:** "The current `encounter-completed` 0.70 single-event gate is the baseline
  NOT to repeat" (backlog.md:265, B-175), written before this design existed.
* **It did not achieve control anyway:** 2–10 turns per encounter, uncontrolled (backlog.md:136).
* **Determinism forbids it outright:** "Domain code is pure: no I/O, no wall clock, no ambient randomness … Replay =
  deterministic layers re-run over the journal" (`ARCHITECTURE-V2.md:170`).

**The one place inference had real value, reported honestly:** *ending a scene when the tension dies with no
incident.* "Spent" is a state, not an event, and a purely evented boundary has nothing to observe. The design's answer
is `SceneSatiety.Expr` — the right shape — but the predicate must actually be alive (§B.5) or the design has replaced an
inference with a constant that fires on the wrong thing. Everything else the inference bought is either a fact the
pack already commits or a quotation already in the journal.

### C.2 Do not let one number be two things

The `B058`/`B059` guard logs in the source are scar tissue:

| Ticket | What it was | Evidence |
|---|---|---|
| B-057 | time-skip state race; needed synchronous persistence and a field-scoped save method | backlog.md:208; `SemanticInteractionAnalysisJobHandler.cs:329-336` |
| B-058 | per-encounter memory + interaction ranges; five columns added to the summaries table | backlog.md:209; `SqlitePersistence.cs:1822-1842` |
| B-059 | semantic start; start index not persisting; start index reset after boundary; `IsEncounterActive` added | backlog.md:210; `RolePlayStateRepository.cs:1296-1314` |
| B-082 | stuck encounter → the explicit-keyword reactivation fallback | `RolePlayEngineService.cs:5792-5829` |
| debug-088 | the length counter counted interactions, not user turns, so the minimum never held | `:5989-6003` |
| B-171 | two thresholds with hidden `?? 0.70m` defaults | backlog.md:261 |

Six releases of maintenance for one boolean. The mechanism that generated them: four index fields, two numbers, one
turn counter, one boolean, one phase enum — eleven members whose only job is "is a scene open and whose is it".

**The rule to write down:** the fact store is the only accumulator. A number may be **rendered** from it; it must not
be **stored** beside it. `count(fact('scene-open', {a,b}))` is both the ordinal and (via open vs close) the state —
one source, no invariant to maintain. If `world.scene.number` is stored, it is the *second* source and inherits the
legacy class (two writers, a replay path, a migration) — which is why §B.8 recommends deriving it.

### C.3 Do not add a migration to fix bookkeeping

The B-059 migration exists because a runtime-only field was `[JsonIgnore]`d and then had to survive a reload:

> "B-059 Issue 1: `CurrentEncounterStartInteractionIndex` — tracks where the current encounter began (interaction list
> index). **Persisted so HydrateV2State can restore it across session reloads and the background semantic job doesn't
> clobber it.**" — `RolePlayStateRepository.cs:1296-1299`

and B-058's plan had explicitly made it runtime-only: "A runtime-only field … (with `[JsonIgnore]` to avoid DB
persistence)" (`B-058-encounter-memory-knowledge-gating.md:116`). Two decisions, one field, four columns of debt
(plus a deprecated `TimeSkipPending` still written as `0` on every save, `:537`). The summary table needed five more
columns for the same reason (`SqlitePersistence.cs:1822-1842`).

**The rule to write down:** the scene's identity is a fact (or is derived from facts), so it needs no column and no
restore path. The moment it is a stored field, it needs a delta case, a replay path and a snapshot invariant — the
legacy class of debt in a new file.

### C.4 An index into a mutable list is a bug waiting for a filter

**Legacy — and the bug is in the tree today.** The engine builds the per-character template text by filtering *first*:

```csharp
session.Interactions.Where(x => !x.IsExcluded).Skip(startInteractionIndex).Take(rangeCount)   // :6143-6148
```

while `startInteractionIndex` was recorded against the **unfiltered** list (`:5837`). The job handler does the opposite
and is correct:

```csharp
session.Interactions.Skip(record.StartInteractionIndex).Take(rangeCount).Where(x => !x.IsExcluded)  // :323-328
```

The off-by-N was diagnosed once — "`BuildEncounterCompletionPrompt` selects interactions from the full session list"
(`debug-findings-5902dc74.md:169-186`) — the convention was never reconciled, and the test that "pins" it
(`EncounterEnrichmentPromptTests.cs:69-96`) pins only the handler.

**The design today.** Not applicable by construction: a fact carries its own identity and `StepIndex`, and a check
against the journal is a range query, not a position in a filtered view. **The lesson is to keep it that way:** no
boundary state is an index into a list the engine filters. Write the non-goal sentence.

### C.5 Do not test a mirror of the logic

Six of the legacy tests that "encode the hard-won lessons" re-implement the code under test and assert the
re-implementation (§A.10). The anchor lesson, the retry lesson and the minimum-length lesson have no production-bound
test at all, which is how the same class of bug survived four tickets. A test that says "must stay in sync with the
implementation" (`MultiEncounterTimeSkipTests.cs:887-889`) is a comment, not a guard.

**The rule to write down:** every boundary assertion drives `DramaStepOrchestrator` through `DramaStepHarness` and
reads the committed facts — never two local variables and arithmetic. The design's S1 verification (`:1285-1287`) is
close ("a session with two scenes commits `scene-open` twice…"); it needs the *retry* and *replay* halves to be a
guard rather than a sentence.

### C.6 Do not write bookkeeping nobody reads

Three interaction stamps and one state field are write-only in the legacy tree: `WasEncounterStart` (`:5811, 5845`; no
reader), `EncounterNumberAtCreation` (`:3666`; no reader outside tests), `InteractionIndexInEncounter` (`:3669`; no
reader outside tests), `LastEncounterEndInteractionIndex` (written `:6046`, read once `:6053`, never cleared),
`EncounterDetectionResult.PromptSystem/PromptUser/RawResponse` (panel only) and `LastEncounterEvidenceSpan` (field
removed, column kept).

**The rule to write down:** a new fact/field is added with its reader named in the same commit; "the panel might want
it" is not a reader. The design's `scene` arg passes this test (the ladder, the intensity formula and the analyser
read it); `world.scene.number` currently has only the panel and the analyser until the ladder uses it.

---

## D. Recommendation

### D.1 One line per lesson

| # | Lesson | Call |
|---|---|---|
| 1 | Idempotency | **adopt the property; pin it** with a failed-attempt → retry → drain test bound to the commit (§D.2 change 2) |
| 2 | Double-start guard | **adopt**, pair-scoped, as a fact-count predicate written next to the rule (§D.2 change 1) |
| 3 | Anchor | **adopt decision 9 as the answer**; write down that length is reporting only and refractory stays per-pair (§B.3) |
| 4 | Boundary quality | **evented is right**; no detector, no threshold, no fallback; content coverage for a scene nothing ends (§C.1) |
| 5 | Satiety | **fix before S1**: pack-authored, no dead male term until S4, one value, one test (§D.2 change 3) |
| 6 | Identity plumbing | **derive it** (`count(fact('scene-open'))`) — 2 sites instead of 6, replay-free (§D.2 change 1) |
| 7 | Finish with no open scene | **define the stamp** (0 + analyser deviation) and the open-before-stamp order (§D.2 change 2) |
| 8 | Memory unit | **decide "nothing"**, in writing (§D.2 change 3); a prose memory is an artifact, never a gate (§D.3) |
| 9 | Interludes | **avoid**: the machine has no purpose without the detector (§B.7) |
| 10 | One accumulator | **avoid a stored counter**; the fact store is the accumulator (§C.2) |
| 11 | Index into a filtered list | **avoid**: write the non-goal sentence (§C.4) |
| 12 | Visible failure | **adopt**: the `reason` is already there; the analyser prints a scene section every run (§B.10) |

### D.2 The three changes before S1

**Change 1 — scene identity: derive it, and write the guard predicate.**

Decision 10's identity is the right idea and the design is one decision away from the cheaper implementation. **Field:**
`world.scene.number` as a *derived* world value — `count(fact('scene-open'))` evaluated at read time — not a stored
state field. That keeps `DimensionRegistry.Resolve` and `CelEvaluator.EvaluateWorld` as the only two sites (plus
`StateCelView` if the view must expose it), removes the `DramaState` field, the delta case and the replay question, and
is exactly as much an identity (a scene's number *is* how many scenes have opened). If the operator prefers the stored
form, the S1 file list must name all six sites in §B.8 and the identity test must include a **replay**.

**Guard (the predicate the design does not write):** with the facts already pair-scoped, the pass evaluates

```
sceneOpenFor(a,b) := count(fact('scene-open', {a,b})) >  count(fact('scene-close', {a,b}))
open  only if      count(fact('scene-open', {a,b})) == count(fact('scene-close', {a,b}))
close only if      count(fact('scene-open', {a,b})) == count(fact('scene-close', {a,b})) + 1
```

**Test:** a two-pair session — pair A closes, pair B's scene stays open and keeps counting; plus the alternation
invariant `count(open) - count(close) ∈ {0,1}` per pair at every step. This is the anti-legacy test: a session-wide
flag or counter fails it, and a double open fails it.

**Change 2 — one writer, one guard, two edge cases, one test.**

The writer stays where the design puts it (`StateCommitter.CommitCore`, after effects, `:82-90`). What the text lacks is
the *mechanism* of "once" and the two cases it creates:

* **the guard is the fact store**, not a memory: no open exists for the pair (§change 1), and a close requires an open;
* **retry is a new attempt of the same `StepIndex`** (`DramaStepOrchestrator.cs:154-156`) whose failed predecessor
  committed nothing (`:2561-2574`), so "once" comes from the guard, and the fact id `f{step}:{n}` (`:2551-2559`) makes
  a re-commit of the same step collide rather than duplicate;
* **edge case 1 — a finish with no open scene** (extraction-reachable): stamp `scene: 0` and have the analyser report it
  as a deviation; do not silently count it into a scene;
* **edge case 2 — a step that both opens and finishes**: increment and write `scene-open` **before** stamping, and make
  that order normative.

**Test:** fail an attempt after planning, retry → exactly one `scene-open`; drain the projection → still one; then the
same for a step that opens and finishes, asserting the finish carries the **new** number. This is
`isNewEncounterStart_False_During_AdvanceTime_Retry` and the B-082 reactivation, bound to the real commit path.

**Change 3 — decide what a closed scene leaves behind, and make the satiety predicate real.**

Three decisions, each one line in the design plus one assertion:

1. **Nothing but its facts.** A closed scene leaves `scene-open`/`scene-close` with `reason` and the `scene` stamp on
   every finish inside it. No summary, no reset, no counter. If that is the decision, say it — the current silence
   will be "completed" by a future summary job (§B.6).
2. **Satiety is one authored predicate with live terms only.** Put it in the pack (the `FinishBands` pattern: one
   value, one vocabulary line, one test binding them), drop `agent(other).affect.arousal` until S4 writes it (it is 0
   on every agent today, so the term is vacuously true — §B.5), and resolve `and` vs `and/or` in favour of the
   conjunctive reading.
3. **Length is reporting, not an input.** State that no engine decision and no CEL predicate reads a scene's length or
   beat count; the analyser reports beats and acts per scene from the journal.

**Test (the anchor test, no clock involved):** a two-scene run whose **second** scene's first her-finish takes the
*first*-finish branch (`set`, not `add`) — the legacy anchor bug expressed in scenes; and a step at (wife arousal 25,
oversensitivity 0) does not close while (20, 0) does, plus a reachability assertion that every dimension the satiety
predicate reads has at least one writer in the pack.

### D.3 Later, with triggers

* **Per-scene memory:** adopt only if a measured session shows role/state inconsistency that facts cannot explain
  *after* the 12-step history window. Shape: a panel artifact, or a `scene-summary` fact written by a maintenance
  pass — never a job on the step path, never a gate.
* **A scene that will not end:** the diagnostic (an analyser warning when a scene exceeds N beats) is the first
  response; the second is content coverage (a satiety/aftermath beat family). A timer is not the response, and neither
  is a detector.
* **`encounter-completed`:** decision 8 folds it (and `orgasm`, `cum-on-face`, `sexual-release`, `wife-orgasm`) into the
  `finish` fact's args and "never commits them" (`:35`, `:1262-1264`). That fact type carries an effect —
  `add(agent(a).sex.libido, 1)` (`content/drama/FactType/encounter-completed.md`) — so folding it must carry the effect
  onto the finish (or the alias mapping must apply it), otherwise a stat delta silently disappears. This is the
  two-sources-of-truth defect at the content layer.
* **Pair scope in the panel and analyser:** the facts are pair-scoped, so the Director panel's scene line must name
  the pair, not the session.

---

## E. Open questions for the operator (five, and only where the reference does not settle it)

1. **Is `SceneSatiety.Expr` pack data or a code constant?** Decision 10 says "content-authored", §A.1 puts it "beside
   the engine's constants", S1 says "one constant beside `FinishBands`". The `FinishBands` precedent (one value + a
   vocabulary + a test binding them) settles the shape; the question is only whether an operator can change satiety
   without a code release.
2. **Until S4 writes `agent(other).affect.arousal`, is satiety her-terms-only?** As written the male term is inert (his
   arousal is sampled once at genesis and no beat moves it, 0 storylet hits), so the predicate either reduces to her
   arousal (seed ≤ 20) or can never fire on the arousal clause (seed > 20). Read as intended (both spent), the term
   must wait for S4; read as written, the operator's result depends on a genesis draw. Which?
3. **Does the boundary gate selection, or only record?** Legacy never gated the intimacy content on the encounter
   state; it injected a prose directive and let the model close the scene (length stayed uncontrolled, B-085). If the
   close suppresses the intimacy family, the boundary becomes load-bearing in a way the reference has no experience
   of — a wrong close ends the scene mechanically, not narratively.
4. **What may a closed scene leave behind?** Recommended: its facts and nothing else (§D.2 change 3). If you want "she
   remembers last night" in prose, say so now, because that is a new mechanism with a model call per character per
   boundary — and legacy's version of it is the cautionary tale (§C.3).
5. **Separation-and-return: one scene or two?** The rule "closes when the pair are no longer together" makes a step
   into the next room and back **two scenes**. Legacy had no pause concept (and was session-wide). Is two-scenes the
   intent, or should a close require more than the separation itself (a pause)?

---

## Appendix — evidence index

| Claim | Evidence |
|---|---|
| the design's evented boundary, its four triggers, its reasons, its engine-only writer | `FINISH-SYSTEM-DESIGN.md:37, 50-104, 506-513, 1258-1261` |
| the design's identity `world.scene.number` and its two named sites | `FINISH-SYSTEM-DESIGN.md:429-442` |
| per-scene counting replaces the session count | `FINISH-SYSTEM-DESIGN.md:98-101, 266-269, 1730-1749`; decision 9 `:36` |
| the satiety default and its `and` | `FINISH-SYSTEM-DESIGN.md:70-73` |
| his arousal is written by zero storylets | `FINISH-SYSTEM-DESIGN.md:190-194` (its own verified count) |
| `encounter-sated` is analytics only; the satiety close is `scene-close` | `FINISH-SYSTEM-DESIGN.md:503-504` |
| `encounter-completed` carries `add(libido,1)` and no storylet writes it | `content/drama/FactType/encounter-completed.md` |
| encounter state: 11 members, 6 persisted columns, 2 detection results non-durable | `AdaptiveScenarioState.cs:138-326`; `RolePlayStateRepository.cs:1245-1314` |
| three start paths, one clear path, one re-arm path | `RolePlayEngineService.cs:4754-4775, 5402-5407, 5414-5419, 5678-5870, 1706-1712` |
| the start detector's guards and threshold | `:5684-5694`; `RolePlayMemoryOptions.cs:60`; `RolePlayMemoryOptionsRegistration.cs:17-21` |
| the lexically-gated call site | `:3632, 3639` |
| the reactivation fallback and the "transition" comment | `:5790-5829`, `:5792-5798` |
| the end detector's three gates | `:5874-5904, 5985-6015` |
| the boundary mutation block and the start-index reset | `:6020-6067` |
| the summary record, template, job, dedupe key | `EncounterSummaryRecord.cs:3-95`; `EncounterSummaryService.cs:136-242`; `EncounterSummaryJobHandler.cs:67-160, 319-479`; `:6171-6191` |
| memory reaches the prompt as three tiers, LLM-only | `SessionMemorySlot.cs:47-50, 68-133` |
| memory also reaches the prompt with a template fallback | `RolePlayContinuationService.cs:1429-1490` |
| memory gates what she knows about him | `IntimateBehavioralTextBuilder.cs:174-201, 254-269`; `RolePlayContinuationService.cs:2029-2047` |
| the encounter number and detection results reach no prompt | no prompt file contains `IsEncounterActive`/`TurnsInCurrentEncounter` (grep over `Prompts/`) |
| the six bug-fix tickets | `backlog.md:208-210, 222, 261`; `debug-findings-5902dc74.md:9-39`; `:5989-6003` |
| "the 0.70 single-event gate is the baseline NOT to repeat" | `backlog.md:265` |
| scene length was never controlled | `backlog.md:136` |
| legacy required the male to finish to end an encounter | `RolePlayEngineService.cs:5914` |
| the anchor bug and its fix (comment in source) | `RolePlayEngineService.cs:5803-5809, 5838-5843` |
| the anchor test (mirror) | `MultiEncounterTimeSkipTests.cs:380-402` |
| the retry test (mirror) | `:304-337` |
| the index-convention disagreement in the tree | `:6143-6148` vs `EncounterSummaryJobHandler.cs:323-328` |
| `[JsonIgnore]` → later persisted (B-059 Issue 1) | `AdaptiveScenarioState.cs:191-195`; `RolePlayStateRepository.cs:1296-1304`; `B-058-…md:116` |
| the field-scoped save that fixes the race | `SemanticInteractionAnalysisJobHandler.cs:329-336` |
| the reasoning dump that ballooned the prompt | `RolePlayMemoryOptions.cs:44-53`; `debug-findings-5902dc74.md:60-75` |
| async memory timing "Won't fix — by design" | `fix-plan.md:101-109` |
| prose memory is one previous step + a 12-step/6-hour window | `DramaStepOrchestrator.cs:1499-1527`; `ViewBuilder.cs:306-340` |
| facts carry `StepIndex`; fact ids are `f{step}:{n}` | `DramaState.cs:19-25`; `DramaStepOrchestrator.cs:2551-2559` |
| engine-authored facts at commit (milestones) | `StateCommitter.cs:407-430` |
| one commit per attempt; failures are journaled and not applied | `:889-890, 1168`; `:2561-2574` |
| `world.scene.number` is not resolvable today | `DimensionRegistry.cs:74` |
| `world.scene.number` would throw at evaluation | `CelEvaluator.cs:434-443` |
| a world delta has no committer (replay) | `StateCommitter.cs:606-676` |
| `DramaState` has no scene field | `DramaState.cs:4, 35` |
| `StateCelView` exposes only `ClockMinute` | `StateCelView.cs:47` |
| `DimensionOwner.World` exists; empty `writableBy` is legal | `PayloadEnums.cs:4-12`; `PayloadSchemaValidator.cs:208-209` |
| `count`/`since` CEL semantics | `CelFunctions.cs:68-92` |
| `EndsEncounter` is declared and read by nothing | `Storylet.cs:23`; repo grep = 1 hit |
| presence / interruption / refusal facts exist in the pack | `content/drama/FactType/{left,moved,near-discovery,boundary-asserted,advance-refused}.md` |
| `EndsEncounter` was already recommended to be wired | `FINISH-VOCABULARY-FIT.md:893` |
| Drama paths must have zero fallbacks | `DreamGenClone.Tests/Architecture/RolePlayNoFallbackGuardTests.cs:20-31`; `FallbackScanner.cs:34-123` |
