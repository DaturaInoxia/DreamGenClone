# B-173 — Continuous World Clock: Redefine What a Turn Is (Design Spec)

| Field | Value |
|---|---|
| Backlog | B-173 |
| State | `designed` (research complete; deliverable = this spec); AMENDED in round 4 and round 4c (2026-11-03) |
| Parent epic | B-170 (`specs/Planning/B-170-rp-engine-holistic-analysis/README.md`) |
| Gate | RP-engine change gate applies: no code until plan + operator confirmation |
| Inputs consumed | B-173 brief (`README.md`); B-170 `README.md` (Parts 2, 6, 7, 8, 9b, Appendix A); `DESIGN-QUESTIONS-2026-11-02.md` (§B, §E1, §E16); `REVIEW-cross-model-2026-11-03-r3.md`; `backlog.md:265`; live tree (verified 2026-11-03) |
| Outputs produced | This spec: the turn redefinition, the clock model, the full turn-denominated remap, answers to the 7 open questions, cross-gate contracts (B-174/B-175), config-surface inventory, acceptance criteria, cheap-path costing |

---

## Round-4 amendments (ACCEPTED 2026-11-03 - binding where they conflict with the body)

Source: `specs/Planning/B-170-rp-engine-holistic-analysis/REVIEW-architecture-2026-11-03-r4.md`; binding
architecture: `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md` (the Drama Engine).

1. **Replay (H14).** "Same seed + same inputs => identical sim state" is replaced by journal replay: the
   deterministic layers are re-run over the journaled LLM outputs with the session seed and pinned catalog versions,
   and state hashes must match. The step duration is chosen deterministically from the tempo bounds plus the seeded
   `world.jitter` stream; it is never an LLM output.
2. **Vocabulary (M8).** Use ARCHITECTURE-V2 section 5: a step is a duration step with 0 or 1 moment through S4
   (multi-moment montage steps arrive in S5); a position is one agent's response inside a moment; a beat is one
   storylet instance in a moment; the close is reader-only. Span budgets count moments; "within K beats" counts beats;
   the row-7 encounter minimum counts positions plus a clock duration.
3. **Inheritance (M5).** Section 8's "global default + override ... the explicit configured fallback" becomes explicit
   inheritance: the editor shows inherited vs overridden values and the resolver logs the source of every value.
4. **Jitter magnitude** is configuration (the `TempoBounds` catalog kind), never an implied constant.
5. **Completion (M2).** Section 3.4's "reusing the scenario-completion -> ScenarioHistory machinery" is wrong: there is
   no session terminal state today. The Drama Engine adds a `Completed` status, a closing storylet, and an explicit
   extend action.
6. **World state.** The Drama Engine renders world state in its own views; it does not re-wire the legacy
   `WorldStateSlot`.
7. **Where the remap applies.** The section 4 remap of turn-denominated machinery describes the Drama Engine's own
   tables and settings. Legacy counters are not remapped in place; they retire at cutover (strangler, A-13). The
   `RolePlayStep` concept becomes the Drama journal entry; the compatibility projection still writes one
   `RolePlayTurn` per step.
8. **Sequencing.** The clock is built incrementally: S2 uses a one-night clock with Linger and Steady tempo bounds;
   S5 adds multi-day schedules, world objects, montage steps, and extend.
9. The duration owner is the deterministic storylet director (ARCHITECTURE-V2 section 11), and the section 6
   fallback trigger conditions remain valid.

## Round-4c amendments (ACCEPTED 2026-11-03 - binding where they conflict with the body or the round-4 amendments)

Source: finding X2 and decisions A-38..A-44 / invariant I-18 in
`specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md`.

1. **No story cursor.** The section 4 row-3 replacement "timeline cursor + escalation-curve milestone state + beat
   ledger" is withdrawn: the timeline position is world time only, and there is no escalation curve or milestone
   state that selects content (arcs are recognized from facts, A-38).
2. **Clock time is a world fact, never a counter.** Storylets may read clock time (schedules, night, morning, minutes
   since a fact); nothing becomes eligible because a number of steps or turns passed (A-40).
3. **Intensity envelope.** The timeframe profile carries an intensity ceiling envelope over clock time that permits
   and never commands (A-41).
4. **S2 clock.** The S2 clock is the single-day timeframe of "The Party" (early evening to the next morning),
   including the overnight skip; round-4 amendment 8's "one-night clock with Linger and Steady tempo bounds" is widened
   accordingly.

---

## 1. Executive decision

**Option B (continuous world clock) is adopted** — the operator's 2026-11-02 decision holds, and this
research concludes it is feasible at acceptable cost with the redefinition in §2. The "turn" becomes a
**duration step**: one Continue action advances an absolute simulated clock by a director-chosen duration
(minutes to days) and produces one generation batch of 0..N narrated moments plus one narrative close.
Every turn-denominated mechanism is remapped in §5. The fallback (Option C hybrid) is **not** recommended
and is documented only as the pre-committed escape hatch with explicit trigger conditions in §7. The cost
is a re-anchoring of persistence and prompt windows, not a rewrite of the engine: the batch generation
loop, the 22-slot builder, and the interaction/encounter/summary machinery all survive (§5). The decisive
fact is that the engine's "turn" is already only a *bookkeeping* unit — `TurnCountInPhase` is incremented
"exactly 1 per real turn" independently of how many interactions a batch produced
(`RolePlayEngineService.cs:4096-4108`) — so re-keying that unit to clock time touches counters, not
generation.

---

## 2. The redefinition: a turn = a **duration step**

**Chosen primary framing: the duration step.** One *duration step* is:

> One Continue/Submit action → the director (W2) chooses a **duration** (bounded by Tempo/Span, §4.2) →
> the world clock advances by that duration and the world simulation (W1) computes off-screen life over it
> → one **generation batch** runs (0..N narrated moments + exactly one narrative close) → the batch is
> persisted as one step with `(startClock, endClock, duration, momentIds[])`.

A step with **0 narrated moments** is a *pure time-skip* (silent advance); it still completes a step and
produces a clock-advance record, but no prose.

### Why this framing, not the other three

| Candidate | Why rejected as primary |
|---|---|
| Narrated moment | Too fine. A moment cannot be the account unit because a step may contain 0 moments (pure skip) and because position-in-turn (`position N of M`, `RolePlayContinuationService.cs:792-793`) and the narrative close are batch-level, not moment-level. Moments are the *sub-unit*. |
| Generation batch | True but a non-answer: "the turn is the batch" is the status quo and ignores the clock. The batch does not rename; the clock advance does. |
| Scene unit | Scenes are a director/W2 concept with start/end times, not a clock unit; one step can span several scenes (montage) or a fraction of a scene (micro). Scene is a *rendering* concept, the step is the *accounting* unit. |
| **Duration step (chosen)** | Directly answers "what is a turn under a clock"; makes the clock advance and the batch a single atomic operation; cleanly absorbs the 0-moment skip; degrades gracefully to the status quo (a step whose duration is "0 + one moment" is today's turn). |

### The four cross-cutting checks (§3 of the brief)

- **Position-in-turn** — unchanged semantics: within a batch, `position N of M` and `TurnActorCount` are
  computed from the batch's selected actors, exactly as today (`RolePlayContinuationService.cs:792-793`,
  `RolePlayEngineService.cs:1478`). The step's *duration* is resolved once before generation; position is
  a batch-internal index, orthogonal to clock time.
- **The narrative close** — the close remains "one common-knowledge synthesis per step" (round-3 A1). Under
  a skip (0 moments) the close is replaced by a one-line **clock-advance marker** (a `System` interaction,
  `GeneratedByCommand = "ClockAdvance"`, mirroring the existing `MultiEncounterTimeSkip` pattern at
  `RolePlayEngineService.cs:1670-1677`) so the transcript still shows "— later that week —" and stays
  coherent across the gap.
- **Encounter detection** — runs per narrated *moment* (interaction) as today
  (`UpdateStateAndDetectEncounterAsync` → `TryDetectEncounterBoundaryAsync`, `:5757`), but each encounter
  start/end and each summary is stamped with **clock time**, not interaction index (§5, §7-Q3).
- **The interaction-history window** — becomes a **dual window**: "last N duration-steps **and** last M
  simulated hours, whichever is smaller"; a mixed-granularity gap (3 days between two moments) renders as a
  time-marker line rather than an empty slot (§7-Q4).

---

## 3. The clock model

### 3.1 Absolute simulated time

- **`SimClock`** (new domain type, W1-owned): an absolute simulated instant = `(DayNumber, TimeOfDay,
  ClockTimeUtc)` where `ClockTimeUtc` is a monotonic `DateTimeOffset` whose *meaning* is simulated time,
  not wall time. `DayNumber` is derived (`ClockTimeUtc.Date`), and the week grid
  (day-of-week) is computed from the session's configured **scenario start instant** + **time zone**.
- One clock per session; the cursor is **clock-native** (absolute day/time), not a turn counter. The
  timeline end (B.2/B.4) is expressed as an absolute clock instant.
- `DayNumber`/`TotalDays`/`DayOfWeek` already have a render target in `WorldStateData`
  (`PromptBuildContext.cs:150-162`) and `WorldStateSlot` renders "Day N of M — weekday" today
  (`WorldStateSlot.cs:31-38`). **Verified:** that slot is currently **dormant in the live RP prompt** — the
  primary prompt build sets `WorldState = null` (`RolePlayContinuationService.cs:796`), and no runtime code
  constructs `WorldStateData` (only tests do). So the clock is greenfield, and `WorldStateSlot` is the
  ready-made consumer of the new cursor.

### 3.2 Duration selection (the duration-selection rule)

- **Owner: the director (W2).** The director chooses the step duration from the resolved `SceneTempo`/`SceneSpan`
  plus the beat it is placing. This is the single decision path (no second authority).
- **User override survives** via the existing sticky `ContinuationOverride` (`RolePlaySession.cs:136`) and
  the `/timeskip` instruction path (`RolePlayContinuationService.cs:1521-1563`): a user override or
  `/timeskip` forces the duration for that step; the director is consulted only when no user directive is
  present. **Steer always wins** (round-3 A3) applies to *content*; for *time*, the user override wins the
  duration, the director wins the schedule/events that fall inside it.
- **Configured bounds per Tempo/Span** (new config, no hardcoded defaults — no-fallback contract). Draft
  bounds (clock durations), reusing the existing `TimeShiftPolicy` semantics
  (`SceneDirection.cs:33-46`) and `ContinuationMarkerCatalog.DescribeTimeShift`
  (`ContinuationMarkerCatalog.cs:123-128`) as the semantic anchor:

  | Tempo | TimeShift | Granularity | Duration bounds (simulated) |
  |---|---|---|---|
  | Linger | None | Micro | 0 – 15 min |
  | Steady | Small | Meso | 15 min – 6 h |
  | Push | Medium | Meso | 1 h – 18 h |
  | Leap | Large | Macro/Montage | 12 h – 7 days |

  `SceneTempo.TempoBundle` (`SceneDirection.cs:177-183`) is the existing deterministic
  Tempo↔(Pacing, TimeShift, Granularity) map; the bounds above attach to it. The *exact* duration within the
  band is the director's choice; a seeded RNG jitter (§6) may vary it but never leaves the band.

### 3.3 Schedule / event scheduling model

- **Clock-anchored schedules** (W1): every character has a schedule template (per scenario, with per-scenario
  overrides — E5 Option C). Schedules are functions `clock instant → {location, activity, presence}`.
- **Off-screen sim advance**: when a step covers duration `D`, W1 advances every character over `D`
  *before* generation (round-3 A6: LLM location detection feeds the *next* step's sim via post-generation
  extraction, never mid-loop). The advance produces a **sim ledger** (deterministic, ordered): per-character
  state transitions, schedule evaluations, and any fired events (event generator, W4).
- **Events are scheduled at clock times**; a scheduled event whose time falls inside `D` fires and is
  offered to the director as a candidate narrated moment. A "husband home early" event emerges from the
  schedule, exactly the E1-Option-B payoff.

### 3.4 Timeline cursor and ending mechanics (design doc B.4, E4 hybrid)

- The cursor is **clock-native** (absolute day/time), satisfying brief Q7 trivially: the boundary check is
  `cursor >= timelineEnd` (an absolute instant), not a counter comparison.
- **E4 hybrid** adopted: end at **whichever comes first** — (a) the cursor reaches the scenario's declared
  timeline end, or (b) the director resolves the arc (B-175 milestone/arc-resolution event).
- On either trigger the director schedules **one closing beat** (denouement); after it generates, the session
  enters **Completed** (reusing the scenario-completion → `ScenarioHistory` machinery, re-anchored to the
  director per round-2 A4), and `Continue` returns a completion result instead of prose. **Extend** is an
  explicit operator action that reopens the run past the frame (B.4 item 4).

---

## 4. Turn-denominated machinery remap

Each row cites current code (`file:line`, verified by grep/read 2026-11-03). "Step" = the redefined
duration-step.

| # | Item | Current form (cite) | NEW form under the clock |
|---|---|---|---|
| 1 | `ContextWindowSize` / `ContextWindowTurns` | `ContextWindowSize=12` interaction count (`RolePlaySession.cs:60`), used by `TakeLast(ContextWindowSize)` in prompt build (`RolePlayContinuationService.cs:825-828`); `ContextWindowTurns` (nullable, `RolePlaySession.cs:230-231`) is the "prompt" window | **Rename to `ContextWindowSteps` (N steps) + add `ContextWindowClockSpan` (max simulated hours).** The prompt window is the smaller of the two: keep the last N steps' moments *and* drop anything older than M simulated hours. `ContextWindowSize` (interaction count) is **deleted** from prompt build (kept only for the semantic-inference window until W1 migrates it). |
| 2 | `SceneSpan` budgets | `SpanTurnBudget` Moment=1 / Scene=3 / ExtendedArc=5 **turns** (`SceneDirection.cs:201-207`) | **Remap to narrated moments per step.** Moment=1 moment, Scene=3 moments, ExtendedArc=5 moments. Clock duration is governed *separately* by Tempo bounds (§3.2); Span no longer implies days. `TurnsInCurrentBeat` cursor becomes a **moment count within the current beat**. |
| 3 | `TurnCountInPhase` + phase counters | `TurnCountInPhase` incremented "exactly 1 per real turn" (`RolePlayEngineService.cs:4096-4108`); phase enum on `AdaptiveScenarioState.CurrentPhase` (`AdaptiveScenarioState.cs:8`) | **DELETE** (retired with the 6-phase scaffold, round-2 Q4). Progression = the **timeline cursor** + the **escalation-curve milestone state** (B-175) + the **beat ledger** (W2). No per-phase turn counters remain. |
| 4 | Hysteresis counters | `ConsecutiveLeadCount` (`AdaptiveScenarioState.cs:10`; threshold `RequiredConsecutiveLeadCount=2` at `ScenarioEngineSettings.cs:44`), `SelectionMinimumTurns` (`:218`), `ObservedTurnCount` (`:215`) | **DELETE** (with the active-scenario lock and `ScenarioSelectionService` scoring — Part 7 Replace/retire). Replaced by the director's **anti-thrashing** (commit windows + switch cost + hysteresis on *beats/events*, W2 scope, design doc E8). `ObservedTurnCount` is also the opening-period gate (`:57`, `:64`): the opening period becomes "first K beats / first M simulated hours," director-owned. |
| 5 | `TurnsSinceCommitment` | `TurnsSinceCommitment` (`AdaptiveScenarioState.cs:222`); a `NarrativeGateMetricKeys` metric (`NarrativeGateProfile.cs:45`) driving 210 gate rules | **DELETE** (gates retired). Cadence becomes "distance from last commitment" in **clock time or beats**, consumed by the director's arc checkpointing. |
| 6 | Decision-point cooldowns | Turn cadence `TurnCountInPhase % 3 == 0` (`DecisionPointService.cs:158`) + `DecisionPointContextCooldown = 5 min` **wall-clock** (`RolePlayEngineService.cs:31`) | **Remap**: the `% 3` cadence becomes "every K beats" (K config); the 5-minute wall-clock cooldown **survives unchanged** as a real-time anti-spam guard (it was never a turn unit). Decision points are otherwise absorbed by W2/W4 (Part 7). |
| 7 | `minIxns = 4` minimum encounter length | `minIxns=4` interaction guard, multi-encounter only (`RolePlayEngineService.cs:5875-5882`, reads `TurnsInCurrentEncounter`) | **Remap to "4 narrated moments OR a configured minimum simulated duration," whichever is stricter.** Keeps the "no single-exchange encounter" intent while letting a montage step count its moments. `TurnsInCurrentEncounter` becomes `MomentsInCurrentEncounter` + `CurrentEncounterClockStart`. |
| 8 | `SessionMemoryLongTermTurnThreshold` | Partition summaries by encounter number age (`SessionMemorySlot.cs:66-86`; threshold seeded 10, `RolePlayPromptOptions.cs:30`) | **Remap to a clock-duration threshold** (`SessionMemoryLongTermClockSpan`): a summary is "long-term" when older than N simulated hours/days relative to the cursor. Encounter-number ordering stays as the tie-breaker; the primary key becomes `OccurredClock`. |
| 9 | `HistoryFullDetailTurnBand` / `HistoryNarrativeOnlyTurnBand` | Fail-fast turn bands (`InteractionHistorySlot.cs:39-45`), rendered as "Turn N" (`:86-96`); seeded 3/3 (`RolePlayPromptOptions.cs:24,27`) | **Remap "turns" → "steps"** (keep the same fail-fast contract). Layer 1 = full detail for the last `HistoryFullDetailStepBand` steps; Layer 2 = narrative-only for the next band. Render a **clock marker** (`— Day 3, 09:20 —`) at each step boundary instead of a bare "Turn N" (§7-Q4). |
| 10 | `TurnTakingThreshold` + `PreferredPositionOverrideChance` | `TurnTakingThreshold=4` (`RolePlaySession.cs:57`) enforced at `ConsecutiveNpcTurns >= TurnTakingThreshold` (`RolePlayEngineService.cs:4012`); `PreferredPositionOverrideChance=0.15` (`:269`) with deterministic seed `HashCode.Combine(sessionId, turnNumber)` (`:2741`) | **Both survive.** `TurnTakingThreshold` keeps counting *steps* (consecutive NPC steps), unchanged semantics. `PreferredPositionOverrideChance` keeps its 0.15 coin flip but re-anchors the seed to the **persisted session seed + step index** via the new RNG service (§6) instead of `HashCode.Combine`. |
| 11 | Time-of-day detection + `WorldStateSlot` "Day N of M" | Keyword regex `DetectTimeOfDay` (`RolePlayEngineService.cs:3370-3399`) applied synchronously (`:4897-4905`); `WorldStateSlot` renders day/time/weather (`WorldStateSlot.cs:31-58`) but is **dormant** in the live prompt (`RolePlayContinuationService.cs:796` sets `WorldState=null`) | **Sourced from the clock.** The clock cursor is the authority for day/time; keyword/LLM time-of-day becomes **post-generation extraction feeding the NEXT step's sim** (round-3 A6), never a mutation of the cursor mid-step. `WorldStateSlot` is re-wired to render `WorldStateData` built from the cursor + W1 weather. |
| 12 | `RolePlayTurn` persistence + "increment exactly 1" | `StartTurnAsync`/`CompleteTurnAsync` (`RolePlayStateRepository.cs:20,99`); `RolePlayTurn` (`RolePlayTurn.cs:10-24`) carries `TurnIndex`, `StartedUtc`, `CompletedUtc`; pipeline increments "exactly 1" (`RolePlayEngineService.cs:4096-4108`) | **`RolePlayTurn` → `RolePlayStep`** with added `StartClockUtc`, `EndClockUtc`, `Duration`, `NarratedMomentIds`. "Increment exactly 1" becomes **"advance the clock exactly once per step"**; the pipeline still evaluates once per step. `StartedUtc/CompletedUtc` (wall clock) are retained for latency/observability alongside the simulated clock. |
| 13 | Auto-play loop | `while (CurrentTurn < MaxTurns)` (`RolePlayAutoCompleteService.cs:65`); stops on "all themes in ScenarioHistory" (`:80-97`) or `MaxTurnsReached` (`:139-143`) | **Stop conditions →** (a) timeline boundary reached (Completed), (b) director arc resolution, or (c) a **clock-time cap** (`MaxSimulatedSpan`) replacing `MaxTurns`. "All themes completed" is deleted (themes are tendencies now). |
| 14 | Replay / seeds (E16) | Only non-LLM randomness is the deterministic position-override seed (`HashCode.Combine`, `RolePlayEngineService.cs:2741`); no RNG service exists in the RP path | **New: one seeded RNG service + a persisted `SessionSeed`.** Every sim decision (event generator, duration jitter, schedule deviations) draws from the seed stream in a logged, fixed order; LLM sampling stays non-deterministic (E13/E16: prose may vary, sim state must not). |

---

## 5. Answers to the brief's 7 open design questions

1. **Who chooses the duration? Bounds?** The **director (W2)** chooses, within per-Tempo/Span configured
   bounds (§3.2 table). The user can override the duration for a step via the sticky `ContinuationOverride`
   (`RolePlaySession.cs:136`) or `/timeskip`; when a user override is present it wins the duration. Bounds are
   DB-persisted + UI-backed; missing config fails fast (no code default).
2. **Pacing at multi-day granularity?** Yes — **Tempo constrains the clock duration; Span constrains the
   narrated-moment count.** A Leap step may cover up to 7 days but still narrates ≤ the Span budget's
   moments (Scene=3), so a "summer" step compresses to 3 highlights. Pacing is no longer "hoped-for prose"
   but is enforced by the duration bounds + post-generation word-target checks (W5).
3. **Encounter detection + summaries keyed to clock time?** Detection runs per narrated moment exactly as
   today (`:5757`), but every encounter start/end, `TurnsInCurrentEncounter`→`MomentsInCurrentEncounter`, and
   every `EncounterCompletion` summary is stamped with `OccurredClock` (absolute simulated time) and the step
   id. Session-memory tiers partition by clock age (§4 row 8), not by a global phase.
4. **Interaction-history window across mixed granularity?** The window is "last N steps **and** last M
   simulated hours, smaller wins." A 3-day gap between two moments renders as a **clock-marker line**
   (`— Day 6, 19:40 · three days later —`) so the LLM sees the gap without prose filler. `InteractionHistorySlot`
   replaces its "Turn N" heading (`:86`) with the step's clock label; the Layer-1/Layer-2/Layer-3 bands still
   count steps.
5. **Continue at 1-day granularity?** Continue **advances to the next director-scheduled narratable moment**.
   If the director has a scheduled event/moment at a later clock time, Continue advances the clock to it
   silently (sim ledger runs, a clock-advance marker is appended) and narrates there. If nothing is scheduled,
   Continue narrates the *next* moment per the director's beat choice — it never silently spins. A "skip to
   next event" is a distinct, explicit behavior, not a surprise.
6. **Interrogation snapshot "last completed turn"?** A "turn" is a completed **duration step**; the snapshot
   (exported to B-174, §7) is the immutable record `{ stepId, endClockUtc, momentIds, simLedgerCheckpoint,
   eventTimestamps }`. Interrogation reads this snapshot, never mid-step state (round-2 C1), and answers carry
   clock-time event stamps so "when did X happen" is answerable.
7. **Ending cursor / boundary check?** Confirmed: the cursor is **clock-native** (absolute day/time); the
   boundary check is `cursor >= timelineEnd` — trivial, no counter math. Arc-resolution end is a B-175
   milestone event checked against the same cursor.

---

## 6. Decision record

- **Adopted:** Option B continuous world clock; turn = **duration step** (§2); director owns the duration
  (§3.2); clock-native timeline cursor with E4-hybrid ending (§3.4).
- **Rejected:** Option A (turn-based + time abstraction — leaves schedules/deadlines as prose, unchanged
  dislikes 8/9); Option C hybrid as the *primary* (keeps two time concepts to reconcile; the operator
  explicitly chose B over C, `DESIGN-QUESTIONS-2026-11-02.md` §E1); "narrated moment" / "generation batch" /
  "scene unit" as the primary framing (§2).
- **Option-C-hybrid fallback trigger conditions** (if any one holds during W1/W2 build-out, fall back):
  (a) the sim ledger cannot be made deterministic to the seed contract without exceeding the W1 effort
  budget; (b) the dual history window (§5-Q4) proves incoherent in a live pilot (repeated continuity breaks
  across mixed granularity); (c) the duration-selection rule cannot be bounded such that a batch's
  moments stay within the Span budget (pacing regression). Fallback = keep turns as the generation unit,
  add the simulated clock as a director-chosen per-turn delta (Option C), and retain everything else here.
- **Operator-visible behavior changes:** (1) **Continue UX** — a Continue may advance the clock by a day or
  more and narrate the next scheduled moment; a silent advance shows a "— later that week —" marker instead
  of prose. (2) **`/timeskip` becomes a first-class clock op** — it now sets the step's clock duration
  (still one-shot, `RolePlayContinuationService.cs:1541`), rather than only injecting prose. (3) **Auto-play
  stop conditions** — ends on timeline boundary or arc resolution or a clock-time cap, no longer on "all
  themes complete" or a bare turn cap. (4) **World state** becomes visible in the prompt (the dormant
  `WorldStateSlot` is wired up), so "Day N of M" is real data, not decoration.

---

## 7. Cross-gate interface contracts (B-174 and B-175 run in parallel)

### 7.1 Exports for B-174 (Actor Model / interrogation)

B-174 does **not** wait for the clock implementation. It assumes the following snapshot contract, defined
here:

- **`CompletedStepSnapshot`** (the "last completed turn"): `{ StepId, SessionId, StepIndex, StartClockUtc,
  EndClockUtc, Duration, NarratedMomentIds: string[], EventTimestamps: (EventId → ClockUtc)[],
  SimLedgerCheckpoint: ledgerCursor }`. All timestamps are **absolute simulated time**, not wall clock.
- **`EventTimestamp`** is `(EventId, ClockUtc, StepId, MomentId)` — the unit every layer stamps onto
  semantic events, encounter boundaries, and summaries so interrogation can answer "when."
- The interrogation surface reads the snapshot via a `IStepSnapshotReader` (read-only; answers never mutate
  state — round-3 B6).

### 7.2 Exports for B-175 (milestone achievement evaluation)

The abstract duration unit B-175's "within K beats" maps to:

- **`beat`** = one director-issued **narrated moment/interval** with a clock duration, recorded in the
  **beat ledger** as `{ BeatId, StepId, StartClockUtc, EndClockUtc, Duration, Type, Intensity }`. A beat's
  duration is drawn from the Tempo/Span bounds (§3.2).
- **`within K beats`** ⇒ "within the clock span of the most recent K beats in the ledger." Because every
  beat is clock-anchored, B-175 may equivalently write "within D simulated minutes/hours," and both are
  convertible via the ledger. B-173 guarantees the ledger is append-only, ordered by clock time, and
  deterministic under the session seed.

### 7.3 Assumptions taken from W1 / W2

- **W2 (director) owns the duration choice** (this spec does not re-litigate it; §3.2 is the contract W2
  implements).
- **W1 owns the sim advance** (schedule evaluation + off-screen state + sim ledger) and the `SimClock` type;
  the ledger checkpoint in the snapshot is W1's output.
- Both must honor the seed contract (§4 row 14): all sim/director non-LLM randomness draws from the single
  seeded RNG stream.

---

## 8. Config-surface inventory (DB-persisted + UI-backed, no-fallback contract)

Every new control below is DB-persisted and UI-backed; a missing value fails fast with diagnostics (matching
the existing `InteractionHistorySlot`/`SessionMemorySlot` fail-fast pattern at
`InteractionHistorySlot.cs:39-45`, `SessionMemorySlot.cs:39-45`). Sizing note: this is the largest single
new-config surface of the epic's Stage-1 specs; it reuses the shared-picker pattern and the existing
`ContinuationOverride` popup (B-082) rather than new editor screens.

| Control | Type | Notes / sizing |
|---|---|---|
| Scenario timeframe profile (total span, start instant, time zone, narrated-moment density/day) | per-scenario, global default + override | 1 row per scenario; the default is the explicit configured fallback (E5-C) |
| End behavior (E1 timeline / E4 hybrid / extend) | per-scenario enum + session override | E4 default |
| Schedule templates (character → clock function) | per-scenario, editable | reuses markdown import (theme-template pattern) |
| Duration bounds per Tempo/Span (min/max per the §3.2 table) | global table, 4 Tempo × 3 Span rows | 12 rows |
| Tempo→clock mapping (the §3.2 table itself) | global table | 4 rows |
| `ContextWindowSteps` / `ContextWindowClockSpan` | session-level | replaces `ContextWindowTurns` |
| `HistoryFullDetailStepBand` / `HistoryNarrativeOnlyStepBand` | session-level | renames the turn bands |
| `SessionMemoryLongTermClockSpan` | session-level | replaces `SessionMemoryLongTermTurnThreshold` |
| `SessionSeed` (int64) + RNG service config | session-level | one value, shown read-only |
| `MaxSimulatedSpan` (auto-play cap) + min-encounter duration/moments | session/global | replaces `MaxTurns`, `minIxns` |
| Silent-advance policy (when Continue skips: marker vs prose) | global enum | 1 value |

---

## 9. Acceptance criteria (measurable)

1. **Turn redefinition demonstrable:** a session produces `RolePlayStep` records whose `Duration` varies per
   Tempo; a Leap step advances `EndClockUtc - StartClockUtc` by ≥ 12 h and a Linger step by ≤ 15 min
   (within the §3.2 bands).
2. **Timelines (E17):** a 1-day scenario and a summer scenario with identical inputs differ measurably in
   `DayNumber` advancement after N steps (1-day: DayNumber never exceeds `TotalDays`; summer: DayNumber spans
   > 30 within the same N). The boundary check `cursor >= timelineEnd` fires exactly once and triggers the
   closing beat + Completed state.
3. **Replay (E17):** same `SessionSeed` + same inputs ⇒ identical sim state, beat ledger, clock cursor, and
   encounter summaries (prose may vary). This is asserted by a deterministic sim-layer replay test, not a
   golden prose diff (E13).
4. **Off-screen life:** a character not selected for a step appears in a later prompt's sim-derived state
   (schedule advanced), and at least one scheduled event fires inside a skipped duration in a seeded scenario.
5. **Window coherence:** the interaction-history window renders a clock marker across a multi-day gap with no
   prose hallucination bridging it; the "smaller of N steps / M hours" rule holds in a unit test.
6. **Encounter re-keying:** every `EncounterCompletion` summary carries `OccurredClock`, and `minIxns` is
   enforced against narrated moments + a clock-duration floor.
7. **Config fail-fast:** deleting any §8 control's value produces a named diagnostic (no hardcoded default).
8. **Continue UX:** at 1-day granularity, Continue advances to the next scheduled moment and appends a
   clock-advance marker when the skip is silent; it never spins with no output.
9. **Interrogation snapshot:** B-174's snapshot reader returns a consistent `CompletedStepSnapshot` with
   clock-time event stamps; interrogation answers never mutate state.

---

## 10. Cheap-path / fallback costing

- **Option B (this spec):** keeps the batch loop, 22-slot builder, encounter/summary machinery, and semantic
  inference; adds `SimClock` + sim ledger (W1), the director duration rule (W2), and re-keys ~14 turn
  counters/windows (§5). **Effort: medium-large.** The dominant cost is W1's deterministic sim advance + the
  dual history window, not the redefinition itself. Rough estimate: 3–5 engineering sessions for the clock +
  remap, on top of W1/W2's own scopes (which this spec unblocks but does not itself build).
- **Option C hybrid fallback:** keeps the turn as the generation unit and adds the clock as a per-turn
  director delta. **Keeps:** schedules/deadlines, timeline spans, off-screen sim, replay via seed, untouched
  turn machinery. **Loses:** the clean single time concept (interaction index vs clock must stay consistent),
  the 0-moment pure-skip step (skips still need a prose turn), and the trivial "turn = step = clock advance"
  identity that this spec's remap table depends on. **Effort: medium** — cheaper than B by roughly the cost
  of the redefinition (§5), but it defers, not removes, the two-time-concept reconciliation, which W2/W7
  would then pay in coherence debt.
- **Recommendation:** build Option B; treat Option C as the pre-committed fallback under the §6 trigger
  conditions, not a parallel track. Do **not** build both.
