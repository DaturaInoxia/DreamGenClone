# SCENE FRAMING DESIGN — what shapes a scene before and while it plays

**Status:** design and plan only. No product code changed, no content edited, no pack regenerated, no pack version bumped.
**Date:** 2026-11-19
**Scope:** the **scene frame** — the layers that constrain a scene before it starts and while it plays — and the function
that turns them into the **scene brief** the writer receives. It is deliberately not the finish system, not the position
matrix, and not the memory model: those are settled in `FINISH-SYSTEM-DESIGN.md` (`FSD`), `POSITION-MATRIX-FIT.md`
(`PMF`) and `ENCOUNTER-LESSONS.md` (`EL`), and this document designs **against** them, not over them.
**Inputs read:** `FSD` (2,948 lines, decisions 1-26 and §0.1's correction), `PMF` (§A.1, §C.5, §D.6, §E.7, §F.2),
`EL` (§B, §C, §D, §E), `TIME-TEMPO-GRANULARITY.md` (`TTG`), `PRESSURE-PACING-AND-CONSEQUENCE-PLAN.md` (§3, §8),
`DRAMA-LOCATION-BRIDGE-PLAN.md` (§3.1-3.4), both shipped `ScenarioSetup` payloads (campground `135a9237…`, party
`a3f6e87d…`), the pack `content/drama` (`drama-core@1.3.0`, 471 entries, hash `2cdad678…`), and the code cited inline.

**What this document is not.** Not the ladder (there is no ladder chain: `FSD` §0.1 C-1), not a new engine pass (it is
one pure computation and one prompt section), not a replacement for satiety or the scene boundary (`FSD` §A.1 stands),
and not an implementation.

---

## 0. The ten settled constraints this design is built on

Restated as constraints, not questions. These are the operator's corrections plus the parts of `FSD` this document
consumes.

| # | Settled | Consequence here |
|---|---|---|
| 1 | **Pacing is the existing setting** (`DramaGranularity`: Collapse / Normal / PlayOut). Collapse = 1-2 beats over many stages; Normal = ~4-8 beats, 2-3 stages each; PlayOut = up to 32 beats, one stage each. | Pacing is the **only** source of the beat budget and the beat density. Nothing else may add, cap or convert a budget. §A.3, §D.13 |
| 2 | **Place affordances are authored per location** (surfaces, undress limit, facilities, sound, walk-in). | `LocationDefinition` gains five authored fields (§E.1). Today it carries only `privacy` and `adjacent` (`ScenarioSetup.cs:36-46`). |
| 3 | **Environment is ambient state, not a room property** (the party, everyone asleep, guests gone, a babysitter downstairs). | A per-scenario `environments[]` declaration (§E.1). It sets **traffic** and **discretion**; it is not read off the room. |
| 4 | **Opportunity is a dynamic window in four bands** (brief / some / long / open), written by events, and it can shrink or extend mid-scene. | One new dyad dimension written by events (§E.2), and one content family of window events (§E.3). |
| 5 | **Cover (visibility) and audibility are separate axes**, not room properties. Cover lifts the undress limit, is **chosen** by the pair, feeds `thrill`, and can **degrade or fail** through movement. | Cover is state (`dyad.concealment`) plus a chosen kind carried on a fact; audibility is state (`dyad.noise`) times the place's sound band (§A.1, §D.1-2). |
| 6 | **Believed vs actual presence.** The brief is built from what the characters believe and must never reveal actual presence they do not know. | The brief carries a belief header that may not contradict the `PRESENT` section (§A.4), and §D.8 names the three shipped leak vectors. |
| 7 | **No clock read in the boundary or in pacing.** Beats are narrative granularity, never a duration conversion. Interruption risk comes from traffic × discretion × cover × audibility × how long the pair have been gone, **in beats**. | §0.1's three clocks. The brief never converts beats to minutes and never reads `world.clock.*`. §D.4, §D.11 |
| 8 | **Willingness is one model with two projections** (`FSD` §A.8), evaluated by storylet preconditions in three tiers (will / comply / refuse). | The brief **reads** the tier the candidates already admit; it never re-evaluates willingness and never adds a second evaluator (§A.6, §D.3). |
| 9 | **The scene boundary is non-temporal and evented** (`FSD` §A.1): opens on the pair's first intimacy step, closes on separation, satiety, interruption or a declared end. | The frame supplies interruption *risk*; the boundary still decides the close (§D.10 flags one conflict). |
| 10 | **Satiety, memory and the finish event are settled elsewhere and are not re-opened.** | The brief reads `sceneSatiety`'s inputs only as state; it introduces no memory, no summary job, no counter. |

### 0.1 The three clocks — the correction this document exists to implement

Three quantities were collapsed into one in the legacy system, and `TTG` §1 measures the result (six beats consumed a
sixteen-hour night). They must stay separate, and this document's whole job is to make them separate in one place.

| | what it is | who moves it | what may read it | what may **never** read it |
|---|---|---|---|---|
| **Story time** | minutes since session start; `world.clock.minute` (`CelEvaluator.cs:438`) | the beat's own `Duration` + `Gap` (`WorldAdvancer.cs:179`: `advance = gap + scene duration`) | world storylets (`campground.world.night` reads `world.clock.minute >= 840`), the setting-and-time prompt line (`SettingAndTime.cs:73-110`) | the scene boundary (`FSD` §A.1), the pacing budget, the brief's urgency |
| **Beats** | narrative granularity — how finely a moment is cut | the operator's `DramaGranularity` for the next beat (`DramaGranularity.cs:9-23`, `TTG` §5) | the brief's budget and density, the contract's word band | the clock, the boundary, satiety |
| **Window** | the opportunity for the pair to be alone at all | **events** (a car leaves, a speech is announced, a last guest goes, the husband's golf tee time) | the brief's urgency and interruption odds | anything that decides a scene's length |

**The operator's own three examples, read against the three clocks:**

* *"a quick handjob in the hallway as they only have a few minutes, anybody could come around the corner"* — the **window**
  is brief (a few minutes of story time), the **pacing** is Collapse or Normal (1-5 beats), the **story time** is 4 minutes.
  Nothing here is 4 minutes *per beat*: one beat is 4 minutes, and five beats would still be the same 4 minutes.
* *"the hot tub — they could have sex but not get fully naked"* — a **place affordance** (undress limit `partial`,
  lifted to `full` only by cover `water` below the chest, which does not lift the sunlit-deck reading), and nothing to do
  with pacing.
* *"everybody could be in bed asleep, Becky could go to Dean's room, they could have lots of time and do the full 12-beat
  scene or 32 beats"* and *"32 beats does NOT mean 8 hours, it can mean 30 minutes"* — the **window** is long, the **pacing**
  is PlayOut (up to 32 beats), and the **story time** is 30 minutes. The two numbers are independent by construction.
* *"the husband goes golfing, he is gone for 6 hours"* — the **window** is 6 hours of story time; a *scene* inside it is
  30 minutes; a **second and third scene** can live inside the same window; the window is not a scene length.

**Therefore: the budget comes from pacing alone, and the window changes urgency, not length.** A brief window does not
buy fewer beats — the operator can still ask for 32 beats of a four-minute quickie, and nothing may refuse that. This is
the single most likely place to re-import the rejected model, so it is stated in §D.13 as a failure mode and in §E.7 as
a thing explicitly not built.

---

## A. The frame, precisely

### A.1 The eight layers

| # | Layer | Authored / State / Computed | Home today | Written by | Read by |
|---|---|---|---|---|---|
| 1 | **Place** — what the room permits | **authored** | `LocationDefinition` (`ScenarioSetup.cs:36-46`): `privacy`, `adjacent`, `description`, `voyeurDescription` | the scenario editor / pack | `LocationMap`, `location(x).privacy` (CEL), the PLACE prompt section (`DramaScenePromptBuilder.cs:213-222`) |
| 2 | **Environment** — the party, everyone asleep, guests gone | **authored declaration → computed reading** | nowhere as state; only prose in `premise.world` and `settingAnchor` (`ScenarioSetup.cs:95,125-130`) and ambient beats (`ambient.*`, `campground.world.*`) | the scenario | the brief's traffic and discretion terms |
| 3 | **Opportunity** — the window | **state**, written by events | nowhere | events (content) | the brief's urgency, the interruption-odds terms |
| 4 | **Cover** — visibility | **state** + a chosen kind recorded on a fact | nowhere | the pair's choice (a beat), degradation events | the brief's exposure odds, the undress-limit lift, `thrill` |
| 5 | **Audibility** — how far they carry | **state** × place sound band | nowhere | the beats' own intensity/tempo, "stifle" events | the brief's interruption odds |
| 6 | **Belief** — believed vs actual presence | **state** (facts + beliefs) | presence facts; `believe(...)` influence; `Covert` fact channel (`StateCommitter.cs:785-804`) | the world model, covert actions | the brief's belief header, the `PRESENT` section |
| 7 | **Willingness** | **computed** (storylet preconditions) | `FSD` §A.8.2 tiers, generated into 12 finish storylets | the generator | the brief's allowed acts/positions/finishes, **read only** |
| 8 | **Pacing** | **operator setting** (`SessionSettings.Granularity`) | `DramaGranularity` + `InputJson` per step (`DramaStepOrchestrator.cs:2751-2758`) | the operator | the brief's budget and density, the contract's word band |

**What is authored:** the five place affordances, the environment declarations, the cover/audibility/opportunity
vocabularies, the pacing budget table, and every event that moves the window, the cover or the noise.
**What is state:** `dyad.opportunity`, `dyad.concealment`, `dyad.noise` (three new dimensions, §E.2), the chosen cover
kind and every degradation as facts, the presence set, the beliefs.
**What is computed:** the brief itself, and nothing else. It is a pure function of the seven inputs above plus the
candidate set the selector already produced, and it is journalled with the plan so replay cannot disagree with it.

### A.2 What the frame must not be

1. **Not a gate.** The brief never changes which storylet may be picked. That is `FSD` decision 14 applied to the frame:
   a frame that suppressed a family would make a wrong reading end a scene mechanically.
2. **Not a second willingness evaluator.** "Allowed positions" is a *projection* of the admitted options, computed from
   the option metadata the generator already owns (`FSD` §A.8.1) and the candidate set the selector already resolved.
   There is no `option.submissionFlavoured` runtime read and no per-frame tier arithmetic.
3. **Not a clock.** No field of the brief is a duration, a timestamp, or a difference in minutes.
4. **Not a state record of its own.** The brief is derived on every step and journalled as plan data. There is no
   `Scene` object (`FSD` §A.1's prohibition), only the three dimensions and the facts.

### A.3 The scene brief: eight fields and one belief header

The brief is exactly this, and it is the whole interface between the frame and the writer.

| # | Field | Rendered as | Computed from | Band rendering |
|---|---|---|---|---|
| 1 | **Budget** | `Scene 2, beat 3 of up to 8 (Normal)` | pacing table (`frame-pacing.collapse/normal/playout`) + the count of beats already committed with this `scene` identity | the number, and the pacing word |
| 2 | **Density** | `This beat may carry 2-3 stages; 4 beats left to reach the finish or leave it open` | pacing table's density band + budget remainder | a stage width (1 / 2-3 / many) |
| 3 | **Allowed acts** | `Possible here: grinding, manual, oral. Not here: penetrative (the hallway has no surface and no time), undressing past the waist (see cover)` | place affordances ∩ cover lift ∩ the winning storylet's `mustNot` ∩ admitted act families | a set, with one reason per excluded item |
| 4 | **Allowed positions** | `Positions this scene can reach: Against the Wall, Kneeling. Not reachable: anything needing a bed` | option `hostsActs` ∩ place `surfaces` ∩ undress limit ∩ the admitted set (`FSD` §A.8.1) | a set + the blocking affordance |
| 5 | **Allowed finishes** | `Finishes the place permits: On Thighs, On Stomach, Pull-out. Not: the facial at this angle` | act families enabled ∩ place ∩ cover ∩ the admitted set | a set + the blocking affordance |
| 6 | **Urgency** | `They have minutes, not an hour. Someone could come down that hall at any beat.` | opportunity band + traffic + discretion + beats in scene | `none / soft / pressing / now` |
| 7 | **Interruption odds** | `Odds of being walked in on: high. The hallway is on the way to the bathroom; the door does not latch.` | traffic × (1 − concealment) × audibility × beats-in-scene | `low / moderate / high / imminent` + the dominant term |
| 8 | **Exposure odds** | `If someone looks: seen from the chest up.` | concealment × sightlines (adjacency, open/closed, `voyeurDescription`) | `safe / glimpsed / seen` |
| — | **Belief header** (not a field) | `You believe you are alone. Nobody has come down the hall.` | the presence set the pair perceive | one line, and it may never contradict `PRESENT` (§A.4) |

**Urgency is not a countdown.** `urgent` derives from the opportunity band and the beats already spent, never from
`clock.minute`. A 6-hour window at beat 12 of 32 is not urgent; a 10-minute window at beat 2 is. The brief says which and
why, and the why is always an event or an affordance, never a timestamp.

**Interruption odds is a description, not a probability.** It is never surfaced as a number the writer could try to
satisfy, and it never gates a beat — it changes what the prose has to carry (a hand on the door, an ear listening) and it
appears as a contract clause when it is high (§A.7). A hidden probability would be a second, silent budget.

**The four readings, in full, as bands only** (no arithmetic the engine cannot band):

```
opportunity   brief 0-24 | some 25-49 | long 50-79 | open 80-100      # a second, four-band axis (see below)
concealment   exposed <=33 | partly 34-66 | hidden >=67               # the engine's ONE three-band partition, reused
noise         quiet <=33 | muffled 34-66 | carries >=67               # same partition, same edges
audibility    = noise band, shifted one band DOWN when the place's
                authored sound is `muffled`, two bands DOWN when the
                ambient environment is `loud` (a crowd, surf, a band)
              # a loud room HIDES sound: the club is safer than the hallway
traffic       off | low | steady | constant                         # from the environment declaration
discretion    low | matters | matters a lot                         # from environment + dyad.stakes + disposition.discretion
urgency       none | soft | pressing | now
              = band(opportunity) inverted, raised one step per
                (traffic >= steady), (discretion >= matters a lot),
                (beats in scene beyond the pacing budget's midpoint)
```

The concealment/noise edges are `FSD` §B.6's `≤33 / 34-66 / ≥67`, reused rather than re-defined — the one partition
rule holds. **Opportunity needs four bands**, and that is a genuine second partition; it is authored once as the
vocabulary `frame-opportunity-bands` and asserted against the constants by one test, exactly as `finish-bands` is
(`FSD` §B.6). §D.4 records why four and what it costs.

### A.4 The belief header, and the leak rule

The brief is built **from what the characters believe**. Concretely, as shipped today:

* `PRESENT` in the scene prompt is the **physically present** set (`DramaStepOrchestrator.cs:1472-1497` walks presence
  and keeps `agent.Present`), and the scene template forbids naming anyone not in it. So "who is in the room" is the one
  list both the writer and the brief must agree on, and the brief may not add a name to it or imply one.
* A watcher who is **not at the location** is invisible to the pair's brief by construction. This is the shipped shape:
  `VoyeurDescription` is a hidden vantage (`DramaPromptBuilder.cs:566-575`), the husband Ken is the party's Hidden Voyeur
  (`DRAMA-LOCATION-BRIDGE-PLAN.md:260-269`), and the vantage is rendered only into **his own** position prompt.
* A watcher who **is at the location** is a different matter: he is in `PRESENT`, so the scene prompt names him and the
  scene is no longer "they think they are alone". §D.8 measures this and §F S4 is where it changes.

The header is therefore not decoration: it is the line that makes an unwatched hallway brief and a secretly-watched
hallway brief **identical to the pair** and different to the engine. The engine's knowledge lives in the presence set and
in covert facts; the pair's belief lives in the header; the two are allowed to disagree, and the disagreement is the
whole of path (iv).

### A.5 Where it runs

One computation, two consumers, one journal record.

| Step | Site | What it does |
|---|---|---|
| assemble the frame | `DramaStepOrchestrator` after `sceneLocation`/`intensity` and **before** `ContractBuilder.Build` (`:545-582`) | reads the setup (locations, environment), the state (the three dimensions, presence, beliefs), the pacing, and `journal`'s committed beats for this scene |
| compute the brief | new pure `SceneBriefBuilder` in `Domain/RolePlay/Drama/Director/` (beside `ContractBuilder`) | the eight fields and the header; no I/O, no clock, no randomness |
| feed the contract | `ContractRequest` gains the brief; `ContractBuilder` appends the frame's **enforceable** clauses to `mustNot` (e.g. `"full nudity — the place does not permit it"`, `"anyone entering who has not been established"`) | the verifier then rejects prose that breaks the frame, which is the only reason the brief is worth computing |
| feed the prompt | `DramaScenePromptBuilder.Build` gains the brief on `ScenePromptRequest` and emits one new section (§E.5) | the writer reads it |
| journal it | `StepPlan` gains `SceneBrief Brief` (`PlanRecords.cs:98-112`); `journal.Plan` already persists | replay compares the brief, not re-derives it |

The three dimensions are read through the existing `dyad(...)` CEL path, so content can already read them
(`DimensionRegistry.cs:41-46,80-82`) without any new CEL surface.

### A.6 What the brief may and may not do — the enforceable half

The brief is guidance; four of its eight fields have a mandatory half, because "the hallway does not permit full nudity"
is worthless if only the writer knows it.

| Field | Advisory half (prompt) | Mandatory half (contract `mustNot`) |
|---|---|---|
| allowed acts | the set and the reasons | one clause per act the place cannot host |
| allowed positions | the reachable set | one clause naming the position class the place rules out |
| allowed finishes | the admitted set | one clause per finish the place forbids (a mess on a white couch, an inside finish in a public place) |
| undress limit | `not past the waist` | `no full nudity` (this is the hot-tub case, and it is the only way it survives a confident writer) |

Urgency, interruption odds and exposure odds stay **advisory**: they shape the prose (the ear, the door, the held
breath) and must not become a hidden requirement the writer has to satisfy or the verifier has to detect. Making them
clauses would be inventing an "interruption" outcome the engine did not decide.

### A.7 The frame's one added contract interaction

When `interruption odds` is `high` or `imminent`, the contract gains **one** optional must-include: the pair doing one
concrete thing about it (listening, a hand on the door, a hand over a mouth, a pause) — not "being interrupted". The
interruption itself is an event the engine runs or does not run (§E.3), never something the writer is told to deliver.

---

## B. The seven paths

Every one of these must be expressible from the frame, and each is listed with what the brief contains, what the
characters believe, what the engine knows, and how the scene ends.

| # | Path | Frame values (the decisive ones) | The brief contains | They believe | The engine knows | Ends by |
|---|---|---|---|---|---|---|
| i | **Private and unhurried** | place privacy 75-92, environment `house-asleep`/`house-empty`, opportunity `long`/`open`, cover `door closed`+darkness, audibility thin-walls, traffic `off` | budget 4-8 or 8-32; urgency `none`; interruption `low`; allowed acts full; undress `full` | they are alone and have the night | the same as they believe, plus whether anyone is awake one room away | satiety, separation, or a declared end; never a timer |
| ii | **Private but brief** | place privacy 75-92, environment `party` (traffic `steady`), opportunity `brief`, cover `none needed`, audibility muffled, discretion `matters a lot` | budget still pacing (Collapse 1-2 / Normal 4-6); urgency `now`; interruption `high`; allowed acts limited by time-in-prose, not by affordance | they have five minutes and the hallway is empty | how many beats they have spent, and that the window is brief | a rushed finish, or the crowd returning (an event) |
| iii | **Plain sight, concealed** | place privacy 10-30, opportunity `some`, cover `table`/`blanket`/`water`/`counter`, audibility `carries`, traffic `steady`-`constant` | exposure `glimpsed`; concealment `partly`-`hidden`; undress limit **lifted** by the cover (the blanket permits what the hallway forbids); interruption `moderate` | a jacket over the lap is enough; nobody is looking | concealment is what it is; a person five metres away may look | the finish, or a cover failure (§D.1) |
| iv | **They think they are alone, secretly watched** | place privacy 75-92, environment `party`/`house-asleep`, opportunity `long`, cover `none`, **actual presence includes a watcher the pair's brief excludes** | the same brief as path (i) — believe-alone header, `PRESENT` = the pair | they are alone | the watcher's location and vantage (`voyeurDescription`) and his `affect.tension` — **not** his arousal, which no beat writes until S4 (`FSD` §A.4) | the pair's scene ends normally; the truth lands later (§D.5) |
| v | **Interrupted before the finish** | place privacy 10-40, opportunity `brief`, traffic `steady`, audibility `carries`, cover `none` | urgency `now`, interruption `imminent`, budget small | someone is coming | the arrival is a beat with a presence move | `scene-close {reason:'interruption'}` by `FSD` §A.1 |
| vi | **Caught during the finish** | as (v) but the arrival lands **on the finish beat**; cover `partly` | budget up to the finish; interruption `imminent`; a finish that is *already* the beat | they are a second from being seen | the finish fact and the discovery fact commit in the same step | interruption close + `discovered`; the watcher/discoverer's own state persists |
| vii | **Nearly caught and concealed, continuing with risk raised** | place privacy 10-40, cover `chosen and held`, audibility `muffled`, opportunity `some` | interruption `high` (raised one band after the near miss), a must-include to conceal, exposure `glimpsed` | they got away with it — this time | a `near-discovery` committed; nothing else changed | **the scene continues**; only a discovery closes it (§D.10) |

### B.1 Path detail — what each one actually requires of the frame

**(i) Private and unhurried.** The frame does nothing dramatic, which is the point: `privacy 90` + `opportunity open` +
`traffic off` produces a brief that says "you have time", and pacing decides whether that becomes 4 beats or 32. The
only thing that can go wrong is the *absence* of the frame's other half: with no audibility reading, the writer invents
silence in a trailer with thin walls, and the next beat's `near-discovery` looks arbitrary.

**(ii) Private but brief.** The frame's job is to make the *time* a property of the window, not of the room. Two
different briefs must be producible from the same room: `guest-room, opportunity long` and `guest-room, opportunity
brief`. If the room alone carried the budget, the second would be inexpressible — which is exactly why a room-property
model cannot hold this path.

**(iii) Plain sight, concealed.** Three things must all be true and only one of them is a room property: the cover is
**chosen** (a beat), it **lifts the undress limit** (`concealment >= 34` lifts `none → partial`, `>= 67` lifts
`partial → full`), and it can **fail** (a movement beat reduces `dyad.concealment`; a failure event writes the
`cover-change` fact with `how: 'slipped'`). The club crowd is this path at maximum traffic and *minimum* audibility risk
(§A.3's ambient-noise shift), and the tent is this path at maximum audibility risk with cover that does not help.

**(iv) They think they are alone, secretly watched.** The pair's brief must be byte-identical to path (i)'s. That is a
testable claim and §E.6 makes it one. The watcher's own frame is the mirror: their brief-equivalent is the *vantage* line
in their own position prompt, not a scene brief, because they are not in the scene. The frame's contribution is only
that the opportunity that made it possible is the pair's own window.

**(v) Interrupted before the finish.** The interruption is a **beat** with a presence move (`arrived`,
`presenceEffect: Arrive`, `content/drama/FactType/arrived.md`), not a random close. The frame supplies the *odds* that
make such a beat eligible (its interest reads traffic and concealment), and the boundary closes the scene on the
interruption fact.

**(vi) Caught during the finish.** The hardest case in the frame, because the discovery and the finish are one step. It
requires the finish fact and the discovery fact to coexist (`FSD` §B.2's `finish` is `Public`, so present agents perceive
it), and it requires the frame to have permitted the finish at all: a concealed finish (`concealment hidden`) is the
one that can be *caught* — an exposed one was already seen at path (iii).

**(vii) Nearly caught and concealed, continuing with risk raised.** This is the path the settled boundary currently
**cannot** produce, because `FSD` §A.1 lists `near-discovery` among the interruption close triggers while `EL` §C.1 and
the operator's correction both keep near-misses as *tension*, not endings. §D.10 states the amendment precisely: close on
`discovered`, not on `near-discovery`.

---

## C. The scenario matrix

Eleven settings. **Bold** rows are shipped scenarios; the rest are settings that must be expressible and are **not
authored anywhere today** — their row is the specification for the place affordances the pack needs. Every row describes
the **target** frame; §F says which stage makes each row true (the S2 half cannot move a window, for instance).

### C.1 Affordances, environment, cover, audibility

| Setting | Place affordances (surfaces / undress / facilities) | Environment (traffic / discretion) | Opportunity band | Cover | Audibility | Main risk |
|---|---|---|---|---|---|---|
| **Party — hallway** (`hallway`, privacy 10, adjacent living-room/game-room/guest-room) | wall, floor / `partial` (no surface to shed onto, doors opening) / none | `party` — traffic `steady` to `constant`; discretion `matters a lot` | `brief` (the operator's example) | `behind the door` (partly), or nothing | `carries` — hard floors, a door that does not latch, music masks a little | a guest crossing the hall; three doorways feed it |
| **Party — hot tub** (`hot-tub`, privacy 85, adjacent garden) | water, ledge / `partial` (swimwear; **water lifts nothing above the waist**) / water, no shower | `party winding down` — traffic `low`; discretion `matters` | `some` → `long` | `water` (hidden below the chest) | `carries` — open air at night, voices cross the garden | voices carry; the operator's "sex but not fully naked" |
| **Party — Dean's room** (`guest-room`, privacy 75, adjacent hallway) | bed, wall, floor / `full` / none | `house asleep` — traffic `off`; discretion `matters a lot` | `long` → `open` | `door closed` + darkness | `thin walls` (muffled) — a headboard carries | sound through the wall; the door that does not quite close |
| **Party — golf afternoon** (whole house empty, 6-hour window) | as the room, all `full` indoors | `house empty` — traffic `off`; discretion `low` (nobody to see) → **but the return** | `open` (6 hours), shrinking to `none` at the return event | none needed — concealment high by absence | irrelevant while empty; `carries` the moment a car pulls in | the return; a neighbour; a text message |
| **A car** (not authored) | seat, back seat, glass / `partial` / none | `parked, off-street` — traffic `low`; `parked, street` — `steady`; discretion `matters a lot` | `some` → `brief` | `darkness` + reclined seats | `carries` — a metal box transmits | a knock on the glass; a passing pedestrian |
| **An elevator** (not authored) | wall, rail, floor / `none` / none | `public building` — traffic `constant` at each stop; discretion `matters a lot` | `brief` (floors, not minutes) | none available | `muffled` (small box, echoes) | the doors **will** open — an arrival, not a risk |
| **A tent, families nearby** (not authored — the campground has no tent) | floor, air mattress / `partial` (sleeping bag as cover) / none | `campground at night` — traffic `low`; discretion `matters a lot` | `long` | `sleeping bag` (partly) | `carries` — fabric is not a barrier | sound is **the whole** risk; cover cannot help |
| **Beach at night** (`beach`, privacy 30, adjacent activity-area/hiking-shelter/trailer-home) | sand, a towel, a rock / `full` (darkness) / water | `campground at night` — traffic `off`-`low`; discretion `matters` | `long` | `darkness`, `a rock` | `muffled` at the waterline (surf masks), `carries` up the sand | a flashlight on the shore; a couple walking |
| **An office with a door window** (not authored) | desk, chair, wall, floor / `partial` / *needs* a blind | `working hours` — traffic `steady`; `after hours` — `low`; discretion `matters a lot` | `brief` (a lunch break) | `under the desk`, `behind the door` | `muffled` (carpet, thin door) | the window is a **permanent sightline**, not a cover: concealment is capped until the blind is down |
| **A club crowd** (not authored) | wall, booth, stall / `partial` / none | `crowd` — traffic `constant`; discretion **`low`** (strangers) but `matters a lot` if someone they know is there | `some` | `crowd` — hidden in plain sight at zero distance; `darkness` | `muffled` to `quiet` — the ambient noise is the cover | being recognised, not being seen — traffic and discretion must be separate or this row is impossible |
| **The shipped campground, 14 days** (`timeframe.campground`, 20,160 min, 9 locations: fire-pit 10, activity-area 10, beach 30, shed 70, showers 75, hiking-shelter 88, trailer-home 90, trailer-other 90, bathhouse 92) | varies by location; the trailers are `full` with beds, the fire pit is `none` with a log | diurnal: `morning heat` / `afternoon beach` / `evening fire pit` / `late night` — traffic and discretion shift with the phase, not with the room | recurring: `open` late at night, `brief` in the middle of the communal day | `tent`/`trailer`/`darkness` | thin trailer walls, surf at the beach, `carries` around the fire pit | the park's social density: everyone knows everyone, and two of them are background agents with presence |

### C.2 Budget at each pacing, and the main risk

The budget column is the **pacing** table applied to the place's act ceiling — never the window. A short window does not
shorten the budget; it shortens the *story time* the writer compresses into it.

| Setting | Collapse (1-2) | Normal (4-8) | PlayOut (8-32) | Why the place, not the window, sets the ceiling |
|---|---|---|---|---|
| Party — hallway | 1 | 4-6 | 10-16 | two body positions and no surface: the act vocabulary runs out before the beat budget does |
| Party — hot tub | 1-2 | 4-8 | 16-24 | water supports manual/oral/grinding; penetration only on the ledge |
| Party — Dean's room | 1-2 | 6-8 | 24-32 | a bed and a door: the full repertoire is available, which is why the operator's 32-beat example is this room |
| Party — golf afternoon | 1-2 | 4-8 | up to 32, **repeatedly** | the window holds several scenes; the budget is per scene |
| A car | 1 | 3-5 | 8-12 | space limits positions; the window is usually brief |
| An elevator | 1 | 2-3 | 4-6 | the doors bound it physically, whatever the pacing — and that is a **place** limit, not a pacing cap |
| A tent | 1-2 | 4-6 | 12-20 | one position set, a sleeping bag, and neighbours |
| Beach at night | 1-2 | 4-8 | 20-32 | sand allows almost everything; only the light is a limit |
| Office with a window | 1 | 4-6 | 12-16 | desk and chair; the sightline caps the undress, not the beats |
| Club crowd | 1-2 | 4-8 | 16-24 | standing/booth repertoire, compressed by the noise floor |
| Campground, 14 days | 1-2 | 4-8 | 8-32 | per scene, per location; the 14 days are a window, not a budget |

**Reading the two tables together.** The four rows where the budget is *not* freely chosen are the elevator, the
hallway, the car and the tent — and in all four the binding constraint is physical (doors, space, one position set), not
pacing and not the window. That asymmetry is the evidence that the budget belongs to pacing **and** the place's act
ceiling, while the window belongs to urgency. It is also why the operator's "32 beats can be 30 minutes" is consistent:
30 minutes in the guest room is 32 beats; 30 minutes in the elevator is 6, and the writer is not wrong either way.

---

## D. Gaps and issues this analysis found

Written plainly. Each is something the frame **cannot do today**, with what it would take, and the ones marked
**blocking** must be decided before the stages in §F are worth running.

### D.1 Cover degrades and fails, and nothing models it (**blocking for path iii**)

`dyad.concealment` does not exist; no beat writes one; no fact records a chosen cover. Today the only trace of "under the
blanket" is prose, so the next beat cannot know the blanket slipped, the verifier cannot reject "she stood up naked in
the hallway", and a `near-discovery` has no cause. The fix is small but it is real content: one dimension, one
`cover-change` fact type, three beats (`cover.take`, `cover.slip`, `cover.fail`), and an effect on the *undo* side —
re-taking cover after a slip must cost something (a tension write) or the failure is free. What the frame still cannot do
even after that: a **partial** failure (the blanket covers her and not him) is not expressible in one number. That is the
first place where a scalar is too coarse and the honest answer is a second fact arg, not a second dimension.

### D.2 Audibility is not a separate risk today, and `near-discovery` has no axis (**blocking for path vii**)

`near-discovery`'s args are `{a, b}` only (`content/drama/FactType/near-discovery.md`), so "he heard them and did not
see them" and "he saw them and they did not notice" are the same fact. The downstream consequences are not cosmetic:
`suspected`'s confidence is a literal `0.7` in the payload, the extraction hint cannot distinguish heard from seen, and
the writer cannot be told to write a *sound* risk rather than a *sight* risk. The frame's own reading is fine
(`dyad.noise` × place sound), but the fact that carries it to the story is not. Fix: an optional `how` Text arg
(`seen | heard | found`) on `near-discovery`, one extraction-hint amendment, and content that reads it. This is a
**modification of a shipped legacy entry**, which `FSD`'s S1 rule ("no modified legacy entry") deliberately avoided — so
it belongs in S4 with its own justification, not smuggled into S2.

### D.3 Suspicion without discovery exists as a fact and not as a mechanism

`discovered`, `suspected` and `hides-knows` all exist and all set the same hard-coded `confidence: 0.7`
(`content/drama/FactType/suspected.md`). There is no path from "the blanket was not where it should be" (a frame fact) to
"she wonders" (a belief), and no gradation between a 0.7 suspicion and a 1.0 certainty. Two consequences the frame
cannot paper over: (a) the brief cannot be *increasingly* wrong about what is known, only right or wrong; (b) a
near-miss cannot raise a watcher's suspicion by a little. The cheapest honest fix is the engine's own variant-ladder
technique (`FSD` §A.5: the count is in the precondition, the write is a constant) — three `suspected` variants writing
0.3 / 0.6 / 0.9, gated on the frame's band — rather than a new belief-calculation mechanism.

### D.4 A window that shrinks mid-scene has no reader

The frame can express the shrink (`dyad.opportunity` written by an event), but **nothing is affected by it** unless
content reads it. `FSD` §A.1's boundary does not close on a shrinking window, `DramaGranularity`'s budget does not shrink,
and no shipped interest term reads a risk. So a shrink is decoration until (a) the interruption family's interest reads
`dyad.opportunity`, and (b) the brief's urgency clause reaches the contract. This is the "bookkeeping nobody reads"
failure of `EL` §C.6, and it is the reason §F S3's verification is a *pair* of runs, not a unit test on the dimension.

### D.5 The hidden watcher has a fact and no arc

`secret-voyeur-watch {a, b}` exists and writes `libido + 4`. It has no follow-up, no tension, and no state that says
"this person knows and has not decided what to do". The operator's four outcomes — oblivious, pretend not to know,
confront, join — are four facts and four beats that do not exist, and the *choice* between them is not modelled at all
(`choosing-husband` and `feigns-innocence` are the nearest neighbours, and neither is a watcher's decision). The frame's
part is only this: the watcher's later choice must be a beat that reads the watcher's own state (arousal, tension,
`disposition.selfRegard`), which means the watched scene has to leave that state **written** — and nothing writes it
today beyond the `libido + 4`.

### D.6 Cameras and photos: a permanent fact and a lever, modelled nowhere (**blocking for the "permanent lever" cases**)

Nothing in the pack models a recording. It breaks the frame in a way the other gaps do not: a camera **sees when nobody
is in the room**, cover does not help, audibility is irrelevant, and the traffic/discretion arithmetic is not merely
wrong but inapplicable. A photo is also permanent in a way no other fact is — `near-discovery` is a moment, `discovered`
is an event, but a photo is a *standing* proposition that can be produced at any later beat. The frame's three axes
cannot express it and should not try: the honest addition is a fourth axis (`recording: none | present | taken`) carried
by a place affordance plus a fact (`recorded {a, b, how: 'camera'|'phone', who_holds}`), and a rule that its discovery
is a `discovered` at full confidence. Until that exists, "there is a camera in the room" is prose with no teeth.

### D.7 Cover as a thrill source is a feedback loop, and it needs its bounds stated

The design explicitly wants cover to feed `thrill` (decision 5). That closes a loop:
cover → `thrill` → the `will` tier's `thrill >= 25` → more options admitted → more exposure → more cover needed. Two of
the three bounds already exist and must be named, and the third must be added, or the loop runs: (a) `comply` keeps its own `thrill >= 35` **and**
`selfRegard >= 40` (`FSD` §A.8.2), so a destroyed self-regard gains nothing; (b) a refused advance writes
`advance-refused`, which makes the family ineligible for the rest of the session through the base gate — a refusal is
not a reroll; (c) cover's `thrill` write must be **capped per scene** (a constant write, not `add` on every beat), or a
pair can farm thrill by taking cover off and on. The third bound is the one that does not exist yet and is the one that
matters. The design does **not** propose a reward for being nearly caught; that would make `near-discovery` desirable and
path (vii) into farming.

### D.8 The scene brief can leak the watcher, and the leak is in the shipped code (**blocking for path iv**)

Three vectors, in order of severity:

1. **`PRESENT`** (`DramaStepOrchestrator.cs:1472-1497`) is the physically present set, and the scene template forbids
   naming anyone else. A hidden observer **in the same room** is therefore named in the scene prompt, and the pair's
   scene is written with him in it. The shipped `VoyeurDescription` (`DramaPromptBuilder.cs:566-575`) hides him only
   because he is *elsewhere*. This is the single hard limit on the path: believed-vs-actual presence is expressible
   **only across locations** today.
2. **`alone(a, b)`** (`CelFunctions.cs:134-155`) is *actual* aloneness — `present.Count == 2`. It is the natural CEL
   term for "they think they are alone" and it is exactly the wrong one: a content author using it makes the pair's own
   beats unavailable when the watcher is in the room, which tells the player something is wrong.
3. **The brief itself**, if it is built from presence rather than from belief. The rule in §A.4 is the mitigation, and
   it needs a test that greps the assembled scene prompt for the watcher's display name — not a unit test on the
   builder's fields.

### D.9 Multi-agent presence: the code has "who is nearby", CEL does not

`PresentAt` and `alone()` exist in the evaluator's port (`CelEvaluator.cs:43,54`), but there is **no CEL predicate for
adjacency** — no `nearby(x)`, no "who could arrive". `location(x).privacy` is a number and `sees(x, y)` is literally
`together(x, y)` (`CelFunctions.cs:157-158`), i.e. **line of sight is not modelled at all**: a watcher in the doorway
"sees" only if he is in the room, and a person in the next room "sees" nothing. So the brief's traffic term cannot be a
CEL expression; it must be computed in code from `LocationMap.Adjacent` + presence, which makes `SceneBriefBuilder` the
engine's first "who is nearby" query. That is acceptable (it is pure, deterministic and replayable from journalled
presence), but it must be stated as a new capability rather than smuggled in as a helper, and the brief must be journalled
(§A.5) or a replay with different presence would produce a different brief.

### D.10 Decision 10 closes the scene on `near-discovery`, which contradicts path (vii) (**blocking**)

`FSD` §A.1's close triggers include "a discovery, someone entering, a refusal that ends it" and its table names
`near-discovery` among the state facts that trigger an interruption close. Under that rule a near-miss **ends the
scene**, so the operator's "nearly caught and concealed, continuing with risk raised" is inexpressible. It also makes
`near-discovery` (whose own extraction hint says "the moment passes") do two contradictory jobs. The amendment is one
line and belongs to `FSD`'s owner, not to this document: close on `discovered`, a refusal, or a presence change the pair
notice; treat `near-discovery` as a **risk raiser** (`dyad.opportunity` down one band, `dyad.concealment` down, urgency
up) and not as a close. This document does not change `FSD`; it records the conflict because the frame cannot be
verified against a boundary that ends the scene on the event the frame exists to make survivable. **Later ruling
(S4-14 + D-553, 2026-12-24):** a `near-discovery` closes only when it records `how: 'saw'` **and** is stated on the
shared page (Public channel); a Covert/Private watcher near-discovery is risk/knowledge only and never a pair-facing
close.

### D.11 `world.scene.number` is derived and always zero: nothing writes `scene-open`

The derived identity reads correctly (`CelEvaluator.cs:444-446`) and `DimensionRegistry.Resolve` accepts it
(`:90`), but a repository-wide search finds **no writer**: the boundary pass is `FSD` S1b and it is not shipped (the
analyser prints `-` for `scene`, `tools/analyse-drama-session.ps1:130-132`). Consequences for the frame: the budget's
"beat 3 of 8" has no scene to count within, the urgency term "beats in this scene" has no scene, and `finish` carries no
`scene` stamp. The frame's **free half** (§F S2) must therefore work from the step journal alone, and its **dynamic half**
(§F S3) is ordered after S1b. This is an ordering fact, not a design objection.

### D.12 Cases the three-layer frame still cannot express

Listed because they are the honest boundary of the model, not because a fix is proposed:

* **A locked door.** Cover is concealment; a lock is a *delay*, and nothing models delay. "He could come in but it is
  locked" is currently indistinguishable from "he could come in".
* **A phone call from the husband.** The risk is not physical and nobody is in the house; traffic and concealment are
  both irrelevant, and the interruption arrives through a device the frame does not have.
* **Being heard but not seen, in a crowd.** `concealment` and `noise` are independent, which is right, but the *risk*
  is not their product: a club at maximum noise is *safer* than a library at minimum. The ambient shift (§A.3) is an
  approximation of a real interaction, and a loud place with a sudden silence (the music stops) is not expressible.
* **Two people in the room but behind a curtain.** `present` is co-location, so the curtain changes nothing; the frame
  can raise `concealment` but `PRESENT` still names the third person in the scene prompt, which is the D.8 leak again.
* **A timed arrival that is not a risk but a certainty.** The elevator's doors open; there is no traffic to multiply and
  no concealment that helps. The model can say `imminent`, but it cannot say "at the next stop", because that is a clock.
* **A place that changes affordance while the scene runs** (the hot tub's jets stop, the party moves outside). The
  affordances are authored per location and read per step, so this works only if a beat rewrites the environment
  declaration — and there is no writable environment state, only a declaration.

### D.13 The failure mode this design is most likely to re-import

A "beat budget" read as a cap: the selector stops offering intimacy beats after N, or the boundary closes when a scene
"ran long". That is `FSD` decision 25.3 and §0.1 C-3, withdrawn. The frame must be unable to do it by construction:
the budget is a **field of the brief** (a number the writer reads) and a **pacing signal** (the word band, the density),
never a selection input and never a close trigger. The one place it may legitimately appear is a **report** — the
analyser's `scene 3 ran 40 beats at PlayOut budget 32` — and a report changes nothing.

---

## E. What the engine needs

### E.1 Authored fields — the pack's additions

**(a) Place affordances — `LocationDefinition` gains five optional fields** (`ScenarioSetup.cs:36-46`, appended so every
existing payload parses unchanged, the same pattern `VoyeurDescription`/`IsDramaOnly` already use):

```json
"surfaces":     ["bed","wall","floor"],          // what the body can be put against or on
"undressLimit": "full",                          // full | partial | none
"facilities":   ["water","mirror"],              // water | shower | mirror | blind | lock
"sound":        "thin-walls",                    // quiet | muffled | carries | thin-walls
"walkIn":       {"canBeEntered": true, "ways": 3} // whether someone can come in, and how many approaches
```

`walkIn.ways` is a count, not a probability: it feeds the brief's traffic term and nothing else. `undressLimit` is the
hot-tub field and it is the one the contract enforces as `no full nudity`.

**(b) Environment declarations — `ScenarioSetup` gains `environments[]`:**

```json
"environments": [
  {"id":"party",        "label":"The party",              "traffic":"steady",  "discretion":"mattersALot",
   "opportunity":"some",  "ambient":"loud",   "description":"…"},
  {"id":"house-asleep", "label":"Everyone is in bed",     "traffic":"off",     "discretion":"mattersALot",
   "opportunity":"long",  "ambient":"silent", "description":"…"},
  {"id":"house-empty",  "label":"He has gone golfing",    "traffic":"off",     "discretion":"low",
   "opportunity":"open",  "ambient":"silent", "description":"…"}
],
"openingEnvironmentId": "party",
"opportunityWindows": [
  {"id":"golf-afternoon","opens":"event:husband-left-for-golf","closes":"event:car-pulls-in","band":"open"}
]
```

The `open`/`closes` strings are **event ids**, not times: the 6 hours live in the storylets' durations and in the world
storylet that fires the return (`campground.world.night` is the precedent for a clock-gated world beat,
`content/drama/Storylet/campground.world.night.md`). The window is authoritative; the clock only schedules events.

**(c) The pacing budget — a new `Global` payload kind `PacingBudget`, three entries** (the precedent is `TempoBounds`,
which is exactly "engine-level tunable with no storylet", `TempoBounds.cs:19-28`):

```json
{"mode":"collapse","beats":{"min":1,"max":2},"stagesPerBeat":"many","wordScale":0.5,"density":"summary"}
{"mode":"normal",  "beats":{"min":4,"max":8},"stagesPerBeat":"two-three","wordScale":1.0,"density":"scene"}
{"mode":"playout", "beats":{"min":8,"max":32},"stagesPerBeat":"one","wordScale":0.75,"density":"scene"}
```

`beats.max` is the number the brief prints after "of up to". Nothing reads it as a gate (§D.13).

### E.2 State — three dimensions, one drift rule

| Exact path | Owner | Range | `writableBy` | Seeded | Read by |
|---|---|---|---|---|---|
| `dyad.opportunity` | Dyad (symmetric) | 0-100 | `["Effect"]` | the opening environment's `opportunity` band, else 50 | the brief's urgency and interruption odds; the interruption family's interest |
| `dyad.concealment` | Dyad (symmetric) | 0-100 | `["Effect"]` | 0 | the undress-limit lift; exposure odds; interruption odds |
| `dyad.noise` | Dyad (symmetric) | 0-100 | `["Effect","Drift"]` | 0 | audibility, interruption odds |

Three `DimensionDefinition` payloads, three lines in `DimensionRegistry.DyadDims` and in
`DimensionRegistry.SymmetricDyadDimensions` (`:41-58` — all three are symmetric, so the write-side canonicalisation
`FSD` §B.1.2 requires applies), and three seeds in every genesis dyad vector, or the first read throws
`DRAMA-CEL-003`.

One drift: `drift.dyad.noise` with `perHour: add(dyad(a,b).noise, -120)` — noise decays when they stop, which is what
makes "wait and listen" a real beat. **No drift on `opportunity`** (it moves by events only; a drift would be a timer by
another name, §D.4) and **no drift on `concealment`** (a cover that decays on its own would relieve the pair of the
failure event, §D.1).

**Why `dyad.opportunity` and not a new `world` root:** `world` is read-only for content (`DimensionRegistry.cs:64-66`,
V-010), and a writable world dimension would be a new state root with a new delta case. A dyad dimension is per pair,
which is also the right reading — the husband's absence is opportunity *for that pair*, and the other man's opportunity
is his own. **Why not `dyad.access`:** it exists and it means a relationship's access to each other; loading a window
onto it would be the one-number-two-things defect `EL` §C.2 rejects.

### E.3 Content kinds — what is declared, and how many entries

| Kind | Shape | Entries | Precedent |
|---|---|---|---|
| `Vocabulary` `frame-covers` | `{key,label,description}` with `Lifts: none\|partial\|full \| Noise: +n \| Fails: how` folded into `description` under the `" | "` convention | **8** (under the table, blanket, water, behind the counter, curtain, darkness, a crowd, nothing-chosen) | `FSD` §C.1's nine finish vocabularies; the folded-description convention is `FSD` §C.1's decision |
| `Vocabulary` `frame-audibility` | the three sound bands with their leak readings | **3** | same |
| `Vocabulary` `frame-opportunity-bands` | the four bands, their edges, their meanings | **4** | `finish-bands` (3) |
| `PacingBudget` (new Global kind) | §E.1(c) | **3** | `TempoBounds` (4) |
| `DimensionDefinition` | §E.2 | **3** | `FSD` §B.1 |
| `FactType` `cover-change` | `{a,b,to:Text,how:Text,scene:Number}` — `how ∈ taken\|slipped\|failed\|recovered`; `Texture`, `Observable`, `Presence`, effects on `dyad.concealment`/`thrill` | **1** | `position-change` (`FSD` §B.2) |
| `FactType` `opportunity-change` | `{a?,b?,to:Text,why:Text}` — `why` is an event key (`husband-left`, `last-guest-left`, `speech-announced`, `car-pulled-in`, `near-miss`) | **1** | `excuse-cover`'s Disclosure shape |
| `Storylet` `frame.*` — cover and window events | `cover.take`, `cover.slip`, `cover.fail`; `window.opens.*` ×2, `window.shrinks.*` ×2, `window.ends.*` ×1 | **8** | `ambient.*` / `campground.world.*` are world-initiated beats already |
| `Storylet` `interrupt.*` — the arrival family | `interrupt.walk-in`, `interrupt.the-call`, `interrupt.the-door` | **3** | `bg.retire` (a background agent with a check and a `Presence` move) |
| `Storylet` `watch.*` — the watcher's four outcomes | `watch.oblivious`, `watch.pretend`, `watch.confront`, `watch.join` | **4** | `husband.confront` / `om.claim` are the nearest existing shapes |
| `FactType` `recorded` (S4) | `{a,b,how:Text,holder:Agent}` | **1** | `evidence-found` |
| Storylet `frame.camera.*` (S4) | the planted / the found | **2** | — |
| **Total new entries** | | **41** | 471 → 512, plus 2 scenario payloads rewritten and ~16 location payloads edited (no new entries) |

**Why a new `PacingBudget` kind and not a `ScenarioSetup` field.** Pacing is a *session* setting, not a scenario one: a
party and a campground must compress identically, and the operator's `DramaGranularity` is engine-wide
(`SessionSettings.cs:29`). Putting the budget in the scenario would let two scenarios disagree about what "Normal"
means.

**Why `cover-change` and not reuse `scene-beat {code}`.** A `scene-beat` code is readable only as *existence*
(`exists(fact('scene-beat',{code:…}))`, the `campground.world.night` precedent), so it cannot express "cover is now
hidden" as a value, cannot be the thing the undress-limit lift reads, and cannot carry `how`. The `scene-beat` form stays
for **texture** (a door closing, a car door in the drive); `cover-change` and `opportunity-change` are the two that
state must read.

### E.4 The computation site (exact)

| File | Change |
|---|---|
| `Domain/RolePlay/Drama/Director/SceneFrame.cs` (new) | the seven inputs as one immutable record: the place, the environment, the three dimensions, the belief set, the pacing, the beats-in-scene |
| `Domain/RolePlay/Drama/Director/SceneBrief.cs` (new) | the eight fields + the header, and the band constants (`OpportunityBands`, and the reuse of the `≤33/34-66/≥67` edges) |
| `Domain/RolePlay/Drama/Director/SceneBriefBuilder.cs` (new) | the pure function; the only place any of this arithmetic exists |
| `Domain/RolePlay/Drama/Director/ContractBuilder.cs` | `ContractRequest` gains the brief; `mustNot` gains the frame's four enforceable clauses (§A.6) |
| `Domain/RolePlay/Drama/Director/PlanRecords.cs` | `StepPlan` gains `SceneBrief Brief` (`:98-112`) |
| `Web/…/Drama/Orchestration/DramaStepOrchestrator.cs` | build the frame and the brief at `:545-560`, before `ContractBuilder.Build` (`:564`); pass to the scene prompt (`:1455-1468`) |
| `Web/…/Drama/Prompts/DramaScenePromptBuilder.cs` | new section (§E.5), scene render only |
| `Domain/RolePlay/Drama/Catalog/DimensionRegistry.cs` | three dyad paths + the symmetric list |
| `Domain/RolePlay/Drama/Genesis/GenesisDraftBuilder.cs` | seed the three dyad dimensions for every dyad |

### E.5 How the writer receives it — one section, named and budgeted

**Section name: `SCENE FRAME`**, a new `DramaPromptSection.Frame` inserted between `Anchor` and `Self`
(`DramaPromptBuilder.cs:18-29`), **scene render only** — the position renders already get the place, the setting and
their own beliefs, and giving a character render the pair's frame would be the D.8 leak with extra steps.

**Budget: a new `sectionBudgets.frame` = 1600** (`EngineSettings.cs:11`'s positional `SectionBudgets` gains a tenth
field; `engine.md` gains the key; every construction site in tests updates — `DramaPromptBuilderTests.cs:208` alone
constructs nine positional arguments). The measured scene sections leave room: SCENE 4,403/8,000, PLACE 459/2,000,
PRESENT 2,851/6,000 (`PRESSURE-PACING…` §8), so 1,600 is ~14% of the current scene prompt, and the section is
**bounded by construction** (eight fields, one header, no prose from the model).

Rendered, it is this and no more:

```
## SCENE FRAME
You believe you are alone. Nobody has come down the hall.
Time: minutes, not an hour. Someone could come down that hall at any beat.
This beat: 2 of up to 6 (Normal) — it may carry two or three stages.
Here: grinding, manual, oral. Not here: penetrative — the hall has no surface and no time; undressing past the waist.
Cover: the door, partly — your jacket covers her lap. If someone looks, they see from the chest up.
Positions this scene can reach: Against the Wall, Kneeling. Against the floor, no.
Finishes: On Thighs, On Stomach. Not inside her — not here.
Odds of being walked in on: high. The hallway is on the way to the bathroom; the door does not latch.
```

Two properties are load-bearing and must be tested: the section never names an agent who is not in `PRESENT`
(the D.8 grep test), and it never contains a clock time, a duration, or the words that imply one (§0.1).

### E.6 Verification surfaces — rendered evidence, not unit tests

| Surface | Change | What it proves |
|---|---|---|
| transcript beat line (`DramaCreateRunner.cs:1317-1346`) | a `- frame:` line per beat: `opportunity some, concealment hidden (blanket), noise muted, urgency soft, budget 4/8` | the frame the beat actually ran under is on the page next to what it produced |
| `tools/analyse-drama-session.ps1` | a `--- frame ---` section: per scene, the band at open, every `cover-change`/`opportunity-change`, the beats spent, and a `scene-ran-past-budget: N/M` **report** line (never a failure) | the window's movement is visible as events, and the budget is visible as a report (§D.13) |
| Director panel (`DirectorPanelView`) | one line: the brief's urgency + interruption band + the dominant term; and, when a beat is ineligible *because* of the frame, the failed clause | the operator can see why the frame suppressed an act, and that it never changed the candidate set |
| contract | the four enforceable clauses present in `mustNot` for the four verbatim cases (hot tub `no full nudity`, elevator `one position`, hallway `no undress past the waist`, office `not in front of the window`) | the frame's mandatory half reached the verifier, not just the writer |

### E.7 What is explicitly **not** needed

* **No ladder chain, no rung cooldown, no stage storylets.** The rungs stay guidance for variation (`FSD` §0.1 C-1); the
  frame never selects a rung and never gates one.
* **No beat cap as a pacing mechanism.** The budget is a printed number and a word band (§D.13).
* **No clock read in the brief, in the boundary or in urgency** (§0.1).
* **No `Scene`/`Encounter` record, no phase, no arc position** (`FSD` §A.1's prohibition).
* **No second willingness evaluator** (§A.2).
* **No memory tier, no summary job** at any frame boundary (`FSD` decision 13).
* **No new CEL function** for the frame: the three dimensions are ordinary `dyad(...)` reads, and the brief's
  presence/adjacency query is code, not CEL (§D.9).

---

## F. Staged plan

Four stages, each independently shippable and reversible. **S1 is shipped and contributes nothing to the frame** beyond
the two facts it reuses; this section therefore says what adds to S2, S3 and S4, and keeps their existing pack versions
(`1.3.1`, `1.4.0`, `1.5.0`) so a change note can be attributed. The staged plan is **consistent with `FSD` §F**: the
frame's free half rides S2 because "where the body is and what the place permits" is S2's subject; its dynamic half rides
S3 with the willingness-adjacent content; belief and the watcher ride S4, where `near-discovery`'s arg can change and the
memory/perception surfaces are already being touched.

### F.1 S1 — shipped (`drama-core@1.3.0`, 471 entries) — no frame content

The frame reuses `scene-open`/`scene-close` (`FSD` §B.2) and nothing else. **Evidence for the negative claim:** none of
the 471 entries declares an affordance, an environment, a cover, an audibility band or a pacing budget; `world.scene.number`
is derived and unwritten (§D.11). What S1 *does* give the frame is the identity the budget will count within, once S1b
writes it.

### F.2 S2 — the frame that is already paid for (`1.3.1`)

**Ships:** the five `LocationDefinition` fields and both shipped scenarios' location payloads rewritten (16 places); the
`environments[]` declarations (3 per scenario) and `openingEnvironmentId`; the three vocabularies (15 entries); the
`PacingBudget` kind and its 3 entries; `SceneFrame`/`SceneBrief`/`SceneBriefBuilder`; the `SCENE FRAME` section and its
1,600-char budget; the four contract clauses; the transcript `- frame:` line and the analyser's `--- frame ---` section.
**No state, no new fact type, no event** — the opportunity band is read from the environment declaration, so a window
cannot change mid-scene at this stage, and the brief says so explicitly (`"the window is what it is; nobody has moved
it"`).

**Verification (rendered, and each one fails today):**
1. **Hot tub, party scenario, pin `hot-tub` + `party`:** the scene prompt contains the frame section with
   `not fully naked` and the contract's `mustNot` contains it; a 20-beat PlayOut run produces **no** prose in which she is
   fully undressed before the scene ends, and the verifier rejects one when it is scripted (the deterministic verifier's
   must-not check is the enforcement path, `DeterministicVerifier.cs:85-86`).
2. **Hallway, party scenario, pin `hallway`:** the brief reads `brief`, `high`, and the contract forbids undressing past
   the waist; the same seed in the `guest-room` produces the opposite brief — the *same* beat, two frames, no
   state change. That pair is the proof the frame is doing work the room alone does not.
3. **Campground, 14 days, `world.clock` advanced past 840:** the environment resolves to `late night` and the fire pit's
   brief is `pressing`, while the trailer's is `none` — the environment, not the room, moves the urgency.
4. **The D.8 grep:** a watched run's scene prompt does not contain the watcher's display name (this is the negative test
   that keeps the section honest from the first stage).

**Risk: medium.** The `SectionBudgets` record is positional and every construction site must gain the tenth field; the
section order test (`DramaPromptBuilderTests.cs:172-203`) changes by one enum member; and the location payload rewrite of
16 places is the largest content edit in the pack since S1. **If S2's change note is already full, this becomes S2c at
`1.3.2`** — a version fork is worse than a split, and either is better than folding it silently into `1.3.1`.

### F.3 S3 — the frame that moves (`1.4.0`)

**Ships:** the three dyad dimensions and their genesis seeds; `drift.dyad.noise`; `cover-change` and `opportunity-change`;
the `frame.*` family (8 beats: `cover.take`/`cover.slip`/`cover.fail`, two window-opens, two window-shrinks, one
window-end); the brief's urgency/interruption/exposure terms now reading state; the
interruption family's interest reading `dyad.opportunity` and `dyad.concealment`; `near-discovery`'s **risk-raiser** effect
(the D.10 amendment, if `FSD`'s owner accepts it — the frame cannot accept it alone).

**Verification (the pair of runs is the point):**
1. **Two runs, same seed, same place, differ only in the window:** run A opens `golf-afternoon` (opposite `open`) and run B
   fires `window.shrinks.speech-announced` at beat 4. Same pacing (Normal). A's briefs read `none`/`low`; B's read
   `pressing`/`high` from beat 4 on, and B's later beats contain the concealment clause while A's do not. **The budget
   printed in both is identical** — that is the §0.1 claim, measured.
2. **Cover failure:** a PlayOut run in the hallway with `cover.take` drawn then `cover.slip` drawn; the transcript's
   `--- frame ---` section shows concealment 68 → 31, the next beat's exposure odds drop to `seen`, and the beat after
   that carries a concealment must-include. The conversation where the slip changes nothing is the failure.
3. **Audibility is separate from concealment, and the place's sound is what separates them:** the same `dyad.noise = 70`
   and `dyad.concealment = 80` in the party `hallway` (sound `carries`) and the campground `trailer-home` (sound
   `thin-walls`) must read one audibility band apart, and the hallway's interruption odds one band higher. The **ambient**
   shift (a loud room hides sound, §A.3) cannot be proved against the shipped pack — no shipped location is loud-and-
   crowded — so it is verified only once the `club-crowd` row of §C exists as content; until then it ships as a rule with
   a unit test on the shift and a note that no rendered session exercises it.
4. **No cap:** a PlayOut run that exceeds 32 beats produces a `scene-ran-past-budget` **report line** and an otherwise
   normal transcript — no close, no suppressed family (`FSD` decision 14 / §0.1 C-3, negative control).

**Risk: high.** The dimensions are symmetric dyads written by effects, so the write-side canonicalisation is mandatory;
and the moment a dimension exists, content will read it in a `precondition` if the design lets it — this stage's rule is
that only `interest` and the brief may read them, never a `precondition`, until the D.4 read-path is verified.

### F.4 S4 — belief, the watcher, and the recording (`1.5.0`)

**Ships:** `near-discovery`'s optional `how` arg (`seen | heard | found`) and the three `suspected` variants at 0.3/0.6/0.9
(the D.2/D.3 fixes); the `watch.*` family (4 outcomes) and the watcher's own state writes so his choice has something to
read; believed-vs-actual presence where it is currently impossible — a covert observer **in the same room** (a `Covert`
presence fact plus a `PRESENT` filter, or the honest alternative: forbid same-room voyeurism and say so); `recorded` and
the camera beats; the interruption family's `interrupt.*` beats.

**Verification:**
1. **Path (iv), end to end:** a watched run whose pair-side scene prompt and position prompts never name the watcher
   (grep, both prompts, every beat), whose `--- frame ---` shows the pair's brief identical to an unwatched control run's,
   and whose watcher position prompt *does* carry `Your hidden vantage: …`. Then, in the same session, a later `watch.*`
   beat fires and its precondition reads the watcher's own arousal/tension — the arc, not the moment.
2. **Path (vii):** a near-miss commits `near-discovery {how: heard}`, the scene **does not close** (the analyser shows no
   `scene-close {reason:'interruption'}`), and the next beat's urgency is one band higher. This is the D.10 amendment
   measured against the boundary.
3. **Path (vi):** a step in which `finish` and `discovered` commit together, and the transcript shows both facts on the
   same beat line with the close's `reason: interruption`.
4. **The camera:** a plant, a scene that never mentions it, then a later `discovered` at high confidence with the photo as
   the evidence — and a `--- frame ---` line that says `recording: present` in the room where the other axes said
   `hidden`, which is the proof that a fourth axis was needed (§D.6).

**Risk: high.** This stage touches perception, the covert channel and the belief model — the three places where a leak
is invisible in the transcript and only shows up as prose that knows too much. Its verification is the grep tests, not
the unit tests.

---

## G. Open questions for the operator (five, and only where this design cannot decide)

1. **Opportunity bands: four, and how sharp?** Four bands (`brief/some/long/open`) is a second partition beside the
   engine's one three-band partition. The alternative is three bands, which loses the distinction between "a few minutes"
   and "an hour" — the operator's own hallway and golf examples. Which edges, and is a fourth band worth a second
   partition?
2. **Is a same-room hidden observer in scope?** Expressing "he is in the wardrobe and they do not know" needs a covert
   presence and a `PRESENT` filter; expressing "he watches from the doorway across the hall" already works. The first is
   a real engine change, the second is authored prose. Which is the product intent?
3. **Does the near-miss close the scene?** `FSD` §A.1 lists `near-discovery` among the interruption close triggers; the
   operator's path (vii) requires it to continue with risk raised. The amendment (§D.10) belongs to `FSD`'s owner. Is the
   one-line change made?
4. **May the writer be told the interruption odds at all?** The brief prints `high`; the alternative is to keep the odds
   engine-side and let the prose carry only the affordances (a door that does not latch, a hall on the way to the
   bathroom). The first makes the prose risk-aware and risks the writer *performing* suspense; the second is quieter and
   less controllable.
5. **Photos: a fourth axis, or out of scope?** A camera is the one thing the three-layer frame cannot express and cannot
   approximate (§D.6). Either it gets its own axis and fact (≈3 entries in S4) or the product says "no recordings" and
   the gap is documented rather than half-built.

---

## Appendix — evidence index

| Claim | Evidence |
|---|---|
| Pacing changes turns and prose, never story time | `TTG` §5; `DramaGranularity.cs:4-8` (doc comment: "a 30-minute encounter is 30 minutes whether it is played in one beat or three") |
| Granularity today changes only word target and duration slicing — **no beat budget exists** | `DramaStepOrchestrator.cs:2288-2320` (`SliceForGranularity` divides duration by 3; `ApplyGranularity` halves the word range and forces `TempoMode.Summary`) |
| Granularity is journalled per step | `DramaStepOrchestrator.cs:2751-2758` (`InputJson.granularity`) |
| The clock advances by `gap + duration`, never by a tempo band | `WorldAdvancer.cs:179`; `TempoBounds.cs:19-28` |
| `world.clock.*` reads | `CelEvaluator.cs:438-440`; `campground.world.night` (`world.clock.minute >= 840`) |
| `world.scene.number` is derived and **unwritten** | `CelEvaluator.cs:441-447`; `DimensionRegistry.cs:86-90`; no `scene-open` writer (repo search); analyser prints `-` (`analyse-drama-session.ps1:130-132`) |
| Locations carry only privacy + adjacency (+voyeur, drama-only) | `ScenarioSetup.cs:36-46`; party payload locations (`hallway` 10, `hot-tub` 85, `guest-room` 75); campground payload (9 locations, 10-92) |
| `sees` is co-location; no line of sight; `alone` is actual | `CelFunctions.cs:134-161` |
| `near-discovery` has no axis; `suspected` confidence is a literal 0.7 | `content/drama/FactType/near-discovery.md`, `suspected.md`, `discovered.md`, `hides-knows.md` |
| Presence is physical in the scene prompt; the voyeur vantage is character-scoped | `DramaStepOrchestrator.cs:1472-1497`; `DramaPromptBuilder.cs:566-575`; `DRAMA-LOCATION-BRIDGE-PLAN.md:232-269` |
| Prompt sections and budgets | `DramaPromptBuilder.cs:18-29`; `EngineSettings.cs:11`; `content/drama/EngineSettings/engine.md` (`anchor` 800, `location` 2000, `self` 6000, `system` 8000) |
| Measured scene-section sizes | `PRESSURE-PACING-AND-CONSEQUENCE-PLAN.md` §8 (SCENE 4,403; PRESENT 2,851; PLACE 459) |
| The scene template's "only the people in PRESENT" rule | `DramaScenePromptBuilder.cs:54-56` |
| Transcript beat lines and the analyser | `DramaCreateRunner.cs:1317-1346`; `analyse-drama-session.ps1:92-179` |
| Plan is pure data and is journalled | `PlanRecords.cs:98-112`; `DramaStepOrchestrator.cs:593-608` |
| One willingness surface, three tiers | `FSD` §A.8.1-A.8.2 |
| The boundary and its triggers | `FSD` §A.1 (including the `near-discovery` close trigger this document flags in §D.10) |
| Pacing budget must not become a cap | `FSD` §0.1 C-3, decision 25.3 (withdrawn) |
| The pack baseline | `content/drama/pack.json` (`drama-core@1.3.0`, 471, `2cdad6787e6f68c0980f12d82afd239c46e975dce6cd8e09c4774f93a8146205`) |

## 2026-12-08 (D-241) - the frame family is world texture, not the watch

A scene-frame beat (a phone, the noise, the last guest) is **world texture**: it changes the scene's pressure, noise or
visibility, never where the cast is. It is a kindless world beat (0.35x while a scene thread is live, never
thread-excluded, no thread start/continue); the `watch` kind is the husband's secret voyeur path only
(`content:watch`, `frame.camera.*`, `agenda:watchful`). A live watch thread never excludes an eligible ladder act. A
frame's own effects may move a character; its prose may not (the no-teleport clause).

**D-244 (2026-12-08, session `2f921cd8` step 7): the party-end frame is timing based.** `frame.window.opens.last-guest`
played at 20:06 with only the opportunity gate, so the prose ended the party while it was starting. The frame now
requires `world.clock.hour >= 22` and weights its interest by the hour; the interruption frames (`shrinks.phone`,
`shrinks.approach`, `ends.lock`) remain opportunity-only - they are not the party's end and may happen at any hour.

## 2026-12-25 (D-565) - camera beats are a device -> engine capture -> separate view flow

D.6/F.4 described the recording as a fourth axis and S4 shipped a direct `recorded` fact on the plant. D-565 replaces
that end-to-end: `frame.camera.plant*` writes only an armed `camera-planted {holder, loc}` device (no encounter
required, no recording, no watch thread); a commit-time `CameraRecordingPass` writes `recorded` only after an
`intimacy-step`/`finish` actually happens at the device's place; and `frame.camera.found*` is a separate view beat
requiring the holder at their camera (`camera_here`) and real footage. The camera records any pair at its place,
regardless of cover, and never starts/continues/resolves a scene thread. The full design, scope and deferred items are
in [CAMERA-BEATS-DESIGN.md](CAMERA-BEATS-DESIGN.md); the historical S4 acceptance is superseded by that note.
**D-570 update (2026-12-25):** the camera plant target is the husband's anticipated encounter place, not automatically
the room he is in. A known Public pair plan he saw or his own evidence note names the place; otherwise he guesses, and
the current room is a valid guess. The target must be a declared, reachable place with an authored surface, and the
relocation moves only the husband there when it differs. The plant may still catch nothing: the encounter may not happen
there. See [CAMERA-BEATS-DESIGN.md](CAMERA-BEATS-DESIGN.md) and DECISIONS D-570.