# AREA 3 OF 8 — THE DIRECTOR (ARCHITECTURE-V2 §11)

**Scope.** `ARCHITECTURE-V2.md` §11 (lines 446-497), the §2.2 decisions that constrain it (A-04, A-11, A-11b, A-23, A-24, A-38..A-44), and the §3 invariants it is answerable to (I-02, I-03, I-06, I-07, I-08, I-18). Read-only review: no code, content, test or database file was modified; the only artefact written is this report.

**Method.** One verdict per normative statement; every finding carries a spec citation *and* a code or journal citation, plus the player-visible consequence. Journal evidence is from the two named sessions (`4b0f8da4-51d2-4cd6-bd8c-8a6944590221`, 2026-11-10; `0e20bdc6-70a8-424e-b918-5eeaabca1a8b`, 2026-11-08) plus `d6cbaa86-c21a-41e1-a2f6-38440a76e4f4` (the only other session carrying the `chainMomentum` field). `EligibilityJson` was queried per candidate rather than inferred.

**Note on the clause count.** §11 currently numbers **fifteen** clauses (1-15). The review scope sheet says "11.1-11.14"; clause 15 (World-initiated storylets) is included here because it is in the section.

**Verdicts at a glance:** 17 findings — **3 S1, 9 S2, 5 S3** (one S3 is UNDETERMINED, deferred to S4); two findings carry the DESIGN GAP verdict (F-3-14, F-3-16) and six operator questions follow in §5; **21 CONFORMANT** statements are listed in §4. No source file was changed to produce this list.

---

## 1. Findings

| id | § | verdict | finding | severity |
|---|---|---|---|---|
| F-3-01 | §11.9 (478-482), A-41 (129) | IMPLEMENTATION GAP | Intensity is `min(storylet band max, envelope ceiling)`: privacy, arousal, the pair's intimacy history and affect are never read. `location.privacy` is used by **0 of 144** storylets; arousal is never read by any interest or propensity (only 10 theme preconditions). | **S1** (violates A-41) |
| F-3-02 | §11.12 (488-490), A-42 (130) | IMPLEMENTATION GAP | Completion fires only on the timeline end. "Every active arc instance resting in a basin" is computed (`ArcRecognizer.AllInBasins`) and never consumed, and a timeline end with no basin **throws** `DRAMA-CFG-002`, so the final step fails and the session can never become `Completed`. | **S1** (violates A-42; loop cannot end) |
| F-3-03 | §11.2 (456-458), §9.1 (409-411), I-02/I-07 | IMPLEMENTATION GAP (non-spec mechanism) | A sixth, hard-coded salience term `ChainMomentum` (window 3, factors 4/3/2) is multiplied in. It is not CEL, not catalog data, not in §11.2, and it multiplies by *how many steps ago* a fact was committed. | **S1** (violates I-02, I-07, §9.1) |
| F-3-04 | §11.11 (487) | IMPLEMENTATION GAP | Storylet suggestions are not implemented; `EngineSettings.SuggestionsTopK` is validated and never read. Nothing offers the top-k eligible-undrawn storylets. | S2 |
| F-3-05 | §11.10 (483-486) | IMPLEMENTATION GAP | Free-text steer is not implemented: `DramaStepRequest` has no steer field, no `Rationalization` write, and `DramaSteerApplied` is never emitted. Only a forced `PickedStoryletId` exists. | S2 |
| F-3-06 | §11.8 (477), A-24 (112) | IMPLEMENTATION GAP | Cooldowns and "no locks" conform, but hysteresis on intentions and reasons is absent: intentions are recomputed pure CEL with no hysteresis state. | S2 |
| F-3-07 | §11.14 (493-495) | IMPLEMENTATION GAP | Engine-originated milestones conform; **prose-originated** milestone evidence (verifier + extraction agreement, B-175 constants) has no code path at all. | S2 |
| F-3-08 | §11.1 (453-455), §12.1a (516-521) | IMPLEMENTATION GAP | Role binding never requires the bound agents to be present or co-located. 13 of 144 storylets with 2+ roles have no co-presence precondition (11 closings, `ambient.round`, `world.gather`); the scene render includes only present characters while every bound agent still gets a position. | S2 |
| F-3-09 | §11.1 (453-455) | IMPLEMENTATION GAP | "CEL over the initiator's own state and view" is unenforced: intentions are evaluated over the full omniscient state with one role bound, and paths accept literal agent ids, so an intention can read anyone's private state. | S2 |
| F-3-10 | §7 stage 2 (269), TIME-TEMPO-GRANULARITY §4 | IMPLEMENTATION GAP | The clock advances by the **previous** beat's duration + gap, not the beat being played, so every step's story time belongs to the last scene. | S2 |
| F-3-11 | §11.9 (480-481), A-41 (129) | IMPLEMENTATION GAP (content) | The shipped ladder is a strict total order: each rung's precondition requires its predecessor's fact (`2b` requires `2a`), so rungs can never be skipped although A-41 says they must be skippable. | S2 |
| F-3-12 | §9.1 (409-411) | IMPLEMENTATION GAP | `arc(...)` is readable only inside arc recognizers, never in closing storylets, which §9.1 explicitly permits. Currently latent (no content uses it). | S3 |
| F-3-13 | §11.2 (456), §9.1 (410) | IMPLEMENTATION GAP | `recent.*` is allowed anywhere inside a storylet (preconditions, checks, effects) and in fact types, not only in `Interest`. That is the loophole F-3-03 then walks through the back door. | S3 |
| F-3-14 | A-34 (122), EXECUTION-PLAN G2 | DESIGN GAP | The "no-monopoly" bar (≤5 consecutive ladder beats, ≤40 % of the night, ≥3 distinct non-ladder beats) is an invented acceptance threshold in a test, with no operator or architect authority, and the selector was tuned against it. | S3 |
| F-3-15 | §11.2 (456-458), §11.13 (491-492) | UNDETERMINED | The optional outline bias is absent from the salience product and no outline role exists. Clause 13 defers the outline to S4, so this cannot be judged yet. | S3 |
| F-3-16 | §11.2 (456) | DESIGN GAP | The ladder's interest `8 + (need.intimacy - 50) / 2` is a legal CEL interest (clause 2 authorises state-reading interest), but the constant 8 against a field of ambient beats at 1 and agenda beats at 8-9 makes the ladder's weight a tuning knob, not a situation term. | S2 |
| F-3-17 | §11.12 (488), A-40 (128) | CONFORMANT-with-note | `MinTurnsBeforeAdvance` is genuinely gone from the Drama path, but the same dwell survives as a content precondition on all 32 rungs (`since(fact('intimacy-step', …)) >= 10` clock minutes). Inert today because a beat is 15-40 minutes long. | S3 |

### S1 detail

**F-3-01 — intensity reads only the band.**
Spec: `rung = f(storylet band, privacy, arousal, the pair's intimacy history, affect), clamped by the timeframe's intensity ceiling envelope and the operator's floor, ceiling, max rung, and pin` (ARCHITECTURE-V2.md:478-482; A-41 at :129 — "the envelope permits, it never commands").
Code: `IntensityExecutor.Resolve` starts at `band.Max` and only lowers it to `window.Ceiling` (`IntensityExecutor.cs:139-153`); its own doc comment states the formula ("The rung is the top of the storylet's own band … capped by the timeframe's `intensityEnvelope` window", `IntensityExecutor.cs:21-26`). `IntensityWindow` carries no privacy, arousal, intimacy or affect (`IntensityExecutor.cs:11`), and `Resolve` is passed only the timeframe, clock, settings, band and rungs (`DramaStepOrchestrator.cs:473-478`).
Journal: session `4b0f8da4` steps 2-8 run at rung 2 while `wife.couple-time` / `husband.check-in` declare band 1-3 and the envelope ceiling at clock ≤120 min is 2 (`PlanJson.rung = 2`); at step 9 (clock 140, fraction 0.146 → envelope 4) the rung becomes 3 = `band.Max`. That is exactly `min(band.Max, ceiling)` at every step: no other term moves the number. Session `0e20bdc6` shows the same mechanism from the other side: rung 2 at steps 2-6 (band 1-3 under envelope 2), rung 3 from step 7 (envelope 4, band max 3), rung 1 at steps 12 and 20 (the ladder rungs declare band 1-1), rung 4 at step 28 (a band whose max is 4). The rung tracks the band and the envelope and nothing else; there is no path by which arousal, privacy or affect could move it.
Content: `location(agent).privacy` is available in CEL (`DimensionRegistry.cs:58`, `CelEvaluator.cs:385-386`) and authored per location (15-85 in the scenario setup), yet **0 of 144 storylets reference it**; `affect.arousal` is written by 61 storylets but read by **no** interest and **no** propensity, only by 10 `theme.exhibitionism`/`theme.public-facade` preconditions.
Player-visible: a scene in the living room (privacy 20, a dozen guests) plays at the same heat as the same scene behind the guest-room's locked door, and an hour of rising arousal never raises the rung — the two terms the design says decide heat are inert.

**F-3-02 — the story cannot end from its own state.**
Spec: "the timeline end, **or every active arc instance resting in a basin**, schedules a closing storylet chosen by the basins" (ARCHITECTURE-V2.md:488-490); A-42 defines completion the same way and requires an unnamed ending rather than a failure (:130).
Code: `CompletionCheck.Evaluate` returns `None` whenever `!timelineEnded`, with the comment "An arc resting in a basin closes THAT ARC … it does NOT end the session. Only the timeline reaching its end … schedules the story's closing beat" (`CompletionCheck.cs:86-97`). `ArcRecognizer` computes `AllInBasins` (`ArcRecognizer.cs:156-170`), and only tests read it (grep: `ArcRecognizerTests.cs:30,41,59,73`). When the timeline does end with no basin, `ScheduleClosing` throws `DRAMA-CFG-002` ("no arc instance rests in a basin, so no closing storylet can be chosen", `CompletionCheck.cs:121-126`), the step fails, and the state stays unchanged (`DramaStepOrchestrator.cs:763-775` only ever sets `Completion` from a non-`None` decision). The same wall is recorded in `EXECUTION-PLAN.md:95`.
Journal: session `0e20bdc6` has an arc instance from step 20 onwards (`arc.affair:husband=…|other=…|wife=…`, milestones `{"repeat":"f20:1"}`) with `basin: null` in every one of the 32 steps; no session in the database has ever reached a basin or a closing step.
Player-visible: the night can only end because the clock ran out; if the arc never reached a named ending the last step dies with a configuration error and the session is stuck at its last committed step, so a run that "just happens" cannot finish and G2 (10 runs to `Completed`) is unreachable except by luck.

**F-3-03 — `ChainMomentum` is a non-spec salience term.**
Spec: salience is "initiator intention strength x situation interest (storylet CEL; may read recent-beat rhythm such as the tension of the last few beats) x intensity-envelope fit x tendency bias … x optional outline bias" (ARCHITECTURE-V2.md:456-458). The recent-beat rhythm is a CEL path confined to `Interest` — "`recent.*` rhythm paths only by a storylet's `Interest` … The validator enforces all three" (:409-411) — and I-07 says "Every catalog predicate and effect is CEL"; I-02 says every behaviour control is DB-persisted and editable.
Code: `var salience = intentionStrength * interest * envelopeFit * tendencyBias * chainMomentum;` (`StoryletSelector.cs:344-345`). The extra factor is hard-coded constants — `ChainMomentumWindowSteps = 3`, `ChainMomentumStrength = 3m`, `f(d) = 1 + 3·(W+1−d)/W` giving 4.0/3.0/2.0 (`StoryletSelector.cs:741-760`) — not a catalog field, not editable in any editor, not CEL. It reads the last three steps' committed facts through `RecentChainFacts` (`DramaStepOrchestrator.cs:1101-1141`) and picks up the multiplier for a candidate whose own `fact(...)` effect continues the exact chain with a different `code` (`StoryletSelector.cs:771-888`). It is journaled as a sixth term (`PlanRecords.cs:90-96`), and the two most recent sessions' reports serialise it — every row is `1`: `max(chainMomentum) = 1` over 11 steps in `4b0f8da4` and 11 in `d6cbaa86`, 0 chained rows. The only place it is known to fire is `PacingAcceptanceTests` (`:133-148`), which asserts a value `> 1` exists.
Why it matters beyond bookkeeping: a term that multiplies by "how many beats ago" is a **step counter used as a positive cause of selection**. A-40 permits counters only to *suppress* repetition ("counters may only suppress repetition (cooldowns)", ARCHITECTURE-V2.md:128). And it is the mechanism that makes the escalation ladder climb beat after beat: with the ladder's interest at 8-18 and everything else at 8-9, a 4× multiplier on the next rung makes that rung the overwhelmingly likeliest draw, which is the "script" A-38/I-18 exist to forbid. It is also the reason the two most recent sessions look calm: neither contains a ladder beat, so the term was never exercised live.
Player-visible: once the ladder starts, the next rung keeps arriving on the next beat, so physical escalation becomes a queue the story walks down rather than something the situation produces.

---

## 2. Clause-by-clause detail

### §11.1 Eligibility (453-455) — CONFORMANT in shape, two gaps

Conformant parts, with code paths:
- Preconditions from state/facts only: `CelEvaluator.Evaluate(preconditions, state, bindings)` (`StoryletSelector.cs:288-303`); a non-bool or unknown path fails fast (`DRAMA-CEL-003`, :293-298).
- Initiator intention: only agents whose `Role` equals the storylet's initiator role are considered, and only if the step's `IntentionsSnapshot` has a live intention for that storylet (`StoryletSelector.cs:231-255`); `World` storylets skip the intention and carry a fixed strength of 1 (`:66-67, :215-224`).
- Role binding: `RoleBinder.Enumerate` fills every slot in declared order with a distinct cast member, evaluating each slot's CEL against the bindings made so far (`RoleBinder.cs:22-131`); `Ambient`/unfilled roles are reported as `role:<name>` failures (`StoryletSelector.cs:412-428`).
- Hard boundaries: tag / predicate / lexicon rules, scoped global / scenario / character, applied as filters that add `boundary:<id>` to the failed set (`StoryletSelector.cs:448-580`).
- Hard limits: a bound agent's `Hard` limit on a storylet tag also fails eligibility (`:627-644`).
- Cooldowns: `storylet:` / `binding:` / `tag:` keys, `UntilMinute` against the clock and `UntilStep` against the step index — used only to suppress repetition (`:646-684`, `PlanRecords.cs:110-146`).
- Nothing in the eligibility path reads an arc, an arc cursor, or a threshold table.

Gaps: F-3-08 (presence is not part of "a valid role binding"), F-3-09 (the intention's "own state and view" bound is a convention).

### §11.2 Salience (456-458) — one deviation, one missing term

The product is implemented exactly as `intentionStrength * interest * envelopeFit * tendencyBias (* chainMomentum)` (`StoryletSelector.cs:342-345`), with interest evaluated per candidate under that candidate's own bindings (`:318-331`) and clamped to zero when an authored expression goes negative (`:333-340` — a documented invention; it only ever removes a candidate, never adds one). Envelope fit is the fraction of the band inside the permitted window (`IntensityExecutor.cs:100-121`); the journal's `envelopeFit` of 0.6667 for band 1-3 in window [1,2] matches. Tendency bias is `1 + clamp(Σ weight·tagWeight, ±min(session influence, engine cap))` (`StoryletSelector.cs:686-739`) and never changes eligibility.
Deviations: F-3-03 (the sixth term), F-3-13 (`recent.*` wider than `Interest`), F-3-15 (outline bias absent).

### §11.3 Selection (459-460) — CONFORMANT

One weighted draw over the positive-salience eligible set on stream `director.select`, with the draw value multiplied by the total weight and the cumulative walk choosing the winner (`StoryletSelector.cs:154-181`); the draw is journaled (`:161-162`). Role-binding ties draw on `director.tiebreak`, advancing one index per candidate that needed a tie-break (`:430-445`); both are named streams from `RandomStreams.StreamSeed` (`:941-951`). The journal shows both streams per step (session `4b0f8da4` step 2: `director.select` index 0 value 0.866, 20 `director.tiebreak` draws). A forced `PickedStoryletId` skips the select draw and returns that storylet's evaluation (`:115-125`), which is the specified forced-storylet path.

### §11.4 Checks and propensities (461-463) — CONFORMANT

Outcome checks draw on `checks`, noticing checks on `noticing`, each with its own index (`CheckResolver.cs:57-60, :96-98, :131-133`). Propensities are CEL over the bound state (`:65`, `:117-122`) with no threshold table. Crossing-class propensities are multiplied by the session control and clamped to [0,1] (`:73-88`); the raw value must already be in 0..1 (:66-71), which is I-01-consistent fail-fast rather than a silent default. S2 requires exactly two outcomes and takes the first when `draw < effective` (`:90-108`). Results are committed in the `StepPlan` before rendering (`DramaStepOrchestrator.cs:481-525`), and the journal's `PlanJson.checks` carries `propensity {raw, scale, effective}` and the draw (`PlanRecords.cs:7-24`). Noticing is per covert action and per observer, with `AnyPresent` expanded to the present cast at the actor's location (`CheckResolver.cs:143-173`).

### §11.5 Tendencies (464-467) — CONFORMANT

Tendencies are session settings resolved against pinned `TendencyBundle` entries; a missing bundle fails fast (`StoryletSelector.cs:707-714`). The bias is a multiplicative weight, capped by `min(settings.TendencyInfluence, engine.TendencyInfluenceCap)` (`:688-690`, `:728-738`), so a tendency cannot make an ineligible storylet eligible, is never scored or locked at runtime, and there is no theme phase or gate. At the extreme (`influence = 1`) a tendency can zero a storylet's weight, i.e. it can subtract but never add eligibility — consistent with :466-467.

### §11.6 Pressure is character state (468-472) — CONFORMANT

`DramaState` has no director budget, no "steps without progress" counter, and no step/turn field other than the journal's `StepIndex` (`DramaState.cs:32-46`). Needs, affect, dyads and couples drift through catalog rules with an `applies` guard and a per-hour effect (`DriftRule` payloads, e.g. `drift.need.intimacy` grows while 20 < need < 95; `drift.affect.arousal` fades after 60 minutes without an `intimacy-step`), all clamped by the registry (`DimensionRegistry.cs:73-87`). "Resisted" is the authored refuse branch of a check (e.g. `ladder.2b`'s `resist` outcome writes `intimacy-attempt`), not a budget state. Journal: `need.intimacy` rises 55.4 → 64.6 across session `0e20bdc6`, with each landed rung subtracting 1 (`ladder.*` effects).
Observation (not a finding): only nine drift rules ship and none pushes a need *down* except arousal, so the "opposing forces push back" half of :469-471 is expressed in effects and preset seeds rather than in drift.

### §11.7 Arcs observe (473-476) — CONFORMANT

`ArcRecognizer` matches each recognizer's milestone fact patterns per role binding, keys instances by the ordinal-sorted binding (`ArcRecognizer.cs:175-188`), tracks re-entrant episodes (`:116-139`), and reports a named basin or the configured `unnamed` one (`:131-139`). It is invoked once, at commit, from `StateCommitter` (`StateCommitter.cs:290-311`). Nothing else reads `ArcInstance`: the selector's request carries no arcs (`StoryletSelector.cs:14-31`), `CheckResolver` and `IntensityExecutor` take none (`CheckResolver.cs:9-16`, `IntensityExecutor.cs:124-129`), and `arc(...)` is a CEL path the type checker allows only in the recognizer context (`CelTypeChecker.cs:298-301, 320-321`; `DimensionRegistry.cs:44-45, 63`). The only non-observer reader is completion, which the spec allows (:488-490). Journal: the arc instance appears in the step deltas only from step 20 of `0e20bdc6`, and the drawn storylets on steps 21-30 are unrelated to it — no steering.

### §11.8 Anti-thrash (477) — partially implemented (F-3-06)

Per-storylet, per-tag and per-binding cooldowns conform (`StoryletSelector.cs:646-684`; `CooldownKeys.For`, `PlanRecords.cs:119-146`), and there are no locks anywhere. Hysteresis does not exist: `IntentionCalculator.Compute` evaluates `intention.predicate` and `intention.strength` fresh every step with no previous value, margin or switch cost (`IntentionCalculator.cs:76-162`), and grep for `hysteresis` finds only the legacy scenario selector. The journal confirms both sides: `IntentionsJson` carries only `{agents:{agentId:{agendaTag:strength}}}` with no margin (`IntentionCalculator.cs:45-63`), while the strengths move every step with drift — the ladder's `intentionStrength` rises 55.50 → 64.62 across `0e20bdc6` — so a storylet sits exactly on its threshold and crosses it with no damping.

### §11.9 Intensity (478-482) — F-3-01, F-3-11

The window is `ceiling = min(envelope rung at the clock, session ceiling)`, `floor = min(session floor, ceiling)` and `[pin, pin]` when pinned (`IntensityExecutor.cs:35-66`); the envelope is keyed to span fractions (`:73-93`), and it can only lower the ceiling — it never commands a rung. Band definitions carry heat directives and the contract carries the resolved rung as its ceiling (`ContractBuilder`, and `PlanJson.positions[].contract.intensityCeiling` equals `rung`). What is missing is the *function* (F-3-01) and the *partial order* in content (F-3-11).

### §11.10 Steer (483-486) — F-3-05

`DramaStepRequest` is `{SessionId, OperatorPositions, PickedStoryletId, Granularity}` (`DramaStepOutcome.cs:13-25`); `PickedStoryletId` is documented as "the steer/suggestion path" but nothing else of clause 10 exists: no steer text, no contract-clause injection, no `Rationalization` write, and the `DramaSteerApplied` event (`DramaDebugEvents.cs:43, 465-482`) has no emitter. Hard boundaries still win, because there is nothing to override them.

### §11.11 Suggestions (487) — F-3-04

No implementation. The only trace is the config field (`EngineSettings.cs:34`, validated at `PayloadSchemaValidator.cs:548-549`, seeded to 5 at `EngineContentConverter.cs:188`) and the editor descriptor (`DramaKindDescriptors.cs:422`). The selector already computes the eligible-undrawn set (`StoryletSelector.cs:140-147`), so the data exists; nothing offers it.

### §11.12 Completion (488-490) — F-3-02

Conformant parts: the check runs at stage 12 after commit (`DramaStepOrchestrator.cs:761-775`), the closing storylet is chosen by the reached basins (`closesBasins` keys `<recognizer>:<basin>`, most coverage wins, then the lowest id — `CompletionCheck.cs:103-168`), and the session becomes `Completed` only after the closing step is played (`:61-73`; `DramaStepOrchestrator.cs:818`). The content ships 11 closings covering every basin plus `unnamed`. The missing trigger and the throw are the finding.

### §11.13 Outline (491-492) — F-3-15 (UNDETERMINED)

No outline role, no `OutlineClient` (compare the role list in :330), no salience bias from an outline. Clause 13 marks this "optional, S4", so it is not a gap today; it is recorded as UNDETERMINED because the salience product in clause 2 names it.

### §11.14 Milestones (493-495) — conformant for engine milestones, F-3-07 for prose

`StateCommitter` turns each storylet payload milestone whose `onOutcome` matches a committed outcome into a `milestone` fact with provenance and a `MilestoneUpdate` (`StateCommitter.cs:254-283`); facts carry `IsMilestone` (`DramaState.cs:18-29`), and the commit only runs after the verifier and reconciler pass (stage 7-9 gate the commit, `DramaStepOrchestrator.cs:703-744`). Arc-recognized milestones are an index over committed facts (`ArcRecognizer.cs:259-281`). The prose-originated half has no path: extraction facts enter as `Fact`s and `acceptedProseFacts` (`DramaStepOrchestrator.cs:739, 759`), never as milestone evidence, and no B-175 agreement constants exist in config.

### §11.15 World-initiated storylets (496-497) — CONFORMANT

Ten `world.*` storylets ship (arrival, bedtime, drinks-flow, games-start, gather, guests-thin-out, hot-tub-opens, interruption, morning, overnight, someone-leaves-the-room) plus four `ambient.*`; they carry `initiator.world` and are eligible on world preconditions and clock only (`StoryletSelector.cs:215-224`; journal: `world.gather` drawn at step 12 of `d6cbaa86`). Presence changes come from `move_to` effects (e.g. `om.opportunity`) and the world model, not from the director.

### Tempo and dwell (the question asked of this area)

- Tempo is mode + word target; granularity halves the word band (`DramaStepOrchestrator.cs:1506-1524`) and there is no per-turn minute band any more — conformant with TIME-TEMPO-GRANULARITY §3.
- `MinTurnsBeforeAdvance` is genuinely dropped from the Drama engine: it survives only in the legacy `ClimaxBeatEntries` (`SqlitePersistence.cs:1045`, `ClimaxBeatRepository.cs:59-333`), the legacy beat cursor (`RolePlayEngineService.cs:5183-5226`), and the converter's note that it is not used (`LadderConverter.cs:15`). The 32 rungs do carry a 10-clock-minute floor in their preconditions (`since(fact('intimacy-step', …), none: 9999) >= 10`), i.e. the legacy dwell survives as content in clock time; against 15-40-minute beats it is inert.
- Story time comes from the **previous** beat (F-3-10): `ResolveAdvanceDuration` walks the committed steps backwards to the last played storylet and returns its `Duration`/`Gap` (`DramaStepOrchestrator.cs:1531-1549`), with the rationale at `:1526-1529`. Journal: `wife.confess` (duration 10-25) advances 49→59, then `wife.conceal` advances 59→77 — the second step's 18 minutes are the first scene's length, not its own.

---

## 3. The last two days' non-spec mechanisms — judged

| mechanism | authorised by the spec? | verdict |
|---|---|---|
| `ChainMomentum` salience term (window 3, 4/3/2) | **No.** §11.2 names five terms; the recent-beat rhythm is a CEL `Interest` path only (§9.1). Not config (I-02), not CEL (I-07), and it uses a step distance as a positive weight where A-40 allows counters only to suppress. | **Deviation — remove or ratify as a configured term.** F-3-03, S1. |
| Ladder rung interest `8 + (need.intimacy − 50)/2` | **In form, yes** — interest is storylet CEL over state (clause 2). **In effect, no:** the constant 8 set against ambient 1 / agenda 8-9 / closing 1 is a tuning number, and the 8 %-of-mass acceptance bar was set to move it. | **DESIGN GAP — operator should ratify the pacing target the number serves, not just the number.** F-3-16, S2. |
| Recency penalty (0.6 × 2-step window, shared-tag keyed) | Was never in the spec, and is **gone from the code** (grep finds only the planning documents: `IMPLEMENTATION-PLAN.md:12,28`, `PRESSURE-PACING-AND-CONSEQUENCE-PLAN.md:49`). The removal is correct; it is recorded here so the history is not mistaken for conformance. | Removed — no finding. |
| "No-monopoly" acceptance bar (≤5 consecutive, ≤40 %, ≥3 distinct) | **No.** Acceptance is "architect-defined binary checks per gate plus an operator play test; no operator-set thresholds" (A-34 at :122; the gate list is `EXECUTION-PLAN.md:62` G2, whose check 8 is the no-script checks, not a pacing ratio). The bar is invented in the test's own comment, which admits it replaced an earlier invented bar ("`THE NO-MONOPOLY BAR. It replaces W1's 'no more than 2 consecutive ladder beats', which was invented …`", `PacingAcceptanceTests.cs:91-100`). | **DESIGN GAP — the operator must ratify or delete it.** F-3-14, S3. |

The pattern behind all four: each patch was measured against a live session and each fixed a visible symptom, but three of the four created a behaviour control that lives outside the catalog, and one created an acceptance target the engine is now tuned to. The director's levers are no longer all data.

---

## 4. CONFORMANT statements (do not re-audit)

1. Eligibility is preconditions ∧ live initiator intention ∧ role binding ∧ hard boundaries ∧ hard limits ∧ cooldowns, in that order, and nothing else (`StoryletSelector.cs:201-363`).
2. `World`-initiated storylets need world preconditions only and carry a fixed intention strength of 1 (`StoryletSelector.cs:66-67, 215-256`).
3. A non-`World` storylet must declare an intention or fails fast; intentions are computed per agent and per storylet with exactly one role bound (`IntentionCalculator.cs:93-162`).
4. Cooldowns only suppress repetition; `UntilMinute` reads the clock, `UntilStep` the step index (`StoryletSelector.cs:646-684`).
5. Hard boundaries are filters at selection (tag, predicate, lexicon; global/scenario/character scope) and never weights (`StoryletSelector.cs:448-580`); character hard limits are filters too (`:627-644`).
6. Salience is the product of the terms in §11.2 (with F-3-03's exception), each evaluated per candidate binding (`StoryletSelector.cs:318-345`).
7. Interest is storylet CEL (constant, state-scaled, or `recent.*`), evaluated per candidate; a negative value clamps to zero rather than aborting (`StoryletSelector.cs:321-340`).
8. Intensity-envelope fit is the fraction of the storylet band inside the permitted window and is a weight, never a veto (`IntensityExecutor.cs:96-121`).
9. Tendency bias is capped by the session influence and the engine cap, and can never make an ineligible storylet eligible (`StoryletSelector.cs:686-739`).
10. Selection is one weighted draw over positive-salience eligible candidates on `director.select`, journaled with its index and value (`StoryletSelector.cs:154-181`).
11. Role-binding ties are broken on `director.tiebreak`, one draw per tie, deterministic order (`StoryletSelector.cs:430-445`; `RoleBinder.cs:22-131`).
12. Outcome checks draw on `checks` and noticing on `noticing`, separately indexed and journaled (`CheckResolver.cs:57-60, 96-98, 131-137`).
13. Exactly two outcomes per check at S2; the crossing control scales only `OutcomeClass.Crossing`, and the effective propensity is clamped to [0,1] (`CheckResolver.cs:73-108`).
14. Checks are resolved and committed in the `StepPlan` before any render (`DramaStepOrchestrator.cs:481-525`).
15. Pressure is bounded character state with no director budget and no "steps without progress" counter; drift rules are CEL with `applies` guards and registry clamps (`DramaState.cs:32-46`; `DriftRule` payloads).
16. Arc recognizers are per-binding, re-entrant, basin-reporting, and read by completion only; no selection, check or intensity path reads an arc (`ArcRecognizer.cs:34-170`; `CelTypeChecker.cs:298-301`).
17. Milestones are recorded facts with provenance and `IsMilestone`, written on commit of a verified step (`StateCommitter.cs:254-283`; `DramaState.cs:18-29`).
18. Completion is decided at stage 12 from the committed state; the closing storylet is chosen by the reached basins (most coverage, then lowest id), and `Completed` is set only after the closing step (`CompletionCheck.cs:53-168`; `DramaStepOrchestrator.cs:761-775, 818`).
19. `MinTurnsBeforeAdvance` is not used anywhere in the Drama path (`LadderConverter.cs:15`; no Drama file references it).
20. Tempo is mode + word target; there is no per-turn minute band in `TempoBounds`, and granularity narrows the contract's word band without changing story time (`DramaStepOrchestrator.cs:1483-1524`).
21. World-initiated storylets exist as content and are selected on world preconditions (`content/drama/Storylet/world.*.md`, `ambient.*.md`).

---

## 5. Operator questions (DESIGN GAPs)

**Q1. Completion (F-3-02).** A-42 says the session ends when the timeline ends **or** every active arc rests in a basin. The engine implements only the first, and throws when the first happens without a basin. Options:
- (a) Implement A-42 as written: consume `AllInBasins`, schedule the closing as soon as the last active arc reaches a basin, and fall back to `<recognizer>:unnamed` when the timeline ends with no basin (no throw). *Effect:* sessions can end on their own resolution; the ending is chosen by state, not by the clock.
- (b) Keep timeline-end-only and amend A-42. *Effect:* every night runs to its last minute; endings are a function of the clock.
- (c) Keep timeline-end-only but replace the throw with the `unnamed` closing. *Effect:* the loop cannot stall, but the story still cannot end early.

**Q2. `ChainMomentum` (F-3-03).** Remove it, or keep it as a ratified term? Options:
- (a) Delete it; if beat-to-beat continuity is wanted, author it as `recent.*` in the rung's `Interest` (the one channel §9.1 allows). *Effect:* the ladder climbs at whatever rate the situation and the draw give it — slower, and dependent on state.
- (b) Keep it but make it catalog data (a `SalienceTerm` config: window, factors, per-tag opt-in) so it is editable and exportable under I-02, and amend §11.2 to include it. *Effect:* the prescribed pacing survives, and the director's levers stay data.
- (c) Keep it as-is. *Effect:* salience has a sixth term that no editor exposes and no replay-independent reading of the catalog can reproduce without the code.

**Q3. Intensity formula (F-3-01).** A-41 specifies a five-argument rung function; the engine implements one argument. Options:
- (a) Implement A-41's formula as a CEL expression per storylet or per band (privacy, arousal, pair intimacy, affect), with the envelope as the clamp. *Effect:* heat tracks who is watching and how turned on they are; more content work, and the ladder rungs would need bands wide enough to move within.
- (b) Amend A-41 to "rung = band, clamped by the envelope", and move heat variation into the content's bands. *Effect:* honest to the code; the operator accepts that the same band always plays at the same heat.
- (c) Implement privacy and arousal only (the two the state already carries and the content already writes). *Effect:* most of the intended behaviour for a fraction of the work; intimacy history and affect stay implicit in the band.

**Q4. The pacing acceptance bar (F-3-14).** The test's "no-monopoly" thresholds (5 consecutive ladder beats, 40 % of a night, 3 distinct non-ladder beats) and the 8 %-of-mass / 2-rungs-per-25 target have no architect or operator authority, and the selector and content were tuned against them. Options:
- (a) Ratify them as the W1 pacing gate and add them to `EXECUTION-PLAN` §3. *Effect:* the numbers become the contract; future sessions are judged against them.
- (b) Delete the bars and keep only the binary gate checks plus the operator play test (A-34). *Effect:* no invented target can justify another salience term.
- (c) Ratify a weaker, operator-owned statement ("a night is not only the ladder") and drop the numeric thresholds. *Effect:* the real defect the bar was invented for is still caught, without a tuning target.

**Q5. Ladder order (F-3-11).** A-41 says rungs can be skipped when state supports it; the shipped ladder requires every predecessor fact, so escalation is a single path. Options:
- (a) Author rung preconditions against the pair's *state* (arousal, prior rung count, privacy) instead of the immediately preceding code. *Effect:* skipping becomes possible, and the ladder becomes a partial order rather than a queue.
- (b) Keep the total order and amend A-41's "can be skipped" to "the ladder is a sequence; encounters can stop at any rung but not skip". *Effect:* honest to the content; the escalation stays one path.

**Q6. Ladder interest constant and session-level steer (F-3-16, F-3-04/05).** Two smaller ratifications:
- The rungs' `interest` baseline of 8 (vs 1 for ambient beats) is a tuning number that decides how often escalation happens. Should the baseline live in content as-is, or should ambient/world beats carry a baseline that makes the ladder's share a consequence of state rather than of the constant?
- The suggestions list and free-text steer (clause 10-11) are unimplemented while `suggestionsTopK` sits in engine settings. Should they be scheduled (S4 per `EXECUTION-PLAN`), or removed from the settings so nothing promises them?

---

## 6. What could not be established

- **Outline bias (§11.13).** No outline role exists; deferred to S4, so the salience product cannot be judged complete.
- **Milestone/prose agreement (§11.14).** No code path exists, so there is nothing to test; the B-175 "amended rules" constants are not present anywhere in this repo's config.
- **A live chain-momentum observation.** No journaled session has a chain multiplier above 1; the only evidence that it fires is `PacingAcceptanceTests`. If the operator keeps it, the next live ladder night is the first real datapoint.
- **Whether an ending can be reached at all in play.** No session in the database has reached a basin, a closing step, or `Completed`; the completion finding is therefore established from code plus the recorded `DRAMA-CFG-002` behaviour in `EXECUTION-PLAN.md:95`, not from a committed ending.
