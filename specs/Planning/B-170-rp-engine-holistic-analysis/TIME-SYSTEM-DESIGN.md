# TIME SYSTEM — BREAKOUT DESIGN

**Status:** Phase A built (2026-11-26, §12); §11 ruled 2026-12-01; Phases B–E are design. **Re-stamped
2026-12-21 against the code:** the `time-jump` fact landed early via **D-302 (2026-12-10)** — §4.2 and §9
Phase B updated accordingly; `time-passed` still does not exist. The deferred-appointment declared skip
(**D-298, 2026-12-09**) is a third skip source beyond the night skip and the arena montage. **Owner:** this document owns *clock and duration
mechanics*; the occasions/timetable (slots, activities, chooser) stays in `TIME-AND-OCCASIONS-DESIGN.md`.
**Problem item:** D-006 (P0) — the DRAMA-BACKLOG time item, not the DECISIONS.md D-006 ("Appetite is the
genesis attraction"); the two D-### namespaces are separate. **Related:** D-075 (repeated beat / pacing), D-064 (drift uses elapsed hours),
D-053 (late-night and breakfast slots), D-052 (the night's horizon).

---

## 1. The measured problem

Session `a0be8977`, its first nine beats (eleven were committed by the time of the probe):

| beat | tempo (as journaled) | clock advance | what the page staged |
|---|---|---|---|
| 1 prologue | `tempo.prologue` | 17 min | arrive in the hall, a conversation about the night |
| 2 | `tempo.steady` | 11 | walk into the party, greetings |
| 3 | `tempo.linger` | 13 | one question across a table |
| 4 | `tempo.steady` | 14 | a leading question, an answer |
| 5 | `tempo.steady` | 13 | a glass handed over, the husband drifts off |
| 6 | `tempo.steady` | **36** | the husband holds a towel and talks about a lid |
| 7 | `tempo.steady` | 20 | she touches his chest; the husband calls from the tub |
| 8 | `tempo.steady` | 17 | a drink poured, a near-miss, a kiss at her throat |
| 9 | `tempo.steady` | **34** | the husband leaves; a kiss; *"not here"* |

**175 minutes for a story that reads as about an hour.** The rate is erratic (11 → 36 → 17 → 34) and nothing on
the page explains any single jump. Two consecutive beats (8 and 9) staged the same few minutes while the clock
told the reader half an hour had passed.

**The cause is structural — but not the one this document first named.** When this design was first written it said the
advance came from `tempo.*`'s `MinuteRange`. That is no longer true, and it was already false when the measured night played:

- `TempoBounds` (Catalog/Payloads/TempoBounds.cs) carries **no minutes at all** — only `Mode` and `WordTarget`. Its own doc
  comment records why: "It used to, and `WorldAdvancer` drew the story clock's advance from that band on every step."
  `WorldAdvancer.Advance(clock, tempoId, MinuteRange scene, MinuteRange gap, …)` takes the band from its **caller**, and
  `AdvanceMinutes` is a uniform draw inside `scene + gap`. `TempoId` is passed for the journal and the config error only.
- The orchestrator supplies that band from **the beat that just played**: `ResolveAdvanceDuration` walks back to the last
  committed step, reads its `storyletId`, and uses that storylet's authored `duration` + `gap`
  (`DramaStepOrchestrator.ResolveAdvanceDuration`). The clock must move before selection, because a `world` storylet's
  `preconditions` read `world.clock.*` — so the advance the plan records is always the **previous** beat's duration. This
  is also why the plan carries no `duration` field: there is nothing to look up at that point in the step.
- Therefore the band is **per storylet**, not per tempo, and the spread is explained by the content's authored ranges
  (every advance of the same night, with the band quoted where it was read):

  | beat | advance | the band it was drawn from (previous beat's storylet) |
  |---|---|---|
  | 2 | 11 min | `drama.prologue` |
  | 3 | 13 | `world.join-the-party` |
  | 4 | 14 | `fling.approach` |
  | 5 | 13 | `om.leading-question` (10–25) |
  | 6 | **36** | `ladder.1a` (15–40) |
  | 7 | 20 | `world.movement.stays-in-conversation` (10–20) |
  | 8 | 17 | `wife.keep-distance.witnessed` |
  | 9 | **34** | `ladder.1b` |
  | 10 | 25 | `ladder.1c` |
  | 11 | 10 | `world.movement.wife-garden` |

- A **second, worse** divergence: `HeadlessSimulator` passes a hard-coded `new MinuteRange(10, 30)` on every beat, so a
  headless night's clock is not the live night's clock. Every analysis run that measured pacing or drift against a headless
  night measured a different timeline from the one a player sees.

So the diagnosis survives and sharpens: **the elapsed time is a draw from a band nobody read from the page, and the band
is authored per card rather than derived from what the moment is.** Tempo was never the culprit in the current code; the
storylet's `duration` range is. `min`/`max` of 15–40 for "pre-touch tension" is the same defect as an 11–36 minute tempo
band, one layer down.


---

## 2. Principles

1. **Time is what the scene says it is.** A beat's elapsed time is a property of the rendered moment, not of a tempo
   table. The storylet's own band may bound it; neither the band nor the tempo may choose it.
2. **One source of truth.** Exactly one component computes elapsed time and writes `clockStart..clockEnd`. No
   other path (tempo advance, relocations, narrators, drift) may move the clock.
3. **Every jump is visible.** A reader must be able to say how long a beat took from the page. A beat that spans
   more than its band must say so on the page (`time-jump` fact + prose cue), never silently.
4. **Monotonic and bounded.** The clock never goes backwards; a beat never spans more than its kind's maximum; a
   night never exceeds its span without a declared skip.
5. **Time is recorded, not reconstructed.** Elapsed, its source and its cue go in the journal, so replay and the
   transcript agree.
6. **The horizon matters more than the number.** The night has a shape (arrive → party → late → overnight →
   breakfast). Being an hour adrift across nine beats breaks the shape even if every individual beat is plausible.

*How other systems handle story time, and why no LLM-RP frontend is a usable model here: see the Prior art section at
the end of this document.*

---

## 3. The model

### 3.1 Tiers (aligned with `TIME-AND-OCCASIONS-DESIGN.md` §3.1)

| tier | unit | who owns it | examples |
|---|---|---|---|
| **beat** | minutes | the render's time cue | a question at the table: 1–5 min |
| **scene** | minutes to an hour | the sum of its beats + one movement gap | the garden conversation: 20–40 min |
| **occasion** | hours | the timetable (activities, slots) | drinks 19:00–21:00, cards 21:30–01:00 |
| **chapter / day** | hours to a day | `DayCycle` (bedtime, opening) | the night passes; breakfast opens |
| **span** | the whole night | `TimeframeProfile` | 19:00 → 09:00 |

### 3.2 Beat elapsed — the rule

The clock is advanced at the START of step *N+1*, from the beat that just played (step *N*), so the record and the cue
belong to *N* and the minutes land on *N+1*:

```
elapsed(step N+1) = clamp(
    cueMinutes(close of step N)        // the page's own statement about the transition
    ?? bandMidpoint(band of step N)    // no cue: the band midpoint, source = midpoint
    , bandMin(step N)
    , bandMax(step N))
```

- **Cue first.** The close render of step *N* ends with a time statement (*"a minute later"*, *"a while"*, *"half an
  hour"*, *"by the time the ice had melted"*, *"when the music changed"*). The extractor normalises it to minutes.
- **No cue → midpoint**, recorded as `source: midpoint`. Never a random draw.
- **Clamp to the band.** A cue of "two hours" inside a moment is clamped and recorded as `clamped`.
- **Rounding**: to the nearest minute; scenes may use 5-minute rounding at the display layer only.
- **The band is the played storylet's `duration` + `gap`.** It is already the advance's own input; what changes in Phase C
  is the *narrowing of the authored ranges*, not a new table of tempo bands.
- **Speed law (§11, ruled 2026-12-01) — the formula above is the Scene row only.** The full rule switches on the
  storylet's declared `TempoMode`: **Scene** → the cue/midpoint formula above; **Summary** → an authored span;
  **Ellipsis** → 0 plus a declared skip; **Pause** → 0. Phase B must implement the mode switch, not just the
  Scene row. (Not yet built: no `TempoMode` band logic exists in `PayloadSchemaValidator` or the orchestrator.)

### 3.3 Bands (proposal — to be calibrated against real nights)

The band a beat's elapsed is clamped to is its storylet's own authored `duration` + `gap`. Today those ranges are wide
enough to hide the problem (`ladder.1a` 15–40, `om.leading-question` 10–25, `world.movement.stays-in-conversation`
10–20). The proposal is to author them by what the beat is, not by how fast its prose reads:

| beat kind | authored `duration` band | notes |
|---|---|---|
| in-scene moment (same place, no movement) | **1–8 min** | a conversation, a display, a kiss |
| scene change / relocation | **8–25 min** | includes the walk and the settling |
| montage (passed activity) | **20–90 min** | the chooser's declared window; not a beat's `duration` |
| sleep / night skip | **300–480 min** | `DayCycle` owns it; not a beat |
| prologue | **10–30 min** | arrival and the first exchange |

`tempo.*` no longer selects anything about minutes (it selects prose mode and word target). A relocation's larger band is
carried by the storylet's own `duration`, not by `tempo.steady` vs `tempo.linger`; the `linger`/`steady` distinction is a
prose-speed one and must stop being read as a time hint.

**Ruled 2026-12-01 (§11): the band legality is per speed, not per kind.** The storylet's declared tempo mode selects its
legal band — Scene → the in-scene row above; Summary → an authored span; Ellipsis → 0 plus a declared skip; Pause → 0 —
enforced by `PayloadSchemaValidator` at pack load, naming the storylet on a disagreement. The kind rows in this table
(relocation, prologue) are authoring advice for choosing a mode and a `gap`; the engine reads only the storylet's own
band and the close's cue.


### 3.4 Scene arithmetic

- A scene's clock = its first beat's `clockStart` to its last beat's `clockEnd`.
- A **movement/relocation** beat gets the scene-change band **and** carries the walk in the prose (already a
  contract clause).
- A scene that repeats the same place and pair (D-075) should *not* be allowed to accumulate an hour: if two
  consecutive beats share place and cast, the second's band is the **in-scene** band regardless of tempo.

---

## 4. Data

### 4.1 Plan + step (journal)

```
StepPlan.Time: BeatTime                       // NEW (Phase A, built)
  elapsedMinutes   int                        // clockEnd - clockStart of that beat, recorded at commit
  bandMin, bandMax int                        // the band the advance was drawn inside (the played storylet's duration+gap)
  source           draw|prose|midpoint|clamped|skip|montage|none
  cue              string?                    // the phrase the prose used ("a minute later"), null until Phase B
  skipMinutes      int                        // a declared night passage folded into the elapsed (0 for an ordinary beat)

DramaSteps.clockStart, clockEnd                // existing, and the source of truth for elapsed
```

**Why the plan and not three new columns.** The plan is the journal's record of every decision the beat made, and "how long
this took, chosen inside this band" is one of them. `clockEnd - clockStart` already gives the minutes, so a column for
`elapsedMinutes` would be a second copy that can drift; the columns that would need a migration are the two that carry the
*reason* (`durationSource`, `timeCue`), and both are decision data the plan already holds. If a later query needs the source
in SQL, add one column then — not three now (YAGNI, and Phase A must be a small, safe PR).

### 4.2 Facts

| fact | when | args |
|---|---|---|
| `time-passed` | every beat | `minutes`, `source`, `cue?` |
| `time-jump` | elapsed beyond band, or a place change with a large gap | `minutes`, `band`, `reason` |
| `scene-open` / `scene-close` | existing | plus the scene's start/end clock |

*Phase A does not write these facts yet:* a fact is state (it enters the CEL, the reconciler and the state hash), while
Phase A must change no behaviour. The plan record is the read-only half; the facts land with the cue in Phase B.

**Re-stamped 2026-12-21:** `time-jump` **landed early via D-302 (2026-12-10)** — `Domain/RolePlay/Drama/Journal/TimeJump.cs`
(`FactType = "time-jump"`) and the orchestrator folds it at commit (`DramaStepOrchestrator.cs` ~6977): a declared
skip/montage/clamp, or an over-band draw, commits the fact so the state records the passage the page states.
`time-passed` still does not exist anywhere in code and remains a Phase B item.


### 4.3 Session

`HeadClock` already exists via the last step; add nothing. The **time ledger** is derived: sum of
`elapsedMinutes` per beat, printed by the night report. *Built in Phase A:* `DramaNightView.TimeLedgerLine`
("89 min over 3 beats; fastest 14, slowest 58") plus a per-beat `NightTimeView`, rendered on the session card and each
beat's block.

---

## 5. Inference from prose

1. **Lexicon** (extended, not exhaustive): *a moment, a minute, a few minutes, a while, ten minutes, quarter of an
   hour, half an hour, an hour, by the time …, later, afterwards, when the music changed, before the ice melted,
   not long*.
2. **Normalisation**: phrase → minutes; ranges → midpoint; "not long" → band minimum; "a while" → band midpoint.
3. **Ambiguity**: if two cues conflict, prefer the latest in the close; record both in `timeCue`.
4. **Silence is not a cue.** No cue → `source: midpoint`, the band midpoint. The extractor must not invent one.
5. **The cue belongs to the close**, not the scene, because the close is where the transition is narrated.

---

## 6. Integration points

| place | change |
|---|---|
| `World/WorldAdvancer.cs` (`Advance`) | **no longer draws a random minute**; receives the decided `elapsed` and applies it (still owns the roll-over and the day boundary) |
| `DramaStepOrchestrator` (~445–530) | decides the band (the played storylet's `duration` + `gap`, via `ResolveAdvanceDuration`), reads the previous beat's close cue, passes `elapsed` to the advancer. **Phase A built:** records `plan.Time`; Phase B swaps the draw for the cue/midpoint |
| `Headless/HeadlessSimulator` (~297) | **the fixed `new MinuteRange(10, 30)` must become the played storylet's duration**, or a headless night's clock keeps diverging from a live one; Phase A journals the divergence per beat. *(Re-stamped 2026-12-21: still hard-coded at line 297; the headless run also has NO arena chooser/montage — grep finds no `ArenaChooser`/`ArenaMontage` reference in `HeadlessSimulator.cs`, so a headless night's clock diverges from a live one by more than the band.)* |
| `ContractBuilder` / scene brief | the frame's *"The window: minutes, not an hour"* line is replaced by the band, stated plainly (*"this beat is a minute or two"*) |
| `DriftApplier` call (`elapsedHours`) | now genuinely small (1–8 min); **the per-hour drift magnitudes must be rescaled** or the night's drift disappears (D-064 part 3) |
| `DayCycle` / `NightSkipMinutes` | unchanged; sleep is a declared skip with its own band. *(Built 2026-11-23, STEP 10 — see `TIME-AND-OCCASIONS-DESIGN.md` §7 T3.)* |
| `CompletionCheck` / span end | unchanged, but the horizon now arrives when the story says. *(Built: the horizon is the opening of the `closing`-tagged activity — the Party's breakfast, minute 720 — via `CompletionCheck.HorizonMinuteOf`, D-052.)* |
| `ArenaChooser` / activity windows | unchanged; they read the clock, which is now honest. *(Built 2026-11-23, STEP 11 — see `TIME-AND-OCCASIONS-DESIGN.md` §3.4–§3.6.)* |
| `Journal`/night report (`DramaNightView`) | **Phase A built:** `elapsedMinutes` + source per beat, and the night total |


---

## 7. Interactions and risks

1. **Drift is per hour and the hour just shrank by ~3×.** If the clock moves 1–8 min per beat instead of 13–36,
   every `drift.*.perHour` effect becomes 3–10× weaker. **The drift magnitudes must be recalibrated in the same
   change**, or the D-064 erosion work silently reverts.
2. **The horizon moves.** With honest time, a nine-beat night ends around 20:00–20:30, far from breakfast. That is
   the correct behaviour, and it means the night needs *more beats* or *larger declared gaps* (a montage, a passed
   activity) to reach 02:00. The late-night/breakfast slots (D-053) depend on this.
3. **Theme dud deadlines are in beats, not minutes** — unaffected, but their *feel* changes (4 beats is now 20
   minutes instead of an hour).
4. **Replay.** Old journaled steps keep their clocks; new logic must not rewrite them (D-034's close/Replay path).
   `DRAMA-JRN-001` requires replay to reproduce exactly what was journaled.
5. **Pack data.** The `MinuteRange` on storylets stays; its *ranges* must narrow (Phase C). Nothing about tempos is a band
   today, so there is no tempo range to narrow and no new payload kind is needed.
6. **The extractor now has a second job** (the cue). It must be a *cheap* addition — one field on the existing
   close extraction — not a new model call.
7. **The headless run is a second clock.** `HeadlessSimulator` hard-codes a 10–30 minute band, so nights measured headless
   are not nights played live. Any acceptance stated as "a real night" must say which of the two it means, and the two
   must agree before Phase E can be judged.


---

## 8. Tests

| level | test |
|---|---|
| unit | cue → minutes for ~20 phrases; clamps; band selection per storylet duration band |
| unit | `WorldAdvancer` with a given elapsed applies it exactly and rolls the day at the end |
| orchestrator | a scripted close with *"half an hour later"* produces `elapsed=30`, source `prose` |
| orchestrator | a close with no cue produces the band midpoint, source `midpoint` |
| orchestrator | two consecutive same-place/same-pair beats use the in-scene band (D-075) |
| real night | nine beats that stage an hour last 45–75 min; per-beat elapsed matches the prose cues |
| regression | activity windows still open/close at the right minutes; drift still moves arousal by a measurable amount across a night |

**Built in Phase A:**
`DramaStepOrchestratorTests.PlayStep_CommittedStep_AdvancesHeadAndJournalsOneStep` reads the committed plan and asserts
`time.elapsedMinutes == clockEnd - clockStart`, `source == "Draw"`, a real band (`min <= max`), `skipMinutes == 0` and a
null `cue`. `DramaNightViewTests.Builder_JournalsEachBeatElapsedAndTheNightTimeLedger` pins the ledger
(89 min over 3 beats, fastest 14, slowest 58), the per-beat line (`+17 min (draw 15-40)`), and the "unrecorded source"
reading for a plan written before the record existed; the two render tests pin `data-time-ledger` and `data-beat-time`.


---

## 9. Migration and rollout

1. **Phase A — record first. BUILT (2026-11-26).** The plan carries `BeatTime` (elapsed, band, source, cue, skip) on
   every beat, the two simulators both write it, and the night board prints a per-beat time line and the night ledger.
   The advance itself is unchanged: still the uniform draw inside the played storylet's `duration` + `gap`. No migration
   and no fact: the change is pure data. *(Landed as one small change; see §12.)*
2. **Phase B — infer from the cue.** The close extractor reads the cue; the beat uses it when present, midpoint
   otherwise, clamped to the storylet's band; the source becomes `prose` / `midpoint` / `clamped`. Add the
   `time-passed` fact here, where its behaviour is wanted. *(The core change.)* **Re-stamped 2026-12-21:**
   `time-jump` already landed via D-302 (2026-12-10) — Phase B adds only `time-passed` and the cue/midpoint
   elapsed; the mode switch of §11 (Scene/Summary/Ellipsis/Pause) is part of this phase.
3. **Phase C — bands.** Narrow the storylet `duration` ranges to §3.3 **under the ruled speed law** (§11: mode →
   legal band, `PayloadSchemaValidator`-enforced at pack load; the kind rows are advice) and stop the random draw
   (§11: cue or midpoint, never a draw). Make `HeadlessSimulator` use **the same band-resolution function** as the
   orchestrator — extract the "band of the played beat" read into Domain so the two clocks agree by construction,
   not by copy — and pin the `gap` semantics first (authored `gap` is 0–0 across the pack today, and the
   `MinuteRange` doc says "before it" while the orchestrator spends it on the advance *after* the carrying beat).
4. **Phase D — drift rescale.** Re-calibrate `drift.*.perHour` to the new elapsed sizes, with a test that a night's
   erosion still lands in its target range. *Measure before rescaling:* drift applies per step over `elapsedHours`
   and declared skips already carry it ("a night's sleep is a night of drift"), so if D-064's targets were night
   totals the perHour rate only breaks if the night's fiction span changed — the first post-C+E ledger says whether
   a rescale is needed at all.
5. **Phase E — horizon.** Verify the night reaches 02:00/breakfast with the intended number of beats and montages;
   adjust the timetable, not the clock. The two-clocks split is policy: fiction time (the ledger) records what the
   prose said; schedule time (slots, activities, the chooser) owns the horizon — and because C's validator outlaws
   band inflation, the horizon pressure lands on the timetable where it belongs. C and E are one measured window: at
   honest Scene costs a beats-only night cannot reach `world.clock.minute >= 480` (the world beats gate at
   360/480/600/780).

Each phase ships with a real night and a printed time ledger. Do not start D (or any content that depends on time)
before B and C land.

---

## 10. Acceptance

1. For every beat, a reader can say how long it took **from the prose alone**, and the journal matches within its
   band.
2. A nine-beat night that stages an hour lasts an hour (45–75 min).
3. No beat advances past its band without a `time-jump` fact and a visible cue.
4. Time never goes backwards, and the night reaches its horizon at a plausible hour.
5. Drift still moves state the way D-064 calibrated it after the rescale.

---

## 11. Decisions for the operator — RULED 2026-12-01

**The band rule (Phase C's law, subsuming the §3.3 kind table).** The four `TempoMode` speeds are law: a storylet's
declared tempo mode selects its legal `duration` band — Scene → the in-scene moment band; Summary → an authored span;
Ellipsis → 0 plus a declared skip; Pause → 0 — and `PayloadSchemaValidator` refuses a pack whose storylet band
disagrees with its declared mode, naming the storylet. The §3.3 kind rows (relocation, prologue) demote to authoring
advice. The shipped pack already half-follows this — `tempo.push` (Summary) carries 10–20 on the four world
transitions, while every wide band in `a0be8977` sits on a Scene tempo (`ladder.1a/1b/1c` 15–40, `om.leading-question`
10–25, `world.movement.*` 10–20) — so the validator turns the measured defect into a pack-load error.

1. **Beat 1 (prologue) length** — 10–30 min, or tied to the scene's own content? **Ruled: tied to content.** The
   prologue declares its true speed like any storylet — Summary if its render compresses the arrival, a narrow Scene
   band if it plays the moment out — and no engine row or special case exists.
2. **Is a random minute inside a band ever acceptable** (for texture), or should elapsed always be either a cue or
   the midpoint? **Ruled: never, once B lands.** Elapsed is a cue or the band midpoint, per speed; Ellipsis and
   Pause are exact by construction; the uniform draw ends with C. Rate distributions (CK2-style MTTH) belong to
   event scheduling, never to beat elapsed.
3. **Should the player be able to say "time skip"** — a UI action to advance an hour with a one-line montage?
   **Ruled: yes, after C.** A third declared-skip source with the player as the declarer — journaled (a `TimeSource`
   alongside `skip`/`montage`), rendered as a one-line montage, applied through the same advancer path, clamped
   only by the timeline end. Before C it would confound every pacing measurement.
4. **Rounding for display** — exact minutes, or "about a minute", "about ten minutes"? **Ruled: exact minutes
   everywhere for now** — ledger, journal and badge. Any later humanization is a deterministic phrase table on the
   badge only, never the journal.

---

## 12. Phase A — what landed (2026-11-26)

| item | where |
|---|---|
| `TimeSource` (`none/draw/prose/midpoint/clamped/skip/montage`) and `BeatTime` (elapsed, band, source, cue, skip, `Describe`) | `Domain/RolePlay/Drama/World/BeatTime.cs` |
| `StepPlan.Time` — the record, journaled with the plan | `Domain/RolePlay/Drama/Director/PlanRecords.cs` |
| Orchestrator records the band it advanced inside, the source (`draw`, `skip` for the night between days, `montage`, `none` for a closing) and the elapsed | `Web/…/DramaStepOrchestrator.cs` (~452, ~596, ~1088) |
| Headless run records the same record, including its fixed 10–30 band — the divergence is now on every plan | `Domain/RolePlay/Drama/Headless/HeadlessSimulator.cs` (the step loop, the plan) |
| Night board: `NightTimeView` per beat, `TotalMinutes`/`FastestMinutes`/`SlowestMinutes`, `TimeLedgerLine` | `Web/…/Journal/DramaNightView.cs` |
| Rendered as `data-time-ledger` on the session card and `data-beat-time` on each beat's block | `Components/Shared/Drama/DramaNightPanel.razor`, `DramaBeatBlock.razor` |

**Behaviour:** unchanged. The draw, the clock, drift and the state hash are exactly as before; only the plan carries one
more nested object. A journal written before this record reads `Time == null` and the page says "unrecorded source"
rather than inventing one.

**What Phase A deliberately did not do** (and why):
- **No `DramaSteps` columns.** `clockEnd - clockStart` already is the elapsed; the two columns that would carry the
  reasoning (`durationSource`, `timeCue`) are plan data. A migration buys nothing until something queries the source in
  SQL.
- **No `time-passed`/`time-jump` facts.** Facts are state: they enter the CEL, the reconciler and the state hash. A
  "record only, zero behaviour change" phase cannot write them; they belong with the cue in Phase B.
  *(Re-stamped 2026-12-21: `time-jump` subsequently landed via D-302 (2026-12-10); `time-passed` remains open.)*
- **No change to `HeadlessSimulator`'s fixed band.** Fixing it changes headless nights, so it is a Phase C change with
  its own night — but the record now makes the divergence visible instead of silent. *(Still true as of
  2026-12-21: `HeadlessSimulator.cs` ~297 still passes `new MinuteRange(10, 30)`.)*


## D-466 (2026-12-19) - the world/timetable in the post-encounter window

*(Decision-log entry about the ADJACENT post-encounter world window, not about this document's clock mechanics —
the behaviours it describes are landed engine behaviour.)*

The timetable/activity systems are unchanged and remain the generic source: the post-encounter `WorldWindow` reads a generic `scene-beat`/activity/gather fact (and **D-479**'s `thread-start social` couple-time), not a card table or game room; the phase reserves a world/ambient beat until that window. `SceneThread.PostEncounterWorldCap = 1m`; the other man is away through the Settling and World stages and returns after the realization (**D-478** supersedes D-466's return-at-the-World). **D-482:** the window is PER ENCOUNTER (the world/window facts and the `got-away` exit are scoped to the latest return). Eight generic world/ambient events were added across ambient time/light/weather, arrivals/departures, background social activity, regular-life/household and interruptions/opportunities; no scenario-specific engine branch. The Party's cards activity is content, not an engine requirement. No seed/publish/restart; pack 1.9.163; run 5 `d1b959b3` is the per-encounter evidence. Open questions in D-466.

---

## Prior art — how other systems handle story time (2026-12-21)

Researched after the design was challenged ("what does SillyTavern do?"). External claims cite the source read; claims
about this engine are tagged [code].

### SillyTavern: no story clock at all

SillyTavern paces in **messages** and separately exposes the **real** wall clock; nothing records in-fiction time
([macros](https://docs.sillytavern.app/usage/core-concepts/macros/), [World Info](https://docs.sillytavern.app/usage/core-concepts/worldinfo/)):

- `{{time}}`, `{{date}}`, `{{isotime}}`, `{{weekday}}`, `{{idleDuration}}` inject the player's local clock, not the
  fiction's — a night scene played at noon is told it is noon unless the card overrides it.
- World Info Timed Effects (Sticky / Cooldown / Delay) "are measured in messages (not pairs of messages/exchanges), with
  0 meaning there is no effect." The clock is the message index.
- Entry Probability is a per-scan chance; there is no per-minute rate.
- No state records elapsed time, so "an hour later" in one paragraph and "still early" in the next cannot be reconciled.

The newer frontends in that lineage are the same: Marinara's lorebook timing counts messages (Sticky / Cooldown / Delay)
and activations (Ephemeral) ([docs](https://github.com/Pasta-Devs/Marinara-Engine/blob/main/docs/lorebooks/entries.md)).

The ecosystem's clock is an extension: seasons/days/years, a four-state time of day, and "**configurable minutes passed
per action**" plus a manual `advanceTime(60)` ([SillyTavern RPG extension](https://github.com/cryhell/Rpg-extension)).
That is a fixed cost per turn — the same arbitrary number with less variance, and unable to reach a 02:00 horizon.

### The other families

| system | time unit | who decides duration | pattern |
|---|---|---|---|
| SillyTavern / Marinara | message | nobody — the prose | no clock: paces *content*, not time |
| ST RPG extension | action | fixed minutes per action | a visible clock, cheaply |
| [Generative Agents](https://arxiv.org/abs/2304.03442) | simulated minute | a generated plan, split into hour chunks then minute chunks | the clock is the substrate |
| [Versu](https://www.cs.uky.edu/~sgware/reading/papers/evans2014versu.pdf) | simulation tick | the practice being played carries the duration | a "beat" is a practice, not a card |
| [Crusader Kings II](https://ck2.paradoxwikis.com/Event_modding) | game day | mean-time-to-happen — a distribution ("90 days" = 50% chance) | duration as an event *rate*, never a scene's length |
| Inform 7 | turn | one minute per turn; work durations configurable | the simplest consistent clock |
| [StoryNexus / Fallen London](https://www.failbettergames.com/news/upcoming) | real hours | timers ("a living story … runs on a timer") | content delivery separated from fiction time |
| narratology ([Genette](https://refubium.fu-berlin.de/bitstream/handle/fub188/48701/503-DemskeBloom-2025.pdf?sequence=1)) | a relation, not a number | the discourse's *speed* vs story time | the principled version of "how long did that take" |

Caveat: the Versu paper could not be read directly (the PDF host refused); that row rests on secondary descriptions.
The SillyTavern and Marinara claims are from their own docs.

### What that means here

1. **SillyTavern's lack of a clock is why it has no time bugs — and no time consequences either.** This engine claims
   minutes: facts carry `ClockMinute` ([code] `DramaFactRecord`), drift is applied per elapsed hour ([code]
   `DriftApplier.Apply(elapsedHours, …)`), completion reads the clock ([code] `CompletionCheck`). The claim has to be
   true or removed; choosing "no clock" would mean dropping drift-over-time and the night's shape, not just fixing a bug.
2. **Where a clock exists in games, it is either the substrate or an event rate.** Generative Agents, Versu, Inform and
   CK2's day ticks schedule against the clock; CK2's MTTH is a distribution for *when an event fires*, never for how long
   a scene took. This supports §11's ruling: rate distributions belong to event scheduling, never to beat elapsed.
3. **The four-speed law is Genette's narrative-duration typology.** Scene (story time ≈ discourse time), Summary
   (compressed), Ellipsis (story passes, discourse skips), Pause (discourse continues, story stops) — and `TempoMode`
   already carries exactly those four values ([code] `TempoBounds.cs`). §11 (mode → legal band) is that rule; §3.3's kind
   rows are authoring advice. The random draw was a *summary* behaviour applied to a *scene*.
4. **Two clocks are normal.** Failbetter separates a real-time timer (content delivery) from fictional time (qualities):
   §9 Phase E's split is the same — fiction time is the ledger, schedule time is the slots/activities/chooser that own
   the horizon.

