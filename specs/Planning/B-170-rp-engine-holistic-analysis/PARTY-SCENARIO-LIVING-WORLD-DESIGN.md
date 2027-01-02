# The Party as a living night — scenario requirements and design proposal

**Status: discussion draft — 2027-01-01.** The expectations below are the operator's direct input (the message beginning
“here are some expectations…”, 2027-01-01), followed by direct corrections. They are recorded as requirements. D13's
concept (distributed background group counts; D-627a, corrected D-627e), D14's **corrected** overnight direction (no
special couple flow; people leave/bed/out; husband may pretend sleep; cut scene to morning; D-627f) and D15's
prose-affordance direction (pool/darts/bar are venue/prose, not activities; D-627c) are recorded; their mechanics and
the other design choices remain open. The generic requirement — every scenario configures its own
venues/activities/timeline, and timelines can span days to years — is recorded as D16/D-627d; venue attraction/crowd flow
is D17/D-627e, cut scenes/time shifts are D18/D-627f, and the optional generic weather/environment component is
D19/D-627j (B-062 legacy reference only; REQ-N10 latest requirement). The previous D-626 baseline was withdrawn; no
question-widget answers are treated as decisions.

Companion documents:

- [WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md](WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md)
- [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md)
- [WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md) — the full options, pros/cons,
  recommendations and impacts, including D13–D18.
- [WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md)
- [B-173 continuous-world-clock research](../B-173-continuous-world-clock-research/README.md) and
  [design spec](../B-173-continuous-world-clock-research/DESIGN-SPEC.md) — foundational time research
- [TIME-TEMPO-GRANULARITY.md](TIME-TEMPO-GRANULARITY.md) — approved tempo/story-time/granularity design of record
- [TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md) — going-forward time design discussion
  (prior-art desired direction)
- [TIME-SYSTEM-DESIGN.md](TIME-SYSTEM-DESIGN.md) — current/as-is time system (not the D-627 target)
- [B-062 weather & environmental system](../B-062-weather-environmental-system.md) — legacy RP design reference only
- [ROADMAP/01-NARRATIVE/REQUIREMENTS — REQ-N10](../ROADMAP/01-NARRATIVE/REQUIREMENTS.md) — latest weather requirement notes

---

## 0. This is the prototype; the model is generic

The Party is the **implementation prototype**. Its timeline happens to be a one-day 19:00–11:00 evening/morning; its
venues, activities, phases, background crowd distribution, overnight transitions/cut scene and morning roster are
**Party configuration**. They are not engine-wide assumptions.

The requirement is the opposite of Party-specific code:

- Every scenario configures its own **venues, activities and timeline** (and background groups/events) — the engine
  reads declarations, not Party names.
- Other scenarios may span **several days, a week, a month or a year**, with their own period/chapter boundaries,
  recurrence, quiet windows and horizon. The Party's one-day shape is one instance of the same model.
- The Party's D13/D14/D15 directions (distributed background counts, corrected overnight/cut, pool/darts/bar as prose)
  are prototype configurations of generic features, not engine modes that every scenario must share. D17's venue
  attraction/attendance and D18's cut/time-shift are generic too.
- Long timelines must not be simulated minute-by-minute; periods/chapters, summaries and skips carry them. The model
  and tests must cover multiple scales, with the Party as the first content proof.

This is **D16 / D-627d**. The Party's detailed requirements remain below; the generic requirements are in the companion
design and decision analysis.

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

**D14 correction (2027-01-01, direct follow-up; D-627f).** The overnight should have **no special rule or flow** that
makes the wife and other man get extended time alone. Its only influence is that other people are not around — they have
left or gone to bed and are sleeping or pretending to be sleeping, giving ordinary privacy/opportunity. The scenario
must make people leave and put people to bed; they are then out of the session. The exception is the husband: he can go
to bed but pretend to sleep because he suspects or knows and wants to watch or catch them. The actors who stayed the
night are at breakfast; the engine needs a **cut scene/time shift** from the end of the night to the next morning. Cut
scenes/time shifts are a key generic concept (D18). No special `late-night`/`morning-encore` couple activity is
implied; any morning encounter is ordinary actor choice, not a scheduled couple benefit.

**D13/D17 correction (2027-01-01; D-627e).** The background group is **not a single unit** moving venue to venue. People
may be at all venues early; the crowd is distributed across venues. Named background actors and background groups choose
venues on their own; they should not make the same choices every session. The venue schedule opens/closes opportunities
and can clump/regather people at a location, leaving others freer; the wife/husband/other may all be at the hot tub in
some sessions but not every session.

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
- The current `late-night` activity is an active private 02:00–06:00 activity with `full-ladder` and expected roles
  that include the husband. Under the D14/D18 correction it must **not** be treated as the base for a special
  wife+other couple lane; it is a candidate for retirement/rescoping. Private rooms remain ordinary spaces. `[code]`
- There is no designed rest/leave state (sleeping, pretending asleep, left/out), no husband pretend-sleep behaviour and
  no generic cut scene to a next-morning breakfast roster. `[code]` The Party's only time-advance mechanisms are the
  current activity windows/clock; it has no cut transition. `[code]`

### 2.4 The current world-beat lane

The generic world/background beats are Storylets (world initiator) and are not scene/event scheduling. The Party's
movement beats are global Storylets that name Party activities/places (cards, garden, terrace, game room), and their
guest arrival/departure beats are narrative-only. `[code/content]`

---

## 3. The gaps this exposes

| Requirement | Current gap | Why it matters |
|---|---|---|
| More people, arrivals | Four fixed background actors; no crowd; guest arrival beats are narrative only | The living house has no population beyond the named cast |
| Distributed crowd, not one group unit | No crowd population; a single-group model would wrongly imply one group moving between venues | People should be at multiple venues at once; counts can split/clump with session variation (D13/D17) |
| Venue attraction / free will | Named backgrounds and groups have no general venue-choice policy; authored moves would make the same choices every session | Priya/hot tub/game room/kitchen variation and the wife/husband/other checking out venues must emerge; clumps can regather people (D17) |
| Living room gather | `drinks` is the closest activity, but arrival/gather is not a scheduled event/population placement | Arriving people need a shared hub, and the story needs to know who is there |
| Kitchen food/drinks | Only `buffet` and `breakfast`; no all-evening food/drink activity | The kitchen is described as a place people go, not just a timed buffet |
| Casual card table | Only the game room's `cards` | Missing the casual table separate from the serious game room |
| Dance side place | No activity/zone | Missing a party activity and a place |
| Game room affordances | `cards` exists; pool/card/bar are room-graph cover objects; no darts/fireplace in the prose; these are venue/prose affordances, not activities | The room's character should be in its description/affordances; pool/darts/bar should not become separate activities (D15) |
| Garden air/smoke/vape | `terrace` is an air/quiet activity | Smoking/vaping and the come-and-go garden are not represented |
| Buffet served | `buffet` window exists, but no scheduled serving event/beat | The serving moment is not a scheduled occurrence |
| Wind-down/leaving | No population change or event | The user explicitly wants guests to leave and areas to stay active with fewer people |
| Bed/overnight | `late-night` exists as a special private activity, but the correction forbids a special couple flow; there is no leave/bed/out state, no husband pretend-sleep and no quiet-house transition | The scenario must make people leave/bed and be out; the wife+other opportunity is ordinary privacy, not a scheduled lane; the husband may pretend sleeping (D14/D18) |
| Cut to next morning | There is no cut-scene/time-shift mechanism; time advances by beat/activity; breakfast is the horizon | The scenario needs a cut from end of night to morning, with stayers at breakfast and leavers out (D18) |
| Morning breakfast and leaving | Breakfast is the **horizon** (ends the night at its opening) | The user expects breakfast and getting ready to leave to be played after the cut, not cut off |
| Background privacy | Named background agents count as visible occupants; distributed group counts would need the same | A full house cannot use private-space rules that ignore the crowd; counts must distribute across venues (D13/D17) |

The last row is the biggest architectural one. **Distributed background counts** (the operator's direction, D13; not
one roving group) must count as visible occupancy for privacy/exposure/visibility, like a present actor, while having no
personal beliefs or story influence. Named background actors already count as agents; local counts must be integrated
without turning them into named characters or individual knowledge-holders. Venue choice/attendance is D17. This is
**D13/D17** in the decision analysis.

---

## 4. Proposed Party model

**PROPOSED.** The engine adds no Party-specific branch. The Party is described with the generic event/activity/timetable
model plus a background-population/distributed-crowd layer, venue attraction and generic cut/rest transitions. The exact
mechanisms are the open decisions D13/D14/D15/D17/D18; D13's direction is distributed background counts, not one moving
group.

### 4.1 Venues, activities and affordances

The recommendation is **major social activities as activities; fine amenities as venue affordances**:

| Venue | Social activities (major) | Venue affordances / tags | Notes |
|---|---|---|---|
| **Living room** | gather/drinks (hub), casual cards, dancing | music, seats, side dance area | The gather spot and the arrival hub. A side dance area can be a distinct location if it needs different privacy, otherwise an activity at the living room. |
| **Kitchen** | food/drinks, buffet (timed), breakfast (morning) | food, drinks, standing table | Buffet at a scheduled time; all-evening food/drinks separate from the timed serving. |
| **Game room** | serious cards (the social mode) | pool table, darts, bar, fireplace | **Pool/darts/bar are prose/venue affordances, not activities** (D15). One game-room social activity; the props give the prose things for actors to be doing. The pool/card/bar room-graph cover objects remain stateful venue data, not activities. |
| **Garden** | air/smoke/vape | air, smoking, vaping | One activity is enough for the garden's party purpose; the three modes are tags/affordances. |
| **Hot tub** | hot-tub | water, privacy, undress | People come and go; hot tub is a venue with a live activity window. |
| **Guest room / bedrooms** | turn-in, sleeping/resting | beds, doors | No special `late-night`/`morning-encore` couple activity (D14 correction). Private rooms are ordinary spaces; people may be asleep, and the husband may pretend sleep. |
| **Morning** | breakfast (“what happened”), get-ready, leaving | kitchen/living room, coats, door | A cut from the night places stayers at breakfast; any couple encounter is ordinary actor choice, not a scheduled activity. A later closing/departure horizon. |

**Why not one ActivityArena per amenity?** The activity chooser scores one due activity per beat, and each activity is a
candidate for a scene. A separate entry for pool, darts, bar, fireplace, smoke, vape, etc. would fragment the chooser and
make every amenity a scene candidate. Major social modes get activities; the room's finer detail is content/venue
affordance and can be described in any scene at that venue. `[spec/inference]`

**Multiple activities per venue** are allowed by the current data shape. The `ActivityArena` location field can point
several activities at one room. The engine/chooser must not assume one activity per location. `[code]`

**Venue attendance and clumping (D17).** The schedule opens/closes these activity windows — the opportunities for
pre-encounter/encounter prospects and social life — and gives the venues their appeal; it does not assign actors. Principals, named background actors and distributed crowd counts choose where to go,
with per-session variation. A live buffet, hot tub, music/card cue or similar attraction can clump a large share of
people at that venue and leave another venue freer for a time; that is emergent, not a scripted everyone-goes rule. The
wife, husband and other man may all be at the hot tub together in some sessions and not others. Expected roles (for
example `hot-tub` expecting wife/other) are not exclusions; a principal may choose any live venue when state/relationships
permit. The living room remains the gather fallback. `[operator; spec]`

**Dancing side place**: if it is a separate room with its own privacy/visibility, add a location. If it is a side area of
the living room with the same privacy, model it as a living-room activity/zone. This is a content/venue decision, not an
engine branch. `[inference]`

**Buffet**: the buffet is an activity window in the kitchen; the serving time is a scenario event. The activity can be
live for the serving window; the event can raise the kitchen's attraction and optionally supply a page beat. People
choose whether to go (D17); the event does not relocate a whole background group or silently move principals. `[spec]`

### 4.2 The background population — distributed, not one moving group

**Operator direction/correction (2027-01-01, D-627a; corrected D-627e).** The extra partygoers are represented by a
**background population that stands for random people and their amount**. The pattern is reusable in other scenarios —
for example Campground people at the beach or fire pit. It is **not important to the story** and is different from
**named background actors**, who may or may not have influence. Critically, the background group is **not a single unit
that moves from venue to venue**: early in the party there may be people at all venues; it is not “the group moves to
the hot tub, then the group moves to the game room.”

What this means for the Party:

- **The population is distributed.** Counts can exist at several venues simultaneously: living room, kitchen, game room,
  garden, hot tub, etc. The living room is the arrival/gather hub; people can be at all locations early. Counts split,
  grow, shrink, clump and leave; no single group actor is the whole crowd or the unit of party movement.
- **The existing named background cast stays separate** (host, Priya, Marcus, Dana, and any named guest the scenario
  adds). They keep names/character definitions and possible story influence. The anonymous population does not replace
  them, and the two must not be double-counted.
- **The crowd is not a story agent.** It is not a storylet initiator, character-policy agent, personal-belief holder or
  named witness; it is not the actor the manager makes proposals for. It may satisfy guest/background *presence* for
  activities/rooms, but it does not carry named-role consent/knowledge or story influence. Named background actors are
  the route for a background character who can matter.
- **It is still world presence.** Every visible-occupancy/privacy/exposure/cover/prompt consumer must count the local
  group count. A crowded room cannot be treated as private; an emptied venue can become private. This is the main
  shared-primitive integration and consumer-audit cost.
- **Local counts, multiple instances.** The recommended shape is one group/count per venue/area, with multiple
  instances coexisting. Each local count is presence at that venue, not a global group that leaves one venue for
  another. A split/merge pool is a possible later abstraction; either way, several venues can have people at once and
  it must not read as a single group relocating.
- **Arrival/departure/headcount** are scenario events; the overall crowd size grows at arrivals, shrinks at wind-down
  and leaving, and people go to bed/away overnight. But **where people are at each venue** is not an authored whole-group
  itinerary; it is D17 venue attraction/attendance with per-session variation.
- **Free will and session variation (D17).** Named background actors choose venues with a lightweight agency/policy;
  the wife/husband/other choose with theirs. Background counts are allocated across live venues by a seeded attraction/
  attendance model, with inertia and variation. Priya may go to the hot tub in one session, the game room in another,
  or stay in the kitchen; the wife/husband/other may all be at the hot tub in some sessions and not others. The schedule
  opens/closes windows and can clump/regather people; it does not force the same choices.
- **Expected roles are not exclusions.** Activity expected roles (the current `hot-tub` expects wife/other) must not
  forbid the husband or other principals from choosing that venue. They are expectations/weights/prompt context; state/
  relationship and actor choice decide.
- **Overnight:** local counts can go to zero, sleep, or be away; people who leave/bed are out of the active session.
  The husband may pretend sleep (D14/D18). This is rest/leave state, not one group record moving.
- **Prompt:** the scene may say “about a dozen unnamed guests are in the living room,” never invent named group members
  or individual interiority. The count/label is scene context.
- **Generic reuse:** the Party declares its local groups/venues; the Campground declares its own beach/fire-pit groups.
  No Party-specific engine branch.

**Mechanics still open:** background-group actor kind vs separate crowd population state; local group instances vs a
split pool; how counts are allocated/split/clumped; how named background actors choose venues without becoming storylet
initiators; how per-session seeded variation/replay works; how the crowd satisfies `guests`/activity presence; the
privacy/exposure/occupancy consumer audit; how counts sleep/leave; prompt description levels. The decision analysis D13
and D17 record the options and impacts.

**Distribution and “people come and go.”** Recommended direction: **not** authored whole-group moves. The total headcount
is scenario data; attendance is a venue-attraction/choice model (D17) with seeded variation and local counts. Scenario
events shape headcount/arrival/wind-down/bed/leave, but they do not prescribe Priya's or the crowd's venue at every
minute. The attraction model may be simple for the Party: live venues, activity appeal/social cues, actor preferences,
some inertia and seeded randomness; no individual simulation of anonymous people.
### 4.3 Time phases and a strawman event schedule

**PROPOSED timings — illustrative only; exact times/counts are content choices.** The point is the structure, not the
clock values. The Party schedule opens/closes venue windows and provides attractions/social cues; people choose where
to go (D17). The overnight is a quiet house, not a special couple lane (D14); a cut scene takes the night to morning
(D18).

| Phase | Approx. clock | Live activities | Scenario events / population |
|---|---|---|---|
| **Arrival / gather** | 19:00–20:30 | `drinks`/gather in living room; kitchen food/drinks | existing named background + guests; `guests.arrive` waves; local crowd counts at several venues; living room hub |
| **Buffet / spread** | 20:30–21:30 | buffet (kitchen), casual cards (living room), dancing (living room side), garden air, serious cards (game room) | `buffet.served`; kitchen attraction/clump; people choose venues |
| **Peak party** | 21:30–01:00 | game room serious cards (pool/darts/bar/fireplace as prose props), hot tub, garden, dancing, kitchen, living room | no forced script; activity windows and D17 attraction/choices; clumps/empty venues emerge |
| **Wind-down** | 01:00–02:00 | all areas still active, fewer people | `guests.start-leaving`; headcount falls; some windows close; people leave on their own |
| **Bed / overnight** | 02:00–06:30 | party social venues closed; private rooms/beds ordinary; no special couple activity | `party.turns-in`; guests leave or go to bed and are out; husband may pretend sleep if suspicion/knowledge; no special couple flow; quiet house |
| **Cut to morning** | ~06:30/after night | — | `party.cut-to-morning` (D18): advances to morning; stayers placed at breakfast; leavers out; sleepers wake; no hidden skip of active/watch content |
| **Morning** | 07:00–10:30 | breakfast (kitchen), get-ready, leaving | after the cut, stayers at breakfast; any wife+other encounter is ordinary actor choice, not a scheduled activity; breakfast/get-ready; departure |
| **End** | ~10:30 | departure window | later closing/horizon; scenario ends |

The user's expectation is a **phase structure**, but the engine should not have a hard-coded Party phase enum. The phases
are the overlap of activity windows, scenario events, crowd counts and a declared cut. The engine only knows activities,
events, attractions and the cut. `[spec/inference]`

**Event list (strawman):**

- `party.guests-arrive` — one or more scheduled occurrences; adds named/crowd headcount at the living-room hub; may be
  silent or a page. It does not place one background group wholesale.
- `party.buffet-served` — scheduled at the serving time; opens/announces the buffet and can raise the kitchen's
  attraction; people choose to go; optional or required page.
- `party.guests-start-leaving` — wind-down; reduces the headcount, optionally closes some activity windows; may be silent
  or a page.
- `party.turns-in` — sends the social party to bed/away and closes party social venues; people leave or go to bed and are
  out of the active session. It must not create a special couple opportunity/lane. The husband may have a
  pretending-to-sleep state if his suspicion/knowledge leads him to it. May be a page.
- `party.social-quiet` — the quiet-house condition after turn-in; no social party, no special private lane; the cut is
  only after active/watch/required content is respected. It is not a blanket skip.
- `party.cut-to-morning` — the generic cut scene/time shift (D18): target morning, roster/location transforms, stayers at
  breakfast, leavers out, sleepers wake; optional prose/summary or engine-only time shift. It must not swallow an active
  overnight/watch scene.
- `party.breakfast` — breakfast the next morning, after the cut; the stayers appear; this is the “what happened”
  after-action, may be a page. No special morning couple activity.
- `party.get-ready` / `party.leaves` — getting ready and departure; the final closing/horizon **after** breakfast and
  after any ordinary morning opportunity. See D14/D18.

The author can decide each event's **silent / candidate / required** form under D2. The Party should use silent events
for background headcount changes and reserve required page beats for the moments the scenario wants to show. A
dinner/buffet announcement or last-guests/cut page can be a page; not every guest has a page. `[inference]`

### 4.3.1 Strawman activity declarations

These are **illustrative content choices**, not ruled times. They show the shape of the Party's activity list. The
current times are kept where they already exist; proposed additions are marked. The current `late-night` and proposed
`morning-encore` are **removed as special pair activities** under the D14 correction; private rooms remain ordinary
spaces and the ordinary encounter system remains available.

| Proposed id | Venue | Window (wall clock) | Activity | Note |
|---|---|---|---|---|
| `drinks` | living-room | 19:00–01:30 | gather/drinks | existing; the hub |
| `kitchen-food` | kitchen | 19:00–01:30 | food and drinks | proposed; separate from the timed buffet |
| `casual-cards` | living-room | 20:00–01:00 | casual card table | proposed; distinct from the serious game room |
| `dancing` | living-room side | 21:00–01:30 | dancing | proposed; zone/location decision (D15) |
| `buffet` | kitchen | 20:30–21:30 | buffet | existing; serving event at 20:30; can attract a clump |
| `serious-cards` | game-room | 21:00–02:00 | serious card table / game-room social mode | proposed; replaces/extends `cards`; **one game-room activity**; pool/darts/bar/fireplace are prose/venue affordances, not activities |
| `garden-air` | garden | 20:00–01:00 | air/smoke/vape | existing `terrace` renamed/retagged or kept as `terrace` |
| `hot-tub` | hot-tub | 22:30–02:00 | hot tub | existing; all principals may choose it if state permits |
| `turn-in` | guest-room | 23:00–03:00 | bed/turn-in | existing; no special couple lane; sleepers out |
| `breakfast` | kitchen | 07:00–09:30 | next-day “what happened” breakfast | existing; **remove the `closing` tag** per D14; after the cut; stayers |
| `get-ready` | living-room/kitchen | 09:00–10:30 | getting ready to leave | proposed |
| `leaving` | hall/living room | 10:30 | departure/closing occasion | proposed; the new later horizon |

The existing `late-night` (02:00–06:00, private/night/unhurried/full-ladder) is **not** carried forward as a scheduled
pair opportunity; it should be retired or rescoped so it is not a special couple flow. `party.morning-encore` is not
scheduled; any morning encounter is an ordinary actor choice. `breakfast` and all morning content happen after
`party.cut-to-morning`.

**Proposed scenario events (illustrative):**

| Event | Approx. time | Candidate form | Effect (sketch) |
|---|---|---|---|
| `guests.start-arriving` | 19:00 | silent/candidate | existing named background + first arrivals at living-room; local counts distributed |
| `guests.arrive` (waves) | 19:00–20:30 | silent/candidate | add named/crowd headcount to the living-room hub |
| `buffet.served` | 20:30 | candidate/silent | announce/serve; kitchen/buffet activity; raise kitchen attraction |
| `party.winds-down` | 01:00 | silent/candidate | headcount decrease; some guests leave; areas stay active |
| `party.turns-in` | 02:00 | silent/candidate | party venues close; guests leave or go to bed/out; husband may pretend sleep |
| `party.social-quiet` | 02:00–06:30 | silent/world window | quiet house, no special couple lane; no blanket skip; cut only after active/watch/required content |
| `party.cut-to-morning` | after the night | cut / candidate/silent | D18 cut: advance to morning; stayers at breakfast; leavers out; sleepers wake |
| `party.breakfast` | 07:00 | candidate/silent | breakfast activity after the cut; stayers; next-day “what happened” |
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

The engine does not need to simulate individuals to produce this. Principals choose venues with the D17 attendance model;
named background actors choose with a lightweight agency; anonymous crowd counts are distributed across live venues by a
seeded attraction/attendance model. **The counts are not authored as one group moving from venue to venue, and they are
not the same choices every session.** People may be at all venues early; a scheduled attraction (buffet, hot tub,
music/cards) may clump a large share at one venue and leave another freer for a time; the wife/husband/other may all be
at the hot tub in some sessions and not others. The living room remains the gather fallback. `[operator; spec]`

### 4.5 Overnight, quiet house, cut and the morning

**A. Overnight is ordinary quiet, not a special couple flow (operator correction, D-627f).** The operator's correction
is explicit: the overnight should have **no influence other than other people not being around** — everyone is sleeping
or pretending to be sleeping, giving opportunities. There is **no special rule or flow that makes the wife and other man
get extended time alone**.

- The scenario must make people **leave and go to bed**; they are then out of the active session. The social venues
  close; the house becomes quiet. The wife/other opportunity, if they choose it, is ordinary privacy through the
  ordinary encounter system, not a scheduled couple benefit.
- The current `late-night` activity (02:00–06:00, guest-room, private/night/unhurried/full-ladder) and the proposed
  `morning-encore` are **special pair activities** and should be retired/rescoped under this correction. The engine does
  not schedule the wife+other lane. Private rooms remain ordinary spaces; the ordinary encounter system remains
  available.
- The **husband is the exception**: he may go to bed but **pretend to be asleep** because he suspects/knows and wants to
  watch or catch them in the act. This is actor state/knowledge driving a deceptive rest state, not a scripted scenario
  rule or guaranteed catch. Existing watch/concealment/discovery systems should be used where possible.
- The earlier D-627b “private opportunity central/private lane” reading is **corrected**. There is no private-lane
  mechanism that stays live while everyone else sleeps; the absence of others is the opportunity. No “whole-house quiet
  vs private lane” special design; the scenario transitions actors out/bed.
- **Rest/leave states (D18):** active, sleeping, pretending-to-sleep, left/out. Sleepers/leavers are out of active
  selection; the husband's pretending state is present/deceptive. Local background counts can sleep/away; no one group
  is moved. The exact presence/privacy treatment is D18 mechanics.

**B. A cut scene/time shift to the morning (D18).** The actors who stayed the night are at breakfast. The engine needs a
**cut scene/time shift from the end of the night to the next morning**; this is a key generic concept, not just a Party
skip.

- The cut advances time to the morning (or another D16 period target), transforms the roster/locations (stayers at
  breakfast, leavers out, sleepers wake) and optionally renders a cut-scene page or performs an engine-only time shift.
  It must be declared/journaled and must not skip an active watch/required/private scene.
- Breakfast is the next-day “what happened” and must be playable. It is not the old horizon at its opening. Remove
  `breakfast`'s `closing` tag; place the closing horizon after breakfast/get-ready/departure.
- The husband's overnight pretence and any ordinary night scenes must not be swallowed by the cut; the cut happens after
  the night's active content, not as a blanket “everyone is asleep” jump.
- Any wife+other encounter before leaving is an **ordinary actor choice**, not a scheduled activity or a fixed “slut
  wife” branch. Some sessions may have it; others return to ordinary life. The morning content uses the night's committed
  facts/knowledge/stance.
- The cut is generic: other scenarios can use it for their own nights/days/weeks/months (D16). No Party-only night skip.

**C. Difference from the previous design.** The old `late-night` optional private lane and breakfast horizon are
replaced: people leave/bed/out, the house is quiet, and a generic cut takes the night to breakfast with the stayers.
This requires the existing horizon/auto-play tests and the `late-night` expected-role assumptions to be updated
deliberately; do not merely add a morning activity.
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
per step; the chooser/selector pick the moment. The visitor/attendee logic is D5/D6/D15/D17, not a new scheduler;
attendance can happen whether or not an activity gets a page.

### 4.7 Weather and environment

Weather is an **optional generic scenario component** (D19/D-627j), not a Party feature. The Party's one-day evening can
declare a simple current condition (for example a cool/clear night); a multi-day/week/month/year scenario can use
season/time-of-year and weather transitions. `[operator; spec]`

- **Venue exposure matters.** The living room, kitchen and game room are sheltered. The garden/terrace, the outdoor air
  and smoking/vaping, and the hot-tub area are weather-exposed; weather can change their availability or attraction and
  pull people indoors. This is D17 opportunity/attraction data, not a forced move.
- **No Party weather system.** B-062 is legacy design reference only; do not port its theme markers, `WeatherSeverity`
  narrative gates, theme-affinity/pacing/intensity nudges, legacy weather widget or LLM-detection authority. REQ-N10
  (time-of-year awareness, weather→choice) is the latest requirement.
- **Public world context.** Weather is public world state/prompt context; it may be a generic world/ambient beat. It does
  not force a scene, a couple outcome or a story beat.
- **Optional and generic.** A scenario without weather is valid; the Party's weather declaration is content, not engine
  code. The same component serves the Campground and longer scenarios; no Party room/venue/season names in engine rules.
- **Content choice:** the Party may declare a simple cool/clear night and outdoor exposure; exact condition/season,
  temperature/humidity fields and whether the Party uses weather at all remain content decisions.

---

## 5. New decisions this input creates

The generic decision analysis now includes:

- **D13 — Distributed background group actors/counts.** A reusable background population, not story-important, distinct
  from named background actors; counts at multiple venues at once, not one moving group; privacy/exposure integration;
  mechanics open.
- **D14 — Overnight transitions, quiet house and morning cut (corrected).** No special couple rule/flow or scheduled
  private lane; others leave/bed/asleep and are out; the husband may pretend sleep; a cut scene/time shift (D18) reaches
  the morning; stayers at breakfast. The earlier D-627b private-lane reading is corrected.
- **D15 — Venue/activity granularity.** Pool table, dartboard and bar are prose/venue affordances, not activities; fine
  props are venue description; social modes that need a beat/choice remain activities. Stateful room-graph cover objects
  stay venue data.
- **D16 — Generic scenario configuration and time scales.** Each scenario configures venues/activities/timelines; the
  Party is the one-day prototype; other scenarios can span days/weeks/months/years.
- **D17 — Venue attraction, actor attendance and distributed crowd flow.** The schedule opens/closes opportunities and
  provides appeal; principals, named background actors and crowd counts choose venues with per-session variation;
  clumps/regathering emerge; expected roles are not exclusions; no single group movement.
- **D18 — Cut scenes, time shifts and rest/leave states.** Generic cut/time-shift and bed/leave transitions; leave/bed/
  sleep/pretend; stayers at breakfast; no special couple flow; generic across scenarios.
- **D19 — Weather/environment.** Optional generic scenario weather/climate/season/location-exposure state; clock/event-
  driven transitions; D17 venue availability/appeal/choice effects; public world context; no B-062 legacy theme gates or
  Party hardcode. B-062 is reference only; REQ-N10 is the latest requirement.

Each has options, pros/cons, a recommendation and impacts in
[WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md).

### 5.1 Recommendation summary (not rulings)

- **D13:** distributed background counts at multiple venues, reusable, story-unimportant and distinct from named
  background actors; no single roving group. Mechanics: entity kind, local instances vs pool, privacy/occupancy
  integration, headcount/arrival/leave/sleep.
- **D14/D18:** no special couple flow or scheduled private lane. People leave/go to bed and are out; the husband may
  pretend sleep if suspicion/knowledge drives him; a generic cut to morning places stayers at breakfast and removes
  leavers. Remove/rescope `late-night` and `morning-encore` special activities. Breakfast is the next-day after-action;
  remove `closing`; horizon after breakfast/get-ready/departure.
- **D15:** fine props are prose/venue; social modes that need a beat are activities; stateful room-graph cover objects
  remain venue data. The dance side place is a content/location choice.
- **D16:** the model is generic; Party is the one-day prototype; no Party one-night hardcode.
- **D17:** venue attraction/attendance with seeded per-session variation; principals/named backgrounds choose; crowd
  counts distribute; expected roles do not exclude the husband or other principals; clumping is emergent, not scripted.
- **D18:** cut scenes/time shifts are first-class and generic; Rest/leave states are explicit; no special couple flow.
- **D19:** weather/environment is an optional generic scenario component; location exposure and D17 venue/choice effects;
  clock/calendar-driven transitions; public world context; B-062 reference only, no theme gates.

---

## 6. Implementation impact

Not a single change; this touches all the same layers as the generic design plus the Party content.

### 6.1 Engine

- **Scenario events/timetable** (generic D1–D4, D9, D16): arrival/departure/buffet/bed/quiet/cut/morning events;
  occurrence state; required/candidate/silent modes; generic timeline/period.
- **Background population** (D13/D17): distributed local counts, venue attraction/attendance, per-session variation,
  visible occupancy/privacy/cover consumers, prompt context, inspector, headcount/leave/sleep; named background actors
  remain separate; no single-group relocation.
- **Venue attraction** (D17): principal/named-background venue choice, crowd count allocation, activity appeal/social
  cues/clumps, expected-role semantics, seeded variation/replay; attendance independent of which activity gets a page.
- **Weather/environment** (D19): optional scenario weather/season/location exposure state; public world context/prompt;
  D17 venue availability/appeal/choice input; clock/calendar-driven transitions; no B-062 legacy theme gates or Party
  branch.
- **Cut scenes/rest states** (D14/D18): leave/bed/sleep/pretend states; a generic cut transition with roster/location
  transforms, optional page vs engine time shift, stayers at breakfast, leavers out, husband pretence; no special couple
  flow; no skip of active/watch/required content.
- **Morning** (D14/D18): breakfast after the cut; stayers; no scheduled couple activity; any ordinary encounter is actor
  choice; remove `closing` from breakfast; horizon after breakfast/get-ready/departure.
- **Movement** (D6–D10): principal movement page-first; background venue choice/distribution; no principal teleport;
  counts affecting privacy; no per-person crowd movement.
- **Activity/selector** (D3/D15): multiple activities per venue must not break the chooser/selector; activity entries are
  social modes, not every amenity; attendance/clumping does not change the one-page-per-beat policy.

### 6.2 Content

- Party `ScenarioSetup`: cast/population, activities, scenario events, start presence, horizon/closing activity.
- Existing named background cast remains; distributed background counts/groups are declared separately; additional named
  background actors are optional story-addressable additions.
- Location/venue affordances for game room, garden, dance area, kitchen, living room; check whether the side dance place
  needs a new location/zone or can be an activity tag.
- Activity names/windows/tags/draw/pass prose for the new party schedule; no `late-night`/`morning-encore` special pair
  activities; remove `breakfast`'s `closing` tag.
- Bedtime/leave events, a generic `party.cut-to-morning`, breakfast/get-ready/departure after the cut; stayers at
  breakfast; leavers out; the husband's pretending state is actor-driven, not a scripted catch.
- Venue attraction/draw/social cues and expected-role review; the current `hot-tub` expected roles must not exclude the
  husband.
- Optional weather declaration for the Party's one-day cool/clear night; venue exposure (indoor/outdoor/sheltered) for
  garden/terrace/hot-tub; weather as public world context. B-062 is legacy reference only; no theme markers/narrative
  gates/theme-affinity/pacing/intensity or LLM-only weather authority.
- Pack/manifest/seed; do not edit migration converters unless the operator explicitly asks.

### 6.3 Tests/acceptance

The Party acceptance should show, in one operator night (not a harness sweep):

1. **Arrival/gather:** the living room is the hub; extra guests arrive; the existing named background cast remains; no
   principal is teleported by an arrival event; crowd counts exist at multiple venues, not one group unit.
2. **Venue life/attraction:** at least two live social activities; principals/named backgrounds/crowd choose venues;
   different sessions produce different choices (Priya hot tub/game room/kitchen; wife/husband/other may check out the
   game room/hot tub/garden); the wife/husband/other may all be at the hot tub in some sessions and not others.
3. **Clumping:** a scheduled attraction (buffet/hot tub/card cue) can clump a large share at a venue and leave another
   freer for a time; this is emergent, not a forced everyone-goes rule. Expected roles do not exclude principals.
4. **Buffet:** served at the scheduled time; the buffet activity/attraction happens; no silent principal movement.
5. **Wind-down:** guests leave; areas remain active with fewer people; headcount changes journaled; the scene does not
   claim a full house when the crowd is gone.
6. **Bed/overnight:** party social venues close; people leave or go to bed and are out; no special wife+other rule or
   scheduled private lane; the husband may pretend sleep depending on suspicion/knowledge; local crowd counts sleep/away;
   no special `late-night`/`morning-encore` activity; ordinary privacy may allow the wife/other to choose an encounter,
   not guaranteed.
7. **Cut/breakfast:** a cut to the next morning places stayers at breakfast and leavers are out; sleepers wake; the cut
   does not skip active/watch/required content; breakfast is playable as the next-day “what happened”; horizon after
   breakfast/get-ready/departure; auto-play reaches it; generic cut works for other scenarios.
8. **Privacy:** crowded rooms are not private; emptied venues can be; background counts count in occupancy; the crowd has
   no individual beliefs or story influence; named backgrounds are separate.
9. **Generic engine:** no Party-specific branch; scenario events/activities/timeline/cut data; world beats generic; no
   second scheduler; D16 default one-day prototype is not the engine model.
10. **Weather (optional generic component, D19):** a no-weather scenario remains valid; the Party's cool-night config can
    load; outdoor venue exposure/availability/appeal changes and actor/crowd D17 choices respond without forced moves;
    weather is public world context; no B-062 legacy theme/narrative-gate/theme-affinity/pacing/intensity coupling and no
    Party branch.

---

## 7. Open content questions (not widget questions)

These are the content choices that remain open; they can be answered later, in text:

- How many background people in total, and how distributed across venues? What local count levels are usable for
  privacy/prompt? Which named background actors (if any) stay with influence?
- How actor/named-background/crowd venue choice works in detail (weights, inertia, seeded variation, appeal); how obvious
  clumping should be; how empty venues affect privacy and scene availability.
- How the crowd counts sleep/leave/wake; how stayers/leavers are tracked for the morning cut; exact husband
  suspicion/knowledge threshold for pretending sleep.
- The cut's form: rendered cut-scene page vs engine-only time shift vs both; what it narrates; how it handles active/
  watch/required content; generic cut behavior for other scenarios.
- Whether the side dance place is a separate location/room or a zone/activity within the living room.
- The game-room social activity's name/window (serious cards vs a room-level game-room activity); pool/darts/bar are
  prose/venue affordances, not separate activities. Which other social modes (casual cards, dancing, dining, hot tub)
  remain activities is a content choice.
- Whether the buffet serving needs a page beat or only an activity window/announcement; whether and how it raises
  attraction.
- Exact arrival waves, buffet time, wind-down time, bedtime, wake time, breakfast/departure times.
- Whether the old named background actors stay at their current start positions and whether any of them leave/return;
  how named-background venue choice is authored vs policy-driven.
- Whether the old Party activities (`late-night`, `turn-in`, `cards`, `terrace`) are kept, renamed, or replaced; under the
  D14 correction, `late-night`/`morning-encore` are not special pair flows.
- Whether any ordinary morning encounter opportunity exists before leaving; it must not be a scheduled couple benefit.
- Whether the Party configures weather at all, and if so its condition/intensity/season, temperature/humidity fields and
  whether outdoor garden/terrace/hot-tub venues use exposure or microclimate. Exact weather effects on appeal/availability
  and whether seasonal tables are needed remain D19 content/mechanics.

The next design step is to settle D1/D2/D7/D3/D5/D4 plus D13/D17/D18/D19 mechanics and the D14 correction, then write the
Party content schedule and implement in slices. The D13/D14/D15/D16/D17/D18/D19 concepts/directions are recorded; their
mechanics remain open.