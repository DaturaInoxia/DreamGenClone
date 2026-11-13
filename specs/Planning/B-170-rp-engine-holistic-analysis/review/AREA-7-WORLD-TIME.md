# AREA 7 — WORLD AND TIMING (conformance review)

**Area:** 7 of 8 — world model, clock, tempo/span, intensity envelope.
**Spec:** `ARCHITECTURE-V2.md` §4 (goals→mechanisms), §16 (world model), §11.9 tempo/intensity clauses, §3 invariants.
**Operator design of record for time:** `TIME-TEMPO-GRANULARITY.md` (approved; supersedes the `TempoBounds`-dwell clock).
**Mode:** read-only. No source, test, content or DB file was modified. Evidence queries were run through `DreamGenClone.DbQuery sql <file>` with `SELECT`-only statements; scratch SQL lived in `%TEMP%\area7`.
**Journal evidence:** sessions `0e20bdc6-70a8-424e-b918-5eeaabca1a8b` (party, 32 steps, clock 0→576 of 960) and `4b0f8da4-51d2-4cd6-bd8c-8a6944590221` (party, 13 steps, 0→191), plus `d6cbaa86…` (campground, 13 steps, 0→203 of 20160), `b25e0717…` (party, 7 steps, reached 960), `f0d7ae05…` (party, completed at clock 99 by an older build), `a6009d86…`/`67df425b…` (completed). 341 committed `DramaSteps` rows exist in the dev DB.

**Verdict counts:** CONFORMANT 23 · IMPLEMENTATION GAP 10 · IMPLEMENTATION BUG 3 · DESIGN GAP 3 · UNDETERMINED 1 (17 findings).
**Severity counts:** **S1 = 3** (W-1, W-2, W-3) · **S2 = 7** (W-4…W-9, W-16) · **S3 = 6** (W-10…W-15).

---

## 1. Findings

| ID | Verdict | Spec | Evidence (code + journal) | Player-visible consequence | Sev |
|---|---|---|---|---|---|
| **W-1** | IMPLEMENTATION BUG | §11.12 (`ARCHITECTURE-V2.md:488-490`), §7 stage 12 | `CompletionCheck.Evaluate` only schedules at the timeline end (`CompletionCheck.cs:86-97`); `ScheduleClosing` derives keys **only** from non-null basins and throws `DRAMA-CFG-002` when none (`CompletionCheck.cs:108-126`). Content ships `closing.arc.affair.unnamed` declaring `arc.affair:unnamed`, which `BasinKeys` can never produce (`CompletionCheck.cs:171-185`; `content/drama/Storylet/closing.arc.affair.unnamed.md`). Journal: `b25e0717` reached clock 957/960 with **no arc instance at all** (snapshot 5, `$.arcs` empty); `0e20bdc6` at 576 has `arc.affair` with `basin=null`. | When the party's 16 hours run out without an arc having landed in a basin, the next step throws a config error instead of ending; because a failed step commits nothing, every retry repeats it and the session can never close. | **S1** |
| **W-2** | IMPLEMENTATION GAP | §16 (`ARCHITECTURE-V2.md:589` "storylets move agents through presence effects") | Presence fact types carry no effects: `moved`, `arrived`, `left` all have `"effects":[]` (`content/drama/FactType/moved.md`, `arrived.md`, `left.md`); `StateCommitter` applies a location change only from `MoveUpdate` (`StateCommitter.cs:531-535`), while prose facts apply their (empty) fact-type effects at `StateCommitter.cs:177-190`. Journal `4b0f8da4`: prose commits `moved(a=Becky, loc=landing)` at step 2 and `moved(a=Ken, loc=stairs)` at step 6, yet every snapshot 0-12 keeps Wife/Husband at `guest-room`, Other at `game-room`. | A character walks out of the room on the page and the engine keeps them in it: the next beat re-describes the old room and the reader's mental map and the state's map diverge permanently. | **S1** |
| **W-3** | IMPLEMENTATION BUG | §11.15 (`:496-497`), §5 `:217` (0-moment step = pure time skip) | All 19 world/ambient storylets declare `renders:false` on every role (`world.gather`, `world.arrival`, `campground.world.*`; counted 19/144), so `positions.Count == 0`; the orchestrator then relabels the step `TimeSkip` and skips the close entirely (`DramaStepOrchestrator.cs:585`, `:619-645`). Journal `d6cbaa86` step 12 = `world.gather`, `Kind=TimeSkip`, `Clock 182→203`, `DeltasJson.moves` moves Dean **and** Ken into `trailer-home` — with no scene, no close and no prose. | A world event silently burns 21 minutes and relocates a character into the wife's trailer between two beats; the reader is never shown the arrival, so the next scene has him present with no explanation. | **S1** |
| **W-4** | IMPLEMENTATION GAP | design of record: `TIME-TEMPO-GRANULARITY.md:52-55` (advance = the beat's own gap + scene duration, both journalled); spec §7 stage 2 (`:269`) | `ResolveAdvanceDuration` returns the **last played** storylet's `Duration`/`Gap`, and is called before selection (`DramaStepOrchestrator.cs:278-296`, `:1526-1564`). Journal proof (5 discriminating steps, `%TEMP%\area7` recomputation): `0e20bdc6` step 9 delta 28 fits `theme.brief-disappearance.spark` (15-30) but not the beat actually played, `wife.conceal` (10-25); step 13 delta **37** fits `ladder.1a` (15-40) but not the played `om.claim` (10-25); step 24 delta 26 fits the previous 15-30 beat but not `husband.socialize` (10-25); `d6cbaa86` step 12 delta 21 fits the previous `wife.confess` (10-25) but not `world.gather` (10-20). | Time on the page is charged one beat late: a 10-25-minute question across a kitchen consumes 37 minutes because the previous beat was a 40-minute ladder scene, and the final beat of a session never advances the clock at all. | **S2** |
| **W-5** | IMPLEMENTATION GAP | `TIME-TEMPO-GRANULARITY.md:49-57` (the gap is "the mechanism by which a three-month story spans three months"), §9 acceptance (`:123`) | `Storylet.Gap` exists (`Storylet.cs:85`) and `WorldAdvancer.AdvanceMinutes` adds it (`WorldAdvancer.cs:202-228`), but **all 144 authored storylets have `gap:{min:0,max:0}`** and every converter hardcodes `new MinuteRange(0, 0)` (`AgendaStoryletConverter.cs:370`, `CampgroundStoryletConverter.cs:120,155`, `WorldStoryletConverter.cs:136`, `LadderConverter.cs:184`, `ClosingStoryletConverter.cs:67`, `ThemeStoryletConverter.cs:215`, `AmbientStoryletConverter.cs:59`). Nothing derives a gap from the span. Journal `d6cbaa86` (campground, `spanMinutes:20160`): 13 steps = genesis + 12 beats, clock 0→**203**, i.e. **1.0 % of the fourteen-day span**; at that mean (~17 min/beat) the end is ~1200 beats away. `0e20bdc6` used 576 of 960 in 32 beats. | A two-week scenario reads as one afternoon: to reach its own end it would need ~1200 beats, so the timeframe is decorative and the story can never arrive at "the next morning" or "three days later". | **S2** |
| **W-6** | IMPLEMENTATION GAP | §11.9 (`ARCHITECTURE-V2.md:478-479`): `rung = f(storylet band, privacy, arousal, the pair's intimacy history, affect)` | `IntensityExecutor.Resolve(timeframe, clockMinute, settings, band, rungs)` takes **no** privacy, arousal, intimacy or affect (`IntensityExecutor.cs:124-129`) and computes `rung = min(band.Max, envelopeCeiling)`, forced back up to `band.Min` (`:137-153`). Privacy is only reachable as the CEL path `location(x).privacy` (`CelEvaluator.cs:386`) and **no** storylet reads it (0 of 144; `grep` over `content/drama/Storylet`). Journal: `0e20bdc6` rungs are exactly `min(band.Max, envelope)` — `husband.check-in` (band 1-3) rung 2 at clock 30, rung 3 at clock 505; `ladder.1a` (1-1) rung 1; `om.claim` (1-3) rung 3 — in a `guest-room` with privacy 75 and at arousal 18-21 throughout. | How hot a beat can get is decided entirely by which storylet the director drew and by the clock's fraction; being alone in a 75-privacy bedroom with a willing partner counts for nothing, so the escalation curve the design promises is actually a content ladder. | **S2** |
| **W-7** | DESIGN GAP | §11.2 salience (`:456-458`), §11.15 (`:496-497`), product goal 8 (`:198`) | World beats get a hardcoded `WorldIntentionStrength = 1m` (`StoryletSelector.cs:67,228`) and salience = strength × interest × fit × tendency (`:345`). At `0e20bdc6` step 30 every world event is eligible with salience **6** (`world.gather` 10) against character beats at **200-602** — a ~1 % draw share each. Journal: **1 of 341** committed steps is world-initiated (`d6cbaa86` step 12), **0** ambient steps, in the whole dev DB. | The party's own events — arrivals, drinks, games, the hot tub opening, guests thinning out, bedtime, morning — exist as content and essentially never happen; the world never initiates anything a player can see. | **S2** |
| **W-8** | DESIGN GAP | §16 (`:588`) locations from the scenario; DATA-MODEL 3.2 `locations.adjacent` (`DATA-MODEL.md:482`) | `adjacent` is authored for all 16 locations, validated non-empty (`PayloadSchemaValidator.cs:799`) and re-derived at session creation (`DramaLocationsProjector.cs:168-172`), but **no runtime code reads it** — the only consumer of locations in the prompt lists *every* other place: `DramaPromptBuilder.cs:566-576`. Live prompt (`0e20bdc6` step 10, position Ken, call `5c1db216…`): from `guest-room` (authored adjacent = `hallway` only) the writer is told "You could go to: Living room, Kitchen, Game room, Hot tub, Garden, Hallway." | Characters are invited to walk from the guest room straight to the hot tub or the garden with no hallway, and the engine has no notion of a valid or invalid move — adjacency is authored data that buys nothing. | **S2** |
| **W-9** | IMPLEMENTATION GAP | §16 (`:593`) "views render time, 'day N of M'" | `ActorView` carries no clock — its fields are agent, control, self frame, location, present cast, history, beliefs, names, setup, step index (`ViewBuilder.cs:61-72`), and `LocationBody` emits place/label/description/present/elsewhere only (`DramaPromptBuilder.cs:507-579`); the only time a character prompt carries is raw story minutes in history markers — `-- clock 77 (step 6) --` (`DramaPromptBuilder.cs:602-603`) and `(step N @ minute)` (`:685`). Retained position prompt (`0e20bdc6` step 10, call `5c1db216…`) contains no time of day and no day number. The reader transcript does format `Day {n}, HH:MM` (`DramaTranscriptBuilder.cs:253`) — with no "of M". | The writer never knows it is 23:40 or that the party is on day 2, so prose cannot pace a night or an overnight; scenes read as an undifferentiated present and "the next morning" is unknowable. | **S2** |
| **W-10** | IMPLEMENTATION GAP | §15 (`:571`) one journal entry per step carrying the state deltas and plan | `StepPlan` has no scene location (`PlanRecords.cs:61-73`); the scene is resolved in the orchestrator only for prompts/commit (`DramaStepOrchestrator.cs:547-565`). `DramaSteps.PlanJson` (verified on `0e20bdc6` steps 2 and 13) has no location key. | "Where did this beat happen?" cannot be answered from the journal; the world's map can only be rebuilt by re-deriving presence from snapshots, so scene/location disputes are unauditable. | S3 |
| **W-11** | IMPLEMENTATION BUG (latent) | §11.9 "clamped by the timeframe's intensity ceiling envelope and the operator's … ceiling" | After capping, `if (rung < band.Min) rung = band.Min` (`IntensityExecutor.cs:145-148`) raises the rung back **above** the envelope and the operator's ceiling. Reachable whenever a band `3-5` / `4-4` / `5-5` storylet is eligible in the early low-ceiling window (theme `*.risk`/`*.peak`, `ladder.6a…8g`). No journal instance in the 282 planned steps (0 steps above the envelope). | A scene that the timeframe says may be at most rung 2 can be written at rung 3-5, so the hard ceiling silently stops being a ceiling. | S3 |
| **W-12** | IMPLEMENTATION GAP | `TIME-TEMPO-GRANULARITY.md:74` ("the scene's Duration is divided across its beats"), §5.1 "next beat only, then reverts to Normal" | `DramaGranularity` is a session setting (`SessionSettings.cs:29`) plus a per-request override (`DramaStepOutcome.cs:13-24`); `SliceForGranularity` divides whichever duration was last played by 3 for `PlayOut` (`DramaStepOrchestrator.cs:1492-1504`) with no scene identity and no beat counter, and the plan does not record the granularity (only `InputJson`, `DramaStepOrchestrator.cs:1955`). Auto-play always passes `Normal` (`DramaAutoPlay.cs:35`). | "Play out" does not cut one scene into three beats; it just shortens every following beat's clock charge, so story time leaks and the operator cannot tell from the plan what granularity produced a step. | S3 |
| **W-13** | IMPLEMENTATION GAP | §7 stage 1 input `Command` (`/timeskip`, extend) (`:268`); §16 S5 "timeline end and extend" (`:592`) | `DramaStepRequest` has no command variant (`DramaStepOutcome.cs:13-25`); `EndBehavior` is declared (`PayloadEnums.cs:75-79`) and authored (`timeframe.campground` = `OfferExtend`) but **never read** outside the editor/content converter — `CompletionCheck` closes on the span regardless. | The operator is never offered an extension when a story reaches its end, and cannot skip time; a fourteen-day story stops at day 14 mid-strand. | S3 |
| **W-14** | IMPLEMENTATION GAP | I-02 "config is data" (`:168`) | `WorldIntentionStrength` is a `const decimal = 1m` in domain code (`StoryletSelector.cs:67`) — the single most load-bearing number for world salience is a literal. | Content cannot tune how often the world acts, so W-7 cannot be fixed without a code change. | S3 |
| **W-15** | DESIGN GAP (doc) | §7 stage 2 (`:269`) "Clock advanced (tempo bounds + seeded jitter within band…)"; §16 (`:587`) "Tempo maps to duration bounds … jitter magnitude is config" | Implemented design is the three-dial model: `TempoBounds` keeps only `Mode` + `WordTarget` (`TempoBounds.cs:28`), `WorldAdvancer.Advance` takes `scene`/`gap` and never a tempo band (`WorldAdvancer.cs:146-154`, docstring `:198-201`), and jitter magnitude is not configurable. | Not player-visible directly, but the spec text invites a future pass to "restore" per-beat tempo dwell — exactly the defect `TIME-TEMPO-GRANULARITY.md:10-12` was written to remove. | S3 |
| **W-16** | IMPLEMENTATION GAP | §11.12 (`:488-490`): the timeline end **or** "every active arc instance resting in a basin" schedules the closing | Only the timeline end is consulted (`CompletionCheck.cs:86-97`); the basin branch is explicitly removed and documented as "an arc reaching a basin closes THAT ARC, not the story" (`StateCommitter.cs:357-361`, `CompletionCheck.cs:88-93`). Journal `f0d7ae05` (older build, 2026-11-08) closed at clock **99** of 960 on `arc.affair=hidden-ongoing` with `closing.arc.affair.hidden-ongoing`; `a6009d86` and `67df425b` likewise completed on basins. | The earned ending is deferred: once the affair resolves, the evening keeps going for another 14 in-story hours, so the resolution is buried instead of closing the story; and the closing is then only reachable through W-1's failing path. | **S2** |
| **U-1** | UNDETERMINED | §16 (`:588`) "geometry when present", §12.1 line-of-sight | `SpatialViewResolver` exists but no Drama code calls it (`grep`: only image-pipeline/spatial services); perception is pure co-location (`ViewBuilder.cs:217-231`, `StateCommitter.cs:616-629`). No Drama scenario authors geometry. | Cannot be judged: line-of-sight may be S5 scope, or it may have been quietly dropped. A character in the hallway cannot overhear the kitchen, but nothing models that. | — |

---

## 2. Detail on the three S1s

### W-1 — a story that reaches its span with no basin cannot end

`CompletionCheck.Evaluate` (`CompletionCheck.cs:53-97`) returns `None` until `state.Clock.Minute >= EndMinute(timeframe)` (`:46-51`), then calls `ScheduleClosing`. `ScheduleClosing` builds candidate keys only from `instance.Basin is not null` (`:108-119`) and throws `DRAMA-CFG-002` "no arc instance rests in a basin, so no closing storylet can be chosen by the basins" when the set is empty (`:121-126`). There is no fallback and no `unnamed` key: `closing.arc.affair.unnamed` declares `arc.affair:unnamed`, which `BasinKeys` (`:171-185`) can never emit for a null basin.

Reproduce: session `b25e0717`, last committed snapshot step 5, `clock.minute = 957`, `$.arcs` empty (party span 960). The next step clamps the clock to 960 (`WorldAdvancer.cs:180-184`), reaches stage 12 and throws; per §7 an aborted step leaves state unchanged (`ARCHITECTURE-V2.md:282`), so the clock stays at 957 and the next attempt repeats the failure forever.

Same shape (arc present, no basin) at `0e20bdc6` step 30: `arc.affair` with `basin=null` — the session is at 576/960 and already has no path to completion.

There is also the mirror half of §11.12: the spec says completion is scheduled when "the timeline end, **or every active arc instance resting in a basin**". The code deliberately does not do the second (`CompletionCheck.cs:88-93`, `StateCommitter.cs:357-361`). Session `f0d7ae05` (2026-11-08, older build) *did* close on a basin at clock 99 with `closing.arc.affair.hidden-ongoing`; today that same run would play on to 960 and then fail. That is W-16: a resolved affair no longer closes the story, so the ending the player has earned is replaced by hours more party.

### W-2 — prose moves people; the state does not

`moved`, `arrived` and `left` are `LoadBearing` / `Presence` fact types whose payload is `"effects":[]` (`content/drama/FactType/*.md`). `StateCommitter` applies a fact type's effects if any (`:177-190`) and then applies `moves` only from committed `MoveUpdate`s (`:531-535`). Since no presence fact type produces a `MoveUpdate`, an extraction that says a character moved changes nothing. It is also unvalidated: the `loc` argument is a free string (`FactArgs.RequireAll`, `FactArgs.cs:139-153`) — `landing` and `stairs` are not locations in the party setup, and nothing rejects them.

`4b0f8da4` shows the full failure: at step 2 the prose establishes "They went out onto the landing together" → fact `f2:1 moved{loc:landing}`; at step 6 "Ken follows her out" → `f6:2 moved{loc:stairs}`. The state at every snapshot 0-12 has Wife `guest-room`, Husband `guest-room`, Other `game-room`. Consequently steps 3-12 all render in `guest-room` while the reader believes the pair is on the landing/stairs.

### W-3 — every world event is a silent time skip that can move people

19 of 144 storylets have no rendering role (all 11 `world.*` and all 8 `campground.world.*`), so the step has zero positions; the orchestrator rewrites `Kind` to `TimeSkip` and skips the close (`DramaStepOrchestrator.cs:585,619-645`). Effects and facts still commit. `d6cbaa86` step 12 (`world.gather`): clock 182→203, `DeltasJson.moves = [Dean→trailer-home, Ken→trailer-home]`, no `RendersJson`, no close, no prose. The reader's next scene has the other man in the trailer with no arrival.

`world.gather` is also the one storylet that gathers the whole cast, so the presence effect that would fix W-2's static map is precisely the one that cannot be seen.

---

## 3. Answers to the area's questions

1. **Locations, adjacency, privacy, who is where, movement, how a location is chosen.** The location *set* comes from the scenario and is re-projected from the scenario's linked location assets at session creation (`DramaLocationsProjector.Project`). Presence is per agent in state and in every snapshot (`DramaState.Agents[].LocationId`). A beat does **not** choose a location: `Storylet` has no location field (`Storylet.cs:72-89`); the scene is the initiator's current location, or the first bound agent's for a `World` beat (`DramaStepOrchestrator.cs:1404-1435`). So a beat cannot name an empty place — but (a) `move(agent, loc)` accepts any string with no existence or adjacency check (`CelEffects.cs:260-269`), (b) `move_to` teleports without adjacency (`:277-304`), and (c) prose names places freely and they are committed as unvalidated location arguments (W-2). `adjacent` and `privacy` are authored, validated and then unused by every decision (W-6, W-8). In 341 steps the cast has only ever occupied 7 of the 16 authored locations (living-room 942 agent-snapshots, guest-room 719, game-room 537; trailer-home/fire-pit/activity-area/trailer-other; party `hot-tub`/`garden`/`kitchen`/`hallway` never; campground `bathhouse`/`showers`/`beach`/`shed`/`hiking-shelter` never).
2. **Is the clock advanced as specified?** No. The advance is `scene + gap` (never tempo — correct per the design of record, W-15), but taken from the **previous** beat (W-4). `elapsed` for drift is correct: `elapsedHours = (clockEnd - clockStart)/60` and every `perHour` effect is scaled by it (`DramaStepOrchestrator.cs:320-329`, `DriftApplier.cs:76-135`, `:202-224`). History window = intersection of steps and hours ("smaller wins", `ViewBuilder.cs:315-327`).
3. **Envelope.** Expressed in fractions of the span and applied as a ceiling (`TimeframeProfile.cs:8-12`, `IntensityExecutor.cs:73-93`); party `0/0.125/0.5/0.8125/1` and campground `0/0.02/0.9/1` both authored that way. It permits only (lowers the ceiling, `:56`). But the rung is `min(band.Max, envelope)` — band plus clock only (W-6), with a latent breach upward (W-11).
4. **Is the timeframe a beat budget?** No — and this is now correct. `TempoBounds` carries no minutes (`TempoBounds.cs:28`), the advance is not drawn from a per-turn band, and 32 beats consumed 40 % of a night while 12 beats consumed 1 % of a fortnight. The timeframe's *positive* role ("time shifts and gaps") is nevertheless unrealised: no gap is authored and none is derived, so the span only bounds when the session is allowed to close (W-5), and with W-1 it may not even do that.
5. **Does the state record where each agent is?** Yes — except when the prose moves them (W-2), and except that the *scene* a beat was set in is not journalled (W-10).

---

## 4. CONFORMANT statements (do not re-audit)

| # | Statement | Citation |
|---|---|---|
| C1 | A story clock exists and the world advancer is pure + seeded | `WorldAdvancer.cs:48-196`, `WorldClock` |
| C2 | Timeframe profile carries start instant, span, end behaviour, envelope, history window | `TimeframeProfile.cs:20-25`; content `timeframe.the-party` (960, 19:00) and `timeframe.campground` (20160, 09:00) |
| C3 | Envelope is expressed as fractions of the span, not absolute minutes | `TimeframeProfile.cs:8-12`, `IntensityExecutor.cs:82-89` |
| C4 | Envelope can only lower the ceiling; it never commands | `IntensityExecutor.cs:55-65` |
| C5 | Operator ceiling and pin are honoured as caps | `IntensityExecutor.cs:56-65`; journal `0e20bdc6` settings `{floor:1,ceiling:5,pin:null}` |
| C6 | Storylet carries an absolute scene duration and a declared gap | `Storylet.cs:84-85`; e.g. `husband.check-in` 10-25, `ladder.1a` 15-40 |
| C7 | The advance never passes the timeline end (it clamps) | `WorldAdvancer.cs:180-184`; journal `b25e0717` 957→960 |
| C8 | `ClockStart`/`ClockEnd` are journalled per attempt, including failures | `DramaSteps.ClockStart/ClockEnd`; `0e20bdc6` step 18 has both a failed (338→361) and a committed (338→362) attempt |
| C9 | The only clock randomness is the `world.jitter` draw, journaled with stream/index/value/purpose | `WorldAdvancer.cs:176,229-239`; `PlanJson.draws` `{"streamName":"world.jitter","index":1,…,"purpose":"advance:2"}` |
| C10 | Drift is scaled by elapsed simulated hours, not by steps | `DramaStepOrchestrator.cs:320`, `DriftApplier.cs:202-224` |
| C11 | History window is the smaller of N steps and M simulated hours | `ViewBuilder.cs:291-338`; `0e20bdc6` history `{steps:12,hours:6}` |
| C12 | A 0-position step is a pure time skip that advances the clock once | `DramaStepOrchestrator.cs:639-645`; `d6cbaa86` step 12 |
| C13 | Presence is per agent in state and in the snapshot; `present`/`together`/`alone`/`sees` read it | `StateCommitter.cs:531-535`, `StateCelView.cs:218-244`, `CelFunctions.cs:94-161`; 104/144 storylets gate on `together()` |
| C14 | The scene location is always an occupied place (the initiator's, or the first bound agent's for `World`), and fails fast if nobody is on stage | `DramaStepOrchestrator.cs:1404-1435` |
| C15 | The prologue opens where the principals start (or at an authored opening place that must map to a setup location) | `Prologue.cs:128-163`; party setup has no `openingLocationId`, prologue renders in `guest-room` where both principals start |
| C16 | `World` storylets are recognised and keyed to story time; `world.clock.minute/hour/day` are readable read-only CEL paths | `WorldAdvancer.IsWorldInitiated/IsClockKeyed/ClockKeyedWorldStorylets` (`:97-134`), `CelEvaluator.cs:388,434-438`; 11 `world.*` storylets use `world.clock.minute` |
| C17 | Party timeframe is a single-day clock (19:00 → 11:00) with no per-agent schedules (S2 scope) | content `timeframe.the-party`; no schedule code exists |
| C18 | Locations come from the scenario and are re-projected from the scenario's linked assets at creation | `DramaLocationsProjector.Project` (`:52-172`), used by `DramaSessionOptions.razor` (asserted `DramaSessionCreationTests.cs:407`) |
| C19 | The place is more than an id: label + authored description + present cast are in the prompt | `DramaPromptBuilder.cs:516-564`; live prompt text for `guest-room` |
| C20 | The reader transcript shows a wall-clock label per step | `DramaTranscriptBuilder.cs:253` (`Day {n}, HH:MM`) |
| C21 | Intensity rung definitions carry scene/tone/focus/heat directives and use them in the render prompt | `IntensityRung` payload; `DramaPromptBuilder.cs:227-233` |
| C22 | Closing step does not advance the clock (epilogue) | `DramaStepOrchestrator.cs:271-275`; `f0d7ae05` step 6 99→99 |
| C23 | Weather is absent everywhere, so the "weather when configured" clause is vacuous rather than violated | `grep` over `content/drama/EngineSettings` and Drama code: no `weather` |

---

## 5. Operator questions (DESIGN GAPs)

**Q1 (adjacency — W-8).** What should `locations.adjacent` constrain?
(a) A move may only go to an adjacent place: validate `move`/`move_to` targets and list only adjacent places in the prompt (most localised fix; makes hallway/stairs meaningful).
(b) Nothing mechanical: keep adjacency as authoring prose only and delete the field (honest, one less half-wired config).
(c) Adjacency only governs line-of-sight/overhearing (pairs with §12.1 and the missing `SpatialViewResolver`).
*Consequence of (a):* off-room scenes become rarer and need a hallway beat; the current content never authors `move(agent, place)`, so it would need a few.

**Q2 (rung inputs — W-6).** Are privacy, arousal, the pair's intimacy history and affect required inputs to the rung, or was `band × envelope` the intent?
(a) Implement the formula with coefficients in the `EngineSettings`/`IntensityRung` catalog (matches §11.9; makes a 75-privacy room and high arousal actually permit more).
(b) Amend §11.9 to "rung = the storylet's band, ceilinged by the envelope" and let content own escalation (cheaper; removes a promise the engine does not keep).
*Either way W-11 must be decided with it:* may a storylet's band.Min override the envelope or the operator's ceiling (currently it does)?

**Q3 (world salience — W-7).** How does a clock-keyed world event ever win against a character beat?
(a) Make `WorldIntentionStrength` a catalog value (I-02) and set it in the same range as character intentions.
(b) Force-draw a World storylet whose clock condition is newly satisfied (a scheduled event rather than a competing candidate).
(c) Keep it a draw but author their `interest` far higher.
*Consequence:* without one of these, the party's events, the hot tub, bedtime and the morning never happen; with (b), the world regains the power to interrupt, which is the point of §11.15.

**Q4 (long spans — W-5).** How should a day/week/month actually elapse?
(a) Authors declare `gap` per storylet (already modelled; needs content and a gap-aware agenda).
(b) The director derives a gap from the remaining span and the expected beat budget (one code path, no authoring, but the engine, not the writer, decides "the next morning").
(c) Montage steps (S5) carry the shifts; `gap` stays 0.
*Consequence:* (a) is predictable and content-true but only works if the pack is rewritten; (b) makes the campground reachable immediately but may insert time where the scene wanted continuity.

**Q5 (completion with no basin — W-1).** What closes a story whose arc never landed in a basin?
(a) Use the existing `closing.<recognizer>.unnamed` (fix `BasinKeys` to emit `<recognizer>:unnamed` when the instance has no basin) — content already exists for it.
(b) Close on the nearest basin (needs a distance per basin — currently basins are predicates only).
(c) Offer `extend` instead of closing (folds into Q6).
*Consequence of (a):* every session can end; the ending is "unnamed", which may read as an anticlimax — (b) or (c) are the quality options.

**Q6 (extend — W-13).** Should `EndBehavior.OfferExtend` do anything now, or is it S5 as §16 says?
(a) Implement the operator extend action now (the enum and content already say so; `f0d7ae05`'s closing shows the session machinery supports it).
(b) Remove `OfferExtend` from the seeded campground content until S5, so a 14-day story does not silently behave as `Close`.

**Q7 (silent world beats — W-3).** When a `World` beat has no rendering role, should it be silent?
(a) Give it a summary render (S5's "off-screen storylets with summary rendering") so the arrival/party event reaches the page.
(b) Forbid presence effects in a zero-position beat, so a silent skip can never move anyone.
(c) Require at least one rendering role on any storylet that changes presence.
*Consequence:* (a) is the design's answer but is S5 work; (b)/(c) are one-line guards that eliminate invisible teleports today.

---

## 6. Notes on method and limits

- Every finding above has both a spec citation and a code or journal citation. Where the spec is silent (adjacency's runtime role, the rung formula's exact intent, completion with no basin, the world's draw share) the verdict is DESIGN GAP and the question is in §5, not a fabricated "gap".
- Journal facts used: `DramaSteps.PlanJson` (storylet, rung, clock, draws, bindings), `DramaSteps.DeltasJson` (`moves`), `DramaStateSnapshots.StateJson` (`clock`, `agents[].locationId`, `arcs`, `completion`), `DramaFacts` (`moved`/`arrived`/`left` evidence), `DramaLlmCalls.RequestJson` (retained prompts), `DramaSessions.PinnedCatalogJson`/`SettingsJson`.
- Both current sessions are early (32 and 13 steps) and both are the party; the only long-span evidence is `d6cbaa86` (13 steps). The campground storylets were never played beyond that, so W-5's long-span claim rests on the authored gaps (0-0 in 144/144) plus that one session, not on a completed fortnight.
- `f0d7ae05` completed at clock 99 by a build that closed on a basin; it is cited only to show the *previous* behaviour and should not be read as current conformance.
- Not reviewed here (out of area or out of S2 scope): §17 boundaries, §18 editors, §20 persistence, §21 inspector, S5 world objects/schedules/off-screen/montage. `WorldObject`, `Schedule` and `OffScreen` appear nowhere in the Drama code, which is consistent with S5 being unstarted rather than with a gap in S2.
