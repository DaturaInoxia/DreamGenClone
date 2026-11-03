# B-175 - Milestone Achievement Evaluation (Research Brief)

| Field | Value |
|---|---|
| Backlog | B-175 |
| State | `designed` (research item; deliverable = this folder's design spec) |
| Parent epic | B-170; design doc section F.2 / F.3 |
| Origin | Operator question 2026-11-02: "my only concern is 1. active reason + resistance-breaks event - how milestones are set and how they are determined to be achieved. Does this need its own deep dive?" |
| Gate | RP-engine change gate applies: no code until plan + operator confirmation |
| Relation | Parallel-friendly with B-173/B-174; W2 (director) and W9 (reason model) consume its spec |

Deliverable: `DESIGN-SPEC.md` (2026-11-03).

## 1. Why this item exists

The escalation curve only works if "milestone achieved" is evaluated correctly. The naive
formulation ("crossing = active reason + resistance-breaks event") has failure modes that would
reintroduce scripted progression in disguise:

- **Single-event fragility.** One LLM semantic inference at 0.55 confidence could fire a
  crossing. The current engine already has this disease: `encounter-completed` fires at a
  single 0.70 threshold (`RolePlayEngineService.cs:5786`) with a keyword hard-gate.
- **No retraction handling.** `resistance-breaks` can be followed by `boundary-asserted` (she
  pulls back). A crossing that doesn't HOLD is a near-miss, not a milestone.
- **Reason ambiguity.** "Active reason" needs a definition: which reason is active, how
  progress is measured, and what happens when two reasons compete.
- **Director overreach.** If the director can declare a milestone achieved without evidence,
  the "emergent, never scripted" rule (Q3 core) is dead. Authority must be split explicitly.
- **Stat thresholds as decision-makers.** Stats are noisy proxies; using them as sole triggers
  recreates the 210-rule gate machinery. They should gate eligibility and add weight, never
  decide alone.
- **Perception scopes.** Crossing is the wife's private knowledge; discovery is the husband's.
  The evaluator must check the RIGHT perception scope per milestone.

## 2. Decision criteria (what "done" means)

The research concludes with ONE of:

1. **Design spec adopted.** A milestone + achievement-condition schema and an evaluator design
   that is: deterministic given the event stream (replayable with seeded RNG), evidence-based
   (no director-only declaration), config-backed (DB + UI, no hardcoded defaults), observable
   (every evaluation emits a debug record with evidence spans), and graded (partial achievement
   builds pressure instead of a boolean cliff). Acceptance: schema + evaluator pseudocode +
   failure-mode walkthrough passes design review.
2. **Event-only evaluation insufficient; authority split specified.** The research names the
   cases where director judgment is required, and specifies the constrained form it takes
   (proposal + evidence bundle + confirm), so emergence is preserved.

## 3. Scope: the schema the spec must define

- **Milestone**: Id, curve, order, kind (Spark/Friction/Crossing/Discovery/Aftermath/Custom),
  intensity target, tempo hint, prerequisites (milestones OR event conditions), achievement
  condition, on-achieve effects (curve advance, reason commit, memory write).
- **Achievement condition**: required events (event id, min confidence, actor/target roles,
  corroboration sets, retraction window), reason progress (min progress, active-reason
  required), perception checks (who knows what), stat support bands (weighted, never sole
  trigger), fusion rule (AllOf / AnyOf / weighted threshold).
- **Evaluator**: input = event stream + perception rows + reason progress + director state;
  output = achieved / progress-delta / not-achieved, each with an evidence bundle. Monotonic
  achievement (achieved stays achieved) with near-miss tracking.
- **Director authority split**: evaluator decides achievement; the director schedules pressure
  events but cannot declare a milestone achieved. If the research shows cases where this is
  insufficient, specify the proposal/confirm form.

## 4. Design questions the spec must answer

1. How are milestones AUTHORED (editor UX + markdown import) vs how are they EVALUATED?
2. What is the minimum evidence bar for each milestone kind? (Corroborating events, confidence
   floors, actor/target matching, evidence spans.)
3. How are near-misses modeled? (Retraction windows, "break did not hold" -> friction, not
   crossing.)
4. How does reason progress gate crossing? (Active-reason definition, progress measurement,
   competing reasons, the "perfect marriage" path where the reason must be built from scratch.)
5. Which perception scope does each milestone check? (Crossing = wife's private knowledge;
   discovery = husband's perception rows.)
6. How do stat bands contribute? (Eligibility + weight, never sole trigger - anti-gate-rule
   requirement.)
7. Replay and observability: what does a milestone-evaluation debug record contain?
8. Time windows under B-173: "within K beats" must map to clock durations once the clock design
   lands (the spec should define windows in abstract duration units and state the mapping rule).
9. Failure behavior: a milestone that never achieves - is the curve blocked forever, or does
   the director declare a dead-end and re-plan? (This is the denial path.)

## 5. Dependencies and budget

- Inputs from other research: B-173 (time-window units), B-174 (event/perception semantics),
  W9 (reason-progress model). The SIGNAL-FUSION logic is independent of all three and can be
  designed now.
- No code. Output: this folder's design spec (schema + evaluator + failure-mode walkthrough).
- Timebox: 1-2 research sessions; the naive-trigger baseline (current encounter gate) is the
  comparison point for "is this better".
