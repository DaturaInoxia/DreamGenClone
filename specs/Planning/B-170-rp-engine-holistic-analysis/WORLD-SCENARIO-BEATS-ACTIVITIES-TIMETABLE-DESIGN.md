# World, Scenario Beats, Activities and Timetable — holistic design discussion

**Status: DISCUSSION DRAFT — D13's distributed background-population concept (D-627a, corrected D-627e), D14's
corrected overnight direction (no special couple flow; leave/bed/out; cut D18; D-627f), D15's prose-affordance
direction (pool/darts/bar are venue/prose, not activities; D-627c), D16's generic scenario-configuration/time-scale
requirement (D-627d) and D17/D18 (venue attraction/distributed crowd; cut/rest states) are recorded; the prior-art
comparison is the desired direction (D-627h), now carried into `TIME-DESIGN-FORWARD-DISCUSSION.md` (D-627i), with the
current TIME-SYSTEM as-is and not the target. D19 records the optional generic weather/environment component
(B-062 legacy reference only; REQ-N10 latest requirement). §1.3 (D-627k) defines the scope and interfaces to the other
roadmap requirements. Their mechanics and every other decision remain open. The earlier D-626 “baseline” was based on question-widget responses the operator did
not give; it is withdrawn. The analysis and recommendations are proposals for discussion.**

Companion documents:

- [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md) — the actor-location, autonomy and movement
  model.
- [WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md) — the staged
  implementation plan and verification map.
- [WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md) — the detailed options,
  pros/cons, recommendations and impacts for every decision.
- [PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md) — the operator's Party expectations
  and the venue/population/timetable proposal.
- [B-173 continuous-world-clock research brief](../B-173-continuous-world-clock-research/README.md) and
  [design spec](../B-173-continuous-world-clock-research/DESIGN-SPEC.md) — the foundational time-model research
  (continuous clock, duration step, schedules, timeline end/extend).
- [TIME-TEMPO-GRANULARITY.md](TIME-TEMPO-GRANULARITY.md) — the approved (not yet implemented) three-dial time design
  (tempo, story time, granularity); the current design of record for tempo/duration/gap behaviour where it supersedes
  B-173.
- [TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md) — the **going-forward time design discussion**
  built from the prior-art comparison (other role-play systems; desired direction).
- [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md) — the **current/as-is** time system design (not the D-627 forward
  target); the prior-art comparison it contained is carried forward in the forward discussion.
- [TIME-AND-OCCASIONS-DESIGN.md](TIME-AND-OCCASIONS-DESIGN.md) — occasions/schedules and the day/timetable design.
- [B-062 weather & environmental system](../B-062-weather-environmental-system.md) — **legacy RP design reference only**
  for the weather component (not the D-627 target).
- [ROADMAP/01-NARRATIVE/REQUIREMENTS — REQ-N10](../ROADMAP/01-NARRATIVE/REQUIREMENTS.md) — the latest weather requirement
  notes (time-of-year awareness, weather→choice coupling, clock dependency).

The entry rules still apply: the page is the reader's authority for what was seen; the engine is the authority for
what is true off-page; the encounter is still the goal; a missing gate/state input fails loudly rather than falling
back. This design adds world state and scheduling. It does not create a second story director.

---

## 1. What this discussion is for

The operator asked for a holistic design around five related ideas:

1. **World Beats** — the generic, background/ambient beats the engine already has.
2. **Scenario Beats** — beats that belong to one scenario and do not belong to another. For example, a scenario might
   have `guests.arrive`, `guests.leave`, “dinner time” or “game room time”.
3. **Activities** — what is available to do: drinks, cards, dinner, the hot tub.
4. **Timetable** — the schedule that says when an activity is available and when a scenario thing happens.
5. **Actor location movement** — where an actor actually is, how they got there, and who chose it.

No definition, force model or authority boundary has been ruled yet. The request asks for a holistic design of these
concepts; the working interpretations below are **proposals**, not settled inputs:

- A **scenario beat** is proposed to be scenario-specific content that uses the scenario's own places and events,
  distinct from the generic world-beat lane.
- Movement is proposed to come from both the timetable (opportunities, scenario events, deadlines) and the actors'
  own state-driven decisions. The exact balance, the page/world boundary and the authority classes are exactly what
  this document opens for analysis.

The decisions are: what the authority boundary is, what is a page versus a hidden world change, how the timetable and
actor decisions interact, what the timetable may move, and how the choice is journaled and replayed. The detailed
options, consequences and impact analysis are in
[WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md).

### 1.1 Prior-art time research: the desired direction

The time-design research the operator wants included is the **prior-art comparison** comparing other role-play and
narrative systems. It is now carried forward in the new
[TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md), a going-forward design discussion moved out of
what was the prior-art comparison in the current [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md) (the comparison was
researched 2026-12-21). **The current TIME-SYSTEM design is as-is and is not the target to keep as the D-627 time
design.** The
forward discussion is the desired direction; the table below is its summary. `[operator; spec]`

| system / family | time unit | who decides duration | pattern |
|---|---|---|---|
| SillyTavern / Marinara | message | nobody — the prose | no story clock; paces content, not time |
| ST RPG extension | action | fixed minutes per action | a visible clock, cheaply |
| Generative Agents | simulated minute | a generated plan, split into hour chunks then minute chunks | the clock is the substrate |
| Versu | simulation tick | the practice being played carries the duration | a “beat” is a practice, not a card |
| Crusader Kings II | game day | mean-time-to-happen (a distribution) | duration as an event rate, never a scene's length |
| Inform 7 | turn | one minute per turn; work durations configurable | the simplest consistent clock |
| StoryNexus / Fallen London | real hours | timers | content delivery separated from fiction time |
| narratology (Genette) | a relation, not a number | the discourse's speed vs story time | the principled “how long did that take” |

**Desired direction adopted from that research:**

1. **Story time is a first-class continuous clock.** A message count, a fixed minute-per-action, or a one-minute turn is
   not the D-627 model. The engine claims minutes — facts are clock-stamped, drift is per elapsed hour and completion
   reads the clock — so the claim has to be true rather than decorative. `[spec; code]`
2. **Where a clock exists, it is the substrate or an event rate.** Schedules and scenario events run against the clock;
   CK2-style MTTH distributions govern *when an event fires*, never how long a scene took. Event-rate distributions
   belong to event scheduling, not beat elapsed.
3. **The four-speed law is narrative duration.** Scene (story time ≈ discourse time), Summary (compressed), Ellipsis
   (story passes, discourse skips) and Pause (discourse continues, story stops) are Genette's categories and map
   directly to TIME-TEMPO's mode values. D16's long spans and D18's cut are Summary/Ellipsis use, not bugs or arbitrary
   skips.
4. **Two clocks are normal, but they are separate.** StoryNexus/Fallen London separates a real-time content-delivery
   timer from fictional time. D-627 owns the fiction-time ledger; any real-time content timers are a separate delivery
   concern and must not be conflated with the story clock.
5. **The comparison is the reason the engine cannot regress to “no clock”.** SillyTavern has no time bugs because it
   has no story time; D-627's drift, night shape, schedule and cut requirements depend on the clock being real.

**Fit with D-627 — and where it stops:**

- **D16 (multi-scale timelines):** the prior art supports a real story clock with scene/summary/ellipsis and event
  timing; it does not define week/month/year calendar period units, recurrence or chapter compression. Those remain D16
  extensions.
- **D17 (venue schedule and choices):** scheduled events use clock anchors and event rates; the prior art does not
  model actor/named-background/crowd free choice, clumping, expected-role non-exclusion or session variation. Those
  remain D17 additions.
- **D18 (cut/rest):** the cut is the Ellipsis pattern with explicit roster/rest-state changes; the prior art supports
  the time model but does not define leave/bed/sleep/pretend states, stayers at breakfast or the cut-page choice.
- **D14 correction:** the quiet-house/cut direction fits the story-clock model; the prior art supports no special couple
  flow and no message-derived overnight.
- **Implementation research:** B-173 and TIME-TEMPO remain the implementation-level foundations (see §1.2); the prior-art
  comparison is the **desired-direction evidence**, not a second implementation spec.

**Caveats.** The external comparisons are research evidence from the cited sources, not current engine truth. The Versu
row rests on secondary descriptions; SillyTavern/Marinara claims are from their own documentation. `[spec]`

**Forward design discussion.** The full comparison, desired direction, D-627 implications, current-vs-forward boundary
and open questions are in [TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md). The current
`TIME-SYSTEM-DESIGN`/`TIME-AND-OCCASIONS-DESIGN` describe what exists; they are not the D-627 target.

### 1.2 Implementation time foundations: B-173 and TIME-TEMPO — fit review

The implementation-level time research is **B-173** (`README.md` research brief + `DESIGN-SPEC.md`) and the later
approved **TIME-TEMPO-GRANULARITY**. They are a good fit for D-627 as the **implementation foundation**, but they are not
identical authorities and must be included with reconciliation rather than copied wholesale. B-173 is not the
prior-art desired-direction document in §1.1; it is the continuous-clock/duration-step architecture research.

**What they supply that D-627 needs:**

- **B-173** gives the continuous world clock: an absolute simulated instant, a **duration step** that advances the clock
  once per step, 0..N narrated moments inside a step (a 0-moment step is a pure time skip with a clock marker), a
  clock-native timeline end and explicit extend, clock-anchored schedules/events, seeded/replayable simulation and a
  dual history window. Its framework fits D16's multi-scale requirement and D18's cut/time-shift requirement.
- **TIME-TEMPO-GRANULARITY** gives the current three-dial separation: **tempo** (how the prose is written), **story time**
  (scene duration + declared gap), and **granularity** (how finely a scene is cut, without changing elapsed time).
  Its tempo modes (scene/summary/ellipsis/pause), scene `Duration`, explicit `Gap` (overnight/few days/weeks), fractional
  intensity envelope and long-span examples are the better fit for D16's week/month/year timelines and D18's cut.
  `[spec]`
- **What D-627 adds on top:** D16's scenario-configurable period/chapter units and recurrence across week/month/year;
  D17's actor/named-background/crowd venue choice and session variation; D18's explicit rest/leave states and richer
  roster cut. These are D-627 deltas, not contradictions of the clock foundation.

**Where B-173 must be reconciled or amended:**

| B-173 / TIME-TEMPO statement | D-627 position |
|---|---|
| B-173: the director chooses the step duration within tempo/span bounds. | **Use TIME-TEMPO as the later design of record** for tempo/duration: tempo has no minutes; the storylet's scene `Duration` plus its declared `Gap` advances the clock; granularity changes beats, not elapsed time. Do not restore per-turn tempo-dwell (`TIME-TEMPO-GRANULARITY` §1–§4). |
| B-173: every character has a schedule template (clock instant → location/activity/presence), and off-screen simulation advances every character over the step before generation. | **Not a command model.** D17's operator correction requires principals, named background actors and distributed crowd counts to choose venues with per-session variation; expected roles are not gates. Schedules/templates may supply availability, defaults and event times, but **principals remain page-first/no silent teleport (D7)**, and crowd counts are distributed (D13/D17). Off-screen advance cannot silently relocate a principal. |
| B-173: a 0-moment step is a pure time skip with a clock marker. | **The base, not the whole cut.** D14/D18 require a richer generic cut: people leave/bed and are out, stayers at breakfast, sleepers wake, the husband may pretend sleep, optional cut-scene page, and protection of active/watch/required content. A pure time skip alone does not transform the roster or rest states. |
| B-173's Leap duration (up to 7 days) and day/week grid; TIME-TEMPO's `Gap` (overnight/few days/weeks). | Good mechanisms, but D16 must define the **period/chapter and recurrence unit** for week/month/year scenarios. B-173's 7-day maximum does not by itself implement a year timeline; D16's period/occurrence/compression model is the extension. Month/year calendar/timezone/DST semantics remain open (D16). |
| B-173's schedules/events: an event inside the duration fires and is offered as a candidate moment. | D-627's D1/D2/D9 force model adds **silent/candidate/required** forms and boundary/blocking semantics. The event clock anchor is adopted; the force taxonomy is D-627's. |
| B-173's SimClock uses an absolute story instant + scenario start/time zone; current Drama code uses `TimeframeProfile` start/span/chapter units. | B-173 is **research/design**, not current implementation truth. D16/D18 should design the absolute-clock/period model; they must not claim the current Drama code already implements it. A story calendar (or explicit timezone policy) is required for month/year and DST safety. |
| B-173 uses step/moment/beat vocabulary from the pre-Drama research; D-627 uses step/page/beat and the Drama selector/encounter vocabulary. | Include a vocabulary crosswalk in implementation planning; do not import B-173's terms blindly. B-173's step/moment/beat concepts map to the duration-step/narrated-moment/storylet-instance layer, but D-627's page/beat/encounter language remains the Drama authority. |

**Recommendation.** Include B-173 as the **foundational time-model research reference** in D-627, alongside the current
design-of-record `TIME-TEMPO-GRANULARITY` and the clock/occasion docs. Do not make B-173 a second story/timetable
authority. D16 records the multi-scale extension; D17 overrides B-173's deterministic character-schedule reading; D18
extends the pure time skip into a cut/rest-state transition. The detailed fit and decision impact are recorded in
D16–D18 in the decision analysis. `[spec]`

### 1.3 Scope and interfaces

D-627 is the **world/scenario/timetable/movement** design. It owns the world-facing contract and the interfaces to the
other roadmap legs; it is not the actor model, arc model, encounter engine, memory system, operator UX, production
pipeline or legacy-parity program. This section is the scope boundary. The roadmap requirements are operator goals
([narrative requirements](../ROADMAP/01-NARRATIVE/REQUIREMENTS.md), [platform requirement](../ROADMAP/REQUIREMENTS-PLATFORM.md));
they are the source for this boundary, not evidence of implementation. `[spec]`

#### D-627 owns

- **Scenario/world design (N8):** venues, activities, scenario events, timelines, weather and actor/venue options are
  scenario data; no Party room/activity/season names and no code-only defaults.
- **World/scenario beats, activities, timetable and venue availability/appeal:** D1–D15, including world beats,
  scenario beats/events, activity occurrences, venue affordance data and the one-selector decision order (D3).
- **Actor location/movement at the world boundary (D6–D10 and D17):** page-first principals, background/named-background
  venue choice, distributed background counts, attendance and the movement-record boundary. The actor model owns why an
  actor wants something; D-627 owns the world opportunity and the movement contract.
- **Time-system requirements (N9):** story clock/calendar, urgency, appointments, time skipping, **time summaries** and
  time-of-day world adjustments. D-627 D16/D18 cover the clock/timeline/cut side; time summaries remain an explicitly
  open design requirement, not a solved feature. The forward time discussion is the desired direction, and the current
  TIME-SYSTEM is as-is, not the target.
- **Weather/environment (N10):** D19's optional generic component (B-062 is legacy reference only).
- **Unattended operation (N5):** acceptance that a full scenario can run from beginning to end without an operator,
  including a week/month/year span, cuts/skips, horizon and auto-play. This is a D-627-level acceptance property, not a
  separate engine.
- **Variation (N1) contribution:** seeded schedule/weather/venue/crowd variation and emergent clumps. The overall “no two
  sessions alike” goal is owned by the actor/director model; D-627 supplies one variation surface and must not force
  sameness.
- **Production-feed interface (N15):** any new world/scenario/cut beat kind exposes the metadata/data needed by the
  production feed. The production pipeline (B-100/B-111 and the AVN legs) remains its owner; D-627 does not implement
  image/audio/video generation.
- **Pluggability (X1):** no hard-wired weather provider, calendar, LLM detector, scheduler or production tool. Use the
  repository's established client/resolver/compiler seams; swapping a tool must not require surgery in D-627.

#### Interfaces — not owned by D-627

| Area | Owner / authority | D-627's interface |
|---|---|---|
| **Arcs (N3)** | `Director/ArcRecognizer.cs`; B-175; no-script invariant | D-627 emits facts/events/scene context. Arcs are recognized from what happened, never scripted or selected by the timetable. D-627 must not add an arc script or a second story director. |
| **Encounters (N3)** | [ENCOUNTER-ENGINE-REFERENCE](ENCOUNTER-ENGINE-REFERENCE.md); `EncounterPhase`; the encounter is the goal | World/activity/scenario beats yield to an open encounter; no preemption; required event waits/blocks. The encounter's sequence/act budget/finish/return is not D-627. The post-encounter world window may use D-627's generic world/ambient beats but does not change encounter ownership. |
| **Actor model/autonomy (N2)** | [B-174 actor model](../B-174-character-actor-model-research/DESIGN-SPEC.md); B-174 research; the DRAMA-ENGINE-INTENT north star | D-627 supplies the world-facing venue/activity options, attendance (D17) and movement rails (D6–D10). Personality, motivation, actor policy, character state and relationship dynamics belong to the actor model; D-627 must not redefine them. |
| **History (N3)** | Journal/`StateCommitter`/`DayCycle`/world history; the journal is the state authority | Every D-627 world change, time skip, cut, occurrence and movement goes through the journal and is replayable. Do not create a parallel history table, direct DB state or unjournaled clock. |
| **Memory/recall (N4)** | `ActorMemory`/`ActorMemoryBuilder`; context/memory design | D-627 records time summaries, cut/off-page intervals, presence and facts that memory can consume. Full recall, indefinite-session scaling and belief-evidence are separate; D-627 must not claim they are solved by cuts. |
| **Operator controls (N6, N7, N11, N12, N13)** | Separate operator/selection/replay/rewrite designs | Leave hooks: the one-selector decision order (D3), force/blocking semantics (D2/D9), journal replay/state alignment and the separation of world state from page text. D-627 does not design steering UX, operator actor choices, a storylet picker, replay directives or beat rewrite. |
| **Production pipeline (N15)** | B-100/B-111, image/audio/video/AVN legs | Emit the beat/world data those legs require; do not build their pipeline. Fully automatic per-beat images are a cross-leg design. |
| **Legacy parity (N14)** | Parity checklist through `ARCHITECTURE-V2`/roadmap | D-627 features must be visible to the parity checklist; D-627 is not the parity program. |
| **Reason for cheating (N16)** | Character/genesis/reason design; `RESEARCH/cheating-reasons.md` | D-627 may read existing actor state in D17; it does not author the reason model or depend on a future reason model to function. |
| **Combined storylets / encounter planning (N17, N18)** | Encounter/content designs | D-627 must not assume a fixed ladder, one act per beat or a specific combined-render capability. Encounter ownership stays with the encounter system. |

#### Boundary rules

1. **One selector, one story director.** D-627 adds no second scheduler; scenario events and activities are passes/
   opportunities inside the selector (D3). Operator storylet choice (N11) must attach to that selector, not bypass it.
2. **Page-first principals.** D-627 does not silently move a principal (D7); world events, schedules, weather and cuts
   follow the page/skip/cut rules and the movement-record authority.
3. **Journal is the state authority.** No duplicate state or side channel; every cut, skip, occurrence and weather/climate
   transition is replayable from committed records.
4. **Scenario data, not code.** Every scenario's venues/activities/timeline/weather/actor options are declarations; no
   Party-specific or tool-specific branches.
5. **No fallbacks for gate/state inputs.** Missing required data fails loudly; D-627 must not silently invent an actor,
   venue, season, clock or weather state.
6. **The encoder of time is not the actor model.** D-627 decides *when* an opportunity exists and *what the world is*;
   the actor/director decides what the character wants and does; the selector decides the page.
7. **No silent assumption of unimplemented features.** The design may reference N1–N18 as requirements/interfaces, but
   must not assume operator steering/replay/rewrite, reason/cheating, combined storylets, encounter planning or
   production emission are already built.

#### Roadmap coverage at this boundary

| Roadmap | In D-627? | Handling |
|---|---|---|
| N1 variation | contributing | Schedule/weather/venue/crowd variation; overall owned by actor/director. |
| N2 autonomous actors | interface | D17 venue/attendance slice; actor model owns the rest. |
| N3 world systems | own time/weather/scenario; interface arcs/encounters/history | Explicit boundary table above. |
| N4 memory | interface | Time summaries/cut/history facts; memory design separate. |
| N5 unattended | acceptance | Long-span/cut/auto-play acceptance; no separate engine. |
| N6/N7 operator controls | hook | Leave selector/journal/state hooks; separate UX/design. |
| N8 data-driven scenarios | own | Scenario data contract; no engine hardcode. |
| N9 time system | own | Clock/calendar/urgency/appointments/skips/time summaries/time-of-day adjustments; time summaries open. |
| N10 weather | own | D19 optional generic component; B-062 reference only. |
| N11–N13 operator selection/replay/rewrite | hook | One selector; journal replay/state alignment; separate designs. |
| N14 parity | checklist | D-627 features in parity scope; not the program. |
| N15 production feed | interface | New beat kinds expose production metadata; pipeline separate. |
| N16 reason for cheating | separate | May read actor state; does not own reasons. |
| N17/N18 encounter content/planning | separate | Do not assume/constrain encounter design. |
| X1 pluggability | constraint | Use seams; no hard-wired provider/tool. |

The detailed decisions for the owned items stay in this document and the
[decision analysis](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md); the interface owners listed above remain the authority for
their areas. `[spec]`

---

## 2. What exists today

All claims in this section are `[code]` except where marked `[spec]`.

### 2.1 World Beats

- A **world beat** is a Storylet whose initiator is `world`, or which carries `content:world`, `content:ambient`,
  `content:closing` or `content:theme`. The one predicate is
  [`SceneThread.IsWorldBeat`](../../../DreamGenClone.Domain/RolePlay/Drama/Director/SceneThread.cs#L462).
- World beats are ordinary Storylets. They go through the same selector, with world-beat weighting and thread rules
  (capped while a scene thread is live; lifted in the post-encounter window). They are not a separate scheduler.
- The character manager only forms proposals for Storylets with an initiator role
  ([`AgentDirector.Decide`](../../../DreamGenClone.Domain/RolePlay/Drama/Director/AgentDirector.cs#L181-L185)), so a
  `world`-initiated beat is not an actor's proposal. It is selected from the world lane.
- A world beat renders a page and writes its effects/facts. There is no “silent world beat” concept today.
- The existing `world.movement.*` family is the movement lane. Its entries are world-initiated and name concrete
  Party activities/places in their preconditions and contracts — for example
  [`world.movement.husband-cards`](../../../content/drama/Storylet/world.movement.husband-cards.md) and
  [`world.movement.wife-garden`](../../../content/drama/Storylet/world.movement.wife-garden.md). The movement itself
  is staged by the `arena` field or a `move_to` effect. `[code/content]`
- The family is `content:world` and is used by the post-encounter regular-life window. It is not driven by the
  actors' own initiative: the character manager does not propose it. `[code]`
- Scenario-scoped Storylets already exist: the Campground has twelve `campground.ambient.*` /
  `campground.world.*` entries, scoped to the Campground. They are gated by clock preconditions, not scheduled by a
  timetable. `[code/content]`

**What is missing.** There is no scenario-event record, no schedule for those events, no required/optional state, no
expiry, and no scenario-beat concept separate from a global world beat. The generic world-movement family has
scenario-specific content in it, and it describes actor decisions without giving the actors that decision.

### 2.2 Activities

- An **activity** is an `ActivityArena` in `ScenarioSetup`:
  `Id`, `Label`, `LocationId`, `OpenMinute`, `CloseMinute`, expected roles, tags, `Draw`, and a required `PassProse`
  ([`ScenarioSetup.cs`](../../../DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs#L314)).
- Activities are concurrent opportunities, not an ordered programme. [`ArenaSchedule`](../../../DreamGenClone.Domain/RolePlay/Drama/World/ArenaSchedule.cs#L54)
  resolves which windows are live at a minute of the day. Nothing orders them.
- The activity chooser scores one *due* activity per beat (the live activity closing soonest, excluding already
  skipped ones) into play / pass / skip / deviate with four terms and thresholds
  ([`ArenaChooser`](../../../DreamGenClone.Domain/RolePlay/Drama/World/ArenaChooser.cs#L191)). It is wired into the
  orchestrator as a pre-selection stage ([`DramaStepOrchestrator`](../../../DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs#L619-L706)).
- A **play** verdict leaves the activity available to the beat selector. A **pass** writes a montage and jumps the
  clock to the activity's close. A **skip** records that the activity did not happen. A **deviate** plays the activity
  where its people actually are. `[code]`
- A Storylet may carry `arena: <activity-id>`. That resolves its scene to the activity's place and makes its bound
  roles arrive there. In this one sense the timetable can cause a movement today — but only when a selected beat
  carries the arena field. `[code]`
- The activity facts `joined-activity` / `left-activity` store the activity's **name in words**, not its id, and are
  written by content beats. They are not a participant model. `[code/content]`
- `joined-activity` and `left-activity` are Texture/Presence facts written by the engine's world-movement beats, not
  extracted. `[code/content]`

### 2.3 Timetable

- The shipped “timetable” is the pair `ScenarioSetup.activities` + `ArenaSchedule` + `ArenaChooser`. There is no
  separate Programme/Timetable content kind; the old Programme proposal was superseded by the scenario setup's
  activities field. `[spec]` [TIME-AND-OCCASIONS-DESIGN.md](TIME-AND-OCCASIONS-DESIGN.md)
- The shipped `ActivityArena` has no per-slot duration band, no authored spine, no authored weight, and no recurring
  weekly schedule. “First” and “last” are derived from the programme relative to its start. `[spec/code]`
- Windows are wall-clock minute-of-day and wrap midnight. They are read against the session clock. `[code]`
- A passed activity jumps the clock, and drift is applied over the jump. The chooser is the current mechanism that
  lets one beat represent an occasion that was not played. `[code]`
- There is no occurrence record, no day-template/override, no due queue and no scenario-event schedule. The Campground
  has no activity timetable at all in the shipped setup. `[code]`

### 2.4 Actor location and movement

Summary; the full current-state map is in [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md).

- Location is a field on runtime state (`AgentRuntime.LocationId`). A move is applied by the committer, a relocation
  or arena arrival, or an extracted `moved` fact. `[code]`
- `move`, `move_to` and `withdraw` are storylet effects. Scene placement resolves the beat's place once; selection
  checks declared movements; the committer applies them. The plan records the beat's place and the arriving agents.
  `[code]`
- Prose movement is guarded so it cannot walk a principal out of the staged place, or back into a place an authored
  move took them out of. The guards are
  [`PairPlacementIntegrity`](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/PairPlacementIntegrity.cs#L120) and
  [`MovementIntegrity`](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/MovementIntegrity.cs). `[code]`
- There is no first-class movement record carrying `who / from / to / cause / authority / visibility`. Engine moves
  are reconstructed from the storylet effects, the plan's arrival list, or an extracted fact. Silent off-page
  movement is not modelled. `[code]`

### 2.5 The existing decision order (why a new scheduler is dangerous)

The current step is a long sequence. The parts that matter here are:

1. The clock advances (a draw inside the previous storylet's band, or a montage/skip).
2. The live activity set is read at the new clock; the chooser can pass/skip an activity and jump the clock.
3. Intention and selection run; the selector's exclusions and reservations decide the beat.
4. A beat with an initiator role goes to `AgentDirector` as an agent proposal; a reserved beat or a world beat can
   bypass that proposal.
5. The beat renders, verifies and commits.

The open question is not “add a timetable”; it is “where these new decisions sit in that order so they do not become
a second story mind or steal an open encounter's beat”.

---

## 3. The concepts, separated

The five words currently overlap. This is the proposed separation.

| Concept | It is | It is not | Who decides it |
|---|---|---|---|
| **World state** | Clock, locations, who is where, scenario event state, activity windows/attendance, facts, needs, relationships | A page, a storylet, a scene | The engine at the beat boundary |
| **Timetable** | The scenario's declaration of activity windows and scenario events, and when they are due | A story script, a beat picker | The scenario author |
| **Activity** | An opportunity: a time window, place, expected roles, appeal, pass sentence | A guarantee that people attend, or that the activity gets a page | Actor policy for attendance; the activity chooser for whether it gets a scene or passes |
| **Scenario event** | A scenario-owned thing that happens in the world: guests arrive/leave, dinner opens, the game room opens | A generic world beat; a sex act; a character's choice | The scenario author's schedule, subject to the encounter and page rules |
| **Scenario beat** | The page-bound form of a scenario event — a scenario Storylet that renders the moment | The only form a scenario event can take | The storylet selector, with a due reservation when required |
| **World beat** | A generic, scenario-independent page: ambient light, weather, a message, an interruption, background life | A scenario-specific event | The storylet selector, as an ordinary candidate (or a phase reservation) |
| **Actor movement** | A journaled state transition from one place to another (or off-stage) with a cause | A beat by itself, or a schedule assignment | An actor's decision, a scenario world event (background), a storylet effect, or an explicit skip |

### 3.1 The one sentence version

**The timetable says what is available or due; the actors choose what they do; the engine records where everyone is;
the selector chooses which moments get a page; the encounter rules keep an open scene from being stolen.**

### 3.2 The two distinctions that matter most

1. **An activity is an opportunity; it is not attendance.** “Cards opens at 21:30” does not put the husband at the
   card table. He chooses to go because of his state and the draw of the activity. The timetable can make the choice
   attractive, and a scenario event can make it socially expected; it does not silently assign a principal.
2. **A scenario event is not automatically a page.** “The guests leave” is a world change. Whether that change gets
   a dedicated page is a separate authored decision. A page is a beat; the world change is state. Keeping those
   separate is what lets the world continue without spending a page on every background movement — while still
   requiring the page when the scenario says the moment must be seen.

---

## 4. Requirements and expectations

These are the requirements gathered from the current design and the supported scenarios. They are the test of any
proposed design; no expectation has been accepted by the operator yet.

### 4.1 Hard requirements

- **R-1 — Scenario identity.** Scenario-specific beats must be able to use the scenario's own places and activities
  without becoming wrong in another scenario. A Party beat must not run at the Campground because a generic
  precondition happened to match. `[code/spec]`
- **R-2 — Timetable is declared, not scripted.** The timetable gives the clock and the place, and says what is
  available or due. The chooser and selector decide what gets a page. `[spec]` (the existing time-and-occasions
  principle).
- **R-3 — Actor autonomy.** Each principal actor must have a real choice of action from their own state, needs,
  relationships and the available opportunities. The timetable and scenario events create opportunities, pressures
  and deadlines; they do not silently choose for the character. An authored scenario beat may move a principal as
  part of its page (a social fact), but the principal's consent/interiority remains character-owned; no hidden move
  and no teleport. Background cast may be simpler than principals.
- **R-4 — One location truth.** An actor has one current location. Every change has a cause; every change is
  journaled and replayable. No prose line may silently override an authored move. No activity, scenario event or
  gossip fact may create a second location truth.
- **R-5 — Page visibility.** A principal moving in ordinary play must be shown in a rendered beat, or be part of an
  explicit time skip/montage. Background cast may move silently; a principal may not. This is the proposed direction;
  it is detailed in the movement document.
- **R-6 — Encounter protection.** The encounter is the goal. World beats, scenario events, activities and actor
  movement must not spend an open encounter's act budget, replace an eligible act, or finish the encounter. Only an
  authored interruption beat can cut in, and it must pass the existing interruption rules.
- **R-7 — Due beats are not silently lost.** A required scenario beat must either play or be recorded as blocked with
  a named reason. A candidate beat that expires is recorded as expired. A silent world event must be recorded when it
  fires. There is no third state.
- **R-8 — No clock jump over a required beat.** A montage, pass, deferred skip or time skip may not jump over a
  required scenario beat without applying the required selection rules. Silent world events in the interval are
  applied in due order.
- **R-9 — No hidden plot changes.** A page-bound scenario beat's world effects commit with its page. A silent world
  event's effects commit without a page and are visible to the next beat's world context and the inspector. The
  engine may not silently convert a page-bound beat into a world event.
- **R-10 — Generic across scenarios and time scales.** Every scenario configures its own **venues, activities and
  timeline**; the model and engine rules are shared. The Party is the implementation prototype and happens to be a
  one-day timeline; other scenarios may span several days, a week, a month or a year. The engine must not hard-code the
  Party's rooms, activities, one-night phases or 19:00–11:00 span. Differences are declarations, not engine branches.
  `[spec]`
- **R-11 — Deterministic and replayable.** Schedule resolution, actor decisions, movement, activity attendance and
  event firing must be deterministic for a seed and derived from the journal. An old session must replay its old
  data; new fields are additive and validated.
- **R-12 — No fallbacks.** An unknown activity, place, storylet, role or event is a named configuration failure.
  Missing required schedule data is not “no schedule”; it fails at load. `[code/spec]`
- **R-13 — Authorable.** Scenario authors can declare activities, event times/windows and scenario beats in the
  scenario editor, see them validated, and inspect the resulting occurrences and decisions in the session.
- **R-14 — The world serves the story.** Scenario beats must be selective. Scheduling every ambient possibility as a
  "beat" recreates filler pages. A scenario beat is for a scenario moment, not a replacement for the generic world
  lane.
- **R-15 — A populated party, distributed across venues.** The Party may have more people than the named cast; existing
  background actors may stay. The operator's direction (D13): **background group actors** represent random people and
  their counts, reusable in other scenarios, not story-important and different from named background actors. The
  population is **distributed across venues at once** — people may be at all venues early; it is not a single group
  that moves venue to venue. Counts can arrive, split, grow/shrink, clump and leave; they must count for
  privacy/occupancy without becoming named characters. Venue choice and per-session variation are R-21/D17. The exact
  mechanics are still open. See [PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md), D13 and
  D17.
- **R-16 — Venues and affordances.** A venue can host social activities and fine props. The operator's D15 direction:
  pool table, dartboard and bar (and similar fine props) are **prose/venue affordances**, not activities; they give the
  writer things for actors to be doing while in that location. Social modes that need a beat/choice/availability can be
  activities; stateful room-graph cover/vantage objects remain venue data. Activity granularity is decided per meaning,
  not per prop.
- **R-17 — The night has a shape.** The Party must be able to express arrival/gather, the buffet at a time, the spread
  across venues, wind-down and guest departure, people going to bed/leaving and being out of the active session, and
  morning breakfast/getting ready to leave as data (activities/events), not a hard-coded engine phase.
- **R-18 — The morning is played after a cut.** Breakfast is the next-day “what happened” and must be playable; the
  scenario's horizon must not cut the night off at breakfast's opening. A **cut scene/time shift** (D18) from the end of
  the night to the next morning places the actors who stayed at breakfast; leavers are out. Any wife+other encounter
  before leaving is an ordinary actor choice, not a scheduled couple activity and not a fixed type branch. A later
  closing occasion is required after breakfast/get-ready/departure. See D14/D18.
- **R-19 — The overnight is ordinary quiet, with no special couple rule.** There is no special flow or scheduled
  private lane that gives the wife and other man extended time alone. Other people leave or go to bed and are sleeping
  or pretending to sleep; that absence provides ordinary privacy, and the actors' ordinary state/choice decides whether
  anything happens. The scenario must make people leave and put people to bed; they are out of the active session.
  The exception is the husband: he may go to bed but pretend sleep because he suspects/knows and wants to watch or catch
  them. See D14/D18. This is the **Party's configuration** of generic rest/leave and cut mechanics, not an engine-wide
  assumption.
- **R-20 — Configurable timelines and time scales.** The timeline is scenario data: start/end, time unit/period
  (hours, days, weeks, months, years), chapters/period boundaries, recurrence, quiet windows and horizon. The Party's
  one-day 19:00–11:00 timeline is the prototype; other scenarios can be several days, a week, a month or a year. Long
  spans must resolve occurrences and use period/chapter summaries or skips rather than simulating every minute of a
  year; the engine must not assume a one-night world or hard-code Party phases. See D16 and D-627d; the time-model
  foundation, prior-art direction and reconciliation with B-173/TIME-TEMPO are in §1.1–1.2.
- **R-21 — Venue attraction, actor agency and session variation.** The venue schedule opens/closes the opportunities
  for pre-encounter/encounter prospects and social life, and provides appeal/social cues; it does not assign people. Principals, named background actors and distributed background
  counts choose venues on their own and must not make the same choices every session. The schedule can create a clump
  (a buffet/hot-tub/game-room gathering) that leaves other locations freer for a time; that clump is emergent. The wife/
  husband/other may be at the hot tub together in some sessions and not others. Expected roles are not exclusions. See
  D17/D-627e.
- **R-22 — Cut scenes and time shifts are first-class.** A scenario can declare a cut from the end of a night/period to
  a target morning/period, transform the roster/locations (stayers at breakfast, leavers out, sleepers wake) and
  optionally render a cut-scene page or perform an engine time shift. The cut is generic across scenarios (D16/D18), must
  respect active/watch/required content, and must not be a hidden Party night skip. See D18/D-627f.
- **R-23 — Weather/environment is a generic scenario component.** Weather/environment is optional scenario-owned state:
  climate/season/time-of-year, current weather, and per-location/venue exposure (indoor/outdoor/sheltered/microclimate).
  It evolves against the story clock/calendar and scheduled events, not a theme marker or arbitrary per-turn draw. It
  changes venue/activity availability and appeal and actor/named-background/crowd choices, is public world context in
  the prompt, and may be a generic world beat. It is optional (no-weather scenarios have none), generic (no Party
  hardcode), and not itself a narrative gate, theme affinity, or actor/story agent. B-062 is legacy design reference
  only; REQ-N10 is the latest requirement notes. See D19/D-627j.

### 4.2 Derived requirements (recommended, not yet ruled)

- **D-1 — Occurrence model.** Timetable entries resolve to occurrences with a due time/window; occurrence state is
  journaled (`pending / fired / expired / blocked`) rather than inferred from prose.
- **D-2 — Authority classes.** Each world change has an authority: actor decision, schedule/event, storylet effect,
  or prose extraction. Only authorized sources may apply.
- **D-3 — Visibility class.** Each movement/event has a page visibility: `page` (must be rendered), `summary` (inside
  a declared skip/montage), or `background` (silent, not a principal). The class is plan data.
- **D-4 — Required beat waiting.** A required scenario beat that cannot play because an encounter owns the beat waits;
  it does not interrupt. If its window ends while blocked, it is named blocked and surfaced. The author chooses a
  silent world event instead when the world must continue regardless.
- **D-5 — One selection layer.** The storylet selector remains the only chooser of page content. Activity scoring and
  due-event reservations are passes inside that pipeline, not separate story directors.

---

## 5. Proposed model

This section is the recommendation, not a ruling. The open decisions are in §7.

### 5.1 The timetable and its occurrences

The timetable is a **declaration** inside the scenario setup, not a new story engine. Conceptually it has two kinds
of entry:

- **Activity window** — existing `ActivityArena`, extended by occurrence metadata (recurrence, day overrides, stable
  label/id used by events and facts).
- **Scenario event** — a new record: id, label, trigger/window, optional activity effect, optional presence effect,
  optional beat/storylet, and required/optional semantics.

Both resolve into **occurrences** against the session clock. An occurrence is the unit the engine can say something
about: this activity is open now; this event is due; this required beat is pending; this event fired at 01:12; this
beat was blocked because an encounter owned the step. The occurrence state is plan/journal data, not prose and not a
new mutable scheduler table.

**Clock rule.** The world advances at beat boundaries. A due event is not interleaved inside a rendered beat. When a
beat spans a minute at which something was due, the event is handled at the boundary after that beat. This preserves
the existing “a scene may outlive a slot” rule and avoids a second narrative interruption inside a page.

**Recurrence and scale.** The model must be configurable per scenario: the Party prototype uses a one-day 19:00–11:00
timeline with minute-of-day windows; other scenarios can declare several days, a week, a month or a year, their own
period/chapter boundaries, and recurrence rules across those periods. Activity windows and scenario events may be
one-shot or recurring at the declared periods; a long span is not simulated minute-by-minute — periods/chapters,
summary beats and skips carry it. Day/week/month/year templates and overrides are derived from
[TIME-AND-OCCASIONS-DESIGN.md](TIME-AND-OCCASIONS-DESIGN.md) and the scenario's timeline. The current Party's one-day
window is the implementation prototype, not the schema's only shape. See D16 / D-627d.

**Storage recommendation (pending):** keep `ScenarioSetup.activities` and add a `scenarioEvents` collection to the
scenario setup. Introduce a code-level `Timetable`/occurrence read model, not a new catalog content kind, until there
is evidence that a timetable needs to be shared across scenarios. This avoids a new pinned catalog kind and a
converter while still making “the timetable” a real concept. A new kind is an alternative if authoring reuse matters
more than migration cost.

### 5.2 Scenario events and scenario beats

**One record, two surfaces.**

- A **scenario event** is the world occurrence: has a trigger/window and its world effects (background presence,
  activity open/close, facts). It is authored in the scenario's timetable.
- A **scenario beat** is the page-bound form. It references a Storylet (scenario-scoped or a global Storylet the
  scenario deliberately uses). Its effects commit with the page.

The recommended semantics:

| Form | World effect | Page | Who authorizes? | If it cannot play |
|---|---|---|---|---|
| **Silent scenario event** | Applies at due time; background/availability/fact changes only | None | Scenario schedule | Recorded as fired; if blocked by impossible state, named failure |
| **Candidate scenario beat** | Commits only when selected | Optional candidate | Selector draw | Expires with a named record |
| **Required scenario beat** | Commits only when selected | Required reservation | Selector, subject to encounter ownership | Waits; window expiry records `blocked:<reason>`; no silent conversion |

This gives the “it depends” answer without a global switch: **the author chooses per event**. A guest's departure can
be a silent world event (the world might move on while the scene plays). A dinner call that must be
seen can be a required scenario beat. A game-room opening can be a silent event that opens the game-room activity;
the actors then choose whether to go. A scene-specific moment can be a candidate beat.

**What a scenario beat may do.** It can announce, open/close activity windows, set background presence, write facts
and use the normal Storylet effects. It may require actors to be present as a scene condition. It must not force a
principal's interior decision, consent, or a sex act; those remain the character/encounter system. If it needs a
principal to be somewhere, it may move that principal only as an authored Page/Summary movement — the page/skip is
the authority, and the contract must show the compliance/response. It may not silently move a principal from one
truth to another. When it merely creates pressure (dinner is called), the actor's own decision does the move through
its own beat.

**What a scenario event may do.** It may change world availability/background facts. If it moves a principal, that
move is an explicit authored event with a page or an explicit skip, never a hidden teleport. A scenario world event
may move a background actor off-stage or into an activity's location; that is the area where a silent world change is
appropriate. See the movement document for the authority table.

**Scenario events are not acts.** They do not replace an encounter's route, act budget, finish, or consent. An event
whose effect would be an act belongs in the act/encounter content, not the timetable.

### 5.3 Activities and actors

- The **activity** is the opportunity. Its expected roles are an expectation, not an attendance requirement.
- **Principals** choose whether to join, stay, leave or move to another opportunity. That choice is an actor decision,
  scored from state/personality/relationships/needs and the activity's authored draw, with a deterministic tiebreak.
  The chosen move is a rendered beat when it makes or changes a page (see the movement design).
- **Background cast** may be populated by the world (e.g. a silent guests-arrive event) and need not have full
  individual decisions. The distinction between principal and background is already in `CastMember.Principal`, so the
  engine has the boundary without inventing one.
- The **activity chooser** remains an occasion-resolution pass:
  - It may still decide play/pass/skip/deviate for an activity.
  - It may not jump over a required scenario beat.
  - It may not take the beat from an open encounter; the encounter/act ownership restrictions remain above it.
  - A play verdict makes the activity available to the selector (the arena bias/pool), not the story content.
- Attendance and clock jumps: when an activity passes, its participants and state are not silently moved. A montage
  is a low-resolution resolution of the occasion; it must not invent a principal's new location. Existing pass
  behaviour is the starting point and must be checked against the movement rules.

### 5.4 World beats

- World beats stay generic, global, scenario-independent and optional. They are the background/ambient lane, not a
  scenario's plot.
- The generic lane must stop carrying scenario-specific names. The Party's `world.movement.husband-cards` /
  `world.movement.wife-garden` / `world.join-the-party` behave like scenario beats in global content. They should be
  migrated behind scenario events/activities or replaced by generated actor-movement actions. The engine should not
  read scenario names in a world-beat rule. `[code/content]`
- World beats remain candidates in the one selector, capped under a live scene thread and lifted in the post-encounter
  window. They do not become required scenario beats.
- A world beat can narrate a silent scenario event after the fact (it reads the event fact), but it is not the event.
  The page is still a generic page; the event is state.

### 5.5 The per-beat decision order (recommended)

The exact order must be proven in implementation, but the intended authority order is:

1. **Clock/world boundary** — the beat's clock advance reaches the new minute.
2. **World resolution** — process due occurrences in order: silent scenario events, activity opens/closes, background
   movement. Apply only authorized, non-page changes. Any change that must be shown becomes pending, not applied.
3. **Activity/occasion resolution** — the existing chooser can pass/skip an activity only when no required beat or
   open-encounter ownership prevents it. Silent events inside a jump are processed in order; a required beat clamps
   the jump.
4. **Beat selection** — the one storylet selector chooses the page. Required scenario beats reserve the beat before
   ordinary draws, but after encounter ownership. Candidate scenario beats, world beats, activities and character
   storylets compete through their normal eligibility and salience.
5. **Render and commit** — the page is rendered; page-bound scenario beat effects, actor movement effects and the
   storylet's effects commit with it. Silent world events that fired in step 2 were already committed to the world
   and are in the context; they are not replayed by the page.

This ordering is the reason the design does not need a second scheduler. The new pieces are world resolution and
required reservations; the actual page choice stays with the existing selector and manager.

### 5.6 Movement in this model

Movement is not a beat. A beat may show a movement, and a movement may occur at a beat boundary without a page
(background) or inside a declared skip. The full model — causes, visibility, autonomy options and conflict rules — is
in [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md). The central boundary:

- a principal's ordinary move is page-first; a background move may be silent;
- the timetable and scenario events declare opportunities and due world changes, not a principal's decision;
- the actor decision is journaled with the actor, the options, the chosen action and the utility/reason;
- one movement record is the commit authority; prose can confirm it but cannot override it.

### 5.7 Weather and environment

Weather is an optional, scenario-owned environmental layer that modifies the opportunities in this design; it is not
another actor and not a theme machine. The design direction (D19 / D-627j) is:

- **Scenario declaration:** default climate/season/time-of-year, initial/current weather, and location/venue exposure
  (indoor, outdoor, sheltered, microclimate). The Party is a one-day one-night prototype and can use a simple cool/clear
  night; a multi-day/week/month/year scenario can vary weather by season and period.
- **State and evolution:** current condition/intensity/description (and whatever temperature/humidity fields the ruling
  chooses) evolves against the story clock/calendar. Changes use scheduled weather events/fronts or event-rate rules,
  not a hidden per-turn random draw and not an LLM-detected value as sole authority.
- **Effects:** weather changes venue/activity availability and appeal and the actor/named-background/crowd attendance
  choices of D17. A rainy/garden or storm condition can reduce an outdoor venue's appeal or availability and pull people
  indoors; a hot tub/garden/smoke/vape context can be more or less attractive according to weather. It must not force a
  scripted move or a specific couple outcome; actors still choose.
- **Public world state:** weather is a public world fact (B-174) and scene context; it may be a generic world beat or
  ambient beat. It is not a private/knowledge-gated fact unless a specific scenario declares it so (e.g. hidden
  condition).
- **Optionality/no coupling:** scenarios without weather have none. Do not import B-062's legacy theme-marker
  direction, `WeatherSeverity` narrative gate, theme-affinity, pacing/intensity nudges or LLM-detection authority;
  B-062 is a design reference only. REQ-N10's time-of-year and weather→choice requirements are the requirement source.
- **Generic:** no Party weather, venue names or season logic in engine rules; the same component serves the Party,
  Campground and other scenarios (D16/D17/D18).

---

## 6. Alternatives and consequences

### 6.1 World simulation depth

| Option | What it means | Pros | Cons | Recommendation |
|---|---|---|---|---|
| **Beat-only (current + autonomy)** | Every change is a rendered beat; the timetable only gates/bias. Actor choices are authored movement storylets. | Strong page continuity; easiest replay; no hidden state; closest to current code. | World feels like a series of pages; cannot have background life without spending beats; hard to express a cast acting off-page; scenario events can starve; actor choice is content-heavy. | Keep as the v1 fallback for principal movement, not the whole model. |
| **Full simulation** | A world tick moves everyone, opens activities and fires events; the page narrates whatever the tick produced. | Rich, autonomous, scalable cast; days and open-ended life become possible. | Story can become a report; hidden changes surprise the reader; page/knowledge/verify boundaries are hard; a second story mind risk; major rewrite. | Reject as one big step. |
| **Hybrid** | Silent world changes for background/due events; page-first for principals and page-worthy moments; one journaled movement path. | Real background life without a page per move; principal continuity preserved; scenario identity; scalable. | Most design work is in the boundary and authority classes; required-event blocking must be explicit. | **PROPOSED.** Implement incrementally. |

### 6.2 Scenario event force

| Option | Effect | Pros | Cons | Recommendation |
|---|---|---|---|---|
| **Global rule: all due events force** | The schedule owns the beat. | Predictable schedule. | A scenario event can steal an encounter, contradict “the encounter is the goal”; filler pages. | Reject. |
| **Global rule: everything optional** | Nothing is guaranteed. | Never interrupts. | The scenario's own important moments can be skipped silently; scenario identity is weak. | Reject. |
| **Per-event authoring** | Silent event / candidate beat / required beat. | The author chooses; required beats are protected; silent world changes do not need a page; no global switch. | More authoring terms and validation; required beats need blocking rules. | **PROPOSED.** The answer to “depends” is “the event says”. |

### 6.3 Decision architecture

| Option | Pros | Cons | Recommendation |
|---|---|---|---|
| **One selector; timetable is a pre-pass/opportunity layer** | Preserves one story mind; existing eligibility, manager, reservations and encounter ownership remain the law; new due reservations are additive; replayable. | Required events need a reservation pass and ordering proof; activity chooser and selector still interact and must be tested together. | **PROPOSED.** |
| **Separate schedule scheduler** | Events can be guaranteed and timed independent of story selection. | Two story minds; preemption conflict with encounter; duplicate exclusion/reservation logic; harder to explain a night. | Only if the operator wants the timetable to override the encounter. Not recommended. |
| **Activity chooser becomes primary scheduler** | Activities drive the evening; clear pacing. | Story becomes a function of the schedule; scenario events and world/character beats become secondary; current act/encounter ownership would be harder to preserve. | Reject for this iteration. |

### 6.4 Storage and recurrence

| Option | Pros | Cons | Recommendation |
|---|---|---|---|
| **Extend `ScenarioSetup` with scenario events; keep `activities`** | No new catalog kind; existing pinned setup keeps working; one scenario asset; simpler migration. | Scenario payload grows; a shared timetable across scenario variants is less natural; editor must be improved. | **PROPOSED v1.** |
| **New `Timetable` content kind** | Clean reusable asset; can be referenced by scenario variants; dedicated editor. | New catalog kind, validation, seeding, conversion, and session pinning; more migration; can duplicate scenario ownership. | Consider later only if reuse/authoring demands it. |
| **Explicit runtime occurrence table** | Queryable due state; multi-day management. | Duplicates state already derivable from clock + schedule + facts; more persistence/replay work. | Prefer plan/fact occurrence state; derive what can be derived. |

### 6.5 Movement generation

See the movement document for the full trade-off. The recommendation is a **hybrid**: actor policy chooses from
generated options plus authored actions; a generated movement intent chooses the target and a page beat (generic or
scenario-specific) renders it; authored scenario movement beats remain available for meaningful moves. Background
moves can be world-tick actions. Pure authored storylets are the safer first slice; pure full simulation is not
recommended.

---

## 7. Open decisions (operator rulings needed)

Each of these changes the design and the implementation plan. They are deliberately phrased as decisions, not
questions with hidden answers.

### DQ-1 — What exactly is “a scenario beat”? — OPEN (recommendation: per-event model)

**PROPOSED:** A scenario beat is a **page-bound scenario event**: a scenario-owned Storylet scheduled by the timetable,
with the event's effects committing with its page. A scenario world event is the same schedule with no page and
silent effects. The schedule record chooses the form. This gives examples such as `guests.arrive`, `guests.leave` and
`dinner time` a precise home.

Alternative: keep “scenario beat” for any scheduled scenario thing, page or not, and call the page the “beat render”.
That is a naming choice, but the engine still needs the page/world distinction.

### DQ-2 — Do required scenario beats force a page? — OPEN (recommendation: required is per event; waits and blocks)

**PROPOSED:** Required is a per-beat authoring property. A required page beat reserves a beat and cannot be silently
converted to a world event. Candidate beats are ordinary candidates. Silent world events apply by schedule. If an
encounter or act owns the beat, a required beat waits; if its window expires, it is recorded blocked (not silently
fired). The author who needs the world to continue regardless uses a silent world event.

Alternative: all scenario beats are required (or all optional). This is simpler but gives up either encounter
protection or scenario identity.

### DQ-3 — One selector or a separate schedule scheduler? — OPEN (recommendation: one selector)

**PROPOSED:** One selector. Timetable is a pre-pass/opportunity layer; due required beats are reservations inside the
selector; activity scoring only chooses montage/pass/skip. This preserves the encounter rules and one story mind.

### DQ-4 — What may move a principal silently? — OPEN (recommendation: page-first; no silent principal moves)

**PROPOSED:** No silent principal move in ordinary play. A principal's location change is page-first, or part of an
explicit skip/montage. Background actors may move at a world boundary. Scenario schedule may move background; a
scenario beat that moves a principal is an authored page (or explicit skip). This is the proposed direction; the
exact skip/montage cases need the movement document's decision.

### DQ-5 — How does an autonomous movement get its target and page? — OPEN

**PROPOSED:** A movement intent is generated by actor policy from live activities/places; if the actor is a principal
and the move matters, it becomes a page beat. The page can be a generic movement beat or an authored scenario beat.
Authored movement storylets remain valid; full simulation is not required. The implementation plan must prove the
generic form before content depends on it.

### DQ-6 — Timetable shape and recurrence. — OPEN

**PROPOSED:** Extend `ScenarioSetup` with scenario events; keep activities. Introduce a code-level occurrence read
model. A scenario declares its own timeline and recurrence at the supported period units; the Party's one-day schedule
is one configuration, not the model. Day templates and overrides remain the basis; multi-day, week, month and year
spans need explicit period/chapter boundaries and summary/skip mechanics (D16). Week/month/year is a design requirement,
not an “open-ended later” assumption; implementation can stage it behind the same model.

### DQ-7 — Preemption. — OPEN (recommendation: wait; only an authored interruption)

**PROPOSED:** No world/scenario/activity pre-emption of an open encounter or scene. An authored interruption beat may
cut in under the existing interruption rules. Required scenario beats wait and record blocking. Worded as
“WAIT-OR-AUTHORED-INTERRUPT”.

### DQ-8 — Required event with a missed window. — OPEN (recommendation: record `blocked`; no silent conversion)

**PROPOSED:** Wait through encounter ownership; at window expiry record `blocked` with the reason and do not convert
to a silent world event. The block is visible in the inspector and an acceptance/error report. If that is too strict
for a background event, the scenario should model it as a silent world event instead. This is the clearest
no-fallback rule, but it can leave a required page lost; the operator should choose between this and “required beats
may force a late page”.

### DQ-9 — How much world detail is needed for v1? — OPEN (recommendation: the first slice described below)

**PROPOSED:** v1 proves, in order: timetable occurrences; silent scenario world events; page-bound scenario beats
(required/candidate); actor-driven movement through activities; background moves; replay. Full autonomous movement
generation and open-ended daily life come after those are standing. No scenario-branching engine code.

---

## 8. What success looks like

A successful design can demonstrate all of these on the real Party and Campground content without a scenario-specific
engine branch:

1. **The party arrives and thins.** Guests are present at the start, a guest arrival/departure event can change the
   background cast, and the couple's own choices are actor decisions. Nothing teleports a principal.
2. **Dinner/game-room time opens opportunity, not attendance.** A dinner/scenario event opens the dinner activity;
   the husband chooses to go to the game room or not based on state. The timetable did not decide for him.
3. **Cards moves the husband because he chose it.** A movement beat, selected through the actor lane, moves him to the
   game room, and the activity/arena is the destination. It is journaled with the decision and rendered.
4. **A required scenario beat does not lose the encounter.** While the encounter is open, a required page beat waits;
   the act still owns the beat; the required beat is not silently turned into a world event. When the scene closes,
   the beat can play, or the missed window is recorded with its named reason.
5. **A montage does not hide a required beat.** Any pass/skip/skip time jump is clamped or refused at a required beat;
   silent events in the interval are applied in due order.
6. **Every location is one truth.** The replay reconstructs every actor's place from the journal; a prose movement
   cannot contradict an authored move; the inspector shows the final place and the cause.
7. **A generic world beat stays generic.** Running the same world beat in another scenario does not name the Party's
   rooms/activities. Scenario-specific beats are scoped or scheduled by the scenario.
8. **An expired/blocked beat is explainable.** The plan records the occurrence, decision, reason and clock; the night
   report can say why a scheduled moment did not get its page.

---

## 9. What this changes in the documents

When the rulings land, the following must be updated in the same implementation pass (the repository's
code-change/design-change rule):

- This document and [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md).
- The implementation plan.
- [TIME-AND-OCCASIONS-DESIGN.md](TIME-AND-OCCASIONS-DESIGN.md) and [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md)
  for the occurrence/timetable and clock interaction.
- `ENGINE-MAP.md`’s stale “timetable: designed, not built” line.
- `ENCOUNTER-ENGINE-REFERENCE.md` and `NIGHT-INVARIANTS.md` where the per-beat order and encounter ownership change.
- `DECISIONS.md` (append-only) for each ruled decision; `DRAMA-BACKLOG.md` for the items and evidence.
- The HOLISTIC state §2/§4 when the design is accepted/landed.

This document is a discussion draft. It does not change the engine, the content pack or the database.
