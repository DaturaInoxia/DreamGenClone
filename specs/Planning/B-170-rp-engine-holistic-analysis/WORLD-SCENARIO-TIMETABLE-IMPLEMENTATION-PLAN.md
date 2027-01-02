# World, scenario beats, activities and timetable — implementation plan

**Status: DRAFT — 2027-01-01. D13's background-population concept (D-627a) is corrected to distributed counts
(D-627e, D17); D14's overnight direction is corrected (D-627f: no special couple flow; leave/bed/out; cut scene D18 to
morning); D15's prose-affordance direction (D-627c), D16's generic scenario/time-scale requirement (D-627d), and
D17/D18's venue-attraction/crowd and cut/rest-state requirements (D-627e/f) and D19's optional generic weather
component (D-627j) are recorded. The desired time direction is the
TIME-DESIGN-FORWARD-DISCUSSION.md prior-art comparison (D-627h/i); the current TIME-SYSTEM is as-is and not the target.
B-173/TIME-TEMPO are the implementation foundations (D-627g). Their mechanics and all other design decisions remain open. The earlier D-626 baseline was based
on question-widget responses the operator did not give and is withdrawn. This plan is an analysis of options, not an
authorized ticket.**

Design documents:

- [WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md](WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md)
- [ACTOR-LOCATION-MOVEMENT-DESIGN.md](ACTOR-LOCATION-MOVEMENT-DESIGN.md)
- [WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md) — the detailed options,
  pros/cons, recommendations and impacts for each decision.
- [PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md) — the Party's population, venue,
  timetable, overnight and morning expectations/design.

This plan is deliberately staged so that each slice can be built, targeted-tested and accepted without requiring the
next slice. It does not authorize the full ticket at once. The encounter, act budget, finish ownership and page
verification are protected throughout: a timetable/scenario/world feature may not take an open encounter's beat.

The repository rules apply: targeted tests only; no full-suite run; no git restore; no converter edits for content
changes; no harness sweep without explicit operator authorization; one operator session is the acceptance for an
engine slice. A phase is not “done” until its evidence is logged in the backlog and the relevant design documents are
updated in the same pass.

---

## 0. Decision gates (before code)

The operator must rule the open decisions in the two design documents. The minimum gates for this plan are:

| Gate | Rulings needed | Why the gate matters |
|---|---|---|
| **G-A** | DQ-1 scenario-beat shape, DQ-2 force/required semantics, DQ-3 decision architecture, DQ-6 storage/recurrence | Determines the schema, selector order and acceptance targets. Do not edit `ScenarioSetup` before these are chosen. |
| **G-B** | DQ-M1 record shape, DQ-M2 off-page rule, DQ-M4 scenario principal movement, DQ-M5 open-encounter rule | Determines the plan/journal fields, guards and which phase can move principals. Do not add movement records before these are chosen. |
| **G-C** | DQ-M3 authored vs generated movement and DQ-5 target model | Determines whether Phase 5 is authored-movement content or a generic movement action. Phase 4 can proceed with authored movement only if the operator accepts the interim. |
| **G-D** | D13 mechanics (distributed background counts, local instances vs pool, presence/privacy integration), D14/D18 mechanics (leave/bed/out, husband pretend-sleep, generic cut to morning, stayers at breakfast; no special couple flow), D15 social-mode activity list/venue prose mechanics | D13's distributed concept (D-627a/e), D14's corrected direction (D-627f) and D15's prose-affordance direction (D-627c) are recorded; the mechanics still need choices. D15 no longer makes pool/darts/bar activities. D14's cut/rest/horizon mechanics affect the clock and acceptance. Do not author the Party expansion before these are chosen. |
| **G-E** | D16 timeline/period model and D4 storage: scenario-declared periods/recurrence (day/week/month/year), chapter/period boundaries, summary/skip, horizon and auto-play scaling; read the TIME-DESIGN-FORWARD-DISCUSSION (desired direction), B-173 and TIME-TEMPO-GRANULARITY and record the reconciliation | D16 records the generic requirement (D-627d); the mechanics determine whether the schema is one-day-shaped. The forward discussion (prior-art comparison: story clock, event rate, four-speed law, two clocks) is the desired direction; the current TIME-SYSTEM is as-is, not the target. B-173 is implementation research; TIME-TEMPO is the later design of record for tempo/duration/gap. Do not lock the timeline schema or auto-play/horizon design before this. |
| **G-F** | D17 venue-attraction/attendance/distributed crowd and D18 cut/rest-state mechanics: actor/named-background/crowd venue choice, per-session variation, clumping, expected roles; cut target/roster, active/watch protection, sleep/pretend/leave states | D17/D18 are recorded directions (D-627e/f) but not mechanics. They determine actor policy, crowd counts, scene occupancy, cut transitions and morning roster; do not implement Party night content before these are chosen. |
| **G-G** | D19 weather/environment mechanics: scenario climate/season/current state, location exposure, clock/calendar transitions, D17 availability/appeal/choice effects, prompt/public fact | D19 is the operator's generic weather direction (D-627j); B-062 is legacy design reference only and REQ-N10 is the latest requirement. Do not port B-062 theme gates or make weather a Party-only feature. |

The recommended answers are in the design documents; these gates are where the operator changes them.

**No ScenarioSetup/timeline-schema edit before G-A/G-E; no movement-record/crowd-attendance code before G-B/G-F; no
Party night/cut content before G-D/G-F; no weather/environment content before G-G.** A spike may investigate data
shapes in a branch, but no engine behavior and no content migration. The current docs are not a specification until the
remaining rulings are written into `DECISIONS.md`.

---

## 1. Workstream map

| Workstream | Outcome | Primary areas |
|---|---|---|
| **W1 — Timetable data and occurrences** | Scenario declares activity windows and scenario events; engine resolves due/live occurrences deterministically. | `ScenarioSetup`, a new occurrence read model, validator, editor descriptor, schedule tests |
| **W2 — Movement record baseline** | Existing movers produce one record; page/summary/background visibility exists; no new behavior. | `PlanRecords`, `StateCommitter`, relocation/arena/declared movements, guards, replay |
| **W3 — Scenario events and beats** | Silent scenario world events and page-bound required/candidate beats work, with required reservations and no silent conversion. | `StoryletSelector`, `DramaStepPlanner`, `DramaStepOrchestrator`, scenario event executor, journal |
| **W4 — Actor autonomy and attendance** | Activities have stable participants; principals choose join/leave/move; the choice is a candidate beat, not a teleport. | `AgentDirector`, `AgentPolicy`, activity/attendance model, actor options, movement record, encounters |
| **W5 — Generated movement (if approved)** | The engine can generate a movement option/target and render it with a generic movement beat. | action candidate, contract, movement beat family, scenario overrides |
| **W6 — World-beat cleanup and content** | Party/Campground use scenario events/activities; global world beats stop naming Party content; scenario beats are scoped. | content pack, scenario setup, world beat tags/storylets, migrations |
| **W7 — Authoring and inspection** | Scenario editor can author the timetable/events; session inspector shows occurrences, decisions, movements and blocks. | `DramaKindDescriptors`, editor components, `DramaSessionInspector`, night view |
| **W8 — Acceptance and docs** | A real operator session demonstrates each acceptance; docs/decision log/backlog are current. | backlog, `DECISIONS.md`, HOLISTIC, this plan, design docs |
| **W9 — Party living-world expansion** | More people as distributed background counts (not one moving group; distinct from named background actors), arrivals/departures, venue activities/affordances, buffet, wind-down, leave/bed/out, generic cut to morning, breakfast/departure; no Party-specific engine branch. | Party content/setup, distributed crowd, activities, scenario events, horizon/tests, editor/inspector |
| **W10 — Generic scenario configuration and time scales** | Every scenario configures its own venues/activities/timeline; Party is the one-day prototype; other scenarios can span several days/week/month/year with periods, recurrence, summaries/skips; no one-night/Party engine assumption. | Timeline/period model, recurrence/occurrence, horizon/auto-play scaling, synthetic-scale tests, docs |
| **W11 — Venue attraction and distributed crowd attendance** | Principals, named backgrounds and distributed crowd counts choose live venues with per-session variation; schedule opens/closes windows and can clump/regather; expected roles are not exclusions; no single-group relocation. | Actor/named-background attendance policy, activity appeal, crowd count allocation, visibility/privacy, tests, inspector |
| **W12 — Cut scenes, time shifts and rest/leave states** | Generic cut transition from end of night/period to target morning/period; sleep/pretend/leave states; husband pretence; stayers at breakfast; no special couple flow; optional page/engine time shift. | Actor state/presence, cut transition, knowledge/observation, D16 periods, content/tests |
| **W13 — Weather and environment** | Optional scenario-owned weather: climate/season/time-of-year, current state, venue exposure, clock/event-rate transitions, D17 venue availability/appeal and actor/crowd choice; public world context; no theme gates or Party hardcode. | Scenario/calendar/weather state, location exposure, D17 integration, prompt, tests, inspector |

---

## 2. Phase 0 — Rulings and spec freeze

**Deliverables**

- Operator rulings recorded in `DECISIONS.md` (append-only), when they are actually given.
- The design documents updated from DRAFT to ruled/proposed as the operator decides.
- New backlog items for the phases/slices, with the first-free numbers; do not renumber existing items.
- HOLISTIC §2/§4 re-stamp when a slice lands (not for this design-only phase).
- The recommended first delivery is the Phase 1 + Phase 2 + Phase 3 + Phase 4A slice in §12; the rest remains gated.

**No code, no content, no pack changes.**

---

## 3. Phase 1 — Timetable data model and occurrence read model

**Goal:** make the schedule a real read model without changing which beat plays.

### 3.1 Work

- Extend `ScenarioSetup` with the chosen scenario-event collection and any required schedule metadata.
  Keep the existing `activities` field as the activity windows unless G-A rules a different shape.
- Define the **scenario-declared timeline** (D16/G-E): start/end, period/chapter units, rhythm of activity/window
  recurrence, and horizon. The target model supports spans from the Party's one-day prototype to several days, a week,
  a month or a year; do not make the schema one-night-only. Implementation can stage the units, but the declaration
  must not assume one day.
- Define a code-level **Timetable** read model:
  - occurrences resolved from the scenario timeline, its periods and the declared windows;
  - activity windows (current `ActivityArena` semantics preserved; Party's minute-of-day windows are one configuration);
  - scenario events with trigger/window, required/candidate/silent form and due state;
  - recurrence rules at the declared period (one-shot, daily, weekly, monthly, yearly, explicit occurrences) per the
    ruling; day/week/month/year templates and overrides;
  - the period/chapter boundary and horizon read model, with summaries/skips for long spans.
- Add stable occurrence/event/activity ids that content and facts can reference. Do not use display names as
  identity.
- Add validation to `PayloadSchemaValidator`: all activities/event references, places, roles, storylet ids, windows,
  period/day indexes, duplicate ids, empty required labels, required section data. Missing required schedule fields fail;
  no fallback.
- Add a first read-only surface (at least in the plan/selection debug and tests) that can answer:
  - what is live at minute M (and at a declared period/day/week/month/year);
  - what is due/pending/fired/expired/blocked by clock/period;
  - which occurrences are for period/day D.
- Define whether an activity/event with no period is daily or one-shot according to the ruling; encode it explicitly in
  the read model, not as an implicit branch in each caller.
- No selector, chooser, orchestrator or storylet change yet. The current Party's one-day shape is a content fixture,
  not an engine assumption.

### 3.2 Candidate files

- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs`
- new: `DreamGenClone.Domain/RolePlay/Drama/World/Timetable.cs` (or the operator-approved name)
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/TimeframeProfile.cs` (timeline/period declaration)
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`
- tests under `DreamGenClone.Tests/RolePlay/Drama/World/` and `.../Catalog/`

### 3.3 Tests

New targeted tests (names are proposals; the implementing agent owns the actual names):

- an occurrence is live exactly in its half-open window, including a cross-midnight window;
- day/date resolution, a wrapped window across a day boundary, and repeated activity occurrences;
- period resolution at week/month/year scale (synthetic configs), not only the Party's one-day fixture;
- scenario-event due ordering and one-shot vs recurrence at the declared period;
- duplicate/invalid ids, unknown storylet/place/role, equal open/close and invalid period/day produce named failures;
- a schedule with no activities/events produces no occurrence and no engine change (the pre-arena path);
- pinned old scenario payloads still load/replay unchanged;
- a scenario with a longer timeline resolves occurrences at that scale without assuming a one-night shape.

Existing tests that must stay green (targeted): `ArenaChooserTests`, `ConcurrentArenasTests`, `DayCycleTests`,
`PayloadSchemaValidatorTests`, `PackValidityTests`, and the existing scenario-setup tests.

### 3.4 Acceptance gate

A read-only review (test evidence and an inspector/plan line) shows the resolved timetable for the Party at 21:45,
23:00, 02:30 and 07:30, and for multi-day and synthetic week/month/year fixtures. No beat selection change is claimed.
The Party one-day fixture must not be the only shape the read model can decode.

---

## 4. Phase 2 — Movement record baseline

**Goal:** make movement explainable and replayable before giving actors more freedom or the world silent changes.

### 4.1 Work

- Add the movement record to the plan/journal shape (G-B decides plan/journal vs facts; recommendation: plan/journal
  first). Start with the fields in the movement design.
- Convert the existing movers to produce a record and the existing guards to read/authorize it:
  - declared `move` / `move_to` / `withdraw` effects;
  - relocation and arena arrivals (`ArrivedAgentIds`);
  - skip/summary movements where they exist;
  - extracted `moved` facts (as `Extracted`, with the existing guard outcomes);
  - any operator move path.
- Add visibility (`Page`, `Summary`, `Background`) and authority (`Actor`, `Scenario`, `Storylet`, `Operator`,
  `Extraction`) to the record. Existing paths are classified, not widened. A scenario/world authority that moves a
  principal in prose today is corrected to the chosen authority rather than silently kept.
- Preserve `location` as the one state field. Replay derives the location from the recorded movements and the existing
  effect path; do not add a second mutable location.
- Add the inspector/report line: actor, from, to, cause, authority, visibility, step/clock, status.
- No actor autonomy, no world tick, no scenario events yet.

### 4.2 Critical consumer audit

Because movement is a shared primitive, prove each consumer before changing any predicate:

- `ScenePlacement` / `DeclaredMovements`;
- `StateCommitter` Stage 0 relocation/arena;
- `PairPlacementIntegrity` and `MovementIntegrity`;
- `SceneBoundary` separation/close flows;
- `SceneBriefBuilder` / contracts / arrival clauses;
- `Encounter` relocation and finish-place paths;
- `StepPlan` serialization/replay and the journal transcript;
- the `world.*` movement exemption (this is the exception the new authority should replace, not widen).

Each family needs at least one test that fails if the old visible behavior is lost. This is the "shared primitive
changes only with its consumers" rule.

### 4.3 Candidate files

- `DreamGenClone.Domain/RolePlay/Drama/Director/PlanRecords.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Cel/CelEffects.cs`
- `DreamGenClone.Domain/RolePlay/Drama/World/LocationMap.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Director/DeclaredMovement.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Journal/PairPlacementIntegrity.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Journal/MovementIntegrity.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs`
- replay/journal serialization and transcript readers.

### 4.4 Tests

- every existing mover produces the expected record and location;
- a prose move still cannot leave the staged place/return past an authored move;
- a pair that walks out together records each walker, not one arrival carrying the other;
- `withdraw`, relocation, arena arrival, skip and extracted move are classified correctly;
- replay of an old session still reconstructs its location; new plan fields are additive;
- the journal/inspector prints the record without leaking a covert/off-stage actor's true place to the wrong
  reader.

Targeted existing tests: scene placement/relocation, `ActRelocationTests`, `MovementIntegrity`/presence tests,
`PairPlacementIntegrityTests`, scene boundary/committer/replay tests, `SceneActBudgetTests` (no budget change).

### 4.5 Acceptance gate

A movement audit of one existing session shows every location change with a cause, and the same replay yields the same
actors/places. No behavior claim beyond the record/classification.

---

## 5. Phase 3 — Scenario events and page-bound scenario beats

**Goal:** the Party can declare guests arriving/leaving, dinner time, game-room time, and scenario-specific beats;
the engine can run them without stealing the encounter.

### 5.1 Work

- Implement the **scenario event executor** for the chosen forms:
  - silent world event: at due time apply the event's world effects (activity open/close, background presence, facts);
  - candidate scenario beat: offer its Storylet as a candidate;
  - required scenario beat: reserve it in the selection pass.
- Implement the due occurrence state (`pending`, `fired`, `expired`, `blocked`) in the plan/journal. The inspector must
  be able to say why a scheduled beat is not on the page.
- Add the selection pass for required scenario beats in the correct position:
  - after the open-encounter/act ownership and the existing finish/route reservations that own the beat;
  - before the ordinary draw, so a required scenario beat is not lost to a generic world beat;
  - never bypassing an eligible act/open act's ownership;
  - if a required beat is blocked by the encounter, it waits; if its window closes, record the named block (per the
    ruling) rather than applying its effects silently.
- Add candidate beats as ordinary selector candidates with their normal eligibility. A candidate's page/effects commit
  with the beat; an expired candidate does not commit its effects.
- Integrate the **world tick/clock**:
  - silent events due at the boundary fire in due order;
  - a required beat prevents a montage/skip/deferred jump from crossing its window (or the jump clamps at the
    required beat, per the ruling);
  - silent events inside an allowed jump apply in order;
  - a page-bound required event is not converted to a silent world event.
- Ensure scenario beat Storylet scope per the ruling: scenario-scoped content, or a global Storylet the scenario
  deliberately uses. No global content may be scheduled to behave in a way that breaks another scenario.
- Do not yet implement actor-autonomy movement, generated movement or activity attendance. Page-bound beats can move
  principals through the existing storylet/relocation effects, now recorded by Phase 2.

### 5.2 Candidate files

- new scenario event/occurrence executor in `Domain/RolePlay/Drama/World/` or `Director/`;
- `Director/StoryletSelector.cs` (reservation pass ordering);
- `Director/DramaStepPlanner.cs` and `Web/.../Orchestration/DramaStepOrchestrator.cs` (world tick, chronology,
  page/commit);
- `Journal/StateCommitter.cs` (commit event effects with the page; apply silent events);
- `Catalog/PayloadSchemaValidator.cs` and content pack;
- `Journal/PlanRecords.cs` and inspector views.

### 5.3 Tests

New targeted tests (proposals):

- a silent event fires once at the due boundary and writes its activity/background effect;
- it does not fire twice, does not fire before its window, and does not reset a clock skip;
- a required beat reserves the beat when no encounter/act owns it;
- a required beat does **not** steal an open act/encounter; it waits;
- when its window closes while blocked, the block is named and the effect did not commit silently;
- a candidate beat is selected/omitted normally and its effects commit only on its page;
- a montage/pass/skip cannot jump over a required beat; silent events in the interval are processed in order;
- a scenario beat's effects commit with its page and are not re-applied by the world tick;
- a required beat does not reset the encounter identity/budget/frame (existing D-366/D-368 invariants);
- the same event/storylet cannot run as a global side effect in another scenario.

Existing targeted tests: `SceneActBudgetTests`, `EncounterRouteTests`, `FinishReservationTests`,
`EscalationIsNeverExcludedTests`, `PostEncounterTests`, `SceneThreadTests`, `ConcurrentArenasTests`,
`ArenaChooserTests`, `PackValidityTests`, `SelectionAlternationTests` (report pre-existing reds separately).

### 5.4 Acceptance gate

A source + targeted-test slice with an operator session (or a single approved session) where:
guests arrive/leave; dinner/game-room time is declared; a required scenario beat waits for an open encounter; an
activity montage does not cross a required beat; the inspector names each event state. The world change of a silent
event is visible in the journal before the next page.

---

## 6. Phase 4 — Actor autonomy and activity attendance

**Goal:** actors choose activities and movement rather than being assigned by the schedule.

### 6.1 Work

- Add the stable **activity participation** relation to state/facts (activity id, actor, status/time). Stop relying on
  the word-named `joined-activity` as the identity.
- Define the actor option set per the movement design:
  - stay;
  - join a live activity (participation + location);
  - leave an activity (participation ends; location is separate);
  - move to a reachable place for a reason;
  - seek/follow an actor (staged target);
  - character storylet actions (unchanged).
- Build each principal's options from the world, their state and the timetable/scenario events. Expected roles/draw
  and scenario pressure contribute to utility; they do not gate a principal's choice except for real state constraints.
- Reuse the existing `AgentPolicy`/`AgentDirector` scoring vocabulary and rounds; do not add a second desire model.
  Journal options, scores, chosen action, utility/reason and tiebreak.
- **First slice (if G-C says so):** use authored movement Storylets with concrete actor/activity/place targets; the
  actor manager now proposes them instead of the world lane. This proves autonomy without inventing generic prose.
- **Target slice:** generated options produce a movement candidate and a generic movement beat (Phase 5).
- Movement visibility/authority per Phase 2 and the design:
  - principal join/move is a page beat (or explicit skip), not a silent world change;
  - background worlds may be silent;
  - an open encounter's act ownership is not bypassed; a principal's exit/join is legal only via existing authored
    exit/interruption beats;
  - joining an activity never creates contact/consent/scene.
- Activity chooser remains the occasion-resolution pass. It must not teleport anyone; a pass/skip does not change
  principals' locations. Scenario required beat rules from Phase 3 apply above it.
- Scenarios can move named principals only via a scenario beat page/skip, per G-B.

### 6.2 Candidate files

- state/facts: activity occurrence/participation (prefer facts/derived state; no duplicate location);
- `Director/AgentPolicy.cs`, `AgentDirector.cs`, `DramaStepPlanner.cs`;
- `Director/StoryletSelector.cs` (movement candidates, no second scheduler);
- `World/ArenaSchedule.cs`, `ArenaChooser.cs` (read stable ids/attendance);
- `Web/.../DramaStepOrchestrator.cs` (selection/commit);
- `Journal/StateCommitter.cs` and movement record;
- content setup and movement storylets.

### 6.3 Tests

New targeted tests (proposals):

- an actor's utility changes with state and activity draw; the same seed gives the same choice; a different state
  gives a different choice;
- a principal who chooses an activity gets a movement beat and the location changes only on that page;
- leaving an activity does not move the actor; joining does;
- an activity's expected role does not cause a teleport; nobody joins because the activity expects them;
- a background guest can be moved by a silent event; a principal cannot be moved silently;
- a scenario beat can move a principal through its page; a silent event cannot;
- an open encounter's act still owns the beat; an actor's join/leave cannot steal it; an authored exit still works;
- joining/co-presence does not create contact, an act, a discovery, or an encounter;
- activity pass/skip/montage does not change a principal's location;
- no activity/attendance code branch names the Party or Campground;
- replay reproduces the same actor choices and movement records.

Existing targeted tests: all `AgentDirector*`/`AgentPolicy*`, `SelectionAlternationTests`, `SceneActBudgetTests`,
`EncounterRouteTests`, `PostEncounterTests`, `ConcurrentArenasTests`, `ArenaChooserTests`, movement/placement/committer
suites.

### 6.4 Acceptance gate

An operator session (one, if approved) where two actors make different activity/movement choices from their state,
the page shows each, and the inspector shows options/scores/choice/movement. No act/encounter regression.

---

## 7. Phase 5 — Generated movement (only if G-C approves)

**Goal:** remove the per-actor/per-activity content multiplication.

### 7.1 Work

- Define a first-class **movement action candidate** (actor, target activity/place, purpose/reason) and its generic
  contract.
- Make the generated option selectable through the one selector / actor manager, not a separate scheduler.
- The page contract names the actor, origin, target and reason; the arrival/walk staging remains the engine clause.
  The writer may supply the style/reason but may not change the destination.
- Keep authored scenario movement beats as overrides/special cases.
- Background movement remains a world-tick operation; generated movement for principals is page-first.
- Prove the generic form on one Party activity/actor pair before wider content.

**Gate:** Do not start Phase 5 until Phase 4's authored-movement autonomy is accepted (if that interim is used) and
the operator has approved the generic movement/contract model.

---

## 8. Phase 6 — World-beat cleanup and scenario content

**Goal:** use the new model in the real scenarios; remove scenario-specific behavior from global content.

### 8.1 Content and engine work

- **Party**:
  - declare the timetable's scenario events and required/candidate beats for the party's own moments (guests
    arrive/leave, dinner/time, game-room opening, etc.);
  - convert the `world.movement.*` family and `world.join-the-party` into the appropriate scenario beat/actor
    movement/activity arrangement, or retire them when a generated/activity path replaces them;
  - give activities stable ids and participant facts where needed;
  - keep the party's own cards/game-room/hot-tub content as content, not an engine branch;
  - ensure the post-encounter regular-life window still finds generic world/ambient beats (D-478/D-479/D-517
    unchanged).
- **Campground**: add the day-template timetable/activities/scenario beats; prove the same engine model works for days
  without a Party branch.
- **World beats**: classify generic vs scenario-specific; global world beats may not name Party rooms/activities.
  Scenario-scoped world beats remain scoped. Keep the world lane optional/ambient.
- **Packs**: manifest, seed, pack validity. Per the repository rule, content is edited in `content/drama`; do not edit
  migration converters unless the operator explicitly authorizes it. A `drama-seed` run and pack validity are the
  evidence; no publish/restart unless the operator asks.

### 8.2 Acceptance

The Party's guests/activities use the new timetable; the Campground has a recurring day template; a generic world beat
works in both. The pack validates; target relevant content tests. Check that no scenario event is running from a
global side effect.

---

## 9. Phase 7 — Authoring and inspection

**Goal:** the operator can author and see the model.

- Scenario editor: dedicated fields for scenario events/required/candidate/silent modes, trigger/window/day/recurrence,
  activity effects, storylet link, validation messages. The current raw JSON activities field is not sufficient for
  this feature.
- Session inspector/night view: timetable occurrences, event states (`pending/fired/expired/blocked`), required beat
  history, actor movement records, activity participation, actor choices/scores, and "why no page" reasons.
- Keep the existing rule: every RP behavior control is UI-backed. If any new timetable/chooser knob is engine-only,
  it is either moved to settings or explicitly justified as authored scenario data.
- No raw id dumps: resolve places/activities/storylets/actors for the operator.

### Tests

- editor round-trip/validation for a scenario event and an activity;
- inspector shows a blocked required beat, a silent event, and a movement record;
- open/closed timeline and schedule display;
- no scenario-specific names in engine tests.

---

## 10. Phase 8 — Acceptance, logs and documents

### 10.1 Required evidence

For each landed slice:

- targeted tests (unit/orchestrator) — report any pre-existing reds separately;
- an operator session for the behavior (the acceptance), not just a unit test;
- pack validity/content evidence for content changes;
- no app publish/restart unless the operator asks;
- if a harness run is used, only with explicit authorization and a single run; no multi-seed sweeps.

### 10.2 Documents to update in the same pass

- this plan and the two design docs;
- `DECISIONS.md` (append-only; each new ruling and supersession);
- `DRAMA-BACKLOG.md` items/evidence and `HOLISTIC-STATE-2026-11-29.md` §2/§4;
- `TIME-AND-OCCASIONS-DESIGN.md` / `TIME-SYSTEM-DESIGN.md` for occurrence/clock changes;
- `ENCOUNTER-ENGINE-REFERENCE.md` and `NIGHT-INVARIANTS.md` for per-beat authority/required reservations;
- `ENGINE-MAP.md` when the built state changes;
- the movement contract/consumer docs if a shared primitive changed.

---

## 11. Risks and controls

| Risk | Control |
|---|---|
| The world tick becomes a second story director | One selector; world tick only applies silent world changes; required beats reserve in the selector. No page content is chosen in the tick. |
| A scenario beat steals an open encounter | Required beats wait; reservation passes run after encounter/finish/route ownership; tests for D-366/D-368 and act ownership. |
| The schedule teleports a principal | Page-first; authority/visibility records; no silent principal background move; scenario principal movements only as page/skip. |
| Actor autonomy makes prose generic/mechanical | Authored movement beats first; generic movement requires its own gate and content review; scenario beats can override. |
| Hidden world changes surprise the reader | Records, next-beat context, inspector; public facts only through channels; no public knowledge leak. |
| A montage hides a required beat or a required beat deadlocks the clock | Required beats clamp jumps; required beats wait for encounters and record blocking; explicit silent world event for things that must happen regardless. |
| Activity/attendance facts use words and collide | Stable ids; occurrence/participation model; existing `joined-activity` content migrated or kept only as display text. |
| A background count is invisible to privacy/exposure | The local count is not included in visible occupancy/audience/cover reads; a full room reads as private | D13/D17 integration: consumer audit + tests for every visible-occupancy consumer; local counts count as presence but have no individual beliefs |
| The background group becomes one moving unit | Authored group shifts relocate the crowd or make the same choices every session | Distributed local counts + D17 venue attraction/attendance; no single-group relocation; per-session variation/clump tests |
| Venue attraction ignores principals/expected roles | The husband cannot choose the hot tub because `hot-tub` expects wife/other; the same actors always choose the same venues | Expected roles are not gates; actor/named-background/crowd venue choice with seeded variation; test all three at hot tub in some sessions, not others |
| The Party still ends at breakfast | `breakfast` keeps `closing`, so breakfast/getting ready to leave cannot play | D14: remove breakfast closing; add later departure closing; update horizon/auto-play tests deliberately |
| A special couple overnight flow sneaks back in | A scheduled `late-night`/`morning-encore` activity, private lane, or forced/guaranteed wife+other outcome | D14 correction (D-627f): no special flow; people leave/bed/out; ordinary privacy only; retire/rescope special activities; tests for no special couple trigger |
| The cut to morning is a hidden skip or loses the roster | Time skip jumps without leave/bed/sleep states, stayers/leavers, or active/watch protection | D18: generic cut with roster/location transforms, rest states, stayers at breakfast, active/watch/required protection |
| Micro-activities fragment the chooser | Every pool/darts/bar/smoke/vape/food item becomes its own ActivityArena | D15 direction: props are venue/prose, not activities; social modes that need a beat are activities; test no per-amenity candidates and one due activity per beat |
| New flags become hidden fallbacks | Validation at load; no default for missing required schedule data; every decision/record names its reason. |
| A shared movement/relocation change breaks watcher/encounter behavior | Consumer audit and one test per family; targeted regression sets; preserve relocation/arena/watcher/finish invariants. |
| Scope explosion | Phase gates; actor autonomy starts with authored movement if approved; D16 week/month/year timelines and D17/D18 are requirement workstreams, not optional later features; stage units but keep the model generic. |
| Old pinned sessions break | Additive plan/schema fields; old pins replay; no silent reading of new required fields in old data; named migration where required. |
| Timetable/chooser double authority | Activity chooser only montage/play/pass/skip; required events/act ownership above it; no storylet choice in chooser. |

---

## 12. Recommended first slice (not ruled)

This is the recommended concrete first delivery while keeping the full design. It remains gated on DQ-6 (timetable
storage/recurrence) and DQ-M1 (movement-record shape), and no part of it is authorized yet:

1. **Phase 1** — scenario event data + occurrence read model (no behavior change).
2. **Phase 2** — movement record baseline for existing movers (no new behavior).
3. **Phase 3** — the Party's guests arrive/leave as silent world events; one required scenario beat for a party
   moment; required reservation and no-montage-over-required rule.
4. **Phase 4A** — authored actor-initiated movement for one principal and one activity (e.g. the husband choosing the
   card room), with the actor manager choosing it, a movement record, and a page.

This slice proves the whole concept: scenario-owned events, a page-bound scenario beat, timetable occurrences, actor
autonomy, one location truth and encounter protection — without yet building generic movement generation, full
activity attendance, Campground content or a second scheduler.

**It must not be called "fixed" or "landed" until the operator session confirms the observable behavior.** Unit tests
alone are not the acceptance. This slice does not settle the full Party population/venue/morning expansion in §13; that
waits for D13/D14/D15/D17/D18. It also does not settle D16's multi-scale timeline; the Party's one-day shape remains a
configuration, not an engine assumption.

---

## 13. Party living-world expansion (new expectations, 2027-01-01)

The operator has now specified the Party as a populated house (more people than the cast, arrivals, living-room gather,
kitchen/buffet, casual cards, dance side, hot tub, game room affordances, garden smoke/vape, wind-down, bed/overnight,
morning breakfast and getting ready to leave). This is **W9** and opens **D13/D14/D15/D17/D18** in the decision analysis. It is
not part of the first slice and no part of it is authorized. See
[PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md).

### 13.1 Work items

**Population (D13 — distributed concept; mechanics open).**
- The direction is distributed background counts representing random people; reusable in other scenarios, not
  story-important, distinct from named background actors. The existing named background cast stays. People may be at all
  venues early; counts exist at several venues at once. This is **not** one group actor that moves venue to venue.
- Choose the mechanics: background-group actor kind vs separate population state; local per-venue counts vs split pool;
  how local counts satisfy presence/`guests`/activity expectations; headcount/arrival/leave/sleep; the privacy/occupancy
  consumer audit.
- Integrate local counts with visible occupancy/privacy/exposure/facade/audience/observation and the prompt; no individual
  beliefs/story influence; no double-counting with named agents; shared-primitive tests per consumer family.
- Arrival/departure/wind-down are scenario events (silent or page), not narrative-only `world.guest-*` beats.
- Venue choice/distribution is D17, not authored whole-group movement; session variation is required.

**Venue attraction, actor attendance and distributed crowd (D17 — direction; mechanics open).**
- Principals, named background actors and anonymous crowd counts choose live venues; the schedule opens/closes windows
  and provides appeal/social cues. Priya may go to the hot tub in one session, the game room in another, or stay in the
  kitchen; the wife/husband/other may choose to check out venues.
- The schedule can clump/regather people (buffet, hot tub, card/music cue), leaving another venue freer for a time. The
  wife/husband/other may all be at the hot tub in some sessions but not every session.
- Expected roles are not exclusions: the current `hot-tub` expected roles (wife/other) must not block the husband or
  other principals from choosing it.
- Attendance is independent of which activity gets a page; the chooser/selector still picks the beat. No Party-specific
  attendance branch; seeded variation/replay.
- Implement the principal/named-background choice policy, crowd count allocation, activity appeal/social cues, client/
  inspector and tests.

**Venue/activity content (D15).**
- Living room: gather/drinks, casual cards, dancing/side area.
- Kitchen: all-evening food/drinks; timed buffet; morning breakfast.
- Game room: the card/game-room social mode; pool table, dartboard, bar and fireplace are **prose/venue affordances,
  not activities**. The existing room-graph cover objects remain stateful venue data, not activity entries.
- Garden: air/smoke/vape as a garden activity with tags.
- Hot tub as its own activity; all principals may choose it.
- Living room remains the gather/arrival hub.
- Multiple social-mode activities per venue are allowed where they need a beat/choice; do not make every prop/amenity an
  ActivityArena.
- Buffet serving event/time; guest wind-down/leaving events; bed/turn-in; guests leave/bed/out; cut to morning; morning
  breakfast/get-ready/leaving.
- Keep existing named background actors; decide whether old activities are kept/renamed/replaced.

**Overnight, cut and morning (D14 corrected/D18 — mechanics open).**
- **No special couple flow/private lane.** The overnight is ordinary quiet because people leave or go to bed and are
  asleep/pretending asleep; the wife+other opportunity is ordinary privacy, not a scheduled couple benefit. Retire/
  rescope `late-night` and `morning-encore` special pair activities.
- The scenario must make people leave and go to bed; they are then out of the active session. The husband may go to bed
  but pretend to sleep if he suspects/knows and wants to watch/catch; this is actor state, not a forced script.
- Implement D18 rest/leave states and a generic cut transition to the next morning: stayers at breakfast, leavers out,
  sleepers awake; no hidden skip of active/watch/required content; no Party-only night skip.
- Breakfast is the next day's “what happened” and must be playable after the cut. Remove `closing` from breakfast; add a
  later closing/departure activity/event after breakfast/get-ready/departure.
- Any morning encounter is ordinary actor choice, not a scheduled pair activity; some sessions may have it, others return
  to ordinary life. No hard-coded type branch.
- No hard-coded Party phase enum; phases are activity windows/events/attraction and a declared cut.

**Tests/acceptance.**
- Arrival/gather + no principal teleport; named cast retained; local crowd counts at multiple venues, not one group unit.
- Background local counts present in visible occupancy/privacy/exposure; no individual group beliefs/story influence;
  prompt context.
- D17: different sessions produce different venue choices (Priya hot tub/game room/kitchen); principals can all be at the
  hot tub in some sessions and not others; expected roles don't exclude; clump/empty venue; attendance independent of
  page; replay deterministic.
- Multiple activities at one venue where they are social modes; chooser not fragmented; no Party-specific engine branch.
- Pool table/dartboard/bar and other fine props are venue/prose, not separate ActivityArena/state/population entries;
  the game-room social mode still plays; existing room-graph cover behavior is preserved.
- Buffet served; wind-down/leaving; no special couple flow; people leave/bed/out; husband pretend-sleep possible and
  state-driven; no special `late-night`/`morning-encore` trigger; ordinary privacy may allow an encounter but not force.
- D18 cut: stayers at breakfast, leavers out, sleepers wake; active/watch/required content not skipped; generic for other
  scenarios; cut-page vs engine-only per decision.
- Breakfast after cut; horizon after breakfast/get-ready/departure; auto-play reaches it; old Party horizon assumptions
  updated deliberately.
- One operator session for the observable night; no harness sweep without approval. Unit tests alone are not acceptance.
### 13.2 Dependencies and risks

- **D13** can force a shared-primitive change (visible occupancy/privacy). Do it with the consumer audit and tests; do
  not add a group count to prose only. The population is distributed local counts, not one moving group.
- **D14** is corrected: no special couple flow/private lane; people leave/bed/out; husband may pretend sleep; a D18 cut
  reaches the morning. It must update existing horizon tests/docs; do not add a special morning pair activity or silently
  keep `late-night` as a couple lane.
- **D17/D18**: venue attraction/clumping and cut/rest states are generic. Do not hard-code the Party's clump, couple
  outcome, night skip or morning roster; expected roles are not gates; the husband's pretence is actor state.
- **D15** must not flood the chooser with micro-activities; social modes that need a beat are activities, fine props are
  venue/prose affordances, and stateful room-graph cover objects remain separate venue data.
- **Auto-play/time**: a 10:30–11:00 horizon may exceed the current measured step cap; check the cap and the 960-minute
  span. Increase the cap only if the scenario actually needs it; do not weaken the horizon test.
- **Content migration**: pack/seed/manifest and existing pinned sessions; content edits in `content/drama`; do not edit
  migration converters unless the operator explicitly asks. No DB table for the group population unless a later query requirement
  demands it.

---

## 14. Generic scenario configuration and multi-scale timelines (D16 / D-627d)

This is a cross-cutting requirement, not a Party-only enhancement: **every scenario configures its own venues,
activities and timeline**, and the timeline may span several days, a week, a month or a year. The Party is the one-day
implementation prototype; its rooms/activities/phases/19:00–11:00 shape must not become engine assumptions. D16 is
recorded in the decision analysis; the period/timeline mechanics remain open. Read **TIME-DESIGN-FORWARD-DISCUSSION.md**
(the desired direction: prior-art comparison, story clock, clock as substrate/event rate, four-speed law, two clocks), then
**B-173** (continuous world clock / duration step research) and **TIME-TEMPO-GRANULARITY** (the later design of record
for tempo/scene-duration/gap). The current **TIME-SYSTEM/TIME-AND-OCCASIONS** designs are as-is, not the target. Adopt
the clock/duration-step/timeline-end foundation, use TIME-TEMPO for tempo/duration, and apply the D17/D18 amendments
rather than restoring per-turn tempo dwell or deterministic character schedules. See master design §1.1–1.2.

### 14.1 Work

- Define a scenario timeline declaration: start/end, time unit/period, chapter/period boundaries, recurrence,
  quiet windows and horizon. Support the target period units or an equivalent generic period model; the current
  `TimeframeProfile.ChapterUnits` only night/day.
- Record the three-way time foundation: the TIME-DESIGN-FORWARD-DISCUSSION prior-art research is the desired direction (story clock,
  clock as substrate/event rate, four-speed narrative duration, two clocks); B-173 supplies absolute story clock/duration
  step/end-extend; TIME-TEMPO supplies tempo-mode/scene-duration/gap/granularity. No per-turn tempo dwell; D17/D18
  overrides. Write the vocabulary crosswalk (B-173 step/moment/beat vs Drama step/page/beat) before implementation.
- Generalise the clock/period machinery: `DayCycle` is night/day-specific; week/month/year scenarios need generic
  boundaries, summaries/skips, drift and occurrence resolution. Do not simulate a year minute-by-minute.
- Generalise horizon/completion and auto-play: Party's 07:00/10:30 horizon and 60-step cap are content values, not
  universal constants. Long scenarios need per-chapter/period budgets or explicit skip; required beats still protected.
- Keep venues, activities, props, scenario events and background groups scenario-declared; no Party room/activity names
  in engine rules. D13/D14/D15 are prototype configurations of generic features (D14 corrected); D17/D18 are generic
  attendance/cut mechanisms too.
- Authoring/inspector: timeline/period view, occurrences, horizon and scales; a Party one-day schedule is not a special
  editor mode.
- Content examples: Party one-day, Campground multi-day, synthetic week/month/year schedules. The Party content and
  Campground content must not be the only tests.
- Documentation: `TIME-AND-OCCASIONS-DESIGN`, `TIME-SYSTEM-DESIGN` and the D16 decision analysis must carry the
  configurable-scale requirement.

### 14.2 Tests/acceptance

- One-day Party fixture; 14-day Campground fixture; synthetic week/month/year timelines.
- Occurrence/period resolution at each scale; recurrence patterns; templates/overrides; quiet windows.
- Long-span compression/skip: drifts/horizon/required beats protected; no minute enumeration of a year; performance
  bounded.
- Horizon/auto-play scale by chapter/period; no universal Party one-day assumption.
- Content/editor/inspector shows configured periods and occurrences; no Party-specific engine branch.
- Targeted tests and one operator session for the prototype; unit tests alone are not acceptance.

### 14.3 Risks

- The Party prototype hard-coding 19:00–11:00, its phases, or a 60-step/07:00 horizon into the engine.
- Week/month/year recurrence collapsing to a daily loop; no period semantics.
- A year of minute beats/occurrences; auto-play/horizon truncated.
- A new calendar/timeline kind chosen independently of D4 storage; duplicated occurrence model.
- Tests that only exercise the Party one-day fixture and conceal non-generic assumptions.

This section is a requirement/analysis workstream, not an authorization to change the engine before G-E and the other
gates are decided.

---

## 15. Venue attraction and distributed crowd attendance (D17 / D-627e)

The operator corrected two assumptions: the background group is **not a single unit** moving venue to venue, and the
venues/activities must affect people's choices rather than being a passive schedule. People may be at all venues early;
Priya may choose the hot tub, game room or kitchen depending on the session; the wife/husband/other may check out
venues and can all be at the hot tub together in some sessions but not every session. The schedule can clump/regather
people at a location and leave others freer for a time. This is a generic D17 workstream, not a Party-only addition.

### 15.1 Work

- Define the attendance/venue-choice model: principals use their actor policy/state; named background actors get a
  lightweight venue-choice policy; anonymous crowd counts are distributed across live venues by a seeded attraction/
  attendance model with inertia and splitting. The crowd is not a story-agent and there is no single-group relocation.
- Reconcile B-173's schedule-template/off-screen-advance wording: schedules provide availability/defaults/event times;
  D17 owns actual venue choice; principals remain page-first and are not silently relocated by off-screen advance.
- Define activity/venue appeal and social cues: activity draw, scheduled attractions (buffet, hot tub, cards, music),
  the living-room fallback, clumping/empty venues. The schedule opens/closes windows; it does not force the same choices.
- Expected roles are not exclusions: the current `hot-tub` expects wife/other but the husband or other principals must
  be able to choose it if state/relationships permit. Clarify which fields are expectations/weights vs eligibility.
- Keep attendance independent of whether an activity gets a page; the chooser/selector still decide play/pass/skip/
  montage. Record/attendance decisions and seed are replayable.
- Ensure local counts integrate with visible occupancy/privacy/cover/audience and the prompt (D13); no individual
  beliefs/story influence, no double-counting with named backgrounds.
- Build/verify the actor policy, named-background policy, crowd count allocation, venue attraction data, UI/inspector
  (who went where and why), and tests.
- Other scenarios declare their own venues/attractions/activities; Campground beach/fire-pit is an example. No Party
  names/branches in engine.

### 15.2 Tests/acceptance

- Different sessions produce different choices: Priya hot tub/game room/kitchen; the wife/husband/other choose venues
  and may all be at the hot tub in some sessions and not others.
- A scheduled attraction can clump people at a venue and leave another freer; clumping is emergent, not a forced rule.
- Expected roles do not exclude; the husband can choose the hot tub; no party-specific branch.
- Local counts at multiple venues at once; no single-group relocation; arrival/wind-down/leave/sleep distribution.
- Crowd counts feed privacy/occupancy; no individual beliefs/story influence.
- Attendance independent of page selection; replay deterministic; Campground/custom schedule fixture.

### 15.3 Risks

- One group moving as a unit; deterministic same choices every session.
- Expected roles accidentally acting as eligibility gates.
- Attendance becoming a second scheduler or forcing page selection.
- Crowd counts not integrated into privacy/observation; or the crowd gaining story agency.
- Party-specific attraction/clump code instead of a generic venue/activity model.

---

## 16. Cut scenes, time shifts and rest/leave states (D18 / D-627f)

The overnight must have **no special couple flow**: people leave or go to bed and are out of the active session, the
husband may pretend sleep if suspicion/knowledge drives him, and a **cut scene/time shift** takes the night to the next
morning. The actors who stayed are at breakfast. The ability to do cut scenes/time shifts is a key generic concept and
must work for other scenarios too.

### 16.1 Work

- Define session/rest states: active, sleeping, pretending-to-sleep, left/out. Sleepers/leavers are out of active
  selection; the husband's pretending state is present/deceptive and tied to his suspicion/knowledge. No special rule
  forces a couple encounter or a catch.
- Define the generic cut transition: target time/period (D16), target place, roster/location transforms, stayers at
  breakfast, leavers out, sleepers wake; optional rendered cut-scene page vs engine-only time shift; journal/cause.
- Start from B-173's 0-moment pure time skip/clock marker but do not stop there: D18 adds the rest/leave/pretence
  states, stayer/leaver roster and cut page; a pure skip alone does not satisfy the overnight transition.
- Integrate with the clock/period system and D16 scales: cuts can jump hours/days/weeks/months; no minute-by-minute
  enumeration; no universal 60-step/Party horizon; auto-play/horizon scales by chapter/period.
- Protect active/watch/required content: the cut must not swallow an open watch/encounter/required scene; no hidden
  skip. The husband's pretend-sleep/watch path is content, not a scripted catch.
- Retire/rescope the special `late-night`/`morning-encore` pair activities; private rooms remain ordinary; breakfast is
  playable after the cut; remove `closing`; horizon after breakfast/get-ready/departure.
- Track stayers vs leavers, background crowd sleep/away/wake; use the roster in the morning. The Party's bed/leave events
  and cut are content; other scenarios configure their own cuts.
- No Party engine branch; no special couple flow; no special private lane.

### 16.2 Tests/acceptance

- Leaving/bed removes actors from active play; no special couple flow; `late-night`/`morning-encore` are not special
  triggers.
- Husband may pretend sleep based on suspicion/knowledge; observation/catch path does not force; no hidden knowledge.
- A cut to morning places stayers at breakfast, leavers out, sleepers awake; cut does not skip active/watch/required
  scenes; breakfast playable; horizon after departure.
- Generic cut across D16 periods; other scenarios; cut page/engine-only per decision; replay/journaled.
- Old Party horizon/auto-play assumptions updated deliberately.

### 16.3 Risks

- A cut implemented as an opaque Party night skip that loses roster/state/active content.
- Special couple flow or scheduled pair activity sneaking in.
- Sleepers/leavers remaining selectable, leaking knowledge, or the husband's pretence becoming a scripted catch.
- Non-generic cut logic or one-day assumptions; long-span cuts becoming minute enumeration.
- Cuts that are not journaled or not replayable.
---

## 17. Weather and environment (D19 / D-627j)

Weather is an optional generic scenario component, not a Party feature and not the legacy B-062 theme system. B-062 is a
design reference only; REQ-N10 is the latest requirement notes (time-of-year awareness and weather→choice coupling).
The operator has agreed to the recommended scope: scenario climate/season/current state, location exposure, clock/
event-rate evolution, D17 venue availability/appeal and actor/crowd choice, and public world context.

### 17.1 Work

- Scenario weather declaration: optional climate/season/time-of-year, current condition/intensity/description (plus
  temperature/humidity etc. if ruled), and location/venue exposure (indoor/outdoor/sheltered/microclimate).
- Weather state and evolution on the D16 clock/calendar: scheduled weather events/fronts or event-rate rules,
  persistence/transition, seasonal probability tables if needed; seeded/replayable. No hidden per-turn random draw.
- Location/venue effects: weather changes D17 venue/activity availability/appeal and actor/named-background/crowd
  attendance choices; no forced moves, scripts or couple outcomes. Outdoor garden/terrace/hot-tub contexts are exposed;
  indoor rooms are sheltered.
- Public world fact / prompt: weather and time-of-year are public world context (B-174); optional generic world/ambient
  beat; no private knowledge leak unless a scenario declares a hidden condition.
- LLM detection (if used) is a proposal/observation, not the authority; journal the weather state/source.
- Do not port B-062's theme-marker direction, WeatherSeverity narrative gate, theme-affinity bonuses, pacing/intensity
  nudges, legacy weather widget/persistence or LLM-detection authority.
- Other scenarios declare their own climate/season exposure; no Party venue/season names in engine rules. The Party may
  use a simple cool/clear one-night config; Campground can test multi-day/seasonal weather.

### 17.2 Tests/acceptance

- No-weather scenario remains valid; Party cool-night config loads; Campground/seasonal fixture.
- Weather state evolves on the clock/calendar with deterministic replay; weather across cuts/skips (D18) is coherent.
- Outdoor venue availability/appeal changes; actor/named-background/crowd D17 attendance shifts without forced moves;
  no couple/partner outcome is forced.
- Public world state/prompt; no theme-gate/pacing/intensity/theme-affinity coupling; no Party branch.
- Season/time-of-year behavior; location exposure/microclimate; optional LLM proposal does not override the clock.

### 17.3 Risks

- B-062's legacy theme/narrative-gate machinery leaking into the generic D-627 model.
- Weather becoming a Party-specific feature or a hidden random per-turn draw.
- Weather forcing actor moves/scenes/couple outcomes instead of modifying opportunities.
- Weather state/season not replayable or not synchronized with cuts and long spans.
- Scene prompt treating weather as a plot script rather than public world context.