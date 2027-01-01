# World, Scenario Beats, Activities and Timetable — holistic design discussion

**Status: DISCUSSION DRAFT — D13's concept (background group actor with a count; D-627a), D14's overnight/morning
direction (private opportunity, next-day breakfast and optional morning choice; D-627b) and D15's prose-affordance
direction (pool/darts/bar are venue/prose, not activities; D-627c) are ruled; their mechanics and every other decision
remain open. The earlier D-626 “baseline” was based on question-widget responses the operator did not give; it is
withdrawn. The analysis and recommendations are proposals for discussion.**

Companion documents:

- [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md) — the actor-location, autonomy and movement
  model.
- [WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md) — the staged
  implementation plan and verification map.
- [WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md) — the detailed options,
  pros/cons, recommendations and impacts for every decision.
- [PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md) — the operator's Party expectations
  and the venue/population/timetable proposal.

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
- **R-10 — Generic across scenarios.** The Party (one night), the Campground (days) and an open-ended life use the
  same model and the same engine rules. Differences are declarations, not branches. `[spec]`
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
- **R-15 — A populated party.** The Party may have more people than the named cast; existing background actors may
  stay. The operator's direction (D13): a **background group actor** represents random people and their count, reusable
  in other scenarios, not story-important and different from named background actors; it can arrive, move between
  venues and leave, and it must count for privacy/occupancy without becoming a named character. The group actor's exact
  mechanics are still open. See [PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md) and D13.
- **R-16 — Venues and affordances.** A venue can host social activities and fine props. The operator's D15 direction:
  pool table, dartboard and bar (and similar fine props) are **prose/venue affordances**, not activities; they give the
  writer things for actors to be doing while in that location. Social modes that need a beat/choice/availability can be
  activities; stateful room-graph cover/vantage objects remain venue data. Activity granularity is decided per meaning,
  not per prop.
- **R-17 — The night has a shape.** The Party must be able to express arrival/gather, the buffet at a time, the spread
  across venues, wind-down and guest departure, the overnight private opportunity, and morning breakfast/getting ready
  to leave as data (activities/events), not a hard-coded engine phase.
- **R-18 — The morning is played.** Breakfast is the next-day “what happened” and must be playable; the scenario's
  horizon must not cut the night off at breakfast's opening. The morning can offer a state-gated wife+other opportunity
  before leaving (some wives want one more encounter; others return to regular life), not a fixed type branch. A later
  closing occasion is required after breakfast/get-ready/morning. See D14 (D-627b).
- **R-19 — The overnight is the private opportunity.** The main point of the overnight is the wife+other private
  opportunity (state decides whether it happens; the scenario does not force it). The party/social crowd goes quiet,
  but the private lane remains live and is not skipped; whole-house quiet is rejected. The social-quiet/skip mechanism
  must not swallow the private window. See D14 (D-627b).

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

**Recurrence.** For v1, an activity's window recurs on each day of the timeframe at its authored minute-of-day; a
scenario event is one-shot unless it declares recurrence. Day templates and date overrides come from
[TIME-AND-OCCASIONS-DESIGN.md](TIME-AND-OCCASIONS-DESIGN.md) and are the basis for a Campground timetable. Weekly /
open-ended recurrence is later.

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
model. Activities recur daily within the timeframe unless a day override says otherwise; scenario events are
one-shot unless they declare recurrence. Multi-day is built on the existing day-cycle; weekly/open-ended is later.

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
