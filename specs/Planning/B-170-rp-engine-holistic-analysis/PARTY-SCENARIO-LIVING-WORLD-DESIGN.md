# The Party as a living night — scenario requirements and design proposal

**Status: discussion draft — 2027-01-01.** The expectations below are the operator's direct input (the message beginning
“here are some expectations…”, 2027-01-01). They are recorded as requirements. D13's concept (background group actor
with count; D-627a), D14's overnight/morning direction (private opportunity, next-day breakfast and optional morning
choice; D-627b) and D15's prose-affordance direction (pool/darts/bar are venue/prose, not activities; D-627c) are ruled;
their mechanics and the other design choices remain open. The previous D-626 baseline was withdrawn; no question-widget
answers are treated as decisions.

Companion documents:

- [WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md](WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md)
- [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md)
- [WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md) — the full options, pros/cons,
  recommendations and impacts, including the new D13–D15.
- [WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md)

---

## 1. The expectation, recorded

`[operator]` The Party must feel like a populated house, not the eight listed cast members:

- The party has **more people than the named actors**. The existing background actors can remain; the scenario needs
  other people, and they **arrive**.
- The **living room is the gather spot**.
- The house has other places where people go and do party things:
  - the **kitchen** has food and drinks;
  - there is a **table for playing cards**;
  - a **side place where some people may dance**;
  - the **hot tub** — people come and go;
  - the **game room** — a more serious card-player table, pool table, darts, bar and fireplace; people come and go;
  - the **garden** — air, smoking and vaping; people come and go;
  - a **buffet** is served at a certain time.
- The **night winds down**, guests start to leave, the areas are still active but with fewer people, and people go to
  bed.
- There is an **overnight period where people are not active**.
- The **morning** has breakfast and getting ready to leave the house.

**D14 clarification (2027-01-01, direct follow-up).** The “overnight period where people are not active” is the
party/social crowd; the main point of the overnight is the wife + other man being alone for an extended period to have
sex, with the session/state deciding whether it happens. Breakfast is the next-day “what happened”; a wife who wants one
more encounter may seek the other man before leaving, while other wife types may return to regular life. This is
character-driven, not a fixed branch.

These are content/narrative expectations, not yet exact times, counts, names or mechanisms.

---

## 2. What the current Party has

All claims in this section are `[code]`/`[code/content]`.

### 2.1 Cast

The Party setup currently has eight cast members: four principals (wife, husband, two other men) and four background
actors (Graham the host, Priya, Marcus, Dana). `[code/content]`

- Background actors are full `CastMember`/`AgentRuntime` entries with a character definition, a name and a location. They
  are not anonymous counts. `[code]`
- The `guests` expected role is resolved to background agents by `ArenaSchedule`; the engine has no separate crowd
  count. `[code]`
- The existing generic guest-arrival/departure Storylets
  ([`world.guest-arrives`](../../../content/drama/Storylet/world.guest-arrives.md),
  [`world.guest-departs`](../../../content/drama/Storylet/world.guest-departs.md)) only render a `scene-beat` fact; they
  do not add or remove background people or change locations. `[code/content]`
- The eight cast members listed in the scenario are therefore fixed at creation. Adding people is either a content
  change (more cast members) or a new population mechanism. `[code]`

### 2.2 Activities and timetable

The current Party activity list:

| id | place | window | tags |
|---|---|---|---|
| `drinks` | living-room | 19:00–01:30 | social, drinks, conversation |
| `terrace` | garden | 20:00–01:00 | social, air, quiet |
| `buffet` | kitchen | 20:30–21:30 | social, food, standing |
| `cards` | game-room | 21:30–00:30 | social, cards, distraction |
| `hot-tub` | hot-tub | 22:30–02:00 | water, privacy, undress |
| `turn-in` | guest-room | 23:00–03:00 | private, night, sleep |
| `late-night` | guest-room | 02:00–06:00 | private, night, unhurried, full-ladder |
| `breakfast` | kitchen | 07:00–09:00 | morning, reality, consequence, closing |

`[code/content]` The current list covers a drinks gathering, garden air, buffet, cards, hot tub, bed, late night and
breakfast. It does **not** have separate activities for casual cards, dancing, kitchen food/drinks (outside the buffet),
garden smoking/vaping, or the morning “getting ready to leave” period. **Pool, dartboard and bar are not supposed to be
separate activities** — they are venue/prose affordances (D15); the game room's social activity is the card/game-room
mode. `[code/content]`

The activity model supports concurrent activities and multiple activities at the same location, but each `ActivityArena`
has one location and one window. `[code]`

The room graph is also a gap in part. The current game-room description authors a pool table, card table, low couch and
small bar; it does **not** author darts or a fireplace, while a fireplace is authored in the living room. The operator's
D15 direction says pool table, dartboard and bar are **prose/venue affordances**, not activities. If the game room's
prose should include darts or a fireplace, add them to the venue description/affordance data (and, only if needed, to
the room-graph state) — do not create separate `ActivityArena` entries. The existing pool/card/bar cover objects in the
room graph remain stateful venue affordances and are not activities. `[operator; code/content]` The living room's
fireplace and long dining table are already authored; a dance side area is not an explicit activity/zone yet. `[code/content]`

The garden's current activity is an air/quiet `terrace`; smoking/vaping are not explicit activities or affordances.
The kitchen has a buffet and breakfast windows but no all-evening food/drink activity. `[code/content]`

### 2.3 The Party's clock, horizon and overnight

- The Party timeframe is 19:00 to 11:00 (960 minutes), `chapterUnit: night`, one chapter. `[code]`
- The `breakfast` activity carries `closing`. `CompletionCheck.HorizonMinuteOf` sets the scenario horizon to the opening
  of the earliest closing-tagged activity; for the Party that is **07:00**, when breakfast opens. The scenario therefore
  ends at breakfast's opening, not after breakfast. `[code]`
- `DayCycle.NightSkipMinutes` returns 0 for a non-multi-day (`chapterUnit: night`) timeframe. The Party does not get the
  multi-day night skip. `[code]`
- The auto-play cap is 60 steps; the existing horizon test is built around reaching the 07:00 horizon. `[code]`
- The current `late-night` activity is an active private activity 02:00–06:00 and is the existing base for the
  operator's main overnight opportunity (wife + other man alone). Its expected roles currently include the husband, so
  the pair-alone reading needs review. There is no designed social-party quiet/private transition and no morning
  encounter opportunity. `[code]`

### 2.4 The current world-beat lane

The generic world/background beats are Storylets (world initiator) and are not scene/event scheduling. The Party's
movement beats are global Storylets that name Party activities/places (cards, garden, terrace, game room), and their
guest arrival/departure beats are narrative-only. `[code/content]`

---

## 3. The gaps this exposes

| Requirement | Current gap | Why it matters |
|---|---|---|
| More people, arrivals | Four fixed background actors; no crowd; guest arrival beats are narrative only | The living house has no population beyond the named cast |
| Living room gather | `drinks` is the closest activity, but arrival/gather is not a scheduled event/population placement | Arriving people need a shared hub, and the story needs to know who is there |
| Kitchen food/drinks | Only `buffet` and `breakfast`; no all-evening food/drink activity | The kitchen is described as a place people go, not just a timed buffet |
| Casual card table | Only the game room's `cards` | Missing the casual table separate from the serious game room |
| Dance side place | No activity/zone | Missing a party activity and a place |
| Game room affordances | `cards` exists; pool/card/bar are room-graph cover objects; no darts/fireplace in the prose; these are venue/prose affordances, not activities | The room's character should be in its description/affordances; pool/darts/bar should not become separate activities (D15) |
| Garden air/smoke/vape | `terrace` is an air/quiet activity | Smoking/vaping and the come-and-go garden are not represented |
| Buffet served | `buffet` window exists, but no scheduled serving event/beat | The serving moment is not a scheduled occurrence |
| Wind-down/leaving | No population change or event | The user explicitly wants guests to leave and areas to stay active with fewer people |
| Bed/overnight | `late-night` exists as a private activity, but its expected roles include the husband; no party-social quiet/private lane transition is designed; no morning after-action/encore opportunity | The overnight's main point (wife + other man alone) and the party-quiet transition are not represented; the morning choice is missing |
| Morning breakfast and leaving | Breakfast is the **horizon** (ends the night at its opening) | The user expects breakfast and getting ready to leave to be played, not cut off |
| Background privacy | Named background agents count as visible occupants; a background group actor would need the same | A full house cannot use private-space rules that ignore the crowd |

The last row is the biggest architectural one. A **background group actor** (the operator's direction, D13) must count as
visible occupancy for privacy/exposure/visibility, like a present actor, while having no personal beliefs or story
influence. Named background actors already count as agents; the group actor must be integrated without turning it into
a named character or an individual knowledge-holder. This is **D13** in the decision analysis.

---

## 4. Proposed Party model

**PROPOSED.** The engine adds no Party-specific branch. The Party is described with the generic event/activity/timetable
model plus a background-population layer. The exact mechanisms are the open decisions D13/D14/D15; D13's concept
(background group actor with a count, reusable, story-unimportant, distinct from named background actors) is the
operator's direction.

### 4.1 Venues, activities and affordances

The recommendation is **major social activities as activities; fine amenities as venue affordances**:

| Venue | Social activities (major) | Venue affordances / tags | Notes |
|---|---|---|---|
| **Living room** | gather/drinks (hub), casual cards, dancing | music, seats, side dance area | The gather spot and the arrival hub. A side dance area can be a distinct location if it needs different privacy, otherwise an activity at the living room. |
| **Kitchen** | food/drinks, buffet (timed), breakfast (morning) | food, drinks, standing table | Buffet at a scheduled time; all-evening food/drinks separate from the timed serving. |
| **Game room** | serious cards (the social mode) | pool table, darts, bar, fireplace | **Pool/darts/bar are prose/venue affordances, not activities** (D15). One game-room social activity; the props give the prose things for actors to be doing. The pool/card/bar room-graph cover objects remain stateful venue data, not activities. |
| **Garden** | air/smoke/vape | air, smoking, vaping | One activity is enough for the garden's party purpose; the three modes are tags/affordances. |
| **Hot tub** | hot-tub | water, privacy, undress | People come and go; hot tub is a venue with a live activity window. |
| **Guest room / bedrooms** | turn-in, `late-night` (the primary private opportunity), optional `morning-encore`, sleeping | beds, doors | The wife+other private opportunity lives here; the pair-alone role/privacy review is required. |
| **Morning** | breakfast (“what happened”), optional state-gated morning encounter, get-ready, leaving | kitchen/living room, coats, door | A later closing/departure horizon; see D14. |

**Why not one ActivityArena per amenity?** The activity chooser scores one due activity per beat, and each activity is a
candidate for a scene. A separate entry for pool, darts, bar, fireplace, smoke, vape, etc. would fragment the chooser and
make every amenity a scene candidate. Major social modes get activities; the room's finer detail is content/venue
affordance and can be described in any scene at that venue. `[spec/inference]`

**Multiple activities per venue** are allowed by the current data shape. The `ActivityArena` location field can point
several activities at one room. The engine/chooser must not assume one activity per location. `[code]`

**Dancing side place**: if it is a separate room with its own privacy/visibility, add a location. If it is a side area of
the living room with the same privacy, model it as a living-room activity/zone. This is a content/venue decision, not an
engine branch. `[inference]`

**Buffet**: the buffet is an activity window in the kitchen; the serving time is a scenario event. The activity can be
live for the serving window; the event can shift background crowd and optionally supply a page beat. The activity itself
does not move people. `[spec]`

### 4.2 The background population

**Operator direction (2027-01-01, D-627a; direct message).** The extra partygoers are a **background actor that
stands for random people and the amount of people**. The pattern is reusable in other scenarios — for example, Campground
people at the beach or fire pit. This actor is **not important to the story**; it is different from **named background
actors**, who may or may not have influence.

What this means for the Party:

- The **background group actor** is the anonymous population abstraction: it has a count, a label/tags, a
  location/area and an active/sleeping/away state. It is not a named character.
- The **existing named background cast stays separate** (host, Priya, Marcus, Dana, and any named guest the scenario
  adds). They keep names/character definitions and possible story influence. The group does not replace them and the
  two must not be double-counted.
- The group is **not a story agent**: it is not a storylet initiator, character-policy agent, personal-belief holder or
  named witness; it is not the actor the manager makes proposals for. It may satisfy guest/background *presence* for
  activities/rooms, but it does not carry named-role consent/knowledge or story influence.
- The group is still **world presence**: it must count wherever the engine asks who is at a place, whether the pair are
  alone, or what the room looks like. A crowded room cannot be treated as private. This is the main shared-primitive
  integration and consumer-audit cost.
- The pattern is **generic**: the Party declares groups per venue/area (living room, kitchen, game room, garden, hot
  tub); the Campground declares groups at the beach and fire pit. No Party-specific engine branch.
- **Arrival/departure/movement of the group** are scenario events (authored count/move changes). The group is not an
  autonomous AI; the people “come and go” because the timetable/scenario moves/changes the count. The living room is the
  arrival hub for the Party. Named background actors remain their own agents.
- The group can be **zero/inactive** or sleeping/away overnight (D14). It moves as one group record with a count, not as
  one `moved` fact per anonymous person. If a group enters/leaves an open scene's visible occupancy/cover/audience, the
  D7/D9 page/interruption/wait rules apply.
- **Instance shape:** one group actor per venue/area is the recommended shape (the party's per-room groups; the
  campground's beach/fire-pit groups). A single global group with one location cannot represent people in several
  places at once; a split-pool abstraction is a later alternative.
- **Page/prompt:** the scene may say “about a dozen unnamed guests are in the living room”, never invent named group
  members or individual interiority. The group count/label is scene context.

**Mechanics still open:** special background-group actor kind vs separate crowd population state; per-venue group
instances vs a split pool; how a group satisfies `guests`/background activity presence; movement/count events;
privacy/exposure/occupancy consumer integration; group count levels/description in the prompt; whether a group can be
bound to any role beyond background/guest presence. The decision analysis D13 records the options and impact; the
concept (group actor with count, reusable, story-unimportant, distinct from named backgrounds) is ruled.

**Existing named background actors stay.** The current Party's four named backgrounds are not replaced by this
pattern; they remain the named/influential layer. The group actor fills the random crowd layer.

**Arrival and departure.** Guest arrival is a scenario event, not a generic narrative beat:

- At the start, the living room is the gather point. Existing named background actors plus group counts are there.
- `guests.arrive`/group-count events add guests to the living room (or a named area) at scheduled times.
- `guests.leave`/wind-down events reduce the group counts; activities can stay live with fewer people.
- Group arrival/departure may be silent (background changes) or a page beat (the host greets arrivals, the last guests
  leave). The author chooses per event.
- No principal is silently moved by the arrival event; principals choose/follow the page/skip movement rules (D7).

**Distribution and "people come and go".** Recommended v1: authored group count/move events at milestones (arrival,
buffet, wind-down, bed, morning), with no new background AI. A deterministic activity-attraction policy that distributes
groups by activity draw/tags is a later option if authored shifts are insufficient. The group is generic, so the same
pattern serves the Campground beach/fire pit.

### 4.3 Time phases and a strawman event schedule

**PROPOSED timings — illustrative only; exact times/counts are content choices.** The point is the structure, not the
clock values.

| Phase | Approx. clock | Live activities | Scenario events / population |
|---|---|---|---|
| **Arrival / gather** | 19:00–20:30 | `drinks`/gather in living room; kitchen food/drinks | existing named background + guests; `guests.arrive` waves, living room |
| **Buffet / spread** | 20:30–21:30 | buffet (kitchen), casual cards (living room), dancing (living room side), terrace/garden air, cards (game room) | `buffet.served`; crowd shift to kitchen; activity windows open |
| **Peak party** | 21:30–01:00 | game room serious cards (pool/darts/bar/fireplace as prose props), hot tub, garden, dancing, kitchen, living room | no forced script; activity windows and crowd flow |
| **Wind-down** | 01:00–02:00 | all areas still active, fewer people | `guests.start-leaving`; group counts fall; some windows close |
| **Bed / overnight** | 02:00–06:30 | party social venues closed; **wife + other man private opportunity** is the central live lane (`late-night` base) | `party.turns-in`; social group sleeping/away; no party activity; no whole-house skip; no forced encounter |
| **Morning** | 07:00–10:30 | breakfast (kitchen), optional state-gated wife+other opportunity before leaving, get-ready/leaving | `morning.breakfast` (next-day what happened); breakfast/get-ready; optional morning encounter; departure |
| **End** | ~10:30 | departure window | later closing/horizon; scenario ends |

The user's expectation is a **phase structure**, but the engine should not have a hard-coded Party phase enum. The phases
are the overlap of activity windows, scenario events and group counts. The engine only knows activities, events and the
clock. `[spec/inference]`

**Event list (strawman):**

- `party.guests-arrive` — one or more scheduled occurrences; adds named/crowd guests in the living room; may be silent or
  a page.
- `party.buffet-served` — scheduled at the serving time; opens/announces the buffet; may shift crowd to kitchen; optional
  or required page.
- `party.guests-start-leaving` — wind-down; reduces crowd, optionally closes some activity windows; may be silent or a
  page.
- `party.turns-in` — sends the social party/background groups to bed or away and closes the party social venues; it must
  not close the wife+other private opportunity. May be a page.
- `party.social-quiet` — the party/social layer becomes inactive/sleeping/away; the wife+other private opportunity
  remains live. **No whole-house quiet, no blanket skip across the private lane.** A skip is only for empty passage or
  after the opportunity. See D14.
- `party.breakfast` — opens breakfast the next day; the crowd/guests who stayed appear; this is the “what happened”
  after-action, may be a page.
- `party.morning-encore` (optional/state-gated; activity or scenario beat) — a wife+other opportunity before leaving for
  a wife who wants one more encounter; not forced and not a hard-coded type. The other wives may close and return to
  their regular life. The author may place this after breakfast and before departure.
- `party.get-ready` / `party.leaves` — getting ready and departure; the final closing/horizon **after** breakfast and
  any morning encounter opportunity. See D14.

The author can decide each event's **silent / candidate / required** form under D2. The Party should use silent events
for background crowd changes and reserve required page beats for the moments the scenario wants to show. A dinner/buffet
announcement or last-guests scene can be a page; not every guest has a page. `[inference]`

### 4.3.1 Strawman activity declarations

These are **illustrative content choices**, not ruled times. They show the shape of the Party's activity list. The
current times are kept where they already exist; proposed additions are marked.

| Proposed id | Venue | Window (wall clock) | Activity | Note |
|---|---|---|---|---|
| `drinks` | living-room | 19:00–01:30 | gather/drinks | existing; the hub |
| `kitchen-food` | kitchen | 19:00–01:30 | food and drinks | proposed; separate from the timed buffet |
| `casual-cards` | living-room | 20:00–01:00 | casual card table | proposed; distinct from the serious game room |
| `dancing` | living-room side | 21:00–01:30 | dancing | proposed; zone/location decision (D15) |
| `buffet` | kitchen | 20:30–21:30 | buffet | existing; serving event at 20:30 |
| `serious-cards` | game-room | 21:00–02:00 | serious card table / game-room social mode | proposed; replaces/extends `cards`; **one game-room activity**; pool/darts/bar/fireplace are prose/venue affordances, not activities |
| `garden-air` | garden | 20:00–01:00 | air/smoke/vape | existing `terrace` renamed/retagged or kept as `terrace` |
| `hot-tub` | hot-tub | 22:30–02:00 | hot tub | existing |
| `turn-in` | guest-room | 23:00–03:00 | bed/turn-in | existing |
| `late-night` | guest-room | 02:00–06:00 | wife+other private opportunity | existing base for the overnight; **central, not an optional exception**; review expected roles so the intended pair-alone opportunity is truthful (current roles include husband) |
| `morning-encore` | private room/guest-room | before leaving (illustrative 08:30–10:00) | optional wife+other morning encounter | proposed; **state-gated, not type-gated**; some wives take it, others return to regular life; the other man must be available |
| `breakfast` | kitchen | 07:00–09:30 | next-day “what happened” breakfast | existing; **remove the `closing` tag** per D14; morning after-action |
| `get-ready` | living-room/kitchen | 09:00–10:30 | getting ready to leave | proposed |
| `leaving` | hall/living room | 10:30 | departure/closing occasion | proposed; the new later horizon |

**Proposed scenario events (illustrative):**

| Event | Approx. time | Candidate form | Effect (sketch) |
|---|---|---|---|
| `guests.start-arriving` | 19:00 | silent/candidate | existing named background + first arrivals at living-room |
| `guests.arrive` (waves) | 19:00–20:30 | silent/candidate | add named/crowd guests to living-room |
| `buffet.served` | 20:30 | candidate/silent | announce/serve; kitchen/buffet activity; crowd shift |
| `party.winds-down` | 01:00 | silent/candidate | crowd decrease; some guests leave; areas stay active |
| `party.turns-in` | 02:00 | silent/candidate | party venues close; guests/principals to bed/guest rooms |
| `party.social-quiet` | 02:00–06:30 | silent/world window | social party inactive/sleeping/away; **private wife+other opportunity remains live**; no whole-house skip; skip only empty passage |
| `party.breakfast` | 07:00 | candidate/silent | breakfast activity; awake/staying guests; next-day “what happened” |
| `party.morning-encore` (optional) | before leaving | candidate / state-gated | wife+other one-more-encounter opportunity; not forced; no hard-coded type |
| `party.get-ready` | 09:00–10:30 | candidate | get-ready activity; guests/principals preparing to leave |
| `party.leaves` | 10:30 | closing/horizon | departure; scenario closes |

No counts or exact times are fixed here; the table is the recommended shape, not content approval.

### 4.4 Background crowd at the venues

A simple picture of the intended state at a peak:

- **Living room** — the hub; most arrivals start here; drinks/gathering; some dancing/casual cards.
- **Kitchen** — food/drinks all evening; a burst at the buffet; some people remain/return.
- **Game room** — the serious card table as the social activity; pool/darts/bar/fireplace as prose/venue affordances; people come and go.
- **Garden** — air, smoking/vaping; a quieter crowd; people come and go.
- **Hot tub** — a smaller group; open later; people come and go.

The engine does not need to simulate individuals to produce this. Named principals choose; named background actors are
moved/authored; background group counts are shifted by events. The living room is the gather point because arrivals add
there and it remains the central activity. `[inference]`

### 4.5 Overnight and the morning horizon

Two linked issues:

**A. Overnight: the private opportunity, not a dead or empty period (operator direction, D-627b).** The operator has
made the purpose explicit: the main point of the overnight is the opportunity for the **wife and the other man to be
alone for an extended period to have sex**. Whether she does is up to the session and what has happened up to that
point. The “people not active” part is the party/social crowd, not the private lane.

- Party venues, social activities and background group actors go inactive/sleeping/away. The wife/other private
  opportunity remains the central playable lane; it is not an optional exception.
- The current `late-night` activity (02:00–06:00, guest-room, private/night/unhurried/full-ladder) is the base for that
  opportunity. Its current expected roles include the husband; the Party design must review that so “wife and other man
  alone” and the intended pair-specific opportunity are truthful. The husband may be elsewhere/asleep/in the house; he
  is not automatically part of the private scene.
- The engine should **offer** the opportunity and let the session's state, facts, relationship and prior beats decide
  whether she engages. It must not force the encounter and must not script “she will”. If she is not willing, the
  encounter simply does not happen; the night/morning continues.
- The party-quiet event/quiet window closes party venues/groups; it must **not** close or skip the private opportunity
  while it is live or possible. The earlier “whole-house quiet” reading (no private lane) is rejected by this direction.
  A time skip is only for empty passage (or after the opportunity); it is not a blanket overnight skip. A within-night
  quiet/skip mechanism is still needed for the truly empty part, but it must not skip a live private activity.
- The private activity can outlive its clock window (the existing rule that a scene may outlive a slot); breakfast is
  the next day.

**B. Breakfast is the next-day “what happened” and the morning choice.** Breakfast is not just the night's horizon; it
is the morning-after scene. The operator's expectation:

- A wife of the “slut wife” disposition may want **one more encounter with the other man before leaving**. Other wife
  types may decide “that was fun last night, but back to my regular life with my husband.” This is a
  **character-driven outcome**, not a hard-coded type/branch: it should arise from existing state, personality,
  relationship, knowledge and what happened, and some sessions should take the encore while others decline and return
  to ordinary life.
- Make the morning private opportunity a real, state-gated option for the wife and other man before departure (for
  example a before-leaving private window/activity or an authored morning beat). The other man must be present/available;
  the husband's knowledge, stance and location matter. The opportunity competes with breakfast/departure; it is not
  forced. The exact order of breakfast and an encore is content-specific.
- Breakfast and the morning as a whole must be **playable**, not cut off at breakfast's opening. The current content tags
  `breakfast` as `closing`; `CompletionCheck.HorizonMinuteOf` takes the earliest closing activity's opening as the
  finish, which would end the scenario at 07:00. Remove `closing` from breakfast and add a later closing
  departure/get-ready occasion (for example ~10:30) **after** breakfast and any morning encounter opportunity so the
  morning choice can be played. The exact times are content choices and must fit the 19:00–11:00 span and the auto-play
  cap.
- The morning “what happened” should use the night's committed facts/knowledge/stance; it must not run a fixed four-line
  script or assume an encore. No hard-coded “slut wife” branch; the existing character presets and state should produce
  the difference. `[operator; code/spec]`

This is a **real change to the Party's previous design**: the old `late-night` window was an optional private lane and
breakfast was the horizon; the new direction makes the private overnight the main opportunity and breakfast the
next-day after-action/choice. It must update the existing horizon/auto-play tests and docs, not merely add a morning
activity.

### 4.6 What the page should know

When a scene is staged at a venue, the writer needs to know:

- the venue's live social activities (cards, dancing, food, smoke, etc.) and its prose/venue affordances (pool table,
  dartboard, bar, fireplace, etc.) — the latter are not activities;
- how many named background actors are present;
- the background group count/label at the venue, clearly anonymous (if the group actor is used);
- who is a principal and who is background;
- the activity the beat is about, and the others that are going on in the same room.

The page must not invent named crowd members as if they were cast agents, and a group count must not make an anonymous
person a knowledge-bearer. The engine's prompt sections should render this as world/scene context, not as a cast list of
20 names. `[inference]`

The activity chooser and storylet selector still decide the beat. A venue with five activities does not give five beats
per step; the chooser/selector pick the moment. The visitor/attendee logic is D5/D6/D15, not a new scheduler.

---

## 5. New decisions this input creates

The generic decision analysis now includes:

- **D13 — Background group actors for random people and their count.** The operator's direction: a background group
  actor with a count, reusable across scenarios, not story-important, distinct from named background actors; arrival/
  departure/count distribution; privacy/exposure/knowledge integration; mechanics still open.
- **D14 — Overnight intimacy, next-day breakfast and the morning choice.** The operator's direction: the overnight's main
  point is the wife + other man private opportunity (state decides, not forced); the social party goes quiet, not the
  private lane; breakfast is the next-day “what happened”; an optional state-gated morning encore/return-to-life choice;
  no hard-coded type; horizon after breakfast/morning; auto-play/timeframe consequences.
- **D15 — Venue/activity granularity.** The operator's direction: pool table, dartboard and bar are prose/venue
  affordances, not activities; fine props are venue description, while social modes that need a beat/choice remain
  activities. Stateful room-graph cover objects stay venue data. The dance side place, the social-mode activity list and
  the venue prose authoring mechanics remain open.

Each has options, pros/cons, a recommendation and impacts in
[WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md).

### 5.1 Recommendation summary (not rulings)

- **D13:** implement the operator's background group actor with a count (reusable, story-unimportant, distinct from
  named background actors); mechanics to settle are the entity kind, per-venue instances, presence/privacy integration
  and count distribution. Existing named background actors stay.
- **D14:** no engine phase enum; use activity windows + scenario events. The overnight is the wife+other private
  opportunity, with the social party quiet; no whole-house quiet and no skip across the private lane. The opportunity is
  not forced; the session's state decides. Remove `closing` from breakfast; make breakfast the next-day after-action;
  offer an optional, state-gated morning encounter/return choice; place the closing horizon after breakfast/get-ready/
  morning. The `late-night` expected roles need review for the pair-alone opportunity.
- **D15:** pool table, dartboard, bar and other fine props are venue/prose affordances, not `ActivityArena` entries;
  the game-room social activity is the card/game-room mode. Social modes that need a beat/choice are activities;
  stateful room-graph cover objects remain venue data. The dance side place is a content/location choice.

---

## 6. Implementation impact

Not a single change; this touches all the same layers as the generic design plus the Party content.

### 6.1 Engine

- **Scenario events/timetable** (generic D1–D4, D9): arrival/departure/buffet/bed/quiet/morning events; occurrence state;
  skip; required/candidate/silent modes.
- **Background population** (D13): the background group actor with a count, per-venue instances, visible occupancy
  integration, privacy/exposure/cover consumers, prompt context, inspector and count/movement events. Named background
  actors remain separate.
- **Private overnight / quiet** (D14): party social venues/groups go quiet while the wife+other private opportunity
  stays live; no whole-house quiet, no skip across the private window; the state, not a script, decides whether the
  encounter happens. A within-night skip is only for empty passage/after the opportunity; not the multi-day `DayCycle`
  unless the Party is restructured.
- **Morning horizon and choice** (D14): breakfast is next-day after-action; optional state-gated wife+other morning
  opportunity; no hard-coded type; content/horizon test/auto-play changes; no new engine branch if the closing tag stays
  data-driven.
- **Movement** (D6–D10): principal movement page-first; background group shifts silent; no principal teleport; group
  counts affecting privacy.
- **Activity/selector** (D3/D15): multiple activities per venue must not break the chooser/selector; activity entries
  should be meaningful social modes, not every amenity.

### 6.2 Content

- Party `ScenarioSetup`: cast/population, activities, scenario events, start presence, horizon/closing activity.
- Existing named background cast remains; background group actors with counts are declared separately; any additional
  named background actors are optional story-addressable additions.
- Location/venue affordances for game room, garden, dance area, kitchen, living room; check whether the side dance place
  needs a new location/zone or can be an activity tag.
- Activity names/windows/tags/draw/pass prose for the new party schedule.
- A `leaving`/departure closing activity or event after breakfast; remove `breakfast`'s `closing` tag.
- A `party.social-quiet`/quiet window that closes social party venues/groups but not the wife+other private
  opportunity; no whole-house skip. A skip only for empty passage/after the opportunity; `late-night` stays the primary
  private opportunity, with its expected roles reviewed for pair-alone. An optional `morning-encore` opportunity may be
  added after breakfast/before departure.
- Pack/manifest/seed; do not edit migration converters unless the operator explicitly asks.

### 6.3 Tests/acceptance

The Party acceptance should show, in one operator night (not a harness sweep):

1. **Arrival/gather:** the living room is the hub; extra guests arrive; the existing named background cast remains; no
   principal is teleported by an arrival event.
2. **Venue life:** at least two live social activities, with people coming and going; the game-room social mode and its
   prose props (pool table, dartboard, bar, fireplace) appear as venue content, not as separate activities; the garden's
   smoke/vape appear as content; principal activity choices are their choices.
3. **Buffet:** served at the scheduled time; the buffet activity/crowd shift happens; no silent principal movement.
4. **Wind-down:** guests leave; areas remain active with fewer people; the population change is journaled; the scene
   does not claim a full house when the crowd is gone.
5. **Bed/overnight:** party social venues/groups go quiet; the wife+other private opportunity remains live/central; the
   scenario does not force sex; a willing session can take the extended encounter, an unwilling session does not; no
   skip swallows the private window; no required beat is silently skipped; the private scene can outlive its clock slot.
6. **Morning:** breakfast is playable as the next-day “what happened”; a state-gated wife+other opportunity before
   leaving can be taken by a wife who wants it and declined by one who returns to regular life; no hard-coded type
   branch; the horizon is after breakfast/get-ready/morning, not at breakfast's opening; the party ends at
   departure/horizon; auto-play reaches it.
7. **Privacy:** with a background group actor, a crowded room is not treated as private; the existing exposure/cover
   tests still pass; the group does not create individual named beliefs or story influence.
8. **Generic engine:** no Party-specific branch in engine code; scenario events/activities are data; generic world
   beats remain generic; world movement/the old event lane does not compete as a second scheduler.

---

## 7. Open content questions (not widget questions)

These are the content choices that the current message leaves open; they can be answered later, in text:

- How many group actors and how many people per group? How many are per venue/area? Which individuals (if any) stay
  named background actors with influence?
- Exact arrival waves, buffet time, wind-down time, bedtime, wake time, breakfast/departure times.
- The exact morning order: breakfast first then a before-leaving encounter, or the reverse; whether the morning
  opportunity is an activity, a scenario beat, or both. The overnight is now directed to be party-social-quiet with the
  wife+other private opportunity central; whole-house quiet is rejected.
- Whether the side dance place is a separate location/room or a zone/activity within the living room.
- The game-room social activity's name/window (serious cards vs a room-level game-room activity); pool/darts/bar are
  prose/venue affordances, not separate activities. Which other social modes (casual cards, dancing, dining, hot tub)
  remain activities is a content choice.
- Whether the buffet serving needs a page beat or only an activity window/announcement.
- Whether the buffet is one window or repeats/opens again later.
- Whether the old named background actors stay at their current start positions and whether any of them leave/return.
- Whether the old Party activities (`late-night`, `turn-in`, `cards`, `terrace`) are kept, renamed, or replaced by the
  new venue/activity set.

The next design step is to settle D1/D2/D7/D3/D5/D4 (the generic model) plus **D13's mechanics** and D14/D15 (the
Party-specific overnight/morning and granularity), then write the Party content schedule and implement in slices. The
D13 concept (a background group actor with count, reusable, not story-important, distinct from named background actors)
is the operator's direction; D13's implementation mechanics remain open.
