# World, scenario beats, activities and timetable — implementation plan

**Status: DRAFT — 2027-01-01. D13's background-group-actor concept (D-627a), D14's overnight/morning direction
(D-627b) and D15's prose-affordance direction (D-627c) are ruled; their mechanics and all other design decisions remain
open. The earlier D-626 baseline was based on question-widget responses the operator did not give and is withdrawn.
This plan is an analysis of options, not an authorized ticket.**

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
| **G-D** | D13 mechanics (background-group actor kind, per-venue instances, presence/privacy integration), D14 mechanics (overnight private opportunity/social quiet, next-day breakfast, optional morning choice), D15 social-mode activity list/venue prose mechanics | D13's concept, D14's overnight/morning direction and D15's prose-affordance direction are ruled (D-627a/b/c); the mechanics still need choices. D15 no longer makes pool/darts/bar activities; it still needs the social-mode list and venue-prose authoring. D14's horizon/quiet mechanics affect the clock and acceptance. Do not author the Party expansion before these are chosen. |

The recommended answers are in the design documents; these gates are where the operator changes them.

**No ScenarioSetup edit before G-A; no movement-record code before G-B.** A spike may investigate data shapes in a
branch, but no engine behavior and no content migration. The current docs are not a specification until the remaining
rulings are written into `DECISIONS.md`.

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
| **W9 — Party living-world expansion** | More people (background group actors with counts, distinct from named background actors), arrivals/departures, venue activities/affordances, buffet, wind-down, bed/overnight, morning breakfast/departure; no Party-specific engine branch. | Party content/setup, group actors/population, activities, scenario events, horizon/tests, editor/inspector |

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
- Define a code-level **Timetable** read model:
  - occurrences resolved from the timeframe's start/day and the declared windows;
  - activity windows (current `ActivityArena` semantics preserved);
  - scenario events with trigger/window, required/candidate/silent form and due state;
  - recurrence rules (daily activity windows; explicit event occurrence rules) per the ruling.
- Add stable occurrence/event/activity ids that content and facts can reference. Do not use display names as
  identity.
- Add validation to `PayloadSchemaValidator`: all activities/event references, places, roles, storylet ids, windows,
  day indexes, duplicate ids, empty required labels, required section data. Missing required schedule fields fail;
  no fallback.
- Add a first read-only surface (at least in the plan/selection debug and tests) that can answer:
  - what is live at minute M;
  - what is due/pending/fired/expired/blocked by clock M;
  - which occurrences are for day D.
- Define whether an activity/event with no day is daily or one-shot according to the ruling; encode it explicitly in
  the read model, not as an implicit branch in each caller.
- No selector, chooser, orchestrator or storylet change yet.

### 3.2 Candidate files

- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs`
- new: `DreamGenClone.Domain/RolePlay/Drama/World/Timetable.cs` (or the operator-approved name)
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`
- tests under `DreamGenClone.Tests/RolePlay/Drama/World/` and `.../Catalog/`

### 3.3 Tests

New targeted tests (names are proposals; the implementing agent owns the actual names):

- an occurrence is live exactly in its half-open window, including a cross-midnight window;
- day/date resolution, a wrapped window across a day boundary, and repeated activity occurrences;
- scenario-event due ordering and one-shot vs recurrence;
- duplicate/invalid ids, unknown storylet/place/role, equal open/close and invalid day produce named failures;
- a schedule with no activities/events produces no occurrence and no engine change (the pre-arena path);
- pinned old scenario payloads still load/replay unchanged.

Existing tests that must stay green (targeted): `ArenaChooserTests`, `ConcurrentArenasTests`, `DayCycleTests`,
`PayloadSchemaValidatorTests`, `PackValidityTests`, and the existing scenario-setup tests.

### 3.4 Acceptance gate

A read-only review (test evidence and an inspector/plan line) shows the resolved timetable for the Party at 21:45,
23:00, 02:30 and 07:30, and for a multi-day fixture. No beat selection change is claimed.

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
| A background group actor is invisible to privacy/exposure | The group/count is not included in visible occupancy/audience/cover reads; a full room reads as private | D13 concept integration: consumer audit + tests for every visible-occupancy consumer; group actors count as presence but have no individual beliefs |
| The Party still ends at breakfast | `breakfast` keeps `closing`, so breakfast/getting ready to leave cannot play | D14: remove breakfast closing; add later departure closing; update horizon/auto-play tests deliberately |
| The overnight private opportunity is swallowed or forced | A blanket quiet/skip closes the wife+other lane, or the scenario forces sex | D14 direction: social party quiet, private opportunity live; state decides, no force; no skip across a live/possible private window; D9 clamp/block |
| Micro-activities fragment the chooser | Every pool/darts/bar/smoke/vape/food item becomes its own ActivityArena | D15 direction: props are venue/prose, not activities; social modes that need a beat are activities; test no per-amenity candidates and one due activity per beat |
| New flags become hidden fallbacks | Validation at load; no default for missing required schedule data; every decision/record names its reason. |
| A shared movement/relocation change breaks watcher/encounter behavior | Consumer audit and one test per family; targeted regression sets; preserve relocation/arena/watcher/finish invariants. |
| Scope explosion | Phase gates; actor autonomy starts with authored movement if approved; generated movement and weekly/open-ended schedules are separate later phases. |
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
waits for D13/D14/D15.

---

## 13. Party living-world expansion (new expectations, 2027-01-01)

The operator has now specified the Party as a populated house (more people than the cast, arrivals, living-room gather,
kitchen/buffet, casual cards, dance side, hot tub, game room affordances, garden smoke/vape, wind-down, bed/overnight,
morning breakfast and getting ready to leave). This is **W9** and opens **D13/D14/D15** in the decision analysis. It is
not part of the first slice and no part of it is authorized. See
[PARTY-SCENARIO-LIVING-WORLD-DESIGN.md](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md).

### 13.1 Work items

**Population (D13 — concept ruled; mechanics open).**
- The operator's direction is a background group actor representing random people and their count; reusable in other
  scenarios, not story-important, distinct from named background actors. The existing named background cast stays.
- Choose the implementation mechanics: dedicated background-group actor kind vs separate population state; per-venue
  instances vs a split pool; how a group counts for presence/`guests`/activity expectation; count/move events.
- If the group is a world presence, integrate it with visible occupancy/privacy/exposure/facade/audience/observation
  and the prompt; no individual beliefs/story influence; no double-counting with named agents. This is a shared
  primitive and needs tests per consumer family.
- Arrival/departure/wind-down are scenario events (silent or page), not narrative-only `world.guest-*` beats.

**Venue/activity content (D15).**
- Living room: gather/drinks, casual cards, dancing/side area.
- Kitchen: all-evening food/drinks; timed buffet; morning breakfast.
- Game room: the card/game-room social mode; pool table, dartboard, bar and fireplace are **prose/venue affordances,
  not activities**. The existing room-graph cover objects remain stateful venue data, not activity entries.
- Garden: air/smoke/vape as a garden activity with tags.
- Hot tub as its own activity.
- Living room remains the gather/arrival hub.
- Multiple social-mode activities per venue are allowed where they need a beat/choice; do not make every prop/amenity an
  ActivityArena. The D15 direction is that pool/dart/bar and similar fine props are prose/venue data.
- Buffet serving event/time; guest wind-down/leaving events; bed/turn-in; morning breakfast/get-ready/leaving.
- Keep existing named background actors; decide whether old activities are kept/renamed/replaced.

**Overnight and morning (D14 — direction ruled; mechanics open).**
- The overnight is the wife+other private opportunity: the party social venues/background groups go quiet, but the
  private lane remains live. Do not use whole-house quiet and do not skip across the private opportunity while it is
  live/possible. The opportunity is offered, not forced; the session's state decides. Review `late-night` expected roles
  (currently includes the husband) so the pair-alone opportunity is truthful.
- Breakfast is the next day's “what happened” and must be playable. Add an optional state-gated morning wife+other
  opportunity before leaving (a “slut wife” may take one more encounter; other wives may return to regular life), with no
  hard-coded type branch. The other man's availability and the husband's knowledge/location matter.
- Remove `closing` from breakfast; add a later closing/departure activity or event after breakfast/get-ready and any
  morning opportunity. Update `CompletionCheck`/horizon tests, auto-play cap and timeframe documentation; confirm the
  19:00–11:00 span.
- No hard-coded Party phase enum; phases are activity windows and events.

**Tests/acceptance.**
- Arrival/gather + no principal teleport; named cast retained.
- Background group actor present in visible occupancy/privacy/exposure; no individual group beliefs/story influence;
  prompt context.
- Multiple activities at one venue where they are social modes; chooser not fragmented; no Party-specific engine branch.
- Pool table/dartboard/bar and other fine props are venue/prose, not separate ActivityArena/state/population entries;
  the game-room social mode still plays; existing room-graph cover behavior is preserved.
- Buffet served; wind-down/leaving; social-quiet overnight with the wife+other private opportunity available and not
  forced; a willing session takes it and an unwilling one does not; no skip across a live/possible private window;
  breakfast as next-day after-action; optional state-gated morning wife+other opportunity/return; departure/horizon.
- D14 quiet/skip/required interaction; drift and replay; no whole-house quiet.
- New auto-play/horizon tests; old Party horizon assumptions updated deliberately.
- One operator session for the observable night; no harness sweep without approval. Unit tests alone are not acceptance.

### 13.2 Dependencies and risks

- **D13** can force a shared-primitive change (visible occupancy/privacy). Do it with the consumer audit and tests; do
  not add a group count to prose only.
- **D14** changes the Party's end-of-night design; it must update existing horizon tests and docs, not silently add a
  morning beyond a horizon that still closes at breakfast.
- **D15** must not flood the chooser with micro-activities; social modes that need a beat are activities, fine props are
  venue/prose affordances, and stateful room-graph cover objects remain separate venue data.
- **Auto-play/time**: a 10:30–11:00 horizon may exceed the current measured step cap; check the cap and the 960-minute
  span. Increase the cap only if the scenario actually needs it; do not weaken the horizon test.
- **Content migration**: pack/seed/manifest and existing pinned sessions; content edits in `content/drama`; do not edit
  migration converters unless the operator explicitly asks. No DB table for the group population unless a later query requirement
  demands it.
