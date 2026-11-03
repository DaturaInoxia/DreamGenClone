# B-173 - Continuous World Clock: Redefine What a Turn Is (Research Brief)

| Field | Value |
|---|---|
| Backlog | B-173 |
| State | `designed` (research complete; deliverable = this folder's design spec) |
| Parent epic | B-170 (`specs/Planning/B-170-rp-engine-holistic-analysis/README.md`) |
| Operator decision | 2026-11-02: adopt a continuous world clock (design doc E1, Option B) and redefine the turn to fit |
| Gate | RP-engine change gate applies: no code until plan + operator confirmation |
| Fallback | The Option-C hybrid (turn-driven generation + simulated clock) is the documented fallback if this research concludes Option B is infeasible at acceptable cost |

Deliverable: `DESIGN-SPEC.md` (2026-11-03).

## 1. Why this item exists and why it is the gate

B-170's W1 (world simulation) and W2 (story director) depend on this design. Under Option B the
phrase "turn" is redefined; every turn-denominated mechanism in the engine must be remapped. If
this is wrong, W1/W2 specs get written twice. This brief exists so the research has decision
criteria and a bounded outcome instead of becoming an open-ended analysis.

## 2. Decision criteria (what "done" means)

The research concludes with ONE of:

1. **Option B adopted, with a design spec.** The design spec defines the turn under a clock and
   remaps every item in section 4 below. Acceptance: the spec answers all section-5 questions
   and passes a design review.
2. **Option B infeasible at acceptable cost; fallback recommended.** The research names the
   blocker(s), states what the Option-C hybrid would keep, and produces the hybrid design spec
   instead. Acceptance: the blocker analysis is specific (cost, complexity, or coherence), not
   a preference.

## 3. The core redefinition

What does a "turn" become under a continuous clock? Candidate framings to evaluate (not an
exhaustive list - the research may propose others):

- A **narrated moment**: one scene/beat at a clock time; a generation batch may contain several
  moments.
- A **duration step**: the director chooses a duration (minutes to days); one batch of
  generation covers that step; the step may contain 0..N narrated moments (a step with 0 moments
  is pure time-skip).
- A **generation batch**: unchanged mechanics; the clock position advances per batch by the
  duration the director assigned.
- A **scene unit**: the turn becomes "one scene"; scenes have start/end clock times; off-screen
  simulation runs between scenes.

For each candidate: how it interacts with position-in-turn, the narrative close, encounter
detection, and the interaction-history window must be stated.

## 4. Turn-denominated machinery inventory (must be remapped in the spec)

- Context window: `ContextWindowSize` / `ContextWindowTurns` (12 turns) - under a clock, is the
  window "last N moments", "last M simulated hours", or both?
- Span/beat budgets: `SceneSpan` Moment=1 / Scene=3 / ExtendedArc=5 TURNS - remap to moments,
  scenes, or clock durations.
- `TurnCountInPhase` and phase counters - retired with the scaffold (Q4); what replaces
  progression counters?
- Hysteresis counters: `ConsecutiveLeadCount`, `SelectionMinimumTurns`, `ObservedTurnCount` -
  remap to moments/events or delete with the locks.
- Gate metric `TurnsSinceCommitment` - retired with the scaffold; what replaces cadence gates?
- Decision-point cooldowns (turn-based cadence + `DecisionPointContextCooldown` 5 minutes).
- `minIxns = 4` minimum encounter length (interactions) - remap to interactions, moments, or
  clock duration.
- Session-memory tiers: `SessionMemoryLongTermTurnThreshold` and related turn-band thresholds.
- `HistoryFullDetailTurnBand` / `HistoryNarrativeOnlyTurnBand` layered history windows.
- `TurnTakingThreshold` (4 consecutive NPC turns) and `PreferredPositionOverrideChance` - do
  they survive a clock?
- Time-of-day detection and `WorldStateSlot` rendering (Day N of M) - now sourced from the clock.
- `RolePlayTurn` persistence (`StartTurnAsync`/`CompleteTurnAsync`) and the V2 pipeline's
  "increment exactly 1 per turn".
- Auto-play (`RolePlayAutoCompleteService`) loop and completion checks.
- Replay/seeds: E16 requires seeded RNG persisted per session; the spec must state how a
  duration-driven clock stays replayable.

## 5. Open design questions the spec must answer

1. Who chooses the duration a generation batch covers - the director rule, the user, or both?
   What are the configured bounds per Tempo/Span setting?
2. What happens to pacing when a batch covers days: does Tempo/Span constrain narrated-moment
   count instead of turn count?
3. How do encounter detection and summaries key onto clock time instead of phases?
4. How does the interaction-history window render when it spans mixed granularity (a 3-day
   gap between two moments)?
5. What does the Continue button do at 1-day granularity - narrate the next scheduled moment,
   or advance silently until something narratable?
6. How does the interrogation surface (W7) snapshot "the last completed turn" when a turn is a
   duration step?
7. Ending mechanics (design doc B.4) assume a timeline cursor; confirm the cursor is
   clock-native (absolute day/time) and the boundary check is trivial.

## 6. Budget

- No code. Output: this folder's `README.md` (design spec) + decision record.
- Timebox: recommend 1-2 research sessions; if criteria cannot be met within that, the fallback
  (Option C hybrid) is the default recommendation.
