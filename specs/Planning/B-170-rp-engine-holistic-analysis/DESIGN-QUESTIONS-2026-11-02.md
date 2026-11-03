# B-170 - Design Questions: Options, Pros/Cons, Expected Results (2026-11-02)

| Field | Value |
|---|---|
| Epic | B-170 (`README.md`) |
| Status | Analysis only; decisions are recommendations until the operator chooses |
| Companion to | README Part 9 (operator questions) and Part 9b (review design questions) |

---

## A. New operator requirements (recorded 2026-11-02)

1. **Per-scenario timelines.** Different scenarios have different time spans: one day, a weekend,
   a whole summer. The scenario (not the engine) declares its span; the engine renders time
   accordingly. End behavior is undecided; the operator's default position is "it can just end."
2. **Character Actor Model.** Each character should be an Actor backed by LLM + RAG. If done
   properly, the operator should be able to CHAT with any character (how they feel, what just
   happened in an RP session).
3. **Intensity + writing tone laddering.** Intensity profiles and tone must ladder (progress
   through intensity rungs) inside the new director architecture, not against the old phase
   scaffold.

---

## B. Scenario timelines

### B.1 What already exists

> **ROUND-4 (2026-11-03):** amended by section G.6 - `WorldStateSlot` is dormant in the live prompt (`WorldState = null`); "Day N of M" is not rendered today.

- Scenario carries `TimeFrame` prose, injected by `ScenarioContextSlot` with a "time span
  reminder" line.
- `WorldStateSlot` already renders "Day N of M" (`WorldStateData.DayNumber` / `TotalDays`),
  day-of-week, time phase, weather, world rhythm, and `TemporalPressure` (currently unused
  pressure field that is perfect for "the weekend ends Sunday night").
- Time movement per response already exists: `TimeShiftPolicy` (None/Small/Medium/Large) and the
  Tempo bundle (`SceneTempo.Leap` = advance a day or more).

So the rendering machinery is present; what is missing is a **timeline owner** that plans the
span and decides when days pass.

### B.2 Proposed design

- Scenario declares a **timeframe profile**: total span (hours / 1 day / weekend / summer),
  narrated-moment density (how many narrated moments per day), and end behavior.
- The **director** owns a **timeline cursor**: current day/time, remaining days, scheduled
  milestones ("weekend ends Sunday evening", "camp ends Friday"). Between beats, the director
  issues time advances (rendered via Tempo/Leap + WorldState) and the world simulation computes
  off-screen life over the skipped duration (ties to W1).
- The span becomes **dramatic pressure**: a 1-day scenario forces escalation density; a summer
  scenario forces compression into highlights.

### B.3 End behavior - options (operator: "it could just end")

| Option | Behavior | Pros | Cons | Expected result |
|---|---|---|---|---|
| E1 - Timeline end (recommended default) | Director writes a closing scene when the cursor reaches the end; session completes (reuse the existing scenario-completion -> ScenarioHistory machinery) | Simple, predictable, matches "just end"; produces a real ending instead of a mid-scene stop | Stories that peak early must be held back to fill the span | Clean denouement at the declared boundary; endings feel intentional |
| E2 - Arc-resolution end | Director ends when the arc resolves (emotional beat lands), timeline is a soft cap | Best stories; ending lands on drama, not calendar | Timing unpredictable; a summer scenario could end on day 3 | Most literary endings, least predictable length |
| E3 - Extend / open-ended | After the span, session continues (timeline shows "beyond weekend") until operator stops | Max freedom; no lost investment in a good run | The "just end" preference is ignored; auto-play has no natural stop | Runs never end on their own |
| E4 - Hybrid (E1 + E2) | End at whichever comes first: timeline end OR director-detected arc resolution; operator can extend | Default simplicity + dramatic quality; extend available | Slightly more director logic | Natural endings with a safety boundary |

Recommendation: **E4**, with E1's behavior as the configurable default per scenario. This honors
"it could just end" while letting strong arcs close early.

### B.4 Ending mechanics - how the end actually works (operator question)

> **ROUND-4 (2026-11-03):** amended by section G.6 - there is no session terminal state to reuse; completion is new Drama Engine work.

Mechanically, the end is NOT a silent mid-scene refusal. The designed behavior:

1. When the timeline cursor reaches the boundary (or the director resolves the arc early), the
   director schedules ONE closing beat (denouement): the final narrated scene.
2. After the closing beat is generated, the session enters a Completed state (reusing the
   existing scenario-completion -> ScenarioHistory machinery). `Continue` then returns a
   completion result instead of generating prose - an explicit "session complete" response in
   the UI, never a hardcoded mid-moment stop. (Sequencing note, round-2 A4: that machinery is
   phase/encounter-based and is itself retired by Q4 - the completion contract must be
   re-anchored to director arc resolution BEFORE the scaffold is removed, or runs cannot end
   cleanly mid-transition.)
3. The character interrogation surface (W7) remains available after completion - the operator
   can ask any character how they felt about anything, including the ending.
4. "Extend" is an explicit operator action: it reopens the session with an extended timeline
   (the scenario stays completed in history; the run continues beyond the frame).

So: yes, generation stops at the end - but by completing the story with a closing scene and a
clean terminal state, not by refusing prose mid-scene.

---

## C. Character Actor Model (LLM + RAG, chat with characters)

### C.1 What already exists (the seed of an actor model)

- Per-actor prompt identity: `ActorProfile` + `ActorProfileResolver`; each character writes in
  their own POV with their own perspective mode.
- Actor-scoped memory: `SessionMemorySlot` filters encounter summaries to
  `s.CharacterId == actorName` (characters already remember only their own milestones).
- Behavioral frames + stat-state texts (per-character "who you are" and "current state").
- Character-level decision points (LLM decisions with stat-delta options).
- Assistant chat threads exist on the session (`RolePlayAssistantChatThread`), currently for an
  assistant, not characters.

### C.2 Why actors matter for THIS product (the core argument)

**Knowledge asymmetry.** In NTR/cuckold fiction the husband's ignorance is the engine: he does
not know what the wife did; the wife does not know what he suspects. Today the transcript is
shared and asymmetry is only prose-enforced (theme contract lines), which the LLM routinely
leaks. A per-actor perception model makes ignorance **structural**: each character's memory and
each chat answer draw only from what that character perceived (or was told). The B-169 spatial
layer already computes line-of-sight - the perception model can inherit from it.

Second argument: the operator wants to **interview** characters ("how did you feel when..."),
which requires a per-character memory store, not the shared transcript.

### C.3 Options

> **ROUND-4 (2026-11-03):** Option B stands, amended by section G.8 (actor views + render channels; FTS5-first retrieval).

| Option | Description | Pros | Cons | Expected result |
|---|---|---|---|---|
| A - Full actor agents | Each character is a persistent LLM agent with its own RAG index, own emotion state, possibly autonomous loops | Deepest fidelity; natural chat; characters "think" between turns | N actors x LLM calls per turn (cost explosion on top of ~7 existing auxiliary calls); memory divergence and contradiction between actors; hardest to keep deterministic/replayable | Most alive, most expensive, highest consistency risk |
| B - Hybrid: actor as data + RAG + chat surface (recommended) | Keep the batch-turn scene generation (one prompt per actor response). Add: (1) PerceptionModel - per-character knowledge state (what they saw/heard/know), updated from events + line-of-sight; (2) ActorMemory - a RAG index over interactions filtered by perception + the existing per-actor summaries; (3) CharacterChatService - an interview prompt ("You are X... answer from your memories") retrieving that actor's evidence | Knowledge asymmetry becomes structural; chat is a bounded feature (one prompt + retrieval, no persistent agent); one memory system; replayable; builds on existing per-actor memory + B-169 | Chat quality depends on memory/summary quality; actors remain stateless between turns (emotion continuity lives in the director's state, not the agent) | Characters feel like individuals with private knowledge; operator can interview any character; cost ~1 retrieval + 1 LLM call per chat |
| C - Status quo + chat over transcript | Chat answers are generated from the shared transcript with a persona header | Zero new infra | Leaks knowledge across characters (the husband will "know" things he never saw); persona is shallow | Chat exists but violates the themes' core premise |

Recommendation: **B**. The perception model is the highest-value, lowest-risk slice and should
come first; the chat surface is a thin layer on top; full agents (A) remain a possible future
upgrade and are NOT required for the operator's chat goal.

### C.4 What changes vs what stays

- Stays: batch turn engine (positions 1..N + narrative close) - scenes need cross-character
  consistency, which independent agents undermine. Actors are CHARACTERS; the scene generator is
  the WORLD.
- New: PerceptionModel rows (actor, event, known/unknown), per-actor RAG index (interactions are
  already keyed by ActorName in the DB), `CharacterChatService`, and a chat UI surface.
- The director consumes the perception model too (it decides what events to generate based on
  who knows what).

### C.5 Cost notes (for the LLM-budget question, E6)

- Chat: 1 retrieval + 1 LLM call per message; no per-character background calls.
- Actor memory indexing: background jobs on interaction write (reuse the existing semantic /
  summary job queue pattern).

### C.6 The interrogation surface (operator correction 2026-11-02)

> **ROUND-4 (2026-11-03):** amended by sections G.1 and G.8 (auto-steer merge replaced by deterministic storylet suggestions; inject-as-steer enters the target's beliefs).

The existing chat feature was built to answer questions about HOW TO USE the system - it is a
system-help assistant, not character interaction. The plan must repurpose it into a CHARACTER
INTERROGATION surface:

- Operator picks any character (from a live or completed session) and asks questions; the
  character answers freely, in character.
- Omniscient interrogation type: the interviewer (operator) knows the full session and can ask
  about anything that happened, including events the character was not present for.
- Answer scope is a config choice, defaulting to omniscient (character answers with full
  session knowledge). A perception-scoped mode (character answers only from what they
  perceived) is the alternative on the same surface - useful when the operator wants an
  in-world interview. A third mode, FACADE (round-4 note): the character answers the way they
  would PERFORM in-session - preserving their pretence ("I did not notice anything") - useful
  for interrogating a character mid-deception.
- This surface is a side channel: it does NOT change in-session behavior, where the perception
  model continues to govern what characters know during play.
- Mechanics: one retrieval + one LLM call per message against the actor's memory index (C.4),
  with an interrogation-style system prompt. Works during and after the session
  (post-completion interviews per B.4).
- Isolation rule (round-2 C1): interrogation reads a consistent snapshot of the last completed
  turn, never mid-turn state.
- Open product question (round-2 C2): does the system-help assistant survive alongside the
  interrogation surface, or is it replaced? DECIDED 2026-11-02: it survives - the chat offers
  both modes (help assistant and character interrogation coexist).
- Open design question (round-2 C3): auto-steer's fate under the director (merge into one
  analysis call, retire, or keep as-is). DECIDED 2026-11-02: merge - one analysis call produces
  the beat choice and the steer text; no separate per-turn steer LLM call.
- Canon semantics (DECIDED 2026-11-03, round-3 B6): interrogation answers are READ-ONLY - they
  never mutate world/perception state on their own. The operator may deliberately inject an
  answer as steering via an explicit "inject as steer" action, keeping the epistemic model
  authoritative.

---

## D. Intensity profiles and tone laddering in the new system

### D.1 Current mechanism

> **ROUND-4 (2026-11-03):** corrected by section G.7 - intensity transitions are phase-driven, not stat-driven.

- `IntensityProfile` carries prose-style / voice / tone / focus / heat-level directives; the
  `WritingStyleSlot` renders them; `RolePlayAdaptiveStateService.EvaluateAdaptiveIntensityTransitionAsync`
  moves between profiles from stat averages; session floor/ceiling overrides + manual pin exist.
- "Laddering" today = the phase scaffold (Opening emotional -> Climax hardcore), with all phase
  defaults Medium.

### D.2 Proposed model

> **ROUND-4 (2026-11-03):** amended by section G.7 - a new intensity executor; there is no existing stat-to-rung executor to reuse.

1. **Split writing style into two layers.**
   - Voice/persona style: per-character, STABLE across intensities (the wife's voice does not
     change when the scene gets explicit; what she describes does).
   - Content heat: laddered by intensity rung (what is shown vs faded, vocabulary, physical
     detail), capped by the B-034 willingness ceiling.
2. **The director owns intensity progression.** Intensity becomes a plot variable (tension and
   relief), not a phase timer: the director plans rises and falls per beat and sets a target
   intensity band; the existing adaptive transition service becomes the executor of that target
   (stats -> rung within the band).
3. **Formal intensity ladder.** Each intensity profile already implies a ladder position; make
   rungs explicit with entry/exit criteria (stat bands + director events) and per-rung
   prose/heat directives. Intensity rises/falls follow director arc events, not the retired
   phase scaffold (round-2 Q4); stat decay re-keys from the "Reset phase" to arc resolution.
   Ownership (round-3 A8): the director (W2) owns laddering - "inside the new director
   architecture" is the requirement's own wording; W6's retirement of phase-keyed intensity
   transitions must be sequenced with W2.
4. **Operator controls preserved and extended:** pin, floor, ceiling, plus a per-run "max rung"
   so a run can cap at sensual/erotic without hardcore.

Expected result: intensity responds to story rather than phase number; a hardcore moment after a
long mundane build lands harder; tone ladders smoothly because voice is stable and only heat
changes; the user's "no hardcore" preference remains a first-class cap.

---

## E. All open questions - options, pros/cons, expected results

### E1. Turn-based vs continuous world clock (Part 9 Q1)

Context: decides how time flows and what "a day in the world" means. Blocks W1 (world
simulation) and the per-scenario timeline requirement (section B). Expanded 2026-11-02.

**Option A - Turn-based with time abstraction (closest to status quo)**
- Design: no clock. Each turn, the director declares a time delta (derived from Tempo/Span);
  off-screen activity is computed on demand only when a character is needed; day/timeline are
  counters.
- Pros: deterministic and replayable (seeded RNG); cheapest to build; clean mapping of
  turn = scene = prompt batch; existing encounter/time-skip machinery reused; debugging stays
  simple (rp-session-debug).
- Cons: mundane life exists only when narrated; no schedule data, so "he gets home at 6pm" can
  never constrain anything; temporal pressure is prose only; timeline scenarios are decorative
  (a "weekend" exists only because prose says so); no time-based surprise events.
- Expected outcome: lowest risk and lowest payoff. Per-scenario timelines become cosmetic
  labels; dislikes 8 (characters not alive) and 9 (no surprises) are unchanged.

**Option B - Continuous world clock**
- Design: absolute simulated time; each turn advances a variable duration; characters have
  clock-anchored schedules; events are scheduled at times; narrated scenes are "moments" picked
  from the clock.
- Pros: schedules and deadlines are real data; deadlines generate tension naturally; timeline
  scenarios (1 day / weekend / summer) fall out exactly; temporal surprises (husband home
  early) emerge from schedules alone.
- Cons: largest rework; turn semantics get ambiguous (one turn at 3-day granularity = how many
  interactions?); the turn-based interaction-history window must be reconciled with clock time;
  replay/undo is harder; the Continue UX changes (a turn may silently skip days); risk of
  incoherence between skipped time and narrated moments unless a "narrated moment" concept is
  added.
- Expected outcome: the most alive world and the best timelines, at the highest cost and risk;
  realistically requires redefining what a "turn" is.

**Option C - Hybrid: turn-driven generation + simulated clock (recommended)**
- Design: turns remain the generation unit. Each turn, the director chooses a duration to
  advance (driven by Tempo/Span and the beat budget); the simulation then advances every
  character over that duration (schedules evaluated, off-screen events fired); the next
  narrated moment starts at the new clock time. Seeded RNG keeps replay.
- Pros: schedules and deadlines are real; timeline spans are enforced by data; mundane life is
  computed rather than narrated; the turn machinery is untouched; replay preserved via seed;
  the duration choice is one director rule instead of a re-architecture.
- Cons: two time concepts (interaction index vs simulated clock) must stay consistent; schedule
  rows + a sim ledger are new state; the duration-choice rule needs care (what does Linger do to
  the clock?).
- Expected outcome: deadlines and per-scenario timelines work, the world feels alive, the
  engine stays turn-based. Recommended.

Decision impact: DECIDED 2026-11-02: Option B (continuous world clock). The definition of a
turn will be redefined to fit the clock; this is split into its own independent research item
(backlog B-173). W1/W2 depend on the B-173 design. (For the record, the earlier recommendation
was C, which unblocked W1 now; the operator chose B and accepted the turn redefinition.)
B-173's research brief - decision criteria, the documented Option-C-hybrid fallback, and the
turn-denominated machinery inventory - lives in
`specs/Planning/B-173-continuous-world-clock-research/README.md`.

### E2. Director: planner vs reactive vs hybrid (Part 9 Q2)

> **ROUND-4 (2026-11-03):** amended by section G.2 - deterministic storylet director; the optional LLM outline only biases salience.

ADOPTED 2026-11-02: hybrid (Option C). Full analysis retained for the record.

**Option A - Planner (LLM arc outline)**
- Design: at arc start, an LLM produces an outline (checkpoints, milestones, key beats); each
  turn, the director executes the next planned beat; replan every K turns or on divergence.
- Pros: real story shape (beginning/middle/end); foreshadowing and payoffs possible; consistent
  long arcs; per-arc LLM cost only.
- Cons: rigidity - plans can fight emergent stats and events; a bad plan locks in without replan
  logic; surprises are limited to deviations; extra latency at arc start; outline text consumes
  prompt budget.
- Expected outcome: the strongest "a story is being told" result; risk: plans can read as
  scripted - a subtler version of the current theme-script problem.

**Option B - Reactive director**
- Design: per-turn beat choice from structured state (stats, perception, world, theme
  pressures, recent beats) via rules or one small LLM call.
- Pros: cheapest; maximal surprise; adapts instantly to steering and emergence; no plan to
  contradict.
- Cons: no long-range structure; stories can meander or loop (today's "no story" complaint in a
  new form); foreshadowing impossible; endings can feel arbitrary; quality depends entirely on
  the beat-choice rules.
- Expected outcome: lively but shapeless; on its own it likely fails the "always a story"
  requirement.

**Option C - Hybrid (adopted)**
- Design: reactive per-turn beats constrained by a coarse cached outline (checkpoints, not
  full beats), refreshed every K turns or on major events (milestones, steering, big semantic
  events).
- Pros: story shape plus surprise; bounded LLM cost; the outline is a safety net, not a script;
  steering can mutate checkpoints without breaking the beat loop.
- Cons: two mechanisms to design and tune; outline staleness/replan rules needed; small per-arc
  planning cost remains.
- Expected outcome: coherent arcs with emergent detail; K and replan triggers are config.
  Recommended and adopted.

Decision impact: remaining design work is the outline schema and refresh policy (W2 scope).

### E3. Husband-as-character autonomy / discovery arc (Part 9 Q3)

Context: whether the director scripts the husband's discovery, or it emerges from state.

**Option A - Director-managed discovery arc**
- Design: discovery is a planned sequence (suspicion rises -> investigates -> confronts);
  the director schedules its beats.
- Pros: guaranteed emotional payoff; dramatic timing controllable; works even when the husband
  is a passive background character.
- Cons: the current theme-script problem transplanted to the director; discovery feels
  scheduled; every run converges the same way (dislikes 3 and 9); assumes discovery is desired
  in every scenario.
- Expected outcome: reliable but predictable; risks reproducing "the theme says what will
  happen and it does."

**Option B - Emergent from the perception model (recommended)**
- Design: the husband's knowledge is data (PerceptionModel, section C). Discovery events are
  generated when perception leaks: proximity (B-169 line-of-sight), evidence objects (a text, a
  smell), a rising suspicion stat. The director adds pressure (suspicion events, coincidences)
  but does not schedule the reveal.
- Pros: organic; every run differs; serves the surprise and living-characters goals; the same
  machinery powers both discovery and denial (he can miss it); the operator can steer pressure
  up or down.
- Cons: may never fire without tuning (needs a suspicion/pressure mechanism); timing is less
  controllable; harder to guarantee a specific beat; needs calibration (E17 acceptance criteria
  should include a discovery-rate metric).
- Expected outcome: recommended; discovery feels earned; the tuning burden is real but small.

**Option C - Fully operator-driven**
- Design: no auto-discovery; the operator steers the husband (or any character) manually.
- Pros: total control; zero tuning; good for curated runs.
- Cons: unattended auto-play has no discovery drama; fails "sit back and let it run" for this
  theme element.
- Expected outcome: fine as a session mode, not as the default.

Decision impact: DECIDED 2026-11-02: Option B (emergent) is a CORE requirement that must be
implemented properly. Additionally, character REACTIONS to events must be per-character and
dynamic - computed from that character's perception, disposition, and stats, never scripted.
C remains available as a session mode.

### E4. Keep the 6-phase scaffold? (Part 9 Q4)

Context: the Opening/BuildUp/Committed/Approaching/Climax/Reset scaffold is the universal
skeleton today; the operator dislikes gates and phases (dislike #2).

**Option A - Keep as the universal skeleton (status quo)**
- Pros: structure for the free-running LLM; all existing theme content works; zero change.
- Cons: the same shape is imposed on every story regardless of scenario or timeline; phase
  guidance authors must fit the mold; the operator's dislike persists; a 1-day scenario and a
  summer scenario get the same six rungs.
- Expected outcome: status quo.

**Option B - Theme-authored option (recommended)**
- Design: themes declare whether they use the scaffold (legacy themes: yes, unchanged) or run
  scaffold-free (new tendency-style themes). The director owns progression either way; when
  used, the scaffold is a beat-template library, not the controller.
- Pros: zero content break - existing themes keep working day one; new-format themes skip the
  disliked structure; theme migration (E15) is removed from the critical path.
- Cons: two modes to design, test, and maintain; a per-theme flag in the UI; docs must explain
  the difference.
- Expected outcome: smooth transition. Recommended.

**Option C - Fully retire the scaffold**
- Pros: cleanest architecture; one progression path.
- Cons: breaks every existing theme until E15 migration completes; high short-term risk.
- Expected outcome: only viable after migration; not a first step.

Decision impact: DECIDED 2026-11-02: Option C - fully retire the scaffold. The operator is not
concerned with legacy compatibility; all existing RP content may be purged if required (dev POC
posture). This simplifies E15: new-format-only, no dual-format support or conversion tooling.

### E5. Event-generator configurability (Part 9 Q5)

> **ROUND-4 (2026-11-03):** resolved by section G.10 - catalog entries carry a scope; inheritance is explicit, never a silent fallback.

**Option A - Global weights only**
- Pros: one tuning surface (a settings page); minimal UI; easy to reason about.
- Cons: one size fits all scenarios; a campground cannot differ from home life without authoring
  hacks; scenarios lose authorial voice.
- Expected outcome: simple but flat worlds.

**Option B - Per-scenario weights only**
- Pros: full authorial control per world; scenarios become distinct; directly serves "scenarios
  are the world."
- Cons: every scenario must be configured to behave; more authoring; scenarios without config
  behave poorly - and the no-fallback rule forbids a hidden code default, so the default must
  be explicit config.
- Expected outcome: richest worlds at the highest authoring cost.

**Option C - Both, scenario overrides global (recommended)**
- Pros: global defaults keep new scenarios usable; per-scenario overrides give authorial
  control; the precedence rule is simple.
- Cons: the most UI (global settings plus a per-scenario tab); precedence must be documented
  and tested.
- Expected outcome: recommended; the global layer doubles as the explicit configured default
  for scenarios that do not override (satisfies the no-fallback contract). Counts toward the
  E14 config-surface budget.

Decision impact: C, with a precedence test in the W4 design spec.

### E6. LLM-call budget

> **ROUND-4 (2026-11-03):** amended by section G.9 - calls are per interaction today; the Drama Engine declares its budget per role.

Current: ~7 auxiliary calls/turn (actor selection, ordering, semantic inference, auto-steer,
location detection, decision points) + N actor responses + narrative close. Options: batch and
dedupe auxiliary calls (combine semantic + steer into one analysis call), heuristic/local
fallbacks for ordering and time-of-day, schedule planning calls per arc (not per turn).
Expected result per choice: unchanged cost blocks the director; batching keeps per-turn cost
near-flat with a richer pipeline. DECIDED 2026-11-02: auto-steer merges into the director's
analysis call (beat choice + steer text in one call).

### E7. Prompt-budget eviction

> **ROUND-4 (2026-11-03):** amended by section G.9 - budget enforcement is disabled today; the Drama Engine uses explicit section budgets with fail-fast overflow.

Options: raise MaxPromptChars (cost/latency), compress Zone B harder (continuity loss),
retrieve-top-k history via RAG instead of a full window (recommended), and replace raw theme
guidance with a compact director state summary. Expected result of the recommendation: director
state fits WITHOUT evicting continuity; raw guidance shrinks because the director's beat
directive replaces it.

### E8. Anti-thrashing when the lock goes

> **ROUND-4 (2026-11-03):** amended by section G.2 - cooldowns + hysteresis + switch cost; no locks (including no sticky reason lock).

Options: commit windows (minimum turns before a theme switch), hysteresis thresholds (new theme
must lead by X), switch costs (penalty on recent switchers), director arc-lock (switch only at
arc boundaries). Recommendation: commit windows + hysteresis as config. Expected: no
turn-to-turn oscillation; theme shifts happen at story-appropriate moments.

### E9. Semantic-event taxonomy sufficiency (for W3 relationship model)

> **ROUND-4 (2026-11-03):** resolved by section G.3 - a global fact-type catalog independent of themes (extraction v2).

Options: extend the existing config-backed taxonomy with relationship events (guilt, distance,
resentment, trust) - recommended; derive relationship from the 5 stats (weak); add a separate
LLM relationship-inference call (cost). Expected: W3 becomes feasible on existing
`RPSemanticEventMapping` infrastructure with new events authored in DB + UI.

### E10. Run-completion semantics

See B.3 (E1-E4 table). Expected result of E4-hybrid: runs end at the timeline boundary with a
closing scene, or earlier when the arc resolves; operator can extend.

### E11. Steering UX through the director

> **ROUND-4 (2026-11-03):** amended by section G.5 - steer is realized as `Steer`-provenance facts that fire the same hooks; hard boundaries win over steer.

Recommendation - three tiers:
1. `/steer` = immediate prose-level override, bypasses the director (status quo behavior).
2. Staged directions = plan mutations (batch scene plan, existing B-076).
3. Plain user messages = director hints (the director weaves them into the next beat).
`/nextphase` becomes "advance to the next director checkpoint." Expected: the full control
spectrum (force / shape / suggest) survives the re-architecture. AUTHORITY (DECIDED 2026-11-03,
round-3 A3): steer ALWAYS wins - when a steer contradicts the plausibility gate, the director
rationalizes a reason retroactively (the conflict becomes a feature serving requirement 5).

### E12. Image-toolchain coupling

The beat->image pipeline (`SceneImageBeatAnalysisService`) consumes beat descriptors. The
director must emit beats in a compatible shape (beat type, intensity, participants) or a thin
mapper is needed. Expected: verify the contract before declaring the toolchain untouched;
the composer/prompt-compiler side stays as-is.

### E13. Parity definition for shadow-mode removal

> **ROUND-4 (2026-11-03):** superseded by section G.9 - no shadow mode; CorpusRunner cannot run sessions; superiority gates via the W0 harness.

Use `DreamGenClone.CorpusRunner` with STATISTICAL parity (round-3 B4): with temperature 0.7,
old-vs-new pipeline outputs diverge from sampling noise alone, so parity is measured as N-run
distributions per metric (ending diversity, off-screen appearance rate, word-target adherence),
never golden diffs; deterministic replay applies to sim/perception layers only. Expected: an
objective gate; shadow mode removed only when the harness passes at configured thresholds.

### E14. Config-surface inventory and sizing

> **ROUND-4 (2026-11-03):** amended by section G.10 - one generic catalog editor + CEL + markdown import instead of per-entity screens. **ROUND-4b:** the generic editor is replaced by guided editors per catalog kind (ARCHITECTURE-V2 section 18.1).

Every new control (schedules, event weights, seeds, relationship dimensions, director
tendencies, beat taxonomy, pacing enforcement, end behavior, max-rung) must be DB-persisted and
UI-backed. Requirement: per-stage config inventory in the design spec BEFORE code, so effort is
honest. Expected: avoids the epic stalling on un-sized UI work.

### E15. Theme data migration

> **ROUND-4b (2026-11-03): SUPERSEDED** by section G.13 and ARCHITECTURE-V2 A-31 / D-22 - legacy formats and code are
> retired, but the legacy CONTENT is migrated (conversion tooling is an epic deliverable).

DECIDED 2026-11-02 (with Q4): legacy is not a concern; existing RP content may be purged.
Simplified plan: new-format-only going forward. No dual-format support, no conversion tooling.
Expected: theme authoring starts fresh against the tendency/event data model.

### E16. Determinism / replay

> **ROUND-4 (2026-11-03):** amended by section G.9 - replay = deterministic layers over the journaled LLM outputs; a seed alone reproduces nothing past step 1.

Layer 1 needs seeded RNG persisted per session and a single randomness service (the
`rp-session-debug` workflow depends on reproducible sessions). Expected: debuggable sessions even
with stochastic events - the seed, not the outcome, is the config.

### E17. Acceptance criteria for the epic (draft)

> **ROUND-4 (2026-11-03):** amended by section G.9 - metrics run in the W0 harness; thresholds are operator decision O-3.

- Ending diversity: N identical-config runs produce at least M distinct resolution categories.
- Discovery rate (Q3 core): with pressure applied, discovery fires in at least D% of runs
  before the timeline end; runs without pressure rarely trigger it.
- Off-screen life: characters appear in prose without having been selected for the turn.
- Chat (perception mode): a character's answer contains no knowledge outside its perception
  model. Chat (omniscient mode, the default): answers may cover the full session.
- Pacing: word-target adherence within X% per Tempo setting.
- Timelines: a 1-day scenario and a summer scenario differ measurably in day advancement.
- Replay: same seed + same inputs = same simulation state (prose may vary).

### E18. Cheap-path costing (the unexamined alternative)

> **ROUND-4 (2026-11-03):** superseded by section G.9 - the strangler module and evidence-gated slices replace the cheap-path track.

Proximate fixes inside the current architecture: encounter-threshold config (fix B-171 first),
position-2+ pacing coverage, a stochastic world-event injector into existing slots, and a
high-switch-cost soft lock. Each is days, not weeks; together they attack dislikes 1/3/7/8/9
without a director. The epic must state, per scoping item, why the structural path beats the
cheap path. Expected (candidate ordering ONLY - the operator's Stage 2 ordering decision is
still pending): an evidence-based go/no-go for W2 after W1+W4 are measured.

---

## F. What happens to themes, and the new cores (operator questions, 2026-11-02)

### F.1 Themes do not disappear - they decompose

The operator's concern ("if themes are removed, how are NTR etc. incorporated?") has a concrete
answer grounded in the measured theme data (`THEME-DATA-INVENTORY-2026-11-02.md`): 17 themes
(13 enabled), 85 phase-guidance rows, 1,701 keywords in 42 groups, 85 stat affinities,
27 fit rules / 109 clauses, 210 gate rules, 336 AI notes, ~456 semantic mappings, 8 successor
links, 2 machine definitions. What is RETIRED is the phase-guidance SCRIPT and the gate/machine
controllers. What survives is the tendency content:

- Theme identity + weight -> tendency identity.
- Keywords -> tendency detection signals and event vocabulary.
- Stat affinities -> tendency stat pressures.
- Fit rules (27 rules / 109 clauses) -> RETIRED as a mechanism. Their job (does this
  tendency fit THIS character's current state) is absorbed by W9 reason-fit and W10
  compatibility. Keeping them as a separate scoring layer would duplicate those two models -
  the user's suspicion that they smell like the old system is correct.
- Semantic event/stat mappings -> the perception/feedback layer, extended (see F.3).
- Successor links -> tendency-transition boosts.
- Phase guidance/directive prose -> REPLACED by the escalation curve (F.2).
- Gate rules (210) and machine definitions (2) -> retired.

So a session created "with NTR" still selects the NTR tendency bundle (affinities, keywords,
events, curve); what changes is that the tendency bends the story instead of scripting it.

### F.2 The escalation curve preserves gradual build (the property the operator liked)

> **ROUND-4 (2026-11-03):** amended by section G.2 - curves become progression definitions advanced by storylet hooks; shapes derive from span + tempo. **ROUND-4c:** withdrawn by section G.14 - an authored milestone order is a per-theme phase list; arcs are recognized from facts and never steer.

The one genuinely good property of theme+phases was: sessions started slow and moved to climax
instead of jumping to erotic scenes. That property is preserved by replacing the universal
6-phase scaffold with a PER-THEME ESCALATION CURVE:

- A theme-authored curve on a normalized 0..1 arc: milestones (spark, friction, crossing,
  discovery, aftermath) with target intensity at each milestone and a tempo between them.
- The director places beats along the curve: it must satisfy a milestone's prerequisites before
  the next one (the "no jump" constraint). Transgression milestones require the plausibility
  gate (F.3).
- Slow-burn is the default curve shape; a theme may author a fast curve, but sessions never
  skip milestones unless the curve says so (or the operator steers).
- Curves are config (DB + UI), so a theme that "moves too fast" is fixed by editing its curve,
  not by cloning a theme version (which is what the v2/v3/v4 roster shows today).

**What is actually different from the old phases (the honest answer).** The milestone list
looks like a renamed 6-phase enum, and if that were all it is, it should be rejected. The
differences are structural, and each is a hard requirement of the design:

1. **Event-driven, not threshold-driven.** Today phases advance because a counter hit a
   configured number (210 gate rules on TurnCountInPhase / stat averages) and the phase's
   guidance prose then ORDERS the LLM to write the climax. The curve advances only when the
   story's own events happen: crossing fires when the plausibility gate passes (active reason +
   resistance-breaks), discovery when perception leaks. Milestones are ACHIEVED, not timed.
2. **Per-theme AND per-scenario-timeline data.** The old scaffold was one fixed shape for every
   theme, scenario, and timeline. A 1-day scenario curve has ~3 milestones at hour granularity;
   a summer curve has many, with compression. One enum cannot express that.
3. **No prose payload.** Old phases injected guidance/directive text verbatim - the phase told
   the model WHAT to write. A milestone is a state marker + intensity target only; what
   actually happens there is generated by the director from world/perception state. The curve
   constrains pacing and intensity, never content.
4. **Optional and branching.** Old sessions MUST pass through all six phases. Curves may be
   absent (director free), partial (only an ending), or branching (crossing OR near-miss ->
   return-to-marriage); discovery and aftermath are not guaranteed - denial is a real path.
   In NTR specifically, DISCOVERY IS A BRANCH POINT, not an ending: it can open the pretence,
   complicity, stag/vixen, or confrontation arcs (see F.7).
5. **No preset order guarantee beyond prerequisites.** Milestone order is authored data; the
   "no jump" constraint is the only universal rule.

The curve is the spiritual successor to phases; the five properties above are what make it a
different mechanism rather than a rename.

**Milestone mechanics are the open sub-problem.** How milestones are SET (authored) and how
ACHIEVEMENT is evaluated is its own research item: backlog B-175, brief in
`specs/Planning/B-175-milestone-achievement-evaluation/README.md`. Naive single-event triggers
are explicitly out of scope - the current `encounter-completed` 0.70-threshold gate is the
cautionary example of what NOT to repeat.

### F.3 Plausibility / motivation model (NEW CORE - why she crosses)

> **ROUND-4 (2026-11-03):** amended by sections G.3 and G.4 - reasons are state tracks; the deadlock decision is amended (bounded pressure + computed "resisted" branch); transgression roles are bound by the scenario.

The operator's requirement: the woman's transgression must always be plausible; there must be a
story for why she chooses it; the engine should ALWAYS be trying to find a path, even for the
perfect marriage; neglect and suffocation are different paths to the same crossing.

Design (new workstream W9):

- **Reason catalog** (DB + UI, config-backed): named reasons - neglect (husband pays no
  attention), suffocation (husband pays too much attention), appreciation-starved,
  reawakening (midlife / rediscovered desire - the "Wife's Reawakening" theme is exactly this),
  opportunity + chemistry, emotional drift, revenge. Each reason has: entry conditions (stat
  bands + marriage-dynamic signals), a progress track, supporting events, and a signature
  crossing-event.
- **New semantic events**: the current taxonomy (~48 events) describes WHAT happens and has
  husband-reaction events (husband-neglect-felt, husband-attentive), but NO reason events.
  Add reason-signal events (neglect-felt-by-wife, suffocation-felt, unappreciated, rediscovered-
  desire, etc.) so reasons are detectable and progress is measurable.
- **Plausibility gate**: transgression milestones on the escalation curve require an ACTIVE
  reason with sufficient progress. No reason, no crossing - the director keeps building reason
  pressure instead (this is "always trying to find a path").
- **Path selection**: the event generator biases pressure toward the reason that best fits the
  current stats/dispositions; different character profiles therefore produce different reasons
  and different stories (the same outcome, different why - exactly the operator's example).
- The internal research corpus for authoring the initial catalog:
  `specs/v2/ThemeDefinitaions/seduction.md` (seduction dynamics, fit logic) and
  `character-stat-presets.md`.
- **Deadlock handling (DECIDED 2026-11-03, round-3 A2):** every scenario ships at least one
  seeded reason, AND the pressure budget escalates the longer the deadlock lasts (stronger
  coincidences/opportunities the event generator may schedule). An explicit "she never
  crosses" ending is allowed only when authored, never as a silent outcome. W9's spec depends
  on this.

### F.4 Unlimited cast + character compatibility (NEW CORE)

> **ROUND-4 (2026-11-03):** amended by section G.3 - compatibility lives in dyad vectors; progression instances per role binding.

- Cast is scenario data today (ScenarioCharacter + RoleDefinitions); nothing hardcodes 3
  actors. "Unlimited other men and supporting characters" is a presence/perception/selection
  concern, not a core limit - the world simulation (W1) plus actor selection already scale.
- NEW: **pairwise compatibility model** (workstream W10): computed dimensions between
  character profiles (chemistry, alignment, friction, shared history). "Click" pairs raise
  seduction-event probability and mutual-desire deltas; "clash" pairs suppress them and raise
  conflict events. Compatibility is recomputed on stat drift, so relationships evolve.
- Compatibility feeds: actor selection, event generation, seduction-trope choice (F.5), and the
  reason-selection path (F.3). It makes "some profiles make cheating unlikely, others click"
  a computed property, not prose.

### F.5 Seduction tropes

> **ROUND-4 (2026-11-03):** amended by section G.2 - a trope = an agent prior + a tagged storylet set; the primer's "seduce in every response" mandate is not carried over.

The 8 archetypes already exist twice over: `SeductionArchetypeCatalog` (Charmer, Competent,
Confidante, Dominant, Mysterious, Protector, Situational, Tease) and the `otherman-*` semantic
events, plus the "Seduction style:" prompt line in CharacterDataSlot. In the new model:

- Trope = a per-other-man behavior profile (config): which events it emits, its pressure style,
  its opening tactics.
- The compatibility model decides which trope CLICKS with this wife's profile (a Mysterious
  other man may click with one wife and clash with another).
- Tropes remain authorable data; a new trope is a catalog entry + event template, not code.

### F.6 Extensibility: adding and changing concepts when they do not work

The operator's "how will new concepts be added or changed if they do not work as intended" is
answered by the architecture's own rules:

- Everything behavioral is data: tendencies, escalation curves, reasons, tropes, compatibility
  dimensions, event templates, intensity ladders. All DB-persisted and UI-backed (no-fallback
  contract).
- Authoring paths: UI editors (like today's theme editor) + markdown import (the
  `ImportFromMarkdownAsync` workflow the ThemeDefinitaions corpus already uses).
- Feedback loop: every new-layer decision emits debug events (constraint checklist); E17
  acceptance metrics (discovery rate, plausibility-gate pass rate, curve-adherence) measure
  "works as intended"; a concept that fails is tuned in data, and only truly new mechanisms
  require code (via the RP-engine change gate).
- Versioning: concepts are versioned data rows (the v2/v3/v4 theme pattern becomes config
  versioning with migration/validation, not content clones).

### F.7 Epistemic depth and pretence (operator nuance 2026-11-02)

> **ROUND-4 (2026-11-03):** amended by section G.3 - beliefs are truth-valued (false beliefs allowed), levels 0..2 + pretence; level 3 deferred.

The operator's nuance: the husband can discover but pretend he has not; the wife may know he
knows but pretend she does not; the husband may not know she knows; or he knows that she knows
that he knows - each combination producing different outcomes. In NTR, husband discovery is NOT
the end; it can be the BEGINNING (complicity, voyeur participation, stag/vixen, open cuckoldry).
The flat perception model ("X knows P or not") cannot express this. The design becomes an
EPISTEMIC + PRETENCE model (W8), with these elements:

1. **Proposition-keyed belief rows.** Key story facts are explicit propositions
   ("the affair is happening", "husband has discovered", "wife knows he knows"). For each
   actor and proposition, store: suspicion level (0..1, uncertainty allowed - he can SUSPECT
   without knowing), certainty flag, and the belief level (first-order: knows P; second-order:
   knows that Y knows P; third-order: knows that Y knows that X knows P).
2. **Practical recursion cap.** Model levels 0-3 explicitly; "common knowledge" (everyone
   knows, everyone knows everyone knows, and so on) is a terminal epistemic state, not an
   infinite ladder. The cap is a documented design constant, not a hidden behavior knob.
3. **Performative stance (the pretence layer), separate from epistemic state.** For each actor:
   shows-knows / hides-knows (pretends not to know) / probes (acts normal while testing
   reactions) / feigns-innocence. Pretence is a BEHAVIORAL directive derived from epistemic
   state + character disposition (some wives maintain the facade; some husbands confront). It
   drives the prompt behavior frames, not the knowledge rows.
4. **Branch outcomes from the epistemic matrix.** The director's arc choice after discovery is
   a function of the epistemic matrix, not a scripted beat: nobody-knows = denial/ignorance
   arc; he-knows-he-pretends = silent-cuckold arc; she-knows-he-knows-both-pretend = mutual
   facade arc (the `infidelity-public-facade` themes are exactly this state); common knowledge
   = confrontation or open complicity (`threesome-stag-vixen` is this state made explicit);
   he-knows-she-knows-he-knows = a different negotiation dynamic than one level below.
5. **New semantic events.** The taxonomy needs pretence signals: husband-pretends-ignorant,
   wife-pretends-unaware, probing-behavior, facade-holds, facade-cracks, mutual-pretence. These
   are authored into the config-backed event catalog like every other event.
6. **Milestones over epistemic states (B-175).** "Husband has discovered" is an epistemic
   milestone with its own achievement condition (perception rows + pretence evidence); the
   escalation curve branches on it instead of ending. B-175's spec must cover epistemic
   milestones and branch semantics, not just event milestones.
7. **Interrogation gains a FACADE answer mode** (C.6): the character answers the way they
   would perform in-session - preserving pretence - alongside the omniscient and
   perception-scoped modes.

Existing data already encodes the pretence concept: `infidelity-public-facade*` themes
(facade maintenance), `infidelity-public-discovery`, `threesome-stag-vixen` (discovery as
beginning), and the `excuse-cover` / `near-discovery` / `lying-to-husband` events. The
epistemic model gives those concepts a computed home instead of prose.

### F.8 Partner stance dynamics (operator's dynamic-outcomes question, 2026-11-03)

> **ROUND-4 (2026-11-03):** amended by section G.3 - stances are derived intentions over one state model, not stored five-axis vectors.

The husband is NOT an observer whose discovery is a milestone - he is an AGENT with a STANCE: a
multi-dimensional disposition toward the wife's needs, the affair, and his own role in it. The
stance decomposes into five orthogonal axes, each COMPUTED per session, never authored as prose:

1. **Awareness axis (epistemic, W8).** What the husband knows: about the wife's NEEDS, about
   the attraction, about the affair, about her knowing that he knows (levels per F.7).
2. **Caring axis (valuation).** indifferent / cares-about-her-happiness (compersion) /
   cares-about-his-own-desires (perverse) / conflicted.
3. **Stance axis (behavioral intent toward the affair).** opposing / indifferent / unknowing
   passive facilitator / knowing passive facilitator / open encourager / covert colluder
   (with the other man) / active participant.
4. **Communication axis.** silent-covert (nobody knows his stance) / signaled-but-unspoken /
   open / SPLIT (colludes covertly with the other man while maintaining a facade to the wife -
   asymmetric communication).
5. **Certainty / temporal axis.** Stance values evolve over the session; key transitions are
   milestone-driven (crossing, discovery, aftermath).

Every one of the operator's example stances maps to a computed state:

- **Fully ignorant of her needs and actions; may not care.** Awareness low on both
  propositions + caring=indifferent. The needs-fulfillment computation (W9) shows large gaps
  he never perceives; the perception model keeps her signals from reaching him (obliviousness
  disposition).
- **Passively encouraging UNKNOWINGLY.** Events generated from the needs gap carry
  intent=none-for-the-affair; the model records INTENT-vs-EFFECT separately - his actions
  pushed her toward it, but he does not know that. (The "he pushed me away" reason is true in
  fact but not in intent.)
- **Passively encouraging KNOWINGLY, no permission or words.** Awareness high,
  communication=covert, stance=knowing-facilitator; his opportunity-creating events carry
  intent=encourage while her knowledge of his stance stays low.
- **Encouraging openly.** Communication=open; permission events shift HER reasons - permission
  can lower restraint but can also remove the taboo thrill (a dynamics rule the engine models,
  not a static flag).
- **Colluding with the other man without her knowing.** A multi-party SECRET proposition ("the
  men are colluding"): husband knows, other man knows, wife does not. Coordination happens in
  wife-absent scenes (off-screen world sim, W1) and via signals she never perceives (B-169
  line-of-sight). The husband maintains a facade to her (F.7 pretence).
- **OK with it for her happiness.** Caring=compersion; supportive events; her reason path
  becomes "sanctioned" and her guilt dynamics change.
- **OK with it for perverse reasons.** Caring=self-serving; the vicarious stance drives voyeur
  events - the B-169 vantage system already models the husband hidden on the deck, watching.
- **Regret or shame AFTER it becomes real.** Post-reality re-evaluation: stances carry an
  expectation-vs-actual rule. Pre-affair dispositions predict an expected post-reality emotion;
  the milestone transition recomputes the ACTUAL response (high perversity + high
  shame-proneness -> shame spike after the first crossing; indifference + attachment ->
  surprise hurt). The event generator then emits regret/shame events, feeding the wife's guilt
  and the next arcs.

Active-session mechanics (per turn):

1. **SEED.** Compute each character's stance vector toward every other character and toward the
   affair propositions, from profiles + scenario + history. New profile disposition inputs:
   attentiveness, obliviousness, jealousy, cuckold-tendency, shame-proneness, altruism. The 4
   existing HusbandAwarenessProfiles are the seed config.
2. **PER TURN.** (a) the world sim advances and the event generator schedules
   STANCE-FLAVORED events (his neglect events, his innocent pushes, his covert signals to the
   other man) with explicit intent + communication fields; (b) the perception model updates
   knowledge rows per witness; (c) needs-fulfillment recomputes and feeds reason progress (W9);
   (d) the milestone evaluator (B-175) evaluates stance-aware milestones ("husband is
   knowingly facilitating" is a detectable STATE, not just an event); (e) the director picks
   the next beat consistent with current stances; (f) prompts render stances as COMPUTED
   behavior frames (the husband's prompt says "you know and approve but have not said so"
   because the model computed it, not because a theme said it).
3. **MILESTONE TRANSITIONS.** The stance re-evaluation pass fires on
   crossing/discovery/aftermath: post-reality shifts (regret, shame, relief, escalation) are
   computed and generated as events.
4. **ARC SELECTION.** The director's branch choice (F.7) uses the full stance vector - silent
   cuckold, open cuckold/stag, collusion arc, denial, regret arc, confrontation - so vastly
   different husband profiles produce vastly different sessions (the operator's variation
   requirement).

The old FinishingMove / SteerPosition matrix rows encode husband-role behaviors; they become
stance-driven catalogs in W3's spec.

### F.9 Wife stance + couple co-evolution (operator question, 2026-11-03)

> **ROUND-4 (2026-11-03):** amended by section G.3 - role-agnostic agents; influence applies only through perceived facts.

The wife is an AGENT, not the object of the other man's pursuit. She holds the same shared axes
as the husband (awareness, caring, communication, certainty - F.8) plus wife-specific axes:

1. **Pursuit mode.** passive (she receives; others initiate) / covert pursuit (secretly
   seeking other men for sex) / permission-seeking (working on the husband's acceptance -
   passively hinting or actively negotiating) / open.
2. **Beneficiary.** for-herself (physical need, validation, thrill) / for-him (serving his
   fantasy, "for the marriage") / mixed. This answers "doing it for her husband vs for her own
   needs."
3. **Emotional response.** complacent-dutiful / thrilled-and-addictive / guilty-conflicted.
   This axis is STATEFUL with momentum: thrill feeds desire, desire feeds frequency - a
   positive feedback loop the engine models explicitly.
4. **Affair-control.** bounded (rules and limits) / escalating / out-of-control. Runaway
   dynamics: attachment, risk tolerance, and frequency cross thresholds into out-of-control,
   which raises discovery risk and generates arc branches (affair endangers the marriage /
   becomes open / collapses).

The operator's examples map directly:

- **Secretly pursuing for the sex she wants and needs:** pursuit=covert, beneficiary=self,
  emotional response per profile (thrill or relief), husband-awareness low (pretence layer
  active).
- **Passively or actively trying to get him to be OK with it:** pursuit=permission-seeking;
  stance-influence events (hints, tests, negotiations) directed at HIS stance.
- **Doing it for her husband:** beneficiary=for-him; emotional response complacent (dutiful,
  going through the motions) or conflicted.
- **Finding it thrilling and addictive:** emotional response=thrilled with momentum; the
  addiction loop raises frequency and affair-control escalates.
- **It may grow out of control:** affair-control crosses escalation thresholds; runaway events
  fire (missed limits, emotional attachment to the other man, risk-taking), and the director
  branches accordingly.

Couple co-evolution (the core W3 mechanic):

- Stances are NOT independent vectors. The marriage is a two-agent system with
  STANCE-INFLUENCE mechanics: each character's events can mutate the partner's stance,
  moderated by dispositions. She tests his tolerance -> his certainty/acceptance shifts; he
  signals approval -> her beneficiary shifts to for-him; he colludes with the other man -> her
  pursuit becomes sanctioned without her knowing why.
- The he-knows-she-knows recursion (F.7) selects her STRATEGY: if she believes he would be
  hurt, she stays covert; if she believes he would accept, she moves to permission-seeking or
  open; if she knows he knows and pretends not to, her pursuit stays covert while her
  communication axis flips to facade.
- **Arbitrary pair-secrets.** The epistemic model must support secrets held by ANY pair
  against the third: wife+other-man (the affair), husband+other-man (collusion, F.8),
  husband+wife (stag/vixen - both know; the other man may not know the husband knows). F.7's
  proposition rows are per-actor already; this is now an explicit requirement.
- **Joint arc selection.** The post-discovery branch (F.7/F.8) is chosen from the JOINT
  stance state (husband vector x wife vector x other-man vector), never from either alone.

Seed config today: the 1 willingness profile + 1 resistance profile are the seed for wife
stance authoring; `wife-desire-other(s)`, `focus-shift`, and `excuse-cover` events are the seed
detection signals for pursuit/thrill/control states.

### F.10 Stance-matrix gap analysis (2026-11-03, brainstorm pass)

> **ROUND-4 (2026-11-03):** amended by sections G.3 and G.5 - the conflict rules in section 5 are resolved there. **ROUND-4d:** section 1 (the other man as a full actor) and the gaps below are the scope of B-193 (section G.15).

Status: UPDATE 2026-11-03. Section 1 is ACCEPTED and expanded per the operator's spec (all
characters run on the actor model; the other man's dynamics derive from his profile + the
scenario/session setup). Sections 2-7 are ACCEPTED by the operator. The profile-coverage
analysis behind section 1 is recorded below and in `THEME-DATA-INVENTORY-2026-11-02.md` section 4b.

**1. Other man as a full actor (ACCEPTED + expanded 2026-11-03).** The operator confirmed:
ALL characters run on the actor model; the other man's dynamics derive from HIS profile + the
scenario/session setup, never authored prose. Spec additions:

- **Relationship-origin axis** (scenario character data, W10): husband's best friend /
  acquaintance / new friend / the wife's friend or acquaintance / her coworker / her friend's
  husband / a random person in the right place at the right time. Origin lives on the scenario
  character; disposition lives in the profile.
- **Role-level default drive:** other men want sex with women - the OtherMan role carries a
  base agenda ("always scanning for opportunities") modulated by a STRATEGY axis: pursuer
  (works for it: boss, bull, cocky, rival, charmer, jedi) vs opportunist (nice guy, nerd,
  needy, coworker proximity) vs mixed.
- **Wife-other-man click:** compatibility (W10) decides which other-man profiles click with
  which wife profiles; no click, no seduction traction.
- **Entanglement outcomes** confirmed as axis values: fling / catches feelings / tries to take
  her away; plus conscience-toward-the-husband and the husband<->other-man dyadic state
  (respect / contempt / rivalry / friendship / co-conspirator).

**PROFILE COVERAGE ANALYSIS (queried 2026-11-03).** The existing 46 seeded CharacterProfiles
already encode most of the disposition space:
- Husband 17: caring, controlling, cuckold, fantasy-driven/hotwife, hidden voyeur, oblivious
  (x2), proud hotwife partner, resentful/bitter, shocked/confused, stag/confident, suspicious,
  swinger (x2), trying-to-recover, workaholic, young/inexperienced. These map 1:1 onto the
  F.8 stance axes (oblivious -> awareness low; cuckold/voyeur/fantasy -> perverse caring;
  resentful/workaholic -> neglect reason sources; stag/swinger/proud -> open-permission
  stances; shocked/recovering -> post-reality states; suspicious -> suspicion).
- Wife 16: cheating, curious/exploring, drifting, dutiful/asexual, empowered, loyal, neglected,
  manipulative/calculated, nympho, prude, religious/guilt-ridden, shy/reserved, hotwife,
  trapped/financially-dependent, trophy/status-conscious, vixen. Map onto F.9 axes and W9
  reasons (neglected -> neglect reason; trapped -> economic dependence; dutiful/asexual ->
  needs gap; guilt-ridden -> guilt loop; nympho -> runaway/addiction; manipulative/trophy ->
  calculated).
- OtherMan 13: boss/authority, bull, charmer, cocky, coworker, ex-boyfriend, experienced
  older man, jedi master, nerd, nice guy, rival, vulnerable/needy, young eager. Map onto F.5
  seduction tropes and the new strategy axis (bull/cocky/rival/charmer/jedi = pursuers;
  nice guy/nerd/needy/coworker = opportunists).

**Gaps found (all in scope now):** (a) no relationship-origin field on profiles or scenario
characters (the operator's origin taxonomy is new scenario data); (b) zero
BackgroundCharacterProfiles - the supporting cast has no profiles yet and must be authored;
(c) no explicit pursuer-vs-opportunist strategy axis (currently implicit in the archetypes).
Also: BaseStatProfiles (legacy stat-preset table) is EMPTY - CharacterProfiles.CharacterStatsJson
is the live store; RoleDefinitions = Husband, Wife, The Other Man, Background Characters.

**2. Missing agents: supporting cast + leak channels.** Friends/family hold stances and
knowledge too. Discovery must be able to happen through THIRD-PARTY leaks (a confidante who
talks), not only direct perception - the perception model needs explicit leak/told-information
channels (punch-list D item "what counts as perceived" becomes leak edges). Scenario-level
social pressure (norms, community) weighs on all characters' stakes.

**3. Missing marital/dyadic state.** (a) attachment-to-spouse (love) as separate from the
caring axis - a wife can love her husband deeply AND cheat; attachment drives guilt magnitude
and regret arcs. (b) power balance in the marriage (affects negotiation outcomes). (c) the
husband's OWN needs (the needs model is one-directional today; his needs shape his stance -
stress, work, his own desires). (d) backstory/history propositions as scenario data (dead
bedroom, prior infidelity by either) feeding the seed computation.

**4. Missing dynamic loops.** (a) guilt-management loop: rationalization, compartmentalization,
projection - distinct from reason progress (seeds: `guilt-suppressed`, `excuse-cover`).
(b) relapse dynamics: a wife who returned to the marriage may relapse; the re-commitment arc
needs his residual suspicion + her addiction loop. (c) husband<->other-man competition/reclaim:
the husband improves himself and competes for her attention; the outcome feeds stance
re-evaluation. (d) emotional-response interaction: his shame <-> her guilt influence each
other. (e) conflict dominance rules: guilty AND addicted - which wins? Needs a resolution rule
(thrill overrides until a guilt-event threshold, then crisis), not silence.

**5. Conflicts within the proposed mechanics (explicit rules needed).**
- Steer-always-wins vs affair-control: a forced crossing must still trigger the post-reality
  re-evaluation pass - steer bypasses the GATE, never the CONSEQUENCES.
- Compatibility click vs plausibility gate: a click must contribute progress to the
  opportunity+chemistry reason (explicit mapping W10 -> W9).
- Joint arc selection vs never-scripted: arcs are a PURE FUNCTION of the joint stance state,
  recomputed at each branch point - emergent by construction, never pre-declared. State this
  so W2/W3 do not re-litigate the boundary rule.
- Stance-influence vs perception: influence flows ONLY through events that at least one target
  PERCEIVES (no telepathy). Perceived-ness is decided by the perception model.
- Pair-secrets vs interrogation/steer: read-only answers may reveal secrets to the operator
  (the operator is outside the fiction - fine). "Inject as steer" must enter through the
  perception model (knowledge for the steered character only) unless the operator explicitly
  chooses broadcast. Rule needed.
- Milestone monotonicity vs stance oscillation: stances can flip repeatedly (approve, regret,
  re-approve); oscillation cooldowns are needed (anti-thrashing, like theme hysteresis).
- Runaway dynamics vs escalation curve: affair-control must feed MILESTONE CONDITIONS and
  branch selection - it must NOT become a second progression clock. Two progression systems
  would fight each other.
- Stance axes vs the 5 stats: the axis-level stat mapping must be specified (which stats drive
  which axes) - the A5 stats->dims rule needs this resolution.

**6. Cross-model wiring gaps.**
- Stance x intensity ladder (W2): whose emotional state gates heat (her guilt lowers
  explicitness, her thrill raises it)? Unspecified.
- Stance x image pipeline: beat descriptors should carry stance context (voyeur framing for a
  hidden husband) - extends the beat->image coupling note.
- Stance x actor selection: stances feed participation hints (a knowingly-facilitating husband
  arranges his own absence) - the event generator does this; actor selection must consume it.

**7. Authoring and verification.**
- Derivation principle: stance axes are DERIVED from profile dispositions + scenario + history,
  never hand-authored per axis (mitigates the config explosion). Archetype presets (oblivious
  provider / attentive cuckold / jealous guardian / colluding friend / etc.) for authoring
  ergonomics.
- E17 additions: stance-trajectory diversity metric (different profile combos produce
  different stance trajectories across N runs); stance-transition debug records with cause
  events.
- Ontology note: unify "stance" naming (the behavioral axis vs the whole model), and clarify
  the communication axis vs F.7's performative stances (facade = a communication mode PLUS a
  pretence stance) so the W3 spec does not fork into two vocabularies.

### F.11 Profiles as priors + session genesis (operator question, 2026-11-03)

> **ROUND-4 (2026-11-03):** amended by section G.11 - genesis v1 = validation + LLM proposals with provenance + explicit acceptance. **ROUND-4d:** restored by section G.15 - genesis is the mandatory session start, and the dedicated design round below is B-193.

**Are the profiles too rigid?** As fixed archetype bundles, yes - that is exactly how themes
v1/v2/v3 reproduced: content was authored PER OUTCOME, so a new outcome meant a new clone. The
anti-clone principle: **author dimensions, compute outcomes.** Under it, profiles become
DISPOSITION PRIORS (inputs to computation), never outcome scripts:

- The 46 existing profiles get re-split into: (1) a disposition vector (attentiveness,
  obliviousness, jealousy, shame-proneness, cuckold tendency, altruism, strategy, conscience,
  entanglement capacity, ...); (2) optional history seeds (backstory propositions); (3)
  optional voice/style prose for rendering. Runtime stats (desire/restraint/...) remain RUNTIME
  STATE, not profile content. Names like "Cheating Wife" become labels, not fate.
- Outcomes (whether she crosses, whether he approves, which arc runs) are computed from
  disposition x scenario x backstory x history - never authored per outcome.
- Profile count is flexible: a few disposition presets + per-session individuation. The
  operator's directive: we do not have to fit the existing set into the new system.

**The gaps get their own design discussion (operator directive).** The F.10 gap items - the
relationship-origin axis, the strategy axis, the background/supporting-cast profiles, backstory
propositions, and the leak channels - are WHERE dynamic different outcomes come from. They get
a dedicated design round owned by W10 + W1 + W11, not squeezed into W3.

**Session genesis (new feature, W11).** The operator proposed an LLM-driven session setup that
analyzes for gaps, asks questions, and fills in the world. Design:

1. The operator picks a scenario and rough characters (or takes defaults).
2. The GENESIS pass analyzes coherence gaps: missing relationship origins, missing backstory,
   impossible reason paths (can THIS wife plausibly cross, and via what reason?), cast gaps
   (no confidante, no other man, timeline mismatch).
3. It asks the operator targeted questions (or proposes answers the operator can accept):
   relationship origins, backstory propositions, seeded reasons, initial stances, a
   compatibility preview (who clicks with whom), and the needs-fulfillment baseline.
4. Answers are freeform-tolerant (parsed into propositions) with low-friction defaults for
   operators who do not want a full interview.
5. FAIL-FAST VALIDATION: the session cannot start until required data exists (no-fallback
   contract) - missing origins/reasons/backstory block start with named diagnostics.
6. Output: a SESSION SEED (propositions + stances + reasons + backstory) consumed by W1/W8/W9/
   W10 at runtime.
7. Reuses: the interrogation-style Q&A surface (W7), the reason catalog (W9), compatibility
   (W10), and the actor model (B-174 outcomes). The genesis LLM call is the productized
   replacement for "pick a theme and go": BUILD THE WORLD, THEN RUN.

**Why this kills the clone loop.** Two sessions with the same scenario and profiles diverge
through genesis answers, seeded RNG, and runtime computation - the session seed is
individualized data, not an authored outcome template. Similar is fine; identical is
impossible without effort.

### F.12 Marital intimacy + scenario-relative mundane life (operator points, 2026-11-03)

> **ROUND-4 (2026-11-03):** amended by sections G.3 and G.6 - intimacy is a set of separate axes; mundane life is scenario-scoped storylets (the primer's fixed meals/chores/sleep routine is not carried over). **ROUND-4d:** the sexual self and the couple's sex life are designed in B-193 (section G.15).

**1. Characters as actual people with a sex life.** The couple has a computed MARITAL INTIMACY
state:

- Sex-life type: vanilla-and-plain / routine / dead-bedroom / active-and-regular - a state
  with its own drift, not a label.
- Per-partner satisfaction, INDEPENDENT: wife satisfied or not, husband satisfied or not
  (four combinations, each a different reason climate).
- Per-character sexual model: desires, fantasies, and LIMITS - disposition fields on every
  character (husband, wife, other men).
- Direct/indirect contribution to the cheating dynamics: dead bedroom -> neglect reason;
  unsatisfied wife -> needs gap; kink mismatch -> fantasy-seeking reason; routine-but-flat ->
  drifting/boredom. The intimacy state is an INPUT to the reason catalog (W9) and the
  needs-fulfillment computation (W3), and per-character fantasies/limits feed compatibility
  (W10 - her fantasies matching his), intensity ceilings (W2), and the willingness ceiling
  (W9).
- The current opening-guidance prose already says the marriage should show "a sex life that
  matches their stats" (`ScenarioGuidanceSlot` default opening text) - the new model makes
  that COMPUTED DATA instead of an instruction the LLM improvises.
- The session genesis pass (F.11/W11) establishes the intimacy baseline and asks about
  desires/fantasies/limits during setup.

**2. Regular married life is SCENARIO-DEPENDENT.** Mundane-life content must derive from the
scenario's timeframe + setting, never from a fixed daily-life template:

- A dinner party spanning one night has NO supper-time or bed-time routines; its ordinary
  life is the two married people interacting at the party (familiar habits, inside jokes,
  glances across the room, how they present as a couple to others).
- A weekend at home has chores, meals, sleep rhythms. A summer camp has its own calendar.
- W1's schedule system therefore generates SCENARIO-RELATIVE rhythms: the "world rhythm" and
  "temporal pressure" fields in `WorldStateSlot` become computed per scenario frame, and the
  genesis pass establishes the scenario's ordinary-life texture.
- This also bounds the timeline work (B-173): a one-night scenario has hour-granularity
  moments and no multi-day cadence - the clock design must serve that.

---

## G. Round-4 amendments (ACCEPTED 2026-11-03)

Source: `REVIEW-architecture-2026-11-03-r4.md` (findings C1..L3). Binding text: `ARCHITECTURE-V2.md`. This section
records how each earlier design section changes; where a section above conflicts with this section, this section wins.

### G.1 Agency and rendering (affects C.2, C.4, C.6, E3, E11)

- The engine decides load-bearing outcomes (crossing, disclosure, perception, commitment, presence) with seeded
  checks BEFORE generation (A-01). The prose model never decides them.
- Each position renders under a beat contract (must include, must not, stop condition, tempo, intensity ceiling,
  covert instructions). A verifier checks every step; a bounded repair loop fixes violations; anything left follows
  an explicit configured per-class policy (A-02).
- Render output is split into public, covert, and private channels. Each character prompt is built only from that
  character's view; the reader transcript stays omniscient and is never fed raw to characters; the narrative close is
  reader-only (A-03). This replaces the round-3 "common-knowledge-only close".
- The auto-steer merge decision (C.6) is amended: steer suggestions are the top eligible storylets (deterministic, no
  LLM call); free-text steer stays.

### G.2 Director (affects E2, E4, E8, F.2, F.5)

> **ROUND-4c (2026-11-03):** the progression and pressure bullets below are superseded by section G.14.

- Layer 2 is a deterministic storylet director: storylets (preconditions, roles, checks, effects, contract template,
  tags, cooldowns, progression hooks) chosen by seeded weighted selection (A-04). The event generator (old W4) is
  part of it.
- Themes become tendency bundles: weights over storylet tags plus pressure targets.
- Escalation curves (F.2) become progression definitions whose milestones advance only through storylet hooks on
  commit; progression instances exist per role binding, episodes can re-enter, milestone kinds are config, and one
  arbitration rule picks the primary beat per moment (A-08). Shapes derive from timeline span + tempo (A-26).
- Anti-thrash (E8): cooldowns, hysteresis, switch costs; no locks of any kind (A-24).
- Seduction tropes (F.5) = an agent prior + a tagged storylet set. The legacy primer mandate that the other man must
  seduce in every response is not carried over.
- The optional LLM outline (E2) only biases salience and is journaled.

### G.3 Social-state model (affects E9, F.3, F.4, F.7-F.10, F.12)

- One ontology: agents (needs, dispositions, affect, limits, control mode), dyads (vector, origin, intimacy), beliefs,
  reason tracks, derived intentions, progression instances. Every numeric dimension lives in a config registry (A-05).
- The 5 legacy stats are not used by the Drama Engine.
- Beliefs carry a believed value that may be false (lies, alibis, cover stories), confidence, level 0..2, pretence,
  and a source fact; discovery is belief revision (A-07). Level 3 is deferred.
- Stances (F.8, F.9) are derived intentions computed by CEL from needs, dispositions, dyads, and beliefs; intent and
  effect are separate facts. Influence (co-evolution) applies only through facts the target perceived.
- Compatibility (F.4) lives in dyad attraction/friction computed at genesis and drifting.
- Intimacy (F.12) is a set of separate axes: frequency, variety, initiative balance, per-partner satisfaction.
- Agents are role-agnostic; the scenario binds which transgression roles are in play (the wife is the default
  binding, not a hardcoded rule) (A-12).
- Extraction v2 (E9) uses a global fact-type catalog independent of themes; load-bearing extraction is synchronous
  inside the step (A-09).

### G.4 Deadlock and pressure (amends the F.3 deadlock decision, round-3 A2)

> **ROUND-4c (2026-11-03):** the budget and its step counter are superseded by section G.14 - pressure is character
> state and "resisted" is a refusal with consequences.

- Every scenario still ships at least one seeded reason.
- The pressure budget is bounded by configuration. When it is spent and the gate has not opened for a configured
  number of steps, "resisted" branch storylets become eligible: not crossing is a computed outcome, not only an
  authored one (A-11b).
- Crossing propensity is a session control in the UI.

### G.5 Steer (amends E11 authority and F.10 section 5)

- A steer becomes a contract clause for the target position (or a forced storylet when the operator picks a
  suggestion), is realized through extraction with `Steer` provenance, and fires the same hooks as engine facts,
  including post-crossing consequences (A-12b).
- When a steer bypasses a reason gate, the best-fitting reason receives a bounded write with `Rationalization`
  provenance, visible in the inspector.
- Hard content boundaries win over steer (A-11).

### G.6 Timelines and completion (amends B.1, B.4, F.12 item 2)

- `WorldStateSlot` is dormant today; world state is rendered by the Drama Engine views (A-27 projection keeps the
  legacy UI working).
- There is no session terminal state today. The Drama Engine adds `Completed`, a closing storylet, and an explicit
  extend action (A-17).
- Mundane life is scenario-scoped storylets, never a fixed daily routine.

### G.7 Intensity (corrects D.1, amends D.2)

> **ROUND-4c (2026-11-03):** the executor no longer reads progression state - see section G.14.

- Today intensity is phase-driven (baseline + phase step), not stat-driven.
- The Drama Engine has a new intensity executor: rung = f(storylet band, progression state, affect), clamped by
  operator floor, ceiling, max rung, and pin. Rung definitions carry the heat directives; per-character voice is stable.

### G.8 Interrogation (amends C.3, C.5, C.6)

- Retrieval is SQLite FTS5 over actor views + summaries first; embeddings only after a measured recall gap (A-19).
- Modes stay omniscient (reader transcript + facts), perception (actor view), facade (actor view + pretence).
- Inject-as-steer writes facts into the target character's beliefs only, unless the operator chooses broadcast.

### G.9 Budget, parity, determinism, acceptance (amends E6, E7, E13, E16, E17, E18)

- LLM calls are per interaction today; the Drama Engine declares calls per role (render per position, one close, one
  batched verifier, one batched load-bearing extraction, repairs).
- Prompt sections carry explicit budgets; overflow fails fast naming the section; no silent truncation (A-18).
- No shadow mode. CorpusRunner cannot run sessions; the W0 harness (B-177) measures distributions and gates on
  superiority (A-14).
- Replay = the deterministic layers re-run over the journaled LLM outputs with the session seed and pinned catalog
  versions; state hashes must match (A-10).
- Acceptance metrics run in the harness; pass/fail is the binary gate checks (O-3 decided in round 4b, A-34).
- The cheap-path track is superseded by the strangler module and the evidence-gated slices (A-13, A-15).

### G.10 Configuration (amends E5, E14)

- Every predicate and effect is written in one Condition/Effect Language (CEL); catalogs are validated at import and
  at session start (A-06).
- Guided editors for every catalog kind (ARCHITECTURE-V2 section 18.1; round 4b replaced the "one generic catalog
  editor") and markdown import.
- Global vs scenario configuration uses explicit inheritance shown in the UI and recorded in debug events (A-20).

### G.11 Genesis (amends F.11)

> **ROUND-4d (2026-11-03):** superseded by section G.15 - genesis is the mandatory session start from S2, not a late v1.

- Genesis v1 validates the scenario and cast against the Drama Engine requirements, lets an LLM propose missing values
  (origins, backstory propositions, seeded reasons, initial beliefs) with provenance, and persists only accepted
  values. An explicit auto-accept setting serves operators who want low friction (A-22).

### G.12 Content boundaries (new)

- Hard deal-breakers, scenario rules, character hard limits, and the existing global same-sex rule become boundary
  data applied at selection, steer intake, verification, and extraction. They are never weights (A-11).

### G.13 Content migration and first run (round 4b, 2026-11-03; amends E15, F.1, F.6, F.11)

- The operator's requirement: when the Drama Engine ships, a new session runs on first start, with all data and the UI
  to modify it included - no new data model with wireframe UI.
- Legacy formats and code retire (deprecated first, purged later); legacy CONTENT is migrated into the Drama catalogs
  by deterministic converters and LLM-assisted conversion with validation and provenance (A-31, D-22). The fate of
  every legacy content type is in `CONTENT-MIGRATION-PLAN.md` section 4.
- Content that has no legacy source (reasons, the dimension registry, knowledge fact types, mundane storylets,
  background cast, origins and backstory, progression definitions, the cast of "Forbidden Renovation", a husband
  agent for "The Party") is generated by the epic and validated - the operator is not asked to author it.
- Every catalog kind has a guided editor (ARCHITECTURE-V2 section 18.1); every seeded entry carries provenance and a
  plain-language description (I-16, I-17).
- ~~Genesis (F.11) stays an optional assistant for new scenarios; it is not needed to run the migrated ones.~~
  Withdrawn in round 4d (section G.15): genesis runs at every session start.

### G.14 No script (round 4c, 2026-11-03; amends F.2, F.3, G.2, G.4, G.7)

- The operator asked whether the new engine is the old one renamed, with phases called something else. The story
  layer had in fact re-created the phase script (finding X2): a stage cursor deciding content, one track chosen up
  front, time as the cause, and one destination.
- F.2's escalation curve is withdrawn. Its five rules were necessary but not sufficient: an authored milestone order is
  a per-theme phase list. Arcs are recognized from facts and never steer (A-38).
- Characters drive selection through intentions computed from their own state; every principal agent has agendas of
  its own; tendencies are capped biases the operator chooses (A-39).
- F.3 pressure is character state (unmet needs, attraction, and the opposing guilt, commitment, and fear of
  discovery), not a budget that grows per step; "resisted" is a refusal with lasting consequences (A-40).
- The gradual build the operator liked is kept by per-pair causal prerequisites, accumulating state, and the
  timeframe's intensity ceiling envelope, which permits and never commands (A-41).
- Every arc has several endings (A-42); contracts describe only the moment (A-43); a headless simulator proves on
  every build that stories diverge, that characters act without a theme, and that tendencies bias without scripting
  (A-44; `EXECUTION-PLAN.md` section 3.1).

### G.15 Characters, relationships, and session genesis restored (round 4d, 2026-11-03; amends G.3, G.11, G.13)

- The operator asked whether the original design had been dropped. Everything in F.4, F.5, and F.10-F.12 stands. What
  was lost was the dedicated design round F.11 called for, and genesis's role (finding X3).
- Session genesis is the mandatory session start again (A-45): it finds gaps, proposes or asks, and individualizes
  backstory, origins, sex life, desires, fantasies, limits, and click for every session (A-46). It is neither optional
  nor deferred to S7.
- The character, relationship, and sexual-self model gets its dedicated design round, B-193 (A-47): layered characters,
  presets instead of fused profiles, the other man's drive, strategy, origin types, click, and entanglement, the
  couple's sex life and satisfaction, per-role agendas, and the genesis flow. The analysis of all 46 profiles is in
  the B-193 brief.
- Ordinary married life stays scenario-relative (F.12 part 2): at a one-night dinner party it is two married people
  interacting at the party.

