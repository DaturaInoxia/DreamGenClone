# D-621 — Husband Agency Implementation Audit, Gap Report & Remediation Handoff

**Date:** 2026-12-31
**Status:** REMEDIATED — ready for operator review & commit; IG-01..IG-14 / W1–W14 are implemented and the targeted
remediation filters pass 504/504. Pack `drama-core@2.0.47` (983 entries, hash
`2fdad22af92cdc75935bc71ee960b07ef75c25de2fb188a48e02e656fcf4a197`) is seeded into the dev DB. M2A remains
**Inconclusive** for the departure/follow target and M3B is **Inconclusive** for `finishresolve.return` (no finish in
the cap); a fresh M3B observed a prose `moved` returning the withdrawn husband to the pair's room, now guarded by
`PairPlacementIntegrity` and unit-tested. Operator acceptance (plan §11) is still owed.
**Audited state:** Uncommitted working tree (90 modified tracked files + 10 untracked files, pack `drama-core@2.0.46`,
hash `fa7b0313...`).
**Authority:** Every claim is verified directly against the live working-tree code, content pack, test runs, and
journal/decision records, tagged `[code]`, `[test]`, `[journal]`, or `[inference]`.
**Reference docs:** [HUSBAND-AGENCY-PLAN.md](HUSBAND-AGENCY-PLAN.md);
[D-621-CODE-AGENT-HANDOFF.md](D-621-CODE-AGENT-HANDOFF.md);
[D-618-REASON-EVALUATION-FIX-PROPOSAL.md](D-618-REASON-EVALUATION-FIX-PROPOSAL.md);
`DECISIONS.md` (D-621, D-621a–D-621f); [DRAMA-ENGINE-INTENT.md](DRAMA-ENGINE-INTENT.md).

---

## 0. Executive Summary

- **What works and is verified `[code; test]`:**
  - Solution builds cleanly (`0` errors) and targeted D-621 test suites pass:
    `HusbandWitness|EncounterSeam|HusbandAgencyContent|HusbandStanceBinding|WatcherFollowReservation|ReasonEvaluation`
    **41/41**; `PackValidityTests|PayloadSchemaValidatorTests|SceneBoundaryTests|StateCommitterTests|ViewBuilderTests`
    **310/310**.
  - Core structural pieces landed cleanly: `EngineSettings.husbandWitness` & `husbandInterrupt` schema + UI descriptors
    (`EngineSettings.cs`, `PayloadSchemaValidator.cs`, `DramaKindDescriptors.cs`); `ViewBuilder` holder-only scoping
    for `witness-response` / `observed-interaction`; `CatalogValidator.ValidateReasonCel` fact-arg binding (G12);
    `HusbandStanceBinding` cast-husband parameter (G16); `FactReconciler` Q9 miss guard; `husband.encourage` D-572
    Option A `permits` stance; `facilitate.arrange-to-watch.covert` `content:watch` alignment; `DisplayPretends` /
    `OmTouch` / `publicfacade.*` static attentiveness removal.
- **Verdict — DO NOT COMMIT OR DECLARE DONE YET:**
  - The audit found **14 verified implementation gaps** (**4 Tier-1 showstoppers/critical bugs**, **4 Tier-2
    invariant/contract violations**, **6 Tier-3 precision, test-coverage, and repo-hygiene gaps**).
  - Two Tier-1 bugs (**IG-01** departure witness always returns `null`, and **IG-02** `withdraw('husband')` permanently
    banishes the husband off-stage and breaks `finishresolve.return`) break core gameplay flows at runtime—and **IG-01**
    is the exact root cause of why the code agent's M2A milestone night (`d0e94193`) failed to witness step 11's
    `world.commit.a-private-room` departure.

---

## 1. Tier 1 — Showstoppers & Critical Runtime Bugs (Must Fix Before Acceptance)

### IG-01 (SHOWSTOPPER) — Slice 2 Departure Witness Is Dead Code (Root Cause of M2A `d0e94193`)

- **Evidence `[code; journal]`:**
  - `DramaStepOrchestrator.cs:1093` sets `sceneLocation = selection.SceneLocationId`—which for relocating beats
    (`world.commit.a-private-room`, `brief.slip-away*`) is ALREADY the **destination** room (e.g., `bunkies`).
  - `DramaStepOrchestrator.cs:1212` passes that destination `sceneLocation` into `HusbandWitness.Resolve(...,
    driftState, sceneLocation, ...)`, where `husband.LocationId` and `wife.LocationId` in `driftState` are still the
    **origin** room (e.g., `living-room`).
  - `HusbandWitness.cs:148-174` computes:
    - `sameRoom = string.Equals(husbandLoc, sceneLocationId)` -> `"living-room" == "bunkies"` -> **`false`**;
    - `adjacent` requires `string.Equals(wife.LocationId, sceneLocationId)` -> `"living-room" == "bunkies"` -> **`false`**;
    - `visible` and `audible` both become **`false`** -> `if (!visible && !audible) return null;`.
  - Therefore `HusbandWitness.Resolve` **always returns `null`** on every relocating departure beat, making the entire
    Slice 2 departure-cue branch in `DiscoveryObservation.cs:101-160` unreachable dead code whenever the pair leaves the
    husband's room.
  - `DECISIONS.md` D-621f recorded M2A (`d0e94193`, step 11 `world.commit.a-private-room`) as `"Inconclusive"` with
    *"no witness-response on the step-11 `world.commit.a-private-room` beat, no follow"*. That was this deterministic
    bug, not RNG luck.
- **Why tests missed it `[test]`:** `HusbandWitnessTests.cs` only tested same-room `om.public-banter` / `om.flirt` /
  `world.join-the-party`; zero tests called `HusbandWitness.Resolve` on a relocating beat where `sceneLocationId !=
  wife.LocationId`.
- **Required fix:**
  - On relocation/departure beats (`storylet.Payload.Relocation is not null` or `tags.Contains("content:relocation")`),
    `HusbandWitness.Resolve` must evaluate visibility/audibility against the pair's **origin** location
    (`wife.LocationId` in `driftState`, where they are departing from), not the destination `sceneLocationId`.
  - Keep `DiscoveryObservation.cs:101-160` reading the post-relocation `workingLocations[wife]` (destination) to check
    adjacency/audibility from `husbandLoc` for `loc: <destId>` vs `loc: 'unknown'`.
  - Add unit + orchestrator regression tests: husband + wife + other in `living-room`, `world.commit.a-private-room` /
    `brief.slip-away` relocating to `bunkies` (`sceneLocationId = "bunkies"`), asserting non-null `HusbandWitness` +
    committed `observed-interaction{kind: 'departure', loc}` + eligible grounded `conceal.watcher.follow`.

### IG-02 (SHOWSTOPPER) — `withdraw('husband')` Permanently Banishes the Husband Off-Stage & Breaks `finishresolve.return`

- **Evidence `[code]`:**
  - `CelEffects.cs:296-309` implements `withdraw('husband')` (authored on `facilitate.give-the-room.md`, `.eager.md`,
    `.reluctant.md`, and `facilitate.retire-early.md`) as `moves.Add(new MoveUpdate(agentId, null))`, setting
    `husband.LocationId = null`.
  - `StateCelView.cs:279` defines `IsPresent(agentId)` as `agent.LocationId is not null`.
  - No storylet or world pass restores an agent from `LocationId = null`. Immediately after `give-the-room*` or
    `retire-early`:
    1. `present(husband)` becomes **`false`** for the rest of the session;
    2. `content/drama/Storylet/finishresolve.return.md:16` requires `present(husband)` and runs
       `move_to('wife', 'husband')` (which throws `DRAMA-CEL-003` when target has no location) — **permanently breaking
       the wife's post-finish return**;
    3. Every `husband.*`, `facilitate.*`, `HusbandWitness.Resolve`, and `DiscoveryObservation.Apply` permanently
       stops working.
  - M2B/M3B (`5c47257c`, 12 steps) only escaped crashing because it ended before reaching `finishresolve.return`.
- **Why tests missed it `[test]`:** No test ran `give-the-room` / `retire-early` through `StateCommitter` and checked
  `present(husband)` or `finishresolve.return` eligibility afterward.
- **Required fix:**
  - Replace `MoveUpdate(agentId, null)` with a real location move to **another authored room in the scenario** different
    from the pair's current room (e.g., an adjacent/shared room via `LocationMap`, or his own room / guest-room for
    `retire-early`, never `null`). Fail explicitly (`DRAMA-CFG-002`) only if a scenario has only one room.
  - Keeps `present(husband) == true`, sets `AffairContext.HusbandVisible == false` (no longer co-located), and keeps
    `finishresolve.return` (`move_to('wife', 'husband')`) working.
  - Add a commit/lifecycle regression test: `facilitate.give-the-room` -> husband moves to a distinct valid room ->
    `present(husband)` is true -> `together(husband, wife)` is false -> `finishresolve.return` preconditions pass.

### IG-03 (CRITICAL) — Session-Wide `no-watch` CEL Lock & Unscoped Departure Cue in Follow/Trail

- **Evidence `[code]`:**
  1. **Session-wide `no-watch` contradicts R9 encounter-scoping:** `conceal.watcher.follow.md`, `.hunting.md`,
     `.ashamed.md`, `conceal.watcher.trail.md`, and `facilitate.arrange-to-watch.covert.md` all include
     `and not exists(fact('facilitated', {a: husband, mode: 'no-watch'}))` in CEL `preconditions`. Because
     `exists(fact(...))` is session-wide, a single `give-the-room` or `look-away` in Encounter 1 **permanently locks
     out all watcher/follow/covert-watch beats for the rest of the night**, making the encounter-scoped
     `StoryletSelector.ApplyNoWatchExclusion` (`StoryletSelector.cs:6162`) redundant/dead on Encounter 2+.
  2. **Broken CEL precedence & unscoped `observed-interaction`:** `conceal.watcher.trail.md:16` writes
     `(exists(fact('observed-interaction', {a: husband, b: wife, kind: 'departure'})) or exists(fact('slipped-away', {a: wife})) and (...return check...))`.
     Because `and` binds tighter than `or`, an old `observed-interaction{kind: 'departure'}` from Encounter 1 (even with
     `loc: 'unknown'` or after `aftermath{kind: 'return'}`) satisfies `trail` forever.
  3. **Unscoped `HasPerceivedDepartureCue`:** `StoryletSelector.cs:6252-6296` scans **every** fact in session history
     without bounding to the current encounter / latest `aftermath{kind: 'return'}` or `scene-close`. One perceived
     departure in Encounter 1 satisfies `follow` and `trail` for every subsequent unperceived departure in later
     encounters.
- **Required fix:**
  - Remove session-wide `not exists(fact('facilitated', {a: husband, mode: 'no-watch'}))` from those 5 storylets' CEL
    preconditions and let encounter-scoped `ApplyNoWatchExclusion` (extended to cover `facilitate.arrange-to-watch.covert`)
    be the single decision path.
  - Scope `HasPerceivedDepartureCue` and `WatcherTrailCue.Pending` to cues committed **since the latest `scene-close` /
    `aftermath{kind: 'return'}`** (preserving D-582) and require `loc != 'unknown'`.
  - Add multi-encounter regression tests: Encounter 1 `no-watch` does NOT block Encounter 2 watching; Encounter 1
    perceived departure does NOT satisfy Encounter 2 unperceived departure.

### IG-04 (CRITICAL) — Inverted Sign on `reason.neglect` in Slice 3b Storylets (D-621c Defect)

- **Evidence `[code]`:**
  - `brief.slip-away.md`, `cover.pair.take.md`, `display.bend.md`, and `display.kneel.md` all **subtract**
    `reason(wife, 'reason.neglect').progress` (`- 5 * (...)` / `- 4 * (...)`), recorded in `DECISIONS.md` D-621c as
    `reason.neglect -`.
  - `content/drama/ReasonDefinition/reason.neglect.md` ("She wants attention she is not getting") and
    `D-618-REASON-EVALUATION-FIX-PROPOSAL.md` §1 define `reason.neglect` as a **positive transgression motive**
    (aligned with D-295/D-297 frustration). Subtracting it makes a neglected wife **less** likely to display, take
    cover, or slip away.
- **Required fix:**
  - Flip the sign of `reason.neglect` from `-` to `+` in `brief.slip-away.md`, `cover.pair.take.md`, `display.bend.md`,
    and `display.kneel.md`, append a superseding note in `DECISIONS.md`, and add an interest-sensitivity test asserting
    higher `reason.neglect` raises wife display/route interest.

---

## 2. Tier 2 — Invariant & Contract Violations

### IG-05 (HIGH — I-01 No-Fallback Violation) — `StateCelView.ReasonValue` Silent Zero Fallback (D-621d)

- **Evidence `[code]`:**
  - `StateCelView.cs:155-166` replaced `throw RuntimeError($"agent '{agentId}' has no reason track '{reasonId}'.")`
    with silent `progress => 0m`, `active => false` (agent decision D-621d).
  - Violates `drama-engine.instructions.md` Hard Rule #1 (No fallback / fail fast on missing config/state) and hides
    storylet typos (e.g., `reason(wife, 'reason.permision')` silently evaluates to `0m` instead of throwing
    `DRAMA-CEL-003`).
- **Required fix:**
  - Flag D-621d for operator review/veto. Preferred no-fallback fix: validate every `reason(role, '<id>')` literal
    against pinned `ReasonDefinition` catalog entries in `CatalogValidator`, initialize all defined reason tracks in
    genesis/fixtures, and restore fail-fast `RuntimeError` in `StateCelView.ReasonValue`.

### IG-06 (HIGH — I-04 RNG Violation, Dead UI Knob, & Headless Crash) — `ApplyHusbandInterruptEvent`

- **Evidence `[code]`:**
  1. **Un-journaled RNG draw (I-04 violation):** `StoryletSelector.cs:6121-6123` draws directly from
     `RandomStreams.Draw(..., request.StepIndex)` without recording an `RngDraw` in `SelectionResult.Draws` /
     `StepPlan.Draws` and without advancing a stream draw index (`NextIndex`).
  2. **Dead UI setting:** `EngineSettings.husbandInterrupt.obliviousPerceptivenessCeiling` is authored, validated, and
     shown in `DramaKindDescriptors.cs:704`, but **never read in C#** (`husband.interrupt-unaware.md` still hardcodes
     `perceptiveness <= 30`). Editing the ceiling in the UI has zero runtime effect.
  3. **Silent fallback & missing proximity factor:** `StoryletSelector.cs:6111` falls back via
     `?? request.Setup?.Environments?.LastOrDefault()` (I-01); `AffairPlacement.PresenceFor` (named in R2) is unused.
  4. **`HeadlessSimulator` crash:** `HeadlessSimulator.cs:397` constructs `SelectionRequest` without
     `HusbandInterruptPolicy`; any headless run with an oblivious husband throws `DRAMA-CFG-002` at
     `StoryletSelector.cs:6066`.
  5. **`AgentDirector` unaligned fallback:** Neither `agenda:oblivious` nor `content:interrupt` is mapped in
     `AgentPolicy.HusbandAlignment` (`AgentPolicy.cs:543`), so an oblivious husband (`urgency <= 0.20`) scores
     `0.20 * 0.20 = 0.04 < DefaultThreshold (0.15)` and `AgentDirector` logs an empty proposal falling back to the
     selector draw instead of cleanly recognizing the reserved interrupt event.
- **Required fix:**
  - Thread `draws` + a dedicated stream draw index into `ApplyHusbandInterruptEvent` and journal `new RngDraw(...)`.
  - Enforce `perceptiveness <= policy.ObliviousPerceptivenessCeiling` in C# (replacing or syncing the static `<= 30`).
  - Remove `?? LastOrDefault()`; pass `HusbandInterruptPolicy` in `HeadlessSimulator.cs` (and any preview callers);
    incorporate `AffairPlacement.PresenceFor` (e.g., `Absent`/`Unknown` cannot walk in) and ensure `AgentDirector`
    handles reserved interrupt events cleanly.

### IG-07 (HIGH) — Double `facilitated` Effects Double-Pay `reason.permission`

- **Evidence `[code]`:**
  - `facilitate.give-the-room.md`, `.eager.md`, `.reluctant.md`, and `facilitate.retire-early.md` each emit **two**
    `facilitated` facts on one beat (`mode: 'arranged'` AND `mode: 'no-watch'`). `facilitate.look-away*.md` emits both
    `mode: 'suggested'` AND `mode: 'no-watch'`.
  - `content/drama/ReasonDefinition/reason.permission.md:17` pays `+8` per `facilitated` fact matching
    `(mode == 'arranged' or mode == 'no-watch' or mode == 'asked')`, plus `+6` for `opportunity-change{why:
    'husband-left'}`. One `give-the-room` beat therefore pays `8 + 8 + 6 = +22` instead of `+14`.
- **Why tests missed it `[test]`:** `ReasonEvaluationTests.CompersionNoWatchFacilitation_ActivatesAndPaysReasonPermission`
  fed one synthetic `facilitated` fact instead of the real storylet's effects.
- **Required fix:**
  - Emit a single `facilitated` fact per beat (`mode: 'no-watch'` for compersion no-watch beats, or add a dedicated
    `watch: 'no'` arg rather than duplicating the fact), and add a test executing `facilitate.give-the-room.md`'s real
    effects into `ReasonEvaluation`.

### IG-08 (HIGH) — `reason.husband.voyeur` Activates on Oblivious `misses`

- **Evidence `[code]`:**
  - `content/drama/ReasonDefinition/reason.husband.voyeur.md:16`:
    `"entry": "exists(fact('witness-response', {a: husband})) or exists(fact('facilitated', {a: husband, mode: 'watched'}))"`,
    `"exit": "agent(self).disposition.voyeurism < 20"`.
  - Because `witness-response` is written on **every** miss (`perception: 'misses'`), any husband with `voyeurism >= 20`
    (such as `husband.caring` 20–40 or `husband.watchful` 15–35) activates `reason.husband.voyeur` the moment he
    **misses** a public beat!
- **Required fix:**
  - Gate `reason.husband.voyeur` entry on `agent(self).disposition.voyeurism >= 45 and (exists(fact('witness-response',
    {a: husband, perception: 'sees'})) or exists(fact('witness-response', {a: husband, perception: 'heard'})) or
    exists(fact('facilitated', {a: husband, mode: 'watched'})) or exists(fact('watch-response', {a: husband})))`, and
    add `confronts` to `exit`. Add a test proving an oblivious/caring miss does NOT activate `reason.husband.voyeur`.

---

## 3. Tier 3 — Precision, Edge-Case, Test-Coverage & Hygiene Gaps

### IG-09 (MEDIUM-HIGH) — `EncounterSeam` Bounding, S1->S2 `no-watch` Drop & S3 Open-Act Block

- **Evidence `[code]`:**
  1. **S1/S2 one-move bound checks only `facilitated` (`EncounterSeam.cs:115, 134`):** If the husband plays
     `husband.encourage`, `husband.watchful`, `husband.confront`, or `stag.joins` (none write `facilitated`), S1/S2
     stays open indefinitely—violating R3's one-per-scene / one-per-encounter bound.
  2. **S1 `no-watch` wiped by S2 `scene-open` (`EncounterSeam.cs:58, 179`):** `LatestSceneBoundaryStep` uses
     `Math.Max(lastClose + 1, latestOpen)`. A `facilitate.give-the-room` (`mode: 'no-watch'`) played at S1 (step 5) is
     dropped as soon as `scene-open` lands at step 6 (`5 < 6`), re-enabling `conceal.watcher.*`.
  3. **S3 zeroed by `ApplyLadderOwnsTheOpenAct` (`StoryletSelector.cs:2208`):** `husbandSeamOpen` checks ONLY
     `EncounterSeamKind.S2EncounterOpen`, not `S3Departure`, so at S3 non-follow moves (`give-the-room`, `retire-early`,
     `look-for-wife`) are still zeroed by `encounter:the-open-act-owns-the-beat`.
  4. **`IsHusbandMove` (`EncounterSeam.cs:37-54`):** Omits `agenda:couple-time` and `agenda:guard`, and `HasFreshDepartureCue`
     (`EncounterSeam.cs:160`) does not check `loc != 'unknown'`.
- **Required fix:**
  - Track S1/S2 husband-move consumption by any committed husband-initiated step (via `Recent` / journaled step role)
    since the boundary, not `facilitated` alone.
  - Anchor `HasNoWatchMarker` at `lastClose + 1` (survives `scene-open`, clears on `scene-close`).
  - Exempt `S3Departure` husband moves in `ApplyLadderOwnsTheOpenAct` when `ApplyWatcherFollowReservation` did not
    reserve the beat.

### IG-10 (MEDIUM-HIGH) — `HusbandWitness` Sightline Bypass, `om.touch` Not Excluded, & `BeliefWriter` Repetition

- **Evidence `[code]`:**
  1. **`om.touch` & `publicfacade.under-cover*` NOT excluded (`HusbandWitness.cs:60-66`):** `CoveredActTags` only checks
     `"ladder"`, `"finish"`, `"content:display"`, `"display:witness"`. `om.touch` (`publicContact: "Covered"`) carries
     none of those tags, so `HusbandWitness` can resolve `sees` on his hand under the cover—contradicting `om.touch.md`'s
     mustNot `"the husband seeing the touch"` and D-534.
  2. **`RoomGraph` sightline bypassed (`HusbandWitness.cs:161`, `DiscoveryObservation.cs:228-234`):** `visible` checks
     bare `sameRoom` without consulting `DiscoveryObservation.HasVisualSightline`, and `DiscoveryObservation` overwrites
     `how` whenever `HusbandWitness` resolved non-miss.
  3. **No compersion response axis (`HusbandWitness.cs:339-381`):** Hardcoded `WatcherPass.*` constants remain; a
     caring-swinger husband (`compersion = 88`, `acceptance = 30`) falls through to `ResponsePretends` instead of a
     compersion/give-space response (and never triggers `reason.husband.compersion`'s `response: 'does-not-care'` rule).
  4. **Unbounded generic lines in `BeliefWriter.cs:87-119`:** Emits bare `"You saw Becky with Dean."` / `"You were
     present but did not notice a moment..."` with no beat/place detail, no deduplication, and no recency cap across
     `PerceivedHistory`.
- **Required fix:**
  - Exclude any storylet with `PublicContact == "Covered"`, `ActRungs.CodeOf(...) != null`, or `publicfacade.under-cover*`
    from `HusbandWitness`.
  - Consult `DiscoveryObservation.HasVisualSightline` when the room has a complete `RoomGraph`.
  - Enrich `BeliefWriter` witness lines with beat/place context and deduplicate/cap recent witness entries.

### IG-11 (MEDIUM) — `SceneBoundary.CloseReason` Short-Circuits `RoomInterruption` on Covered Facade Interrupts

- **Evidence `[code]`:**
  - `SceneBoundary.cs:1215-1218` (`CloseReason`): `if (AnyNamesPair(request.StepFacts, "interrupted", pair)) return CoverFact(pair, request) is null ? InterruptionReason : null;`
  - When a `cover` fact exists, returning `null` immediately skips `RoomInterruption(pair, request)` (`:1244`), so even
    a **`clear` D-239 sightline** on the arriving husband's vantage fails to close the scene—contradicting R2 (*"Facade
    holds cover / checks sightline"*) and disagreeing with `PolicyCloseReason` (`:1001-1007`), which falls through to
    `RoomInterruption`.
- **Required fix:**
  - Match `PolicyCloseReason`: only `return InterruptionReason;` when `CoverFact(pair, request) is null`, otherwise fall
    through to `RoomInterruption(pair, request)` so `clear` sightlines close and `partial`/`blocked` hold cover.

### IG-12 (MEDIUM) — `ReleaseStaleHusbandConcealment` Hardcoded IDs & D-321/D-336 `watch-response` Still Session-Wide

- **Evidence `[code]`:**
  1. `StateCommitter.cs:1279-1282`: `IsOpenHusbandBeat` hardcodes 6 IDs (`watchful`, `keeps-it-secret`, `couple-time`,
     `check-in`, `encourage`, `facilitate.give-the-room*`), omitting `husband.interrupt-unaware`, `husband.look-for-wife`,
     `husband.hears-something`, `husband.confront`, `husband.reveals`, `facilitate.look-away*`, `facilitate.retire-early`,
     `facilitate.ask-for-it`, `facilitate.encourage-him`, and `stag.*`.
  2. `husband.look-for-wife.md` & `husband.hears-something.md`: `not (count(fact('scene-open', {})) > count(fact('scene-close', {})) and exists(fact('watch-response', {a: husband})))`
     uses session-wide `exists(watch-response)`, permanently locking both search beats out of **every** future open
     encounter after Encounter 1 has a `watch-response`.
- **Required fix:**
  - Replace the hardcoded ID list in `IsOpenHusbandBeat` with structural role/tag matching (`Initiator.Role == "husband"`
    and not `conceal.watcher.*`, not `watch.*`, not `facilitate.arrange-to-watch*`).
  - Scope `watch-response` in `husband.look-for-wife.md` and `husband.hears-something.md` to the current open encounter:
    `beats_since(fact('watch-response', {a: husband}), none: 9999) <= beats_since(fact('scene-open', {}), none: 9999)`.

### IG-13 (MEDIUM) — Missing Required Unit & Live Verification Coverage

- **Evidence `[test; journal]`:**
  - Missing targeted tests required by `HUSBAND-AGENCY-PLAN.md` §15:
    1. Relocating departure beat witness (`sceneLocationId != wife.LocationId`) -> `observed-interaction{kind: 'departure'}` -> grounded `follow` (IG-01).
    2. `facilitate.give-the-room` / `retire-early` -> `present(husband)` stays true -> `finishresolve.return` succeeds (IG-02).
    3. Multi-encounter `no-watch` expiry & departure cue scoping (IG-03).
    4. Slice 3b `reason.neglect` positive interest lift (IG-04).
    5. `ApplyHusbandInterruptEvent` RNG draw journaled + `ObliviousPerceptivenessCeiling` honored + `HeadlessSimulator` non-throw (IG-06).
    6. Real `facilitate.give-the-room.md` effects -> single `reason.permission` payment (IG-07).
    7. Oblivious/caring miss does NOT activate `reason.husband.voyeur` (IG-08).
    8. `om.touch` excluded from `HusbandWitness` (IG-10).
    9. `FactReconciler` Q9 miss discard (`HusbandWitnessMissReason`) unit test.
    10. `RetryProseAsync` verbatim `HusbandWitness` reuse & multi-other-man (`other2`) test.
    11. `CatalogValidator.ValidateReasonCel` rejecting undeclared fact args and accepting declared ones.
  - Live milestone M2A (`d0e94193`) was Inconclusive because of IG-01; live M2B/M3B (`5c47257c`) stopped before
    `finishresolve.return` (masking IG-02). Both require re-verification after fixes.

### IG-14 (LOW-MEDIUM) — Repo Hygiene, `.gitignore`, Line-Ending Churn & Stale Descriptions

- **Evidence `[code]`:**
  1. Untracked `.acl-reports/acl-report-fc983f69cedc4217a9727d6f8f4d26a0.jsonl` is not ignored by `.gitignore` (which
     ignores `.acl-recovery/` on line 9 but omits `.acl-reports/`).
  2. Full-file CRLF/LF line-ending churn on `DRAMA-BACKLOG.md` (12,886 diff lines vs 104 actual lines) and
     `DECISIONS.md` (1,058 diff lines vs 172 actual lines), plus LF warnings on `reason.permission.md`,
     `ReasonEvaluationTests.cs`, and 11 spec markdown files.
  3. Stale markdown `## Description` headers: `facilitate.arrange-to-watch.covert.md` still says `voyeurism >= 55` /
     `accepted` (copy-pasted from open-stag); `world.commit.a-private-room.md` and `brief.slip-away.md` descriptions
     still describe unconditional hidden/unexplained exits.
  4. Untracked `D-621-CODE-AGENT-HANDOFF.md` in `specs/Planning/B-170-rp-engine-holistic-analysis/` (confirm whether to
     commit as session record or keep excluded).

---

## 4. Operator-Vetoable Agent Decisions & Replacement Rulings (D-621b–D-621f)

| Decision | Summary | Audit Action |
|---|---|---|
| **D-621b** (`husbandWitness` & `husbandInterrupt` values) | `0.5/0.5`, floor `40`; interrupt `0.05 / +0.10 / +0.05 / +0.10 / <=30` | **Keep (with condition)** — wire `obliviousPerceptivenessCeiling` in C# and journal the `husband-interrupt` RNG draw (IG-06). |
| **D-621c** (Slice 3b 9-storylet mapping) | `reason.permission +`, `reason.neglect -`, husband reasons `+` | **Amend** — flip `reason.neglect` sign from `-` to `+` (IG-04). |
| **D-621d** (`StateCelView` zero fallback + `withdraw(null)`) | Silent `0m`/`false` on missing reason track; `withdraw` sets `LocationId = null` | **Veto both** — restore fail-fast `StateCelView` + validator check (IG-05), and use room-to-room withdrawal instead of `null` (IG-02). |
| **D-621e** (`ignoreProsePresenceMoves` on route openers) | Drops prose `moved` facts on `plan.Brief.SceneOpens` | **Keep** as minimal unblock while D-622 (extractor misattribution) is tracked separately. |
| **D-621f** (status "implementation landed") | Claims Slices 1–5 + 3b complete | **Veto closure** — hold in `debugging` / `in-progress` until IG-01..IG-14 and fresh M2A + M3B nights pass. |

### 4.1 Concrete Replacement Decisions (ready to append to `DECISIONS.md`)

1. **Veto `D-621d` (Part 1) — Restore fail-fast `StateCelView.ReasonValue` (IG-05):**
   - **Instead of:** Silently returning `0m`/`false` when `agentId|reasonId` is absent from `state.Reasons`
     (`[code]` `StateCelView.cs:155-166`).
   - **Replacement decision:**
     1. Restore fail-fast `DRAMA-CEL-003` in `StateCelView.ReasonValue` (preserves I-01 No Fallbacks and catches
        storylet CEL typos immediately).
     2. Validate every `reason(role, '<id>')` literal in `CatalogValidator` against the pinned `ReasonDefinition`
        entries and their `SubjectRole` so invalid ids fail `PackValidityTests` at build/pack time.
     3. Initialize authored reason tracks in `DramaFixtures` for tests loading real pack storylets (live sessions on
        pack `2.0.46+` already create all matching tracks at genesis via `GenesisDraftBuilder.BuildReasons:1603`, and
        older sessions stay pinned to their old packs).

2. **Veto `D-621d` (Part 2) — Room-to-room husband withdrawal, never `LocationId = null` (IG-02):**
   - **Instead of:** `withdraw('husband')` emitting `MoveUpdate(husbandId, null)` (`[code]` `CelEffects.cs:296-309`),
     which sets `present(husband) == false` (`StateCelView.cs:279`) and permanently breaks `finishresolve.return`
     (`move_to('wife', 'husband')`) and all subsequent husband beats.
   - **Replacement decision:**
     - `withdraw('husband')` moves the husband to **another authored room in the scenario** different from the pair's
       current room, deterministically selected from `LocationMap`:
       - For `facilitate.give-the-room*`: an adjacent/shared common room (`ownerRole == shared` or lowest privacy,
         excluding the pair's current room).
       - For `facilitate.retire-early`: the couple/husband bedroom (`ownerRole == couple` when not the pair's current
         room, else another non-pair room).
       - If a scenario authors only one room (no other room exists), fail loudly with `DRAMA-CFG-002` — never fall back
         to `null`.
     - **Outcome:** `present(husband)` stays `true`, `AffairContext.HusbandVisible` and `together(husband, wife)` become
       `false` (the room is genuinely theirs), and `finishresolve.return` (`move_to('wife', 'husband')`) works normally.

3. **Amend `D-621c` — Flip `reason.neglect` sign to positive (`+`) (IG-04):**
   - **Instead of:** Subtracting `reason(wife, 'reason.neglect').progress` (`- 5 *` / `- 4 *`) on `brief.slip-away.md`,
     `cover.pair.take.md`, `display.bend.md`, and `display.kneel.md`.
   - **Replacement decision:** Flip `reason.neglect` to **positive (`+`)** on all four storylets (`+ 5 *` on
     `brief.slip-away` and `cover.pair.take`; `+ 4 *` on `display.bend` and `display.kneel`) so rising neglect ("she
     wants attention she is not getting") raises interest in displays, cover, and slipping away—matching
     `reason.neglect.md`, `D-618-REASON-EVALUATION-FIX-PROPOSAL.md` §1, and D-295/D-297.

4. **Veto `D-621f` — Hold D-621 in `debugging` / `in-progress`:**
   - **Instead of:** Declaring D-621 Slices 1–5 + 3b complete while M2A (`d0e94193`) failed to witness departure
     (IG-01) and M3B (`5c47257c`) stopped before `finishresolve.return` (IG-02).
   - **Replacement decision:** Hold D-621 in `debugging` / `in-progress` until IG-01..IG-14 are resolved, all 11
     missing targeted regression tests pass, and fresh-seed **M2A** (witnessed departure -> grounded follow) and
     **M3B** (`give-the-room` -> encounter finish -> `finishresolve.return`) live verification nights succeed.

5. **Keep (with conditions) + `.gitignore` hygiene:**
   - **Keep `D-621b`** (`husbandWitness` `0.5/0.5`, floor `40`; `husbandInterrupt` `0.05 / +0.10 / +0.05 / +0.10 /
     <=30`) on condition that `obliviousPerceptivenessCeiling` is enforced in C# and the `husband-interrupt` RNG draw is
     journaled (IG-06).
   - **Keep `D-621e`** (`ignoreProsePresenceMoves` on route openers) as the minimal unblock while D-622 tracks
     extractor misattribution separately.
   - **`.gitignore` (IG-14):** Add `.acl-reports/` next to `.acl-recovery/` in `.gitignore` so generated ACL reports
     stay untracked.

---

## 5. Recommended Remediation Order (Single Forward-Only Pass)

1. **Fix Tier-1 showstoppers first:** IG-01 (origin location in `HusbandWitness.Resolve` for departure beats), IG-02
   (room-to-room husband withdrawal instead of `LocationId = null`), IG-03 (encounter-scoped `no-watch` & departure cue),
   IG-04 (`reason.neglect` `+` sign).
2. **Fix Tier-2 invariant/contract violations:** IG-05 (no-fallback `StateCelView` + `CatalogValidator` reason-id
   validation), IG-06 (journal `husband-interrupt` RNG draw, honor `ObliviousPerceptivenessCeiling`, fix
   `HeadlessSimulator`, remove `LastOrDefault` fallback), IG-07 (single `facilitated` fact per beat), IG-08
   (`reason.husband.voyeur` entry guard).
3. **Fix Tier-3 precision gaps:** IG-09 (`EncounterSeam` bounds, S1->S2 `no-watch`, S3 exemption), IG-10 (`om.touch`
   exclusion, `RoomGraph` sightline, `BeliefWriter` context/cap), IG-11 (`SceneBoundary.CloseReason` fall-through),
   IG-12 (structural `IsOpenHusbandBeat`, current-encounter `watch-response` in search beats).
4. **Add the 11 missing targeted tests (IG-13)**, re-manifest `content/drama/pack.json` (bump version), run
   `helpers/dbq.ps1 drama-seed` on `dev.db` only, fix stale descriptions + add `.acl-reports/` to `.gitignore` +
   normalize line endings (IG-14), update same-pass docs (`DRAMA-BACKLOG.md`, `HOLISTIC-STATE`, `DECISIONS.md`,
   `HUSBAND-AGENCY-PLAN.md`, `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7), and run fresh-seed **M2A** (departure witness ->
   grounded follow) and **M3B** (`give-the-room` -> encounter finish -> `finishresolve.return`) live verification nights.

---

## 6. Coding-Agent Remediation Handoff (Self-Contained Execution Brief)

You are the coding agent remediating **D-621 — Husband Agency** on the current uncommitted working tree in
`D:\src\DreamGenClone`. **All work is specified in this document.** Treat **§4.1** as the operator's binding
replacement rulings for `D-621c`, `D-621d`, `D-621f`, `D-621b`, `D-621e`, and `.gitignore`. Execute **W1 -> W14** in
one forward-only pass until every work item, targeted test, pack seed, doc update, and milestone night (M2A + M3B) is
verified.

### 6.1 Mandatory First Reads & Binding Rules

1. Read `AGENTS.md`, `DRAMA-ENGINE-INTENT.md`, `DECISIONS.md` (D-621..D-621f), `HUSBAND-AGENCY-PLAN.md` (§9.3/§15),
   and `DreamGenClone.SessionHarness/README.md` (before running M2A/M3B).
2. **Forward-only edits only:** NEVER run `git restore`, `git checkout --`, `git reset --hard`, or `git stash`.
3. **No fallbacks (I-01):** Never introduce `?? <literal>`, default values, or silent empty catches. Missing/invalid
   config or state fails loudly (`DRAMA-CFG-002` / `DRAMA-CEL-003`).
4. **No converter edits (D-002):** Edit `content/drama/**` only; do NOT touch migration converters without explicit
   operator permission.
5. **Never touch the running web app:** Do not kill `dotnet`, stop/start, publish, or restart the web app.
6. **Targeted tests only:** Never run the full `DreamGenClone.Tests` suite. Run only the targeted `--filter` commands
   in §6.3 and report any unrelated pre-existing reds separately.
7. **Database safety:** Re-manifest `content/drama/pack.json` (bump `2.0.46` -> `2.0.47`) and run
   `helpers/dbq.ps1 drama-seed` against `DreamGenClone.Web/data/dreamgenclone.dev.db` ONLY — NEVER touch
   `dreamgenclone.snapshot.db`.
8. **Decision protocol (D-621a):** Do not stop to ask on minor details not covered below; pick the best
   codebase-consistent approach, append an `"agent decision — operator-vetoable"` entry in `DECISIONS.md`, and keep
   going.
9. **Tag every claim** `[code]` / `[test]` / `[journal]` / `[inference]`.

### 6.2 File-by-File Work Breakdown (W1–W14)

- [x] **W1 (IG-01 — Showstopper: Departure Witness Origin Room):**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/HusbandWitness.cs` (`Resolve`, lines ~148–174): when
    `storylet.Payload.Relocation is not null` or `tags.Contains("content:relocation", StringComparer.Ordinal)`, evaluate
    `sameRoom` / `adjacent` / `visible` / `audible` against the pair's **origin** place (`wife.LocationId` in `state`),
    NOT the post-relocation destination `sceneLocationId`. Keep non-relocating beats using `sceneLocationId`.
  - Verify `DreamGenClone.Domain/RolePlay/Drama/Journal/DiscoveryObservation.cs:101-160` still reads post-relocation
    `workingLocations[wife]` (destination) to set `loc: <destId>` (adjacent/visible/audible) vs `loc: 'unknown'`.
  - Add regression tests in `HusbandWitnessTests.cs`: husband+wife+other in `living-room`,
    `world.commit.a-private-room` & `brief.slip-away` with `sceneLocationId = "bunkies"` -> non-null `HusbandWitness`
    decision -> `DiscoveryObservation.Apply` commits `observed-interaction{kind: 'departure', loc}` -> grounded
    `conceal.watcher.follow` eligible.

- [x] **W2 (IG-02 — Showstopper / Veto D-621d Part 2: Room-to-Room `withdraw`):**
  - `DreamGenClone.Domain/RolePlay/Drama/Cel/CelEffects.cs`: add `public LocationMap? Locations { get; init; }` to
    `EffectContext` (lines ~10–18); populate `Locations = input.Locations` in `StateCommitter.cs:241` (and any other
    `EffectContext` construction sites that execute storylet effects).
  - Replace `ApplyWithdraw` (`CelEffects.cs:296-309`): instead of `MoveUpdate(agentId, null)`, resolve another authored
    room in `context.Locations` different from `state.LocationOf(agentId)` (supporting optional second mode arg, e.g.,
    `withdraw('husband', 'bedroom')` for `retire-early` preferring `ownerRole == couple` if not the pair's room, and
    default `withdraw('husband')` for `give-the-room*` preferring an adjacent/shared common room `ownerRole == shared` or
    lowest privacy != pair's room). Throw `DRAMA-CFG-002` / `DRAMA-CEL-003` if `context.Locations` is null or no other
    authored room exists — NEVER emit `null`.
  - Update `facilitate.retire-early.md` (if using the `'bedroom'` hint) and verify `facilitate.give-the-room*.md`.
  - Add regression test in `StateCommitterTests.cs`: commit `facilitate.give-the-room` and `facilitate.retire-early` ->
    husband `LocationId` is a distinct valid room (not null), `present(husband)` is `true`, `together(husband, wife)` is
    `false`, and `finishresolve.return.md` preconditions evaluate `true` after finish + resolve.

- [x] **W3 (IG-03 — Encounter-Scoped `no-watch` & Departure Cue):**
  - Remove session-wide `and not exists(fact('facilitated', {a: husband, mode: 'no-watch'}))` from CEL `preconditions`
    in `conceal.watcher.follow.md`, `.hunting.md`, `.ashamed.md`, `conceal.watcher.trail.md`, and
    `facilitate.arrange-to-watch.covert.md`.
  - Extend `StoryletSelector.ApplyNoWatchExclusion` (`StoryletSelector.cs:6162-6186`) to exclude
    `facilitate.arrange-to-watch.covert` alongside `conceal.watcher.*` and `watch.*` for the current encounter cycle.
  - Fix CEL operator precedence in `conceal.watcher.trail.md` (`((exists(observed-interaction...) or exists(slipped-away...)) and (...return check...))`).
  - Scope `StoryletSelector.HasPerceivedDepartureCue` (`StoryletSelector.cs:6252-6296`) and `WatcherTrailCue.Pending`
    (`WatcherTrailCue.cs:66-85`) to cues committed **since the latest `scene-close` or `aftermath{kind: 'return'}`**
    (preserving D-582) with `loc != 'unknown'`.
  - Add multi-encounter tests in `EncounterSeamTests.cs` / `WatcherFollowReservationTests.cs`: Encounter 1 `no-watch`
    does NOT block Encounter 2 watching; Encounter 1 departure cue does NOT unlock Encounter 2 unperceived departure.

- [x] **W4 (IG-04 — Amend D-621c: Flip `reason.neglect` Sign to `+`):**
  - Flip `- 5 *` / `- 4 *` to `+ 5 *` / `+ 4 *` for `reason(wife, 'reason.neglect').progress` in
    `content/drama/Storylet/brief.slip-away.md`, `cover.pair.take.md`, `display.bend.md`, and `display.kneel.md`.
  - Add a test in `HusbandAgencyContentTests.cs` evaluating `brief.slip-away` and `display.bend` interest at
    `reason.neglect = 0` vs `80`, asserting higher neglect produces strictly higher interest.

- [x] **W5 (IG-05 — Veto D-621d Part 1: Restore Fail-Fast `StateCelView.ReasonValue`):**
  - `DreamGenClone.Domain/RolePlay/Drama/State/StateCelView.cs:155-166`: restore
    `throw RuntimeError($"agent '{agentId}' has no reason track '{reasonId}'.");` (remove silent `0m`/`false` fallback).
  - `DreamGenClone.Domain/RolePlay/Drama/Catalog/CatalogValidator.cs`: validate every `reason(role, '<id>')` call in
    storylet CEL against pinned `ReasonDefinition` entries (id exists + `SubjectRole` matches role).
  - Update `DreamGenClone.Tests/RolePlay/Drama/DramaFixtures.cs` (and any affected test fixture) so fixtures that
    evaluate real pack storylets initialize the authored `ReasonTrack` entries cleanly.
  - Add tests: missing reason track throws `DRAMA-CEL-003`; typo'd `reason(wife, 'reason.does-not-exist')` fails
    `CatalogValidator`.

- [x] **W6 (IG-06 — `ApplyHusbandInterruptEvent` RNG Journaling, UI Ceiling, & Headless Parity):**
  - `StoryletSelector.cs` (`SelectionRequest`, `TrySelect`, `ApplyHusbandInterruptEvent:6047-6144`):
    1. Add `long HusbandInterruptDrawIndex = 0` to `SelectionRequest`; pass `draws` into `ApplyHusbandInterruptEvent`;
       draw with `request.HusbandInterruptDrawIndex` and append
       `draws.Add(new RngDraw(HusbandInterruptStream, request.HusbandInterruptDrawIndex, draw, "husband-interrupt"))`.
       Feed `NextIndex(driftState, StoryletSelector.HusbandInterruptStream)` from `DramaStepOrchestrator.cs` and
       `StreamIndex(state, StoryletSelector.HusbandInterruptStream)` from `HeadlessSimulator.cs`.
    2. Enforce `husband.Dims["disposition.perceptiveness"] <= policy.ObliviousPerceptivenessCeiling` inside
       `ApplyHusbandInterruptEvent` (and replace static `<= 30` in `husband.interrupt-unaware.md` or validate parity so
       changing the UI knob actually changes eligibility).
    3. Remove `?? request.Setup?.Environments?.LastOrDefault()` silent fallback (`StoryletSelector.cs:6111`); use
       `AffairPlacement.PresenceFor` so `Absent`/`Unknown` husbands do not interrupt.
    4. Pass `HusbandInterruptPolicy` in `HeadlessSimulator.cs:397` (and `HeadlessRunConfig` / preview callers).
    5. Verify `AgentDirector` / `AgentPolicy.HusbandAlignment` handles reserved `husband.interrupt-unaware` cleanly
       without falling through an unaligned `0.04 < 0.15` null proposal.
  - Add tests: draw recorded in `SelectionResult.Draws`, raising/lowering `ObliviousPerceptivenessCeiling` changes
    eligibility, `HeadlessSimulator` with oblivious husband succeeds without `DRAMA-CFG-002`.

- [x] **W7 (IG-07 — Single `facilitated` Fact Per Beat, No `reason.permission` Double-Pay):**
  - Update `facilitate.give-the-room.md`, `.eager.md`, `.reluctant.md`, `facilitate.retire-early.md`, and
    `facilitate.look-away*.md` so each beat emits **one** `facilitated` fact (`mode: 'no-watch'` for compersion
    no-watch beats; verify no consumer requires a duplicate `mode: 'arranged'`/`'suggested'` fact on the same beat, or
    if any test/consumer checks `mode: 'arranged'`, carry no-watch cleanly without emitting two `facilitated` facts that
    both match `reason.permission`).
  - Add a test in `ReasonEvaluationTests.cs` executing the real `facilitate.give-the-room.md` effects and asserting
    `reason.permission` pays **once** (`+8` from `facilitated` + `+6` from `opportunity-change` = `+14`, NOT `+22`).

- [x] **W8 (IG-08 — `reason.husband.voyeur` Entry Guard):**
  - Update `content/drama/ReasonDefinition/reason.husband.voyeur.md`: gate `entry` on
    `agent(self).disposition.voyeurism >= 45 and (exists(fact('witness-response', {a: husband, perception: 'sees'})) or exists(fact('witness-response', {a: husband, perception: 'heard'})) or exists(fact('facilitated', {a: husband, mode: 'watched'})) or exists(fact('watch-response', {a: husband})))`
    and add `or exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'}))` to `exit`.
  - Add a test in `ReasonEvaluationTests.cs` proving an oblivious or caring husband (`voyeurism = 25`) with a
    `witness-response{perception: 'misses'}` does **not** activate `reason.husband.voyeur`.

- [x] **W9 (IG-09 — `EncounterSeam` Bounding, S1->S2 `no-watch`, & S3 Exemption):**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterSeam.cs`:
    1. Bound S1 (one per scene) and S2 (one per encounter) by checking whether ANY husband-initiated beat has played
       since the boundary (using `request.Recent` or committed step metadata / facts), not `facilitated` alone.
    2. Anchor `HasNoWatchMarker` at `LatestStepOf(facts, "scene-close", stepIndex) + 1` so an S1 `no-watch` survives
       into the encounter opened by `scene-open` and clears cleanly on `scene-close`.
    3. Include `agenda:couple-time` and `agenda:guard` in `IsHusbandMove` (for S1 social beats) and check
       `loc != 'unknown'` in `HasFreshDepartureCue`.
  - `StoryletSelector.cs:2208` (`ApplyLadderOwnsTheOpenAct`): also exempt `EncounterSeamKind.S3Departure` husband moves
    when `ApplyWatcherFollowReservation` did not reserve `follow`.
  - Add unit tests in `EncounterSeamTests.cs` covering all four cases.

- [x] **W10 (IG-10 — `HusbandWitness` Cover Exclusion, Sightlines, & `BeliefWriter` Quality):**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/HusbandWitness.cs`:
    1. Exclude covered contact beats: check `string.Equals(storylet.Payload.PublicContact, "Covered",
       StringComparison.OrdinalIgnoreCase)`, `ActRungs.CodeOf(storylet.Payload) is not null`, and
       `storylet.Id.StartsWith("publicfacade.under-cover", StringComparison.Ordinal)`.
    2. When `locations.Require(originLoc, ...)` has a complete `RoomGraph`, consult
       `DiscoveryObservation.HasVisualSightline` for `visible` instead of bare `sameRoom`.
    3. Support a compersion/give-space response when `compersion >= 55 && voyeurism < 45` so caring-swinger husbands do
       not fall through to `ResponsePretends`.
  - `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/BeliefWriter.cs:87-119`: include beat/location context
    (`what`/`loc`), deduplicate repeated lines, and cap recent witness projection lines (e.g., last 5) so prompts do
    not bloat.
  - Add tests in `HusbandWitnessTests.cs`: `om.touch` returns `null`; `RetryProse` preserves `HusbandWitness` verbatim;
    second other man (`other2`) binds cleanly; `BeliefWriter` projects bounded, contextual lines only for husband.

- [x] **W11 (IG-11 — `SceneBoundary.CloseReason` Facade Sightline Fall-Through):**
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/SceneBoundary.cs:1215-1218`: change
    `return CoverFact(pair, request) is null ? InterruptionReason : null;` to
    `if (CoverFact(pair, request) is null) { return InterruptionReason; }` so covered Facade interrupts fall through to
    `RoomInterruption(pair, request)` (matching `PolicyCloseReason:1001-1007` and R2).
  - Add a test in `SceneBoundaryTests.cs`: covered Facade + `interrupted` + `clear` sightline closes as `interruption`;
    covered Facade + `interrupted` + `blocked`/`partial` sightline stays open.

- [x] **W12 (IG-12 — Structural `IsOpenHusbandBeat` & Current-Encounter Search Gate):**
  - `DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs:1279-1282`: replace hardcoded 6-ID `IsOpenHusbandBeat`
    with structural check: `string.Equals(input.Storylet.Payload.Initiator?.Role, DramaRoles.Husband,
    StringComparison.Ordinal)` and NOT `conceal.watcher.*`, NOT `watch.*`, NOT `facilitate.arrange-to-watch*`.
  - `content/drama/Storylet/husband.look-for-wife.md` & `husband.hears-something.md`: scope `watch-response` to the
    current open encounter using
    `beats_since(fact('watch-response', {a: husband}), none: 9999) <= beats_since(fact('scene-open', {}), none: 9999)`
    (matching D-582 in `conceal.watcher.trail.md`).
  - Add regression tests: Encounter 1 `watch-response` + `scene-close` -> Encounter 2 open without watching ->
    `husband.look-for-wife` & `husband.hears-something` remain eligible; `husband.confront` / `facilitate.look-away`
    release stale `concealed`.

- [x] **W13 (IG-13 — Missing Unit Tests):**
  - Ensure all 11 test cases listed in IG-13 exist and pass—including a dedicated `FactReconciler` Q9 test asserting a
    prose `noticed`/`discovered`/`evidence-found` naming the husband over a decided `HusbandWitness` miss is rejected
    with `FactReconciler.HusbandWitnessMissReason`, and a `CatalogValidatorTests` test proving `ValidateReasonCel`
    accepts declared fact args and rejects undeclared ones.

- [x] **W14 (IG-14 — Repo Hygiene, `.gitignore`, Descriptions, Pack & Seed):**
  - Add `.acl-reports/` directly below `.acl-recovery/` in `.gitignore`.
  - Fix stale `## Description` headers in `facilitate.arrange-to-watch.covert.md` (remove `voyeurism >= 55` /
    `accepted`), `world.commit.a-private-room.md`, and `brief.slip-away.md`.
  - Normalize CRLF/LF on `DRAMA-BACKLOG.md`, `DECISIONS.md`, `reason.permission.md`, `ReasonEvaluationTests.cs`, and
    modified spec markdown files so `git diff --stat` reflects only real line edits (no 12,886-line EOL churn).
  - Re-manifest `content/drama/pack.json` (bump `2.0.46` -> `2.0.47`) and run `helpers/dbq.ps1 drama-seed` on
    `dreamgenclone.dev.db` only.

### 6.3 Exact Build, Test & Seed Commands

```powershell
dotnet build DreamGenClone.Tests --nologo
if ($?) {
  dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~HusbandWitness|FullyQualifiedName~EncounterSeam|FullyQualifiedName~HusbandAgencyContent|FullyQualifiedName~HusbandStanceBinding|FullyQualifiedName~WatcherFollowReservation|FullyQualifiedName~WatcherTrail|FullyQualifiedName~ReasonEvaluation|FullyQualifiedName~FactReconciler|FullyQualifiedName~CatalogValidator|FullyQualifiedName~DramaRetry|FullyQualifiedName~HeadlessSimulator"
}
if ($?) {
  dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~PackValidityTests|FullyQualifiedName~PayloadSchemaValidatorTests|FullyQualifiedName~SceneBoundaryTests|FullyQualifiedName~StateCommitterTests|FullyQualifiedName~ViewBuilderTests|FullyQualifiedName~DisplayPretends|FullyQualifiedName~OmTouchReaction|FullyQualifiedName~DramaKindDescriptors"
}
```

Re-manifest and seed after content edits (never touch `dreamgenclone.snapshot.db`):
```powershell
helpers/dbq.ps1 pack-manifest
if ($?) { helpers/dbq.ps1 drama-seed }
```

### 6.4 Live Milestone Re-Verification (Fresh Seeds, Dev DB Only)

1. **Integrity preflight (mandatory before any live write):**
   ```powershell
   dotnet build DreamGenClone.SessionHarness --nologo
   icacls .\DreamGenClone.SessionHarness\bin\Debug\net9.0\DreamGenClone.SessionHarness.exe
   ```
   Must NOT show `Mandatory Label\Low Mandatory Level` (if Low, rebuild to a Medium output dir under `artifacts\tmp` per
   `DreamGenClone.SessionHarness/README.md`).
2. **Run M2A (Observer departure -> grounded follow, fresh seed — omit `--seed`):**
   Cast: `wife:personality=wife.uninhibited,sexualSelf=sexself.high-libido`,
   `husband:personality=husband.observer,sexualSelf=sexself.voyeur`,
   `other:1:personality=om.experienced,sexualSelf=sexself.high-libido`.
   Verify via `helpers/dbq.ps1`: on `world.commit.a-private-room` or `brief.slip-away`, `HusbandWitness` is non-null,
   `witness-response` and `observed-interaction{kind: 'departure', loc}` commit, and `conceal.watcher.follow` fires
   grounded on the perceived cue (not un-cued).
3. **Run M3B (Caring-Swinger `give-the-room` -> finish -> `finishresolve.return`, fresh seed — omit `--seed`):**
   Cast: `wife:personality=wife.devoted,sexualSelf=sexself.swinger`,
   `husband:personality=husband.caring,sexualSelf=sexself.swinger`,
   `other:1:personality=om.dominant,sexualSelf=sexself.sharing`.
   Verify via `helpers/dbq.ps1`: after `facilitate.give-the-room` / `retire-early`, `husband.LocationId` is a valid
   non-null room != pair's room (`present(husband) == true`), no `conceal.watcher.*`/`watch.*` plays in that encounter,
   and `finishresolve.return` succeeds after finish + resolve (or if no finish occurs within the cap, mark Inconclusive
   honestly—never pin/script).

### 6.5 Same-Pass Closing & Logging Checklist (Not Logged = Not Done)

- [x] `DECISIONS.md`: append forward-only operator-ruling / remediation entries superseding `D-621c` (neglect `+`),
      `D-621d` (fail-fast `StateCelView` + room-to-room `withdraw`), and `D-621f` (remediated status + `2.0.47` hash +
      M2A/M3B session ids & seeds).
- [x] `DRAMA-BACKLOG.md`: update D-621 ledger with IG-01..IG-14 fixes, targeted test counts, `drama-core@2.0.47`, and
      M2A/M3B journal evidence.
- [x] `HOLISTIC-STATE-2026-11-29.md`: re-stamp §2/§4 with `drama-core@2.0.47` and remediation evidence.
- [x] `HUSBAND-AGENCY-PLAN.md` & `D-618-REASON-EVALUATION-FIX-PROPOSAL.md`: update implementation status accurately.
- [x] `CHARACTER-DRIVEN-OUTCOMES-PLAN.md`: append §7 SESSION LOG entry (Done / Evidence / Unproven / Next).
- [x] `D-621-IMPLEMENTATION-GAPS.md` (this file): check off W1–W14 and stamp final status (`REMEDIATED — ready for
      operator review & commit`).

