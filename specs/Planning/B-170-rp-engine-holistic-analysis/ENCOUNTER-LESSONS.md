# ENCOUNTER LESSONS — what the legacy encounter mechanism solved, what it cost, and what the Drama scene boundary must take from it

**Status:** read-only analysis, 2026-11-19. No product code, content, pack file or `FINISH-SYSTEM-DESIGN.md` was
changed; this file is the only write.
**Question (operator, verbatim intent):** the legacy code already implements encounter start and end. It is not
directed to be used or copied — it is a reference: *what not to do, and what problems it has solved that the current
design has not accounted for yet.*
**Method:** every file named in the brief was read in full, and `EncounterStart|EncounterEnd|IsEncounterActive|
CurrentEncounterNumber|GlobalEncounterCount|EncounterDetectionResult|CharacterEncounterState` was grepped across the
solution (331 matches / 40 files). Every `file:line` below exists in the tree on 2026-11-19. Where a line number is
approximate the source says so.
**Notation:** *legacy* = `DreamGenClone.Web/Domain/RolePlay` RP engine; *ours* / *the design* =
`FINISH-SYSTEM-DESIGN.md`; *the decision* = the operator's stated boundary decision (derived boundary by ~20-tick
gap, separation or night's end; engine writes `scene-open`/`scene-close`; one global counter reset on open). See §B.0
— the decision is **ahead of the document**, and that gap is itself a finding.

---

## 0. Verdict

| # | Lesson | Legacy answer | Our design today | Call |
|---|---|---|---|---|
| 1 | A retried step must not open/close a scene twice | derived `isNewEncounterStart` predicate + re-entry guard | nothing (we now retry steps) | **adopt the discipline, not the mechanism** (§B.1) |
| 2 | A second start while active must not count | `IsEncounterActive` guard, `BlockedByGuard` log | nothing — and the design's open predicate is monotone | **adopt** (§B.2) |
| 3 | Length must be measured from the *open*, not the last boundary | reset `TurnsInCurrentEncounter` at start; one test pins it | nothing — three `since()` anchors and no rule | **adopt** (§B.3) |
| 4 | Pure derivation splits real scenes and merges separate ones | LLM detector + threshold + keyword gate + minimum length | pure derivation | **avoid the detector; adopt a minimum length and a recorded reason** (§B.4) |
| 5 | The encounter is the unit of memory | summary record + job + prompt block + knowledge gate | nothing (facts only) | **measure later; do not copy** (§B.5) |
| 6 | A time skip must not lose or invent scene state | a four-leg time-skip machine (and four bugs) | no skip mechanism at all | **avoid; state the traversal rule** (§B.6) |
| 7 | Clock vs index anchor | interaction index (no clock existed) | story clock (which advances *with* each beat) | **anchor on the fact, not on either** (§B.7) |
| 8 | Two formulas for one number | `CurrentEncounterNumber` is both an id and a count | nothing yet | **avoid** (§C.2) |
| 9 | An index into a mutable list is a bug waiting | two readers, two conventions, one off-by-N | facts carry their own step/clock | **adopt the fact, avoid the index** (§B.9) |

The three sentences that matter: **the legacy mechanism is a 6-column, 11-field, 5-enum, 2-service, 3-call-site
machine built to answer one question ("is a scene open?") that a fact store answers with two `count()` calls** — and it
still needed six bug-fix tickets (B-057, B-058, B-059, B-082, B-171, debug-088). **Everything it solved that we have
not is a guard or an anchor, not a data model** (§B). **What it did that we must not do is put the boundary in a
detector, a counter and an async job** (§C).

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
   (1) first sexual content │ keyword gate HasSexualActivityContent (RolePlayEngineService.cs:3632)
       + LLM says "started" │ then TryDetectEncounterStartAsync (5678)
       + conf ≥ 0.70        │      guard: not active && timeSkip==None (5688)
                            ▼
                    ┌──────────────────────────────────────────────────────────────┐
                    │ ACTIVE     Number = Global+1, StartIdx = Interactions.Count, │
                    │            TurnsInCurrentEncounter = 0 (§ 5832-5845)         │
                    └───────┬──────────────────────────────────────────────────────┘
   (2) each interaction while active: TurnsInCurrentEncounter++ only for User turns (3651-3662)
       each interaction while active: boundary inference (5872) →
         guards: phase≠Reset, timeSkip==None, actor IsHavingSex (5887-5899)
         then: conf ≥ 0.70 (5947) → min length (5985-6003) → evidence keyword gate (6005-6015)
                            │
   (3) LLM says "completed" ▼   + evidence span contains an orgasm/interruption keyword
                    ┌──────────────────────────────────────────────────────────────┐
                    │ CLOSING    CurEncounter++, Global++, Active=false, Turns=0,  │
                    │            timeSkip=CloseScene|ScenarioInterlude, states.Clear│
                    │            (§ 6026-6042)  save (§ 6044)                      │
                    │            write EncounterCompletion records (6046-6062)     │
                    │            StartIdx = 0 (§ 6064-6067)                         │
                    └───────┬──────────────────────────────────────────────────────┘
   (4) next overflow turn: injects a directive and advances the leg (1590-1765)
       CloseScene → [AftermathCoupleInteraction] → AdvanceTime → ScenarioInterlude → None
       the interlude leg is cleared only *after* the turn's interactions exist (1802-1820)
                            │
   (5) AdvanceTime → None in a non-Climax phase re-arms:
       StartIdx = Interactions.Count, IsEncounterActive = true (1706-1712)
                            │
                            ▼
                    ┌──────────────────────────────────────────────────────────────┐
                    │ ACTIVE again (no start inference was consulted)              │
                    └──────────────────────────────────────────────────────────────┘

   side exits: Climax entry forces ACTIVE with Number = Global+1 (§ 5402-5407)
               leaving Climax forces INACTIVE and Number = 0 (§ 5414-5419)
               session reload restores the five lifecycle fields (§ 3548-3571, 3594-3599)
```

### A.3 Six write sites, and that is the whole lifecycle

| # | Site | `RolePlayEngineService.cs` | Writes |
|---|---|---|---|
| 1 | start detection (semantic) | 5678-5870 | Number = Global+1 (5832-5835), StartIdx = `Interactions.Count` (5837), Turns = 0 (5843), Active = true (5844), `WasEncounterStart` (5845) |
| 2 | start **fallback** (explicit keywords after a boundary) | 5790-5829 | StartIdx, Turns = 0, Active = true — **no re-detection, no confidence** (5799-5811) |
| 3 | Climax entry | 4754-4775, 5402-5407 | StartIdx only if 0 (`BlockedByGuard` otherwise, 4772), Number = Global+1, Turns = 0, Active = true |
| 4 | boundary detection | 6020-6067 | Number++, Global++, Active = false, Turns = 0, timeSkip leg, states cleared, save, summaries, **StartIdx = 0** |
| 5 | time-skip AdvanceTime → None | 1706-1712 | StartIdx = `Interactions.Count`, Active = true |
| 6 | leaving Climax | 5414-5419 | Number = 0, Active = false, Turns = 0 |

A seventh path rewrites all five around a replay/rebuild (`3548-3553`, `3567-3571`, `3594-3599`) because the replay
loop "returns new state objects that lose … encounter tracking fields" (`3588-3589`).

### A.4 The start detector

* **Called from** `UpdateStateAndDetectEncounterAsync` (`3639`), *after* a keyword gate (`3632`) and only for
  non-`System` interactions.
* **Guards:** no inference service (`5684`), no committed theme (`5685`), already active **or** a time-skip leg
  pending (`5687-5689`).
* **Input:** a context window of up to `max(12, ContextWindowSize)` interactions *before* the current one
  (`5696-5705`), and the current text as `InteractionText`.
* **Ask:** one `SemanticEventInferenceService.InferAsync` call with `AllowedEventIds = ["encounter-started"]` and an
  EventDescription that explicitly excludes flirtation and non-erogenous touch (`5720-5723`).
* **Threshold:** `RolePlayMemory:EncounterStartConfidenceThreshold`, required, `(0,1]`, fail-fast
  (`RolePlayMemoryOptions.cs:60`, `RolePlayMemoryOptionsRegistration.cs:17-21`; value `0.70` in
  `appsettings.json:158`). Until B-171 this was `?? 0.70m` in code (backlog.md:261).
* **Failure modes:** inference throws → warn + debug event + return (`5727-5753`); inference non-success → warn +
  return (`5755-5769`); no event above threshold → **the keyword fallback** (`5790-5829`).
* **The fallback's condition is a bug shape worth naming:** `CurrentEncounterNumber > 0 && HasExplicitSexualActivityContent`
  (`5799-5800`). `CurrentEncounterNumber` is still non-zero after a boundary (it was `++`d and only reset by leaving
  Climax), so this path is "after a boundary, if the prose is explicit, re-activate the *same* number and move the
  start index forward" — silently, with no confidence and no detection record. It was added as the B-082
  stuck-encounter fix (`5792-5798`).

### A.5 The end detector

* **Called** at the end of every turn (deferred to the end of a multi-actor batch so all POVs land in the range,
  `3674-3680`, `1796-1800`).
* **Guards:** not `Reset` (`5874`), service + theme present (`5875-5876`), no time-skip pending (`5879`),
  `IsEncounterActive` (`5887`), and — only when the adaptive flag is on — the acting character is `IsHavingSex`
  (`5896`, a keyword heuristic).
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

`CharacterEncounterState` (`AdaptiveScenarioState.cs:360-381`) carries `IsHavingSex` (sync keyword heuristic, set at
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
fail if the production code regressed. The design must pin its guards against the real commit path (§D.2).

---

## B. Problems it solved that our design has not accounted for

### B.0 First: the design as written and the decision as stated are not the same design

The design says a scene is *not* stored:

> "**a scene is an interval the content reads, never a value the state stores** … delimited by facts and the clock"
> — `FINISH-SYSTEM-DESIGN.md:49-50`

and it rejects a scene id/counter explicitly:

> "The alternative — a scene id or a scene-start fact that counts reset on — is a rounds object with extra steps
> (A-38/A-40) and is rejected. If the operator later wants true per-scene counts, the cheapest form is a `scene-close`
> fact *plus* a per-scene counter dimension reset by content, which is new state and must be its own decision."
> — `:1276-1279`

The stated decision (engine writes `scene-open`/`scene-close`, **one global counter reset on open**) is the second
half of that sentence, taken. So the document needs an amendment before S1, and the amendment is not cosmetic: §A.1
and §G.6 currently *forbid* the counter, and §A.1's three end boundaries (satiety, interruption, clock, `:52-57`) are a
different rule set from "20-tick gap / separation / night's end".

This document therefore treats **facts as fixed and the counter as the thing to argue about** (§D), because every
legacy bug in §C.2 flows from the counter, and *none* of the ten problems below requires one.

### B.1 Idempotency — a retried step must not open or close a scene twice

**Problem.** If the boundary writer runs more than once for one story moment, the scene open/close sequence is
corrupt: two opens (the second scene has no close), or a close for a scene that a retry reopened.

**Legacy.** It has this problem because its detector is *not* a committed step: it runs per interaction, on every
turn, and can re-run after a failure. The answer is a derived predicate plus a guard, not a key:
`IsEncounterActive || CurrentTimeSkipPhase != None → return` (`RolePlayEngineService.cs:5687-5689`), and the
`isNewEncounterStart` shape (`CurrentEncounterNumber > 0 && TurnsInCurrentEncounter == 0 && phase == None`) that the
time-skip path consults before treating a turn as a fresh start.

**Pinned by.** `MultiEncounterTimeSkipTests.cs:304-337`, and only as a mirror (see §A.10).

**Ours today.** Nothing. The design never mentions retry. Both retry surfaces are real:
`DramaStepOrchestrator` re-attempts a failed step under the **same** step index with a new attempt and a new step id
(`:154-156`, `NextAttemptAsync` `:2720-2732`), and the projection drain re-projects a committed step
(`:144-152`). The contradiction-repair loop re-renders and commits once, inside the same attempt (`:671-714`).

**Why our engine is already most of the way there.** Facts are authored in the commit and their ids come from the step:
`CreateFactIdSequence(stepIndex)` returns `f{stepIndex}:{n}` (`:2551-2559`), and the commit is a single pure call at the
end of the attempt (`StateCommitter.Commit`, `:889-890`, appended at `:1168`). A failed attempt is journaled as failed
and its deltas are never applied (`JournalFailureAsync`, `:2561-2574`). So **a scene-open written as a commit-authored
fact is idempotent by construction in a way no legacy guard could be**: a retry of the same step would produce the same
fact id, and the previous attempt produced no fact at all.

**Smallest fix.** Write the boundary as a fact derived *at commit* (precedent: the engine already authors the milestone
fact with `input.NextFactId()` at `StateCommitter.cs:407-430`), never from a detector outside the commit. Then the
retry property is free. Pin it with one test that fails an attempt after planning, retries it, and asserts exactly one
`scene-open` in the committed journal (§D.2, change 2).

### B.2 Double start — a start while a scene is open must be blocked, not counted

**Problem.** A start predicate that remains true after the start fires again on the next beat. Legacy's start
predicate ("this interaction contains sexual content") is true on every sexual beat, so without a guard every beat
would be encounter 1, 2, 3…

**Legacy.** `IsEncounterActive` is the guard (`:5687-5689`), and the Climax-entry path has a *second* guard for the
same thing — "only capture when no encounter has started yet (guard prevents clobbering the index)" — with a
`BlockedByGuard` log line (`:4757-4774`).

**Pinned by.** No production test. The guard exists, the log line exists, and `B059 … BlockedByGuard` in the source is
the evidence that it was patched in after a real clobber (`:4772`).

**Ours today.** Nothing — and the risk is worse than legacy's, because the design's own open condition is **monotone**:

> "**Open** | the first intimacy-tagged beat the pair plays while `together(wife, other)` | … |
> `count(fact('intimacy-step', {a: wife, b: other})) >= 1`" — `FINISH-SYSTEM-DESIGN.md:54`

`count(...) >= 1` is true for the rest of the session after the first intimate beat. A `scene-open` writer keyed on
that expression would open a scene on **every subsequent step**.

**Smallest fix.** Two conditions, both cheap, neither a counter field:
1. the open is derived from *this step's* commit (the step committed an `intimacy-step` fact — not "the session has
   one"), which is naturally once-per-beat and once-per-step;
2. the invariant `count(fact('scene-open')) == count(fact('scene-close'))` is checked before writing an open (and the
   mirror `count(open) == count(close) + 1` before writing a close), so a double open is impossible even if (1) is
   mis-wired.

Both are two `count()` calls over facts already in state; no new state, no config. Pin with the alternation test
(§D.2, change 1).

### B.3 Anchor confusion — length must be measured from the *open*, not the last boundary

**Problem.** "How long has this scene run?" has two plausible anchors. Measured from the last boundary, a scene that
begins several beats *after* the previous close inherits that idle time and immediately satisfies a minimum length,
so it closes on its first beat. Legacy shipped that bug and fixed it.

**Legacy.** `TurnsInCurrentEncounter` is zeroed at the **start** (both the detected and the reactivated path), with a
comment that states the bug verbatim:

> "Reset the encounter-length counter at the START of the encounter, not only at the boundary that ends one … if it
> were only reset on a boundary it would instead measure 'turns since the previous boundary', so an encounter
> beginning several turns after the last one would immediately satisfy the minimum and close in a single turn."
> — `RolePlayEngineService.cs:5803-5809`, repeated at `:5838-5843`

A second, independent anchor bug is recorded in the same block: the counter used to count *generated interactions*, and
"a single multi-actor turn satisfies" four of them, "so encounters could never be held across turns"; it now counts
**user turns** only (`:5890-5903`, `:3651-3662`).

**Pinned by.** `MultiEncounterTimeSkipTests.cs:380-402` (mirror).

**Ours today.** **Nothing.** The design has three `since()` anchors already and never says which is which:

| Anchor in the design | Expression | Used for |
|---|---|---|
| the refractory clock | `since(fact('finish', {a: other}), none: 9999)` (`:170-171`) | his readiness |
| the ladder's step wait | `since(fact('intimacy-step', …code…), none: 9999) >= 10` (`:85`) | gate between rungs |
| the build to a finish | `since(fact('finish', {a: wife}), none: 9999)` (`:1477-1478`) | the intensity formula |

There is no scene-length expression anywhere (verified: zero hits for "length", "minimum", "hysteresis" in the scene
sense), so whichever guard someone writes in S4 will pick an anchor by accident.

**Smallest fix.** Name one derived expression — `sceneAge = since(fact('scene-open'), none: 9999)` — and state in the
design that **no other `since()` may be used as scene age**. Any minimum-length guard uses `sceneAge`; the refractory
and ladder waits keep their own anchors. Pin with the anchor test plus the negative control (§D.2, change 3).

### B.4 Boundary detection quality — pure derivation splits real scenes and merges separate ones

**Problem.** A scene is not a time interval. A long pause mid-scene (one beat with a 40-minute duration, or a
conversation that stops and restarts) and a move to another room together are *one* scene; a quick separation and
return is *two*. A purely derived rule gets both wrong, and the errors are silent.

**Legacy.** It went to a semantic detector with a confidence threshold — and the inference prompt is the best evidence
of how ambiguous the surface features are:

> "The mere mention of sex, a sexy comment, building tension, or a brief non-erogenous touch (shoulder, arm, hand, hip,
> waist) is NOT enough — actual sexual contact must have occurred" — `RolePlayEngineService.cs:5722`

On top of that it needed: a second threshold for the end, a keyword hard-gate on the evidence span (`6008`), a
minimum length in resolved turn budget (`5996`), an explicit-keyword fallback for re-activation (`5799`), and an
eight-dimension prose definition of "the encounter is over" (`5914`). **And it still did not control scene length:**
"encounter spans varied 2–10 turns uncontrolled" (backlog.md:136, B-085).

**Pinned by.** No test can pin "the boundary is right"; the evidence is the ticket history (B-059, B-082, B-085) and
the operational reports in `specs/028-encounter-start-detection/debug-findings*.md`.

**Ours today.** Pure derivation, with no fallback and no measured threshold:

> "**End: satiety** … "the finish family's `interest` reads arousal, so it *self-collapses*; no gate, no fact, no
> counter"; "**End: interruption** … `present(...)`/`together(...)` false, or those facts"; "**End: clock** …"
> — `FINISH-SYSTEM-DESIGN.md:55-57`

**The 20-tick rule does not survive contact with the pack.** Every one of the 145 storylets declares `gap: 0-0`, and
their durations are `5-10 (8), 10-20 (39), 10-25 (30), 15-30 (36), 15-40 (32)` — a mean of **19.7 story minutes,
with no gap between beats at all** (`content/drama/Storylet/*.md`; `WorldAdvancer.AdvanceMinutes` draws
`duration + gap`, `WorldAdvancer.cs:198-228`). Consequences, in order of severity:

1. A "20-minute gap" is **one average beat**. Since the clock only advances by playing a beat, "20 minutes without
   intimacy" *is* "one non-intimate beat". The rule is a beat counter wearing a clock's clothes — and A-40 forbids
   counters as causes ("No step count, turn count, or threshold gate makes a storylet eligible", `ARCHITECTURE-V2.md:128`).
2. A scene whose beats pause the world (tempo `Pause`) still advances the clock, because `WorldAdvancer` does not read
   tempo at all — the comment in `TempoBounds.cs:19-28` says duration+gap replaced tempo precisely because tempo
   "carries NO minutes". So there is no "held" clock for a gap rule to notice.
3. A large single-beat jump is not representable today: no storylet has a duration above 40 minutes, and there is no
   "advance the clock without a beat" operation. A time skip is either many beats or the timeline's end.

**Smallest fix.** Do not add a timer. Use the three boundaries the design already has (satiety, interruption, clock)
and add only the two things legacy proved are necessary: a **minimum scene length** so a scene cannot be born and
closed in one beat (`sceneAge >= N` on the close, not a maximum on the open), and a **reason argument on the close**
so the rule that fired is durable and auditable. If a backstop is still wanted, express it as a storylet precondition
over the clock (`sceneAge >= N` on a close beat), never as an engine `if`: the threshold then lives in the pack, a
change is a pack bump, and it stays attributable — whereas a code constant would be a new literal in a Drama path
(the F1-F6 no-fallback scanner at `DreamGenClone.Tests/Architecture/FallbackScanner.cs` would not catch it, but
B-176's rule is stricter than its scanner).

### B.5 Per-encounter memory — is the scene the unit of memory, or only of counting?

**Problem.** A scene boundary that keeps nothing means the engine can tell you a scene ended but not what happened in
it. Legacy treats the encounter as the unit of memory, in four linked places.

**Legacy.** `EncounterSummaryRecord` per character per boundary → template + async LLM enrichment → injected as
"Recent Encounter Memories" → and used as a **knowledge gate** (pre-encounter she cannot describe his body; post-
encounter she compares him to her husband: `IntimateBehavioralTextBuilder.cs:174-201, 254-269`). The memory is a real
behavioural input, not decoration.

**Cost, measured in the legacy's own tickets.** One enrichment call per character per boundary, asynchronous, so
timing decides whether the next prompt sees it:

> "The enrichment job is async — it may complete AFTER the next turn's prompt is built … **Status: Won't fix — by
> design**" — `specs/028-encounter-start-detection/fix-plan.md:101-109`

plus the 4000-char cap that exists because a 35K reasoning dump "ballooned the Recent Encounter Memories slot to 81K
chars" and the prompt to 149K (`RolePlayMemoryOptions.cs:44-53`), plus four separate contamination findings
(reasoning leaks, POV confusion, fabricated memories of an absent character, index ranges spanning the whole session:
`debug-findings-5902dc74.md:60-107, 169-186`).

**Ours today.** Facts *are* the memory, and prose memory is thin by construction: the writer sees the previous step's
scene + close (`DramaStepOrchestrator.cs:1499-1527`) and a history window of `{steps: 12, hours: 6}`
(`timeframe.campground.md` payload; `ViewBuilder.cs:306-340`). There is no summary mechanism and the design proposes
none — `encounter-sated` is "analytics/aftermath only — never a gate" (`:431-432`).

**Is it a gap for the Drama engine? Not for the finish design.** Everything the finish sub-system needs to remember is
a fact it already reads: `first-finish` (the door), `count(fact('finish'))` (second-vs-subsequent), `arc.affair`
(`count(intimacy-step) >= 3`). Those survive reloads, are queryable and are journaled — none of which a summary text
is. The one thing facts cannot do is prose recall ("she remembers how it felt"), and the design's honest position
(§A.1.2, §G.6) is that prose recall is not this sub-system's job.

**Smallest version, if the operator wants it later.** A `scene-close` fact with `reason` is already the unit; add a
`scene-summary` **as a Director-panel artifact generated on request** — never in the step path, never a gate, never a
prompt slot until a measured session shows role inconsistency that facts cannot explain. The trigger to revisit is
stated in §D.3.

### B.6 Interludes and time skips — what happens to scene state across a skip

**Problem.** The campground timeframe is fourteen days (`spanMinutes: 20160`, `timeframe.campground.md`). A scene
that ends on day 2 and a scene that begins on day 9 must not be one scene, and the engine must not *invent* a scene
in between.

**Legacy.** A four-leg machine (`CloseScene → AftermathCoupleInteraction → AdvanceTime → ScenarioInterlude → None`,
`RolePlayEngineService.cs:1576-1765`) with the interlude deliberately slowed so it clears only after the turn's
interactions exist (`1802-1820`). It produced four recorded bugs: both directives fired in one turn
(`debug-findings-5902dc74.md:9-22`), the aftermath fired three interactions late (`:25-39`), the interlude was skipped
when the user was steering (`1616-1634`), and the state had to be persisted synchronously to survive between the legs
(B-057, backlog.md:208).

**Pinned by.** `ScenarioInterludeTests.cs` (real for `ResolvePromptPhase`, mirror for the branch), and the B-057 plan.

**Ours today.** **Nothing — and the problem is different.** There is no "advance time" verb in the Drama engine: the
clock moves only inside `WorldAdvancer` while playing a beat. So a 14-day timeframe cannot be *skipped*; it can only
be walked at ~19.7 minutes per beat (≈1,022 beats), and the shipped `autoPlay.maxSteps` is **12**
(`content/drama/EngineSettings/engine.md`), i.e. ~4 hours of story per session and ~85 sessions for the campground
span. Two consequences the design has not stated:

* a scene boundary at "night's end" needs a definition of night — `world.clock.day` changes at midnight
  (`WorldAdvancer.DayOf`, `:70-73`), so "the same night" is a clock fact and can key a boundary without new state;
* a scene must not survive a **day** boundary, and nothing in the design says that today.

**Smallest fix.** One sentence in the design plus one predicate: a scene closes when the committed step's clock crosses
a day boundary (`world.clock.day` differs from the open's day — read via `since`, or by closing at the last step of a
timeline whose `endBehavior` is `OfferExtend`), with `reason: clock`. No interlude turn, no second state machine. Pin
with a two-day headless run: two opens, one close at the midnight beat, no scene spanning midnight.

### B.7 Interaction index vs tick anchor — and why our clock is not the anchor either

**Problem.** A boundary needs an ordering anchor and a duration anchor. Legacy had only the interaction index (its
"turns"); the index is monotone, cheap, and wrong as soon as the list is filtered.

**Legacy.** The interaction range `[StartInteractionIndex, EndInteractionIndex]` is the encounter's identity
(`EncounterSummaryRecord.cs:50-62`), chosen because "interactions are stored as a `List<RolePlayInteraction>` inline in
`Sessions.PayloadJson` — **no sequential index column**" (`B-058-encounter-memory-knowledge-gating.md:116`). The index
then had to be persisted (B-059 Issue 1), reset after every boundary (`:6064-6067`), and restored around replay
(`:3548-3571`).

**Ours today.** Every fact already carries `StepIndex` and `ClockMinute` (`DramaState.cs:19-25`), so no index argument
is needed at all. But the clock is **not independent of beats**: it advances by `duration + gap` per beat
(`WorldAdvancer.cs:198-228`), and every gap in the pack is 0-0. So:

* **ordering** → use `StepIndex` (monotone, unique per step, survives replay);
* **duration** → use `ClockMinute` (real story minutes, drives `since`);
* **do not** treat the clock as "wall time that passes while nothing happens" — nothing passes between beats in the
  current pack.

**Smallest fix.** The facts stay argument-free on this axis: `scene-open`/`scene-close` get no index/number argument,
and the analyser reports length as **both** `ΔStepIndex` (beats) and `ΔClockMinute` (minutes) so a divergence is
visible. If the two ever disagree (a montage storylet with a long duration), the panel shows both rather than picking
one silently. This is the direct answer to legacy's one-anchor problem: we have two anchors, so we must say which one
answers which question.

### B.8 One number, two formulas (the guard-patch history B058/B059 hints at)

**Problem.** `CurrentEncounterNumber` is written by three different formulas for three different meanings:
`GlobalEncounterCount + 1` at start (`:5834`), `GlobalEncounterCount + 1` at Climax entry (`:5404`), `++` at a
boundary (`:6027`), `0` when leaving Climax (`:5416`). After a boundary the field holds "completed + 1" while
`IsEncounterActive` is false; `AdvanceTime → None` then re-arms active **without touching the number** (`:1710-1711`),
so the next encounter's number is whatever the boundary left behind. The invariant "number = completed + 1 iff active"
holds only because two independent paths happen to agree.

**Legacy evidence.** Six tickets in one mechanism: B-057 (state race), B-058 (memory + range indices), B-059
(semantic start, start-index persistence, start-index reset after boundary), B-082 (stuck encounter / reactivation
fallback), B-171 (two hardcoded 0.70 thresholds), debug-088 (counter counted interactions, so the minimum length never
held) — `backlog.md:208-210, 222, 261`; `RolePlayEngineService.cs:5989-6003`. The source comments name the patches:
`B058 EncounterStartIndex_ClimaxEntry` (`:4766`), `B059 … BlockedByGuard` (`:4772`), `B059 EncounterStartIndex_
ResetAfterBoundary` (`:6065`), `B057Trace` at four points (`:6021-6072`).

**Ours today.** Nothing (one counter is proposed, not three fields — but the design does not say what the counter
*means*, and the moment it is used for both "which scene is this" and "how many scenes have there been" it becomes the
legacy field).

**Smallest fix.** The fact store makes the field unnecessary: `count(fact('scene-open'))` **is** the number, derived
at read time; `count(open) > count(close)` **is** "a scene is open". One fact type, one accumulator, no invariant to
maintain and no second writer to disagree. If a stored number is still wanted for the panel, it must be computed from
the counts, never stored alongside them (§C.2).

### B.9 An index into a mutable list is a bug waiting for a filter

**Problem.** Legacy's encounter range is an index into `session.Interactions`, and that list has excluded entries
inserted and removed at runtime (the time-skip instruction is `IsExcluded = true` after its turn, `:1822-1827`). Any
reader that filters before skipping disagrees with a reader that skips before filtering.

**Legacy — and the bug is in the tree today.** The engine builds the per-character template text by filtering *first*:

```csharp
session.Interactions.Where(x => !x.IsExcluded).Skip(startInteractionIndex).Take(rangeCount)   // :6143-6148
```

while `startInteractionIndex` was recorded against the **unfiltered** list (`startInteractionIndex =
session.Interactions.Count`, `:5837`). The job handler does the opposite and is correct:

```csharp
session.Interactions.Skip(record.StartInteractionIndex).Take(rangeCount).Where(x => !x.IsExcluded)  // :323-328
```

The same off-by-N was diagnosed once already — "`BuildEncounterCompletionPrompt` selects interactions from the full
session list" and the fix was to filter by character (`debug-findings-5902dc74.md:169-186`); the indexing convention
was never reconciled, and the test that "pins" it (`EncounterEnrichmentPromptTests.cs:69-96`) pins only the handler.

**Ours today.** Not applicable by construction: a fact carries its own step and clock, and a check against the journal
is a range query on `StepIndex`, not a position in a filtered view. **The lesson is to keep it that way**: no boundary
state may be an index into a list that the engine filters.

**Smallest fix.** Record it as a non-goal: "no scene field is an index; scene identity is the `FactId`, scene order is
`StepIndex`, scene age is `since`." That sentence in the design prevents the class.

### B.10 Detection failure must be visible, not logged

**Problem.** When a detector silently declines, the session looks fine and the state is wrong. Legacy's failure modes:
inference throws → one `LogWarning` and a debug event (`:5727-5753`); non-success → another (`:5755-5769`); below
threshold → `LogDebug` "no detection" (`:5827`); boundary rejected by the keyword gate → `LogWarning` and state
unchanged (`:6010-6014`); below minimum length → `LogDebug` (`:5999`).

**Legacy's mitigation is partial and instructive.** It keeps the *last* detection's prompt and raw response in memory
for the panel (`EncounterDetectionResult`, `:383-400`; `RolePlayWorkspace.razor:11413-11449` "View Prompt / Response"),
and writes `EncounterDetectionFailed` / `EncounterBoundaryDetectionFailed` debug events to a durable table
(`SqlitePersistence.cs:845-864`). But the fields are `[JsonIgnore]` (`:191, :195`), so **after a reload the panel shows
nothing** — the explanation of "why did it think that" survives only as debug events, not as state.

**Ours today.** Better, if we use it: every committed fact is journaled with provenance, step and clock, and the
commit reports a `CommitStep` list (`StateCommitter.cs:36-56`). A `scene-close` with a `reason` argument is
self-documenting in the panel and the analyser; a declined close needs the same treatment (the panel already shows
failed candidate preconditions, so a "close candidate rejected: `sceneAge < 20`" line is free).

**Smallest fix.** Put the reason **in the fact**, not in a log: `scene-close.reason ∈ {satiety, separation, clock,
completed, operator}`. Then "why did the scene end" is answerable from the journal forever, and the analyser's scene
section is a `group by reason`.

### B.11 Legacy problems our design already avoids (recorded so they are not re-imported)

| Legacy problem | Why we do not have it | Evidence |
|---|---|---|
| An encounter is "active" before any sexual content (AdvanceTime → None re-arms at the instruction turn, so the encounter includes the non-sexual opening; the end detector cannot fire until a sexual keyword appears) | our open is derived from the intimacy fact committed by the step itself | `RolePlayEngineService.cs:1710-1712`, `:5896` |
| A threshold in code with a hidden default (`?? 0.70m`) | no threshold at all — the boundary is deterministic | backlog.md:261 (B-171) |
| A boundary that only *suggests* closure via a prose directive, so length is not controlled (2–10 turns) | our boundary suppresses eligibility, which is a mechanical effect, not a sentence | backlog.md:136 (B-085); `RolePlayEngineService.cs:1645-1719` |
| Two memory renderers with different filters (`LlmSummary != null` vs `ActiveSummary`) | one fact store | `SessionMemorySlot.cs:47-50` vs `RolePlayContinuationService.cs:1467-1490` |
| A counter that gates an outcome (the 0.70 single-event gate) | facts and state only | backlog.md:265 (B-175: "the baseline NOT to repeat") |

### B.12 The table the operator asked for

| # | Problem | Legacy solution (file:line) | Test that pins it | Our design today | Smallest fix for us |
|---|---|---|---|---|---|
| 1 | Retried step double-fires the boundary | re-entry guard `RolePlayEngineService.cs:5687-5689`; `isNewEncounterStart` predicate | `MultiEncounterTimeSkipTests.cs:304-337` (mirror) | nothing | boundary is a commit-authored fact; fact id `f{step}:{n}` makes a retry a no-op; test attempt-2 |
| 2 | Second start while active | `IsEncounterActive` guard; `BlockedByGuard` at Climax entry `:5687-5689, 4772` | none (log line only) | nothing; the design's open predicate `count(intimacy-step) >= 1` is **monotone** (`:54`) | open only from this step's commit + `count(open) == count(close)` invariant; alternation test |
| 3 | Length anchor | reset at start `:5803-5809, 5838-5843`; user-turn counting `:3651-3662` | `MultiEncounterTimeSkipTests.cs:380-402` (mirror) | nothing; three `since()` anchors, no rule | one `sceneAge = since(fact('scene-open'))`, forbidden as any other `since`; anchor test + negative control |
| 4 | Boundary quality | semantic detector + 0.70 + keyword gate + minimum length `:5914, 5947, 5996, 6008` | none possible (ticket history B-059/B-082/B-085) | pure derivation; **the 20-minute rule is one average beat because all 145 gaps are 0-0** | no timer; minimum length on the close + `reason` arg; threshold in the pack if wanted |
| 5 | Scene as memory unit | summary record + job + prompt + knowledge gate `EncounterSummaryRecord.cs`, `EncounterSummaryJobHandler.cs:319-409` | `EncounterSummaryServiceTests`, `EncounterSummaryJobHandlerReasoningTests` | nothing; facts only, prose window 12 steps/6 h | nothing now; if wanted, a panel artifact, never a gate (trigger in §D.3) |
| 6 | Time skips | four-leg machine + interlude `:1576-1765, 1802-1820` | `ScenarioInterludeTests.cs` | no skip mechanism; 12-step autoplay vs a 14-day timeframe | close at a `world.clock.day` change; no interlude turn; two-day headless test |
| 7 | Anchor: index vs clock | interaction range, persisted and reset `:5837, 6067`; `EncounterSummaryRecord.cs:50-62` | `EncounterEnrichmentPromptTests.cs:69-96` (handler only) | facts carry step+clock; unused by the boundary | no index args; report both Δstep and Δminute; state the clock is beat-driven |
| 8 | Two formulas, one number | `Global+1` ×2, `++`, `0` `:5834, 5404, 6027, 5416` | mirrors only | one counter proposed, meaning unstated | no counter: `count(open)` is the number, `count(open) > count(close)` is the state |
| 9 | Index into a filtered list | two conventions in the tree `:6143-6148` vs `:323-328` | handler only | not applicable | record as a non-goal in the design |
| 10 | Silent failure | log-only paths `:5727-5769, 5999, 6010`; in-memory detection results lost on reload | panel only (`RolePlayWorkspace.razor:11413-11449`) | n/a | `reason` on the close fact; analyser groups by it |

---

## C. What not to do

### C.1 Do not detect the boundary with a model (the strongest evidence is the project's own verdict)

Every structural fact about a scene that matters is deterministic: who is present, whether they are together, what
the clock says, what has been committed. Spending an inference call per turn to guess it buys non-determinism, cost,
and a config surface. The legacy's own record:

* **One inference call per turn while active, plus one per turn with sexual keywords** (`:3639`, `:3679`).
* **Two required thresholds**, no code default, validated at startup with `.ValidateOnStart()` and a message naming
  the key (`RolePlayMemoryOptionsRegistration.cs:15-22`; `RolePlayMemoryOptionsValidationTests.cs:30-54`).
* **A fallback path** that re-activates an encounter on explicit keywords with no detection at all (`:5799-5811`).
* **Failure modes that are logs** (`:5727-5769, 5999-6014`).
* **A recorded decision not to repeat it:** "The current `encounter-completed` 0.70 single-event gate is the baseline
  NOT to repeat" (backlog.md:265, B-175), written before this design existed.
* **It did not achieve control anyway:** 2–10 turns per encounter, uncontrolled (backlog.md:136).

The first cost of the alternative is already paid in the design: `FINISH-SYSTEM-DESIGN.md` §A.2–§A.7 is a
deterministic predicate system, and I-04 requires replay determinism — "Domain code is pure: no I/O, no wall clock, no
ambient randomness … Replay = deterministic layers re-run over the journal" (`ARCHITECTURE-V2.md:170`). A model
decides the boundary and replay stops being a function of the journal.

### C.2 Do not keep two counters and four indices — the patch history is the argument

The `B058`/`B059` guard logs in the source are scar tissue:

| Ticket | What it was | Evidence |
|---|---|---|
| B-057 | time-skip state race; needed synchronous persistence and a field-scoped save method | backlog.md:208; `SemanticInteractionAnalysisJobHandler.cs:329-336` |
| B-058 | per-encounter memory + interaction ranges; five columns added to the summaries table | backlog.md:209; `SqlitePersistence.cs:1822-1842` |
| B-059 | semantic start; start index not persisting; start index reset after boundary; `IsEncounterActive` added | backlog.md:210; `RolePlayStateRepository.cs:1296-1314` |
| B-082 | stuck encounter → the explicit-keyword reactivation fallback | `RolePlayEngineService.cs:5792-5829` |
| debug-088 | the length counter counted interactions, not user turns, so the minimum never held | `:5989-6003` |
| B-171 | two thresholds with hidden `?? 0.70m` defaults | backlog.md:261 |

That is six releases of maintenance for one boolean. The mechanism that generated them: four index fields
(`CurrentEncounterStartInteractionIndex`, `LastEncounterEndInteractionIndex`, `InteractionIndexInEncounter`,
`SessionInteractionIndex`), two numbers (`GlobalEncounterCount`, `CurrentEncounterNumber`), one turn counter, one
boolean, one phase enum — eleven members whose only job is to answer "is a scene open and how old is it". In a fact
store the same two answers are `count(fact('scene-open')) > count(fact('scene-close'))` and
`since(fact('scene-open'))`.

**The rule to write down:** *one accumulator, and it is the fact store.* A stored number may be **rendered** from
counts; it may never be **stored** beside them.

### C.3 Do not couple the boundary to a background summary job

Legacy's summary is written *inside* the boundary mutation block (`:6046-6062`) and enriched asynchronously
(`:6171-6191`). Consequences, all recorded:

* **Timing decides whether the next prompt sees the memory:** "may complete AFTER the next turn's prompt is built …
  Won't fix — by design" (`fix-plan.md:101-109`).
* **The failure is silent:** the job's own catch returns after a warning (`EncounterSummaryJobHandler.cs:111-117`);
  a missing Model Manager row makes every job fail until configured (`fix-plan.md:39-51`).
* **Prompt bloat and contamination:** the 4000-char cap exists because a 35K reasoning dump ballooned the slot to 81K
  and the prompt to 149K (`RolePlayMemoryOptions.cs:44-53`); four separate quality findings in one session
  (`debug-findings-5902dc74.md:60-107`).
* **A model call per character per boundary**, which in the Drama clock would be a call per character per ~1 beat if
  the 20-minute rule fired as written (§B.4) — more summary calls than beats.

**The rule to write down:** if a scene summary is ever added, it is an **artifact**, produced on request or in a
maintenance pass, and no engine decision reads it. A boundary must never wait on a job.

### C.4 Do not add a migration to fix bookkeeping

The B-059 migration exists because a runtime-only field was `[JsonIgnore]`d and then had to survive a reload:

> "B-059 Issue 1: `CurrentEncounterStartInteractionIndex` — tracks where the current encounter began (interaction list
> index). **Persisted so HydrateV2State can restore it across session reloads and the background semantic job doesn't
> clobber it.**" — `RolePlayStateRepository.cs:1296-1299`

and B-058's plan had explicitly made it runtime-only: "A runtime-only field … (with `[JsonIgnore]` to avoid DB
persistence)" (`B-058-encounter-memory-knowledge-gating.md:116`). Two decisions, one field, four columns of debt
(plus a deprecated `TimeSkipPending` that is still written as `0` on every save, `:537`). And the summary table needed
five more columns for the same reason (`SqlitePersistence.cs:1822-1842`).

**The rule to write down:** no scene field is ever persisted, because none exists — the facts are already durable,
and `FactId`/`StepIndex`/`ClockMinute` come with them. If a field would need a column, it is the wrong field.

### C.5 Do not let a missed boundary be silent

Every legacy decline path is a log (`:5727-5769, 5999-6014`), and the two fields that explain a decision are excluded
from persistence (`:191, :195`) so the panel cannot explain yesterday's session. The durable trail is debug events
only. A boundary that does not fire is indistinguishable from a boundary that should not have fired.

**The rule to write down:** a boundary fact carries its `reason`; a *declined* close is visible in the panel as a
failed precondition (the mechanism exists: failed candidates are already shown). The analyser must print a scene
section for every run, not just runs with finishes.

### C.6 Do not test a mirror of the logic

Six of the legacy tests that "encode the hard-won lessons" re-implement the code under test and assert the
re-implementation (§A.10). The anchor lesson, the retry lesson and the minimum-length lesson have no production-bound
test at all, which is how the same class of bug survived four tickets. A test that says "must stay in sync with the
implementation" (`MultiEncounterTimeSkipTests.cs:887-889`) is a comment, not a guard.

**The rule to write down:** every boundary guard is pinned by a test that drives `DramaStepOrchestrator` (the existing
harness: `DramaStepHarness`, `DramaStepOrchestratorTests.cs`) and reads the committed facts — not a test that constructs
two variables and asserts arithmetic.

### C.7 Do not write bookkeeping nobody reads

Three interaction stamps and one state field are write-only in the legacy tree: `WasEncounterStart`
(`:5811, 5845`; no reader), `EncounterNumberAtCreation` (`:3666`; no reader outside tests),
`InteractionIndexInEncounter` (`:3669`; no reader outside tests), `LastEncounterEndInteractionIndex` (written `:6046`,
read once at `:6053`, then never cleared), `EncounterDetectionResult.PromptSystem/PromptUser/RawResponse` (read only
by the panel) and `LastEncounterEvidenceSpan` (field removed, column kept). Each was added for a reason that did not
survive contact with the next ticket.

**The rule to write down:** a new fact/field is added with its reader named in the same commit; "the panel might want
it" is not a reader.

---

## D. Recommendation

### D.1 One line per lesson

| # | Lesson | Call |
|---|---|---|
| 1 | Idempotency | **adopt the property**, not the mechanism: commit-authored fact, no detector (§D.2 change 2) |
| 2 | Double-start guard | **adopt**: the count invariant, because the design's open predicate is monotone (§D.2 change 1) |
| 3 | Anchor from the open | **adopt**: one `sceneAge` expression, forbidden as any other `since` (§D.2 change 3) |
| 4 | Boundary quality | **avoid the detector; adopt a minimum length and a recorded `reason`** — and drop the tick rule as written (§D.3) |
| 5 | Per-scene memory | **measure later**; trigger and shape in §D.3 |
| 6 | Interludes | **avoid the machine**; state that a day change closes a scene and there is no interlude turn |
| 7 | Clock vs index | **measure later** but state now: step = order, clock = duration, and the clock is beat-driven |
| 8 | One accumulator | **avoid the counter**; `count(open)` is the number (§D.2 change 1) |
| 9 | Index into a filtered list | **avoid**: write the non-goal sentence |
| 10 | Visible failure | **adopt**: `reason` in the fact, and the analyser prints scenes every run |

### D.2 The three changes before S1

**Change 1 — the field: two fact types and a reason, and no counter field.**

Add `scene-open {a: Agent, b: Agent}` and `scene-close {a, b, reason: Text ∈ satiety|separation|clock|completed|operator}`
as `FactType` entries with `effects: []`. Do **not** add `sceneNumber`, `sceneCount`, `globalSceneCount`,
`sceneStartIndex` or `isSceneActive` to `DramaState` or anywhere else. The derived reads, stated in the design:

```
sceneOpen   := count(fact('scene-open')) > count(fact('scene-close'))
sceneNumber := count(fact('scene-open'))                       # the number, rendered, never stored
sceneAge    := since(fact('scene-open', {a: wife, b: other}), none: 9999)   # minutes
sceneLength := ΔStepIndex between the open and the close                     # beats, for the analyser
```

**Guard (which guard, exactly):** before writing an open, `count(fact('scene-open')) == count(fact('scene-close'))`;
before writing a close, `count(fact('scene-open')) == count(fact('scene-close')) + 1`. Both are two `count()` calls
over facts already in state (`CelFunctions.cs:68-72`) — no field, no config, and the second one makes a close without
an open impossible.

**Test:** a 40-step headless run (`HeadlessSimulator`, no LLM) in which opens and closes alternate: at every step
`count(open) - count(close) ∈ {0,1}`, `sceneNumber` increments by exactly one per open, and a full replay
(`JournalReplay`) reproduces the same sequence. This is the anti-legacy test: it would fail on any double open.

**Change 2 — the writer: one derivation at commit, never a detector.**

Write both facts in the commit stage, where the engine already authors derived facts (precedent: the milestone fact,
`StateCommitter.cs:407-430`), from four deterministic rules over facts this step is about to commit:

| rule | fires when | reason |
|---|---|---|
| open | no scene open **and** this step commits an `intimacy-step` fact | — |
| close | `encounter-sated` or `boundary-asserted`/`advance-refused` committed this step, or `present()` becomes false / `left`/`moved` committed | `satiety` / `separation` |
| close | the step's clock crosses `world.clock.day` | `clock` |
| close | `CompletionCheck` closes the session this step | `completed` |

**Guard:** the write path is the commit only — not the projection drain (`DramaStepOrchestrator.cs:144-152`) and not
the repair loop (`:671-714`), both of which must remain fact-neutral. Because fact ids are `f{StepIndex}:{n}`
(`:2551-2559`) and a failed attempt never applies its deltas (`:2561-2574`), a retried attempt cannot write a second
`scene-open` for the same step.

**Test:** fail attempt 1 after planning (the harness already supports this), retry → exactly one `scene-open` in the
committed facts; and a projection drain re-run adds zero facts. This is the direct descendant of
`isNewEncounterStart_False_During_AdvanceTime_Retry`, but bound to the real commit path.

**Change 3 — the anchor guard: minimum length from the open, and a recorded reason the panel can read.**

Add to the close derivation (or to a content `scene.close` storylet, which is the cheaper S1 form): the scene must be
at least `N` story minutes old, measured with `sceneAge` — **not** with `since(fact('intimacy-step'))`, **not** with
`since(fact('finish'))`, and **not** from the previous close. State in the design, in one sentence, that `sceneAge` is
the only scene-length anchor. `N` lives in the pack (a storylet precondition or a payload value), never as a literal in
a Drama code path; if it is a payload value, changing it is a pack bump.

**Test (two halves, both bound to the orchestrator):**
1. *the anchor*: a scene opens at step 5, a non-intimate beat at step 6 is too soon to close (`sceneAge < N`), and the
   same scene closes once `sceneAge >= N` — proving the measure is from the open, not from the previous close
   (the legacy bug this pins: `EncounterLengthGuard_MeasuresFromEncounterStart_NotFromLastBoundary`);
2. *the second scene*: after the first closes, the second opens and closes only after **its own** open — the case the
   legacy reset-after-boundary path exists for (`:6064-6067`).

### D.3 Later, with triggers

* **Minimum length in beats vs minutes:** measure both in the first headless run; if `ΔStepIndex` and `ΔClockMinute`
  ever disagree by more than the longest duration (40 min), the pack has a long-duration storylet and the analyser
  must say so. Trigger: the first run with a duration > 60.
* **Per-scene memory:** adopt only if a measured session shows role/state inconsistency that facts cannot explain
  *after* the 12-step history window — i.e. a scene whose consequences vanish from prose while the facts still hold.
  Shape: a panel artifact, or a `scene-summary` fact written by a maintenance pass, never a job on the step path.
* **A clock backstop for a scene that will not end:** if a scene can outlive its usefulness (a whole night of no
  satiety and no separation), the close condition is a **clock fact** (the night ends), not a 20-tick timer. Trigger:
  the first headless run where the intimacy family stops winning and no boundary fires.
* **`encounter-completed`:** the pack already has this fact type, with an effect and an extraction hint
  (`content/drama/FactType/encounter-completed.md`: `add(agent(a).sex.libido, 1)`, `Observable`,
  `outcomeClass: Crossing`), and no storylet writes it. Decide whether it is retired in favour of `scene-close` or
  becomes its alias; two boundary vocabularies in one pack is exactly the two-counters defect at the content layer
  (see §E.4).

---

## E. Open questions for the operator (five, and only where the reference does not settle it)

1. **What is a "tick"?** The pack's only time unit is story minutes: all 145 storylets declare `gap: 0-0` and
   durations of 5–40 minutes (mean 19.7). So "~20 tick" is either *about one beat* (a beat counter in disguise) or
   something the clock does not currently represent. Which did you mean — 20 minutes of story time, 20 beats, or a
   notion of "ticks" that has to be added?
2. **Does the boundary gate selection, or only record and annotate?** Legacy never gated the intimacy content on the
   encounter state; it injected a prose directive and let the model close the scene (and length was uncontrolled,
   B-085). If our `scene-open`/`scene-close` gate the intimacy family, the boundary becomes load-bearing in a way the
   reference has no experience of — and a wrong close ends the scene mechanically, not narratively.
3. **Is a per-scene prose summary wanted as memory, or is the fact store enough?** Facts already remember everything
   the finish sub-system reads; prose memory is 12 steps / 6 hours. If you want her to *recall* the previous night in
   prose, that is a new mechanism with a model call per character per scene — and legacy's version of it is the
   cautionary tale (§C.3).
4. **What happens to `encounter-completed`?** It is already in the pack with an effect and an extraction hint, and it
   is the legacy semantic-event name. Retire it in favour of `scene-close`, or keep both? Keeping both means a
   prose-emitted `encounter-completed` and an engine-written `scene-close` can count the same boundary twice.
5. **Does a separation-and-return end the scene, or pause it?** Legacy had no pause: a boundary plus a minimum length
   plus an interlude were its answer. If a couple steps into the next room and comes back, is that one scene (needs a
   pause/merge rule) or two (`scene-close reason: separation` then a new open)? The reference does not decide this —
   it only proves that the decision must be explicit, because its detector tried to make it semantically per turn.

---

## Appendix — evidence index

| Claim | Evidence |
|---|---|
| encounter state: 11 members, 6 persisted columns, 2 detection results non-durable | `AdaptiveScenarioState.cs:138-326`; `RolePlayStateRepository.cs:1245-1314` |
| three start paths, one clear path, one re-arm path | `RolePlayEngineService.cs:4754-4775, 5402-5407, 5414-5419, 5678-5870, 1706-1712` |
| the start detector's guards and threshold | `:5684-5694`; `RolePlayMemoryOptions.cs:60`; `RolePlayMemoryOptionsRegistration.cs:17-21` |
| the reactivation fallback (no detection, no confidence) | `:5790-5829` |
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
| the anchor bug and its fix (comment in source) | `RolePlayEngineService.cs:5803-5809, 5838-5843` |
| the anchor test (mirror) | `MultiEncounterTimeSkipTests.cs:380-402` |
| the retry test (mirror) | `:304-337` |
| the index-convention disagreement in the tree | `:6143-6148` vs `EncounterSummaryJobHandler.cs:323-328` |
| `[JsonIgnore]` → later persisted (B-059 Issue 1) | `AdaptiveScenarioState.cs:191-195`; `RolePlayStateRepository.cs:1296-1304`; `B-058-…md:116` |
| the field-scoped save that fixes the race | `SemanticInteractionAnalysisJobHandler.cs:329-336` |
| the reasoning dump that ballooned the prompt | `RolePlayMemoryOptions.cs:44-53`; `debug-findings-5902dc74.md:60-75` |
| async memory timing "Won't fix — by design" | `fix-plan.md:101-109` |
| all 145 storylets have `gap 0-0`, durations 5-40 | `content/drama/Storylet/*.md` (surveyed); `ladder.4a.md` payload |
| the clock advances by `duration + gap` and ignores tempo | `WorldAdvancer.cs:198-228`; `TempoBounds.cs:19-34` |
| autoplay is 12 steps; campground spans 20,160 minutes | `content/drama/EngineSettings/engine.md`; `timeframe.campground.md` |
| prose memory is one previous step + a 12-step/6-hour window | `DramaStepOrchestrator.cs:1499-1527`; `ViewBuilder.cs:306-340` |
| facts carry `StepIndex` and `ClockMinute`; fact ids are `f{step}:{n}` | `DramaState.cs:19-25`; `DramaStepOrchestrator.cs:2551-2559` |
| engine-authored facts at commit (milestones) | `StateCommitter.cs:407-430` |
| one commit per attempt; failures are journaled and not applied | `:889-890, 1168`; `:2561-2574` |
| `count`/`since` CEL semantics | `CelFunctions.cs:68-92` |
| `EndsEncounter` is declared and read by nothing | `Storylet.cs:23`; repo grep = 1 hit |
| `encounter-completed` exists with an effect and an extraction hint | `content/drama/FactType/encounter-completed.md` |
| Drama paths must have zero fallbacks | `DreamGenClone.Tests/Architecture/RolePlayNoFallbackGuardTests.cs:20-31`; `FallbackScanner.cs:34-123` |
| the design forbids a scene object / counter | `FINISH-SYSTEM-DESIGN.md:41-70, 1271-1279` |
| the design's open predicate is monotone | `:54` |
| no scene-length language exists in the design | grep for `length|minimum|hysteresis` in the design doc: no scene hits |
