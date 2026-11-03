# B-175 — Milestone Achievement Evaluation — Design Spec (2026-11-03)

| Field | Value |
|---|---|
| Backlog | B-175 (`specs/Planning/backlog.md#L267`) |
| State | `designed` (research spec; no code); AMENDED in round 4 and round 4c (2026-11-03) |
| Parent epic | B-170 (RP-engine holistic re-architecture); design doc sections F.2 / F.3 / F.7 |
| Gate | RP-engine change gate applies: no code until plan + operator confirmation |
| Brief | `README.md` (this folder) — the contract |
| Inputs consumed | B-170 README Part 6/7, DESIGN-QUESTIONS F.2/F.3/F.7, REVIEW-cross-model-2026-11-03-r3 (A3, B3, B6), B-058 (encounter-memory gating precedent), B-034 (willingness/stat-band precedent), current tree (see "Verified code base" below) |
| Outputs produced | This spec; schema + evaluator pseudocode + authority split + failure-mode walkthrough + cross-gate contracts + acceptance criteria |
| Parallel-friendly | Yes — the SIGNAL-FUSION logic is independent of B-173 / B-174 / W9 (brief §5) |
| Consumers | W2 (director), W9 (reason model) — B-175 BOUNDS them (direction of influence, round-3 B3) |

---

## Round-4 amendments (ACCEPTED 2026-11-03 - binding where they conflict with the body)

Source: `specs/Planning/B-170-rp-engine-holistic-analysis/REVIEW-architecture-2026-11-03-r4.md`; binding
architecture: `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` (the Drama Engine).

1. **Scope (C1).** Milestones advanced by storylet hooks (engine-originated) are achieved on commit of a verified
   step: the plan is ground truth and the verifier confirms the render, so no fusion is needed. The evaluator in this
   spec applies only to prose-originated or steer-realized milestone evidence.
2. **Independent channels only (H5).** Corroboration may count engine-committed beats, deterministic world facts, the
   verifier result, and extraction. Two outputs of one extraction call never count as two sources, and perception
   rows derived from the same extraction are not independent of it.
3. **Provisional state (H5).** Candidates inside a retraction window are visible to the director as provisional, so
   pressure never keeps pushing toward an act the prose already showed.
4. **No literals (H5).** pressureCredit 0.5/0.4/0.3, the 0.6/0.3 credit multipliers, the Custom >= 0.50 floor, the
   defaults `MinIndependentItems = 2`, `DistinctSourcesRequired = true`, `FusionRule = AllOf`, and every per-kind
   floor become configuration (`PressurePolicy` and evaluator-settings catalog entries).
5. **Null reason.** When no active reason exists, the gate fails with reason "no active reason" without reading
   `active.progress`.
6. **EvaluationSeed.** The evaluator draws no randomness; the field is replaced by the journal step id for
   traceability.
7. **Kinds (H7).** The `Kind` enum becomes `MilestoneKind` catalog entries; per-kind rules (reason gate, perception
   check, evidence floors) are fields of the kind entry.
8. **Instances and episodes (H7).** Milestones belong to progression instances bound to roles (for example one per
   other man). Monotonic commit holds per episode; re-entrant episodes model relapse and serial affairs.
9. **Reasons (M7).** The sticky reason commit is replaced by hysteresis + a switch cost.
10. **Steer (H10).** Steer-realized facts (provenance `Steer`) fire the same transition hooks; `MilestoneSkippedBySteer`
    is replaced by "milestone achieved with `Steer` provenance" plus a bounded `Rationalization` write.
11. **Branches (M6).** `BranchOpen` opens candidate arcs; selection among them is deterministic (CEL + seeded draw),
    never an LLM choice.
12. **Units (M8).** Beats are defined in ARCHITECTURE-V2 section 5.
13. **Perception scope** reads truth-valued beliefs (ARCHITECTURE-V2 section 9).
14. **Dead ends.** In the deterministic director, a dead end makes the resisted or alternate branch storylets eligible
    under `PressurePolicy` (A-11b); an operator confirm step remains available as an optional policy.

## Round-4c amendments (ACCEPTED 2026-11-03 - binding where they conflict with the body or the round-4 amendments)

Source: finding X2 in `specs/Planning/B-170-rp-engine-holistic-analysis/FINDINGS-REMEDIATION-PLAN.md`; decisions
A-38..A-44 and invariant I-18 in `ARCHITECTURE-V2.md`.

1. **Milestones are records, not positions.** A milestone is a recorded fact with provenance. There is no curve, no
   authored milestone `Order`, no `CurveAdvance`, and no "unlock successors" effect; the "Curve" editor tab is dropped.
   Causal prerequisites live in storylet preconditions as domain facts (for example "the pair has kissed"), never as
   a milestone order.
2. **Arcs observe.** `CurveId` becomes the owning `ArcRecognizer`, and the "progression instances" of round-4
   amendment 8 are arc instances. Recognizers match milestone fact patterns and basins; selection, checks, and
   intensity never read them.
3. **No milestone intensity targets.** Intensity comes from the situation and the timeframe ceiling envelope (A-41).
4. **No re-plan proposals.** `DirectorReplanProposal` (DeadEnd / BranchSwitch) and round-4 amendment 14 are removed:
   with no curve there is nothing to re-plan. A refusal or a near-miss is a committed fact with consequences (A-40),
   and endings are basins (A-42).
5. **Pressure credit is character state.** `PressureCredit` from near-misses becomes effects on agent state (for
   example tension and attraction) through `DriftRule` entries and storylet effects; `PressurePolicy` (round-4
   amendment 4) is renamed `DriftRule` and holds no accumulator.
6. **What stays.** The evidence model for prose-originated and steer-realized milestone facts (independent channels,
   retraction windows, monotonic commit per episode, configured floors), the null-reason rule, and the debug record.

---

## 0. Verified code base (every claim below is against this tree)

| Claim | Where verified |
|---|---|
| Encounter-end gate is a single semantic event at a single hardcoded threshold | `RolePlayEngineService.cs:5786` (`_memoryOptions?.Value.EncounterEndConfidenceThreshold ?? 0.70m`) and `:5829` (`inf.Events.FirstOrDefault(x => EventId=="encounter-completed" && x.Confidence >= threshold)`) |
| Encounter-start uses the same `?? 0.70m` fallback pattern | `RolePlayEngineService.cs:5579` |
| Only one allowed event id is requested per inference call | `RolePlayEngineService.cs:5796` (`AllowedEventIds = ["encounter-completed"]`), start `:5603` (`["encounter-started"]`) |
| Keyword hard-gate after the semantic gate | `RolePlayEngineService.cs:5885-5894`; keyword list `:274-282` (`EncounterCompletionKeywords`) |
| `minIxns=4` minimum length is NOT universal — it applies only when the theme opts into `[ClimaxMode:multi-encounter]` | `RolePlayEngineService.cs:5873-5882` (guard is inside `if (isMulti)`) |
| Semantic event shape the evaluator will consume | `SemanticEventInferenceModels.cs:49-60` — `SemanticInferredEvent { EventId, Confidence(decimal 0..1), ActorName, TargetCharacterName, EvidenceSpan }` |
| Confidence is validated to [0,1] and unknown event ids fail fast | `SemanticEventInferenceService.cs:214-235` |
| The 5 stats | `CharacterStatProfileV2.cs:6-10` — `Desire, Restraint, Dominance, Loyalty, SelfRespect` |
| Stat updates come from keywords + semantic evidence, with per-turn + final-band drift caps | `RolePlayAdaptiveStateService.cs:193` (`UpdateFromInteractionAsync`), `:662` (`ApplyInferredSemanticEvidenceAsync`), `:1322` (`ApplyCappedDimensionDrift`); caps at `:23-29` (early-turn per-stat cap 2, per-turn budget 10, semantic per-turn cap 25.0, final-band high 70 / low 30) |
| Semantic mapping rows are config-backed with confidence bands | `RPThemeModels.cs:54-73` (`RPSemanticEventMapping`), `:75-88` (`RPSemanticStatMapping`) — both carry `ConfidenceMin/Max`, `Direction`, `ReasonCode`, `AttributionKey`, `Description` |
| Confidence-band gating precedent (mapping skipped when confidence outside `[ConfidenceMin, ConfidenceMax]`) | `RolePlayAdaptiveStateService.cs:906` |
| Debug-event shape the milestone evaluator must reuse | `RolePlayDebugEventRecord.cs:3-30`; persisted by `RolePlayDebugEventService.cs:45-74` (`INSERT INTO RolePlayDebugEvents …`) |
| Config/authoring precedents: UI-backed mapping editing + markdown import | `RPThemeDetail.razor:2290` (adds `RPSemanticEventMapping` in the UI); `RPThemeService.cs:2226` (`ImportFromMarkdownAsync`), `:2324` (`SyncFromMarkdownDirectoryAsync`) |
| The exact failure mode this spec must NOT repeat | `README.md` §1 (brief) + B-170 README Part 4.3b |

> The ~48-event taxonomy is **data, not code**: event ids live in `RPSemanticEventMapping` / `RPSemanticStatMapping` rows (design doc F.1 counts ~456 semantic mappings / 165 event-mapping rows; backlog B-081 line confirms "config-backed `RPSemanticEventMapping.Description` for all 165 rows"). B-175 therefore authors its achievement conditions *against that same event-id space*, and must add new event ids (reason-signal, pretence, facade) through the same DB+UI config path, never a hardcoded enum.

---

## 1. Executive decision

**Decision: Design spec adopted (brief §2 option 1).**

The milestone achievement evaluation is fully expressible as a **deterministic, evidence-based evaluator** over three input streams (semantic event stream + perception rows + reason-progress), gated by authored achievement conditions. Event-only evaluation is **not** insufficient for *achievement detection* — the insufficiency in the naive design was the *single-event, single-threshold, no-corroboration, no-retraction* formulation, which this spec replaces with structured signal fusion, retraction windows, reason-progress gating, and perception-scope checks.

There is exactly **one residual case** where the director holds judgment, and it is **not achievement declaration** — it is the **denial path (dead-end re-plan)**. That case is specified in §5 as a constrained *proposal + evidence + confirm* form. The evaluator remains the sole authority for `achieved`; the director may never declare a milestone achieved.

The alternative conclusion ("event-only evaluation insufficient; authority split specified") was **rejected** because the only director-judgment residue (re-plan) is a *control-flow* decision, not an *evidence* decision, and does not weaken the "emergent, never scripted" rule as long as the proposal/confirm form is enforced. Adopting the spec while also specifying the re-plan form (§5) is the honest, non-dodging answer.

---

## 2. The schema

All schema objects are **config rows** (DB-persisted + UI-backed; no hardcoded defaults — the no-fallback contract). Runtime state derived from them is separate and marked `runtime`.

### 2.1 `Milestone`

```
Milestone {
  Id                 : string (stable key; guid)
  CurveId            : string            // owning escalation curve (theme-authored, per-theme + per-scenario-timeline)
  Order              : int               // authored order within the curve; not an enum, not a phase
  Kind               : enum { Spark | Friction | Crossing | Discovery | Aftermath | Custom }
  IntensityTarget    : string            // intensity-profile id / rung id (state marker + intensity target ONLY; no prose payload)
  TempoHint          : string            // Linger|Steady|Push|Leap bundle name (hint to the director's beat placement, not a timer)
  Prerequisites      : Prerequisite[]    // other Milestone ids (AllOf) and/or inline EventCondition (see below); empty = root
  AchievementCondition : AchievementConditionId
  OnAchieveEffects   : OnAchieveEffect[] // curve advance, reason commit, memory write, branch open (Discovery), director checkpoint
  PerceptionScope    : PerceptionScope    // which actor/proposition this milestone is evaluated against (see 2.3)
}
```

`OnAchieveEffect` variants:
- `CurveAdvance` — mark this milestone committed; unlock successors whose prerequisites are now satisfied.
- `ReasonCommit` — promote an active reason's progress to "committed" (prevents it being silently replaced by a competitor without director action).
- `MemoryWrite` — write a milestone summary (reuse the `EncounterCompletion`-style template + async LLM enrichment pattern from B-058, not raw evidence spans).
- `BranchOpen` — for `Discovery`: open one or more arcs (pretence / complicity / stag-vixen / confrontation) as *candidate* next states; the director picks, the evaluator only opens (§7).
- `DirectorCheckpoint` — emit a checkpoint for the W2 hybrid outline (outline refresh trigger; never a prose payload).

`Prerequisite` is one of:
- `MilestoneRef { MilestoneId }`
- `EventCondition { … }` (a full `AchievementCondition` used purely as a gate, not an achievement)

### 2.2 `AchievementCondition`

```
AchievementCondition {
  Id                 : string
  FusionRule         : enum { AllOf | AnyOf | WeightedThreshold }   // default AllOf
  WeightedThreshold  : decimal 0..1                                  // used only when FusionRule == WeightedThreshold
  RequiredEvents     : RequiredEvent[]      // the primary signal (event-stream clauses)
  CorroborationSets  : CorroborationSet[]   // sets that must independently corroborate (see below)
  ReasonProgressGate : ReasonProgressGate?  // null = not reason-gated (Spark/Friction/Aftermath/Custom)
  PerceptionChecks   : PerceptionCheck[]    // who-knows-what scoping (Discovery/epistemic milestones always non-empty)
  StatSupportBands   : StatSupportBand[]    // weight-only; NEVER a sole trigger (anti-gate-rule)
  RetractionWindow   : RetractionWindow     // in abstract "beats" (see §10)
}

RequiredEvent {
  EventId            : string              // id in the config-backed event space
  MinConfidence      : decimal 0..1        // per-event floor (defaults per kind in §6 Q2)
  ActorRole / ActorId : string             // required actor (role token "Wife"|"Husband"|"OtherMan" OR explicit id); empty = any
  TargetRole / TargetId : string           // required target; empty = any
  WithinBeats        : int                 // evidence must have occurred within this many beats of evaluation (∞ = session-scope)
  Weight             : decimal             // contribution to a WeightedThreshold fusion
}

CorroborationSet {
  Id                 : string
  MinIndependentItems : int (default 2)    // how many independent evidence items must agree
  Items              : EvidenceItem[]      // candidate items: RequiredEvent, PerceptionCheck, ReasonProgressStep, or StatSupportBand
  DistinctSourcesRequired : bool (default true)  // items must come from ≥2 different streams (event vs perception vs reason), not 2 clones of the same event
}

RetractionWindow {
  LengthBeats        : int                 // how long the candidate signal must HOLD (e.g. Crossing = 2 beats)
  RetractingEventIds : string[]            // events that nullify a candidate within the window (e.g. "boundary-asserted", "resistance-reasserted")
  HoldEventIds       : string[]            // optional: events that CONFIRM the hold within the window (e.g. "guilt-aftermath", "afterglow")
}
```

Corroboration semantics (the anti-single-event rule): a `RequiredEvent` at `MinConfidence` is a **candidate**, never sufficient on its own. It must be backed by a satisfied `CorroborationSet` (≥`MinIndependentItems` distinct-source items), OR the milestone must explicitly declare `FusionRule = AnyOf` with a `CorroborationSet` requiring ≥1 — and even then a single LLM event is rejected unless a second *stream* (perception or reason) agrees. The **hard invariant**, enforced by the evaluator regardless of config: **no milestone kind except `Custom` may achieve on a single uncorroborated semantic event.**

### 2.3 `PerceptionScope` and `PerceptionCheck`

```
PerceptionScope {
  ActorId            : string             // whose knowledge this milestone concerns (Crossing → Wife; Discovery → Husband)
  PropositionId      : string             // proposition key, e.g. "the-affair-is-happening", "husband-has-discovered"
  MinBeliefLevel     : int (0..3)         // required belief order (0 = knows P; 1 = knows Y knows P; …; 3 cap; "common knowledge" = terminal)
  MinSuspicion       : decimal 0..1       // suspicion threshold when certainty flag is not required
  RequireCertainty   : bool               // true → certainty flag must be set, not just suspicion
}

PerceptionCheck {
  ActorId            : string
  PropositionId      : string
  MinSuspicion       : decimal 0..1
  RequireCertainty   : bool
  PretenceStance     : string?            // optional: must match "shows-knows"|"hides-knows"|"probes"|"feigns-innocence" (W8 deliverable)
}
```

Perception rows are a **B-174/W8 contract** (§10). B-175 consumes them read-only as evidence; it never mutates them.

### 2.4 `ReasonProgressGate` and `StatSupportBand`

```
ReasonProgressGate {
  ActiveReasonRequired : bool             // crossing: true (an ACTIVE reason must exist)
  MinProgress          : decimal 0..1     // e.g. 0.6
  ReasonId             : string?          // optional: a specific reason must be the active one; null = "whichever is active"
}

StatSupportBand {
  CharacterId        : string
  StatName           : string             // one of the 5 stats (or a future relationship dimension)
  Min / Max          : int                // inclusive band (e.g. Desire 60..100, Restraint 0..40)
  Weight             : decimal 0..1       // contribution to fusion weight; NEVER a trigger by itself
}
```

**Stat-as-support-never-trigger (hard rule):** a `StatSupportBand` may only (a) gate *eligibility* (a milestone with a band is simply not *evaluated* unless the band is in range — eligibility gate, not evidence) and (b) add *weight* to a `WeightedThreshold` fusion. It can never satisfy a `RequiredEvent`, and no milestone may declare `FusionRule = AnyOf` with a `StatSupportBand` as its only item. This is the direct anti-gate-rule constraint from the brief §1 ("using them as sole triggers recreates the 210-rule gate machinery").

### 2.5 `Evaluator` (runtime component, not config)

```
Evaluator {
  input  : EventStream      // ordered SemanticInferredEvent[] (+ interaction index + timestamp)
           PerceptionRows   // proposition-keyed belief rows (B-174/W8)
           ReasonProgress   // reason catalog progress tracks (W9)
           DirectorState    // scheduled pressures + committed achievements (read-only here)
  output : MilestoneEvaluationResult (see 2.6)
  invariants: deterministic given identical inputs (replayable); monotonic achievement; evidence-based only
}
```

### 2.6 `MilestoneEvaluationResult` (output contract)

```
MilestoneEvaluationResult {
  MilestoneId        : string
  Status             : enum { Achieved | Progress | NotAchieved }
  EvidenceBundle     : EvidenceBundle      // every clause + its verdict + the concrete evidence items (id, confidence, source stream, span)
  ProgressDelta      : decimal 0..1        // graded partial credit; Achieved ⇒ 1.0
  NearMisses         : NearMiss[]          // candidates that passed signal but failed hold/retraction/corroboration
  Reason             : string              // human-readable one-line diagnosis (for the debug surface)
  EvaluationSeed     : string              // RNG seed consumed (always present; deterministic when the same seed is replayed)
}

EvidenceBundle {
  ClauseVerdicts     : { clauseId -> { satisfied: bool, score: decimal, items: EvidenceItemResult[] } }
  FusionScore        : decimal 0..1
  GatedBy            : { reasonGate: bool, perception: bool, prerequisites: bool, retractionHeld: bool }
  Spans              : EvidenceSpan[]      // interaction index ranges + evidence text (matches SemanticInferredEvent.EvidenceSpan shape)
}

NearMiss {
  MilestoneId        : string
  CandidateEventIds  : string[]
  FailedGate         : enum { RetractionWindow | Corroboration | ReasonProgress | PerceptionScope }
  PressureCredit     : decimal 0..1        // added to the curve's friction/pressure accumulator, NOT the milestone
}
```

**Monotonic achievement:** once `Status = Achieved` is committed, the milestone id is written to a persisted `CommittedMilestones` set. Re-evaluation of that id short-circuits to `Achieved` with the stored evidence bundle. Retraction applies **only to candidates inside the retraction window before commit**; a committed milestone cannot be un-achieved by a later event (a "she pulls back after the crossing" event is evidence for a *different* milestone/arc, not a rollback).

---

## 3. Fusion / evaluation algorithm (pseudocode)

This is the SIGNAL-FUSION core, designed now and independent of B-173/B-174/W9 (§10). It is deterministic: given the same ordered event stream, perception rows, reason progress, director state, and seed, it produces the same result.

```
evaluate(session, milestone, streams, seed):
  if milestone.Id in committedMilestones:            # monotonic short-circuit
    return { Status=Achieved, EvidenceBundle=stored, ProgressDelta=1.0, ... }

  # 0. Eligibility gate (never evidence; just "is it this milestone's turn")
  if not allPrerequisitesSatisfied(milestone.Prerequisites):
    return NotAchieved(reason="prerequisites")
  if not statBandsInRange(milestone.StatSupportBands):   # bands are ELIGIBILITY only here
    return NotAchieved(reason="stat-band-eligibility")

  # 1. Assemble the candidate event set over the configured window
  candidates = streams.events
      .where(e -> matchesEventId(e, milestone.condition.RequiredEvents))
      .where(e -> e.confidence >= perEventFloor(e.eventId))
      .where(e -> actorTargetMatch(e, milestone.condition.RequiredEvents))
      .where(e -> withinBeats(e, milestone.condition))

  # 2. Per-clause scoring
  clauseVerdicts = {}
  for clause in milestone.condition.RequiredEvents:
      hit = bestMatchingCandidate(clause, candidates)     # highest-confidence in-window match
      score = hit ? hit.confidence : 0
      clauseVerdicts[clause] = { satisfied = hit != null, score, items=[hit] }

  # 3. Corroboration (distinct-source rule)
  for set in milestone.condition.CorroborationSets:
      contributors = []
      for item in set.Items:
          if item is event:      contributors += matchingEvents(item)
          elif item is perception: contributors += perceptionRowsMatching(item)
          elif item is reason:   contributors += reasonStepsMatching(item)
          elif item is statBand: contributors += statBandsInRangeMatching(item)   # weight only, still counts as a SOURCE
      distinctSources = distinctBy(sourceKind, contributors)
      set.satisfied = distinctSources.count >= set.MinIndependentItems
                    and (not set.DistinctSourcesRequired or distinctSources.count >= 2)
      clauseVerdicts[set] = { satisfied=set.satisfied, score=distinctSources.count/set.MinIndependentItems, items=contributors }

  # 4. Retraction / hold (the near-miss rule)
  retractionHeld = true
  for event in candidates:
      later = streams.events.after(event).within(milestone.condition.RetractionWindow.LengthBeats)
      if later.any(e -> e.eventId in milestone.condition.RetractionWindow.RetractingEventIds):
          retractionHeld = false
          nearMisses += { candidate=[event], failedGate=RetractionWindow, pressureCredit=0.5 }
      elif milestone.condition.RetractionWindow.HoldEventIds is not empty
           and not later.any(e -> e.eventId in HoldEventIds):
          # only when hold events are authored and none arrived: treat as unconfirmed (near-miss)
          retractionHeld = false
          nearMisses += { candidate=[event], failedGate=RetractionWindow, pressureCredit=0.4 }

  # 5. Fusion (AllOf / AnyOf / WeightedThreshold)
  fusionScore, fusionSatisfied = fuse(milestone.condition.FusionRule,
                                      milestone.condition.WeightedThreshold,
                                      clauseVerdicts)

  # 6. Reason-progress gating (crossing: active reason + sufficient progress)
  reasonGateOk = true
  if milestone.condition.ReasonProgressGate != null:
      gate = milestone.condition.ReasonProgressGate
      active = streams.reasonProgress.activeReason()        # top committed progress that also passes its plausibility gate
      if gate.ActiveReasonRequired and active == null: reasonGateOk = false
      if gate.ReasonId != null and active?.id != gate.ReasonId: reasonGateOk = false
      if active.progress < gate.MinProgress: reasonGateOk = false
      if not reasonGateOk: nearMisses += { failedGate=ReasonProgress, pressureCredit=0.3 }

  # 7. Perception-scope check (right actor, right proposition, right belief level)
  perceptionOk = all(milestone.PerceptionChecks, p -> streams.perception.satisfies(p))

  # 8. Verdict
  gated = retractionHeld and reasonGateOk and perceptionOk
  if fusionSatisfied and gated:
      commit(milestone)                                  # monotonic: write to CommittedMilestones + evidence bundle
      return { Status=Achieved, EvidenceBundle=build(fusionScore, clauseVerdicts, gatedBy), ProgressDelta=1.0, NearMisses=[] }

  if fusionScore > 0 and not fusionSatisfied:
      # graded partial: near-miss = friction, not crossing
      credit = fusionScore * (reasonGateOk ? 0.6 : 0.3) * (perceptionOk ? 1.0 : 0.0)
      emitPressure(milestone, credit)                    # feeds the director's pressure accumulator; does NOT declare achievement
      return { Status=Progress, ProgressDelta=credit, NearMisses=nearMisses }

  return { Status=NotAchieved, ProgressDelta=0, NearMisses=nearMisses }
```

**Key properties, restated:**
- **Corroboration before fusion** — a lone high-confidence event cannot satisfy a condition whose corroboration set demands distinct sources.
- **Retraction before commit** — a candidate that does not HOLD through the window becomes a near-miss (`Progress`/friction), never `Achieved`.
- **Reason + perception are gates, not signals** — they can *block* achievement but never *cause* it; only the event/corroboration fusion produces the positive signal. This keeps "no reason, no crossing" (§F.3) and "discovery is husband's knowledge" (§F.7) as hard constraints without letting them fire alone.
- **Stats are weight/eligibility only** — step 0 and step 3; never step 8's positive trigger.

---

## 4. Director-vs-evaluator authority split

| Decision | Owner | Constraint |
|---|---|---|
| Is milestone `M` **achieved**? | **Evaluator only** | Never the director. No director-only declaration exists. |
| Schedule a *pressure event* (coincidence, opportunity, temptation beat) that *tends toward* `M` | Director | Allowed; pressure is not evidence. |
| Skip a milestone / jump the curve | Director **cannot**; only the **operator steer** can (round-3 A3: steer always wins) | A steer-induced skip is a *curve mutation*, not an achievement declaration; it is recorded as `MilestoneSkippedBySteer` debug record with the steer text. |
| Declare the curve **dead-ended** (a milestone never achieves) and **re-plan** | Director proposes; **evaluator confirms the "never achieved" evidence**; operator is notified | See constrained form below. |

**The one residual director-judgment case (denial path) — constrained form.** When a milestone has been `NotAchieved` for a configurable number of beats (`DeadEndBeats`, config) AND its curve is not optional, the director may *propose* a re-plan. The proposal is structurally incapable of declaring achievement:

```
DirectorReplanProposal {
  Kind              : enum { DeadEnd | BranchSwitch }
  MilestoneId       : string
  EvidenceBundle    : MilestoneEvaluationResult   // the evaluator's own NotAchieved bundle, attached verbatim
  ProposedAction    : string                       // e.g. "switch to denial arc", "reduce curve target intensity"
  Reason            : string                       // why pressure failed (e.g. "no reason ever activated")
}

# Confirm step (operator or a configured policy):
ConfirmReplan(proposal) -> accepted | rejected | revised
```

The proposal **cannot** set `Status = Achieved` on any milestone; it can only mutate the *curve/director plan* going forward. This preserves emergence: the director may never write "it happened" without the evaluator's evidence; it may only say "this path is not going to happen, let's route elsewhere." (This is the design-doc F.3 "explicit never-crosses ending only when authored" plus the dead-end re-plan, made concrete.)

Steering note (round-3 A3): a steer that contradicts the plausibility gate does **not** route through the evaluator at all — it mutates the curve and the director "rationalizes a reason retroactively" (F.3). The evaluator is a *detector of what the story did*, not a *gatekeeper of what the operator wanted*; the two are deliberately separate so steer always wins without corrupting the evidence model.

---

## 5. Answers to the brief's 9 design questions

### Q1. Authoring vs evaluation
- **Authoring** = defining *what to look for*. It reuses the existing config surfaces: the theme editor (`RPThemeDetail.razor` already edits `RPSemanticEventMapping` at `:2290`) and the markdown import path (`RPThemeService.cs:2226 ImportFromMarkdownAsync`, `:2324 SyncFromMarkdownDirectoryAsync`). A milestone/curve editor is a *new page/tab* over the same persistence + import machinery, and the curve is authored as `Milestone` + `AchievementCondition` rows (a markdown `## Curve` / `### Milestone` section, mirroring the `ThemeDefinitaions` corpus convention).
- **Evaluation** = *did it happen*, a pure runtime function (`MilestoneEvaluatorService`) that reads the authored rows + the three streams and produces `MilestoneEvaluationResult`. The two are strictly separated: authored data is static per curve version; evaluation is deterministic per event stream. Editing a milestone changes future evaluations but never retroactively rewrites history (versioned rows, like the v2/v3/v4 theme pattern).

### Q2. Minimum evidence bar per milestone kind
Defaults (all config, overridable per milestone; the floor can only be raised, never lowered below the kind minimum):

| Kind | Default MinConfidence (per RequiredEvent) | Default corroboration | Default retraction window |
|---|---|---|---|
| Spark | 0.65 | ≥2 distinct sources | 1 beat |
| Friction | 0.65 | ≥2 distinct sources | 1 beat |
| Crossing | 0.80 | ≥2 distinct sources **+ reason-progress gate** | 2 beats |
| Discovery | 0.80 | ≥2 distinct sources **+ perception check** | 2 beats |
| Aftermath | 0.70 | ≥2 distinct sources | 1 beat |
| Custom | author-specified (≥0.50) | author-specified (may be 1 source, but a lone event still needs a non-event corroborator) | author-specified |

The **hard floor**: no kind except `Custom` may achieve on a single uncorroborated semantic event (§2.2 invariant). Actor/target roles must match exactly (role token or id); a crossing authored as `ActorRole=Wife, TargetRole=OtherMan` does not fire from a husband-perspective narration of the same act.

### Q3. Near-miss modeling
A "break did not hold" is modeled by the **retraction window** (§2.2, §3 step 4). `resistance-breaks` (crossing candidate) followed within `LengthBeats` by `boundary-asserted` → the candidate is nullified, recorded as `NearMiss { failedGate=RetractionWindow, pressureCredit≈0.5 }`, and the milestone returns `Progress` (friction) not `Achieved`. The near-miss's `pressureCredit` is fed to the director's **friction accumulator**, which is what makes the director *escalate pressure* on the next beat — this is exactly "near-miss = friction, not crossing" made concrete: the story learned resistance reasserted, and the pressure rises instead of the curve jumping.

### Q4. Reason-progress gating
- **Active reason** = the reason with the highest *committed* progress that also passes its own plausibility gate (W9's reason catalog); ties break by the reason-fit score, then by authored priority. A `ReasonProgressGate.ReasonId` may pin a specific reason.
- **Progress measurement** = accumulated progress from reason-signal semantic events (e.g. `neglect-felt-by-wife`, `suffocation-felt`, `unappreciated`, `rediscovered-desire` — F.3's new event ids), each contributing a config `delta` gated by the existing `ConfidenceMin/Max` band mechanism (`RolePlayAdaptiveStateService.cs:906`), subject to a per-turn cap (reuse `_semanticEvidencePerTurnCap` pattern).
- **Competing reasons** = only the active reason gates the crossing; a second reason with high-but-not-top progress contributes as a *near-miss/corroboration source*, never as a competing gate. If two reasons genuinely compete, the one that committed first wins until it is explicitly re-planned (anti-thrash: the reason commit is sticky, mirroring the retired active-scenario lock's lesson — commit once, switch only via director action).
- **Perfect-marriage path** = `ActiveReasonRequired=true` but no seeded reason has fired yet: progress starts at 0 and accumulates *from scratch* via reason-signal events. The evaluator simply returns `NotAchieved(reason="no active reason")` until a reason crosses `MinProgress`; meanwhile the director's pressure budget escalates (F.3 deadlock handling, round-3 A2). There is no "cheat" that lets a perfect marriage cross without a built reason.

### Q5. Perception scope per milestone
- **Crossing** checks the **wife's private knowledge**: a private proposition `"the-transgression-occurred"` scoped to `ActorId=Wife`, `MinBeliefLevel=0`, `RequireCertainty=true`. It does **not** require the husband to know. The evaluator reads the wife's perception rows, so a crossing is evaluated against what the *wife* knows happened, independent of the husband's ignorance.
- **Discovery** checks the **husband's perception rows** for `"the-affair-is-happening"` with `MinSuspicion` (he can *suspect* without certainty) or `RequireCertainty=true` for a hard discovery. The pretence layer (`PretenceStance`) may further refine it (`hides-knows` = he discovered but pretends not to — a *branch*, not the same as plain discovery).
- **Spark/Friction** are usually `PerceptionScope`-free (they concern the wife↔other-man dyad's events, not knowledge asymmetry); **Aftermath** may scope to the husband if it is a "he learns the consequence" milestone.

### Q6. Stat-band contribution
Stats are **eligibility + weight, never sole trigger** (§2.4, §3 steps 0/3). A band can (a) suppress evaluation when out of range, and (b) add `Weight` to a `WeightedThreshold` fusion. It can never satisfy a `RequiredEvent`, and no `AnyOf` fusion may list only stat bands. This is the anti-gate-rule requirement: the 210 `NarrativeGateRule` rows (B-170 README Part 2.5) were stat-threshold decision-makers; B-175 demotes stats to *support* so no gate threshold ever decides a milestone again.

### Q7. Replay/observability — the debug record
Every evaluation emits **one `RolePlayDebugEventRecord`** (matching the existing shape `RolePlayDebugEventRecord.cs:3-30`, persisted by `RolePlayDebugEventService.cs:45-74`, queryable by the `rp-session-debug` workflow):

```
EventKind = "MilestoneEvaluated"
Severity  = "Info"
ActorName = milestone.ActorId (the scoped actor, if any)
Summary   = "{MilestoneId} {Kind} -> {Status} (fusion={fusionScore}, gated={reason,perception,retraction})"
MetadataJson = {
  milestoneId, kind, curveId, order,
  status, fusionScore, progressDelta,
  clauseVerdicts: { clauseId: { satisfied, score, items: [ {eventId, confidence, sourceStream, evidenceSpan} ] } },
  nearMisses: [ { candidateEventIds, failedGate, pressureCredit } ],
  gatedBy: { reasonGate, perception, prerequisites, retractionHeld },
  evaluationSeed,
  beatOrdinal, interactionIndexRange
}
```

The `rp-session-debug` workflow works unchanged because the record is the same `RolePlayDebugEventRecord` class; only the `EventKind` string and `MetadataJson` payload are new. Replay determinism: given the persisted seed and the ordered streams, re-running the evaluator reproduces `clauseVerdicts` and `fusionScore` exactly (the LLM events are inputs, not re-invoked during evaluation).

### Q8. Time windows under B-173
All windows (`WithinBeats`, `RetractionWindow.LengthBeats`, `DeadEndBeats`) are denominated in **abstract "beats"**, where **1 beat = 1 narrated moment** (B-173's sub-unit of a duration step; the successor of the current per-turn cursor — today `TurnCountInPhase` in `RolePlayAdaptiveStateService`/`RolePlayEngineService` increments once per real turn, which becomes the *step* count under B-173). The mapping rule to clock duration is B-173's deliverable and is applied in **one place only** (see §10). The achievement *logic* is clock-agnostic and buildable before B-173 lands.

### Q9. Denial path (never achieves)
A milestone that never achieves does **not** block the curve forever. After `DeadEndBeats` of `NotAchieved`, the director may propose a **dead-end re-plan** (§4 constrained form), which the evaluator confirms on evidence and the operator (or a configured policy) accepts. Options after confirm: switch to a denial arc (F.2's "denial is a real path"), lower the curve's intensity target, or — if authored — end the run ("explicit never-crosses ending only when authored", F.3). The curve is **never silently blocked**: either a re-plan fires, or an authored terminal exists, or the operator extends. "No reason ever fired" is surfaced as a `NotAchieved(reason="no active reason")` evaluation, not a hang.

---

## 6. Epistemic milestones + branch semantics (design doc F.7.6)

**"Husband has discovered" is an epistemic milestone**, not an event milestone. Its `AchievementCondition` is authored over **perception rows + pretence evidence**, not over a single `discovery` semantic event:

```
Milestone {
  Id = "m-discovery", Kind = Discovery,
  PerceptionScope = { ActorId = "Husband", PropositionId = "the-affair-is-happening",
                      MinSuspicion = 0.70, RequireCertainty = false }
  AchievementCondition = {
    FusionRule = AllOf,
    RequiredEvents = [ { EventId = "near-discovery" | "excuse-cover" | "lying-to-husband",
                         MinConfidence = 0.80, ActorRole = "Husband" } ],
    CorroborationSets = [ { MinIndependentItems = 2, DistinctSourcesRequired = true,
                            Items = [ PerceptionCheck{ "the-affair-is-happening", MinSuspicion=0.70 },
                                      RequiredEvent{ "near-discovery", MinConfidence=0.80 },
                                      RequiredEvent{ "probing-behavior", MinConfidence=0.70 } ] } ],
    PerceptionChecks = [ { ActorId="Husband", PropositionId="the-affair-is-happening", MinSuspicion=0.70 } ],
    RetractionWindow = { LengthBeats=2, RetractingEventIds=["facade-holds","alibi-believed"] }
  }
}
```

Key points:
1. **Perception rows are evidence**, not just a gate — discovery is *evaluated* against the husband's belief rows (suspicion crossing a threshold, or the certainty flag flipping). The existing `near-discovery` / `excuse-cover` / `lying-to-husband` events (F.7.5) corroborate; they do not alone declare discovery.
2. **Pretence stances are a branch selector, not a separate achievement.** `he-knows-he-pretends` (`hides-knows`), `she-knows-he-knows-both-pretend` (`mutual-facade`), and `common-knowledge` (confrontation/complicity) are *distinct outcomes of the same discovery milestone*, differentiated by the pretence layer + belief levels (0..3, recursion cap 3, "common knowledge" terminal — F.7.2). The evaluator reports *which* epistemic state was reached; the director chooses the arc.
3. **Discovery-as-branch, never a terminal.** `OnAchieveEffects` for a Discovery milestone contains `BranchOpen` effects that *open* candidate arcs (denial / silent-cuckold / mutual-facade / confrontation / stag-vixen). Opening is the evaluator's job (it proved the epistemic state); *choosing* among the opened arcs is the director's job (it has the disposition/compatibility data). Discovery never *ends* the curve; it forks it.
4. **The husband's inner life stays emergent** (Q3 core, E3 Option B): the evaluator only *detects* what the perception rows say; it does not schedule the reveal. The director adds suspicion pressure; the reveal emerges from the perception leak.

---

## 7. Failure-mode walkthrough

### FM-0. The naive single-event trigger walked through the new evaluator (the mandatory one)
The current `encounter-completed` gate (`RolePlayEngineService.cs:5786` + `:5829` + `:5887`) fires on **one** `encounter-completed` semantic event at `>= 0.70` plus a keyword substring in the evidence span. Feed it through the B-175 evaluator as a hypothetical `Crossing` milestone with a single `RequiredEvent{encounter-completed, MinConfidence=0.70}` and **no** corroboration set:

1. **Single event** → the evaluator's §2.2 invariant rejects it: no `CorroborationSet` of ≥2 distinct sources, and `Crossing` cannot achieve on one event. **Fails at corroboration.**
2. **No retraction** → even if the event were accepted, the 2-beat retraction window requires the crossing to HOLD; a following `boundary-asserted` (she pulls back) nullifies it → near-miss/friction. The naive gate has no such notion and would have already fired. **Fails at retraction.**
3. **No reason gating** → `Crossing` requires `ReasonProgressGate` (active reason + `MinProgress`); the naive gate has no reason model, so "crossing" could fire on a purely mechanical `encounter-completed` with no WHY. **Fails at reason gate.**
4. **No perception check** → the naive gate is actor-agnostic and scope-blind; the evaluator requires the crossing to be evaluated in the wife's private scope. **Fails at perception.**
5. **Hardcoded threshold** → `?? 0.70m` is a no-fallback violation (B-171); the evaluator's floors are config rows with a kind minimum, missing config fails fast. **Fails the no-fallback contract.**

Conclusion: the naive gate fails all five independent requirements; it would be `NotAchieved` by the evaluator, which is the point.

### FM-1. LLM overconfidence on a single mention ("he came inside her" in a flashback)
A high-confidence `encounter-completed` event appears in a *memory/flashback* narration, not a live act. The evaluator's **corroboration** (distinct-source ≥2) and **`WithinBeats` scoping** reject it: the flashback is one source, no perception row or reason step corroborates, and it's outside the window. The naive gate would fire on the keyword `"came"` + 0.8 confidence regardless of narration context.

### FM-2. Two LLM events double-firing the same act (same inference split into two events)
The semantic inference returns both `resistance-breaks` and `encounter-completed` for the same turn. The evaluator's **`DistinctSourcesRequired`** rule refuses to count two events from the *same* stream/inference as two independent sources; a perception row or reason step must still agree. This prevents "two correlated LLM outputs = corroborated" self-dealing.

### FM-3. Stat threshold as a decision-maker (the 210-rule regression)
A milestone authored as `FusionRule=AnyOf` with only `StatSupportBand{Desire>=70, Weight=1}`. The evaluator's **§2.4 hard rule** rejects the config at validation time: a stat band can never be the sole `AnyOf` item, and no milestone may achieve on stats alone. The 210-gate disease cannot be re-authored into the new model.

### FM-4. Director declares "it happened" to keep the story moving
The director writes `Status=Achieved` directly. The **authority split (§4)** makes this a structural non-starter: the `MilestoneEvaluationResult` is produced only by the evaluator, and the only director path into the milestone set is the `DirectorReplanProposal`, whose `Kind ∈ {DeadEnd, BranchSwitch}` cannot set `Achieved`. A debug record `MilestoneDeclaredWithoutEvidence` is emitted if such a write is ever attempted (defense-in-depth guard).

### FM-5. A committed crossing later un-committed by a retraction ("she regrets it")
After a valid crossing commits, a later `boundary-asserted`/`guilt-regret` event arrives. **Monotonic achievement** (§2.6) means the commit is locked; the later event is evidence for the *Aftermath* or a *return-to-marriage* arc, not a rollback. Without monotonicity, a single late event could oscillate the curve backwards and reintroduce thrash.

---

## 8. Decision record

| Decision | Choice | Why / rejected alternative |
|---|---|---|
| Achievement authority | **Evaluator only** | Rejected director-only declaration: it reintroduces scripted progression (brief §1 "director overreach"). |
| Residual director judgment | **Denial-path re-plan only**, constrained proposal+confirm | Rejected "director may declare achieved in hard cases": no such case survives the evidence model. |
| Single-event achievement | **Never** for non-Custom kinds | The naive 0.70 gate is the anti-pattern (FM-0). |
| Stats in the evaluator | **Eligibility + weight only** | Rejected stat-threshold triggers (210-gate regression, FM-3). |
| Reason/perception in the evaluator | **Gates, not signals** | Rejected "reason alone can fire crossing": it would recreate a hidden script; "no reason, no crossing" is a block, not a trigger. |
| Retraction | **Window + hold, pre-commit only** | Rejected post-commit rollback (thrash, FM-5). |
| Discovery | **Epistemic milestone + branch-open** | Rejected "discovery = single event": ignores perception/pretence (F.7). |
| Temporal units | **Abstract beats, mapped by B-173** | Rejected clock-denominated windows now: B-173 unresolved; beats keep the evaluator buildable (§10). |
| Config/no-fallback | **All floors/corridors are config rows** | The `?? 0.70m` fallback is a known violation (B-171); B-175 does not reintroduce any hidden default. |
| Fusion logic dependency | **Independent of B-173/B-174/W9** | Round-3 B3: B-175 bounds W2/W9; signal fusion is target-independent. |

---

## 9. Cross-gate interface contracts (clean contracts, not waits)

These are stated as **assumptions B-175 makes** so it can be coded now; each downstream spec (B-173/B-174/W9) must honor them or flag a re-scope.

### B-175 REQUIRES from B-173 (time-window units)
1. A **monotonic, per-session "beat ordinal"** that increments **exactly once per narrated moment** (B-173's sub-unit of a duration step; a step = one generation batch that may contain 0..N moments), regardless of how much simulated clock time the containing step advances. This is the successor to today's once-per-real-turn counter (currently `TurnCountInPhase` in `RolePlayEngineService`/`RolePlayAdaptiveStateService`).
2. A **`durationPerBeat` mapping** (Tempo → clock duration), applied by B-175 in exactly one place: rendering human-readable window labels ("≈ within N hours") in authoring UI and feeding the director's timeline pressure. The evaluator's achievement logic consumes only the beat ordinal, never clock duration.
3. **Mapping rule** (B-175's contract, not B-173's burden): `window_in_clock_time = window_in_beats × durationPerBeat(currentTempo)`, computed for display/pressure only; a retraction/corroboration window is *defined* in beats and is intentionally tempo-independent so a Linger beat and a Leap beat both count as "one narrated moment" for hold semantics. (This is the "abstract duration unit" the brief Q8 demands, with the mapping rule stated.)

### B-175 REQUIRES from B-174 (event/perception-row semantics as evidence)
1. **`SemanticInferredEvent`** remains the evidence atom: `{ EventId, Confidence∈[0,1], ActorName, TargetCharacterName, EvidenceSpan }` (current shape `SemanticEventInferenceModels.cs:49-60`). B-175 consumes it read-only; it adds no new required fields.
2. **Perception rows** must be **proposition-keyed** with `{ ActorId, PropositionId, Suspicion∈[0,1], CertaintyFlag, BeliefLevel∈[0,3], PretenceStance }`, per F.7.1–F.7.3. B-175 reads these as evidence for `PerceptionCheck` / `PerceptionScope`; it never writes them.
3. The event-id space stays **config-backed** (no hardcoded enum); new reason-signal and pretence event ids are authored through DB+UI, which B-175's achievement conditions reference by id.

### B-175 REQUIRES from W9 (reason-progress model)
1. A **reason catalog** with per-reason **progress tracks** and a **plausibility gate** (F.3), exposing `activeReason()` (highest committed progress that passes its gate) and `progress(reasonId) ∈ [0,1]`.
2. **Reason-signal events** (neglect/suffocation/unappreciated/rediscovered-desire, …) that advance progress through the same `ConfidenceMin/Max` band mechanism (`RolePlayAdaptiveStateService.cs:906`).
3. **Sticky reason commit** + deadlock escalation (round-3 A2) — B-175's `ReasonCommit` effect and `DeadEndBeats` denial path depend on it.

### Direction of influence (explicit)
**B-175 BOUNDS W2 and W9, not the reverse** (round-3 B3). W2 (director) consumes the evaluator's output contract and may not declare achievement; W9 (reason model) supplies the reason-progress gate that B-175's crossing conditions reference. B-175 does not wait for either to be fully specified to define its signal-fusion core.

---

## 10. Config-surface inventory + acceptance criteria

### Config-surface inventory (DB-persisted + UI-backed; no-fallback contract)

| Surface | Contents | UI home |
|---|---|---|
| Escalation curve | per-theme/per-timeline `Milestone[]` with order, kind, intensity target, tempo hint, prerequisites | new "Curve" tab on the theme editor |
| Milestone | all `Milestone` fields | same tab, milestone editor |
| Achievement condition | `RequiredEvents`, `CorroborationSets`, `RetractionWindow`, `FusionRule`, `WeightedThreshold`, `PerceptionChecks`, `ReasonProgressGate`, `StatSupportBands` | milestone editor (condition builder; reuse the existing event-picker + confidence-band controls already used for `RPSemanticEventMapping` at `RPThemeDetail.razor:2290`) |
| Evaluator policy | per-kind default floors (§6 Q2), `DeadEndBeats`, `EvaluationSeed` source | settings page |
| Markdown import | `## Curve` / `### Milestone` blocks → curve/milestone/condition rows | import command (reuse `RPThemeService.cs:2226` pattern) |
| Reason catalog (W9-owned) | reason ids referenced by `ReasonProgressGate` | W9's editor; B-175 references by id |
| Perception propositions (W8-owned) | proposition ids referenced by `PerceptionScope` | W8's editor; B-175 references by id |

### Acceptance criteria (measurable)

1. **Replayable determinism** — same seed + same ordered event/perception/reason streams ⇒ identical `MilestoneEvaluationResult` (clause verdicts, fusion score, near-misses) across runs.
2. **Evidence-based, non-director declaration** — no code path can set `Achieved` outside the evaluator; `MilestoneDeclaredWithoutEvidence` guard fires on any attempt; zero director-only achievements in a full run.
3. **Graded partial achievement** — a near-miss returns `Progress` with `0 < ProgressDelta < 1` and a nonzero `NearMisses` list; no boolean cliff.
4. **Retraction works** — `resistance-breaks` + `boundary-asserted` within the window yields `Progress`/`NearMiss`, not `Achieved`.
5. **Reason gating works** — no crossing without `activeReason() && progress >= MinProgress`; perfect-marriage path stays `NotAchieved` until a reason is built.
6. **Perception scoping works** — crossing evaluates against wife rows only; discovery against husband rows only; a husband-ignorant crossing does not leak into discovery.
7. **Stat anti-gate** — a milestone authored with a stat-band-only `AnyOf` is rejected at validation time.
8. **Observability** — every evaluation emits exactly one `MilestoneEvaluated` `RolePlayDebugEventRecord` with `clauseVerdicts` + evidence spans, queryable via the existing `rp-session-debug` workflow.
9. **Config-only** — every floor/corridor/window is a persisted config row; missing config fails fast with a diagnostic (no `?? default`).
10. **Monotonicity** — a committed milestone re-evaluates to `Achieved` with its stored bundle and is never rolled back.

---

## 11. Cheap-path comparison

| | Naive single-event trigger (baseline) | B-175 evaluator |
|---|---|---|
| What it is | One LLM event + one threshold + keyword gate (`RolePlayEngineService.cs:5786/5829/5887`) | Authored condition + corroboration + retraction + reason gate + perception scope + stat weight |
| Failure modes | Single-event fragility, no retraction, no reason gating, no perception, hardcoded threshold (FM-0) | All five addressed structurally |
| Determinism/replay | LLM-only, no evidence bundle | Deterministic given streams + seed; full evidence bundle |
| Config surface | One threshold (currently hardcoded `?? 0.70m`; B-171) | Full curve/condition/evaluator config, DB+UI |
| Observability | `EncounterBoundaryAdvanced` debug event with raw confidence + span only | `MilestoneEvaluated` with clause verdicts + spans + near-misses |
| Graded outcome | Boolean fire/no-fire | Achieved / Progress / NotAchieved with `ProgressDelta` |

**Effort estimate (rough, rolled up before Stage 2):**
- **Cheap path** (fix the 0.70 gate in place): ~1–2 days — but it is B-171's scope (threshold config only) and does **not** deliver any of the emergent/corroboration/reason/perception properties. It is a stopgap, explicitly not a substitute.
- **This spec (B-175 implementation)**: ~2–4 weeks for schema + evaluator service + condition builder UI + markdown import + debug records + tests, spread across the milestone/condition/reason/evaluator config and the evaluator runtime. The evaluator core (fusion + retraction + monotonicity) is ~1 week once the schema lands; the UI/import surface is the larger share. This is a **new-core build**, justified against the cheap path because the cheap path cannot express corroboration, retraction, reason gating, or perception scoping at all — the properties the operator's "active reason + resistance-breaks" question actually requires.

---

## 12. Open items / facts not yet verifiable (blockers for a coder, not for this spec)

1. **W8's exact perception-row schema** (proposition keys, belief-level enum, pretence-stance vocabulary) — assumed in §2.3/§9; B-174 must confirm the field names. The evaluator is written against the *contract*, not the final class.
2. **W9's reason-progress API surface** (`activeReason()`, `progress(id)`) — assumed in §2.4/§9.
3. **B-173's beat-ordinal name** — B-175 refers to it as "beat ordinal"; the final name comes from B-173. The achievement logic is unaffected by the name.
4. **`rp-session-debug` is a UI/CLI workflow outside the .cs tree** — verified the `RolePlayDebugEventRecord`/`RolePlayDebugEventService` write path only; the exact debug-surface component was not located in a `.cs` grep (it is referenced by the epic as the existing workflow and consumes the same table).
5. **Event-id space exact size** ("~48 events" / "165 mapping rows" / "456 semantic mappings") is taken from design-doc F.1 + backlog B-081; the authoritative count lives in the DB, not code, so it is not independently re-counted here.
