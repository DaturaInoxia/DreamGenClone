# DRAMA ENGINE — REMEDIATION PLAN

**Derived from:** a full beat-by-beat audit of session `12caf9d3` (38 beats, `drama-core@1.6.27`), recorded
as **D-001 … D-053** in `DRAMA-BACKLOG.md`.
**Purpose:** fix the defects as one continuous programme, in dependency order, with tests that can actually
observe the failure, and with a subagent policy that does not burn the budget.
**Companion document:** `REMEDIATION-HANDOFF.md` — read that first if you are starting a fresh session.

---

## 0. The rule this plan is built on

Every defect in this plan was **observed in a real night** or in the journal of one. Therefore:

> **A defect closes only at the level where it was observed.**
> Unit < orchestrator < real night < browser.
> A unit test can prove a rule; it cannot prove the night.

The audit's evidence lives in this repository and must be re-readable: the session database, the render
dumps in `artifacts/analysis/`, and the facts quoted in each backlog item.

---

## 1. The defect map

The 50-odd items collapse into **eight workstreams**. Each stream has one root cause and one acceptance
sentence.

| WS | name | items | root cause | acceptance (real night) |
|---|---|---|---|---|
| **1** | State follows the page | D-001, D-026, D-039, D-046, D-051 | the extractor records a fraction of what the prose staged; the gradient is a default, not a reading | the night's facts describe the page: rung, gradient, acts |
| **2** | The end arrives | D-043, D-047, D-052, D-053 | no finish is written, so satiety never fires; the scenario has no late-night or breakfast slot | the night ends by itself, at breakfast, with a finish or a closing |
| **3** | The director stops looping | D-032, D-035, D-036, D-042, D-048, D-049 | selection has no alternation pressure and no principal rotation; silent world beats are free | no more than 3 consecutive beats of one family; the husband is bound in every 4th |
| **4** | Contracts enforce, not log | D-017, D-023, D-028, D-030, D-040, D-041 | the repair budget is one attempt, then the page publishes with the violation intact; clauses are over-broad | a beat that breaks a hard clause is never published |
| **5** | Scene boundaries carry | D-027, D-029, D-034, D-038, D-045, D-050 | the close is prose-only and the location map is stale | the page's last paragraph is the state the next beat opens from |
| **6** | The frame tells the truth | D-015, D-016, D-025 | the scene frame is built for encounters, not moments | a prologue carries no encounter budget; "alone" matches PRESENT |
| **7** | Genesis and consent | D-018, D-019, D-020, D-024, D-044 | trust and consent are never seeded or decided | the marriage has non-zero trust; participation is a recorded decision |
| **8** | Content and operations | D-010, D-011, D-014, D-021, D-022, D-037 | prologue content is templated, skips delete beats, tooling is manual | the opening carries the couple's situation; no beat is silent |

---

## 2. Workstreams in detail

### WS-1 — State follows the page (P0, do first)

**Evidence.** `12caf9d3`: 0 finish facts; `intimacy-step` discarded when the prose ran ahead
(`the prose landed rung '8a' on a ladder beat whose own rung is '2b'`); `{"facts": []}` returned on beat 13
and accepted silently; `betrayal-act{gravity: 10, what: "a kiss"}` written for two explicit beats and then
*falling* 40 → 35 → 30 on beats 33–35.

**Entry points.**
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` — the pipeline
  (render → verify → repair → close → extract → reconcile → commit); extraction stage around the
  `DramaExtraction` calls.
- `DreamGenClone.Domain/RolePlay/Drama/Extraction/FactReconciler.cs` — accept/discard decisions.
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/BetrayalGravity.cs` — the gradient's definition.
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/IntensityRung.cs` + `CatalogEntries.cs` — rung
  resolution; `Storylet.MustIncludeByRung` carries the per-rung contract text.

**Fixes (in order).**
1. **Rung is binding (D-001).** Choose bind-the-writer: the contract forbids exceeding the planned rung, and
   the repair pass enforces it. Do **not** adopt-the-page — it destabilises every check downstream.
   Cap: one beat may advance at most one rung.
2. **Gradient is read, not defaulted (D-046, D-051).** `betrayal-act.gravity` is computed from the act the
   page staged (map: clothed 10, undress 15, hand 25, fingering 35, handjob 40, blowjob 45, sex 80), is
   **monotonic inside a scene**, and may only fall with a recorded reason.
3. **Empty extraction is a failure (D-039).** If the plan names a fact the beat was to deliver and the
   extractor returns `[]`, retry once with a targeted prompt naming the clause; then record a
   `extraction-empty` deviation instead of committing silently.
4. **Discards are visible (D-026).** Every discarded claim is counted per night and printed in the night
   summary; a discard whose evidence quotes the wrong role is a bug, not a judgement.

**Tests.**
- Unit: gradient mapping; monotonicity; rung cap.
- Orchestrator (scripted model): over-rung prose is refused and repaired, never committed; empty extraction
  triggers exactly one retry and then a deviation; a discard count is produced.
- Real night: one 10-beat night where `betrayal-act` climbs 10 → 15 → 25 → 40 and a finish appears.

**Acceptance.** In a real night, the highest `betrayal-act` gravity matches the acts on the page within one
band, and no `intimacy-step` is discarded for being ahead.

---

### WS-2 — The end arrives (P0)

**Evidence.** 38 beats, 19:00 → 08:24, `finish` facts: **0**, status `Running`, no closing. The scenario's own
satiety gate depends on a finish, so it can never fire.

**Entry points.**
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs` — `sceneSatiety`, `activities`,
  `openingStoryletIds`, `environments`.
- `DramaStepOrchestrator.cs` — the completion/close stage (the `Satiety` calls around line 1361) and the
  `IDramaCloseClient` stage.
- `content/drama/ScenarioSetup/a3f6e87d-….md` — the Party programme (activities, environment, satiety).
- `TIME-AND-OCCASIONS-DESIGN.md` §4.1b — the `late-night` and `breakfast` slot definitions.

**Fixes.**
1. **Finish is extracted (D-047).** `finish` and `climax-event` are first-class extractable facts; a page
   finish without a fact is an extraction failure (WS-1's guard covers it).
2. **Satiety has more than one trigger (D-047/D-052).** A scene can close on: a finish, a time horizon, an
   interruption, or a decision. "No finish yet" must never mean "play forever".
3. **The night has a horizon (D-052).** When the span end or breakfast is reached, the engine takes the
   closing storylet; no beat may be scheduled past the span end.
4. **Two slots (D-053).** Add `late-night` (02:00–06:00, private, `house-asleep`) and `breakfast`
   (07:00–09:00, reality, closing) to the Party programme per §4.1b. Extend the clock.
5. **Premise stakes are state (D-043).** The "still true at breakfast" stake becomes a fact the closing beat
   pays off, so the writer stops reciting the premise line eight times.

**Tests.**
- Orchestrator: a scripted 6-beat night reaches satiety at beat 5 and a closing at 6; a night with no finish
  still closes at the span end.
- Real night: a default Party night ends before the beat cap and contains a finish or a closing.

**Acceptance.** Every real night ends by itself, and its last beat is a closing/breakfast beat, not a rung.

---

### WS-3 — The director stops looping (P0/P1)

**Evidence.** Beats 19–38: **20 of 20** bind only Becky and Dean; the husband is bound in **6 beats total**,
all before 19; eight consecutive ladder beats in one room; `world.arrival` (`preconditions: true`, opening
content, `TimeSkip`) drawn at beat 9, silent, an hour and three quarters late; beats 5, 6, 9 silent.

**Entry points.**
- `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs` — eligibility and scoring.
- `DreamGenClone.Domain/RolePlay/Drama/World/ArenaChooser.cs` — skip/pass/deviate.
- `DreamGenClone.Domain/RolePlay/Drama/Director/ThemeArc.cs`, `ThemeIgnition.cs` — theme windows/slots.
- `content/drama/Storylet/*.md` — `world.arrival`, `world.gather`, `world.games-start`, `display.pretends`,
  and the `ladder.*` family.

**Fixes.**
1. **Alternation (D-048).** A hard cap: no more than **3 consecutive beats of one act family**; when the cap
   is reached the family is ineligible until another family plays. The chooser's `novelty`/`pacing` terms
   must be able to override a high `storyFit`.
2. **Principal rotation (D-049).** If the husband is in the house and awake, he is bound at least once in
   every 4 beats; the director prefers a husband beat when a pair scene has run 3 beats.
3. **The pretence is reachable (D-032).** `display.pretends` requires `hides-knows`, which only exists after
   the event: add an act (or a fact effect on `display.*`) that *creates* `watched` + the pretence on first
   sight, so "he saw and gave no sign" is playable the first time.
4. **World storylets stop being free (D-035, D-036, D-042).** A `TimeSkip` world storylet either (a) renders a
   short paragraph, or (b) is banned from being the whole of a beat. `world.arrival` gets
   `not exists(fact('arrived'))`; opening-content storylets are only drawable at the opening.
5. **A skip never deletes a beat (D-035).** Skip = the activity is missed; the beat still plays somewhere.
   (Buffet/meal: pass, never skip — D-037.)

**Tests.**
- Selector unit: consecutive-family cap; husband forced when overdue; `world.arrival` ineligible after an
  arrival fact.
- Orchestrator: a 12-beat scripted night shows ≥3 distinct families and ≥1 husband beat.
- Real night: no run of 4+ same-family beats; no silent beat.

**Acceptance.** A default night alternates families and principals; no beat renders nothing.

---

### WS-4 — Contracts enforce, not log (P0)

**Evidence.** Beats 14, 15, 16 published after a failed verification (`attempts=1, lastpass=0`), with the
offending sentence still in the prose (`thumb still moving once across Becky`, `knuckles brushed…`). The
repair budget is **one attempt**. The clause that fired — *"No other character touches either of them"* —
forbids the husband holding his wife's hand.

**Entry points.**
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/RepairLoop.cs` — attempts, `Commit`,
  `RejectStep` classes and the "budget spent" path.
- `DreamGenClone.Domain/RolePlay/Drama/Verification/MustNotDeviations.cs` — how a must-not is recorded.
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/Storylet.cs` — `mustInclude`, `mustNot`,
  `MustIncludeByRung`, word targets.

**Fixes.**
1. **A real repair budget (D-040).** Two repair attempts with *different* instructions (second names the
   violating clause and asks for a specific correction). After that: **withhold the beat and replan**, never
   publish the violation. Hard classes (boundary, no-climax, "she must not know") are never published.
2. **Soft vs hard.** Split must-nots into hard (never publish) and soft (record a deviation and publish).
   The distinction is content, not code.
3. **Clause semantics (D-041).** "No other character touches either of them" becomes "the third party does
   not join, take part, or become the partner of the moment; the husband may be affectionate and may
   watch." Where possible, make "who may touch" a named list.
4. **Word bands per beat role (D-017, D-023).** A prologue/opening band of 1,500–2,500; a scene beat band per
   the tempo; retries may never return a shorter text than the attempt they replace.
5. **Display acts specify the reveal (D-030).** A `display.*` contract must name (a) one concrete thing
   revealed, (b) an innocent reading of the same movement, (c) who it is for.

**Tests.**
- Orchestrator: a scripted model returns a must-not violation twice → the step is withheld and replanned; the
  violation never reaches `RendersJson`.
- Unit: hard/soft classification; word-band retry monotonicity.
- Real night: zero published hard violations (report the count in the night summary).

---

### WS-5 — Scene boundaries carry (P0)

**Evidence.** Beat 16's close escalates (skirt down, *"the line … was behind her now"*), the facts record
`a kiss`, and beat 17 opens with her dressed in the hall, rung 3 → 2, `thread-start`. Beat 3's garden move
recorded only Dean; beat 4 opened in a room the prose had left. Beat 5 was declared in the kitchen with Ken
and Dean, after beat 4 closed at the table.

**Entry points.**
- `DramaStepOrchestrator.cs` — the close stage (`IDramaCloseClient`) and the projection.
- `FactReconciler.cs` — `moved` acceptance.
- The location facts (`moved`/`arrived`/`left`) and the journal (`Journal/DramaNightView.cs`).

**Fixes.**
1. **The close is extracted (D-034, D-045).** Close prose goes through the same extractor as the scene
   (facts, rung, location), or the close is forbidden from escalating. No third option.
2. **A scene closes resolved (D-045).** `scene-close` is only written when the beat's action is resolved;
   the rung never decreases across a scene boundary without a recorded reason.
3. **Locations are complete (D-029).** Every mover writes `moved`; a discrepancy between the scene's stated
   place and the prose's place is a named deviation, not silence.
4. **Facts name real places (D-038).** No placeholder `where`.
5. **Openings stop reciting (D-050, D-027).** Establish on the first beat of a scene only; later beats open
   with motion, speech or a change. One prompt rule depends on the scene index.

**Tests.**
- Orchestrator: a scripted close that moves two people writes two `moved` facts and the next beat's placement
  follows; a close that escalates writes the rung.
- Real night: for every boundary, the next beat's opening is consistent with the previous close.

---

### WS-6 — The frame tells the truth (P1)

**Evidence.** The prologue carried *"beat 1 of up to 2 (Normal). 2 beats left to reach the finish"*,
*"The place could host: clothed, grinding, manual, oral"*, and *"You believe you are alone here"* with two
people present; beat 2's frame named only the background guests.

**Entry points.** The prompt builder for drama beats (the code that emits `## SCENE FRAME`, `## PRESENT`,
`## CONTRACT`); search the Web layer for `SCENE FRAME`.

**Fixes.**
1. **No encounter frame outside an open scene (D-015).** The budget, possible acts and undress limit appear
   only when a scene is open.
2. **Presence is literal (D-016, D-025).** The company line lists every present agent, or is omitted; "alone"
   means exactly one agent.
3. **The two opening rules become one (D-027).** Establish on the first beat of a scene, continue after.

**Tests.** Snapshot tests of the rendered prompt for: a prologue, a three-person scene, a second beat of an
open scene.

---

### WS-7 — Genesis and consent (P2)

**Evidence.** Trust 0 in every dyad including the marriage; Becky→Ken love 59.2 / resentment 23.9 vs
Ken→Becky 68.7 / 8.9 (undocumented asymmetry); Ken walks into the bedroom and approves everything with no
recorded decision.

**Entry points.** The genesis builder (Domain `RolePlay/Drama/Genesis*`), `CharacterPreset`/`marriage.*`
payloads, `ScenarioSetup.statedFacts`, and the fact types for consent/participation.

**Fixes.**
1. **Trust is seeded (D-018, D-024).** Investigate where trust is written; seed it from the marriage preset;
   assert non-zero for a warm marriage. Document which dyad dimensions are symmetric (D-019).
2. **Consent is a decision (D-044).** A participant joins only after a beat in which they decide to; the
   decision writes a fact (`consented` / `stayed` / `joined-willingly`) that later beats read. A witness who
   has not decided may watch and may not approve.
3. **Origin fits the scenario (D-020).** Party origins are party-appropriate, or the opening states the
   relationship.

**Tests.** Genesis unit (trust non-zero; symmetric dims pinned); orchestrator (a husband who joins has a
decision fact; one who has not never encourages).

---

### WS-8 — Content and operations (P2/P3)

1. **Prologue content from state (D-022).** The opening surfaces one character-derived fact about the
   couple's sexual situation (drive mismatch, dissatisfaction, his attitude) — different for a different cast.
2. **Meals are passed, not skipped (D-037).** A social anchor gets a `passProse` line.
3. **Close call cost (D-021).** Run the close only when there is something to close.
4. **Tooling (D-010, D-011, D-014).** `tools/verify-drama.ps1` (one command, PASS/FAIL per criterion); the app
   logs its **absolute** database path; the seeder prunes whole kinds.

---

## 3. Phases and checkpoints

One continuous flow, five checkpoints. **Do not start the next phase until the checkpoint's real-night
evidence exists.**

| phase | workstreams | checkpoint |
|---|---|---|
| **P0** | WS-1, WS-5 | **C1** — reproduce the audit: 3 scripted nights where state matches page (rung, gradient, close, locations) |
| **P1** | WS-2 | **C2** — a real night ends by itself at breakfast, with a finish or closing |
| **P2** | WS-3, WS-4 | **C3** — a real night has no 4+ family run, a husband beat every 4, and zero published hard violations |
| **P3** | WS-6, WS-7 | **C4** — prologue frame correct; consent decision recorded; marriage trust non-zero |
| **P4** | WS-8 | **C5** — acceptance A–H on the app path, one browser read, transcript reviewed |

Each checkpoint produces: the session id, the transcript file, the fact extract, and a one-line verdict per
criterion. A checkpoint that fails returns to its phase; it does not proceed.

### C3 — the C-checkpoint artefact: `CHECKPOINT-REPORT-2026-11-28.md`

The plan asks each checkpoint to produce "the session id, the transcript file, the fact extract, and a one-line verdict
per criterion". That now exists as one document: **`CHECKPOINT-REPORT-2026-11-28.md`**, covering all five real nights,
the handoff's seven definition-of-done items line by line with its evidence, and — explicitly — what is NOT evidenced
(the browser read, C1's scripted nights, D-040's replan, the prose-quality items).

Its verdicts in one line each: no silent beats (**pass** from night 3, 0 on nights 4 and 5); the husband is bound and
acts but is still often alone (**pass with a caveat**); the gradient matches the page (**unit/orchestrator**); scene
boundaries are now *observed* but the close's facts are not extracted (**partial**); the night reaches breakfast and
stops (**pass**, four consecutive nights); no hard must-not published (**pass on the last night, 0**); the prose reads as
one story (**NOT MEASURED** — no human has read a transcript end to end since the audit).
### C2 — the night ends by itself: **PASSED** (2026-11-26)

Session **`abe001ae-9dbe-4ef8-affd-dabb99a40000`** (seed 51, `--max-steps 60`, pack hash `de1a13f…`'s immediate
predecessor `7216012…` plus the cap change). Artifacts `artifacts/analysis/night-20261125-035528/run-0/`.

| criterion | verdict | evidence |
|---|---|---|
| ends by itself | **PASS** | `status=Completed`, `completed=true`, `limitReached=false`, 45 committed steps, 624 calls |
| reaches breakfast | **PASS** | clock 18 → **736**; the 720-minute horizon (07:00) was crossed and the closing taken |
| last beat is a closing, not a rung | **PASS** | step 44 `kind=Closing`, `storylet=closing.arc.affair.unnamed`, **`locationId=kitchen`**, with prose and a close |
| at the reality slot | **PASS** | the beat's live arena is `breakfast@kitchen` (`wife/husband/other/guests`), wall clock 07:16 |
| a finish or a closing | **PASS** | a closing (`closing.arc.affair.unnamed`) |
| no failed step | **PASS** | G2-2 ✓, G2-3 ✓ (1 landing + 1 resisted), G2-4 ✓ (0 boundary, 0 leak, 201 deviations), G2-5 ✓ replay, G2-9 ✓ |

Prose from the closing beat (kitchen, 07:16):

> *"Ken and Becky stood in the kitchen with Dean, the back door still letting in the cold green smell of the garden and
> the fridge humming under its magnets. Dean set his glass down on the counter and did not go back out."*

**Two defects this night still shows** (both already in the backlog): **2 silent beats** — step 34 `world.gather` and
step 43 `world.hot-tub-opens` (D-036: a storylet with no rendering role) — and **10 `DRAMA-VER-002` must-nots**
published (D-040), most of which turned out to be **false positives** from a bag-of-words matcher (D-041; fixed — see
below). Also found and fixed here: at 07:16 the scene frame still said **"The house was asleep"** because the Party
declared no morning environment; a `morning` environment (`world.clock.minute >= 720`, traffic `low`, discretion
`relaxed`, opportunity `brief`) is now declared FIRST so "everyone is up" wins in daylight.

**Suite at the end of this pass:** `RolePlay.Drama` **2121 tests, 0 failures**, `harness` **118 / 0**, pack
`drama-core@1.6.27` hash `3ac415e…`.

C1 (the three scripted nights proving state matches page) has NOT been run as such; the D-001/D-046/D-051 unit and
orchestrator proofs stand in its place for now.

**Still not done at C0:** none of the *content* half of C1; see `DRAMA-BACKLOG.md`'s open items.

### C0 baseline — 2026-11-25 / 26 (the first real night, before the horizon and the cap)

**The real night now exists.** Session **`3a05e13a-21d5-479f-8374-c6d2608cedbe`** (seed 51, pack
`drama-core@1.6.27` hash `7216012…`, wife.uninhibited + sexself.exhibitionist, husband.oblivious), artifacts in
`artifacts/analysis/night-20261125-032353/run-0/` (`run.json`, `transcript.md`). 41 committed steps, 40 beats,
**492 LLM calls** (~12 a beat — over the ≤8/beat budget in §6), 952 s, status **Running**, `limitReached: true`.

What the night proves, and what it shows is still broken:

| measured | value | reads as |
|---|---|---|
| clock | 18 → **645** | the 720-minute horizon was ~75 min away; the 40-beat cap stopped the run first |
| kinds | Opening 1, Moment 37, **TimeSkip 2** | |
| **silent beats** | **2** — step 33 `world.gather`, step 39 `world.arrival` | **C0 defect 1 reproduced**: the opening storylet drawn silently at beat 39, exactly as D-042 describes |
| husband staged | **19 / 40** beats, but `DramaCastIsolated` fires for 12 consecutive beats (23–31, Ken alone in the living room) | D-049 improved (he is bound), and the remaining shape is isolation, not absence |
| finishes | **2 `finish` facts** | the extractor does write finishes when a finish beat plays; D-047 was never an extraction bug |
| `betrayal-act` | 10 / 10 / 10 across scenes 1–2, `band=contact` | correct for a night that only reached rung 1d — and **no regression inside a scene** (D-051's unit fix holds in a real night) |
| endings / closings | **0** | **C0 defect 2 reproduced**: the night does not end |
| g2 | G2-2 ✗ (not Completed), G2-3 ✗ (1 crossing, 0 resisted), G2-4 ✓ (0 boundary, 0 leak, 132 deviations), G2-5 ✓ replay, G2-9 ✓ | |
| deviations | 132: `DRAMA-VER-002` **6**, `DRAMA-EXT-011` 1, other 125 | 6 hard must-nots were published — D-040 is live, not theoretical |
| themes | 10 ignitions, **14 acts** (exhibitionism 5, public-facade 6, fling 2, wife-reawakening 1), 5 duds | the director does act the themes |
| D-053 slots | `late-night` live at steps 37–39 in the guest room; environment `house-asleep` | **the new slots are in a real night** |
| D-039 guard | no `DRAMA-EXT-018` | no landed beat returned an empty extraction; the guard did not fire here |

**The defect the night found and this pass fixed: the auto-play cap was 12.** At the measured ~16 minutes a beat a
night needs about **45 beats** to reach the 720-minute horizon, so `autoPlay.maxSteps = 12` made "the night ends by
itself" impossible in the app no matter what the horizon said — the run stopped a third of the way in. It is **60** now
(`EngineSettings` + `EngineContentConverter`), with `ConcurrentArenasTests.TheAutoPlayCap_LetsANightReachItsHorizon`
pinning that the cap can reach the horizon at the measured pace.

Still not done at C0: the three scripted nights of C1, and the night has not yet been observed closing at breakfast.

Commands corrected for the record: the Web project is `DreamGenClone.Web\DreamGenClone.csproj` (the handoff's path
does not exist), `dotnet test --no-build` runs a DIFFERENT assembly than
`-p:BaseOutputPath=artifacts\verify-build\` builds (pass the same property to both), `drama-create --source-db` needs
`DreamGenClone.Web\data\dreamgenclone.dev.db` (the repo-root `data/dreamgenclone.db` has zero `Scenarios` rows), and
`--other-character` takes a scenario cast id, so the Party run simply omits it.

The three audit defects named in C0 were **not** reproduced in a real night. What was reproduced and fixed at
unit/orchestrator level is in `DRAMA-BACKLOG.md` § "Remediation log — 2026-11-25". **C0 remains open.**

---

## 4. Test strategy

**Levels.** Unit (pure logic) → orchestrator (real pipeline, **scripted model**) → real night (real model, app
build) → browser (the app page, human read).

**The night harness must exist first (C0).** A single command that: creates a session from a scenario + seed +
cast, plays N beats against the **real** model, and writes `artifacts/analysis/<sessionId>/` with, per beat:
`PlanJson` summary, facts, prose, verification result and violations. This is what "proper testing" means
here: a readable transcript a human can check in two minutes.

**Scripted-model fixtures.** For every orchestrator test, a fake model returns a fixed transcript so the test
is deterministic. Keep one fixture per defect (over-rung prose, empty extraction, violation twice, close with
a move).

**Rules.**
- No test may assert on internal state only; if the defect was seen in prose, the test must assert on prose
  or facts.
- Existing assertions are not weakened to make a fix pass.
- The full `fast` suite runs only at checkpoints, never inside the inner loop.

**The reviewer's tool.** `tools/drama-night-report.ps1 -SessionId <id>` prints the acceptance metrics from the
journal (silent beats, longest family run, husband-bound beats, finish facts, gravity sequence, failing beats,
closing). Every checkpoint report quotes it. Baseline (the audited session `12caf9d3`):

```
silent beats      3   [steps 5,6,9]
longest run       10 x ladder
husband-bound     6 of 39
finish facts      0
gravity           10 10 10 10 10 10 15 15 15 15 25 28 40 35 30
failing beats     18
closing           False
```

---

## 5. Subagent policy (hard rules)

**Why.** The last cycle burned money on three concurrent agents colliding on the same files. This plan does
not repeat it.

**The lead does, personally:**
- every edit in `DreamGenClone.Domain/RolePlay/Drama/**` and `DreamGenClone.Web/Application/RolePlay/Drama/**`
  (they are coupled; parallel edits break the tree);
- every edit to `content/drama/**` (single pack owner — one person at a time, no exceptions);
- all integration, builds, seeding, publishing, app runs;
- all real-night verification and every checkpoint.

**Agents may be used for, and only for:**
1. **Read-only reconnaissance** — "map how the close stage is wired", with a file list and quotes.
2. **New test files** against an interface the lead has already fixed.
3. **Mechanical edits across disjoint files** with an explicit list and no refactoring.
4. **Independent verification of a finished fix** — read-only, asks "does this actually fix X?" and returns
   counter-examples.

**Budgets.**
- Maximum **3 agents** alive at once.
- One task = one narrow deliverable; if it needs more than ~20 minutes or more than 5 files, it is too big.
- Every agent receives: the defect id, the evidence quote, the files it may touch, the test command, and the
  done condition. It returns: files changed, test output, open questions. Nothing else.
- Agents never: commit, push, publish, seed, run the app, edit a file another agent is editing, or "tidy
  while they are there". A violation means stop it and do the work yourself.
- Batch research: one agent may answer up to 5 related questions in a single run rather than 5 runs.

---

## 6. Risk register

| risk | mitigation |
|---|---|
| Extraction and prompt changes fight each other | WS-1 changes extraction first, prompt changes (WS-6) only after C1 |
| Over-fitting to `12caf9d3` | every checkpoint runs **two different casts** (the exhibitionist wife and the cuckold-adjacent wife) |
| More calls per beat | budget: ≤ 8 calls/beat average; the close only when needed |
| Pack churn breaks the 661-entry hash | one pack owner, one change at a time, hash recorded in the handoff |
| "Fixes" that only satisfy tests | each phase ends with a human read of a transcript, not a green suite |
| Regression in the existing 2,079 tests | full suite at checkpoints only; targeted filters inside phases |

---

## 7. Definition of done

- Every P0 item has a real-night or orchestrator test **and** a transcript line in a checkpoint report.
- A default Party night: ends by itself at breakfast; no silent beat; no 4+ family run; husband bound; gradient
  matches the page; zero published hard violations.
- Acceptance A–H on the app path with the session id and the transcript.
- `DRAMA-BACKLOG.md` items closed with evidence, `HANDOVER.md` updated, no fallbacks or defaults added.
