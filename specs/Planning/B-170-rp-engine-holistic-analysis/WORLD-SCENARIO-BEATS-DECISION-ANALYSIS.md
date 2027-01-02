# World, Scenario Beats, Activities, Timetable and Actor Movement — decision analysis

**Status: analysis for discussion — 2027-01-01.** D13's distributed background-population concept (D-627a, corrected
D-627e), D14's **corrected** overnight direction (D-627f: no special couple flow; leave/bed/out; cut D18), D15's
prose-affordance direction (D-627c) and D16's generic scenario/time-scale requirement (D-627d) are recorded; D17
(venue attraction/attendance/distributed crowd) and D18 (cut/rest states) record the latest direction; the prior-art
comparison is the desired time direction (D-627h), now carried in `TIME-DESIGN-FORWARD-DISCUSSION.md` (D-627i), with
B-173/TIME-TEMPO as implementation foundations (D-627g). The current TIME-SYSTEM is as-is, not the target. D19 records
the optional generic weather/environment component (B-062 legacy reference only; REQ-N10 latest requirement). Their
mechanics and the other decisions are open. The earlier D-626 “baseline” was based on question-widget responses the operator did not
give and is withdrawn. Except for those directions, the recommendations are design advice, not settled choices.

This document exists because the question-and-answer widget did not work and because these are architectural decisions,
not a change request. Each decision below has options, the mechanics of each option, its pros and cons, a
recommendation, its impact on the engine/content/UI/replay, and the conditions under which the recommendation would
change. The companion documents are the concept design and the implementation plan:

- [WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md](WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md)
- [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md)
- [PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md) — the Party expectations and venue
  proposal that created D13–D15 and the prototype context for D16–D18
- [WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md)
- [B-173 continuous-world-clock research brief](../B-173-continuous-world-clock-research/README.md) and
  [design spec](../B-173-continuous-world-clock-research/DESIGN-SPEC.md) — the foundational continuous-clock/duration-
  step research
- [TIME-TEMPO-GRANULARITY.md](TIME-TEMPO-GRANULARITY.md) — the approved tempo/story-time/granularity design of record
- [TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md) — the going-forward time design discussion
  built from the prior-art comparison (desired direction)
- [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md) — the current/as-is time system design (not the D-627 target)
- [TIME-AND-OCCASIONS-DESIGN.md](TIME-AND-OCCASIONS-DESIGN.md) — occasions/schedules and the day/timetable design
- [B-062 weather & environmental system](../B-062-weather-environmental-system.md) — legacy RP design reference only
- [ROADMAP/01-NARRATIVE/REQUIREMENTS — REQ-N10](../ROADMAP/01-NARRATIVE/REQUIREMENTS.md) — latest weather requirement notes

`[code]` marks a claim read in the implementation, `[spec]` a claim in the existing design documents, and
`[inference]` a judgement. Recommendations are marked **Recommendation**.

---

## 0. Decision register

| ID | Decision | Recommendation / status | Blocks |
|---|---|---|---|
| D1 | What is a scenario beat, and how do scenario events, scenario beats, world beats, activities and the timetable relate? | Scenario event = world occurrence; scenario beat = page-bound scenario event; world beat = generic page; activity = opportunity | Everything |
| D2 | How binding is a scenario event? | Per-event choice: silent world event / candidate scenario beat / required scenario beat | Schema, selector, clock |
| D3 | Who chooses the page when the timetable and the story both have a claim? | One selector; timetable is a pre-pass/opportunity layer; no separate scheduler | Selector order, encounter safety |
| D4 | Where is the timetable stored and how does it recur? | Extend `ScenarioSetup`; activities and scenario events; code-level occurrence read model; no new content kind for v1 | Schema, editor, migration |
| D5 | What does an activity mean for attendance? | Opportunity; expected roles are expectations; actors choose; background may be shaped by scenario events | Activity model, autonomy |
| D6 | What is actor autonomy, and who generates a movement? | Generated actor options are the target; authored movement beats are a valid first slice; full simulation for principals is not recommended | Movement generation, content |
| D7 | When may a principal's location change, and who may change it? | Page-first for principals; background may move silently; scenario may move principals only through a page/skip | Guards, visibility, scenario authority |
| D8 | How is a movement recorded? | Plan/journal record first; facts on demand for content/knowledge; no new database table | Replay, facts, inspector |
| D9 | When do scenario events fire relative to the beat, montage, skip and day boundary? | At beat boundaries, in due order; required beats clamp jumps; silent changes that would alter an open scene wait or become pages | Clock, orchestrator, selector |
| D10 | What constraints apply to movement? | Atomic movements; reachable places for generated choices; no in-transit in v1; deterministic background order; `move_to` is staged | Movement options, clock |
| D11 | What happens to the existing world-beat lane? | Global world beats stay generic; scenario-specific movement moves to scenario beats/actor options; principals and background get different treatment | Content, post-encounter, autonomy |
| D12 | How is this built, authored and migrated? | Incremental phases after the decisions; dedicated editor/inspector; additive pinned-catalog data; no converter edits | Plan, UI, acceptance |
| D13 | How is the Party populated beyond the named cast? | **RULED direction: reusable background group actors representing random people/counts, not story-important, distinct from named background actors; the population is distributed across venues at once, not a single moving unit.** Mechanics open | Population/privacy model |
| D14 | How are the overnight transitions, quiet house and morning handled? | **CORRECTED: no special couple rule/flow or scheduled private lane; others leave/bed/asleep and are out, giving ordinary privacy; husband may pretend sleep if suspicion/knowledge; a cut scene/time shift (D18) to next morning; stayers at breakfast.** Mechanics open | Clock/content/horizon |
| D15 | How granular are venues/activities? | **RULED direction: pool table, dartboard, bar and fine props are venue/prose affordances, not activities; social modes that need a beat/choice are activities; stateful cover stays room-graph data.** Mechanics open | Content/chooser/scene |
| D16 | Are venues/activities/timelines generic and configurable across time scales? | **REQUIREMENT: all scenario-configurable; Party is a one-day prototype; other scenarios may span days/weeks/months/years; generic timeline with periods, recurrence, compression and horizon.** Mechanics open | Time model, schema, plan |
| D17 | How do venues attract actors/backgrounds/groups, and how is the crowd distributed? | **DIRECTION: schedule opens/closes opportunities; principals, named background actors and background groups choose venues with per-session variation; clumps/regathering emerge; crowd counts are distributed across venues, not one moving unit.** Mechanics open | Actor/crowd movement, schedule, privacy |
| D18 | How are cut scenes/time shifts, bed/leave states and morning roster transitions handled? | **REQUIREMENT: generic cut transition from end of night/period to next morning (or other target); people leave/bed and are out; husband may pretend sleep; stayers at breakfast; no special couple flow.** Mechanics open | Time system, actor state, content |
| D19 | How should weather/environment be modeled in D-627? | **DIRECTION: optional generic scenario-owned weather/environment state; clock/calendar-driven transitions; location/venue exposure; affects D17 venue availability/appeal/attendance; public world context; no theme gate/legacy B-062 coupling.** Mechanics open | Weather content, D16/D17, prompt |

A dependency sketch: **D1/D2 → D3/D9 → D4/D16** establish the timetable, event model and time scale. **D5/D6/D7/D8/D10**
establish movement and autonomy. **D11** cleans up the content lane; **D12** is the delivery map. **D13/D14/D15** are
the Party's population, overnight/morning and venue-granularity decisions, and depend on the generic decisions; **D17**
is the venue-attraction/distributed-crowd model that corrects the single-group reading; **D18** is the generic cut/rest-
state transition that the overnight and other scenarios need; **D19** is the optional generic weather/environment layer
(B-062 reference only, REQ-N10 latest requirement). D16 is the cross-cutting genericity/time-scale requirement; the
Party is its one-day prototype. D1 and D2 are the terms on which most of the rest depends.

---

## 1. Why this is architecture work, not a simple change

Every concept in the request touches at least three existing systems. That is the reason a narrow change is dangerous:

| Concept | Where it currently lives | Why a narrow change collides with the rest |
|---|---|---|
| **World beat** | A Storylet with no initiator role or with `content:world`/`ambient` tags; selected through the one storylet pipeline, capped by thread and post-encounter rules | It is a **page** with storylet effects, not a world simulation. Making it move actors changes presence, scene identity, verification and knowledge at once. |
| **Scenario beat** | No such type. There are scenario-scoped Storylets (the Campground's `campground.world.*`), gated by clock preconditions | A scenario-scoped Storylet is not scheduled; it can starve, cannot be required, cannot expire, and cannot carry a silent background change. |
| **Activity** | `ActivityArena` in `ScenarioSetup`: a window, place, expected roles, tags, draw and pass sentence. `ArenaSchedule` reads live windows; `ArenaChooser` scores the due one | It has no participant model. Expected roles are read by the chooser and by arena beats, but they do not mean anyone chose to be there. |
| **Timetable** | Currently the activities list + `ArenaSchedule` + `ArenaChooser`; no Programme content kind, no occurrences, no recurrence/day template, no scenario-event schedule | The timetable is read-only availability. Adding events that move actors or open/close activities means adding a second source of world change beside state, effects and prose. |
| **Actor location** | `AgentRuntime.LocationId`, changed by declared effects, relocation/arena arrival and extracted `moved` facts, with guards | There is no first-class movement record or due-time world action. The current “movement beat” family is world-initiated and often only writes activity-name facts. |

The decisive constraint is that **the current engine is beat-centric**. A step advances the clock, reads the world,
chooses a beat, renders it, extracts/checks it and commits state. “Where everyone is” is state at the boundary. A
timetable that moves actors independently would create a second source of truth; a pure beat-only world cannot give
actors or background life real autonomy. The design has to choose the boundary. It is not a choice between “add a
schedule” and “do nothing”; it is a choice about which system is allowed to change the world without a page, and how
the page and the journal stay honest.

---

## 2. How the decisions are judged

The design criteria are not all equal. The first five are hard constraints from the existing engine and the
repository rules; the remaining ones are trade-offs.

| Criterion | Why it matters | Weight |
|---|---|---|
| **The encounter is the goal** | An open encounter's act budget, finish permission and ownership are the spine of the engine. Anything that can steal an act beat damages the product. | Hard |
| **Page truth and continuity** | The reader must not see a principal teleport, a scene change its cast for no narrated reason, or a page contradict the state. | Hard |
| **No fallbacks for gate/state inputs** | Missing role, place, storylet, policy or event data must be a named failure. A default would make a night run on an invention. | Hard |
| **Replay and determinism** | The journal must reproduce the world; a schedule or actor policy that cannot be replayed is unprovable. | Hard |
| **Knowledge boundaries** | The engine may know an actor's true location; the characters and the page may not. Hidden/off-stage/covert movement must not leak. | Hard |
| **Actor autonomy / character causality** | Different people and states should produce different decisions. An actor that only follows a timetable is not causal. | Soft, high value |
| **Scenario identity** | A Party event must not run at the Campground because a generic predicate matched. Scenario content needs a home that is not global spam. | Soft, high value |
| **Authorability** | Scenario authors must be able to say what happens, when and what it means, and see validation. Raw JSON in a setup field is not enough for a feature of this size. | Soft |
| **Extensibility** | A one-day Party, a 14-day campground, a week/month/year scenario and an open-ended life should use one model; recurrence and time scale should not be engine branches. | Soft |
| **Cost / migration / risk** | Old sessions pin old catalogs. Every new kind or schema change has a replay and seeding cost. | Soft, practical |

A recommendation that improves autonomy but violates arrival/page truth or act ownership is rejected below even if it
is simpler. A recommendation that reduces page cost by hiding principal movement is rejected unless the page/knowledge
model is redesigned with it.

---

## 3. Current state in enough detail to see the collisions

### 3.1 The storylet/beat pipeline

- A Storylet is the authored situation: initiator (agent role or world), roles, preconditions, interest, tags, checks,
  effects, contract, duration, cooldown. The engine evaluates eligibility, weights, selects, renders the contract,
  verifies/extracts, and commits effects/facts. `[code]`
- `AgentDirector` only forms proposals for Storylets with an initiator role. A `world`-initiated Storylet is not an
  actor's proposal; it is selected from the world lane. `[code: AgentDirector.Decide]`
- The selector is a long ordered set of passes and reservations. Existing passes include open-act ownership, finish
  reservations, routes, watcher reservations, the scene thread, post-encounter and theme reservations. Ordering is the
  subject of many existing regressions and invariant documents. `[code/spec]`
- A world beat is an ordinary Storylet under `SceneThread.IsWorldBeat`; there is no separate world scheduler. `[code]`

### 3.2 Activities and the timetable

- `ActivityArena` currently carries: id, label, location, open/close minute-of-day, expected roles, tags, draw and
  required pass prose. `[code: ScenarioSetup.cs]`
- `ArenaSchedule.LiveAt` resolves windows from minute-of-day; windows may wrap midnight. `[code]`
- `ArenaChooser.Decide` scores the due activity (closing soonest, not already skipped) into play/pass/skip/deviate with
  four terms and thresholds. `[code]`
- The orchestrator reads live arenas at the beat's clock, runs the chooser, and can jump the clock for a pass. `[code]`
- A Storylet with an `arena` field resolves its place to that arena's location and moves its bound roles there when the
  beat plays. `[code]`
- The activity facts `joined-activity` / `left-activity` use the activity name in words, not a stable id. `[code/content]`
- There is no occurrence state, no required/candidate/expired state, no day template, and the Campground has no
  activity list. `[code]`

### 3.3 Movement

- Location is `AgentRuntime.LocationId`; `null` is off-stage. Hiding is not off-stage. `[code]`
- Movers today: `move`, `move_to`, `withdraw`; relocation policies; arena arrival; extracted `moved` facts; explicit
  skips; operator actions. `[code]`
- The plan records the scene location and the agents the beat's relocation/arena brings there; it does not carry a
  general `who / from / to / cause / authority / visibility` movement record. `[code]`
- Prose movement cannot walk a principal out of the staged place or back past an authored move; those guards exist
  and are tested. The world movement family is exempt from the guard. `[code]`
- The world movement beats are world-initiated, not proposed by the actor manager, and are tied to Party activities
  (cards, garden, the terrace, game room). `[code/content]`

### 3.4 The collision map

If a timetable/scenario event moves an actor, it changes the same `LocationId` that the encounter, the scene brief,
the verifier, the knowledge model and the guards read. If an activity auto-populates its expected roles, it can move a
principal without a beat, which is exactly the interpolation the guards exist to prevent. If a required scenario event
preempts an open encounter, it can erase the act/finish ownership. If the engine writes a movement fact for a hidden
move, it can leak to a character who should not know. If a skip jumps over a required beat, the beat is lost without a
record. These are not edge cases; they are the design.

---

## D1 — What is a Scenario Beat, and how does it relate to scenario events, world beats, activities and the timetable?

### The decision

Does the engine gain a new **scenario-event** concept, a new **scenario-beat** concept, or both? Is a scenario beat
the world occurrence itself or the page that renders it? How are these different from world beats and activities?

### Options

| Option | What it means | Pros | Cons |
|---|---|---|---|
| **1. Separate event and beat (recommendation)** | A scenario event is a scheduled world occurrence (trigger/window, effects). A scenario beat is the page-bound form of a scenario event, authored as/referencing a Storylet. Silent events have no page; page events are scenario beats. | Clean page/world boundary; silent background changes and page-worthy moments both work; reuses Storylet rendering, contracts, checks and verification; scenario events are scheduled and can be required/expired. | Two terms; authoring must choose the form; event effects and page effects have to be kept in the right place; selector/journal need occurrence state. |
| **2. One record with an optional page** | One scenario beat record carries both its trigger/effects and an optional Storylet/page. The engine applies effects at due or with the page according to a mode. | Simpler vocabulary and one authoring object; the engine can still keep the surfaces distinct internally. | If the mode is not explicit, effects/page timing is ambiguous; a “beat” with no page is a misnomer; authors may accidentally apply an event twice or hide a world change. |
| **3. Scenario-scoped Storylets with clock preconditions only (current-ish)** | A scenario-scoped Storylet authored like the Campground world beats; its preconditions read `world.clock.*`; no schedule record. | Least new model; uses existing content and selector; scenario scope already exists. | No due/expiry/required state; can starve; no silent background event; no deterministic ordering against activities; “dinner time” is just an eligible Storylet, not a scheduled occurrence. |
| **4. A new scenario-beat content kind separate from Storylet** | A new catalog entry kind holds scheduling, effects and page content. | Strong typing and a dedicated lifecycle; one asset to edit; could contain contract/effects without reusing Storylet. | Duplicates Storylet contract/verification/effect semantics; new catalog kind, validator, seeding, pinning and migration; scenario beats still need a page contract for content. |
| **5. Activity as the event** | Treat `guests.arrive`/`dinner time` as activities and let activities do it. | One concept fewer. | Activities are availability, not occurrence; a guest departure is not an activity; an activity that moves people is a schedule teleporter. |

### Analysis

The current engine already has a clear internal distinction: a **Storylet** is the situation rendered on a page; a
**world beat** is a Storylet selected from the world lane; an **activity** is a live availability window that biases
selection and can pass as a montage. The request's “scenario beat” is not any of those exactly. It is the missing
scenario-owned layer: something that belongs to one scenario, may be scheduled, and may be a page or a background
world change.

The most common source of bugs in this area would be **double ownership of the event**. If a schedule says “the guests
leave at 01:00”, a Storylet says “the guests leave” and a page renders it, then a later beat might leave again, the
activity might still expect them, or the page might narrate the departure after it already happened silently. The
design must make one authority own the change:

- A **silent scenario event** owns its effects and applies them at its due time. There is no page for it. If a later
  page wants to mention it, it reads facts/state, not re-applies the event.
- A **scenario beat** is page-bound. Its effects commit with the page. The event is not applied by the silent path.
- A **world beat** is generic page content. It may read a scenario event's fact, but it does not own scenario-specific
  world changes.
- An **activity** owns only the opportunity. Attendance and location are separate relations (D5).

Option 1 gives the engine this clean ownership, and it preserves the current Storylet as the page format: scenario
beats can use the existing preconditions, effects, contracts, verification and extraction. A silent event needs only
a small world-event record/executor, not a second prose system. Option 2 can be the authoring UI (one record with a
mode) while the engine still treats the two surfaces separately; that is a useful synthesis, not a reason to blur the
runtime model. Option 3 is the minimal change and may be enough for a short-term fix, but it cannot express required
events, expiry, silent world changes or ordering; those are the heart of this request. Option 4 duplicates the largest
and most expensive part of the content system, with no clear gain unless scenario beats need scheduling fields on a
different asset. Option 5 is conceptually wrong: activities are opportunities, not events.

**A scenario beat should be defined as the page-bound form of a scenario event.** The scenario event is the
timetable-level occurrence. A silent event is a scenario event without a page. This lets the operator describe
“guests.arrive” as a beat (it is the page) or as a world event (the guests really arrived, off-page) without inventing
two incompatible systems. If the operator prefers the word “beat” for the whole thing, the *authoring* record can be
called a scenario beat and carry a `page: yes/no` mode; the engine still needs the two runtime surfaces. The naming
choice is less important than keeping the effect authority single.

### Recommendation

**Use the separate event and page surfaces in the engine, with one authoring record if desired.** The scenario event
owns the occurrence, trigger/window and world effects. The scenario beat is the page-bound form and uses the Storylet
system. A silent event has no page. The world beat remains generic and scenario-independent. An activity remains an
opportunity, not an event.

### Impacts

- **New data**: a scenario-event record needs an id, label, trigger/window, optional mode, optional Storylet reference,
  world effects/activity changes and validation. Whether it lives inside `ScenarioSetup` is D4.
- **New runtime**: occurrence state (`pending`, `fired`, `expired`, `blocked`) and a small world-event executor. The
  page-bound path reuses the existing plan/commit pipeline.
- **Selector**: scenario beats need eligibility in the normal selector; required beats need a reservation; silent
  events do not enter the selector at all. That distinction is the reason the event model cannot be “just tags”.
- **Content**: the Campground's clock-gated scenario Storylets can stay as Storylets, or be scheduled as scenario
  events if they need ordering/expiry/silent effects. The Party's `world.movement.*` and `world.join-the-party` are
  currently global Storylets doing scenario-specific work; they are evidence that the generic world lane needs a
  cleanup, not a reason to put more Party content in it.
- **Narrative safety**: page-bound beats still go through contracts, verification and extraction; silent events do
  not produce prose, so their effects must be engine-authored and their knowledge channel explicit.
- **UI**: the occurrence/mode/storylet/effects are new authoring fields; the inspector must show whether an event is
  silent, candidate or required and why it did/did not play.
- **Tests**: event ownership, no double application, page vs silent, scenario scope, old-session replay.

### What would change the recommendation

- If the only goal is **background ambience** and no scenario event ever needs a page or ordering, option 3 (clock-gated
  scenario Storylets) is much cheaper than a new event layer.
- If authors strongly prefer one object and the engine can prove the mode never blurs effects/page authority, option 2
  is an acceptable authoring simplification.
- If a scenario event needs its own non-Storylet contract and no page, option 4 might be worth the catalog cost, but
  that should be demonstrated by a concrete case, not by naming.

---

## D2 — How binding is a scenario event?

### The decision

When a scenario event is due, must it happen? Must it get a page? What if an encounter is open? What if a montage or
skip would pass its time? What if its window closes? Who records the miss?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Per-event three forms: silent / candidate / required (recommendation)** | Silent = world effect at due time, no page. Candidate = page-bound event only if selected; otherwise it expires. Required = page-bound event with a reserved beat; if blocked, it waits; on window expiry it is recorded blocked. | The author chooses the right force for each event; background and must-see moments coexist; no global switch; required events are protected; page-first principals remain possible. | More authoring modes; candidate events that don't play do not happen (must be understood); required events can be blocked by an encounter and lost; more state/validation. |
| **2. Simpler v1: silent or required only** | Drop candidate beats. Optional flavor is handled by ordinary world/storylets. | Fewer modes and simpler semantics; no “optional event that doesn't happen” ambiguity. Still supports background world changes and must-see pages. | Can't author an optional scenario-specific page without adding a separate Storylet/precondition; less flexible scenario identity. |
| **3. All scenario beats required** | Every scheduled scenario beat reserves a beat. | Strong, predictable scenario drama. | The timetable becomes a competing story mind; open encounters and world beats are starved; a Party with several scheduled moments can turn into a script; conflicts with “encounter is the goal”. |
| **4. All scenario beats candidates** | Timetable only offers; nothing is guaranteed. | Never steals a beat. | The scenario's important moment can be missed silently; scenario identity is weak; no strong notion of a required event. |
| **5. All events silent; pages only through ordinary generic/content beats** | Timetable changes the world; page content is all optional storylets. | Simplest event model; no preemption questions. | Important scenario moments cannot be guaranteed a page; scenario-specific rendering can still starve; “dinner is called” becomes an ordinary ambient beat. |

### Analysis

**Force is not a property of the timetable as a whole.** It is a property of the occurrence the author is describing.
Some scenario things should happen regardless of the page (guests leave; the host cuts off the music). Some should
happen **and be the page** (a confrontation; a host calling everyone to dinner in a scene the scenario wants to show).
Some are optional flavor (a particular guest's anecdote). A single global rule forces bad choices: “always required”
makes the schedule a second story director; “always optional” makes the scenario's own events lose. Per-event
authoring is the natural shape.

The more subtle decision is **what a candidate beat means**. There are two possible semantics:

- **Candidate page-bound event** (recommended for optional beats): if selected, the event happens with the page; if
  not selected, the event does not happen. It is a dramatic option, not a world fact. Authors who want the world
  change to happen regardless must use a silent event.
- **Silent event with optional narration**: the event always happens; its page is merely a narration of something
  already true. This is not the same thing. It can be modeled as a silent event plus a candidate Storylet that reads
  the event fact; the engine does not need a third “optional page of a silent event” mode. This distinction is worth
  making explicit or authors will treat candidates as world facts and be surprised when the world does not advance.

**Effects timing.** A page-bound scenario beat's effects must commit with its page. A silent event's effects commit at
due. If a due event applies world effects first and then a page renders it, the page has no authority over the change
and may reapply it. If the page commits effects but the event was already marked fired, the state is inconsistent. The
engine must record one authority. The implementation plan's event executor should run silent effects at the boundary and
page-bound effects through the normal plan commit; an occurrence must be marked fired exactly once.

**Required events and open encounters.** The engine's hard invariant is that an open encounter's act owns the beat, and
a world/social beat cannot take it. A required scenario beat must not bypass that. It must wait. The cost is that a
required beat with a narrow window can be blocked for the duration of an encounter. There are three possible responses
when the conflict becomes permanent:

1. **Record blocked** at window expiry; do not apply the page/effect. This is honest and preserves encounter priority,
   but the scenario loses the moment. `[recommended]`
2. **Convert to a silent event at expiry** so the world effect happens without a page. This preserves world state but
   violates the page-first rule for a principal, and makes the required page a lie.
3. **Preempt the encounter** or pause the clock. Preemption violates the encounter's ownership; pausing the clock
   corrupts time/drift and can deadlock. Neither is recommended.

If an event must happen regardless, the author should model it as a silent world event, not a required page. If the
scenario wants a page but accepts the risk, required is the right choice; blocked must be visible in the inspector and
backlog. The engine must not silently downgrade required to silent; that is the DQ-8 no-fallback point.

**Montage/skip interaction.** A pass or montage can jump the clock past a required event's window. The required event
must not be silently skipped. The engine should clamp/refuse the jump or make the required event block. The exact rule
is in D9 because it depends on whether the jump is an activity montage, a deferred appointment skip, a night skip or an
explicit time skip; “clamp every jump” is too blunt for a night skip.

**Ordering and multiple due events.** Silent events due at the same boundary must be applied in a deterministic order
(due time, then authored order/id). Page-bound events due at the same boundary cannot both be the beat; one is selected,
the others remain pending. A required event that is due but waiting for an encounter must not silently block silent
events after it; the world can continue, but its pending state and blocked/expired outcome must remain visible. If the
design pauses the world for pending required events, the night can deadlock; if it doesn't, required pages can be late.
The rule should be explicit per event window: the required beat waits up to its window; the world's silent events
continue unless the event is declared to hold the clock. The simpler v1 choice is **no hold, wait for encounter, block
at window expiry**.

### Recommendation

**Per-event three forms is the target.** For v1, implement **silent and required** first; add candidate beats once the
occurrence/required machinery is proven. Do not use a global force rule. A required page beat:

- commits its effects with its page;
- waits for any open encounter/act ownership;
- is never silently converted to a silent event;
- records `blocked` on window expiry;
- blocks a montage/skip **within the rules of D9**.

A silent event applies its world effect at due time and has no page. A candidate beat is a page-bound event that
either happens on its page or expires; it is not a silent world fact. If an author wants a fact that always happens plus
optional narration, use a silent event and a Storylet that reads its fact.

### Impacts

- **Selector**: a required reservation pass; a pending queue; ordering tests; the reservation must run after encounter
  ownership and cannot let the activity chooser jump over it.
- **Orchestrator/clock**: page-bound vs silent effect timing; occurrence state; block/expiry records; skip/montage
  clamping. All of this must be replayable from the plan/journal.
- **Content**: authors must distinguish “must happen”, “must be shown” and “optional vignette”. This is a real
  authoring cost; the editor should explain it with examples rather than exposing only a mode enum.
- **Journal/UI**: `pending/fired/expired/blocked`, reason, due window, selected page, and whether the beat was required.
- **Tests**: required waits; no steal of open act; no silent conversion; expiry record; no double effects; silent
  events in order; montage/skip; scenario scope.
- **Failure mode**: required beat can be lost due to an encounter. This is a deliberate consequence, not a bug, but
  it must be observable and accepted.

### What would change the recommendation

- If scenario authors want only background changes, option 5 (silent events + optional content) is much simpler.
- If the operator wants scenario timing to be absolute, option 3 or a separate scheduler becomes the intended model,
  but then the encounter-is-the-goal and no-preemption rules need to be rewritten, not just bent.
- If the implementation cost of three modes is too high, option 2 (silent/required) is a coherent v1 with a later
  candidate extension.

---

## D3 — Who chooses the page: one selector, a separate scheduler, or the activity chooser?

### The decision

Where do scenario events, activities and world beats sit relative to the storylet selector and the agent manager?
When the timetable says something is due, who decides which page is played? Can the timetable preempt the story?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. One selector with a timetable/world pre-pass (recommendation)** | A world-resolution pass applies silent events and opens/closes activities. The activity chooser may decide play/pass/skip/deviate and a montage. Required scenario beats are reservations inside the one storylet selector, after encounter ownership. The selector chooses the page. | One story mind; existing eligibility, manager, encounter/finish/route ownership stay law; required events are additive reservations; replay and reports have one page decision; easiest to reason about “why this beat?”. | The selector is already long and order-sensitive; new passes add complexity and need exhaustive ordering tests. Required events may wait/block. The activity chooser and selector still interact and need tests. |
| **2. Separate schedule scheduler** | A timetable scheduler decides when a scenario event/activity fires and can preempt the storylet selector; the selector then renders its choice. | Scenario timing is predictable; events can be guaranteed; schedule is a clear authority. | Two story minds; must duplicate eligibility/encounter/finish/route rules; preemption conflicts with the encounter invariant; likely creates a second kind of “why this beat” that the inspector and tests must maintain; more code. |
| **3. Activity chooser primary** | The activity layer decides the beat's subject; the selector chooses only which storylet renders it. | Strong pacing and a clear evening shape; montage/pass is first-class. | The schedule dictates the story; actor autonomy, scenario beats and world beats become secondary; the encounter can be drowned out; current act/encounter ownership is harder to preserve. |
| **4. Event queue outside the selector, selector always renders** | A due-event queue marks what must happen; the selector chooses among the event's content; no separate page choice. | Similar to option 1 but separates the queue from the selector; clear data flow. | It is essentially option 1 with a different module boundary; the danger is that the queue starts to choose the page. Needs a strict “queue only marks obligations, selector chooses” rule. |

### Analysis

The current selector is not a simple draw. It has an ordered chain of reservations and exclusions; the open-encounter
pass alone was the source of D-366/D-368 and several regressions. A new timetable scheduler that can preempt the page
would need to know, at minimum:

- whether an encounter is open, who owns the beat, and whether a finish is pending;
- whether an act budget/finish/route reservation already owns the beat;
- whether a transition is an authored interruption (and what makes it legal);
- whether a scenario beat is a candidate or required, and whether its page would consume act budget (it must not);
- what the activity chooser has done to the clock and the live set.

If the scheduler does not know all of that, it can break the encounter. If it does know all of that, it duplicates the
selector. That is the case for one selector. The selector's own complexity is a real cost; adding reservations must be
done with the same discipline as the existing ones: named passes, exclusion reasons, ordering tests, and entries in
`NIGHT-INVARIANTS`/`ENCOUNTER-ENGINE-REFERENCE`.

The activity chooser is a special case. It **does** currently choose something: it can decide play/pass/skip/deviate
and can jump the clock. It does not choose the storylet; a play verdict makes the activity available, a pass writes a
montage, a skip records a miss, a deviate reroutes the live arena. That is a narrow occasion-resolution role, not a
second story director. It should stay narrow. The moment it can select the Storylet or force an act, it becomes option
3 and the current encounter safeguards are in its way. If the timetable needs to decide a scenario beat is due, that
decision belongs to the event model and the selector reservation, not to the activity chooser.

**Silent world events do not need the selector at all.** They happen in the world-resolution pass; they are not pages
and do not compete for the beat. Only page-bound scenario events enter selection. That separation is what keeps the
one selector from becoming a world-event dumping ground.

### Recommendation

**One selector; timetable/activity chooser remains a pre-pass with a narrow role.** Add a due-event/world-resolution
pass before selection and required-beat reservations inside the selector. The activity chooser may still
play/pass/skip/deviate and montage, but it may not select the page content, jump over a required event, or steal an
open encounter's beat. The actual page choice remains the selector; the manager's proposal rules remain the manager's.

### Impacts

- **Selector**: new ordering/reservation pass; tests for required beats, open acts, finish/route reservations, world
  beats and post-encounter. The exact position of the pass must be proven, not guessed.
- **Orchestrator**: a world-resolution pass before/after the existing clock/chooser; silent event commits must be
  journaled and not re-applied by the page. Required-beat checks must integrate with montage/skip/deferred jumps.
- **Activity chooser**: no semantic change in play/pass/skip/deviate except the guard that it cannot jump over required
  events/act ownership and that a pass/skip does not move principals. Its score can later read actor attendance (D5).
- **Agent manager**: movement candidates and authored storylets still go through the one manager/selector; a
  scenario required beat is a world reservation, not an agent proposal. This distinction needs to be explicit in the
  inspector (“why did the manager not pick this?”).
- **Invariants**: update the encounter reference/night invariants for the new ordering. The engine should not add a
  second “story mind” label to the activity chooser.

### What would change the recommendation

- If the operator wants scenario timing to be absolute—scenario beats can break open encounters—then option 2 is the
  coherent choice, but the encounter's ownership rules must be deliberately superseded and the acceptance criteria
  rewritten. That is a product decision, not a technical one.
- If the product becomes activity-centric (the evening's schedule is the story), option 3 would make sense; it is not
  consistent with the current encounter-focused design.
- If the selector complexity becomes unmanageable, a strict event-queue + rendering-selector split (option 4) may be a
  useful refactor, but the queue must not choose the page.

---

## D4 — Where does the timetable live, and how does it recur?

### The decision

Should the timetable be part of the scenario setup, a new content kind, or a runtime table? How do activity windows
repeat across days? How do scenario events repeat? How are day templates and overrides represented? How does a pinned
session stay replayable when the shape changes?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Extend ScenarioSetup; add scenario events; code-level read model (recommendation)** | Keep `activities` and add a scenario-event collection on the scenario setup. Introduce a `Timetable`/occurrence read model in code. No new catalog kind. | Uses the existing scenario asset; no new catalog seed/kind/pin; easiest to add to existing scenarios; old sessions can replay with additive fields; occurrence logic is testable in one place. | The setup payload grows; a timetable is not reusable across scenarios/variants except by duplicating it; the editor needs more than a raw JSON field; scenario-specific events and activities now sit together in a large asset. |
| **2. New Timetable content kind** | A timetable asset is a first-class catalog entry; a scenario setup references it. | Reusable across scenarios/variants; dedicated editor and validation; clear separation of cast/setup from schedule; easier to reason about one timetable. | New catalog kind, validator, seeding, content pinning and migration; scenario-specific beats need a scenario scope anyway; more moving parts for the first slice; old sessions/pins need compatibility. |
| **3. New Programme content kind** | Reintroduce the old Programme concept with slots/extras. | A strong authored schedule abstraction; can cover multiple scenarios and chapters. | The old Programme was already superseded by `ScenarioSetup.activities`; it adds a second activity vocabulary and a migration; the current chooser/arena code would need to consume it. |
| **4. Runtime occurrence table** | Store occurrences in the DB as rows, mutate them as they fire/expire. | Queryable; can index due events; easy to show an admin view. | Duplicates state derivable from clock + schedule; new persistence, migration, replay and concurrency work; session snapshots and journal already hold the plan; likely overkill now. |

### Analysis

The current `ActivityArena` is already the activity schedule. The proposed “Programme” content kind was superseded by
the scenario setup's activities, so adding a new kind is a bigger change than it looks: it would split the schedule
from the scenario and require a second set of validators/converters/seeding. The scenario setup already owns cast,
locations, opening, activities and the rest of the evening; the timetable is naturally part of that scenario. For v1,
extending the setup is the lowest-risk data model.

But the setup is already large and the current editor exposes activities as a raw JSON field. That is not enough for a
feature where authors need to say “the host calls dinner at 21:00; the game room opens at 21:30; guests leave at
01:00”. A code-level occurrence read model, plus a dedicated editor and inspector, gives the concept its own identity
without forcing a new catalog kind. I would keep the door open: if the timetable needs to be reused by multiple
scenario variants or by a long-span/open-ended schedule, a new `Timetable` kind can be introduced later using a migration,
with the occurrence read model unchanged.

**Recurrence is where the current data model is implicit.** Activity windows are authored as minute-of-day and are
read against a session clock. For a one-night party this is equivalent to a single occurrence. For a 14-day campground,
the same activity would be live every day at that minute-of-day; that may be desired (daily breakfast, daily campfire)
or wrong (a one-off summer-fair event). The design needs to be explicit:

- **Activities** are naturally recurring availability. The Party prototype's one-day minute-of-day windows are one
  configuration; the target model must allow recurrence at the declared period (day, week, month, year) or explicit
  occurrences. A day index/list or a template can restrict or override.
- **Scenario events** are naturally one-shot occurrences unless declared repeating. A party's guests arrive once; a
  daily/weekly/monthly campfire or festival is a recurring event. A scenario event should have an explicit occurrence
  rule at the scenario's declared period rather than inheriting “every day” from the clock.
- **Period templates and overrides** are discussed in `TIME-AND-OCCASIONS-DESIGN.md`. The target model must support
  week/month/year periods and recurrence as a requirement (D16 / D-627d); implementation can stage the period units,
  but the declaration must not assume a one-day/daily-only world.
- **Timezones/offsets** are not in scope: the clock is the framework's story minute; the schedule resolves against the
  timeframe's start/day. The design should not add wall-clock date logic beyond what the timeframe already owns.

**Pinned sessions and replay.** A session pins its catalog and scenario setup. Additive fields with “absent means no
scenario events” are safe for old sessions; new required fields must fail loudly for new data, not silently default. If
the timetable becomes a new content kind, old sessions have no such kind; that compatibility is a reason to prefer the
setup extension for v1. The pack's existing activity field is already in the pinned setup; keeping it avoids a
dual-read.

**Runtime occurrence state** should not become a new table. The protocol already has state snapshots and plan/journal
records. Occurrence state can be derived from the schedule + clock + committed event facts/plan. The one thing that
must be stored is the decision (fired/expired/blocked) and the reasons, and that belongs in the plan/journal. If the UI
needs a queryable view, it can build it from those records; a materialized table can come later if profiling demands.

### Recommendation

**Extend `ScenarioSetup` for v1; keep activities at the scenario level; add a scenario-event collection; introduce a
code-level Timetable/occurrence read model.** The model must support scenario-declared periods and recurrence at
day/week/month/year scale (D16); the Party's one-day daily windows are the prototype, not the schema's only shape.
Treat scenario events as one-shot unless they declare recurrence. Do not create a new catalog kind yet. Revisit a
separate `Timetable` asset if reuse or editing pressure proves the need; the read model should be designed so that move
is possible later.

### Impacts

- **Data**: `ScenarioSetup` gains a scenario-event list and optional recurrence/day fields; `ActivityArena` gains
  stable ids/occurrence metadata if the ruling requires it. Validator must reject unknown places/roles/storylets,
  invalid windows, duplicate ids, bad day indexes and missing required data. Old payloads without the new fields remain
  valid for old sessions.
- **Editor**: the raw JSON activities field is not enough. A dedicated timetable/event editor and validation are part
  of the feature, not a later polish.
- **Content**: the Party's activities remain; the Campground gets a day template/activities and scenario events.
  Scenario-scoped Storylets are already possible; decide per event whether they are scheduled events or remain
  clock-precondition Storylets.
- **Migration/conversion**: content edits are in `content/drama`; do not edit migration converters unless the
  operator explicitly asks. The pack needs a manifest/seed check. Adding a field to ScenarioSetup is not a converter
  change.
- **Replay**: additive fields; old pins; occurrence state from journal; no new table. The tests must include an old
  session shape and a multi-day shape.
- **UI/inspector**: show live windows, due/pending events, fired/expired/blocked state and the day view.
- **Performance**: a read model over a small schedule is trivial; avoid recomputing full occurrence sets on every
  selector candidate if it becomes hot. Cache per step, not globally.

### What would change the recommendation

- If the timetable is meant to be shared across scenario variants or standalone authoring is important, option 2
  becomes attractive; it costs a catalog kind and a migration but buys reuse and a cleaner asset boundary.
- If the open-ended life needs a queryable, mutating schedule with external editing, option 4 might be warranted;
  the current snapshot/journal architecture suggests deferring it.
- If daily recurrence is wrong for most activities, change the default rather than special-casing each caller; the
  current implicit “every day” must be acknowledged either way.

---

## D5 — What does an activity mean for attendance?

### The decision

Is an activity just an opportunity, or does its expected-role list put people there? What is the relationship between
activity participation and physical location? How do join/leave, expected roles, background guests and activity
windows interact?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Opportunity, with actor choice (recommendation)** | An activity is a window/place/opportunity. Expected roles are intent/utility for the chooser and actor policy, not a command. Actors choose to join/stay/leave. A scenario event may populate background guests. | Preserves principal autonomy and page-first movement; expected roles still inform the model; background can be handled cheaply; participant state can be explicit. | Needs a participant relation and actor options; chooser must distinguish expected from actual; more model than the current boolean. |
| **2. Auto-populate expected roles** | The activity places its expected roles at its location (or participants) when it opens. | Very simple scheduling; the timetable actually “moves actors”; easy to guarantee a scene. | Teleports principals without a page; conflicts with the guards; makes actor state irrelevant; makes activities a second scene scheduler; background/principal distinction is lost. This is the “timetable is a teleporter” failure. |
| **3. Activity as an obligation/scene** | The activity itself forces a beat/presence; expected roles must attend; pass/skip only if no one is there. | Strong evening structure; the timetable feels alive. | The activity becomes a story director; the encounter can be displaced; actors are not autonomous; a pass/skip becomes contradictory. |
| **4. Pure montage opportunity** | Activities are only a clock/score device; no participation model; join facts are decorative. | Almost no new model; preserves current behavior. | Cannot answer “who is at cards?”, cannot support actor choice or scenario beats, cannot validate expected roles; the request's actor movement/attendance isn't met. |

### Analysis

Today an `ActivityArena` is read at a minute, and the chooser scores the due one. An arena beat can use the arena to
move its bound roles. `joined-activity`/`left-activity` facts are written by content beats, using the activity name in
words. This is an **availability-plus-decoration** model: the activity does not own a participant list, and expected
roles are used by the chooser but are not a guaranteed attendance relation. That is closer to option 1 than option 2,
but it lacks an explicit relation.

The reasons not to auto-populate are structural:

- Moving a principal to an activity's place is a location change. Under a page-first/no-silent-principal rule, that
  would need a page beat or an explicit skip; an activity opening at 21:30 cannot just move the wife because the
  schedule expects her. It would bypass the very movement guards that exist to prevent teleports.
- Expected roles are a property of the authored activity (“this is a social context for the husband/other/guests”),
  not evidence that those people want to be there. Using it as a command makes personality/state irrelevant.
- A pass/skip should not teleport; if the activity's expected roles were auto-placed, a skip would need to teleport them
  out, which is worse.
- The activity chooser's score uses co-presence and expected roles. It can still use expected roles as a measure of how
  well the occasion fits the people; it should not treat them as attendance.

The alternative is a small, explicit participation relation:

- **Join** means the actor participates in this activity. If they are not at its place, joining is a movement. A
  principal's statement of joining is a page action, unless an explicit scenario/skip says otherwise.
- **Leave** means participation ends. It does not imply moving; the actor can remain in the room, join another
  activity, or move.
- **Activity window closes** ends availability/participation; it does not move anyone. Expected roles are not a
  presence instruction.
- **Attendance** should use stable activity ids in state/facts. The current word-named `joined-activity` can remain a
  display/prose fact, but it is not a reliable participation key. This is a data correction, not just a naming issue.

The activity chooser's role then becomes clearer: it decides whether the occasion gets a real scene, passes in a
sentence, is skipped or deviates. It reads attendance/expected roles/state to score, but it cannot move actors and
cannot choose the storylet. That is consistent with D3.

**Background vs principal.** The current cast has a `Principal` flag. The simplest v1 is to let principals choose;
background cast can be populated by scenario events (guests arrive/leave) and need not have full actor options. That
is not “no autonomy”; it is a deliberate scope boundary. If background actors later need their own decisions, the
same option model can extend; it should not be baked into the activity definition now.

### Recommendation

**An activity is an opportunity, not an attendance command.** Expected roles are expectations and scoring inputs.
Principals choose join/stay/leave; joining implies moving to the place, leaving does not imply moving, and closing does
not move. Background cast may be populated by scenario events. Add an explicit participant relation with stable
activity ids; keep `joined-activity` as a readable/display fact only if the old content needs it, not as the identity
of attendance.

### Impacts

- **State/facts**: a stable participation relation (fact or derived state) and stable activity ids; decide whether
  join/leave writes facts or only plan/state. The relation must be discoverable by content preconditions and the
  chooser without ambiguity.
- **Existing facts**: `joined-activity`/`left-activity` currently take a word. Changing them to ids can break old content
  and old sessions; a new fact type or an additive id argument needs an explicit migration/compat plan. This is a
  good example of why old-session replay matters before editing.
- **Activity chooser**: its opportunity scoring should read actual participants/expected roles in a defined way. It
  still cannot move actors.
- **Arena beats**: their `arena` field currently moves bound roles; with participation separate, an arena beat's arrival
  is a page movement for that beat, not an automatic consequence of the activity being live. The activity/participation
  layer should not conflate the two.
- **Content**: Party activities remain; the actor movement beats must be replaced by actor-initiated movement or
  generated options; expected role content remains useful for scenario/actor policy.
- **Tests**: join/leave/close semantics, no auto-teleport, principal vs background, expected roles not attendance,
  pass/skip no relocation, stable ids, old-session replay.

### What would change the recommendation

- If the product goal is a **scripted evening** rather than actor autonomy, option 2/3 would be simpler and could
  produce reliable scenes. That would deliberately trade character causality and page-first movement for schedule
  authority; the current design direction does not suggest that trade.
- If “expected roles” are redefined to mean “these actors are contractually/obligatorily present”, option 2 becomes a
  semantic model rather than a shortcut. It still needs a page/skip rule for principal movement.
- If background autonomy is not needed, a simpler “world events fill guests; no participation model” could handle
  v1; but the request's actor movement/attendance model would remain unsolved.

---

## D6 — What is actor autonomy, and how is a movement generated?

### The decision

Does an actor choose movement from authored Storylets, from generated options, or from a full world simulation? What
are the actor's options, what utility chooses among them, and what does the engine record? What is the relationship
between movement and the existing character manager?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Authored movement Storylets selected by the actor manager** | The scenario/global content authors `wife.goes-to-cards`, `husband.chooses-garden`, etc., with actor initiators, state preconditions and target/arena. The existing manager proposes them; the selector picks one. | Reuses the existing Storylet/eligibility/manager/contract machinery; author controls prose and nuance; no new action system; easier first slice. | Content volume grows per actor × activity × scenario; targets are hardcoded; generic movement across scenarios is hard; the actor's choice is limited to authored options; world-movement beats currently are world-initiated, not this; generic movement may be impossible without new content. |
| **2. Generated actor movement options with a generic movement beat** | Actor policy builds options from live activities/places/actors, scores them, picks one, and the engine renders a generic movement beat/contract. | Genuine actor autonomy; scales with activities/cast; activities/timetable become data; avoids content multiplication; can support generic and scenario beats. | New action/option/contract layer; generic prose can feel mechanical; must preserve authorial voice and knowledge/consent gates; requires more engine work and policy testing; generic movement may be hard to make specific without authored overlays. |
| **3. Full world simulation for principals** | A world tick moves principals according to policy; pages narrate whatever happened. | Rich autonomous life; multi-day/open-ended casting works without page-per-move. | Conflicts with page-first principal continuity; hidden moves; a second presence/decision truth; encounter protection harder; large scope. Not recommended for principals without a deliberate mode change. |
| **4. Hybrid: generated options for decisions, authored beats for pages** | Actor policy generates/maintains options and chooses; a scenario-specific or generic beat renders the page. Authored beats override/compose. | Autonomy and scale plus authored voice; scenario beats can spotlight meaningful moves; the movement record is independent of the prose form. | Must define the interface between generated intent and authored beat; more design work than 1 or 2 alone; risk of two ways to represent the same movement. |
| **5. Hand-scripted schedule movement** | Timetable moves actors as authored social facts. | Makes dinner/game-room times concrete. | Not actor autonomy; it's option 2 of D5; silent principal moves unless page-first, which makes it a scenario beat. |

### Analysis

The current engine's actor autonomy is **authored choice**: `AgentDirector` forms proposals from Storylets with an
initiator role, and the manager picks one based on actor dimensions. That is real character causality within the
content catalogue, but the catalogue is the ceiling. The `world.movement.*` beats are not part of that actor choice
today: they are world-initiated, selected from the world lane, and often only write facts about joining activities.
If the goal is “actors are autonomous, making their own decisions”, the first correction is to let actors choose these
movements, not just let the world schedule them.

Option 1 is the smallest change: make movement Storylets actor-initiated and give the manager an option to select
them. It preserves content control and the existing selector/manager. It does not scale to a general model, because
every actor/activity/place combination is content. It also does not solve the generic activities/timetable model: if a
new activity is added, there is no movement storylet unless it is authored. That is a real limitation for a system
whose point is authored activities and scenario events.

Option 2 is the design target if the activities/timetable are the general model. The actor policy would enumerate
options:

- **Stay** — continue what they are doing; a real choice and often the most likely.
- **Join an activity** — a live activity at a reachable place; join includes being there and participating.
- **Leave an activity** — end participation; location is a separate outcome.
- **Move to a place** — for a reason (air, privacy, avoidance, a goal); not every place is a plausible option.
- **Seek/follow an actor** — stage the movement to another actor's current place; target stability is a design issue
  (D10).
- **Character storylet actions** — approach, display, route, act, etc.; these remain the content system for intentional,
  social and sexual actions.
- **Withdraw / leave the stage** — only through authored exit rules.

The utility should reuse the existing actor dimensions, relationships, needs, drives and activity draw; it should not
invent a second psychology. It must only use what the character knows under the existing knowledge/belief model, and
it must be seeded
and deterministic. The actor's chosen movement should be a candidate in the same scheduler, and its rationale should be
journaled (options, scores, chosen move, tiebreak). That makes the night explainable and replayable.

The most important distinction is **movement as a decision versus movement as a page**. Actor autonomy does not require
a full simulation that moves principals silently. The hybrid (option 4) can choose movement in the world/policy layer
and still require a page beat to render a principal's move. The page beat can be authored (scenario-specific) or generic
(movement family). This preserves both the actor's choice and the reader's continuity. Option 2's generic movement
renderer is an implementation of that hybrid; option 4 is the design boundary.

Option 3 (full simulation for principals) should be rejected for v1. It would solve the page-cost problem by giving up
the page-first guarantee, which D7 treats as a hard constraint. It may be a separate “life simulation” mode later if
the operator wants an open-ended game where pages are summaries; it should be a deliberate mode with its own
knowledge/visibility rules, not a hidden consequence of actor policy.

**Background autonomy.** The current cast has background guests with names and roles. Giving all background agents the
same full option model is expensive and not necessary for a party/campground. Background can be driven by scenario
events and simple world policies; principals (wife, husband, other men) get the autonomous options. This is a scope
boundary, not an engine branch on scenario identity.

### Recommendation

**Target: hybrid — actor policy generates options and chooses; an authored or generic page beat renders meaningful
movement; background cast is world-managed.** Start with authored actor-initiated movement for a small slice if that
reduces the initial risk, but design the movement record and option model so the generated path can replace it. Do not
make principals fully silent-simulation in v1. Do not add a second desire model; reuse the existing actor dimensions
and policy vocabulary.

### Impacts

- **Agent policy/director**: depending on the chosen path, movement Storylets become actor-initiated (option 1), or a
  new option/movement candidate type enters the manager (option 2/4). The manager's proposal rules, urgency scheduler
  and round semantics apply. A movement cannot steal an open act (D3/D7).
- **Selector/planner/contracts**: a generated movement needs a page/contract and a plan representation. A generic
  movement contract/beat family is new content/engine work; an authored beat can reuse existing Storylet machinery. The
  inspector must show the actor's choice and the movement's cause.
- **Content**: option 1 multiplies scenario content; option 2 reduces it but needs generic movement prose. In either
  case, the current Party `world.movement.*` beats need to be reconsidered; they are world-initiated and have Party
  names.
- **Determinism/replay**: policy options/scores/seed/tiebreak must be in the plan. The same state/seed should produce
  the same move; a changed policy version must be visible. (Existing actor manager already journals proposals; reuse
  that shape.)
- **Knowledge/consent**: movement to a place/actor creates co-presence, not contact/consent or a scene; the existing
  gates must still run. The actor's option utility must not read hidden knowledge.
- **Performance**: generated options over activities/places/actors are small for a party; for a 14-day/large cast they
  need sensible bounds and caching. Do not generate a Cartesian product of every actor × every place × every target
  every beat if avoidable.
- **Tests**: option generation, utility/tiebreak, actor choice vs authored choice, no silent principals, no open-act
  theft, no consent creation, same seed replay, different state yields different choice.

### What would change the recommendation

- If the content team wants complete prose control and the number of activities is small, option 1 is a valid
  destination, not just a first slice. The cost is content volume, not architecture.
- If the product becomes a life simulation where pages are summaries, option 3 may be chosen deliberately; it needs a
  new page/world/knowledge contract and should not be presented as the same mode.
- If generic movement prose proves too weak for quality, keep generated options for the decision/state and require
  authored scenario beats for publishing the movement. That is a stronger hybrid, not a reason to abandon autonomy.

---

## D7 — When may a principal's location change, and who may change it?

### The decision

Must a principal's move be on the page? May the timetable move a principal? May a scenario beat move a principal? May
an activity? May prose? What is the authority of each? What is the difference between Page, Summary and Background
movement?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Page-first principals; background silent (recommendation)** | A principal moves only through a rendered beat (including an authored scenario beat) or an explicit skip/montage summary. Background cast may move at a world boundary. A scenario can move a principal only through a page/skip; no silent principal movement. | Strong continuity; the reader sees principal transitions; the page/knowledge model holds; encounter protection is easier. | More pages; principal movement has to be scheduled as content; the engine can't evolve principals off-page; skip/background rules are more complex. |
| **2. Page-first only when they are in the current scene** | A principal not staged in the current scene may move off-page; when re-entering, the movement is recorded/reflected. | Fewer pages; supports a larger cast living off-page; keeps the current scene stable. | Two classes of principal; an actor can return changed with no page; knowledge/replay/inspector more complex; “page-first” becomes a weaker guarantee; the scenario's current page may be affected by an off-page move (e.g. someone enters later). |
| **3. Timetable may move principals silently** | Scenario events/activities can change any actor's location without a page. | Maximum schedule power; simple background simulation. | Hidden teleports; bypasses the guards; likely contradicts the page/knowledge model; the actor's agency is lost. This is the central failure to avoid. |
| **4. All movement must be on the page** | Even background guests require a page to move. | Strongest page continuity. | A page per guest departure/arrival; the world can't thin out without spending beats; a party becomes a sequence of door pages; likely unacceptable pacing. |
| **5. Prose can move principals** | The writer's extraction moves a principal if the page says so. | Natural prose freedom; no separate plan required. | Current guards exist precisely because prose moves can break the scene/continuity; this would undo the D-331/D-338/D-621 protections. | 

### Analysis

The current code already enforces that prose movement may not walk a principal out of the staged place or return past an
authored move. That is a hard-won continuity guarantee. A new timetable layer should not be a loophole around it.

The main choices are about **which authority can make a principal move**:

- **Actor decision**: the actor chooses an activity/place; under page-first, the chosen movement is a page beat. It is
  the actor's own authority.
- **Scenario page**: “the party goes through to dinner” is a social fact. A scenario can author that as a required
  scenario beat and move the named principals; the page shows the compliance. This is an authored social movement, not
  the actor's private decision. It should not be silent.
- **Scenario skip**: “the next morning they are at the trailer” is a summary skip; the move is explicit in the skip,
  not inferred by a montage. It is allowed if the skip author declares it.
- **Storylet effect**: `move`, `move_to`, `withdraw`, relocation/arena are page-bound effects with an existing authority.
- **Activity**: should not move a principal. If an activity's people are elsewhere, the chooser can pass/skip/deviate;
  the arena beat's arrival is a page movement, not an automatic attendance.
- **Background cast**: a scenario event may move guests/background at the world boundary; they are not principals. This
  is the necessary compromise that prevents a page per guest.
- **Prose extraction**: stays subordinate to the plan; it may confirm a planned movement or move background when the
  guards allow, but it cannot override an authored move or move a principal out of the staged place.
- **Operator**: explicit edits are allowed but must be journaled and ideally treated as skip/operator authority.

**Why page-first matters.** The page is what the reader sees and what the verifier checks. If a principal is silently
moved, the next page may describe them in a new room without a narrated transition, and the character/cast model's
knowledge may have changed without a fact. The existing guards are not paranoia; they came from real sessions where
prose walked the pair into a room. The schedule is an even more powerful mover because it can act before the prose; it
needs a correspondingly clear rule.

**Why not all movement on the page?** Background guests are the obvious exception. A party needs guests to arrive/leave
and the room to thin; giving every guest a page beat is expensive and turns the evening into a door queue. The principal/
background distinction is already in the cast (`CastMember.Principal`); use it. Background moves can be silent but must
still be recorded and must not leak into character knowledge. If a background move changes the current scene's cast,
cover, witnesses or opportunities, it is no longer “background” for that scene; it should be a page/interruption or be
deferred. That is the important exception to the exception.

**Scenario beats moving principals.** This is the part that can be misread as contradicting autonomy. Distinguish:
- “Dinner is called” can be a silent activity/world event, with the actors choosing to go (actor authority).
- “The host moves the party through to the dining room” is an authored social fact; it can be a scenario beat that
  moves the principals (scenario authority) and shows their response.
- A scenario may move principals only through a page/skip; it cannot silently take them out of the encounter or a room.
- If the scenario beat is required, it waits for encounter ownership and may block; it does not preempt.

### Recommendation

**Page-first for principals; background may move silently.** Allow exactly these principal authorities: actor page
movement, authored scenario beat page movement, storylet/relocation/arena page movement, explicit skip/operator
summary. Do not allow the timetable/activity layer to silently move a principal; do not let prose override the plan;
do not let a scenario event silently move a principal. A background move must be recorded and must not alter an open
scene's cast/cover/witnesses; if it would, it becomes a page/interruption or waits.

### Impacts

- **Guards/verification**: the existing guards should be generalized around the movement record/authority rather than
  path checks. A page-first principal move must be allowed when the plan declares it; a silent/schedule move must be
  rejected or recorded as not allowed by construction. New tests for scenario page moves and background moves.
- **Knowledge**: a background move's true location is engine state; it must not create a public fact or leak into a
  character's knowledge. A page movement's knowledge is handled by existing evidence/extraction/facts. Hiding vs
  off-stage remains distinct.
- **Encounter/scene**: no principal silent move while an encounter is open. If a principal leaves/enters during an open
  scene, that is an authored exit/interruption; the movement record must not let a world tick bypass it. Any background
  change to the scene's cast/cover/visible occupancy must be page-bound or deferred.
- **Content**: scenario authors need a way to mark group movements (dinner, party through) as page beats; background
  guests can be moved by events. Activity expected roles must not auto-move principals.
- **Inspector**: show authority, visibility, page/skip/background, origin, destination and whether the movement was
  allowed/denied. The operator needs to answer “why is he in the garden?” without reading three subsystems.
- **Performance**: background moves in a world tick are cheap; page moves cost a page. This is a feature, not an
  accident.

### What would change the recommendation

- If the product becomes an **open-ended life sim**, option 2 (off-page principal movement when not in the current
  scene) might be worth the extra knowledge/recap system. It should be an explicit mode; the server can't infer it per
  beat without making page-first unreliable.
- If the operator wants the timetable to **force** principal movement silently, option 3 is the only coherent version of
  that; it is a direct trade of page truth/actor causality for schedule authority and would require changing the intent.
- If no background cast ever moves silently, option 4 would be simpler but expensive. The party/campground casts make it
  unattractive.

---

## D8 — How is a movement recorded?

### The decision

Is a movement a state-only fact, a plan/journal record, a fact, or both? What fields are needed? How are replay,
knowledge, inspector and old sessions handled?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Plan/journal record first; facts on demand (recommendation)** | The plan/journal has a movement record (actor, origin, destination, cause, authority, visibility, clock/step, status/reason). A fact is written only when content/knowledge needs it. State holds the current location. | One audit path; fits the existing plan/journal/replay; avoids fact spam; can carry authority/visibility that facts don't; background moves need not become public facts. | Inspector/report readers need to read plan data, not only facts; tests must cover both; if content needs a query, the author must know to demand a fact. |
| **2. Plan/journal + a fact for every movement** | Every movement is both a plan record and an engine fact. | Strong queryability; knowledge integration is uniform; content can read “who moved” directly. | Fact volume; risk of leaking hidden/background movement through channels; duplicate truth; movement facts may be extracted/committed and need reconciling with engine moves; performance. |
| **3. Facts only** | Movement is only a fact; state location is derived from the newest fact or changed by effect. | Fits a fact-driven engine; content can query. | No single plan authority/visibility record; replay must recompute state from facts; hidden/off-stage/authority semantics are hard; double-extraction risks; the movement decision itself (actor policy) still needs a record. |
| **4. State only** | The location field is the truth; no record. | Simplest; current-ish. | No audit, no cause, no visibility, no actor decision; cannot explain why an actor is where they are; silent/background moves are invisible; replay/debugging suffers. Not enough for this feature. |

### Analysis

The current engine has a real location truth in state and some plan records (ArrivedAgentIds, relocation steps), plus
prose `moved` facts. That is not “state only”, but it is not a complete movement concept either. The missing pieces are
cause, origin, authority and visibility, and a first-class record for silent/off-page world changes.

Plan/journal first is a natural fit because:
- the engine already records the beat, scene, arrivals, arenas, decisions, checks and effects in the plan;
- replay reads the plan and reconstructs the step;
- the inspector/transcript can read the same data;
- authority/visibility are plan-level facts about the decision, not in-world observables.

Facts are still important, but they serve different consumers: content preconditions (e.g. “the guests have left” or
“the wife joined the terrace”), knowledge/observability and public/private/covert channels. Writing a fact for **every**
movement would conflate audit with perception. A silent background guest leaving should not automatically create a
public fact; the event's own visibility/channel decides what characters can know. Conversely, a content precondition
that needs to know a background state may require an explicit fact; the event author should request it. This is a
“facts on demand” model, not “facts never”.

The movement record's fields should make the cause and authority explicit:

- actor, origin, destination (null = off-stage), cause, source (activity/event/storylet/step/operator), authority,
  visibility, clock/step, status, reason.
- If actor policy chose it: options, chosen option, utility, tiebreak/policy version.
- For a page movement: the plan/beat that rendered it, the arrival list, the movement's place relative to scene.
- For a silent event: the occurrence that fired it, and whether it was background/skip.
- Whether the movement was allowed/denied, and if denied, the named reason.

No new DB table: the plan/journal and state snapshots are the storage. Occurrence state/movement audit can be read from
the journal. If an admin/query view needs a materialized table, it can be derived later; adding persistence now would
duplicate replayable data.

**Old sessions.** Pinned sessions must replay their old data. New plan fields should be additive/optional; old plans
have no movement records and are read through the existing effect paths. The new engine can use records when present.
The facts' old word-name activity values must remain readable; do not silently reinterpret them as ids. If a fact schema
changes, a compatibility path and tests are needed. This is a migration cost that D4/D5 must own.

### Recommendation

**Plan/journal first, with movement records carrying cause/authority/visibility; facts on demand for content and
knowledge; state remains the single current-location truth.** No new database table in v1. A movement record is the
audit/cause of a change, not a second location field. If a content reader needs a fact, the event/storylet should write
it explicitly with the correct channel/observability.

### Impacts

- **Plan/journal serialization**: additive movement records; old plans without them; replay/transcript/inspector readers.
- **State committer**: apply moves and record the cause/authority; silent events use the same commit path where possible.
- **Facts**: decide which events write facts, with what channel; background moves no public fact by default; explicit
  fact types for scenario events if content needs them.
- **Inspector**: show movements and their causes; high value for the operator and for debugging “why is he here”.
- **Tests**: record fields, no double movement, replay, old-session shaping, hidden movement not leaked, explicit fact
  opt-in.
- **Performance**: plan records are small; avoid a fact per movement unless needed.

### What would change the recommendation

- If content authors want to write preconditions over arbitrary movement history, a richer fact model becomes more
  important; that is an authoring requirement, not a reason for every move to be a fact.
- If the engine later needs a queryable movement history outside replay/inspector, a materialized journal projection may
  be warranted; it should still derive from the journal, not become a second truth.
- If the plan/journal is not the source of truth in some alternate architecture (e.g. separate world server), the record
  location would move; that is a different architecture.

---

## D9 — When do scenario events fire relative to the beat, montage, skip and day boundary?

### The decision

Does a due event fire before/after a rendered beat? What happens when a beat spans its due time? Can a montage/pass,
deferred skip, night skip or explicit time skip jump over it? What happens to silent events inside the jump? What
happens with a required event and an open encounter?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Resolve at beat boundaries in due order (recommendation)** | Clock advances; silent due events apply; page-bound due events become pending/candidates; required beats clamp/refuse jumps when needed; the selector chooses one page. An event is not interleaved inside a rendered page. | Page atomicity; deterministic ordering; aligns with the current engine's step/plan/replay model; easy to serialize a night. | Events can occur slightly later than their exact minute (after the current page); a required beat can be blocked by an encounter; jump-clamping rules are subtle. |
| **2. Interleave events inside the page** | A beat's scene can be interrupted at the event minute; the page may be split/written around it. | Events happen at exact times; more “real-time” feeling. | Breaks page atomicity/contracts; verification/continuity much harder; a single page may need multiple scenes; likely a large redesign. |
| **3. Events fire only if selected as the next beat** | Due events are candidates; nothing happens off-page; no world tick. | No hidden changes; simplest relative to current storylet flow. | No background life; silent events impossible; required events are just storylets; activities/timetable cannot create due obligations without a page; misses the design goal. |
| **4. Pause the clock for required events/open scenes** | Time waits until a required beat can play; stops during encounters. | Events never late/blocked. | Deadlocks/pauses; drift/clock semantics break; an encounter could freeze time indefinitely; unacceptable. |

### Analysis

The current engine advances the clock at the start of a step (from a draw/montage/skip) and then selects/plays a beat.
The page spans its duration. A due event at an intermediate minute has no natural home inside the page; the page has one
contract and one scene. The least disruptive model is to resolve at the boundary after that page, in due order. This
also matches the current activity semantics: the chooser reads the live arena at the beat's `clockEnd`, not mid-beat.

**Silent events versus pages.** Silent events can apply at the boundary without needing a page. Page-bound events are
different: a required beat cannot be silently applied; it must be selected. Before the selector runs, the engine can
know that a required beat is pending. The activity chooser may not pass/montage over it. If the required beat is blocked
by an open encounter, it waits; the clock can continue for silent events, but the required beat remains pending until
selected or its window expires. This is the key to avoiding both a lost required beat and a deadlock.

**Jumps.** A pass/montage can jump to an activity's end; a deferred appointment skip can jump to an appointment; a
night skip can jump to the next day; an explicit skip can jump hours. For each:

- A **jump that would cross a pending required beat** should not silently hide it. The clean v1 rule is to **clamp the
  jump at the required beat's due time**, surface it as pending, and let selection handle it. If the jump is an
  activity pass, the activity may be paused at that minute (or the pass refused) until the required beat is handled.
- If the required beat cannot play (e.g. an encounter is open), the jump still should not silently cross its window;
  either the jump waits/refuses or the required beat becomes blocked at expiry. A night skip during an open encounter
  is a case where pausing the clock is impossible; the event may have to be blocked rather than late. This is a
  product choice and should be tested.
- **Silent events inside a permitted jump** must be applied in due order, including any day boundary, before the next
  page. They should not be lost because the clock jumped.
- **The world can be ahead of the pending required beat** for silent events, but the page cannot show a required
  event's effects until its page commits. The occurrence state must keep that distinction.

**Open encounter and silent world events.** A silent world event that changes a background actor outside the scene is
fine. A silent event that changes the open scene's cast/cover/visible occupancy (a guest entering/leaving the room, an
activity opening with people entering, an event moving a principal) is not “background” for that scene and must be a
page/interruption or wait. Otherwise the scene's frame/contract/evaluation can change under the page. The world tick
must inspect whether a silent event touches the active scene; this is a new check, but it follows from page truth.

**Day boundary.** A night skip crossing a day boundary may change activities/scenario events for the new day. The
occurrence model needs day resolution; silent events during the skip apply in due order. The existing day-cycle
close/open facts should remain the boundary record. The current `ArenaSchedule` uses minute-of-day only; this is where
D4's recurrence model meets the clock.

### Recommendation

**Boundary resolution, in due order.** Apply silent events at the beat boundary; make page-bound required events
pending and let the one selector handle them. Never interleave events inside a rendered page. Block or clamp
montage/skip/deferred jumps that would cross a required beat; apply silent events inside an allowed jump in due order.
Do not silently apply a required beat or let a silent event change an open scene's cast/cover/visible occupancy. For
open encounters, required beats wait and block at expiry; do not pause the clock.

### Impacts

- **Orchestrator**: world-resolution pass; pending queue; jump clamping; day-boundary order; integration with
  deferred appointments and night skip.
- **Selector/activity chooser**: required beats must be visible to the chooser as a reason it cannot montage/jump;
  ordering tests.
- **Occurrence state**: due/pending/fired/blocked/expired; due ordering; no double fire; an event that is due but
  waiting for a page remains pending.
- **Page/scene**: an open scene's frame/cast/cover must not change silently; a check on the world tick's effects.
- **Tests**: event at due time; events spanning a beat; montage/skip; day skip; appointment skip; open encounter;
  silent events in order; no double fire; no required beat hidden.
- **Determinism/replay**: the plan/journal must record the order and outcomes; replay cannot re-resolve a different
  order.
- **Performance**: small; the schedule is small. The main cost is correctness of ordering.

### What would change the recommendation

- If the product wants a true real-time simulation where events interrupt pages mid-scene, option 2 or a much more
  complex time model would be needed; it is not compatible with the current one-contract page.
- If events should only ever be pages and never silent/background, option 3 is much simpler but fails the background
  world and timetable goals.
- If required beats may preempt, options 1/2/3 all change; that is a product decision to supersede encounter ownership.

---

## D10 — What constraints apply to movement?

### The decision

Must generated movement follow adjacency? Is there an in-transit state? How are simultaneous movements resolved? What
does `move_to` mean when the target moves? How much world geography is needed for v1?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Atomic, reachable, deterministic, no in-transit (recommendation)** | Generated options target declared, reachable places/activities; movement lands at the beat boundary; no traveller state; background moves resolve in a deterministic order; `move_to` another actor is a staged/resolved action, not a simultaneous tick target. | Fits page/beat atomicity; uses the existing adjacency map; avoids a second presence state; predictable replay; enough for the party/campground. | No travel time while events happen; a person can be “in the garden” at the boundary without being shown en route (the page may stage the walk); no simultaneous chases; large maps need route design. |
| **2. Any declared place, no adjacency** | Generated options can target any declared place regardless of adjacency. | Simpler option generation; no path failure. | Movement can jump arbitrarily; travel time/geography meaningless; harder to write a walking scene; not aligned with the existing `LocationDefinition.Adjacent` graph. |
| **3. In-transit state** | Actors have an origin/destination/arrival minute and are neither fully here nor there until arrival. | More realistic; supports long journeys while other events occur. | Second presence state; scenes/knowledge/encounter/attendance all need to handle “in transit”; more clock/order complexity; probably out of scope for the party. |
| **4. Simultaneous movement resolution** | All world-tick moves resolve simultaneously; targets evaluated before or after depending on rule; chases allowed. | Handles everyone moving at once more realistically. | Nondeterminism/order ambiguity; `move_to` a moving target needs a rule; harder replay; risk of teleport-like chains; not needed for v1. |
| **5. Explicit travel beats only** | Movement happens only through authored relocation/route beats; no generated travel. | Full narrative control; no in-transit. | No actor autonomy for movement; content-heavy; cannot generalize activities. |

### Analysis

The current world has an adjacency graph (`LocationDefinition.Adjacent`) and path/BFS utilities. It is used for
relocation ranking and for some withdraw/route choices, but a declared `move` effect is generally a direct location
set; the page can stage a walk. That is fine for authored effects: an authored relocation is a narrative movement, not
a physical simulation. For generated actor choices, using reachable places is a reasonable default; it prevents an
actor from deciding to go to a disconnected place without a route, and it uses the geography the scenario authored.

In-transit is tempting for a multi-day/open-ended simulation but expensive. It creates a second presence truth:
- Scenes need to know who is “here” vs “on the way”;
- Knowledge/presence would need a “not yet arrived” state;
- Encounters/activities might start while someone is mid-walk;
- The current engine's location is a single field; adding in-transit is a much bigger change than a field.
For the first slice (party/campground), atomic movements at beat boundaries are sufficient; the walk can be shown on
the page, and the clock's beat duration is the travel time at narrative resolution. In-transit can be a separate later
design if an open-world scenario needs it.

`move_to(actor)` is different from moving to a place. Today it resolves the target's current location and commits a
move to it. If both actors move in the same world tick, the result depends on evaluation order. The simplest rule is:
**world-tick background movements target stable places/activities; `move_to` another actor is an authored/staged page
action with a known target at selection time.** That avoids simultaneous chases and makes the page show the following.
If simultaneous following is desired later, it needs an explicit resolution rule and tests.

**Reachability for generated options.** Use `LocationMap` to find reachable places/activities; if no path, don't offer
the option. For authored moves, preserve the existing semantics (an authored relocation can walk the route in one beat).
Allowed movement to an undeclared place is a named failure, not an inference. This is consistent with the no-fallback
rule.

### Recommendation

**Atomic, reachable, deterministic, no in-transit in v1.** Generated choices only target reachable declared
places/activities; authored relocations/effects keep their semantics; background moves resolve in a deterministic
order; `move_to` stays a staged/page action; no simultaneous chase resolution. Treat in-transit as a separate future
design if an open-world mode needs it.

### Impacts

- **LocationMap/options**: use paths/reachability for generated options; don't change authored relocation semantics.
- **Actor policy**: option generation filters unreachable targets; fewer options; deterministic order.
- **Clock/orchestrator**: atomic movements at boundaries; no new in-transit state; a page movement can still stage a
  walk across a route.
- **Movement records**: origin/destination; reason if a target was unreachable (option not offered) or denied.
- **Content**: scenario/activity locations must be reachable from actors' starts for generated options; authored
  relocation can still take a route.
- **Tests**: reachable/unreachable, background order, `move_to` staged, no simultaneous target.
- **Future**: if in-transit is added, it needs a new presence state, knowledge rules, scene/encounter integration; do
  not smuggle it in as a hidden actor property.

### What would change the recommendation

- If the open-ended life is a primary product, in-transit may be worth designing now; it is a much larger cross-cutting
  change and should be its own plan.
- If maps are intentionally abstract (rooms not physically connected), requiring reachability may be wrong; the
  adjacency data would need to be treated as a narrative hint, not a constraint. The current code has adjacency data, so
  using it is reasonable for options.
- If multiple actors must move simultaneously in a world tick, the order rule needs to be specified and tested; don't
  leave it to dictionary iteration.

---

## D11 — What happens to the existing world-beat lane, and how do principals and background differ?

### The decision

Are world beats still the generic background lane? What happens to the Party-specific `world.movement.*` / world
beats? Should background agents be autonomous like principals or managed by events? How do scenario beats fit into the
post-encounter regular-life window?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Clean up the world-beat lane (recommendation)** | Global world beats become generic ambient/background pages. Scenario-specific movement moves to scenario beats/actor options. Actor movement is generated/authored actor action; background cast is shaped by scenario events. Principal/background distinction is explicit. | Restores scenario genericity; world beats remain reusable; actor movement is not hidden in world content; preserves post-encounter regular-life with generic beats (D-466/D-478/D-479/D-517). | Existing Party content must be migrated; the post-encounter window's tests/content may change; requires the actor movement option/render path to exist before removing the old beats. |
| **2. Keep the current mixed world movement beats as a fallback** | Leave `world.movement.*` and add the new system beside it. | Low risk to existing nights; no content removal; fallback if the new path is empty. | Global world beats keep Party-specific names and behavior; the actor manager still doesn't propose them; two systems compete; scenario genericity is not met; the fallback could mask a missing actor option. |
| **3. Replace all world beats with scenario events/beats** | Every background/regular-life event is scenario-authored. | Strong scenario identity; no generic world content. | Scenarios must repeat generic ambient content; world beats' generic role loses value; likely content explosion; not necessary. |
| **4. All actors autonomous (background too)** | Background guests get the same option model as principals. | Uniform model; more emergent behavior. | Cost for little story value; background guests are not the relationship cast; still need scenario events for arrivals/leaves; performance; the principal/background distinction already exists. |
| **5. Background cast static** | Background agents never move except through fixed initial placement. | Simplest. | A party cannot thin out/arrive; scenario events cannot shape the background; the world feels dead; not sufficient. |

### Analysis

The current Party movement beats are global Storylets that name Party activities/places: `world.movement.husband-cards`,
`world.movement.wife-garden`, `world.movement.other-follows`, `world.movement.husband-turns-in`,
`world.movement.wife-husband-probe`, `world.movement.stays-in-conversation`, `world.join-the-party`, etc. `[code/content]`
They are `content:world` and are selected from the world lane, not by the actor manager. That is the core mismatch with
actor autonomy. Some are scenario beats in effect (join the party, cards, garden), some are regular-life probes. The
Campground's scenario-scoped world beats show the engine can host scenario-specific clock-gated content; the missing
piece is not scope but scheduling/actor authority.

The generic world-beat lane is still valuable: ambient light/time/weather, background conversation, regular-life
message, an interruption, generic social texture, and the post-encounter regular-life window. Those should remain
generic and reusable. The scenario-specific movement should move to the new scenario/actor layers. This is a migration,
not a deletion: keep generic beats, convert Party-specific beats to actor movement/scenario beats, and preserve the
post-encounter window's behavior.

The post-encounter window (D-466/D-478/D-479/D-517) relies on generic world/ambient/regular-life beats and the
wife's probe. It is an existing invariant that the world lane has generic content. Cleaning the Party-specific beats
must not starve that window; the generic world beats should continue to serve it, or the window's content should be
explicitly re-authored. Tests for `PostEncounterTests`, `PostEncounterContentTests`, `SceneThreadTests` and the
world-beat caps are the guard.

**Principals vs background.** The current cast already distinguishes principals (`CastMember.Principal`) and background
roles. Giving principals the actor option model and letting background be world/event-managed is the practical split.
It still leaves a role for background behavior (a guest can leave, a room can thin), but through scenario events/world
changes, not through a full autonomous agent policy. Background moves can be silent, but their effect on an open scene
is constrained (D7/D9). If a background actor is named and important (a host, a recurring guest), it can be promoted to
a principal in the scenario data; that is the right way to opt into autonomy.

### Recommendation

**Clean up world beats into the generic lane; move scenario-specific movement to scenario beats/actor movement;
implement the principal/background split.** Keep generic world/ambient/regular-life beats, including the post-encounter
window. Do not leave the current Party-specific world movement as a silent fallback. Do not make all background agents
fully autonomous in v1; promote a background character to principal when they need it.

### Impacts

- **Content**: migrate/replace the Party `world.movement.*` and scenario-specific world beats; preserve generic
  world/ambient beats; Campground scenario-scoped world beats can remain Storylets or become scheduled events.
- **Selector/agent manager**: the actor manager should propose actor movement; the world lane continues to provide
  generic candidates. The world-beat cap/thread/post-encounter rules remain for generic beats.
- **Post-encounter**: tests and content need to preserve D-466/D-478/D-479/D-517; the wife's probe and regular-life
  beats must not be lost when Party-specific movement is removed.
- **Inspector**: distinguish generic world beats, scenario beats/events, actor movement and background changes.
- **Tests**: world beat genericity (no Party names), post-encounter window, actor movement not world-lane, no fallback
  masking, scenario scope.
- **Risk**: removing old movement beats before the actor path is proven could starve nights; stage the migration after
  the new path is accepted, and keep the old content only as a transition with explicit tests? The repository rule
  would prefer no silent fallback; a deliberate transition behind a selected slice is better than a permanent
  competing lane.

### What would change the recommendation

- If the generic world lane is not supposed to be scenario-independent (e.g. each scenario has its own world-beat
  content), then a scenario-scoped world lane could replace generic world beats; that is more content work and loses
  reuse.
- If background autonomy is a product goal (living world), the principal/background split may be temporary. The option
  model would need to extend to background, with performance and page rules.
- If the post-encounter window is being redesigned separately, the generic world-beat dependency could change; that is
  a separate design.

---

## D12 — How is this built, authored and migrated?

### The decision

What should be built first? How should the scenario author and the session inspector expose the model? How do old
sessions, packs and the Party/Campground content migrate? How is the work accepted?

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Thin end-to-end slice after the decisions (recommendation)** | Data/occurrence read model; movement record baseline; one silent scenario event; one required scenario beat; one actor-chosen movement. Then expand. | Proves the concepts together; exposes design collisions early; a small acceptance surface; no giant rewrite; each layer has a test gate. | Requires the event, movement and actor pieces to be designed enough for the slice; not all features (generic movement, full attendance) in the first step; may need rework. |
| **2. Engine foundations first, content later** | Build timetable, movement records, selector integration, then content migration/UI. | Safer foundation; fewer content rewrites while engine changes. | Nothing visible to the operator for a long time; design collisions may surface late; the content requirements may reveal missing engine needs. |
| **3. Content-first (script the Party with current tools)** | Author scenario Storylets/events using existing storylets/clock preconditions. | Quick demonstrable moments; no engine changes. | Hardcodes the current limitations; content will likely be rewritten; does not support required/expiry/actor movement; not a solution. |
| **4. Big-bang** | Build all phases and migrate all content at once. | Single integration point, if it works. | Highest risk; huge review surface; tests can't isolate the cause; encounter/story regressions are likely; not acceptable for a design this cross-cutting. |

### Analysis

The implementation plan's phases are already a staged map: timetable occurrences, movement record baseline, scenario
events/beats, actor autonomy, generated movement, world-beat cleanup, content/editor, acceptance. The first slice is a
thin end-to-end proof, not a shortcut: it should prove the **interfaces** (occurrence -> selector/event -> movement
record/actor choice -> page/page visibility) with one real Party event and one actor movement. If a decision is deferred
(e.g. generated movement), the slice should use authored movement and leave the interface ready.

The authoring experience is part of the design, not a UI afterthought. The current `DramaKindDescriptors` exposes
activities as a raw JSON field. That is not sufficient for scenario events with modes, triggers, activity effects and
Storylet references. The implementation plan includes dedicated fields and inspector display; the decision is whether
that is in the first slice or follows. A minimal authoring path could be JSON for the first engine proof, but the
product design should not rely on it long-term. I recommend treating authoring validation as part of each slice, even
if the final UI comes later.

**Migration.** Three kinds of compatibility matter:

1. **Content pack** — existing scenarios have activities and scenario-scoped world Storylets. Adding fields is
   additive; content edits are in `content/drama`. Do not edit migration converters unless the operator explicitly
   asks. Pack validation/seed evidence is required.
2. **Old sessions** — pinned catalogs/setups and journal plans. New plan fields should be additive/optional; old sessions
   should replay their old facts/effects. A word-named activity fact cannot silently become an id. This needs explicit
   tests and, if changed, a named compatibility path.
3. **Database** — avoid a new table; use plan/journal/state. If a new table is later needed, it is a migration and
   should be justified by query/search needs, not by convenience.

**Acceptance.** The repository rule: targeted tests, then a real operator session for behavior; unit tests alone are
not “fixed”. Harness runs are opt-in and single-session unless approved. The acceptance for each slice must name the
observable event (a guest arrives, a required beat waits, an actor chooses the card room) and the state/journal
evidence. A source-only change with no operator session remains “implemented, acceptance owed” — not done.

### Recommendation

**Use the staged thin-slice approach; design authoring/inspection alongside each slice; keep migrations additive and
replay-safe; do not edit converters; do not add a DB table unless proven necessary.** Start only after D1–D4 and D5–D8
are decided enough to write the slice; D9/D10 can be specified per slice. The first slice should prove the interfaces,
not all features.

### Impacts

- **Plan**: see [the implementation plan](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md) for phases, workstreams and
  tests; it is gated on the decisions and not authorized.
- **Authoring**: editor descriptors/UI, validation, scenario setup; inspector occurrence/movement views; night board.
- **Content**: Party/Campground migrations; generic world-beat cleanup; pack/seeding/manifest.
- **Verification**: targeted tests per slice; operator session for observable behavior; no full-suite; no harness sweep
  without approval.
- **Risk management**: each phase has a rollback/review point; don't build generic movement before the authored path
  proves the movement record and page rules; don't remove old world movement content until the new path is proven.

### What would change the recommendation

- If the operator wants a demo of one scenario event before any engine foundation, a content-first prototype can prove
  the prose/timing; it shouldn't be called a design solution.
- If a supporting architecture (e.g. separate world server) is chosen, the staging changes; the current plan assumes the
  engine/journal/plan remain the world state.
- If the product scope is only the Party, the Campground/multi-day phases can be deferred; the same model should still
  be written generically.

---

## D13 — Background group actors for random people and their count — RULED direction (distributed correction; mechanics open)

**Operator correction (2027-01-01, D-627e).** The background group is **not a single unit that moves from venue to
venue**. Early in the party there may be people at **all** venues; it is not “the background group moved to the hot tub,
then the group moved to the game room.” The background presence is a **distributed population with counts at multiple
venues at once**, and other scenarios have their own version of that background presence. Venue choice and per-session
variation are D17; the group counts are not one roving actor.

**Operator direction (2027-01-01, recorded as D-627a; direct message).** The extra partygoers are represented by a
**background actor that stands for random people and the amount of people**. The pattern is reusable in other scenarios
(for example, Campground people at the beach or fire pit). This actor is **not important to the story**; it is different
from **named background actors**, who may or may not have influence.

### What the direction settles

- The group is an **anonymous background actor with a count**, not a named character and not a mere prose claim.
- It is a **generic, reusable pattern**; the Party is one use, the Campground beach/fire-pit crowd is another.
- It is **not story-important**: it is not a storylet initiator, character policy agent, or holder of individual
  beliefs; it is not an actor the actor manager makes proposals for.
- **Named background actors remain a separate kind.** They keep names, character definitions and possible story
  influence. The group actor does not replace them.
- The group is still world presence: it must count where the engine asks who is at a place, whether the pair are alone,
  or what a room looks like. Otherwise a full room would be treated as private and the story would be false.

The concept is ruled; the mechanics are not yet implemented. The exact entity shape, instance count, presence/privacy
integration, distribution and page rendering are the remaining design/implementation choices below.

### What the operator's direction means in the engine

**Recommended shape (mechanics pending): a first-class background-group actor, with a count, held per group/area.**
It is distinct from the named background cast.

- It is **actor-like for presence/occupancy**, with a label/tags and a count. It may be shown to the scene as "the
  party guests in the living room, about a dozen" but it has no personal interiority, needs, beliefs or relationships.
- It can satisfy the guest/background presence an activity/room expects, where that expectation is about a crowd
  rather than a named participant. Named background actors still satisfy named-character expectations.
- It is **excluded from story agency**: no proposal/initiator role, no per-character decision, no named witness, no
  personal belief state. Named background actors remain the way a background character can matter to the story.
- It is **included in visible occupancy and privacy/exposure**: a room with a count above zero is not "alone" unless
  the authored cover/visibility hides from it. This is the important shared-primitive integration.
- Its **counts are distributed across venues simultaneously**. Scenario events can add/remove headcount and put groups
  to sleep/away, but the population is not one group relocating; venue attendance and per-session variation are D17.
  No single group actor is the unit of party movement.
- It can be **zero/inactive**; no count means no presence. Overnight it can be sleeping/away per D14.
- It can be **instantiated per venue/area** (for example party guests in living room, kitchen, game room, garden, hot
  tub); these are **coexisting local counts**, not one global group that moves between them.
  tub; campground crowd at the beach and fire pit). One global group with one location cannot represent people at
  several venues at once; multiple group actors/areas solve that. A split-pool alternative is noted below.

**Mechanics still open (to choose before implementation):**

1. **Entity representation.**
   - *Option A — dedicated background-group actor kind* (recommended): an actor/population entity with count/label/
     tags/location, integrated with presence/occupancy, excluded from character/story systems. It is "a background
     actor" in the operator's sense, without pretending it is a named character.
   - *Option B — a separate crowd population state* (counts by venue) with a bridge to presence/occupancy. Cleaner
     data separation, but every presence/privacy/activity/prompt consumer must be taught to read it.
   - *Option C — a synthetic `AgentRuntime` with a count flag*: reuses more existing actor code, but risks treating the
     group as a character, including it in policy/knowledge, and adding a fake full agent per count.
   - Recommendation: **Option A**. It matches the operator's "background actor" concept while keeping named
     characters separate. The implementation must still prove the presence/privacy consumer set.

2. **Instance shape.**
   - *One group actor per venue/area* (recommended): living-room guests, kitchen guests, game-room guests, garden
     guests, hot-tub guests; campground beach/fire-pit groups. These coexist; scenario events set headcount and D17
     manages attendance/distribution. There is no single roaming group.
   - *One global group with a distribution/count per venue*: avoids declarations but adds distribution semantics,
     split/merge operations and a more complex presence model.
   - *One pool object that splits into groups*: flexible but essentially needs the per-venue groups anyway. It can be
     a later abstraction.

3. **Who moves/distributes it.**
   - *Scenario events set headcount/milestones* (arrivals/leave/bed): authored, deterministic and inspectable.
   - *Venue attraction/attendance (D17, required direction)*: principals, named background actors and local crowd counts
     choose live venues with per-session seeded variation; schedule windows/appeal can clump/empty venues. This is a
     simple attendance policy with no storylet/belief authority, not a second story mind. Authored shifts alone do not
     satisfy the no-same-choices/per-session correction.
   - Named background actors are not included in the group count; they remain separate and also choose venues.

4. **Guest/activity presence.** Define how a group actor satisfies `guests`/background expectations and how activity
   readings count it. It must not be treated as a named role for consent, knowledge or story influence. The chooser
   and activity reading may use its count for presence/opportunity.

5. **Page rendering.** The scene prompt may describe the group by label/count ("a dozen unnamed guests"), never as
   named cast or individual interiority. Silent group changes are background events; if a change alters an open scene's
   visible occupancy/cover/audience, D7/D9 apply (page/interruption or wait). A group entering/leaving an open scene is
   not automatically harmless just because it is anonymous.

6. **Overnight.** Group count can go to zero or a sleeping/away state; the Party quiet/morning decisions (D14) determine
   when. Reuse the same group actor for Campground crowds (e.g. at the beach/fire pit).

**Earlier framing (kept for context).** The earlier D13 analysis considered more named background actors, anonymous
counts, hybrid, narrative-only and on-demand agents. The operator's direction fixes the concept as a **stable anonymous
background-group actor with count, reusable and story-unimportant**, separate from named background actors. The
remaining question is how to implement that actor in the engine, not whether to have one.

**The existing Party** has four named background actors (host, Priya, Marcus, Dana) plus four principals; it has no
group actor. `world.guest-arrives`/`world.guest-departs` are narrative-only today. The background-group actor is the
missing population pattern; the four named backgrounds stay. The Party instance is in
[PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md).

### The earlier options (background; the concept is now ruled)

The operator expects more people at the Party than the listed actors, with existing background actors allowed to stay.
The earlier question was whether the extra people should be additional named background actors, anonymous crowd counts,
or both. The operator's direction above settles it: a background group actor with a count, distinct from named
background actors, reusable across scenarios.

### Earlier options (context; the concept is now ruled)

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. More named background actors** | Add more `CastMember` entries with role `background`, a character definition and a name. They are full `AgentRuntime` agents. | No new population primitive; existing presence, privacy, visibility, knowledge and movement systems work; named guests can be addressed by prose and scenario events; guest arrivals can use existing agent moves. | Cast grows; each needs a character definition/name/seed; prompt/state cost; an anonymous crowd is not represented; 20 extra agents is a lot of state; the party still feels like a list of names. |
| **2. Anonymous crowd counts only** | A world state population with counts per venue/activity; no individual entities. | Scales to any crowd; arrivals/departures are counts; can describe "a dozen guests"; no per-guest character/state/prompt cost. | New crowd state and predicates; no individual beliefs/actions; privacy/exposure/visible-occupancy and scene prompt must count it; permissions/cover/audience integration; the existing `guests` role/background agents would need a defined relationship; potentially a large shared-primitive change. |
| **3. Hybrid: named background + anonymous crowd (earlier recommendation)** | Keep named background actors for specific characters; add anonymous counts for the rest of the party. | The story can address the host/Priya/Marcus/Dana and any named guest; the room can still be full; crowd references are possible; named characters keep their own knowledge; the crowd gives density/privacy. | Both systems must be maintained; must not double-count named actors and crowd; visible occupancy/privacy must count both; authoring needs to say which is which; still needs the crowd primitive. |
| **4. Narrative-only crowd** | The prose says there are many people; the engine tracks only the named cast. | No engine work. | The engine does not know who is present; privacy/exposure is wrong (a full room can read as private); "more people arrive" is not a world change; activity/crowd events cannot be grounded; the story can contradict itself. |
| **5. Generate per-guest agents on demand** | Spawn anonymous agents with minimal state for the crowd; despawn on leaving. | Reuses the agent model; named/prose addresses possible. | Dynamic cast/admission, identity/lifecycle, state/prompt/performance and replay complexity; essentially option 1 with runtime generation; easier to create unstable identities and knowledge leaks. |

### Earlier analysis (context)

The current Party has four named background actors (host, Priya, Marcus, Dana) plus four principals. They are full
agents; there is no crowd. The current `world.guest-arrives`/`world.guest-departs` beats only write a `scene-beat` fact
— they do not add/remove people or move them. `[code/content]` So the operator's expectation is not met by the existing
generic guest beats; it needs a population.

The simplest implementation is option 1: add named guests. It preserves every current system, including privacy and
knowledge. It is also the most honest for a story where names matter. Its ceiling is cost: each guest needs a character
definition/name/character seed and contributes to the cast/state. The operator says the existing background actors can
stay, so option 1 can start by adding a handful of named guests who the story can use (the host, a few friends, someone
who leaves early). If the party needs 20+ anonymous people, option 1 is the wrong scale.

The anonymous-crowd option is the scalable answer, but it is a **new shared primitive**. Today privacy/exposure, facade
cover, visible occupancy, audience/witness rules and the scene prompt all read agents at a place. A crowd count must be
included wherever "who can see/ who is here" is read. It cannot be a cosmetic prose number. Conversely, the crowd should
not have individual beliefs or be usable as a named witness; it is a group presence. The design must make that
distinction explicit in the state and in the prompt. The existing `guests` role maps to background agents; a crowd count
needs its own representation alongside named background agents.

The hybrid is the best target because it keeps the story-addressable people named and lets the rest be a crowd. The
hard question is whether the anonymous crowd is required **now** or later. For the Party as described, the user wants a
full house with people coming and going; a named cast alone may not reach that density. A possible staged path:

1. Add the named background cast that the story can use and keep the existing four.
2. Implement the anonymous crowd when the Party content is authored, with privacy/exposure/occupancy as its first-class
   consumer set.
3. Do not treat the crowd as named agents or individual knowledge-holders.

**Distribution and movement of the crowd (corrected by D-627e).** The operator's latest direction says people may be at
all venues early, the background group is not one unit moving venue to venue, and named background actors and the crowd
go to venues on their own free will and should not make the same choices every session. Authored whole-group shifts
alone are therefore insufficient as the model.

- **Scenario events set headcount/milestones:** arrivals, wind-down, leaving, bed and morning can change the total/local
  headcount or supply social cues. They are not a fixed venue itinerary for every group.
- **Attendance/attraction is the distribution mechanism (D17):** allocate local counts among live activities/venues by
  activity appeal/tags, actor preferences, inertia and seeded variation; named background actors choose with a
  lightweight agency. This is not a "second story mind" when it is a simple, seeded attendance policy with no storylet/
  belief authority; the crowd remains story-uninfluential. It may be simple/coarse for v1, but it must allow different
  session choices and clumping/emptying, not one deterministic whole-group move.

A fixed authored milestone set can still shape the overall party (arrivals, buffet, wind-down, bed, cut), while the
venue choices within those milestones come from D17. The engine does not need individual simulation of anonymous people;
a seeded local-count allocation/attendance model is enough for the first version. Add finer churn later only if the
simple attraction model is insufficient.

**Privacy/exposure impact.** If the crowd is chosen, these consumers must be audited and tested:
`visible_alone`, `ExposurePolicy`, facade/cover audience, visible-occupancy and `seen`/presence rules, discovery/witness
reads, the scene prompt's present/observers sections, and the scene privacy/occupancy reading. A crowd at the venue must
make the room not private unless the authored cover hides from it. This is the main cost of option 2/3 and the main
reason option 1 is a safe first step. `[code/spec]`

### Recommendation (mechanics)

**Implement the operator's direction as distributed background group counts, not one roving group.** It is a distinct
actor kind: not a named character, not a storylet initiator, not an actor-policy agent, and not a holder of personal
beliefs. It is included in visible occupancy, privacy/exposure, activity guest presence and the scene prompt as a crowd;
it is excluded from story influence. Named background actors remain the existing separate cast. A scenario declares
local counts/groups at multiple venues/areas simultaneously (the Party's living room/kitchen/game room/garden/hot tub;
the Campground's beach/fire pit). Venue attendance, splitting/clumping and per-session variation are the D17 attraction
model; do not relocate one group wholesale. Scenario events add/remove headcount and handle sleep/away; authored events
are not the whole attendance model. Do not collapse the group into a narrative-only count or into the named background
cast.

### Impacts

- **State/facts**: a background group actor record (id, label, role/tags, count, location, active/sleeping/away state)
  and stable venue ids. The group is not a character with dims/needs/dyads; it may share presence/role plumbing. Do not
  double-count named background actors.
- **Presence/privacy/exposure**: every visible-occupancy consumer (`visible_alone`, exposure, facade/cover audience,
  audience/witness, discovery/observation, prompt present/observers) must count a group actor with count > 0 and must
  not treat it as a named knowledge-holder. A crowded room is not private unless authored cover hides from the crowd.
- **Story/actor policy**: exclude the group from proposal/initiator roles, personal decisions, beliefs and character
  influence; named background actors remain the route for a background character who can matter. The group may fill
  `guests`/background presence for activity/room expectations but not named-role consent/knowledge.
- **Movement/distribution**: counts exist at multiple venues at once; there is no single-group relocation. D17's
  venue-attraction model changes counts/attendance with per-session variation; no per-person movements and no `move_to`
  creating individual identities. If a count change enters/leaves an open scene's visible occupancy/cover, D7/D9
  page/interrupt/wait rules apply.
- **Page/prompt**: describe the group by label and count; no invented named members or individual interiority. The
  scene's crowd context must be visible to the writer.
- **Guest arrival/departure/wind-down/bed**: scenario events (D1/D2) change the total/headcount; D17 attendance
  distributes it across venues with session variation. The living room is the arrival hub. A local group can be
  zero/inactive or sleeping/away; the crowd is not one group relocated. Sleep/leave/cut transitions are D18.
- **Reuse**: the same group-actor kind is declared at the Campground beach/fire pit; no Party-specific engine branch.
- **Activity chooser**: group presence may make a venue feel attended; define whether/how a group satisfies `guests`
  expectations. It must not become a named witness or a consent-bearing participant.
- **Inspector**: group identity/count/location/tags, arrivals/leaves, visibility effects and whether the group is
  active/sleeping; distinguish named background actors from group actors.
- **Tests**: distributed counts at multiple venues; no single-group relocation; D17 per-session variation/clumping;
  privacy/exposure with a group; no individual beliefs/influence; named background cast unchanged; arrivals/headcount;
  page/prompt rendering; Campground reuse; no double-counting.
- **Decision dependency**: D13's group integration depends on D7/D8 (movement/visibility) and D1/D2/D4 (events/state);
  the Party content depends on D15. The group actor must be built before the Party crowd content is final.

### What would change the recommendation

- If a single global group must be split across venues at once, the instance model needs a split/merge design; per-area
  groups (recommended) avoid that but require a group declaration per area.
- If a new actor kind is too invasive, a separate population state bridged into presence/privacy is the alternative; it
  has a larger consumer-integration cost but keeps named agents untouched.
- If the engine's privacy/exposure consumer set cannot include a count-bearing group cleanly, the group can be limited
  to presence/scene context only by an explicit ruling; the default recommendation is to integrate it fully.
- If a group needs individual names/decisions, it stops being this concept and becomes named background actors.

---

## D14 — Overnight transitions, quiet house and morning cut — DIRECTION CORRECTED (no special couple flow; D18 cut; mechanics open)

**Operator correction (2027-01-01, D-627f).** The overnight should have **no special rule or flow that gives the wife
and other man extended time alone**. Its only influence is that other people are not around: they have left or gone to
bed and are sleeping or pretending to be sleeping, providing ordinary privacy and opportunity. The scenario must make
people leave and put people to bed; they are then out of the session. The exception is the husband: he may go to bed but
pretend to sleep because he suspects or knows and wants to watch or catch them in the act. The actors who stayed the
night are at breakfast; the engine needs a **cut scene/time shift from the end of the night to the next morning**. Cut
scenes/time shifts are a key generic concept (D18).

### What the correction settles

- **No special couple flow and no scheduled private lane.** There is no rule or activity that makes the wife+other get
  extended time alone. If they do, it is because the house is quiet, others are absent/asleep, and the actors choose it
  through the ordinary state/selection rules. The previous D-627b “private opportunity central” reading is corrected:
  the opportunity is a consequence of privacy, not a scheduled couple outcome.
- **The scenario transitions people out of the active social session.** People leave or go to bed; sleepers/leavers are
  out of the active session. A cut from the end of the night to the next morning is required. Stayers are at breakfast;
  leavers are not.
- **The husband is the exception.** He can go to bed and **pretend to be asleep** because he suspects/knows and wants to
  watch or catch them. This is actor state/knowledge leading to a deceptive rest state, not a scripted scenario flow.
- **No special late-night or morning-encore couple activities.** The current `late-night` full-ladder activity and our
  proposed `morning-encore` are scheduled pair flows; they should be rescoped/retired. Private rooms remain ordinary
  spaces and the ordinary encounter system remains available. Any morning encounter is an ordinary actor choice, not a
  scheduled couple benefit.
- **Breakfast is the next-day after-action and is playable.** It is not the old horizon at its opening. The horizon must
  move after breakfast/get-ready/departure. The cut scene D18 carries the night-to-morning transition; it is not just a
  clock skip and it must respect active/watch/required content.
- **This is Party configuration, not an engine-wide night rule.** Other scenarios may have their own time transitions and
  cut scenes (D16/D18); the model must not hard-code this overnight, a special couple lane, or a “late-night” activity.

### Mechanics still open

1. **Session states.** How to represent active, sleeping, pretending-to-sleep, and left/out; how sleepers/leavers are
   removed from active selection and what presence they still have for privacy/observation (the husband pretending is
   present/observing but appears asleep). The user's “out of session” does not by itself say whether a sleeper is
   co-present for discovery; the husband exception requires at least one awake/observing state.
2. **How people are moved out.** Scenario events/ratchet at bedtime make guests leave or go to bed; how that is declared,
   journaled, and distinguishes stayers from leavers; background group counts sleeping/away.
3. **The cut transition (D18).** A generic cut from the end of the night to the next morning: target time, roster/location
   transforms (stayers at breakfast, leavers gone, sleepers wake), whether it renders a cut-scene page or is an
   engine-only time shift, and how it handles required/active watch or private scenes. Cuts must also work for other
   scenarios and longer D16 spans.
4. **Husband pretending.** How suspicion/knowledge drives the state, how the wife/other may or may not notice, and how
   existing concealment/watch/discovery systems represent “in bed, apparently asleep, actually watching.” No special rule
   should force a catch or a confrontation.
5. **No special pair flow.** Removing/rescoping `late-night`/`morning-encore` content and confirming that private rooms
   and ordinary encounters remain available without a scheduled couple benefit. The `late-night` expected roles include
   the husband and must not be used as a pair-only trigger.
6. **Horizon/auto-play/time.** Breakfast/get-ready/departure must be playable after the cut; the Party horizon and
   auto-play values are content, not universal (D16). A cut must not silently cross required content or the overnight
   watch.

### Recommendation

**Drop the special private-lane design.** Use ordinary privacy plus the generic cut transition D18. The scenario makes
the social party end: guests leave or go to bed, the house goes quiet, sleepers/leavers are out of active play, and the
husband may choose to pretend sleep if his suspicion/knowledge drives it. The wife and other man may or may not use the
ordinary private opportunity; the engine does not schedule it. A cut to the next morning puts the people who stayed at
breakfast and removes the leavers. Breakfast is the morning after-action; remove its `closing` tag and move the horizon
after breakfast/get-ready/departure. Retire the special `late-night`/`morning-encore` pair activities rather than
making them a required flow.

### Impacts

- **Actor state/presence**: add a session/rest state (active, sleeping, pretending-to-sleep, left/out) with explicit
  selection/visibility rules; sleepers are not active choices; the husband's pretending state is present but deceptive.
- **Cut scenes/time shifts**: D18 generic transition; target time/place, roster and location changes, stayers/leavers,
  wake/rest; optional rendered cut page vs engine time shift; D16 spans. Not a Party-only night skip.
- **Knowledge/observation**: the pretending husband's knowledge/suspicion, notice/catch paths, and existing
  conceal/watch/discovery systems; no scripted catch.
- **Content**: remove/rescope `late-night` and `morning-encore`; add bedtime/leave events, a cut to morning, stayers-at-
  breakfast transition; breakfast/get-ready/departure content; no special couple activity.
- **Time/horizon**: remove breakfast `closing`, later closing occasion, auto-play/horizon updates; cut must not skip
  active/required/watch scenes.
- **Tests**: no special couple flow; ordinary private opportunity not forced; leaving/bedding removes actors; husband
  pretending state is possible and driven by suspicion/knowledge; stayers at breakfast after the cut; leavers absent;
  no special late-night/morning-encore trigger; cut respects active/watch/required content; other scenarios can cut.
- **Known existing tests/docs**: the Party horizon tests and `late-night` expected roles currently encode the old shape;
  both need deliberate updates with D14/D18 content.

### What would change the recommendation

- If the operator later wants a guaranteed/special couple-only overnight lane, that reverses this correction; the current
  instruction explicitly rejects a special rule/flow.
- If the scenario should render every cut as a full page, the cut implementation becomes page-first rather than an
  optional summary/engine skip; D18 options cover this.
- If sleepers must remain fully present/interactive rather than out of active session, the rest-state model changes;
  the current direction says they are out, with the husband as the observing exception.
- If the husband should never pretend sleep or catch, remove that actor state path; it is not a forced rule.

---
## D15 — Venue/activity granularity and Party affordances — DIRECTION RULED (prose-affordance principle; mechanics open)

**Operator direction (2027-01-01, D-627c).** The **pool table, dartboard and bar** are just meant to give the prose
something to write for the actors to be doing while they are in that location. They are not separate activities, not
separate characters and not simulation entities. The same principle applies to any fine venue prop that exists only to
give the scene texture.

### What the direction settles

- Pool table, dartboard and bar are **venue/prose affordances**, not `ActivityArena` entries. They should not appear as
  separate chooser/activity candidates, separate actor entries, or count-bearing groups.
- The **game-room's social mode** is the activity; pool/darts/bar/fireplace give the writer things for the actors to be
  doing while in that room. The decision to have a game-room scene is a social-mode decision, not a separate “pool
  activity”, “darts activity” and “bar activity”.
- Fine props belong in the **venue/location description and its affordance/tag data**. A stateful venue affordance that
  already exists for staging/cover (the room graph's pool table, card table, bar cover objects) remains room-graph data;
  it is not an activity and the operator's clarification does not delete the cover affordance. The two concerns are
  distinct: **activity granularity** versus **stateful venue geometry**.
- The same principle applies to other fine props (a fireplace, food/drink details, smoke/vape details) where they are
  just scene texture; a social mode that needs a beat/choice/availability remains an activity candidate.
- This does not decide that every venue is one activity; it decides that **props are not activities**. The remaining
  mechanics are which social modes deserve an activity and how the venue prose/tags are authored.

Mechanics still open: the game-room social activity (e.g. serious cards/game room) and its name/window; which other
social modes (casual cards, dancing, dining, hot tub) remain activities; how venue descriptions/tags are written and
shown in the prompt; whether any prop ever needs its own state; how the existing room-graph cover objects are kept
separate from activity entries.

### Earlier framing (context; the principle is now directed)

The earlier framing asked how granular Party activities should be, whether every game-room amenity is its own
activity or a venue affordance, whether the dance side place is a location or an activity, and how multiple activities
at one venue interact with the chooser, expected roles, crowd counts and scene rendering.

### Earlier options (context; the principle is now directed)

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Major social activities + venue/prose affordances (direction)** | Major social modes are `ActivityArena`s; pool/darts/bar and finer props are location/activity tags/prose affordances. Several social modes may share a venue. | The party has meaningful scene-level activities; the chooser is not fragmented into every pool table; venue character is preserved in tags/scene context; easier crowd counts per venue. | The scene writer must use affordance tags; the activity chooser does not treat every amenity as a separate opportunity; some authoring/authority detail lives in tags rather than explicit records. |
| **2. Every amenity as its own ActivityArena** | `pool`, `darts`, `bar`, `fireplace`, `smoke`, `vape`, `food`, `drinks`, `dance`, `casual-cards`, etc. are separate activities. | Very explicit; each amenity has its own window/draw/expected roles/pass; could be scheduled/closed separately. | Many live activities at one venue; chooser scores one due activity per beat and may pass/skip many; scene candidates fragment; expected-role/crowd duplication; more authoring and validation; likely every amenity becomes a "scene". |
| **3. One activity per venue** | `living-room`, `kitchen`, `game-room`, `garden`, `hot-tub` each have one activity. | Minimal entries; the room is the unit; easy crowd per venue. | Cannot distinguish serious cards from casual cards or dancing; cannot express “buffet at this time” vs food/drinks; no clear social mode for the chooser/actor; too coarse for the expectation. |
| **4. Engine-hardcoded venue/activity list** | The engine knows Party venues and their affordances. | Simple for the Party. | Scenario-specific engine branch; breaks the generic model and other scenarios; not acceptable. |
| **5. Activity per venue with subtype tags and multiple variants** | One activity per venue, with a subtype field/tags (cards/pool/dance); engine/actor chooses subtype. | Middle ground; fewer entries. | Subtype not a first-class activity; windows/roles/draw not per subtype; content/actor choice harder; likely ends up as option 1 with extra indirection. |

### Earlier analysis (context; the principle is now directed)

The current model has one `ActivityArena` per social mode, with one location. The Party currently has `drinks`
(living-room), `terrace` (garden), `buffet` (kitchen), `cards` (game-room), `hot-tub`, `turn-in`, `late-night`,
`breakfast`. Multiple activities can share a location; the chooser scores **one due activity per beat** and can pass or
skip the others. `[code]`

The operator's expected Party has a lot of amenity detail inside venues: a game room with a serious card table, pool
table, darts, bar and fireplace; a garden for air, smoking and vaping; a side dance place; kitchen food/drinks. If each
amenity becomes its own `ActivityArena`, the chooser faces a large set of live activities and may repeatedly pass/skip
them; the selector's arena beat also becomes fragmented. At the same time, a single activity per venue cannot distinguish
"serious cards" from "casual cards", or a timed buffet from all-evening food/drinks. The right abstraction is the same
one used for the general problem:

- **Location/venue** = the room and its affordances (pool table, bar, fireplace, smoke/vape area, furniture, surfaces).
- **Activity** = a social mode that deserves a scene/choice: gathering/drinks, casual cards, serious cards/game room,
  dancing, buffet, hot tub, garden air, breakfast. Pool/darts/bar and similar props are venue prose, not activities
  (D15 direction).
- **Tags/affordances** = fine details within the venue/activity for the scene writer and actor/crowd context.

For the Party, a reasonable major-activity set is:

- **Living room:** gather/drinks; casual cards; dancing (side area).
- **Kitchen:** food/drinks; buffet (timed); breakfast (morning).
- **Game room:** the card/game-room social mode; pool table, dartboard, bar and fireplace are prose/venue affordances,
  not a separate games/lounge activity (D15 direction).
- **Garden:** air/smoke/vape as one garden activity (tags/affordances for the modes).
- **Hot tub:** hot-tub.
- **Guest room/bedrooms:** turn-in; late-night (if kept); sleeping.
- **Morning:** breakfast; get-ready; leaving/departure.

**Dancing side place.** If the dance area is merely a side part of the living room with the same visibility/privacy,
model it as a living-room activity/zone (activity + tag); no new room. If it is a separate room with a door/different
privacy, add a location. This is a content/venue decision, not an engine branch.

**Buffet.** The buffet is a timed activity in the kitchen; its serving time is a scenario event (D1/D2). The event can
shift the crowd and optionally supply a page beat. The activity does not move people. `[spec]`

**Multiple activities at one venue.** The engine data supports it, but the chooser/selector need to handle it cleanly:
one due activity per beat, not one per amenity; a scene at the venue can mention the other activities through tags/
context. A crowd count per venue is simpler than per amenity; if per-activity crowd counts are needed later, keep them
optional and not a duplicate of the venue total. `[inference]`

### Recommendation (mechanics)

**Treat the pool table, dartboard and bar as prose/venue affordances, not activities.** The game-room activity is the
social mode (for example serious cards); the props give the writer things for actors to be doing while there. No
separate pool/darts/bar activity entries, no separate state or population groups for them. Keep fine props in the
venue/location description and its affordance/tag data. Stateful venue geometry (the existing room-graph pool/card/bar
cover objects) stays room-graph data, separate from activity granularity. Major social modes that need a beat, choice or
availability (casual cards, dancing, buffet, hot tub, etc.) may still be `ActivityArena` entries; props are not. Do not
hard-code Party venues or props in the engine.

### Impacts

- **Content**: the game room gets one social activity (serious cards/game room), not `serious-cards` + `games-lounge`;
  pool/darts/bar/fireplace are prose/venue affordances. Kitchen/garden/other fine props follow the same rule where they
  are only texture. Venue descriptions/tags need the desired props; the room graph's existing cover objects remain.
- **Chooser/selector**: fewer per-amenity candidates; the chooser still scores social activities. Props do not become
  due activities or montage cards. One due activity per beat remains.
- **Crowd/attendance**: no crowd/participation state for pool/darts/bar as activities; actors in the game room are in a
  social-mode activity; the group actor presence (D13) handles density.
- **State/prompt**: no new state for prose props; venue description/tags provide “what the actors are doing”; the scene
  prompt may mention the props but the engine does not treat them as activities.
- **UI/editor**: authors edit venue descriptions/affordances separately from social activities; the activity list
  should not show pool/darts/bar as activities; the inspector shows the room props only as venue context.
- **Movement/visibility**: the props can be mentioned while moving/present; stateful cover affordances continue to be
  read by the scene/cover system; they are not activity presence.
- **Tests**: no separate pool/darts/bar activities; game-room social activity still playable; venue prose/tag context;
  room-graph cover behavior preserved; no Party-specific engine branch.
- **Decision dependency**: D15 shapes D5/D13/D4 content; it does not resolve either. D15's concept (props are prose,
  not activities) is directed; the exact social activity list and game-room activity name/window remain content
  choices.

### What would change the recommendation

- If a prop becomes a distinct social activity with its own schedule/choice/state (for example a scheduled pool
  tournament), it can be an `ActivityArena`; that is a content decision, not the default for a prop.
- If the operator wants stateful extra mechanics for a prop (beyond existing room-graph cover/vantage), that should be
  designed separately; it would not be "just prose" any more.
- If the party is meant to be one activity per venue, that is a content simplification; the current expectation still
  distinguishes serious cards from casual cards, dining and dancing, so a few social modes remain useful.

## D16 — Scenario configuration and multi-scale timelines — REQUIREMENT RECORDED (mechanics open)

**Operator requirement (2027-01-01, D-627d).** All of this is meant to be **generic and reusable**. Other scenarios will
need their **own configurable venues, activities and timelines**. The Party is the implementation prototype and happens
to be a **one-day timeline**; other scenarios could span **several days, a week, a month or a year**. The engine must
not hard-code the Party's rooms/activities/phases or its 19:00–11:00 one-night shape.

**Time-model foundation.** The **desired direction** is the prior-art comparison carried forward in
[TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md) (story clock vs message count, clock as
substrate/event rate, the four-speed law, two separate clocks). The current `TIME-SYSTEM-DESIGN` is as-is and is **not**
the D-627 target. The **implementation foundations** are the already-drafted **B-173 continuous-world-clock research**
(absolute clock, duration step with 0..N narrated moments/pure time skip, clock-anchored schedules/events, clock-native
timeline end/extend, replay) and the later approved **TIME-TEMPO-GRANULARITY** design (tempo as prose mode, scene
`Duration` + declared `Gap` as story time, granularity that changes beats without changing elapsed time). The fit and
reconciliation are detailed in
[WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md §1.1–1.2](WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md).
Importantly, **TIME-TEMPO supersedes B-173's tempo-band duration selection**; D16 adopts the clock/duration-step/end-
extend foundation, not per-turn tempo dwell. D16 adds scenario-configurable period/chapter units, recurrence and
compression at week/month/year scale; D17 overrides B-173's deterministic character schedules; D18 extends the pure
time skip into a roster/rest cut. B-173 is research/design, not proof that the current Drama code already has absolute
time. `[spec]`

### What the requirement settles

- **Scenario-local configuration.** Venues, social activities, props, scenario events, background groups and the
  timeline are declared per scenario; the engine reads declarations. No scenario-specific engine branch.
- **The Party is the prototype, not the model.** Its one-day 19:00–11:00 evening/morning, its Party phases, its
  overnight transitions, rest/leave states, cut and morning roster are Party configuration. Other scenarios can have different
  cycles, periods, activities and horizons.
- **Time scale is a first-class scenario declaration.** The model must support spans of hours, days, weeks, months and
  years; period/chapter boundaries; recurrence rules; quiet windows; and a scenario horizon. A week/month/year scenario
  is not a one-night scenario repeated indefinitely.
- **Long spans are carried by periods/chapters and summaries/skips.** A year must not become 525,600 minutes of beats.
  Occurrences resolve at the declared scale; chapter/period boundaries, summary beats and skips carry long spans. The
  engine cannot assume that every scenario is played minute-by-minute or that a fixed auto-play step cap reaches its end.
- **Party-specific directions are configurations.** D13's distributed background counts, D14's corrected overnight/cut
  and D15's
  venue/prose affordances are reusable feature configurations, not modes the engine forces on other scenarios.
- **Scale-independent engineering.** The engine's time primitives, occurrence resolver, horizon/end behaviour, auto-play
  budget, tests and docs must handle multiple scales; the Party is the first content proof, not the only shape.

### Mechanics still open

1. **Timeline declaration.** Where the timeline lives (D4 scenario setup vs a timeline/calendar declaration) and how it
   names its start, end, unit/period, chapters, recurrence patterns and horizon. The current `TimeframeProfile` has a
   start, span in minutes, intensity envelope and `chapterUnit`; the shipped `ChapterUnits` are only `night` and `day`.
   A week/month/year model needs configurable period/chapter units or an equivalent generic period model. `[code]`
2. **Period and calendar semantics.** Does the timeline work in story minutes with periods, or introduce a story
   calendar (day/week/month/year/season)? How are month/year boundaries and recurrence handled without real-world
   timezone complexity? The current day-cycle is night/day-specific (`DayCycle`); the generic model should not make every
   long scenario a sequence of Party nights. `[code]`
3. **Recurrence.** One-shot, daily, weekly, monthly, yearly, specific periods/overrides; how activities and scenario
   events resolve occurrences at each scale; what “once per week” means relative to the scenario start. This extends
   D4's activity/event occurrence model.
4. **Compression.** How long spans are advanced: period chapters, declared skips, summary/montage beats, quiet windows;
   how the clock/drift/facts cross them; how required beats and the ordinary private/encounter content are protected. No
   minute-by-minute enumeration of a year.
5. **Auto-play/horizon.** The current Party auto-play cap is 60 steps and the Party horizon was sized around a 07:00
   breakfast; those are content/config values, not universal limits. For a week/month/year scenario the cap/horizon
   must be per chapter/period or otherwise scale with the scenario, while still protecting required beats.
6. **Configuration UX.** Scenario authors need to declare venues/activities/timelines at the chosen scale, and the
   inspector must show period boundaries, occurrences and the horizon. The Party's one-day config should not be a
   special editor path.

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Generic scenario timeline with configurable periods/recurrence (recommended)** | Scenario declares its timeline, period/chapter units, recurrence and horizon; the engine resolves occurrences at that scale and compresses long spans with chapters/summaries/skips. Party = one-day config; Campground = multi-day; week/month/year are further configs. | Meets the requirement; no scenario branches; Party/Campground/week/month/year share one model; supports long spans without minute simulation; explicit boundaries and tests. | Requires extending `TimeframeProfile`/`DayCycle`/horizon/auto-play generalisations; more design and validation; content/editor work; long-span pacing needs care. |
| **2. Minutes-and-days only** | Keep minutes+days; a week/month/year is simply many days; activities recur daily only; no week/month/year period units. | Reuses current span/day-cycle machinery; smallest time-model change. | A year is hundreds of day-chapters (or a huge minute span); no week/month/year/season semantics; recurrence limited; high beat counts/performance; Party's day cycle may become a universal assumption. It doesn't meet the requirement's scale cleanly. |
| **3. Scenario-specific timeline modes/kinds** | Each scenario gets its own timeline implementation/mode (party-day, campground-days, year-life). | Could fit each scenario's needs directly. | Engine branches for scenario identity; duplicated scheduler/clock/drift/horizon logic; violates the generic requirement. | 
| **4. Event-only summary timelines** | Only scheduled events matter; activities/venues are not represented at scale. | Simple for a year of scripted events. | Loses living-world activities/venues, actor choice and occurrence/visibility; not the requested model. | 
| **5. Separate calendar/timeline content kind** | A standalone timeline asset is referenced by scenarios; the scenario setup owns venues/activities. | Reusable calendars; dedicated authoring; clean separation (D4 alternative). | New catalog kind/pin/seed/validation; may duplicate scenario ownership; more work before the prototype. Could be chosen later without changing the D16 concept. | 

### Recommendation

**Build one generic, scenario-declared timeline model with configurable time units and recurrence, and treat the Party
as the one-day prototype.** The model should support spans from hours to years, period/chapter boundaries, recurrence
patterns, quiet windows and a scenario horizon. Long spans use periods/chapters and summary/skip mechanics; the engine
does not enumerate a year minute-by-minute. The Party's D13/D14/D15/D17/D18 configurations remain content, not engine
modes.
The first implementation can prove the Party one-day and the Campground multi-day, but the model and tests must include
synthetic week/month/year timelines; adding a period unit later must not require a second scheduler or a Party rewrite.

### Impacts

- **Timeline/time model**: `TimeframeProfile` (start/span/end/chapter unit), `DayCycle` (night/day boundaries), the
  clock/skip mechanics, intensity/horizon and auto-play budgets. The current `ChapterUnits` are night/day; expand or
  generalise the period/chapter concept, with tests across units. `[code]`
- **Occurrence model**: activities, scenario events, quiet/horizon occurrences at declared periods; recurrence and
  period resolution; no Party hardcode; no minute enumeration for a year.
- **Completion/horizon**: scenario end/horizon can be a period, event or closing occasion, not only a closing activity's
  opening; Party's 07:00/10:30 values are content. Auto-play cap scales per chapter/period rather than a universal
  60-beat total.
- **Selector**: per-chapter/period pacing and required-event protections; no assumption of one night; party/social
  quiet/cut/rest behaviour is a content configuration, not a special private lane.
- **Content/authoring**: each scenario declares venues, activities and timeline; Party prototype, Campground multi-day,
  synthetic week/month/year examples; editor/inspector show period boundaries and occurrences.
- **Performance**: period occurrence resolution/compression; no per-minute walk of a year; caching per period/step.
- **Tests**: one-day Party, 14-day Campground, synthetic week/month/year; recurrence/period boundaries; long-span skip;
  auto-play/horizon; no Party-specific branch; no engine assumption of one-night or 60 beats.
- **Documentation**: `TIME-AND-OCCASIONS-DESIGN`/`TIME-SYSTEM-DESIGN` must carry the configurable-scale requirement,
  not just the Party/Campground examples.

### What would change the recommendation

- If all long scenarios can genuinely be represented as a sequence of day-sized chapters with no week/month/year
  recurrence or period semantics, option 2 is simpler; the requirement's examples (week/month/year) suggest that would
  be a content/performance compromise, not the target.
- If scenario-specific timeline modes are deliberately wanted for product reasons, that is option 3; it conflicts with
  the generic requirement and should be an explicit operator ruling.
- If a standalone calendar/timeline content kind is chosen in D4, the D16 mechanics remain but the storage/authoring
  path changes (option 5).
- If the engine later adopts real calendar dates/timezones, month/year semantics need a separate time-system design;
  D16 should not silently inherit wall-clock DST/timezone assumptions from a one-day Party.

## D17 — Venue attraction, actor attendance and distributed crowd flow — DIRECTION RECORDED (mechanics open)

**Operator correction (2027-01-01, D-627e).** The venue schedule is not a script that moves people or a single
background group. People may be at all venues early. Named background actors and the background group go to venues
**on their own free will**, and they should not make the same choices every session — Priya may go to the hot tub in one
session, the game room in another, or stay in the kitchen. The wife, husband and other man should be affected by the
venue activities and behave like people at a party: they may decide to check out the game room, hot tub or garden. The
venue schedule should be capable of **clumping/regathering** actors, named backgrounds and crowd at a location, leaving
other locations freer for a time; the wife, husband and other may all be at the hot tub together **in some sessions but
not every session**. Other scenarios configure their own schedules and activities (daily, weekly, etc.).

### What the correction settles

- **Attendance is a choice, not an assignment.** The schedule opens/closes windows and provides venue appeal/social
  cues; these windows are the opportunities for pre-encounter/encounter prospects and social life. Principals, named
  background actors and background groups choose among what is live. The living room is the gather fallback; a venue
  closing or becoming less appealing sends people elsewhere.
- **The background population is distributed, not one moving unit.** Counts can exist at several venues simultaneously;
  people can be at all locations early. No “the group moved to the hot tub, then the group moved to the game room.”
  Counts split, grow, shrink and clump; a local group/count is not the whole population.
- **Per-session variation is required.** Named background actors and the crowd should not follow a fixed itinerary.
  Priya is the operator's example: hot tub one session, game room another, kitchen all night another. The wife/husband/
  other may end up together at a venue in some sessions and not others. This needs seeded, probabilistic/weighted
  choice (and possibly inertia), not a deterministic same-answer policy.
- **The venue/activity can create a clump.** A scheduled opening or appeal (the buffet, the hot tub, a music/card cue)
  can pull a large share of principals, named backgrounds and crowd to that location, leaving another venue empty/freer
  for a period. The clump is emergent from choice; it is not a hardcoded “everyone goes” rule.
- **Expected roles are not exclusions.** The current Party activity definitions (for example `hot-tub` expected roles
  wife/other) must not block the husband or another principal from choosing that venue if state/relationships permit.
  Expected roles are expectations/weights, not a gate; the wife/husband/other can all be at the hot tub in some sessions.
- **The schedule is followed, and attendance is independent of which activity gets a page.** An activity window being
  live means people may go there; it does not require the activity chooser to select it for a page. The chooser still
  decides play/pass/skip/montage; attendance and location are actor/crowd decisions. `[spec/inference]`
- **B-173's schedule templates are not a command model.** The continuous-clock research proposes a schedule template
  `clock instant → {location, activity, presence}` for every character and an off-screen advance before generation.
  D-627 adopts the clock/schedule/event foundation but **D17 overrides deterministic assignment**: schedules provide
  availability, defaults and event times; principals and named backgrounds choose venues with D17; crowd counts are
  distributed, not one unit; principals remain page-first (D7). No silent principal relocation by the scheduler. The
  prior-art research's event-rate point governs **when scheduled events fire**, not actor venue choices or scene length.
- **Generic, per scenario.** Other scenarios declare their own venues/activities/schedules (daily, weekly or otherwise,
  D16) and their own actor/background attendance; no Party venue/activity names or fixed schedule in engine rules.

### Mechanics still open

1. **The choice model.** How principals choose a venue/activity (existing agent utility + venue appeal + seeded noise),
   how named background actors choose (a lightweight attendance policy with their own state/needs; not necessarily a
   storylet initiator), and how the anonymous crowd's counts are allocated (weighted/random per venue, with inertia,
   splitting, and a total headcount).
2. **Appeal and clumping.** Is `ActivityArena.Draw` the attendance appeal, a separate `appeal`/`crowdAppeal`, or both?
   How schedule events/announcements raise appeal; how the living room fallback works; how many people clump at one
   venue; how empty venues are represented. What is the random/seeding model so sessions vary but replay is deterministic?
3. **Crowd distribution.** A total headcount vs declared local counts; how counts at all venues are initialised; how
   counts change when people move/arrive/leave; how “people come and go” is represented (count redistribution, not a
   group entity moving); how a count at one venue grows while another shrinks.
4. **Expected roles and actor options.** Are expected roles used only as soft opportunity/score, or also to decide which
   actors may attend? The operator expects principals to be able to check out any live venue when their state leads;
   expected roles must not exclude the husband from the hot tub or the wife/other from the game room.
5. **Pacing/selection interaction.** The chooser's one-due-activity policy must not prevent attendance; actor movement
   and crowd distribution occur independently, and the beat selector picks the scene. How does the schedule's clumping
   affect scene availability and montage/pass? Does a passed activity still have people there? (The plan should say yes:
   the activity happened/people attended, it just did not get a page or was montaged.)
6. **Named background agency.** The current Party's named background actors are full agents but there is no established
   background venue-choice policy; they may be static except for storylets. How do Priya/Marcus/Dana/etc. choose a venue
   and vary per session without becoming storylet initiators or story-influential? Do they get a simple `Stay/Go to
   venue` policy, with existing hide/watch/knowledge systems? The answer affects D11 and D6.
7. **Session variation and replay.** Seeded weighted choices for actors/crowd; how the candidate options and weights are
   journaled; how to avoid always-the-same outcome while replaying identically. The random stream and policy version
   must be in the plan.
8. **Crowd/privacy integration.** Distributed group counts must feed visible occupancy/privacy/cover/audience (D13).
   A venue with a group count > 0 is not alone; a clump/emptying changes privacy. The crowd remains story-uninfluential.
9. **Scenarios beyond Party.** Campground beach/fire-pit/activities; any scenario with its own daily/weekly schedule
   (D16). No Party-specific clumping rule.

### Recommendation

**Build a venue-attraction/attendance model.** The scenario declares live venues/activities and their appeal; principals
and named background actors choose where to go using their state plus venue appeal plus seeded variation; the anonymous
crowd is a distributed headcount allocated across live venues with weighted/random choice and inertia. The schedule
opens/closes windows and social cues, which can create clumps and empty other venues. There is no single-group
relocation; no forced everyone-goes rule; expected roles are not gates; the clump/‘all three at the hot tub’ outcome is
emergent from session-specific choices. Keep attendance independent of whether an activity gets a page. No Party venue/
activity names in engine rules.

### Impacts

- **Actor policy/agent manager**: principal venue choice can use existing state/utility/manager; named background
  actors need a lightweight choice policy; background groups need count allocation, not storylet proposals. The
  agent manager's proposal role and "background not story-influential" boundary must stay clear.
- **Activity/venue data**: appeal/draw, schedule windows, social cues/events, expected-role semantics; multiple live
  venues; default gather venue. Current `ArenaChooser` scoring and the selector's arena bias must not be conflated with
  attendance.
- **Crowd state**: distributed counts per venue (D13), total/headcount, arrivals/leaves, sleep/away, clump/split, no
  single moving group; privacy/visible occupancy integration.
- **Movement**: principals/named backgrounds move to chosen venue/activity with normal page/authority rules; crowd counts
  redistribute without per-person movement or single-group relocation; if a count change alters an open scene's
  occupancy/cover, D7/D9 apply.
- **Schedule/scenario events**: openings/closings, buffet/hot-tub/activity cues, venue appeal shifts; no hardcoded Party
  behavior; D16 scales.
- **UI/inspector**: venue attendance/counts, attraction/choice decisions, which venues are empty/clumped, why an actor
  chose a venue; distinguish named backgrounds, principals and group counts.
- **Tests**: different sessions produce different venue choices (Priya/hot tub/game room/kitchen); principals can all be
  at hot tub in some sessions and not others; no fixed itinerary; clump/empty venue; expected roles don't exclude; no
  single group relocation; privacy/crowd counts; activity attendance independent of page selection; replay deterministic;
  Campground/custom schedule; no Party branch.
- **Performance**: venue choice/crowd allocation can be simple for the Party; large cast/many venues need sensible
  bounds; no Cartesian per-person simulation of anonymous crowd.

### What would change the recommendation

- If the operator wants a **scripted clump** (everyone must go to the hot tub at a certain time), that is an authored
  social cue/required scenario event, not the default attraction model; it should be explicit and rare.
- If background groups must make individual choices rather than aggregate allocation, they become closer to named
  actors; the cost/benefit changes.
- If background actors are not to vary across sessions, a deterministic attendance schedule is simpler but contradicts
  the correction.
- If the activity chooser/selector cannot accommodate attendance independent of the page, a new event/attendance layer
  is needed; that is a larger D3/D17 design.

---

## D18 — Cut scenes, time shifts, rest/leave states and morning roster — REQUIREMENT RECORDED (mechanics open)

**Operator requirement (2027-01-01, D-627f).** The overnight should have **no special rule/flow** that makes the wife
and other man get extended time alone; it should only mean other people are not around — everyone is sleeping or
pretending to be sleeping, giving opportunities. The scenario must make people leave and put people to bed; they are
then out of the session. The exception is the husband: he may go to bed but pretend to sleep because he suspects or knows
and wants to watch or catch them in the act. The actors who stayed the night are at breakfast; the engine needs a **cut
scene/time shift from the end of the night to the next morning**. The ability to do cut scenes or time shifts is a key
generic concept.

### What the requirement settles

- **Cut scenes/time shifts are a first-class generic transition**, not a Party-only night skip. A cut moves from the end
  of a period/night to a target period/morning, transforms roster/locations, optionally renders a cut-scene page, and
  respects required/active content. It must work for other scenarios (campground nights, multi-day/week/month/year
  transitions; D16).
- **B-173's pure time skip is the base, not the whole cut.** B-173's 0-moment duration step advances the clock and
  shows a clock-advance marker; it does not itself put people to bed/out, track stayers/leavers, or represent the
  husband's pretend-sleep. D18 extends the time-skip foundation with rest/leave/pretence states and roster/location
  transforms; the cut may render a page or be an engine time shift. `[spec]`
- **No special couple flow.** The overnight is not a scheduled private lane and there is no special encounter rule
  that makes the wife/other get extended time. The opportunity comes from privacy/absence; ordinary actor choices
  decide. The current `late-night` full-ladder activity and our proposed `morning-encore` are special pair activities
  and should be rescoped/retired.
- **The scenario moves people out.** Guests leave and/or are put to bed; sleepers/leavers are out of the active
  session. The party’s social venues close; the house becomes quiet. The scenario’s bed/leave events need to be
  declared and journaled.
- **The husband exception.** He can go to bed but pretend to be asleep because he suspects/knows and wants to watch or
  catch them. This is actor state/knowledge driving a deceptive rest state, not a scripted catch; existing
  concealment/watch/observation systems should be used where possible.
- **Morning roster.** Actors who stayed at the night are at breakfast; leavers are out. The cut must know/stay-vs-leave;
  background group counts can be sleeping/away overnight and wake/return for breakfast. The morning after-action is
  playable; the horizon is after breakfast/get-ready/departure, not the old breakfast opening.
- **No special morning pair flow.** A morning encounter may occur only as ordinary actor choice if the scenario offers
  ordinary opportunity; it is not a scheduled couple benefit. The “slut wife may want one more” is emergent, not a
  scripted activity.

### Mechanics still open

1. **Rest/session states.** How to represent `active`, `sleeping`, `pretending-to-sleep`, and `left/out`; how sleepers/
   leavers are excluded from active selection; what location/presence they still have for privacy/observation; how the
   husband’s pretending state is represented and noticed. This is a generic actor-state addition, not a Party rule.
2. **Bed/leave transitions.** Scenario events at bedtime make people leave or go to bed; how the scenario declares who
   stays, who leaves, who sleeps; how the transition is journaled; how named background actors and background group
   counts are handled; how the husband’s suspicion/knowledge decides pretend-sleep. No special rule should force the
   wife/other together.
3. **Cut declaration/execution.** Is the cut a scenario event, a timeline operation, a special Storylet, or a cut beat? It
   needs a target time/period and place, roster/location transforms, optional prose/summary vs engine-only time shift,
   and interaction with active/required/watch scenes. A cut must not silently skip an ongoing watch or required scene.
   Other scenarios may cut days/weeks (D16).
4. **Morning roster.** How stayers are tracked and placed at breakfast; leavers absent; sleepers wake; background groups
   wake/return; what the cut does to non-principal cast; the cut may be rendered or engine-only.
5. **No special activities.** Remove/rescope `late-night` and `morning-encore`; private rooms remain ordinary; the
   ordinary encounter system remains available; no scheduled couple benefit. The current `late-night` expected roles
   include the husband and cannot be a pair-only trigger.
6. **Cut vs existing skip mechanisms.** The current `WorldAdvancer`/`DayCycle`/deferred skip handle time passages, not
   full roster/location cut scenes. Reuse the principles (declared, journaled, drift, protected required content) but
   add the roster/state transform; do not hide it in a Party code path.
7. **Continuity/knowledge.** A cut must not leak or fabricate what happened during the skipped period; off-page events/
   facts, public/private/covert channels, and the pretence of sleep must remain consistent. The cut can summarize only
   what is established.

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Generic cut transition + rest states (recommended)** | A first-class declared cut advances time/period and transforms roster/locations; actors can be active/sleeping/pretending/left; optional rendered cut page. | One generic mechanism for Party, campground and long spans; explicit roster/state; supports husband pretence; replayable. | New actor-state/time-transition model; must integrate with pacing, required beats, privacy/knowledge and auto-play. |
| **2. Reuse existing time skip/DayCycle only** | Only advance minutes/days; actors stay where they were; no roster transitions. | Least new time code. | Does not make people leave/bed, does not place stayers at breakfast, cannot represent pretence/out-of-session; insufficient for the requirement. |
| **3. Scenario-specific cut Storylets** | Each scenario authors a cut as prose/Storylet with effects. | Content control; no new generic mechanism. | Duplicates cut logic; difficult to guarantee roster/location/time/required-beat safety across scenarios; not generic. |
| **4. Rendered cut page only** | Every cut is a page with a contract; no engine-only time shift. | Narrative continuity. | A cut may not need a page (or may be skipped for pacing); long-span cuts need content; not all cuts are page-worthy. |
| **5. Engine-only skip only** | A cut is a clock/roster transformation with no page. | Cheap; works at scale. | Loses the “cut scene” narrative moment; scenario needs to present morning; morning roster may surprise the reader; no place for summary. |

### Recommendation

**Add a generic cut transition plus explicit rest/leave states, with an optional rendered cut page.** The scenario
declares the end-of-night/leave/bed transition and the target morning; the cut advances time (or the D16 period), updates
the roster/locations/states (stayers at breakfast, sleepers wake, leavers out), and can render a cut-scene summary or be
an engine time shift. It must not create a special couple flow; the wife/other opportunity is ordinary privacy. Retire
`late-night`/`morning-encore` special activities. Breakfast is playable after the cut; horizon after departure.
Other scenarios use the same cut mechanism for their own nights/periods.

### Impacts

- **Actor state/presence**: active/sleeping/pretending/left; not all actors are selectable; locations/presence for
  privacy/observation; husband pretence; rest/leave journaled.
- **Time/cut**: a first-class cut transition (D16 periods), target time/place, roster transforms, optional page vs
  engine skip, auto-play/horizon; no Party-only night skip; no skip of active/watch/required content.
- **Movement/knowledge**: beds/leaving change locations/presence; husband’s observation; no special encounter rule; no
  hidden discovery; cut continuity and off-page facts.
- **Content**: bed/leave events, cut to morning, stayers-at-breakfast, breakfast/get-ready/departure; retire special
  late-night/morning-encore; background counts sleep/wake.
- **Tests**: leaving/bed removes actors from active play; stayers at breakfast after cut; leavers absent; husband
  pretending possible/state-driven and observable; cut does not skip active/watch/required scenes; no special couple
  flow; breakfast/horizon; other scenarios' cuts; replay.
- **UI/inspector**: who is asleep/pretending/left, cut target/roster, morning roster; no hidden transition.
- **Performance**: cuts at long spans; no minute walk; D16 periods.

### What would change the recommendation

- If the operator wants a mandatory special couple overnight flow, that reverses D14/D18; the current correction
  explicitly rejects it.
- If sleepers should remain fully present/interactive rather than out of active session, the rest-state model changes;
  the current direction says they are out, with the husband as the observing exception.
- If cuts must always be rendered pages, remove the engine-only/optional-page branch and author a cut contract for every
  cut; that increases content and may hurt pacing.
- If a multi-day `DayCycle` already provides the needed roster transition for a scenario, it can still be used, but the
  generic cut/rest-state semantics should not be hidden inside the day boundary.

## D19 — Weather and environmental state — REQUIREMENT RECORDED (mechanics open)

**Operator direction (2027-01-01, D-627j).** Include a weather component in D-627, as recommended: an optional, generic
scenario-owned environmental layer. **B-062 is legacy RP design reference only** (not the target architecture;
theme-engine coupling is not adopted). **REQ-N10 is the latest requirement notes** (dynamic/random weather, time-of-year
awareness, weather shaping available choices, dependency on the clock/calendar).

### What this settles

- **Weather is a scenario component, not a Party feature.** It is optional: a scenario may have no weather; the Party's
  one-day cool-night setting can declare a simple current condition; a multi-day/week/month/year scenario can use
  seasons and period transitions. No Party room/venue/season names in engine rules.
- **Scenario declarations:** default climate/season/time-of-year, current weather state (condition/intensity/
  description, and any selected temperature/humidity fields), and per-location/venue exposure (indoor/outdoor/sheltered/
  microclimate). The Party's garden/terrace/hot-tub contexts are weather-exposed; indoor rooms are sheltered. This is
  venue/environment data, not a separate weather scene per venue.
- **Time and authority:** weather evolves against the story clock/calendar (D16). Changes use scheduled weather events/
  fronts or event-rate rules, not a hidden per-turn random draw. An LLM may propose/extract weather as a post-generation
  observation, but the story clock/environment state and scheduled events are the authority (no LLM-only weather
  authority).
- **Effects are opportunity modifiers:** weather changes venue/activity availability and appeal and actor/named-
  background/crowd attendance choices (D17). Rain/storm can reduce an outdoor venue's appeal or availability and pull
  people indoors; a hot tub/garden/smoke/vape venue can be more or less attractive by conditions. It does not force a
  scripted move, a specific couple outcome or a page; actors still choose.
- **Public world context:** weather is a public world fact (B-174) and scene/world-state context; it may appear as a
  generic world/ambient beat. A scenario may declare a hidden/private condition only explicitly.
- **Not a theme machine:** do not import B-062's theme-marker weather direction, `WeatherSeverity` narrative gate,
  theme-affinity bonuses, pacing/intensity nudges, legacy weather widget/persistence or LLM-detection authority. B-062
  is useful for domain/feature ideas (conditions, intensity, transitions, future seasonal/microclimate ideas); the current
  D-627 design owns the weather component.
- **Generic and optional:** no weather code requires Party content; no-weather scenarios remain valid; weather does not
  become a story agent, a named witness or a character-policy participant.

### Mechanics still open

1. **Data model:** condition/intensity/description plus whether temperature/humidity/wind/precipitation fields are
   needed; a story-calendar season/time-of-year representation; how weather is stored in scenario/world state and
   persisted in the Drama journal.
2. **Weather evolution:** declared weather events/fronts, transition rates/mean-time-to-happen, duration/persistence,
   seasonal probability tables, deterministic seeds/replay. How weather is sampled when the clock skips/cuts.
3. **Location exposure:** indoor/outdoor/sheltered/microclimate fields on locations/venues; whether outdoor venues
   become unavailable or just less appealing; how "sheltered" (covered terrace, doorway) is represented.
4. **Effects on attendance/choice:** how D17's actor/named-background/crowd attendance uses weather; whether it changes
   appeal, available options, or both; how strong the effect is; no forced moves/scripts. How weather interacts with
   venue windows/activity chooser (a closed outdoor venue; a still-open but empty garden).
5. **Prompt/world beat:** which public/private weather facts the scene prompt sees; whether weather is a world/ambient
   beat; how the writer is told time-of-year/weather without authoring it as a plot script.
6. **LLM detection:** whether extraction can propose weather between scheduled states; it must not be the sole authority
   or silently override the clock; what is journaled.
7. **Season/calendar:** time-of-year/season derivation from D16; month/year semantics; whether season is a content
   declaration or derived; no wall-clock timezone/DST assumptions without a ruling.
8. **Scope boundary:** minimal D-627 weather component vs later probability tables/microclimates/history graph; no full
   B-062 import by default.

### Options

| Option | How it works | Pros | Cons |
|---|---|---|---|
| **1. Generic optional scenario weather component (recommended)** | Scenario declares climate/season/current state and location exposure; weather evolves on the clock/schedule; affects D17 availability/appeal/choice; public prompt/world fact. | Meets REQ-N10's direction; reusable across Party/Campground/long scenarios; integrates D16/D17/D18; no legacy theme coupling; optional and replayable. | New state/calendar/location fields; transition/sampling rules; actor-choice tuning; prompt/persistence/tests. |
| **2. Import B-062 wholesale** | Port B-062's enum/detection/theme markers/severity/theme affinity/pacing/intensity/UI. | Existing design and domain enumeration. | Legacy RolePlay/theme-engine coupling; narrative gates/pacing/intensity/theme affinity are not D-627's contract; LLM detection as authority; large scope and rework. Reference only (operator). |
| **3. Prose-only weather** | Let the writer mention weather, no state/calendar. | No engine work. | Cannot meet REQ-N10's time-of-year/weather→choice; no consistency, privacy/venue effects or replay; the party garden/hot tub can contradict weather. |
| **4. Theme-gate / scripted weather** | Weather triggers theme gates, pacing or forced scene changes. | Strong atmosphere. | Theme-coupled, not generic; can force scripts/dramatic weather; conflicts with D-627's scenario/actor autonomy. |
| **5. Separate global weather service** | A standalone weather simulation shared by all scenarios/sessions. | Large-scale climate continuity. | Not needed for one-session D-627; external dependency/calendar burden; hides state from scenario/replay. |

### Recommendation

**Implement the generic optional scenario weather component (option 1).** Use B-062 as a **legacy design reference** for
condition/intensity/transition ideas and REQ-N10 as the requirement notes; do not port its theme/narrative-gate machinery.
Weather is scenario/environment state driven by the D16 clock/calendar, modifies D17 venue/activity availability and
appeal and actor/background/crowd choice, is public world context in the prompt and may be a generic world beat. It must
remain optional and must not force moves, couple outcomes or story beats. Start with the minimal weather state for the
Party/Campground and add seasonal probability tables/microclimates later if needed.

### Impacts

- **Scenario/data:** scenario weather/climate/season/current state; location/venue exposure (indoor/outdoor/sheltered/
  microclimate); clock/calendar/season derivation; journal/persistence; no Party-specific fields.
- **Actor/attendance policy:** D17 venue availability/appeal and principal/named-background/crowd choice; weather is an
  additional input, not a second director; no forced relocation or couple outcome. Background counts still not a story
  agent.
- **Prompt/world state:** public weather context; optional generic world/ambient beat; time-of-year/season; no private
  knowledge leak.
- **Events/time:** weather events/fronts/transition rates on the clock; season changes on D16 periods/cuts; deterministic
  replay/seeds; LLM extraction only as proposal/observation.
- **Content/UI/editor:** scenario weather declarations and venue exposure; inspector/weather state; optional UI later;
  no legacy theme weather widget.
- **Tests:** optional no-weather; Party cool-night config; Campground/seasonal fixture; outdoor venue appeal/availability
  changes; actor/crowd ownership choices (no forced move); privacy/public world state; weather transition/season/replay;
  no theme-gate coupling; no Party branch.
- **Dependencies:** D16 (clock/calendar/periods), D17 (venue/attendance choices), D18 (weather across cuts/rest),
  B-174 (public world fact), D13 (crowd presence). B-062 is reference only.

### What would change the recommendation

- If the operator wants B-062's theme/narrative-gate weather influence, that is a separate theme-engine decision and
  conflicts with D-627's generic no-theme-gate direction; it would need explicit scope.
- If weather is only a prose texture and REQ-N10's time-of-year/weather→choice coupling is not wanted, option 3 is
  cheaper; the current requirement says otherwise.
- If a real-world calendar/timezone or global climate service is required, option 5 or a larger weather simulation
  would need its own design; not needed for the scenario prototype.
- If seasonal/microclimate probability tables become necessary for a specific scenario, add them as content/config
  extensions of option 1, not a new architecture.

---

## 5. Cross-cutting impact and risk analysis

### 5.1 Impact by layer

| Layer | D1/D2 events | D3 selector | D4 timetable | D5 activities | D6/D7/D8/D10 movement | D9 clock | D11 cleanup | D12 authoring |
|---|---|---|---|---|---|---|---|---|
| **State** | occurrence state/facts; world effects | — | day/window resolution | participation relation | location truth, movement record, hidden/off-stage | day boundary | background vs principal | — |
| **Selector** | required reservation, candidate beats | pass ordering | live opportunities | expected/actual attendance | actor movement candidates | pending/required guard | generic world lane | — |
| **Orchestrator** | event execution, effect timing | world resolution before selection | clock/day resolution | activity chooser inputs | movement commit | beat boundary/skip order | post-encounter window | — |
| **Committer/journal** | event fired/expired/blocked; effects | plan reservation | occurrence records | join/leave/close records | movement record | jump outcomes/order | migration | — |
| **Content** | scenario events/beats; world effects | — | Party/Campground schedules | expected roles/actions | authored movement beats; world beat cleanup | time skip content | generic world beats | editor fields |
| **Knowledge/facts** | silent event channels; event facts | — | — | participation facts | hidden/background visibility; no leaks | skip consequences | no public leak | inspector |
| **UI** | modes, events, occurrence state | why-this-beat | day/week view | participants | movement/cause/visibility | due/pending/blocked | classify world/ scenario/actor | editor/inspector |
| **Tests** | event ownership, ordering, required | reservation/act ordering | recurrence/day | join/leave | movement/causality/no teleport | skips/encounters | genericity/post-encounter | authoring/replay |
| **Migration** | additive events; old content | additive passes | old activities/old pins | stable ids/fact compatibility | old effects/plan records | old skip behavior | world-movement content | pack/editor |

### 5.2 Major risks and controls

| Risk | Why it happens | Impact | Control |
|---|---|---|---|
| A second story director | A separate schedule scheduler or activity-primary design chooses pages | Scenario/timetable preempts the encounter; “why this beat?” becomes split | One selector; timetable pre-pass only; required reservations inside selector |
| A timetable teleporter | Activities auto-populate expected roles; scenario world events move principals silently | Continuity/page truth breaks; guards bypassed; actors lose agency | Page-first principals; activity expected roles not commands; scenario principal movement only page/skip; background-only silent |
| Crowd that is invisible to privacy/exposure | Anonymous crowd counts not included in visible occupancy or cover/audience reads | A crowded room is treated as private; facade/display and knowledge checks are wrong | Count crowd in every visible-occupancy consumer; consumer tests; staged named-background-only first step |
| Party ends before its own morning | `breakfast` remains the closing horizon, so the scenario ends when breakfast opens | Breakfast/get-ready/leaving cannot be played; the new expectation is silently unmet | Remove breakfast’s closing tag; add a later departure closing activity; update horizon tests/auto-play cap |
| Too many micro-activities fragment the chooser | Pool/darts/bar/fireplace/smoke/vape/food each become a live ActivityArena | The chooser passes/skips many; scene candidates fragment; every amenity looks like a scene | D15 direction: props are venue/prose, not activities; social modes that need a beat are activities; test no per-amenity candidates and one due activity per beat |
| Empty party beats, a hidden cut, or a special couple flow | No quiet/cut transition, or a quiet/skip hides an active overnight cue; a scheduled `late-night`/`morning-encore` makes a special couple lane | Hours of party/social beats, or the overnight transition is silently lost | D14 direction: party social quiet, private opportunity live, no skip across a live/possible private window; D9 clamp/block; skip only empty passage; the state decides whether the encounter happens |
| Cast/prompt bloat from named extras | Adding 20 named full agents to satisfy the crowd | State/prompt cost and a name list rather than a crowd; privacy model works but the party feels like a roster | Use the operator's background-group actor with a count for random people; keep named background actors only for addressable/influential characters |
| A required beat is lost | Open encounter/finish owns the beat; window expires; no record | Scenario moment silently missing; acceptance/trust broken | Wait, record blocked with reason, inspector; author picks silent world event if it must happen |
| A montage hides a required beat | Activity pass/deferred/night skip jumps clock | Beat never plays, no record | Required beats clamp/refuse jump; pending queue; tests |
| Required beat deadlocks the clock | Engine pauses time for a required beat while encounter open | Infinite wait/denial | Do not pause; wait and block at expiry; silent world event for must-happen facts |
| Silent world change alters an open scene | Background event changes cast/cover/visible occupancy while encounter open | Frame/contract/verification mismatch; hidden interruption | World tick checks active scene; page/interruption or defer; background outside scene only |
| Hidden knowledge leak | Background/principal moves written as public facts; engine true location exposed | Character knows what they shouldn't; story break | Movement record vs fact; explicit channels; hidden vs off-stage; tests |
| Actor autonomy becomes generic/mechanical prose | Generated movement contract lacks authored nuance | Quality drops; reader sees engine, not character | Authored scenarios/overrides; generic movement only after a quality gate; authored first slice |
| Actor policy ignores hidden knowledge | Utility reads true state a character doesn't know | Characters act on omniscient information | Use current knowledge/belief views; tests for hidden evidence |
| Movement creates consent/contact | Moving to same room is treated as a scene/act | Consent gates bypassed | Movement only co-presence; existing act/consent gates remain; tests |
| Stale old sessions break | New required fields/facts read old data as missing | Replay/regression failure | Additive fields; old-session tests; explicit fact compatibility |
| Content explosion | Every actor/activity needs authored movement beats | Authoring cost; missed combinations; stale content | Generated options target; repeated content not the final model |
| Map/ordering ambiguity | World tick moves target actors simultaneously / nondeterministic ordering | Different results per run; replay fails | Deterministic order; stable target for background; `move_to` staged; tests |
| Authoring complexity | Raw JSON; modes/events/occurrences unclear to authors | Wrong mode/side effects; invalid data | Dedicated editor/validation, examples, inspector, per-mode docs |
| Performance on multi-day/large cast | Option generation/occurrence resolution per beat | Slow nights | Small bounds/caching; per-step resolution; measure before optimizing |
| Over-scoping the first slice | Trying timetable + actor autonomy + generated movement + content all at once | Design collisions, regression surface | Phase gates; thin end-to-end slice; authored movement first if needed |
| The Party prototype becomes the engine assumption | One-night / 19:00–11:00 phases, Party venue names, a 60-step cap or Party horizon hard-coded | Other scenarios (days/weeks/months/years) cannot be configured without engine work | D16 generic scenario-local timeline/period/recurrence; no Party engine branch; synthetic-scale tests; auto-play/horizon per chapter/period |
| A year is simulated minute-by-minute | No periods/compression; every occurrence/beat is walked | Hundreds/thousands of beats, performance and pacing failure | D16 period/chapter summaries/skips; occurrence resolution at scale; bounded auto-play per chapter/period |
| Weather becomes a legacy theme/narrative gate | B-062 theme markers/affinity/severity/pacing imported into the generic model | D-627 becomes theme-coupled; weather forces scripts; rework | D19 optional generic environmental state; B-062 reference only; no theme gates; D17 choices remain actor/crowd |

### 5.3 What would be proven by a series of small experiments

Before committing the full build, four prototypes would de-risk the decisions without a big-bang:

1. **Occurrence read model** — resolve the Party/Campground schedule at several clocks and days; prove windows,
   recurrence, due order and required/blocked state with no selection change.
2. **Required-beat reservation** — inject a required scenario beat into a test selector with an open act/finish/route
   and an activity montage; prove it waits/blocks and never steals ownership. This is the highest-risk interaction.
3. **Movement record baseline** — convert the existing movers and replay a session; prove no behavior change and no
   knowledge leak. This is the shared-primitive risk.
4. **Actor option + movement page** — one authorized actor movement through the one selector/manager, with a scenario
   cue/available activity; prove the option, utility, page, record and encounter rules. This is the autonomy proof.

If those four are green, the remaining work is content/editor/cleanup rather than a second architecture.

---

## 6. Recommended package — and what happens if you choose otherwise

### 6.1 If I had to recommend one direction

This is a recommendation, not a ruling:

1. **D1/D2:** scenario event (world occurrence) with optional page; scenario beat/page-bound event; silent, candidate
   and required per-event modes; silent events own their effects, required beats wait and block, no silent conversion.
2. **D3:** one selector; timetable/world pre-pass; activities only play/pass/skip/deviate/montage; required beats are
   reservations; no preemption of open encounters.
3. **D4:** extend `ScenarioSetup`; keep activities; add scenario events; code-level occurrence read model; scenario-
   declared periods/recurrence (D16), with the Party's one-day daily windows as the prototype; events one-shot unless
   declared; v1 no new catalog kind.
4. **D5:** activities are opportunities; expected roles are expectations; actors choose; background from scenario
   events; stable ids; join moves, leave/close do not.
5. **D6/D7/D8/D10:** target hybrid actor options + authored/generic page movement; page-first principals, background
   silent; movement record plan/journal first, facts on demand; atomic, reachable, no in-transit, deterministic order;
   `move_to` staged. Authored movement as a first proof.
6. **D9:** event resolution at beat boundaries, due order; required beat clamps jumps; silent events in intervals in
   order; no silent change to an open scene's cast/cover; no clock pause.
7. **D11:** generic world-beat lane stays; Party-specific movement migrates to scenario/actor layers; post-encounter
   window preserved; background world-managed.
8. **D12:** staged thin slice; authoring/inspector alongside; additive replay-safe changes; no converter/DB changes
   without need; operator session acceptance.
9. **D13/D14/D15:** D13 is the operator's background-group actor with counts, reusable and not story-important, kept
   separate from named background actors and distributed across venues, not one roving unit; D14 is corrected to no
   special couple flow/private lane — others leave/bed/asleep and are out; the husband may pretend sleep; a cut scene/
   time shift (D18) reaches breakfast; D15 treats pool table, dartboard, bar and other fine props as venue/prose
   affordances rather than activities.
10. **D16:** the whole model is generic and scenario-configurable — each scenario owns its venues, activities and
    timeline; the Party is a one-day implementation prototype; other scenarios can span several days, a week, a month or
    a year. Timelines declare periods/chapters, recurrence and horizon; long spans compress through summaries/skips;
    the engine has no Party one-night hardcode.
11. **D17/D18:** D17's venue-attraction model gives principals, named background actors and distributed crowd counts
    real venue choices with per-session variation and emergent clumps; expected roles do not exclude principals. D18 is
    the generic cut-scene/time-shift and rest/leave-state transition: people leave or go to bed and are out; the
    husband may pretend sleep; stayers are at breakfast; a cut to morning is explicit and journaled, not a Party night
    skip or special couple flow.
12. **D19:** optional generic scenario-owned weather/environment: climate/season/current state, venue exposure,
    clock/calendar-driven evolution, D17 availability/appeal/choice effects, public world context. B-062 is legacy design
    reference only; REQ-N10 is the latest requirement; no theme markers, narrative gates, theme affinity, pacing/
    intensity nudges or LLM-only authority.

### 6.2 If the operator chooses the main alternatives

- **Separate schedule scheduler (D3):** scenario/timetable can guarantee events, but the encounter/no-preemption rules
  must be explicitly rewritten; two page-choice paths and more test/inspector complexity. Do not combine with the
  current encounter invariants silently.
- **All scenario beats required (D2):** stronger scenario timing, but the schedule becomes a story director; must
  decide how it coexists with open encounters and whether it may preempt. Expect rules changes, not just code.
- **Activity auto-population (D5):** simpler attendance, but principal teleports; it conflicts with page-first. If
  chosen, either accept silent principal moves or make every auto-population a page/skip.
- **Timetable silent principal movement (D7):** the simplest world simulation, but it contradicts page-first and the
  existing guards; a new trust/knowledge model is required. Not recommended if the current page contract stays.
- **Facts for every movement (D8):** queryability improves, but knowledge/visibility and fact volume become a bigger
  design; expected to need explicit channels and tests for every move.
- **In-transit (D10):** better travel simulation, but a second presence state and large cross-system changes; a
  separate project, not a v1 detail.
- **Generated movement immediately (D6):** true autonomy sooner, but the generic contract/prose and movement model need
  to be designed together; authored movement first is a safer proof.
- **New Timetable kind (D4):** reusable schedule asset, but a new catalog kind/pin/seed/migration; only worth it if
  reuse is real.
- **Named-only Party population (D13, if the operator changes the ruled direction):** no crowd primitive, but each
  extra person is a full agent/character and the house's density is limited by the cast; safe for privacy/knowledge.
- **Wholesale B-062 weather (D19 alternative):** port legacy theme markers, weather severity/narrative gates, theme
  affinity, pacing/intensity nudges and UI; rich weather-atmosphere, but it couples D-627 to the legacy theme engine and
  is not the current requirement. Reference only.
- **Prose-only weather (D19 alternative):** no weather state/calendar; cheaper, but fails REQ-N10's time-of-year and
  weather→choice coupling and cannot keep venue/garden/hot-tub state consistent.
- **A special couple overnight lane (D14, if the operator reverses the correction):** a scheduled private opportunity
  for wife/other; simpler to guarantee an encounter, but the operator has explicitly rejected a special rule/flow. The
  current direction is ordinary privacy from others leaving/bedding plus the generic cut (D18).
- **Scripted clumps or single-group relocation (D17, if chosen):** a scenario can force everyone to a venue or move one
  crowd unit; simpler clumping, but contradicts free choice, distributed presence and per-session variation.
- **Render every cut as a full page (D18 alternative):** strong narrative continuity, but every cut needs a contract and
  long-span cuts may become page-heavy; engine-only/optional cuts remain possible.
- **Amenity-level activities (D15):** every pool/darts/bar/fireplace/smoke/vape/food/drink entry is a live
  ActivityArena; more explicit, but fragments the chooser and makes every amenity a scene candidate.

### 6.3 Decision dependencies

- **Before schema work:** D1, D2, D4, D5 and D16 (at least their data shapes); the timeline/period model must not assume
  the Party's one-day shape.
- **Before selector work:** D2, D3, D9 and the exact required/blocked/skip semantics.
- **Before movement implementation:** D5, D6, D7, D8, D10 and D17 (venue choice/attendance/crowd distribution); D9 for
  boundary order; D12 for the first slice.
- **Before content migration:** D11 and the chosen actor movement rendering (D6), plus the accepted engine slice;
  **D13/D14/D15** for the Party population, overnight/morning and activity granularity; **D16** for the scenario/timeline
  shape beyond the Party prototype; **D17/D18** for venue attraction/distributed crowd and cut/rest states; **D19** for
  the weather/environment component and its clock/venue integration.
- **Before UI/editor:** D4/D12 and the event/movement vocabulary; the editor should not hard-code a shape that later
  changes.

---

## 7. What I would ask the operator to decide first (written answers, no widget)

The order that unlocks the most work with the least wasted effort:

1. **D1/D2** — are we building a scenario **event** (world occurrence) and a scenario **beat** (page-bound), with
   per-event silent/candidate/required force? This determines the data model and the selector.
2. **D7** — is page-first/no silent principal movement the rule? It determines what the timetable/activity is allowed
   to do and how the movement guards must change.
3. **D3** — one selector or a separate scheduler? It determines whether the encounter/no-preemption rules need to be
   rewritten.
4. **D5** — are activities opportunities with actor choice, or attendance commands? It determines the participation
   model and the role of expected roles.
5. **D4** — where does the timetable live and how does it recur? It determines the schema and authoring.
6. **D6/D8/D10** — authored vs generated movement first, record representation, and movement constraints.
7. **D13/D14/D15** — for the Party specifically: distributed background group counts, the corrected overnight (no
   special couple flow; people leave/bed; cut to morning), and venue/prose granularity. D13's crowd counts affect
   privacy/exposure; D14/D18 change the end-of-night design.
8. **D16** — the cross-cutting generic requirement: scenario-configurable venues/activities/timelines and time scales
   from a one-day Party prototype to multi-day/week/month/year scenarios. D16 must be settled before the timeline schema
   is locked, and before claiming the Party design is generic.
9. **D17** — venue attraction/attendance: how principals, named background actors and distributed crowd counts choose
   venues, vary per session, and clump/empty locations; expected roles are not exclusions; no single-group relocation.
10. **D18** — cut scenes/time shifts: how people leave/bed and are out, the husband's pretend-sleep, the cut to the
    next morning, stayers at breakfast, and generic cuts for other scenarios.
11. **D19** — weather/environment: optional generic scenario weather, season/time-of-year, venue exposure, clock/event-
    driven transitions and D17 attendance effects; B-062 reference only and REQ-N10 latest requirement; no theme gates.

A written answer of a few sentences per decision is enough; the analysis above is meant to give the consequences, not
to force a binary.

This document does not change the engine, content, pack, database or sessions. Nothing here is a ruling. The previous
D-626 is withdrawn.
