# D-621 — Round 2 Implementation Audit, Gap Report & Coding-Agent Handover

**Date:** 2026-12-31
**Status:** ROUND 2 REMEDIATION IN PROGRESS — R2-01..R2-08 remediated 2026-12-31 (DECISIONS
D-621i/D-621j/D-621l/D-621o/D-621p/D-621q/D-621r); R2-09 live verification attempted 2027-01-01 — **not accepted**
(M2A step-7 trail verification failure, D-624; M3B stopped at step 19 with the operator's step-7 encounter-stall finding,
D-623); DECISIONS D-621s; see the progress note below; live acceptance owed.
**Audited state:** Uncommitted working tree (103 modified tracked files + 11 untracked files, pack
`drama-core@2.0.47`, hash `2fdad22af92cdc75935bc71ee960b07ef75c25de2fb188a48e02e656fcf4a197`).
**Authority:** Every claim is verified directly against the working-tree code, content pack, live test runs, and
journal/decision records, tagged `[code]`, `[test]`, `[journal]`, or `[inference]`.
**Reference docs:** [D-621-IMPLEMENTATION-GAPS.md](D-621-IMPLEMENTATION-GAPS.md) (Round 1);
[HUSBAND-AGENCY-PLAN.md](HUSBAND-AGENCY-PLAN.md);
[D-618-REASON-EVALUATION-FIX-PROPOSAL.md](D-618-REASON-EVALUATION-FIX-PROPOSAL.md);
`DECISIONS.md` (D-621, D-621a–D-621s); [DRAMA-ENGINE-INTENT.md](DRAMA-ENGINE-INTENT.md).

---

## 0. Executive Summary

### What Round 1 Remediation Fixed Cleanly (`[code; test]`)
- Build succeeds (`0` errors). The coding agent's focused filters pass (**325/325** on pack/schema/boundary/committer/
  view/pretends/om-touch/descriptors, **164/165** on the core D-621 filter with only 1 unrelated pre-existing red).
- Verified fixed in code:
  - **W1 (IG-01):** `HusbandWitness.Resolve` now evaluates relocating beats at the pair's origin (`wife.LocationId`).
  - **W2 (IG-02):** `CelEffects.ApplyWithdraw` moves the husband room-to-room via `EffectContext.Locations` (never
    `null`), with `'bedroom'` hint preferring `"husband-wife"`/`"couple"` on `retire-early`, plus a
    `PairPlacementIntegrity` guard stopping prose from moving him back into `sceneLocationId`.
  - **W4 (IG-04):** `reason.neglect` sign flipped to `+` on `brief.slip-away`, `cover.pair.take`, `display.bend`,
    `display.kneel`.
  - **W5 (IG-05):** `StateCelView.ReasonValue` fails fast again (`DRAMA-CEL-003`); `CatalogValidator` validates
    `reason(role, '<id>')` literals and typed fact-arg bindings on `ReasonDefinition.Progress`.
  - **W6 (IG-06):** `husband-interrupt` RNG draw is journaled on `SelectionResult.Draws` using
    `HusbandInterruptDrawIndex`; `ObliviousPerceptivenessCeiling` is enforced in C# (and removed from static CEL);
    `AffairPlacement.PresenceFor` excludes Absent/Unknown; `LastOrDefault()` fallback removed; `HeadlessSimulator` &
    `HeadlessRunner` wired; `AgentPolicy.HusbandAlignment` handles `content:interrupt`/`agenda:oblivious`.
  - **W7 (IG-07):** Single `facilitated{mode: 'no-watch'}` fact per beat (no `reason.permission` double-pay).
  - **W8 (IG-08):** `reason.husband.voyeur` entry requires `voyeurism >= 45` + real sees/heard/watched/watch-response
    (misses no longer activate it) and exits on `confronts`.
  - **W9 (IG-09 core):** `RecentBeat` carries `StepIndex` + `InitiatorRole` from `DramaStepOrchestrator`; S1/S2 bound
    counts any husband-initiated beat; `HasNoWatchMarker` anchors at `scene-close + 1`; `agenda:couple-time`/`guard`
    added; `HasFreshDepartureCue` checks `loc != 'unknown'`.
  - **W10 (IG-10 core):** `HusbandWitness` excludes `PublicContact.Covered`, `ActRungs.CodeOf`, and
    `publicfacade.under-cover*`, checks `DiscoveryObservation.HasVisualSightline` on complete room graphs, and
    `BeliefWriter` deduplicates and caps witness lines to 5.
  - **W11 (IG-11):** `SceneBoundary.CloseReason` falls through to `RoomInterruption` on covered Facade `interrupted`.
  - **W12 (IG-12):** `IsOpenHusbandBeat` is structural; `husband.look-for-wife` / `husband.hears-something` scope
    `watch-response` to the current open encounter via `beats_since`.
  - **W14 (IG-14 core):** `.acl-reports/` added to `.gitignore`; `DRAMA-BACKLOG.md` & `DECISIONS.md` EOL churn cleaned.

### Verdict — 9 Findings Remaining (**R2-01..R2-09**) Before Commit
Wider targeted test verification (`DramaStepOrchestratorTests`, `DramaSessionCreationTests`, `DramaSessionOptionsTests`,
`DramaCastAdmissionServiceTests`, `ObservabilityCatalogueTests`) plus a second full code pass surfaced **50 newly
broken existing unit/orchestration tests** caused directly by D-621 (2 blockers), **3 high-severity code/config
findings**, **3 medium code/content/hygiene findings**, **1 high-severity live-acceptance finding**, and **live
acceptance still unproven for M2A & M3B**.

### Round 2 progress (2026-12-31, agent)

- [x] **R2-01 remediated** (DECISIONS D-621i). Added `HusbandWitness`/`HusbandInterrupt` to
  `DramaStepOrchestratorTests.BuildEngineSettings()`, `GenesisTestData.Engine()` (covers Creation + Options),
  `FirstRunFixture.Engine()`, `SceneActBudgetTests`, `S3StartRungFrameTests`, and `PresenceBeliefTests`. The audit's
  per-suite split was off: the reproduced counts are **26/61** Orchestrator, **19/34** Creation, **2/3** Options
  (47 total), plus **3 `DramaCommandTests`** failures from the same omission in `FirstRunFixture.Engine()` — fixed too.
- [x] **R2-02 remediated.** Seeded `FactType/witness-response` in `DramaStepHarness.BuildCatalog`,
  `DramaCastAdmissionServiceTests`'s harness, `DramaStepOrchestratorTests.BuildCatalog` and `FirstRunFixture` (shared
  `DramaFixtures.WitnessResponseFactType()`). The coherence check is in `DramaStepCatalogBuilder.LoadAsync`
  (`DRAMA-CFG-001`, the runtime pinned-catalog load path) rather than `CatalogValidator` (pack-import/tests only);
  regression test `CatalogLoad_MissingWitnessResponseFactType_FailsAtLoad` (**1/1**).
- [x] **R2-03 remediated** (DECISIONS D-621j). `IsOpenEncounterActionCandidate` and `SeamHusbandMoveOwnsThePool` now
  match the S2 or S3 seam window (current anchors `StoryletSelector.cs:3284` / `:5922`, not the audit's 3273/5911).
  Because the shared predicate feeds the D-590/D-600 alternative passes, each pass family has a new test (stated
  intention, recent repeat, alternation, husband rotation) plus the guard test
  `EncounterSeamTests.AnS3HusbandMove_IsEligibleAndNeverThrowsDramaSel002` — **5/5**.
- [x] **R2-04 remediated — Option 3** (DECISIONS D-621l). A required shared `EngineSettings.husbandResponse` block now
  carries the nine response thresholds (`confront*`, `giveSpace*`, `join*`, `watch*`). `HusbandWitness.Resolve`,
  `DisplayWitness.Resolve` and `WatcherPass.Decide` read it; the orchestrator/retry/headless pass it, and the commit
  requires it when a watcher witness is present. Give-space remains public-surface-witness-only; the
  `HusbandAcceptance` acceptance fallback and the watcher's `PerceptiveFloor` (35) stay with their own policies. Pack
  `drama-core@2.0.48` re-manifested and seeded; new consumer, validator and descriptor tests added.
- [x] **R2-05 remediated** (DECISIONS D-621o). `conceal.watcher.trail`'s return-freshness clause now accepts a
  post-return `observed-interaction{kind:'departure'}` as well as a post-return `slipped-away`, so Encounter 2's
  perceived departure after Encounter 1's return is a fresh cue. `ApplyWatcherTrailReservation` excludes an eligible
  trail with `watcher:follow-cue-missing` when he is not concealed and has no perceived departure/overheard cue,
  regardless of `WatcherTrailPending`; the concealed D-609 lane is unchanged and D-621n's unknown-destination cue still
  counts. Tests: `EncounterSeamTests.AnUnperceivedSlip_ExcludesTheTrailFromTheOrdinaryProposalPool`,
  `EncounterSeamTests.ASecondEncounterPerceivedDeparture_AfterAReturn_KeepsTheTrailEligible`,
  `WatcherTrailCueTests.ASecondEncounterPerceivedDeparture_AfterAReturn_IsAPendingCatchUp` — **3/3**.
- [x] **R2-06 remediated** (DECISIONS D-621p). `PairPlacementIntegrity.Filter` now takes the plan's `RoleBindings` and,
  inside the authored-move-out check, also drops a prose move into a bound partner's current room (the bound wife and
  every bound other man) when the plan placed the mover elsewhere (the mover's own room never counts). `StateCommitter`
  passes `input.Plan.RoleBindings`. The existing scene and out-of-scene guards are unchanged. Tests: four new
  `PairPlacementIntegrityTests` cases plus `StateCommitterTests.Commit_ProseReturnToThePairRoom_IsRejectedAfterWithdraw`
  — **52/52** with the StateCommitter suite.
- [x] **R2-07 remediated** (DECISIONS D-621q). `HusbandWitness.Resolve` passes `originLocationId` into `EffectsOf` and the
  decision, so every resolved witness writes `loc` on `witness-response` (`sees`/`misses` included). A relocating beat
  records the pair's origin, a non-relocating beat the scene. `BeliefWriter` already rendered `at <loc>`; the new writer
  test confirms the miss line, and `HusbandWitnessTests` asserts the loc on sees, misses and the relocation origin.
- [x] **R2-08 remediated** (DECISIONS D-621r). The seven stale facilitate descriptions (`give-the-room*`,
  `retire-early`, `look-away*`) now state `mode=no-watch`; `ObservabilityCatalogueTests` expects 187 fact types / 120
  load-bearing / 67 texture and adds `observed-interaction` and `witness-response` to the interpretive list; the 12
  remaining LF-warning files are CRLF; pack `drama-core@2.0.50` re-manifested (983 entries, same payload hash) and seeded.
- [ ] **R2-09 live verification attempted 2027-01-01 — not accepted** (DECISIONS D-621s; D-623/D-624 opened).
  M2A session `b5d2f0d1-e728-410d-b664-4e7da3b97805`, seed `7465577684448317490`, pack 2.0.50, The Party, observer cast,
  max-steps 30, no seed: 7 committed steps (0-6); failed at step 7 (`b5d2f0d1-e728-410d-b664-4e7da3b97805:step:7:1`) on
  `conceal.watcher.trail` after 3 verification attempts (`DRAMA-VER-001`; how-he-knows / forbidden-touch / first-movement);
  the trail was grounded by the step-6 overheard cue; no departure/follow, M2A target unproven. M3B session
  `5ab5552d-7455-4f29-b4b3-74305210995a`, seed `-424814440817248545`, pack 2.0.50, The Party, caring-swinger cast, max-steps
  30, no seed: stopped at the operator's instruction at head 19 (20 committed steps); step 7
  (`5ab5552d-7455-4f29-b4b3-74305210995a:step:7:1`, `facilitate.give-the-room.eager`, enc:6:1) is stuck not starting the
  encounter, stuck at touch and watch (operator finding); journal steps 8-19 clothed touch/watch, no
  `finish`/`finishresolve.return`; no-watch held; R2-07 `loc` live-visible; R2-06 guard not triggered by a prose move-back.
  Harness stopped; dev DB only; no app publish/restart.
- Evidence: build 0 errors; R2-08 ObservabilityCatalogueTests + PackValidityTests + HusbandAgencyContentTests **27/27**;
  R2-07 HusbandWitnessTests + BeliefWriterTests **28/28**; R2-05
  EncounterSeam/WatcherTrail/Cue/Follow/PackValidity **55/55**; R2-06 PairPlacementIntegrity + StateCommitter **52/52**;
  D-621 filter **229 passed / 1 pre-existing red** (the known `MarkdownPackIoTests...` red, §5); R2-04 direct
  consumer/validator/descriptor/pack/headless suites **300/300**; orchestrator/admission/command/prose group **121/121**;
  watcher/commit group **228 passed / 3 pre-existing reds** (stale `DiscoveryAfterWatchTests` `hides-knows` assertions ×2
  and one `WatcherPovContractTests` null collection); `HeadlessCommandTests` **7/7**; R2-04 pack `drama-core@2.0.48`,
  R2-05 pack `drama-core@2.0.49`, and R2-08 pack `drama-core@2.0.50` seeded (active pack state verified; R2-06/R2-07 are
  code-only). **R2-09 attempted 2027-01-01 — not accepted (D-623/D-624); live acceptance owed.** [code; test]

---

## 1. Blockers (Must Fix Before Commit — Hard Rule: All Tests Must Pass)

### R2-01 (BLOCKER) — 47 Existing Tests Broken by Missing `husbandWitness` / `husbandInterrupt` in Test `EngineSettings` Fixtures

- **Evidence `[test; code]`:**
  - Making `EngineSettings.husbandWitness` and `EngineSettings.husbandInterrupt` required in
    `PayloadSchemaValidator.ValidateEngineSettings` broke **47 existing tests** with:
    `DRAMA-SEED-001: Kind='EngineSettings', EntryId='engine', Field='husbandWitness': is required; husband public-surface witness policy has no code defaults.`
  - Exact broken suites verified by `dotnet test`:
    1. `DreamGenClone.Tests/RolePlay/Drama/Orchestration/DramaStepOrchestratorTests.cs` (**28 failures** —
       `BuildEngineSettings()` around line 1790).
    2. `DreamGenClone.Tests/RolePlay/Drama/Ui/DramaSessionCreationTests.cs` (**17 failures** — `EngineSettings` fixture
       around line 871).
    3. `DreamGenClone.Tests/RolePlay/Drama/Ui/DramaSessionOptionsTests.cs` (**2 failures** — calls
       `GenesisTestData.Engine()` around line 209).
  - Also check `DreamGenClone.Tests/RolePlay/Drama/Orchestration/SceneActBudgetTests.cs:603`,
    `S3StartRungFrameTests.cs:126`, and `Presence/PresenceBeliefTests.cs:894` (`new EngineSettings(...)` calls) so no
    other fixture omits them when serialized/validated.
- **Required fix:**
  - Supply `HusbandWitness: DramaFixtures.HusbandWitnessPolicy()` and `HusbandInterrupt: DramaFixtures.HusbandInterruptPolicy()`
    in `DramaStepOrchestratorTests.BuildEngineSettings()`, `Ui/DramaSessionCreationTests.cs`, and `GenesisTestData.Engine()`
    (plus any other `new EngineSettings(...)` fixture in `DreamGenClone.Tests/RolePlay/Drama/`).
  - Re-run all three suites and confirm **0** `husbandWitness`/`husbandInterrupt` failures.

### R2-02 (BLOCKER) — 3 `DramaCastAdmissionServiceTests` Broken by Missing `FactType/witness-response` in Synthetic Pinned Catalogs

- **Evidence `[test; code]`:**
  - Running `DramaCastAdmissionServiceTests` fails **3/7** tests with:
    `DRAMA-CFG-001: Kind='FactType', EntryId='witness-response': the committed fact type is not in the pinned catalog.`
    (`StateCommitter.cs:2074`, via `StateCommitter.ApplyPerceptionAndBeliefs:537` <- `DramaStepOrchestrator.cs:2559`).
  - Failed tests:
    1. `RetryStepAndTruncationRollback_BeforeAdmission_CleanlyRestoresOriginalCast`
    2. `RetryStepRollback_RemovesAddedPinKeysAllowingV2CharacterDefinitionReAdmissionWithoutDrift`
    3. `EndToEndAdmission_ExtendsPinsUpdatesSettingsPlaysPostAdmissionStepAndReplaysBitForBit`
  - **Root cause `[code]`:** `DramaStepOrchestrator.cs:1212` runs `HusbandWitness.Resolve` whenever
    `EngineSettings.husbandWitness` is present and emits `fact('witness-response', ...)`, but synthetic test catalogs
    (like `DramaCastAdmissionServiceTests`'s harness / `DramaStepHarness.BuildCatalog`) do not seed
    `FactType/witness-response`!
- **Required fix:**
  - Seed `FactType/witness-response` in `DramaCastAdmissionServiceTests` (and `DramaStepHarness.BuildCatalog` / any
    shared orchestrator test catalog helper that pins `EngineSettings` with `husbandWitness`).
  - Also add a fail-fast catalog-coherence check in `CatalogValidator` (or `DramaStepCatalogBuilder`) verifying that a
    catalog pinning `EngineSettings.husbandWitness` also pins `FactType/witness-response` (`DRAMA-CFG-001`), so a
    mismatched catalog fails cleanly at load/validation rather than mid-commit.
  - Re-run `DramaCastAdmissionServiceTests` and confirm **all pass**.

---

## 2. High-Severity Code & Invariant Findings

### R2-03 (HIGH) — `EnforceOpenEncounterHasAction` & `IsOpenEncounterActionCandidate` Still Miss `S3Departure`

- **Evidence `[code]`:**
  - W9 updated `ApplyLadderOwnsTheOpenAct` (`StoryletSelector.cs:2208`) to spare both `S2EncounterOpen` and
    `S3Departure` husband moves.
  - **Missed two paired sites in `StoryletSelector.cs`:**
    1. `IsOpenEncounterActionCandidate` (`StoryletSelector.cs:3273`) checks ONLY `EncounterSeamKind.S2EncounterOpen`.
    2. `SeamHusbandMoveOwnsThePool` (`StoryletSelector.cs:5911`) checks ONLY `EncounterSeamKind.S2EncounterOpen`.
  - If an `S3Departure` husband move (`give-the-room`, `retire-early`, `look-for-wife`) is the remaining eligible
    candidate in an open encounter (e.g., pair relocated and ladder acts are temporarily blocked/filtered),
    `EnforceOpenEncounterHasAction` throws **`DRAMA-SEL-002`**!
- **Required fix:**
  - Update `IsOpenEncounterActionCandidate` (`:3273`) and `SeamHusbandMoveOwnsThePool` (`:5911`) to recognize
    `EncounterSeamKind.S2EncounterOpen or EncounterSeamKind.S3Departure`.
  - Add a targeted test in `EncounterSeamTests.cs` proving an `S3Departure` husband move passes
    `EnforceOpenEncounterHasAction` without throwing `DRAMA-SEL-002`.

### R2-04 (HIGH — I-01 / UI-Backed Config Contract) — Hardcoded `GiveSpaceCompersion = 55m` & `GiveSpaceVoyeurismCeiling = 45m` in `HusbandWitness.cs`

- **Evidence `[code]`:**
  - `HusbandWitness.cs:71-73` introduces two brand-new hardcoded behavior thresholds in C#:
    `private const decimal GiveSpaceCompersion = 55m;`
    `private const decimal GiveSpaceVoyeurismCeiling = 45m;`
  - Violates `.github/copilot-instructions.md` (*"Any RP behavior control must be configurable in UI-backed persisted
    data, not hidden in code-only defaults"*) and `drama-engine.instructions.md` Hard Rule #2.
- **Required fix:**
  - Add `GiveSpaceCompersionFloor` (`55`) and `GiveSpaceVoyeurismCeiling` (`45`) to `HusbandWitnessSettings`
    (`EngineSettings.cs`), validate both `[0, 100]` in `PayloadSchemaValidator.ValidateEngineSettings`, expose both in
    `DramaKindDescriptors.cs`, author both in `content/drama/EngineSettings/engine.md`, read `settings.GiveSpaceCompersionFloor` /
    `settings.GiveSpaceVoyeurismCeiling` inside `HusbandWitness.ResponseOf`, and update `DramaFixtures.HusbandWitnessPolicy()`
    and `PayloadSchemaValidatorTests`.
- **Implemented as Option 3 (2026-12-31, DECISIONS D-621l; operator chose the shared policy over the two-field minimum):**
  the nine shared response thresholds live in a new required `EngineSettings.husbandResponse` block read by
  `HusbandWitness`, `DisplayWitness` and `WatcherPass`; the two give-space fields are part of that block, not
  `HusbandWitnessSettings`. Give-space stays public-surface-witness-only; `HusbandAcceptance`'s acceptance fallback and
  the watcher's `PerceptiveFloor` remain their own policies. Pack `drama-core@2.0.48` seeded. See the progress note and
  DECISIONS D-621l.

### R2-05 (HIGH — Broken Encounter-2+ `trail` Precondition & Unexcluded Non-Concealed `trail` Leak)

- **Evidence `[code]`:**
  1. **`conceal.watcher.trail.md:16` blocks Encounter 2+ `world.commit.a-private-room` departures:**
     ```
     (((exists(fact('observed-interaction', {a: husband, b: wife, kind: 'departure'}))
        or exists(fact('slipped-away', {a: wife})))
       and (not exists(fact('aftermath', {a: wife, kind: 'return'}))
            or beats_since(fact('slipped-away', {a: wife}), none: 9999)
               <= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)))
      or exists(fact('overheard', {a: wife, by: husband})))
     ```
     After Encounter 1 finishes and `aftermath{kind: 'return'}` commits, if Encounter 2 relocates via
     `world.commit.a-private-room` (which commits `observed-interaction{kind: 'departure'}` and **no** `slipped-away`),
     `beats_since(slipped-away)` is still older than `beats_since(aftermath{return})` — so the `and (...)` branch
     evaluates **`false`**, locking out `conceal.watcher.trail` even on a fresh perceived departure!
  2. **`StoryletSelector.ApplyWatcherTrailReservation` (`StoryletSelector.cs:6314`) returns without excluding `trail`:**
     When `!HusbandConcealed(request) && !HasPerceivedDepartureCue(request)`, `ApplyWatcherTrailReservation` only
     `return;`s—leaving `conceal.watcher.trail` **`Eligible = true`** in the ordinary proposal pool (unlike
     `ApplyWatcherFollowReservation:6206`, which calls `Exclude(evaluations, index, WatcherFollowCueFailure)`). Because
     `conceal.watcher.trail.md` still has `or exists(fact('slipped-away', {a: wife}))` in its precondition, an
     unperceived `brief.slip-away` leaves `conceal.watcher.trail` eligible for `AgentDirector` to propose directly!
- **Required fix:**
  - In `conceal.watcher.trail.md`, update the return-freshness clause to accept **either** a post-return `slipped-away`
    **or** a post-return `observed-interaction{kind: 'departure'}`:
    `beats_since(fact('slipped-away', {a: wife}), none: 9999) <= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999) or beats_since(fact('observed-interaction', {a: husband, b: wife, kind: 'departure'}), none: 9999) <= beats_since(fact('aftermath', {a: wife, kind: 'return'}), none: 9999)`.
  - In `StoryletSelector.ApplyWatcherTrailReservation` (or a sibling cue check matching `ApplyWatcherFollowReservation`),
    when `!HusbandConcealed(request) && !HasPerceivedDepartureCue(request)`, explicitly
    `Exclude(evaluations, index, WatcherFollowCueFailure)` on `WatcherTrailId` so an unperceived `slipped-away` cannot
    slip into `AgentDirector`'s ordinary proposal pool (note: do this even when `request.WatcherTrailPending == false`!).
  - Add targeted unit tests for both cases in `EncounterSeamTests.cs` / `WatcherTrailCueTests.cs`.
- **Implemented (2026-12-31, DECISIONS D-621o):** the content clause now carries both post-return arms; the selector
  excludes an eligible trail on `!HusbandConcealed && !HasPerceivedDepartureCue` regardless of `WatcherTrailPending`
  (the concealed D-609 lane is unchanged, and D-621n's unknown-destination cue still counts). Pack
  `drama-core@2.0.49` seeded. Tests: `EncounterSeamTests.AnUnperceivedSlip_ExcludesTheTrailFromTheOrdinaryProposalPool`,
  `EncounterSeamTests.ASecondEncounterPerceivedDeparture_AfterAReturn_KeepsTheTrailEligible`,
  `WatcherTrailCueTests.ASecondEncounterPerceivedDeparture_AfterAReturn_IsAPendingCatchUp` (3/3).

---

## 3. Medium Code, Content & Hygiene Findings

### R2-06 (MEDIUM) — `PairPlacementIntegrity` Withdrawal Guard Should Also Protect the Pair's Room (`pairRoom`)

- **Evidence `[code]`:**
  - `PairPlacementIntegrity.cs:112-122` drops a prose move only when `string.Equals(move.LocationId, sceneLocationId,
    StringComparison.Ordinal)`.
  - When `facilitate.give-the-room` or `retire-early` is initiated while the husband is in a different room from the
    pair (`sceneLocationId != wife.LocationId`), a prose move returning him to `wife.LocationId` (`pairRoom`) would not
    be dropped.
- **Required fix:**
  - Extend the `PairPlacementIntegrity` authored-move-out check so a prose move cannot place a withdrawn agent into
    `sceneLocationId` **or** into a non-withdrawn bound partner's (`wife`/`other`) current room when the authored move
    deliberately placed him elsewhere. Add a unit test in `PairPlacementIntegrityTests.cs`.
- **Implemented (2026-12-31, DECISIONS D-621p):** `PairPlacementIntegrity.Filter` takes `RoleBindings` and the
  authored-move-out check now drops a prose move into the bound wife's or any bound other man's current room when the
  plan placed the mover elsewhere (the mover's own room never counts); `StateCommitter` passes
  `input.Plan.RoleBindings`. Tests: four new `PairPlacementIntegrityTests` cases plus the consumer test
  `StateCommitterTests.Commit_ProseReturnToThePairRoom_IsRejectedAfterWithdraw` (**52/52** with the StateCommitter
  suite); D-621 filter **229 passed / 1 pre-existing red**. Pack `drama-core@2.0.49` unchanged.

### R2-07 (MEDIUM) — `HusbandWitness` Omits `loc` on `sees` / `misses` `witness-response` Facts

- **Evidence `[code]`:**
  - `HusbandWitness.cs:238` passes `audible ? wife.LocationId : null` as `locationId` into `EffectsOf`, and `:250` sets
    `LocationId = audible && perception == PerceptionHeard ? wife.LocationId : null`.
  - Consequently, on a `sees` or `misses` beat in a room where `Sound != Carries`, `witness-response` carries no `loc`
    arg and `BeliefWriter` omits the room name (`"at <loc>"`).
- **Required fix:**
  - Pass `originLocationId` into `EffectsOf` and `HusbandWitnessDecision.LocationId` so `witness-response` always
    records where the witnessed/missed beat occurred, and confirm `BeliefWriter` formats it cleanly.
- **Implemented (2026-12-31, DECISIONS D-621q):** `Resolve` passes `originLocationId` to `EffectsOf` and the decision;
  every resolved witness now records `loc` on `witness-response` (relocating: the pair's origin; otherwise the scene).
  `BeliefWriter` already renders `at <loc>`; the new writer test confirms the miss line. `HusbandWitnessTests` asserts the
  loc on sees, misses and the relocation origin. HusbandWitnessTests + BeliefWriterTests **28/28**; D-621 filter **229
  passed / 1 pre-existing red**; orchestrator group **121/121**. Pack `drama-core@2.0.49` unchanged.

### R2-08 (MEDIUM) — Stale `facilitate.*` Descriptions, `ObservabilityCatalogueTests` Count, & Remaining LF Warnings

- **Evidence `[code; test]`:**
  1. **Stale markdown descriptions:** `facilitate.give-the-room.md`, `.eager.md`, `.reluctant.md`, and
     `facilitate.retire-early.md` `## Description` lines still say `mode=arranged`; `facilitate.look-away.md`,
     `.eager.md`, and `.reluctant.md` `## Description` lines still say `mode=suggested` (all 7 now commit
     `mode: 'no-watch'`).
  2. **`ObservabilityCatalogueTests` (`[test]`):** `EveryFactTypeInThePack_DeclaresItsObservability` now sees **187**
     fact types (expected 185: pre-existing `observed-interaction` made it 186; D-621's new `witness-response` made it
     187), and `TheInterpretiveLoadBearingTypes_AreExactlyTheDesignList` now lacks both `observed-interaction` and
     `witness-response`. Update `ObservabilityCatalogueTests.cs` for `witness-response` (and check whether
     `observed-interaction` should be brought in sync or documented separately).
  3. **Remaining LF/CRLF warnings:** Git still warns `LF will be replaced by CRLF` on 12 modified files
     (`ReasonEvaluationTests.cs`, `reason.permission.md`, and 10 spec `.md` files). Normalize them to CRLF so the commit
     diff is clean.
- **Implemented (2026-12-31, DECISIONS D-621r):** the seven descriptions now say `mode=no-watch`; `ObservabilityCatalogueTests`
  asserts 187 fact types, 120 load-bearing and 67 texture, and brings `observed-interaction` + `witness-response` into the
  interpretive design list (27); the 12 LF-warning files were normalized to CRLF; pack `drama-core@2.0.50` re-manifested
  (983 entries, same payload hash `c8df98a0...`) and seeded (unchanged=980, skippedOperatorEdited=3). Tests:
  ObservabilityCatalogueTests + PackValidityTests + HusbandAgencyContentTests **27/27**; D-621 filter **229 passed / 1
  pre-existing red**.

---

## 4. Live Acceptance Still Owed (High Priority)

### R2-09 (HIGH — Acceptance Owed) — Fresh-Seed M2A & M3B Live Verification — attempted 2027-01-01, not accepted

- **Evidence `[journal]` (`DECISIONS.md` D-621g / D-621h):**
  - **M2A (`a1c18021`, 16 steps):** **Inconclusive** — selected neither `world.commit.a-private-room` nor
    `brief.slip-away`, so the W1 departure-origin witness -> `observed-interaction{kind: 'departure', loc}` -> grounded
    `conceal.watcher.follow` chain has still never been observed in a real night.
  - **M3B (`7b0301fb`, 18 steps):** `give-the-room.eager` (step 7) and `retire-early` (step 10) ran, **Inconclusive**
    for `finishresolve.return` (no finish within cap), AND the `PairPlacementIntegrity` prose-move-back fix was added
    *after* step 7 (supplementary `76e1a62b` stopped at head 3 — not evidence).
- **Required verification:**
  - After fixing R2-01..R2-08, rebuilding, re-manifesting the then-current pack (R2-08 is `drama-core@2.0.50`; later
  content edits bump it) and seeding `dev.db`, run fresh-seed
    (omit `--seed`, 24–30 steps so an encounter naturally reaches relocation/finish without pinning/scripting) live
    dev-DB runs for **M2A** and **M3B** with the mandatory `icacls` Medium-integrity preflight. Confirm via
    `helpers/dbq.ps1`:
    - **M2A:** departure beat commits `witness-response` + `observed-interaction{kind: 'departure', loc}` and grounded
      `conceal.watcher.follow` (or explicitly report `Inconclusive` if no departure emerged, never force/pin).
    - **M3B:** after `give-the-room*`/`retire-early`, `husband.LocationId` stays a valid non-null room != pair's room
      even after prose extraction (`PairPlacementIntegrity` proven live), `no-watch` blocks watcher beats in that
      encounter, and if a finish occurs, `finishresolve.return` succeeds.
- **Attempted 2027-01-01 — not accepted `[journal; test]` (DECISIONS D-621s; D-623/D-624):**
  - **M2A** session `b5d2f0d1-e728-410d-b664-4e7da3b97805`, seed `7465577684448317490`, pack 2.0.50, The Party, observer
    cast, max-steps 30, no seed: 7 committed steps (0-6); failed at step 7
    (`b5d2f0d1-e728-410d-b664-4e7da3b97805:step:7:1`) on `conceal.watcher.trail` after 3 attempts (`DRAMA-VER-001`,
    render-verify). The last violation was the trail continuity must-include ("The page starts at the previous page's final
    moment. Its first new movement is Ken's..."); earlier attempts missed the how-he-knows clause and hit the forbidden-touch
    must-not. The trail was grounded by the step-6 overheard cue from `cover.pair.take`, not by an unperceived slip. No
    `world.commit.a-private-room`/`brief.slip-away`, no departure cue, no `conceal.watcher.follow`; target unproven. Report
    `artifacts\tmp\harness\r2-09-m2a\report.json`; exit 4; session Running, head 6. **D-624** filed.
  - **M3B** session `5ab5552d-7455-4f29-b4b3-74305210995a`, seed `-424814440817248545`, pack 2.0.50, The Party,
    caring-swinger cast, max-steps 30, no seed: stopped at the operator's instruction at head 19 (20 committed steps); no
    `report.json` written. Step 7 (`5ab5552d-7455-4f29-b4b3-74305210995a:step:7:1`) is `facilitate.give-the-room.eager` in
    `enc:6:1` (opened at step 6 by `cover.pair.take`) and committed `facilitated{mode:'no-watch', what:'give-the-room'}`.
    **Operator finding: step 7 is stuck not starting the encounter; it is stuck at touch and watch.** Journal: steps 8-19
    are `act.touch.clothed*`, `husband.watchful`, `husband.hears-something`, `husband.look-for-wife`; no
    `finish`/`finish-resolved`, no `finishresolve.return`; no `conceal.watcher.*`/`watch.*` and no
    `concealed`/`watch-response` in `enc:6:1` after no-watch. Husband location Garden at steps 7-11; the step-12 return is
    the authored `husband.look-for-wife` arrival; step-7 prose moved only Dean, so the R2-06 guard was not triggered.
    **D-623** filed.
  - R2-07 live: M2A step 5 (misses) and step 6 (heard) witness-response facts, and M3B step 5 (misses) and step 6 (heard),
    all carry `loc: living-room`.
  - R2-01..R2-08 were not changed by the runs; dev DB only; pack `drama-core@2.0.50` unchanged; no app publish/restart; the
    harness runs are stopped and no further runs are authorized by this entry. R2-09/RW9 remains open.

---

## 5. Pre-Existing Unrelated Reds Observed (Do NOT Conflate With D-621)

Verified during this audit and explicitly **out of scope** for D-621 (report separately, do not silently absorb):
1. `AgentPolicyTests` (3 failures): `FileNotFoundException: content/drama/Storylet/act.grind.her.md` (concurrent deletion).
2. `S3StartRungFrameTests.OpeningBeat_ResolvesTheProspectivePacketCellsStartRung` (1 failure): `Expected: Low, Actual: null` (recorded in D-620 ledger).
3. `MarkdownPackIoTests.ReadAsync_CatalogValidatorRejectsACrossEntryProblem_AndWritesNothing` (1 failure): throws `DRAMA-CFG-002: Kind='ScenarioSetup'` without `V-007` (ScenarioSetup payload schema check precedes V-007; setup payload has zero storylets/reasons).
4. `PurposeBuiltEditorWiringTests.EngineCap_ReadsTheEngineEntry_AndReportsAbsenceWithoutSubstituting` (1 failure): `Payloads.EngineSettings` fixture missing `maxCoverDiscoverRisk` (pre-existing D-601 drift; when that fixture is later repaired it will also need `husbandWitness`/`husbandInterrupt`).

---

## 6. Coding-Agent Round 2 Handover (Self-Contained Execution Brief)

You are the coding agent executing **Round 2 remediation for D-621 — Husband Agency** in `D:\src\DreamGenClone`.
**All remaining work is in this document.** Execute **RW1 -> RW9** in one forward-only pass and leave every D-621 and
impacted existing test suite green before reporting completion.

### 6.1 Binding Rules (Non-Negotiable)
1. **Forward-only edits only:** NEVER run `git restore`, `git checkout --`, `git reset --hard`, or `git stash`.
2. **No fallbacks (I-01):** All behavioral thresholds live in persisted, UI-backed `EngineSettings` (`DRAMA-CFG-002`).
3. **No converter edits (D-002):** Edit `content/drama/**` only; never touch migration converters.
4. **Never touch the running web app:** Do not kill `dotnet`, stop/start, publish, or restart the web app.
5. **Targeted tests only:** Never run the full `DreamGenClone.Tests` suite; run the exact filters in §6.3 and report
   the 4 unrelated pre-existing reds in §5 separately.
6. **Database safety:** Re-manifest `content/drama/pack.json` with the SessionHarness `pack-manifest` command (see §6.3)
   to the next version after any content edit (R2-08 is `2.0.50`), and run `helpers/dbq.ps1 drama-seed`
   on `DreamGenClone.Web/data/dreamgenclone.dev.db` ONLY — NEVER touch `dreamgenclone.snapshot.db`.
7. **Decision protocol (D-621a):** Decide any micro-detail cleanly, document in `DECISIONS.md` (`"agent decision —
   operator-vetoable"`), and keep going.
8. **Tag every claim** `[code]` / `[test]` / `[journal]` / `[inference]`.

### 6.2 Work Items (RW1–RW9)

- [x] **RW1 (R2-01 — Fix 47 Broken `EngineSettings` Test Fixtures):** **Implemented** (DECISIONS D-621i).
  - Supplied `HusbandWitness`/`HusbandInterrupt` via `DramaFixtures` in `DramaStepOrchestratorTests.BuildEngineSettings`,
    `GenesisTestData.Engine()` (which covers `DramaSessionCreationTests` and `DramaSessionOptionsTests`),
    `FirstRunFixture.Engine()`, and the three direct fixtures `SceneActBudgetTests`, `S3StartRungFrameTests`,
    `PresenceBeliefTests`.
  - Proof: `DramaStepOrchestratorTests`, `Ui.DramaSessionCreationTests`, `DramaSessionOptionsTests` and
    `DramaCommandTests` pass with **0** `husbandWitness`/`husbandInterrupt` failures. Re-verified counts:
    **26/61** Orchestrator, **19/34** Creation, **2/3** Options (the audit's 28/17/2 split was off; 47 total), plus
    **3 `DramaCommandTests`** failures from `FirstRunFixture.Engine()` — fixed in the same pass.

- [x] **RW2 (R2-02 — Fix 3 Broken `DramaCastAdmissionServiceTests` + Catalog Coherence Check):** **Implemented** (DECISIONS D-621i).
  - Seeded `FactType/witness-response` in `DramaCastAdmissionServiceTests`'s harness, `DramaStepHarness.BuildCatalog`,
    `DramaStepOrchestratorTests.BuildCatalog` and `FirstRunFixture` (shared `DramaFixtures.WitnessResponseFactType()`).
  - Fail-fast coherence check implemented in `DramaStepCatalogBuilder.LoadAsync` (the runtime pinned-catalog load
    path; `CatalogValidator` is pack-import/test-only and would not fail a session at load): when the pinned catalog
    carries `EngineSettings.husbandWitness`, require `FactType/witness-response` or throw `DRAMA-CFG-001`; regression
    test `DramaStepOrchestratorTests.CatalogLoad_MissingWitnessResponseFactType_FailsAtLoad` (1/1).
  - Proof: `DramaCastAdmissionServiceTests` passes **7/7** (0 failures); affected suites **121/121**.

- [x] **RW3 (R2-03 — Exempt `S3Departure` in `IsOpenEncounterActionCandidate` & `SeamHusbandMoveOwnsThePool`):** **Implemented** (DECISIONS D-621j).
  - `StoryletSelector.cs` (current anchors `IsOpenEncounterActionCandidate` ~:3284 and `SeamHusbandMoveOwnsThePool`
    ~:5922; the audit's 3273/5911 were stale): both match `EncounterSeamKind.S2EncounterOpen or EncounterSeamKind.S3Departure`.
  - Guard test `EncounterSeamTests.AnS3HusbandMove_IsEligibleAndNeverThrowsDramaSel002`; because the predicate is
    shared with the D-590/D-600 alternative passes, one consumer test per pass family was added in
    `SelectionAlternationTests` (stated intention, recent repeat, alternation, husband rotation). **5/5**.

- [x] **RW4 (R2-04 — Shared husband response policy, Option 3; supersedes the two-field `HusbandWitnessSettings` placement):** **Implemented** (DECISIONS D-621l).
  - `EngineSettings.cs`: new required `HusbandResponseSettings` block (`confrontJealousy` 60, `confrontTension` 55,
    `confrontDiscretion` 50, `giveSpaceCompersionFloor` 55, `giveSpaceVoyeurismCeiling` 45, `joinCompersion` 60,
    `joinAssertiveness` 60, `watchVoyeurism` 60, `watchRiskTolerance` 40) + `RequireHusbandResponse()`.
  - `PayloadSchemaValidator.cs`: required block, each 0..100. `DramaKindDescriptors.cs`: "Husband response policy"
    section. `content/drama/EngineSettings/engine.md`: authored block.
  - `HusbandWitness`, `DisplayWitness` and `WatcherPass` read the policy (constants removed); orchestrator/retry/headless
    pass it; `CommitInput.HusbandResponse` is required when the watcher pass resolves a witness.
  - Scope: give-space branch public-surface-only; `HusbandAcceptance` acceptance fallback and watcher `PerceptiveFloor`
    (35) stay in their own policies.
  - Pack `drama-core@2.0.48` (983 entries, hash `0a45a36b4b749852f6c8217ffe4800bb8b36e72a702237a41be60a95d7e2d4c2`)
    re-manifested and seeded; active pack state verified.
  - Tests: `HusbandWitnessTests.TheAuthoredResponsePolicy_ChangesTheGiveSpaceDecision`,
    `DisplayPerceptionDecisionTests.TheSharedResponsePolicy_ChangesTheDisplayResponse`,
    `S4WatcherArcTests.TheSharedResponsePolicy_ChangesTheWatcherResponse`, validator out-of-range/missing-block cases,
    descriptor field coverage; direct suites 300/300; D-621 filter 171 passed / 1 pre-existing red.

- [x] **RW5 (R2-05 — Fix `conceal.watcher.trail` Encounter-2+ Precondition & Non-Concealed Cue Exclusion):** **Implemented** (DECISIONS D-621o).
  - `content/drama/Storylet/conceal.watcher.trail.md`: the return-freshness group now accepts a post-return
    `observed-interaction{kind:'departure'}` as well as a post-return `slipped-away`; Encounter 2+ perceived departures
    remain eligible after Encounter 1's return.
  - `StoryletSelector.ApplyWatcherTrailReservation`: when `!HusbandConcealed(request) && !HasPerceivedDepartureCue(request)`,
    an eligible `conceal.watcher.trail` is excluded with `WatcherFollowCueFailure` regardless of `WatcherTrailPending`,
    so an unperceived/stale `slipped-away` cannot leak into the ordinary proposal pool; the concealed D-609 lane is
    unchanged and D-621n's unknown-destination cue still counts.
  - Tests: `EncounterSeamTests.AnUnperceivedSlip_ExcludesTheTrailFromTheOrdinaryProposalPool`,
    `EncounterSeamTests.ASecondEncounterPerceivedDeparture_AfterAReturn_KeepsTheTrailEligible`,
    `WatcherTrailCueTests.ASecondEncounterPerceivedDeparture_AfterAReturn_IsAPendingCatchUp` (3/3); related suites
    55/55; D-621 filter 225 passed / 1 pre-existing red; pack `drama-core@2.0.49` seeded.

- [x] **RW6 (R2-06 — Strengthen `PairPlacementIntegrity` Against Moving Withdrawn Husband Into `pairRoom`):** **Implemented** (DECISIONS D-621p).
  - `PairPlacementIntegrity.Filter` now takes the plan's `RoleBindings`; inside the authored-move-out check it also drops
    a prose move into a bound partner's current room (the bound wife and every bound other man) when the plan placed the
    mover elsewhere; the mover's own room never counts. `StateCommitter` passes `input.Plan.RoleBindings`.
  - Tests: four new `PairPlacementIntegrityTests` cases plus `StateCommitterTests.Commit_ProseReturnToThePairRoom_IsRejectedAfterWithdraw`;
    PairPlacement+StateCommitter **52/52**; D-621 filter **229 passed / 1 pre-existing red**. Pack `drama-core@2.0.49` unchanged.

- [x] **RW7 (R2-07 — Record `originLocationId` on `witness-response` `loc` for `sees` / `misses` Too):** **Implemented** (DECISIONS D-621q).
  - `HusbandWitness.Resolve`: `originLocationId` is passed to `EffectsOf` and `HusbandWitnessDecision.LocationId`, so
    `witness-response` always records the witness origin (relocating: the pair's origin; otherwise the scene); the
    sees/misses beats now carry `loc`.
  - `BeliefWriter` already rendered `at <loc>`; new test `BeliefWriterTests.AWitnessMissWithLocation_RendersTheRoomContext`
    confirms the miss line. `HusbandWitnessTests` sees/misses/relocation assertions added; **28/28** with the writer tests.
  - D-621 filter **229 passed / 1 pre-existing red**; orchestrator group **121/121**; pack `drama-core@2.0.49` unchanged.

- [x] **RW8 (R2-08 — Descriptions, `ObservabilityCatalogueTests`, EOL Normalization, Next Pack Bump & Seed):** **Implemented** (DECISIONS D-621r).
  - Updated `## Description` in the seven stale facilitate files (`give-the-room*`, `retire-early`, `look-away*`) from
    `mode=arranged`/`mode=suggested` to `mode=no-watch`.
  - `ObservabilityCatalogueTests` now asserts **187** fact types, **120** load-bearing and **67** texture, and lists both
    `observed-interaction` and `witness-response` as LoadBearing/Interpretive.
  - Normalized the 12 LF-warning files (`ReasonEvaluationTests.cs`, `reason.permission.md`, and the 10 spec `.md` files)
    to CRLF.
  - Re-manifested `drama-core@2.0.50` (983 entries, same payload hash) and seeded `dev.db` (`unchanged=980`,
    `skippedOperatorEdited=3`). For later content edits, bump from 2.0.50 with
    `dotnet run --project DreamGenClone.SessionHarness -- pack-manifest --dir content/drama --version <next>` (the DbQuery
    wrapper has no `pack-manifest` command), then run `helpers/dbq.ps1 drama-seed`.

- [ ] **RW9 (R2-09 — Fresh-Seed Live Verification of M2A & M3B + Same-Pass Doc Closeout):**
  - Run `icacls` Medium-integrity preflight on `DreamGenClone.SessionHarness.exe`.
  - Run fresh-seed live dev-DB **M2A** (observer cast, 24–30 steps) and **M3B** (caring-swinger cast, 24–30 steps) —
    omit `--seed`, never pin/script. Record session ids, seeds, and exact journal facts via `helpers/dbq.ps1`.
  - Update `DECISIONS.md` (append the next free `D-621` letter; do not reuse a taken letter), `DRAMA-BACKLOG.md` (D-621), `HOLISTIC-STATE-2026-11-29.md` (§2/§4),
    `HUSBAND-AGENCY-PLAN.md`, `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7, and check off RW1–RW9 + stamp status in this
    file (`D-621-IMPLEMENTATION-GAPS-ROUND2.md`).
  - **Attempted 2027-01-01 — NOT ACCEPTED.** M2A failed at step 7 on `conceal.watcher.trail` verification (**D-624**);
    M3B was stopped at head 19 with the operator's step-7 encounter-stall/touch-watch finding (**D-623**). The doc closeout
    is recorded; live acceptance remains owed and no further harness runs are authorized. R2-09/RW9 stays open.

### 6.3 Exact Build, Test & Seed Verification Commands

```powershell
dotnet build DreamGenClone.Tests --nologo
if ($?) {
  dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~HusbandWitness|FullyQualifiedName~EncounterSeam|FullyQualifiedName~HusbandAgencyContent|FullyQualifiedName~HusbandStanceBinding|FullyQualifiedName~WatcherFollowReservation|FullyQualifiedName~WatcherTrail|FullyQualifiedName~ReasonEvaluation|FullyQualifiedName~FactReconciler|FullyQualifiedName~CatalogValidator|FullyQualifiedName~DramaRetry|FullyQualifiedName~HeadlessSimulator|FullyQualifiedName~CelEffects|FullyQualifiedName~PairPlacementIntegrity|FullyQualifiedName~DisplayPerceptionDecisionTests|FullyQualifiedName~S4WatcherArcTests"
}
if ($?) {
  dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~PackValidityTests|FullyQualifiedName~PayloadSchemaValidatorTests|FullyQualifiedName~SceneBoundaryTests|FullyQualifiedName~StateCommitterTests|FullyQualifiedName~ViewBuilderTests|FullyQualifiedName~DisplayPretends|FullyQualifiedName~OmTouchReaction|FullyQualifiedName~DramaKindDescriptors|FullyQualifiedName~ObservabilityCatalogueTests"
}
if ($?) {
  dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~DramaStepOrchestratorTests|FullyQualifiedName~DramaSessionCreationTests|FullyQualifiedName~DramaSessionOptionsTests|FullyQualifiedName~DramaCastAdmissionServiceTests|FullyQualifiedName~DramaGenesisServiceTests|FullyQualifiedName~DramaGenesisRerollTests|FullyQualifiedName~HeadlessCommandTests"
}
```

Re-manifest & seed (`dev.db` only; the DbQuery wrapper has no `pack-manifest` command):
```powershell
dotnet run --project DreamGenClone.SessionHarness -- pack-manifest --dir content/drama --version <next>
if ($?) { helpers/dbq.ps1 drama-seed }
```
