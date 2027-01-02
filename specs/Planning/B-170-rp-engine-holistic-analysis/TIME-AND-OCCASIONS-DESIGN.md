# Time and occasions — design proposal

**Current/as-is — not the D-627 forward target.** The going-forward time design discussion is
[TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md), built from the prior-art comparison of other
role-play systems. This document remains the current occasions/timetable design and as-is reference.

**Status: partially built (re-stamped 2026-12-21 against the code).** The chooser, the arena timetable, the
montage commit, the day cycle and the D-053 late-night/breakfast slots are **implemented and wired** (see the
"Built" notes in §3.4–§3.6, §4.1b and §7). What remains open: the `Programme` content kind with per-slot
`duration` bands and `spine`/`weight` fields (§3.3 — the shipped `ActivityArena` carries none of these),
`span = open` / weekly rhythm (T4), and the Campground day-template content (§4.2). The clock mechanics
(elapsed per beat) are owned by `TIME-SYSTEM-DESIGN.md`, whose Phases B–E are still design.

**Time-model lineage (2027-01-01 review).** The desired direction is the prior-art comparison carried forward in
[TIME-DESIGN-FORWARD-DISCUSSION.md](TIME-DESIGN-FORWARD-DISCUSSION.md) (story clock, clock as substrate/event rate,
four-speed law, two clocks); this current time/occasions document is as-is, not the target.
B-173's continuous clock/duration-step/event-scheduling research is the implementation foundation; TIME-TEMPO-GRANULARITY
is the later design of record for tempo/scene-duration/gap/granularity and supersedes B-173's tempo-band duration
selection. This page adds the scenario-configurable period/recurrence/timeline layer D16
needs; B-173's deterministic character schedule is not an assignment model (D17). See master design §1.1.

**2027-01-01 requirement (D16 / D-627d).** The model is generic and scenario-configurable. Each scenario declares its
own venues, activities and **timeline**; the Party is the one-day 19:00–11:00 implementation prototype, while other
scenarios may span several days, a week, a month or a year. Timeline start/end, period/chapter units, recurrence
(day/week/month/year or explicit occurrences), quiet windows and horizon are scenario data, not engine constants. Long
spans need periods/chapters and summaries/skips, not minute-by-minute simulation; week/month/year recurrence is a
requirement, not an “open-ended later” assumption. See the [decision analysis](WORLD-SCENARIO-BEATS-DECISION-ANALYSIS.md)
(D16) and [Party living-world design](PARTY-SCENARIO-LIVING-WORLD-DESIGN.md) for the prototype distinction.

**Cut scenes/time shifts (D18 / D-627f).** The overnight-to-morning transition needs a first-class cut, not a blanket
skip: people leave or go to bed and are out of the active session, the husband may pretend sleep, and a cut advances to
the next morning with the stayers at breakfast and leavers out. The cut must be generic (other scenarios' nights/days/
weeks/months), journaled, and must not skip active/watch/required content. See D18.

---

## 1. The problem

The engine has a sense of time (clock, day-part, envelope, drift per hour). It is implemented rigidly:

- **Every storylet declares its own duration** ("this beat is 3–8 minutes"), chosen by the content author
  before the prose exists. A beat that turns out to be a glance costs the same as one that becomes a
  conversation.
- **Beats chain by duration**, so a session becomes minute-to-minute continuity. The operator does not want
  every session to be a minute-to-minute continuation.
- **Scale is fixed.** The Party's timeframe is 960 minutes; the Campground spans days. One clock at minute
  resolution cannot serve both — drift per hour over a summer is meaningless, and the intensity envelope
  assumes a single night.
- **Scenario shape leaks into code.** Different spans risk meaning different engine behaviour, which is
  exactly what must not happen: a one-night party, a weekend party, a 14-day campground and an open-ended
  "their life over time" scenario should be *scenario declarations*, not engine modes.

The operator's framing: *"one beat can be 10 seconds or 10 hours of time depending on how it is written, how
it flows from the previous beats, and where the story is going"* — and *"the timetable gives the clock and
the place, but the chooser decides which activities actually get played beats and which pass in a sentence"*.

---

## 2. Principles

1. **Time is relative, but the clock is real.** The clock stays authoritative — drift, envelope, frame
   windows and memory all read it. What becomes flexible is *how much* it advances per beat.
2. **The timetable gives the clock and the place; the chooser decides what is played.** The scenario declares
   what the social world is doing. The engine decides which of those get real beats and which pass in a
   sentence.
3. **No scenario redesigns the engine.** A night, a weekend, fourteen days and an open-ended life are the same
   schema with different declarations.
4. **Beats may jump.** A beat can consume its band (a kiss, a conversation) or carry an explicit
   `time-skip` ("the next morning", "a week later"). Jumps are first-class, not exceptions.
5. **Passing is cheap but not empty.** A passed slot advances the clock and writes one or two low-resolution
   facts, so later beats can refer to it. A night where the meal happened and nobody remembers eating is a
   bug.
6. **No phases** (D-06). No runtime theme selection/lock (A-39). This design must not reintroduce either.

---

## 3. The model

### 3.1 Three tiers of time

| tier | resolution | advances by | read by |
|---|---|---|---|
| **Calendar** | day, day-part | slot transitions, scene spans, explicit skips | drift (per day/hour), envelope, frame, arcs' ageing, memory |
| **Scene clock** | minutes | beats inside a scene | intensity/heat, frame urgency, refractory (beats), scene budget |
| **Beat duration** | seconds to hours | authored band + the prose | the scene clock |

Scene minutes never leak into the calendar. At scene close, the calendar advances by the scene's span or by a
declared skip. This is what preserves the party's 8:17pm-to-3am texture *and* works over a summer.

### 3.2 Chapters / occasions

A **chapter** is the unit of play: a slot, a day, a weekend. Scenarios declare either fixed chapters
("three nights") or a **schedule** that generates them indefinitely (`span = open`, a weekly rhythm:
workdays, evenings, weekends, seasonal events).

An **occasion** is the next thing happening: *"Tuesday evening, both home"*, *"Saturday afternoon, she is in
the garden and he is at the golf club"*, *"the work Christmas party"*. The engine loops occasion → scenes →
skip.

### 3.3 The timetable entry

Authored data, not code:

```json
{ "id": "hot-tub", "label": "The hot tub",
  "start": 1360, "duration": { "min": 40, "max": 90 },
  "locations": ["hot-tub"],
  "expectedRoles": ["wife", "other"],
  "tags": ["water", "privacy", "partial-undress"],
  "spine": false, "weight": 0.9 }
```

- **durationRange** — the slot's natural span; also the frame's window.
- **locations** — where it happens, so movement into the slot has a cause instead of a privacy sort.
- **expectedRoles** — who the timetable expects; actual attendance is state's business.
- **tags** — what beats make sense here, so the pool is contextual.
- **spine** — slots the night needs to make sense (arrival, the meal, the last guests); may pass quickly but
  must not vanish.
- **weight** — how much story the slot can carry when nothing else decides.

**Re-stamped 2026-12-21 — the shipped shape differs.** The built payload is `ActivityArena`
(`ScenarioSetup.activities`): `id`, `label`, `locationId` (single, not `locations`), `openMinute`/`closeMinute`
(wall-clock minute-of-day with midnight wrap, not `start`+`duration`), `expectedRoles`, `tags`, `draw` (0..1,
the interest bias — not `weight`), and a required `passProse` (the one sentence a pass writes). There is **no
`duration` band, no `spine` field and no `weight` field**: the spine is derived from position (first/last
activity of the programme, `ArenaChooser.IsSpine`), and the frame's window comes from the arena's open/close
rather than a per-slot duration. The fields above remain the proposal's target shape; whether the shipped
shape is extended toward it is an open decision.

### 3.4 The chooser's verdicts

**Built (2026-11-23, STEP 11):** `ArenaChooser.Decide` (`Domain/RolePlay/Drama/World/ArenaChooser.cs`) implements
exactly these four verdicts and no fifth; the verdict is journaled on the plan (`StepPlan.ArenaChoice`, an
`ArenaCard` with all four terms and the reason) and a pass/skip commits its facts through `ArenaMontage`
(`activity-passed` + optional `joined-activity`; `activity-skipped` on the first skip only). The chooser is wired
into the orchestrator (`DramaStepOrchestrator.cs` ~631) and runs per beat against the live arenas.

For the current slot:

| verdict | what happens | cost |
|---|---|---|
| **play** | the slot opens a scene and receives real beats | full render per beat |
| **pass** | one sentence, clock advances, low-resolution facts recorded | a fragment, not a scene |
| **skip** | it did not happen (the games never started) | a fact, if it matters |
| **deviate** | play — but not where or with whom the timetable said (the buffet plays; she is in the garden) | normal play, rerouted |

### 3.5 What decides play versus pass

A small, journaled score of four terms — a threshold, not a second director:

1. **storyFit** — does a live theme or the next arc milestone have something to do here? Exhibitionism wants a
   display opportunity; public-facade wants both men present; discovery wants evidence.
2. **opportunity** — are the expected roles actually present, with the window the slot implies?
3. **novelty** — do not play the same slot twice unchanged.
4. **pacing** — `Collapse` biases toward passing (montage the evening, play the turn); `PlayOut` biases toward
   playing every slot.

Verdicts: above X → play; below → pass; below Y → skip. Journaled with the reason so the Director panel can
say *"passed the games — nothing had a stake in them"*.

**Built values (code constants, `ArenaChooser.cs`):** weights `0.30·storyFit + 0.30·opportunity + 0.15·novelty
+ 0.25·pacing`; `PlayThreshold = 0.62`, `SkipFloor = 0.45`, `PassOpportunityFloor = 0.60`,
`PassWindowCapMinutes = 90`; pacing per granularity Collapse 0.30 / Normal 0.60 / PlayOut 1.0, with a spine
boost (Collapse 0.40, Normal 1.0). **Open:** these are code constants, not UI-backed persisted configuration —
the repo rule says every RP behavior control must be configurable in UI-backed data; whether the chooser's
weights/thresholds fall under that rule is an operator decision, not yet ruled.

### 3.6 Time arithmetic

- **Played slot**: the clock enters the slot and advances by the beats' cumulative durations; the scene may
  outlive the slot (a hot-tub scene running past the dancing is correct). The timetable then has less to say.
- **Passed slot**: the clock jumps to the slot's end.
- **Skipped slot**: the clock still reaches the next slot; the gap is the passage of time.
- **Between slots**: nothing — the timetable is contiguous, which prevents minute-to-minute continuity
  without needing a separate skip mechanism.
- **Explicit `time-skip`**: a beat may advance the calendar by a stated amount outside its band; it closes the
  scene and applies drift for the elapsed time.

**Built (2026-11-23/26):** a pass jumps the clock to the activity's close (`ArenaChoice.ClockEnd`, clamped so a
montage never jumps over the last spine activity — `ArenaChooser.MontageMinutes`); a skip does not jump. Drift
applies over the whole jump because the orchestrator computes `elapsedHours` from `clockEnd - clockStart` after
the montage (`DramaStepOrchestrator.cs` ~731), so open decision 2 (drift over skips) is **implemented: yes**.
The montage commits under a synthetic `engine.arena-montage` storylet whose payload is empty, so the commit
stage writes nothing but the montage's own facts.

**Correction (2026-12-21):** "the timetable is contiguous" is **not true of the shipped Party data** — the
activities overlap by design (cards 21:30–00:30 runs concurrently with hot-tub 22:30–02:00; buffet overlaps
games; hot-tub overlaps dancing). Overlap is the mechanism that creates concurrent occasions ("she is in the
garden and he is at the golf club"), and the engine handles it: several arenas are live at once
(`ArenaSchedule.LiveAt`), nothing orders them, and a pass jumps only to *its own* activity's close. The
contiguity claim should be read as "the programme covers the night", not "slots never overlap".

---

## 4. Example data

### 4.1 The Party — one night, slot by slot

```json
{ "id": "programme.party-evening", "label": "The Party",
  "span": "single-night", "chapterUnit": "slot",
  "clock": { "start": 1140, "end": 1500 },
  "slots": [
    { "id": "arrival",     "start": 1140, "duration": { "min": 40, "max": 70 },
      "locations": ["living-room", "garden", "kitchen"],
      "expectedRoles": ["wife", "husband", "other", "guests"],
      "tags": ["social", "drinks", "arrival"], "spine": true, "weight": 0.5 },
    { "id": "buffet",      "start": 1215, "duration": { "min": 40, "max": 60 },
      "locations": ["living-room", "kitchen"],
      "expectedRoles": ["wife", "husband", "other", "guests"],
      "tags": ["food", "social", "table"], "spine": true, "weight": 0.7 },
    { "id": "games",       "start": 1270, "duration": { "min": 30, "max": 50 },
      "locations": ["living-room"], "expectedRoles": ["guests", "wife", "other"],
      "tags": ["games", "social", "audience"], "weight": 0.6 },
    { "id": "cards",       "start": 1315, "duration": { "min": 30, "max": 60 },
      "locations": ["game-room"], "expectedRoles": ["husband", "guests", "other"],
      "tags": ["cards", "distraction", "male-bonding"], "weight": 0.5 },
    { "id": "hot-tub",     "start": 1360, "duration": { "min": 40, "max": 90 },
      "locations": ["hot-tub"], "expectedRoles": ["wife", "other"],
      "tags": ["water", "privacy", "partial-undress"], "weight": 0.9 },
    { "id": "dancing",     "start": 1420, "duration": { "min": 30, "max": 45 },
      "locations": ["living-room"], "expectedRoles": ["guests", "wife", "husband", "other"],
      "tags": ["dancing", "social", "proximity"], "weight": 0.7 },
    { "id": "last-guests", "start": 1465, "duration": { "min": 25, "max": 40 },
      "locations": ["living-room", "hallway"], "expectedRoles": ["wife", "husband"],
      "tags": ["goodbyes", "social"], "spine": true, "weight": 0.4 }
  ] }
```

What the slots do: `cards` puts the husband in the game room and leaves her free — the timetable creates the
opportunity without scripting it. `hot-tub` is the only slot expecting the pair alone.

### 4.1b The night and the morning — two slots the programme is missing

**Operator's design (2026-11-25). BUILT (2026-11-26, D-052/D-053):** both slots exist in the shipped Party
scenario (`content/drama/ScenarioSetup/a3f6e87d-….md`) as `late-night` ("The dead hours", open 02:00 / close
06:00, tags `private/night/unhurried/full-ladder`, draw 0.9) and `breakfast` (open 07:00 / close 09:00, tags
`morning/reality/consequence/closing`, draw 0.6), each with an authored `passProse`. `breakfast`'s `closing`
tag makes it the night's **horizon**: `CompletionCheck.HorizonMinuteOf` reads the timeline as ended when the
closing-tagged activity opens (minute 720 after the scenario start), earlier than the 960-minute span end
(`ConcurrentArenasTests.TheProgrammeEndsWhenBreakfastOpens_SoTheNightHasAHorizonItReaches`). The JSON below is
the original proposal's shape (`start`/`duration`/`locations`); the shipped shape is the `ActivityArena`
(`openMinute`/`closeMinute`/`locationId`/`passProse`) — same intent, different field names.

```json
{ "id": "late-night", "start": 1560, "duration": { "min": 180, "max": 240 },
  "locations": ["guest-room", "den", "hot-tub"],
  "expectedRoles": ["wife", "other", "husband"],
  "tags": ["private", "night", "unhurried", "full-ladder"],
  "environment": "house-asleep",
  "opportunity": "long", "spine": false, "weight": 0.9 },

{ "id": "breakfast", "start": 1860, "duration": { "min": 60, "max": 90 },
  "locations": ["kitchen", "living-room"],
  "expectedRoles": ["wife", "husband", "other", "guests"],
  "tags": ["morning", "reality", "consequence", "closing"],
  "opportunity": "brief", "spine": true, "weight": 0.6 }
```

**`late-night` (02:00–06:00) is where the full ladder belongs.** The house is quiet, the guests are gone or
sleeping off the drink, and nobody is coming down the hall. It is the one slot that admits an *unhurried*
scene rather than a stolen one.

What may happen there — **possibilities, not a script**:

- a threesome in the guest room, or the cuck slant on it (he present, excluded, or directing);
- Ken leaves because he cannot handle the two of them together;
- she leaves the room to go and find Dean;
- Ken waves it off — *"have fun"*, *"whatever, I don't care"*;
- Ken pretends not to notice, or goes to listen at the door, or watches secretly.

Each of those is a different night, and the choice must come from the characters (their dispositions, their
state, and what the earlier beats earned) — not from the slot.

**`breakfast` (07:00–09:00) is the reality slot.** Everyone is up, the party is over, the house is being
cleaned, and what happened is now a thing in daylight. It is where the premise's own stake pays out — *"still
true at breakfast"* — and it doubles as the night's **horizon**: the scenario should be able to end here, with
or without a finish.

**Implications for the engine:** `late-night` gives the ladder a legitimate place to run long, and `breakfast`
gives the night an end (see D-052). Neither is a fix on its own: the loop is caused by selection and state,
not by a missing slot — but with these two, a long intimate scene has a *designated* time and the night has
somewhere to arrive.

### 4.2 The Campground — a day template plus overrides


```json
{ "id": "programme.campground-days", "label": "Campground — fourteen days",
  "span": "days", "days": 14, "chapterUnit": "day", "dayStart": 420,
  "slots": [
    { "id": "morning", "start": 420, "duration": { "min": 60, "max": 90 },
      "locations": ["trailer-home", "activity-area"], "expectedRoles": ["wife", "husband"],
      "tags": ["routine", "breakfast"], "spine": true, "weight": 0.4 },
    { "id": "lake",    "start": 540, "duration": { "min": 120, "max": 180 },
      "locations": ["beach"], "expectedRoles": ["wife", "other"],
      "tags": ["water", "sun", "privacy"], "weight": 0.8 },
    { "id": "chores",  "start": 780, "duration": { "min": 90, "max": 120 },
      "locations": ["bathhouse", "showers", "shed"], "expectedRoles": ["wife"],
      "tags": ["routine", "facilities"], "weight": 0.5 },
    { "id": "campfire","start": 1140, "duration": { "min": 90, "max": 150 },
      "locations": ["fire-pit"], "expectedRoles": ["wife", "husband", "other"],
      "tags": ["social", "fire", "darkness"], "spine": true, "weight": 0.8 },
    { "id": "night",   "start": 1320, "duration": { "min": 40, "max": 120 },
      "locations": ["trailer-home", "trailer-other"], "expectedRoles": ["wife"],
      "tags": ["night", "privacy"], "weight": 0.9 }
  ],
  "overrides": {
    "1": [{ "id": "arrival", "start": 960, "duration": { "min": 60, "max": 90 },
            "locations": ["activity-area", "trailer-home"],
            "expectedRoles": ["wife", "husband", "other"],
            "tags": ["arrival", "social"], "spine": true, "weight": 0.6 }],
    "6": [{ "id": "summer-fair", "start": 900, "duration": { "min": 180, "max": 240 },
            "locations": ["activity-area", "beach"],
            "expectedRoles": ["wife", "husband", "other", "guests"],
            "tags": ["event", "crowd", "social"], "spine": true, "weight": 1.0 }]
  } }
```

The day is the same every day — the point is that the *affair* changes across the days while the timetable
stays constant. On day 1 he is a stranger at the fire-pit; by day 9 the `night` slot means something else and
nothing in the data changed.

---

## 5. Interaction with what exists

| system | effect |
|---|---|
| **Pacing (`DramaGranularity`)** | Collapse → montage passes; Normal → play the spine and the turn; PlayOut → play most slots |
| **Scene boundary** | a scene opens inside a slot; separation/satiety/interruption/declared end still close it |
| **Satiety** | unchanged; ends the scene, not the slot |
| **Drift** | per elapsed time; a passed slot or a skip applies it at scale (a week skipped is a week of drift) |
| **Frame / window** | the slot's `durationRange` *is* the window; the frame's urgency comes from the slot's remaining time |
| **Interruption** | unaffected — the husband can arrive in any slot |
| **Themes** | the live theme's arc raises `storyFit` for slots that serve it (exhibitionism → social/audience slots; public-facade → both men present) |
| **Arcs** | milestones progress across slots and days; a multi-day scenario needs the arc to persist and age between chapters |
| **Memory** | encounters remember their slot; a passed slot leaves low-resolution facts |
| **Replay** | every chooser verdict and clock advance must be journaled; the clock is never re-inferred at replay |

---

## 6. Open decisions

1. **Chapter unit per scenario** (night / day / week / open) — declared, not assumed. Recommend: declared by
   `TimeframeProfile`. **Built for night/day:** `TimeframeProfile.chapterUnit` is required (`DayCycle.IsMultiDay`
   fails with DRAMA-CFG-002 when absent — `DayCycleTests.APayloadWithoutAChapterUnit_IsANamedFailure_NotADefault`);
   the Party declares `"night"`/`days: 1`, the Campground `"day"`/`days: 14`. `week`/`open` remain unbuilt.
2. **Does drift apply to skips?** Recommend yes — a six-hour skip drains arousal and eases tension; otherwise
   time is free and the clock is decorative. **Implemented: yes** — drift is computed from `clockEnd - clockStart`
   after the montage/skip (`DramaStepOrchestrator.cs` ~731), so a jump carries its drift (see §3.6).
3. **Can a scene cross slots?** Recommend yes: the scene lives by the story; the timetable simply has less to
   say afterwards.
4. **Who owns deviation?** Recommend: the prose proposes, the chooser accepts or refuses, and a refusal is
   journaled rather than fought. **Built (2026-11-23):** `ArenaChooser` accepts a reroute when some of the
   activity's people are together elsewhere and refuses (journaled with the reason) when they are scattered;
   the spine is never rerouted (`ArenaChooserTests` deviation proofs).
5. **Can a passed slot be reopened as a flashback?** Recommend no — it stays a memory.
6. **Minimum spine:** should the chooser be forced to play the first and last slot of a programme? Recommend
   yes, and no other forcing. **Built (2026-11-23):** the spine is the first and last activity of the programme
   read relative to the programme's own start (`ArenaChooser.IsSpine`/`SinceStart`, midnight-safe); Normal and
   PlayOut play it, Collapse may pass it but never skip it, and the spine is never rerouted by a deviate. The
   shipped `ActivityArena` payload carries **no `spine` field** — the spine is derived from position, not
   authored, which differs from §3.3's proposed `spine: true/false` field.
7. **Open-ended spans** (`span = open`): a weekly rhythm generating occasions indefinitely, with the chooser
   preferring occasions that serve the live theme and the next milestone. Recommend yes — it is the same
   mechanism with a different declaration.
8. **Beat duration band**: authored per storylet as a *band*, with the actual elapsed time read from the prose
   (or declared by the writer as a marker) and clamped to the band. Recommend reading from the prose, with the
   band as guardrail and the reading journalled. **Owned by `TIME-SYSTEM-DESIGN.md` §9 Phases B/C** (ruled
   2026-12-01, §11 there): cue or midpoint, never a draw; the band is the storylet's `duration`+`gap` under the
   `TempoMode` speed law. Not yet built.

---

## 7. Staged plan

| stage | delivers | verification |
|---|---|---|
| **T1** | ~~`Programme` content kind + converter~~ **superseded:** the shipped shape is `ScenarioSetup.activities` (`ActivityArena`), not a separate `Programme` kind. **BUILT (2026-11-23):** the Party timetable (8 activities incl. late-night/breakfast); the chooser with play/pass/skip/deviate at activity granularity; activity facts + clock advance. **Not built:** the Campground timetable content, per-slot `duration` bands, authored `spine`/`weight` fields | default nights: the clock follows the slots, passed slots leave facts, two seeds produce different play/pass sets — **pinned by `ArenaChooserTests` (unit + level proofs A/B/C/F) and `ConcurrentArenasTests`** |
| **T2** | beat duration as a band + elapsed reading + explicit `time-skip`; scene clock vs calendar separation — **this is `TIME-SYSTEM-DESIGN.md` §9 Phases B/C, which own clock mechanics; not restated or re-staged here.** The declared-skip half is partly built: the night skip (`DayCycle.NightSkipMinutes`) and the deferred-appointment skip (D-298) exist; the prose cue/midpoint elapsed does not | a night where one beat skips hours, with drift applied and continuity intact; replay identical |
| **T3** | multi-day chapters: day loop, `span = days`, day-boundary ageing of arcs and memory — **BUILT (2026-11-23, STEP 10):** `DayCycle` writes `day-opened`/`day-closed`, the night passes as a declared skip with drift over it, day-scoped counters reset at the boundary; the Campground timeframe is authored (`chapterUnit: "day"`, `days: 14`, 20160-minute span). **Not built:** the Campground day-template + overrides content (§4.2) | campground over three days: arc milestones persist and age, drift applies per day, no scene leaks across days — **pinned by `DayCycleTests` (level proofs A–F)** |
| **T4** | `span = open` with a weekly rhythm and an occasion chooser that prefers story-relevant occasions | a life-sim run of several in-game weeks with the affair progressing and the schedule respected |

Each stage: default settings, no pins; the proof is the clock and the prose, not the suite. **Harness rule:**
the SessionHarness is opt-in and single-session (`--runs 1`) — multi-seed verification above means unit/level
proofs and the operator's own app nights, not harness sweeps.

---

## 8. Risks

- **The clock becomes decorative** if skips do not apply drift; then "three weeks later" costs nothing.
- **The chooser becomes a second director** — keep it to four terms and a threshold, journaled, or the engine
  gets two competing story minds.
- **Passed slots erode coherence** unless they leave facts; the "nobody remembers dinner" failure.
- **Multi-day arc ageing** is untested territory: milestones that never decay make a summer feel compressed.
- **Duration reading from prose is nondeterministic** run to run; journalling solves replay, not consistency.
- **Slot tags fragment the beat pool**, and a fragmented pool can make selection thin in short slots — measure
  eligible counts per slot.

---

## 9. Why this is the next change

*(2026-12-21: written when T1 was still ahead; the chooser/timetable half has since landed — see the status
header. What remains "next" is the unbuilt half: per-slot duration bands, the Campground timetable content,
and `span = open`.)*

It is the piece the last several changes kept circling:

- The **frame** already computes a window; the timetable gives it real slots instead of a place-derived guess.
- The **scene pacing** already varies the beat count; the chooser decides *which* scenes are worth playing.
- The **themes** need occasions to act in; a live theme raising `storyFit` for its kind of slot is the
  mechanism that makes themes visible in play.
- The **scenarios** need to differ by declaration; a timetable is data, not engine code.

And it fixes the operator's core complaint about time: a beat can be ten seconds or ten hours because the
prose and the slot say so, while the clock stays authoritative for everything that reads it.

## D-466 (2026-12-19) - the post-encounter world window is generic

*(Decision-log entry about the ADJACENT post-encounter world window, not about this design — the behaviours
it describes are landed engine behaviour, while this document's own status is in the header above.)*

After the return/compose part, the post-encounter phase uses whatever world/ambient/timetable content the scenario supplies. The world window is generic (`scene-beat`, `gathered`, `joined-activity`, `game-played`; **D-479** adds the `thread-start social` couple-time); there is NO at-table/card-table/game-room requirement and no Party-specific engine branch. **D-478:** the window requires **two** generic world/regular-life beats before the realization; the other man is away through the return/compose and the World stage and returns only after the realization for the next approach. **D-482:** the window is PER ENCOUNTER — each finished encounter's return opens its own compose -> world -> realization, and the world/regular-life check and the `got-away` exit are scoped to the latest return. `SceneThread.PostEncounterWorldCap = 1m` lifts the 0.35x world cap while the phase is live. Eight generic world/ambient events were added (ambient light/hour and weather; guest arrives/departs; background conversation/activity; regular-life message; interruption); the existing world/ambient families and scenario activities remain the source. The Party's cards/game-room/publicfacade remain optional content; the temporary a-card-table was removed. The card table is not a direction. Wife-reawakening is not armed; 1.23 shortfall is observation only. Open questions: who chooses the next stage (state/intents/world), guest/world actor shape, and the later configurations. **D-517 (2026-12-20):** the world window is the couple's regular life: the wife's probe `world.movement.wife-husband-probe` (wife + husband; `move_to`; `scene-beat`; per-return gate; no other man/no `got-away`/no `noticed`) is one of the two beats, and a solo wife `world.movement.*` beat is excluded inside the post-encounter window only (`post-encounter:wife-alone`). The other man's absence is by binding and by destination; a world movement at his location is excluded while he is away. `wife.composes` remains the return handling, not the probe.
