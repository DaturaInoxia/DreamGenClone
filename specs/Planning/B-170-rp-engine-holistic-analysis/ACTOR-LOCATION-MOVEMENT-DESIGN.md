# Actor location and movement — design discussion

**Status: DISCUSSION DRAFT — D13's background-population concept is ruled (D-627a) and corrected to distributed counts
(D-627e, D17 venue attraction/attendance); D14's overnight is corrected (D-627f) and D18 adds generic cut/rest
transitions. Their mechanics and the movement rules remain open. The earlier D-626 baseline was based on question-widget
responses the operator did not give and is withdrawn. See §5.**

Companion documents:

- [WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md](WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md) —
  what the timetable, activities, scenario events and scenario beats are.
- [WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md) — the staged
  plan.

This document answers one question: **when an actor is somewhere else, what exactly happened, who decided it, and how
does the engine know?**

---

## 1. Scope and the movement questions

The request names **actor location movement** as one of the concepts to design, alongside world beats, scenario beats,
activities and the timetable. It does not settle who may move an actor, whether movement is shown on the page, or how
the timetable and the actor's own choices interact. Those are the questions below.

This document uses the following **proposed** meanings; they are not operator rulings:

- **Autonomy** would mean an actor has a real choice among available actions from their own state, needs, relationships
  and the opportunities the timetable/scenario provides. It would not mean “every actor moves on a schedule” or
  “every private decision is made by a model”.
- **Schedule** would mean the world can make something happen and can move people as part of a scenario moment. It
  would not mean a hidden scheduler can teleport a principal without a cause or a record.
- **Page-first** is the proposed movement visibility rule: a principal's movement that matters to the current page is
  shown in a beat, or is inside a declared skip/montage. It would not mean a background guest needs a page to walk
  out.

The options, consequences and impact analysis are in
[WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md).

---

## 2. What exists today

All claims are `[code]` unless marked otherwise.

### 2.1 The location truth

- An actor's place is `AgentRuntime.LocationId`; `null` means off-stage ([`DramaState.cs`](../../../DreamGenClone.Domain/RolePlay/Drama/State/DramaState.cs)).
- The engine evaluates presence with `present(...)`, `together(...)`, `colocated(...)` and the scene's cast. A beat's
  place is resolved once by selection and carried on the plan ([`StepPlan.SceneLocationId`](../../../DreamGenClone.Domain/RolePlay/Drama/Director/PlanRecords.cs#L217)).
- An agent that is merely **hidden** still has a location. Hiding is not off-stage; the knowledge/cover model is
  separate. This distinction must survive the new movement model.

### 2.2 What can change location today

| Source | Where the code is | What it does |
|---|---|---|
| Storylet effect `move(role, 'place')` | [`CelEffects.ApplyMove`](../../../DreamGenClone.Domain/RolePlay/Drama/Cel/CelEffects.cs#L284) | Adds a move to the commit. |
| Storylet effect `move_to(actor, target)` | [`CelEffects.ApplyMoveTo`](../../../DreamGenClone.Domain/RolePlay/Drama/Cel/CelEffects.cs#L372) | Moves to the target actor's location at evaluation time. |
| Storylet effect `withdraw(actor[, 'bedroom'])` | [`CelEffects.ApplyWithdraw`](../../../DreamGenClone.Domain/RolePlay/Drama/Cel/CelEffects.cs#L300) | Moves the named actor to another authored room; the actor is never removed from the stage. |
| Relocation policy (`relocation: private`, `private-if-needed`, `private-room`, `covered`, `believed-place`, `anticipated-place`) | [`ScenePlacement`](../../../DreamGenClone.Domain/RolePlay/Drama/World/LocationMap.cs#L269) and [`Movements`](../../../DreamGenClone.Domain/RolePlay/Drama/World/LocationMap.cs#L663) | Resolves a destination and adds the bound roles to the arrival list. |
| Arena arrival (`arena: <activity-id>`) | [`ScenePlacement.ArenaArrival`](../../../DreamGenClone.Domain/RolePlay/Drama/World/LocationMap.cs#L634) / `Movements` | Moves the bound roles to the activity's place when the beat's place is the arena. |
| Prose extraction (`moved`) | [`MovementIntegrity`](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/MovementIntegrity.cs) / domain presence facts | Can move an actor when the page says they moved. |
| Explicit skip/montage | `WorldAdvancer`, `DramaStepOrchestrator` | Advances the clock; it does not itself relocate principals. |

### 2.3 What the plan and journal retain

- The beat's scene place and the agents the beat's declared relocation/arena brings there are on the plan
  (`SceneLocationId`, `ArrivedAgentIds`).
- The storylet effects are on the Storylet; the committer re-executes them. The effect's move is therefore derivable
  from the plan + storylet, but there is no first-class `who / from / to / cause / visibility` record for every move.
- A silent off-page move is not represented. A world beat that only writes `joined-activity` / `left-activity` facts
  (for example [`world.movement.husband-cards`](../../../content/drama/Storylet/world.movement.husband-cards.md))
  describes a deliberate move but its content is world-initiated and the character manager does not propose it. It is
  not an actor's autonomous decision.
- The committer applies moves in a fixed order and stores the result on `Agents[].LocationId`. The plan's arrival
  list is the main movement-facing journal record. `[code]`

### 2.4 The integrity rules that already exist

- A prose movement may not walk a **principal** out of the place the beat staged, or return them to a place an
  authored move took them out of ([`PairPlacementIntegrity.Filter`](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/PairPlacementIntegrity.cs#L120)).
- A `moved` fact that contradicts a `led`/`following` binding is dropped ([`MovementIntegrity.Fold`](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/MovementIntegrity.cs)).
- The world movement family is allowed to move principals in prose (the guard exempts `world.*`). This is an existing
  exception; the new model should replace it with an explicit authority rather than widen the exception. `[code]`
- A beat's own declared moves are authority for that beat; the committer records `relocation` steps for arena/relocation
  arrivals ([`StateCommitter.ComposeEffects`](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs#L282-L299)).

### 2.5 What is missing

- A **movement concept** separate from a beat: who moved, from what place, to what place, because of which decision,
  under whose authority, and whether it was page-visible, summarized or background.
- A **decision record** for autonomous movement: the options the actor had, the chosen destination/activity, the
  utility/reason and the seeded tiebreak.
- A **stable relationship** between an activity and its participants. Today an activity is a schedule window with
  expected roles; its participants are facts whose `activity` argument is words, not the activity id.
- Clear rules for **page versus background** movement, **off-page principal** movement and **movement during an open
  encounter**.
- Clear rules for **multiple actors moving at the same boundary**, especially `move_to` a moving target.
- A plan/journal shape for **silent world events** and their movements, because the current plan only records moves
  that belong to a page beat.

---

## 3. The proposed movement model

### 3.1 One truth, one record

**PROPOSED:** Every location change is one **MovementRecord** applied to state and journaled. A beat may render it; a
beat does not own it by default. A movement record carries:

| Field | Meaning |
|---|---|
| `actorId` | Who moved. |
| `fromLocationId` | Where they were (`null` = off-stage) at the decision/commit. |
| `toLocationId` | Where they are (`null` = off-stage) after the movement. |
| `cause` | Why: actor decision, activity join/leave, scenario event, scenario beat, storylet effect, relocation, arena, skip, operator, prose extraction. |
| `sourceId` | The activity id, scenario event id, storylet id, step id or operator action. |
| `authority` | Who is allowed to make this movement: actor, scenario/world, storylet, operator. |
| `visibility` | Page, summary or background. |
| `clockMinute` / `stepIndex` | When it takes effect. |
| `status` | Planned, applied, deferred or dropped (with a named reason). |
| `reason` | The decision rationale / authored cause, for the journal. |

Location is still the state field. The MovementRecord is the **cause and audit trail**, not a second location field.
Facts are written where content and knowledge need to read the result; not every movement needs a fact.

**PROPOSED:** The first-class records live in the step plan/journal (the same place the plan already keeps scene
location, arrivals, arenas and choices), not in a new database table. A silent world event that fires at a boundary is
attached to that step's plan/world-resolution record. That makes replay and the inspector read one record.

### 3.2 The authority model

The design needs more than “the engine can move anyone”. The authority tells the rest of the engine whose decision
stands when the plan, the schedule, the character manager and the page disagree.

| Authority | May do | May not do | Typical use |
|---|---|---|---|
| **Actor** | Move themself to an activity/place; leave an activity; seek another actor; withdraw if an authored exit is available | Move another actor without a storylet/social effect; create contact or consent; move into a room if the scenario has no route/place | Husband chooses the card table; wife chooses the garden; the other man follows |
| **Scenario / timetable** | Open/close activities, change background presence, move background cast, and — as an authored page/skip movement — move named principals as part of the scenario's social fact | Silently move a principal; invent a place not declared; create an act | Guests arrive/leave; the host calls dinner; the party moves through to the next room |
| **Storylet** | Move its bound roles through authored `move`/`move_to`/`withdraw`, a relocation policy or an arena arrival | Move an unbound actor without a declared effect; contradict its own staged scene | A route beat takes the pair to a room; a gather beat brings the other man to the wife |
| **Operator/skip** | Move an actor as an explicit editor/operator action, or summarize a move inside a declared skip/montage | Leave the move unrecorded; silently change a principal during an ordinary page | The night passes and the next morning starts elsewhere; an operator corrects a placement |
| **Prose extraction** | Confirm a movement the page showed; move a background actor when the guards allow it | Override an authored move; move a principal out of the staged place; contradict a binding close | A page shows a guest slipping out; a page shows a walk that was already planned |

**Authority is not the same as visibility.** A scenario may be allowed to move a principal (authority) only through a
page/skip (visibility); it may not move them silently. A background world event may be silent because its subject is
background, not because the authority says “world”.

**One beat's declared movement remains authority for that beat.** `move`/`move_to` effects, relocations, arena
arrivals and `withdraw` still commit with their beat. Prose extraction stays subordinate to them. The new movement
record makes that hierarchy explicit rather than relying on path/string checks in the guards.

### 3.3 The visibility classes

**PROPOSED:**

1. **Page** — the movement is part of the page's scene. The current beat's contract stages the walk/arrival; the
   movement commits with that beat. A principal moving in ordinary play is Page. The movement may be in a resource
   beat: route, arena arrival, a scenario beat, or an actor-initiated movement beat.
2. **Summary** — the movement is inside an explicit skip/montage/time jump. The clock advance and the movement are
   recorded; the prose is a summary, not a staged page beat. A principal may be moved this way only when the skip is
   explicitly authored (e.g. “the next morning they are at ...”); not because a montage happened to pass an activity.
3. **Background** — a silent world change for a background actor/ambient presence, attached to the step's world
   resolution. It is visible in the inspector and to the engine; it is not a public fact unless the event's
   visibility/knowledge says so. No principal moves on this class.

The classes are plan data. The verifier/repair path must not turn a Background move into a Page movement, and a page
must not summarize a Page move away. The reader/transcript may legitimately know a background change without it
having been on the page — that is the point of the world tick — but the next page that brings that actor into the
scene must be consistent with it. This is the same knowledge boundary the current fact/channel model already
enforces. `[code/spec]`

### 3.4 Page-first rule for principals

**PROPOSED (not ruled):**

- A principal may not change location silently in ordinary play. If they move, the movement is either a Page beat
  (including an authored scenario beat) or an explicit Summary skip.
- This applies while a scene is open and when no scene is open. The engine does not get to say “the actor moved
  between pages” without a record and a visible cause. If no page beat is selected, the actor stays.
- Background cast can move silently. A background actor brought into a scene is still visible in that scene's cast.
- An off-stage principal (`LocationId = null`) is not exempt: leaving or returning to the stage is a movement and must
  be authored/rendered/summarized. Off-stage is a location state, not a licence for hidden teleports.
- **Exception to be ruled:** a principal who is not the subject of the current page may be moved by an author skip
  only if the skip states the destination explicitly. A montage that merely says “the evening passed” may not
  silently relocate them. This is the open boundary in DQ-M2 below.

The cost of this rule: principal movement beats take pages. That is intentional; movement is a decision and a
transition in the night, not a teleport. The design reduces the cost by letting background life run silently and by
using summary skips for deliberate large jumps.

### 3.5 Actors are autonomous

**PROPOSED:** Actor autonomy is a **choice among options**, not an itinerary.

At a movement decision, the policy for a principal builds the available options from the world:

- **Stay** — continue what the actor is doing/where they are. (A real option; “nobody moved” is a decision.)
- **Join an activity** — a live activity whose place is reachable and whose tags/expected roles/state make it a
  possible draw.
- **Leave an activity** — end participation; the actor may remain in the room or move elsewhere (two separate
  results, not one).
- **Move to a place** — for a reason (air, privacy, avoidance, a goal); only declared places reachable under the
  scenario's movement rules.
- **Seek/follow an actor** — move to another actor's current place; an authored/resolved action, not an instantaneous
  simultaneous-tick target.
- **Character action** — the existing approach, display, flirt, route, act and other storylets. These remain the
  content system for intentional, social and sexual actions.
- **Withdraw / leave the stage** — only where the existing authored withdraw rules or an explicit event allow it.
  Moving off-stage is not a free way to avoid an open encounter.

The **utility** uses the actor's existing dimensions and relationships: needs, desire, attention, tension, guilt,
attraction, jealousy, personality, social role, plus the activity's `draw`, the actor's current/hoped-for company, and
any scenario pressure (dinner is served; guests are leaving). The engine must not silently use secret facts the
character does not know. The score should reuse the existing agent-policy vocabulary rather than adding a second
model of desire. `[code/spec]`

The **selection** is deterministic and journaled:

- a seeded tiebreak when scores tie;
- options and the chosen option are journaled with the reason and the clock;
- a principal's chosen move is a candidate for the single beat selection (or a pending movement candidate in the
  agent lane), not an out-of-band state change;
- background actors may be resolved by simpler world/scenario policies.

**Autonomy is not a licence to steal the encounter.** While an encounter/scene owns the beat, a principal's ordinary
join/leave/seek option does not become the beat unless the existing rules make it an authored exit/interruption. The
opportunity can remain in the journal as a pending intention; the act budget and finish ownership are unchanged.

**Movement creates co-presence, not consent.** Moving to the same room as someone does not create contact, an act,
a display acceptance, a discovered affair, or a scene. Those gates remain where they are. A movement can make a
perception/discovery possible; it cannot resolve one by itself.

### 3.6 Timetable and scenario movement

To satisfy “the timetable moves actors, and actors are autonomous”, the two authorities are separated by authored
intent:

- **The timetable makes opportunities.** Opening the cards room or dinner does not put a principal there. The actor's
  option/utility changes.
- **A scenario event can move background cast** as a silent world change (guests arrive/leave, the host steps out).
- **A scenario beat can move named principals as part of its page**, because “the party goes through to dinner” is a
  social fact of the scenario. That movement is an authored scenario movement with Page or Summary visibility. It is
  not the actor's private decision, and the page should show the compliance/response as authored. The actor's
  interior/consent is still not invented by the engine.
- **An actor decision moves a principal** when the scenario is not forcing the moment. It is a page/skip movement by
  the actor's authority.
- **No scenario event may silently move a principal.** If the operator wants a hard schedule move, it must be a
  scenario beat page or an explicit skip. That is the same page-first rule; it gives the timetable authority without
  hiding the move.
- **A scenario event cannot move a background actor in a way that contradicts a page-bound movement**; the event due
  ordering and record determine which wins. A page-bound act/route is not overridden by a world tick.

What exactly “dinner time” is should be authored explicitly: it might be a silent event that opens the dinner
activity, plus a required scenario beat that gathers the party, plus actor choice about staying/leaving. The
designer picks the split; the engine does not choose it by convention.

### 3.7 Activity attendance and movements

**PROPOSED:** Attendance is a distinct relation from location:

- Joining an activity means (a) the actor participates in that activity **and** (b) is at its place. If they were
  elsewhere, (b) is a movement.
- Leaving an activity means the participation ends. It does **not** automatically mean moving; the actor may stay in
  the room, join another activity, or move.
- Closing an activity window ends participation/availability but does not move the actors present.
- Expected roles are prompts/validation for the scenario and the chooser, not a join instruction. No one is teleported
  into a room because the schedule expected them.
- Background fill (guests) may be populated by a scenario event, not by the activity's expected roles alone.

This fixes the current ambiguity where `joined-activity` is a word-named fact and where an arena beat's `arena` field
both selects a place and moves the bound roles. The new model keeps the timetable layer on availability and makes the
movement/attendance explicit.

### 3.8 Multiple moves, simultaneous boundaries, and replay

- A beat boundary can produce several background movements. They are resolved in a deterministic order (due order,
  then occurrence/actor order) and journaled. A page can contain at most its one staged scene movement set.
- **PROPOSED:** a silent world tick cannot target “wherever another actor is” when both may move in the same tick.
  `move_to(actor)` stays a resolved/staged page/effect action with a known target at selection time. A world-tick
  movement targets a **place or activity**, whose location is stable. This avoids order-dependent chases and
  teleports. If the operator wants simultaneous follow, it needs an explicit simultaneous-resolution rule (open
  decision).
- A movement carried by a skip uses the skip's destination/authoring; it is Summary, not an inferred move.
- Replay reads the journaled movements/occurrences, not a recomputation of a different policy. The policy version and
  seeds must be part of the decision record when the actor policy is involved.

### 3.9 Travel, adjacency, and “in transit”

**PROPOSED for v1:** location is atomic at beat boundaries. Travel time is not a separate state; the beat's duration
includes the walk, and scenario events/timetable windows are evaluated at boundaries. Actor-generated options only
include places reachable through the scenario's declared adjacency (or the scenario's authored movement rules). An
authored storylet may still use a relocation route that walks across the house in one beat; that is a page movement,
not a hidden teleport.

**Deferred:** an `in-transit` state with arrival minutes. It would let a multi-day/open-world simulation have people
walking between places while other events occur, but it adds a second presence state (not here, not there) and
collides with scenes, knowledge and encounter mechanics. It should be designed separately if the open-ended life
scenario needs it. Current adjacency/path code exists and can constrain options now.

### 3.10 The movement contract and the page

- When a movement is Page, the contract must name the origin, destination and who moves; the writer must show the
  leaving and arrival (or the choosing and walking), not a cut. The existing relocation/arrival clauses and scene
  place clause are the precedent. `[code]`
- The page may add a reason or response, but it may not change the destination the actor/schedule chose, move an
  unbound actor, or turn the move into an act.
- A movement chosen by an actor must have a **candidate beat** that can carry its contract. The beat's selection is
  part of the one selector, not a separate sentence generated outside the plan. The implementation question — generic
  movement beat vs authored movement storylet — is DQ-M3.
- If a movement is Background, no page contract is created. The next page's scene context includes the resulting
  world state and the movement's visibility; a public fact is only written with the authored channel.

### 3.11 Background group counts and venue attendance

The operator's direction for D13 is a **background population that represents random people and their amount**. The
pattern is reusable in other scenarios (for example Campground people at the beach or fire pit); it is **not important
to the story** and is different from **named background actors**, who may or may not have influence. The later
correction (D-627e) is important: the background group is **not a single unit that moves from venue to venue**. People
may be at all venues early; counts can be at several venues at once.

- **Named background actors** are the existing agents. They can have locations, knowledge, and venue choices. They are
  not moved as one group and they should not make the same venue choices every session. Their lightweight venue agency
  is D17; named character consistency still matters.
- **Background counts** are anonymous presence at local venues/areas, not named individuals and not one global moving
  group. Local counts can be positive at several venues simultaneously; a count can grow/shrink/split/clump; no
  single-group `move`. A count is not a story agent, not an initiator, not a belief-holder and not a named witness.
- **Venue attendance** is D17: the scenario's live activities/venues and their attraction, plus actor choices and seeded
  variation, distribute principals, named background actors and anonymous counts. The schedule opens/closes windows and
  can attract a clump; it does not author the same whole-group itinerary every session. People may choose to stay in
  the kitchen, go to the hot tub, or move to the game room; the wife/husband/other may all be at the hot tub in some
  sessions and not others.
- **Visible occupancy**: a local count > 0 at a venue must count wherever the engine asks who can see or whether the pair
  are alone. This is a shared-primitive change for privacy/exposure/facade/audience/observation; it needs a consumer
  audit. A local count is not a cosmetic number.
- **Page visibility**: a principal still moves page-first. A local count change that would enter or leave the open
  scene and change the cast/cover/visible occupancy must be handled under D7/D9 (page/interruption/wait), even if the
  change is background. The crowd is not a reason to hide a change to an open scene's occupancy.
- **Movement/attendance record**: record the local count delta/attendance decision with venue/cause; do not write one
  `moved` fact per anonymous guest and do not move one group entity wholesale. The D17 attendance policy/model is the
  cause; scenario events set headcount/arrival/leave/sleep and can provide social cues.
- **The living room gather**: arrival events add to the overall headcount/local living-room count; D17 subsequently
  distributes people by venue choice/attraction. Arrival does not silently move a principal and does not relocate the
  whole crowd.
- **Sleep/leave/cut (D18)**: people who leave or go to bed are out of the active session; sleepers/leavers are not
  ordinary movement targets. The husband may pretend sleep if suspicion/knowledge drives it; that is a rest/presence
  state, not a normal move. Generic cut transitions are explicit, not hidden background moves.

The background-group mechanics (dedicated actor kind vs separate population state, local instances vs split pool, count
allocation/clumping, the presence/privacy consumer set) are still open; the concept is the operator's D13/D17 direction.
See [WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md) and
[PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md).
## 4. Alternatives and consequences

### 4.1 Where the movement truth lives

| Option | Pros | Cons | Recommendation |
|---|---|---|---|
| **Implicit** (current effects/plan; derive movement) | No new model; existing tests; page guard already strong. | No origin/cause/visibility; hidden moves cannot be represented; `move_to`/prose conflicts need special cases; autonomous decisions not journaled; hard to explain “why is he here?”. | Keep as implementation detail; add explicit records. |
| **First-class MovementRecord (plan/journal)** | One cause/authority/visibility; replay and inspector clear; supports silent background changes; makes page/world boundaries testable. | New plan fields and guards; all existing movers must adapt; must not duplicate facts/state. | **PROPOSED.** |
| **Full world simulation state** | Maximal fidelity; actors can be in transit/queued. | Massive scope; second presence truth; more hidden state; not needed for the immediate scenarios. | Defer beyond atomic movements. |

### 4.2 Who chooses an autonomous destination

| Option | Pros | Cons | Recommendation |
|---|---|---|---|
| **Authored movement storylets only** | Content owns the prose and nuance; uses the existing selector/manager; no new action system. | Each actor × activity × scenario needs content; targets hardcoded; hard to express “any live activity”; scenario-specific behaviour in global content; “autonomy” is choosing from the authored list only. | Good first slice if we keep the list manageable; not the final general model. |
| **Generated actor movement options** | Scales with activities and cast; actor state really drives destination; activities/timetable become data; less content duplication. | Needs a generic movement beat/contract; action authority and tiebreak must be journaled; generic prose could feel mechanical; more engine work. | **PROPOSED target**, after the movement record exists. |
| **Full simulation for everyone** | Most autonomous; off-page world lives. | Conflicts page-first for principals; hidden choices; large scope; encounter protection harder. | Reject for principals; allowed only for background. |

### 4.3 Page-first vs a background principal move

| Option | Pros | Cons | Recommendation |
|---|---|---|---|
| **Page-first, no silent principal move** | Continuity; the reader sees the decision; records are authoritative. | More pages; actors can't move between pages; a night may spend beats on travel/attendance. | **PROPOSED.** |
| **Silent principal moves** | Less page overhead; simulation can evolve between pages. | Feels like teleportation; breaks continuity; conflicts with the "page is the record" rule and existing guards; requires a new trust model. | Reject for ordinary play. |
| **Silent when not in the current scene** | Reduces page cost for off-page principals. | Creates two classes of principal; an actor can return changed with no page; harder to verify; may be acceptable in open-ended life. | Defer; need an explicit operator rule (DQ-M2). |

### 4.4 Schedule movement vs actor choice

| Option | Pros | Cons | Recommendation |
|---|---|---|---|
| **Timetable never moves principals** | Pure autonomy; actors always choose. | A dinner call can never gather the party; the scenario's authored social structure is lost; some moments need a forced group move. | Too weak for scenario identity. |
| **Timetable may move principals silently** | Easy scheduled events; world can run. | Hidden teleports; contradicts autonomy and page-first; act/scene ownership can be bypassed. | Reject. |
| **Timetable may move principals only through a scenario beat/skip page** | Supports dinner/party moments; the page shows it; still no hidden moves. | Required beats must wait for encounter ownership; the scenario must author the page. | **PROPOSED.** |

---

## 5. Open decisions (movement)

### DQ-M1 — Is the MovementRecord a plan/journal record, a fact, or both? — OPEN

**PROPOSED:** Plan/journal first (one record per movement with cause/authority/visibility). Write a fact only when
content or knowledge needs to query it; existing `moved` can be used for a page-confirmed/observable movement, while a
background movement should not become a Public fact automatically. No new DB table.

### DQ-M2 — May a principal move off-page when they are not in the current scene? — OPEN (recommendation: page-first; no silent principal moves)

**PROPOSED:** No in ordinary play. Page-first applies to principals whether or not they are currently staged. A
principal can be relocated only by a Page movement or an explicit Summary skip. If the operator wants an open-ended
life mode where off-page principals live their own lives, that must be an explicit mode with its own visibility rule,
not a hidden default. This is the costliest part of page-first; the operator should confirm or relax it.

### DQ-M3 — How does an actor-chosen movement get rendered? — OPEN

**PROPOSED target:** generate the option from the actor's state + activity/place targets; select it through the one
selector/manager; render it with a generic movement beat or an authored scenario beat. Start with authored movement
storylets where a scenario has specific content, and prove the generic option/contract before migrating all activity
movement.

### DQ-M4 — Can a scenario event move a principal? — OPEN (recommendation: page/skip only; never silent)

**PROPOSED:** Yes, but only as an authored scenario beat (Page) or an explicit skip (Summary). Never a silent
Background move. The beat may move the named actor/roles; its contract must render the compliance/response, and it
does not create consent or an act. If the operator wants a pure social fact (“everyone goes through to dinner”), that
is exactly the scenario beat's authored role.

### DQ-M5 — What is the rule for an open encounter/scene? — OPEN (recommendation: no preemption; act ownership preserved; exact movement cases still need implementation)

**PROPOSED:** No principal autonomous/join/leave movement steals the beat. The encounter's act ownership and finish
rules remain. An exit is legal only through an authored exit/withdraw beat (the existing shapes). The movement decision
can become a pending intention, but not a silent state change. A scenario beat that moves a principal waits for the
encounter/beat ownership, like any required scenario beat.

### DQ-M6 — Do we enforce adjacency/reachability for autonomous moves? — OPEN

**PROPOSED:** Yes for generated options: only reachable declared places/activities. Authored storylet relocations keep
their existing authored semantics; the page stages the walk. No in-transit state in v1. A movement to an undeclared or
unreachable place is a named failure, not an inference.

### DQ-M7 — How are simultaneous background moves resolved? — OPEN

**PROPOSED:** deterministic due/actor order; background world-tick targets only stable places/activities; `move_to`
another actor stays a page/staged action. No simultaneous chase resolution in v1.

### DQ-M8 — Are attendance and location the same thing? — OPEN

**PROPOSED:** No. Joining an activity implies participating and being at its place; leaving ends participation and
does not force a move; activity close never moves anyone; expected roles are not joins.

---

## 6. Acceptance

The movement design is proven when:

1. The husband chooses the game room from his own state and an actor-initiated beat moves him; the inspector shows
   the choice, the target activity, the utility/tiebreak and the movement record; the page shows the walk.
2. The wife chooses the garden or the terrace and the other man chooses to follow; the follow is a page/staged move,
   not a silent teleport, and the pair's scene/presence reflects it.
3. Guests arrive and leave through scenario events; the background cast changes; principals are not moved silently.
4. A required dinner beat moves the party through only when its page plays; it does not hijack an open encounter;
   its missed window is a named block if it cannot play.
5. Prose cannot move a principal out of a staged place, cannot contradict a declared move, and cannot turn a
   background move into a new public fact.
6. A background actor hiding in the kitchen is known to be there in truth but not to a character who cannot see; the
   movement does not leak knowledge. Hiding vs off-stage remains distinct.
7. A skip/montage has explicit destinations/records; it does not invent actor locations, and no required beat is
   jumped over.
8. Replay reconstructs every movement and location from the journal; two runs with the same seed produce the same
   movement decisions, or the policy/version that differs is named.
9. A move never creates contact, consent, an act, a discovery or an encounter by itself; those gates remain.
10. No scenario-specific world movement lives in a global world-beat rule; a Party actor move does not become an
    implicit Campground behaviour.

The implementation phases and tests are in
[WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md](WORLD-SCENARIO-TIMETABLE-IMPLEMENTATION-PLAN.md).
