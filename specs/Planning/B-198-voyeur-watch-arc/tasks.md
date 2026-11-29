# B-198 — Tasks

**Authority:** `README.md`, `spec.md`. Every phase ends with the suite green (no new failures against the documented
baseline) and, from Phase 5 on, with that phase's acceptance criteria demonstrated.

**Not in this plan:** the platform fixes discussed alongside it (the retry/rewind surface). They are independent.

---

## Phase 0 — Verify seams (read-only)

| # | Task | Exit |
|---|---|---|
| T0.1 | Re-read `ConcealmentStoryletConverter.cs` (the `WatcherTake`/`WatcherFollow` methods and `Prohibition`s), `CelFunctions.cs` `Unobservable`/`Hidden`, `CelEvaluator` dispatch, `CelTypeChecker` predicate groups, `CelPlainLanguage` predicate cases, and `StateCommitter.Influences` (`:1265-1285`). Record their exact current shapes in the task notes. | Notes recorded; no edits. |
| T0.2 | Confirm the content pipeline end to end: `ConvertRunner.RunAsync` writes `content/drama/**` + `pack.json`; `DbQuery drama-seed` loads it; `DramaCatalogStore` bumps `Version` on payload-hash change (`:82`, `:127`, `:223`). | The three commands named and their flags confirmed. |
| T0.3 | **Regeneration-diff gate.** Run `convert` into a scratch directory and diff it against the checked-in `content/drama`. If there are pre-existing differences (the checked-in pack is stale relative to the converters), do **not** regenerate wholesale — see T4.2 for the fallback. | Diff size recorded; regeneration path chosen. |
| T0.4 | Confirm the 3 control sessions still resolve: `fab77aa8…`, `247e4781…`, `0cebe4e5…`, and that their `concealed`/`watch-response`/`finish` fact counts match `README.md` §2. | Counts match. |

## Phase 1 — The `unwatched` predicate

| # | Task | Files |
|---|---|---|
| T1.1 | Add `Unwatched(ICelState, string, string)` exactly as `spec.md` §3.1. XML doc: what it means ("as far as the pair can tell, nobody is watching"), why it is not `Unobservable`, and that a concealed third party is skipped. | `Domain/RolePlay/Drama/Cel/CelFunctions.cs` |
| T1.2 | Dispatch case `"unwatched"` beside `"unobservable"`. | `Domain/RolePlay/Drama/Cel/CelEvaluator.cs` |
| T1.3 | Add `"unwatched"` to the two-arg Bool predicate group (the `unobservable`/`hidden` case). | `Domain/RolePlay/Drama/Cel/CelTypeChecker.cs` |
| T1.4 | Plain-language sentence for the editor (beside the `"hidden"` case), e.g. *"nobody who knows is watching them"*. | `Web/Application/RolePlay/Drama/Editors/CelPlainLanguage.cs` |
| T1.5 | Tests: evaluation table in `CelEvaluatorTests` (visible third → false; concealed third → true; covered pair in a crowd → true; released watcher → false; not together → false) and arity/typing in `CelTypeCheckerTests`. Add `Unwatched_IgnoresTheWatcherTheyCannotSee` to `PresenceBeliefTests` **without touching** `Unobservable_IsTheCoverAwarePredicate_NotThePhysicalAlone`. | `Tests/RolePlay/Drama/Cel/`, `Tests/RolePlay/Drama/Presence/PresenceBeliefTests.cs` |

**Exit:** A1 green; `unobservable`'s pinned test unchanged and green.

## Phase 2 — The storylets

| # | Task | Notes |
|---|---|---|
| T2.1 | `WatcherSuspect()` → `conceal.watcher.suspect`. | `spec.md` §4.1. `wife` renders `false`: her prompt must not carry his suspicion. |
| T2.2 | `WatcherStakeout()` → `conceal.watcher.stakeout`. | §4.2. Solo beat: `roles` is `[husband]` only. This is the point of the beat — it must not bind the pair. |
| T2.3 | Re-gate `WatcherFollow()`. | §4.3: delete `hidden(husband)`, delete the `intimacy-step` term, add the suspicion/kink gate, add `fact('concealed', …, channel: 'Private')` to the effects, raise the interest band, add "either of them leaving this place" to `mustNot`, update the XML doc (the current doc argues for the `hidden` gate — that reasoning must be replaced, not appended to). |
| T2.4 | `WatcherAbandon()` → `conceal.watcher.abandon`. | §4.4. Must write both `advance-refused` and the `cover: 'none'` release. |
| T2.5 | Fix `WatcherTake()`'s gate. | §4.5: `not exists(fact('concealed', {agent: husband, cover: 'dark'}))` → `not hidden(husband)`. Update its XML doc with the append-only reason. |
| T2.6 | Register all five in `Convert()`, keep the ordinal sort. | `ConcealmentStoryletConverter.Convert()` |

**Exit:** the pack parses; `PayloadSchemaValidator` accepts all five; each beat's CEL type-checks against its own
bound roles (`AssertExpression`-style test).

## Phase 3 — The content swaps

| # | Task | Files |
|---|---|---|
| T3.1 | Swap `unobservable(wife, other)` → `unwatched(wife, other)` in all 12 `finish.*`. | `FinishStoryletConverter.cs` |
| T3.2 | Swap `not unobservable(wife, other)` → `not unwatched(wife, other)` in `cover.pair.take` and `frame.cover.take`. | `ConcealmentStoryletConverter.cs`, `FrameStoryletConverter.cs` (whichever authors `frame.cover.take` — confirm in T0.1) |
| T3.3 | Grep the pack for remaining `unobservable(` uses and record each as intentional (only the temptation/exhibition families may keep it, and currently none do). | — |

**Exit:** `ConcealmentContentTests.EveryFinishPrecondition_ReadsUnobservable_AndTheSceneScopedRefusals` is renamed and
asserts `unwatched`; the cover-take gates assert `not unwatched`.

## Phase 4 — Pack regeneration and seed

| # | Task | Notes |
|---|---|---|
| T4.1 | Regenerate the pack (`convert` → `content/drama`), then `drama-seed` against the dev DB. | `pack.json` `entryCount` goes 672 → **675** (+3 beats); `packHash` is written by the writer — never hand-edited. |
| T4.2 | **Fallback if T0.3 found pre-existing drift:** hand-edit the four `.md` files under `content/drama/Storylet/` (the five beats: 3 new, 2 modified) + the 14 gate strings, seed them, and then reconcile the converters in the same commit so the next `convert` reproduces the pack. Do not ship a pack that the converters cannot reproduce. | The `.md` files are generated artefacts; the converters are the source of truth. |
| T4.3 | Verify the seed report (`inserted` = 3, `upgraded` = 2 for the changed storylets, `skippedOperatorEdited` = 0) and that `DramaCatalogEntries` carries the five ids at version 1 (new) / 2 (changed). | `DbQuery drama-seed` stdout + a `sql` query. |
| T4.4 | Confirm old sessions are unaffected: their `PinnedCatalogJson` still names the old versions, and a retry of an old step still refuses a changed storylet version with `DRAMA-CFG-001` (expected, unchanged behaviour). | One old session opened read-only; no replay failure. |

**Exit:** A7's pack tests green; the dev DB serves the new pack.

## Phase 5 — Tests

| File | Change |
|---|---|
| `ConcealmentContentTests.cs` | **Rewrite** `TheWatcherFollowBeat_FollowsThePair_AndDoesNotRenderThem` (it asserts `hidden(husband)` and `DoesNotContain("fact('concealed'")` — both flip; keep the `renders` assertions). **Rename/rewrite** the finish test to `EveryFinishPrecondition_ReadsUnwatched_…`. **Add**: `TheStakeout_IsSoloAndBindsOnlyTheHusband`, `TheStakeout_PaysOffOrThePairNeverCome`, `TheAbandon_ReleasesConcealmentAndRecordsTheMiss`, `TheSuspect_WritesTheBeliefThroughTheFactInfluence`, `TheTake_GateIsHidden_NotExistence`. |
| `S4WatcherArcTests.cs` | Add the end-to-end arc: stakeout → pair arrive → `intimacy-step` → `watch-response: watch` → `finish` in the same step → the pair's `PRESENT` excludes the watcher. Use the existing scripted-renderer harness; no new fixture pack. |
| `FinishWillingGateTests.cs` | Add one case: a concealed watcher in the room no longer blocks the finish gate (the old expectation is the bug). |
| `PresenceBeliefTests.cs` | New `Unwatched` test only. Do not edit the `Unobservable` test. |
| `CelEvaluatorTests.cs`, `CelTypeCheckerTests.cs`, `CelEffectsTests.cs` | The predicate table and typing. |
| `PackValidityTests.cs`, `PackCatalogValidationTests.cs`, `PackSeedingTests.cs` | Run; expect green (no new kinds, no new fact types). |
| `SelectionVarietyTests.cs`, `SceneLoopTests.cs`, `ThemeLivenessTests.cs`, `FirstRunTests.cs`, `DramaSoakTests.cs` | Run; these are statistical and are the early warning that the raised interests distort the pool. Record any delta in the task notes rather than adjusting thresholds blindly. |

**Exit:** A2–A7 demonstrated by tests or by the Phase 6 run; no new suite failures.

## Phase 6 — Live A/B and tuning

**Arms.** Control = the current pack (or the three historical control sessions, which have the same preset pins).
Treatment = the B-198 pack.

**Run** (3 seeds per arm, The Party, 30 beats, husband pinned to the concealed-watch shape):

```powershell
dotnet run --project DreamGenClone.SessionHarness -- drama-create `
  --source-db DreamGenClone.Web/data/dreamgenclone.dev.db `
  --out artifacts/review-sessions/b198-treatment --scenario "The Party" `
  --seed 20261126 --max-steps 30 --runs 3 `
  --husband-personality husband.observer `
  --husband-dimension disposition.voyeurism=85 `
  --husband-dimension disposition.riskTolerance=45 `
  --husband-dimension disposition.compersion=58
```

**Metrics** (per run, from the working DB copy's `DramaFacts` / `DramaSteps`):

| Metric | Query shape | Target |
|---|---|---|
| stakeout fires | `FactTypeId='concealed'` steps whose `PlanJson.storyletId='conceal.watcher.stakeout'` | ≥ 1 per run |
| follow fires | same, `'conceal.watcher.follow'` | ≥ 1 per run |
| payoff | `FactTypeId='watch-response'` | ≥ 1 per run |
| sees it through | `FactTypeId='finish'` in a step where `concealed` is in force | ≥ 1 per run |
| miss recorded | `FactTypeId='advance-refused'` with `beat='agenda:watchful'` | present when the stakeout misses |
| no leaks | `concealed` facts in force at the last step without a payoff | 0 |
| privacy | the pair's rendered scene never names the watcher while he is concealed and unstaged | 0 occurrences |

**Tuning knobs, in order:** `follow` interest base, `abandon` interest base, `stakeout` cooldown. Do not tune
`unwatched`; it is a semantic, not a dial.

**Exit:** A3, A4, A5, A6 on at least 2 of 3 seeds; the third seed's failure explained (a legitimate miss counts as a
pass for A5).

## Phase 7 — Optional, only after Phase 6 (each independently shippable)

| # | Task | Why |
|---|---|---|
| T7.1 | **Perception gate on `follow`** (`seen`/`overheard` within 1 beat) | Makes the chase a guess and the miss more frequent. Rejected for v1 because the hidden watcher never writes a `seen` fact for the departing pair (§6 D5). |
| T7.2 | **`conceal.watcher.pretend`** — writes `hides-knows` + `feigns-innocence` when she asks where he has been | The "he pretends to be unaware" half, socially. `feigns-innocence` is currently written by nothing. |
| T7.3 | **`watch.*` gates → `hidden(husband)`** (three storylets) | §8.1: append-only `exists(fact('concealed'…))` keeps them eligible after a release. Small, independent, recommended. |

## Phase 8 — Documents

| # | Task |
|---|---|
| T8.1 | Record the decisions in `specs/Planning/B-170-rp-engine-holistic-analysis/IMPLEMENTATION-DECISIONS-2026-11-19.md` as amendments to **S1b-7** and **S1b-9** (the finish gate now reads `unwatched`; a concealed watcher no longer keeps the pair observable *to themselves*). |
| T8.2 | Amend `SCENE-FRAMING-DESIGN.md` §A.4/path (iv): the "pair's scene ends normally" line is now implemented through `unwatched`, not blocked by `unobservable`. |
| T8.3 | Note the five beats in `DRAMA-BACKLOG.md`'s watchful family, with the measured pre-state (3 concealments / 0 releases / 0 `watch-response`) and the Phase 6 result. |

---

## Definition of done

1. `unwatched` ships with A1 and its tests; `unobservable` is byte-identical in behaviour.
2. Five beats ship in the pack; the three new ones are reachable in a live run (A2/A3/A5).
3. A concealed co-located watcher can see a `finish` commit (A4) and the pair's scene never names him.
4. No session ends with a stale `concealed` fact (A6).
5. Pack validates, seeds, and is reproducible from the converters.
6. A/B recorded with the metrics table above, and the tuning record says what was changed and why.

## Rollback

Revert the converter commit, re-run `convert` + `drama-seed` (this upgrades the rows back, bumping their versions
again — expected), and delete the treatment sessions. Old sessions are unaffected throughout: they pin their catalog,
and replay never re-derives eligibility.

## Test matrix at a glance

| Layer | Files | Owning phase |
|---|---|---|
| CEL function | `CelFunctions.cs` | 1 |
| CEL registration | `CelEvaluator.cs`, `CelTypeChecker.cs`, `CelPlainLanguage.cs` | 1 |
| Predicate semantics | `PresenceBeliefTests.cs` (new test), `CelEvaluatorTests.cs`, `CelTypeCheckerTests.cs` | 1, 5 |
| Content shape | `ConcealmentContentTests.cs` (5 new/changed tests) | 2, 5 |
| Arc end to end | `S4WatcherArcTests.cs`, `FinishWillingGateTests.cs` | 5 |
| Pack integrity | `PackValidityTests.cs`, `PackCatalogValidationTests.cs`, `PackSeedingTests.cs` | 4 |
| Pool statistics | `SelectionVarietyTests.cs`, `SceneLoopTests.cs`, `ThemeLivenessTests.cs`, `FirstRunTests.cs`, `DramaSoakTests.cs` | 5 |
| Live | `drama-create` A/B | 6 |
