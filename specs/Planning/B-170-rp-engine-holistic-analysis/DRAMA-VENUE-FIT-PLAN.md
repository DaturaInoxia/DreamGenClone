# Drama venue fit — implementation plan (D-384, reconciled 2026-12-16)

**Status: PLAN — reconciled, NOT approved, NOT implemented.** Operator, 2026-12-15: *"NO DO NOT IMPLEMENT. JUST
PLAN."* This pass reconciles that plan with the current route architecture and the review findings. It changes
no engine code, content, DB row, test, app process or harness run. Nothing below executes without the operator's
explicit answer to §3 and a separate implementation go-ahead. The design (the law, the situation catalog, the
venue-fit table, the proposed field values, the route contract) is
[`DRAMA-VENUE-FIT-SPEC.md`](DRAMA-VENUE-FIT-SPEC.md).

**Reconciliation amendments 2026-12-16.** This revision supersedes the earlier plan where they conflict:

1. **One route authority.** D-384 is a venue-candidate/scoring layer feeding D-385's `ExposureRoutePlanner`; it is
   not a second relocation path. `ScenePlacement`, `PreconditionWindow` and `RelocationApplied` read the same
   resolution. `AffairPlacement.Choose`/`ChooseRoom` and `LocationMap.MostPrivate` retire after caller migration.
2. **Duration is authored on the frozen policy.** `ActBudgetPolicy.venueDuration.minOpportunity` is the fit
   input; packets select cells, the frame freezes the requirement, and the venue layer reads it. No inference
   from frame budget, act family, prose or situation name.
3. **Privacy is re-scaled deliberately.** The proposed table preserves the 67 enclosed/private edge and 33
   plain-sight edge; exposure/occupancy/traffic remain separate inputs. `DesireAcceptance`, `IntensityExecutor`
   and the two display CEL predicates are real privacy consumers and are in scope. Campground must be complete
   before the new required fields ship.
4. **Husband state has a source.** The environment authors `husbandPresence`; traffic is never used as a proxy
   for his alertness. `Unknown` is fixture-only, and a missing authored field is `DRAMA-CFG-002`.
5. **No legacy fallback.** The old statement that existing sessions run the old shape for their life is
   withdrawn. Old pinned snapshots have no venue inputs: they are blocked from venue-aware steps with an explicit
   upgrade-required diagnostic, or explicitly upgraded by an operator-approved migration. There is no dual read.
6. **Configuration, not magic.** The new coefficients and floors are a required, UI-backed `VenueRiskSettings`
   block. The existing hardcoded multiplier pattern is not extended.
7. **Prompt wiring is named.** `SceneBrief` carries the authoritative cover story, the route clause names the
   leaving/walk/destination, and the continuity clause carries the active place's explanation. Exact sites and
   severities are in §2.
8. **Acceptance is honest.** Unit/integration tests prove eligibility and reproducibility; one operator night
   proves the catalog surfaces without coercion. Unit fixtures never force the operator's example outcomes.

The earlier 2026-12-15 patch remains historical rationale (privacy values, husband-state term, scale,
every-venue fields, bunkie split, routeOdds 55, cost re-pricing, voyeur text) except where this reconciliation
explicitly replaces it.

---

## 1. Root cause

The single authored `encounterRisk` field (D-263) conflates two dimensions — interruption odds and the cost of
being discovered — carries no prose the prompt can use, has no route term, and the ranking
(`AffairPlacement.Score`) is duration-blind. The operator's goal (2026-12-15) cannot be expressed with it:

> all locations used, not on a recorded been-there or cooldown; the variations in the actors' states and the
> situation should surface different locations that serve different acts.

A high-odds/low-cost place (the hot tub) and a low-odds/high-cost place (the couple's room) are one number
today; a long frame can route to a `some`-window place and be trimmed after arrival; the pair's cover story
never reaches the prose.

## 2. The proposed fix — the slice, file by file

### 2.0 The one decision path (binding)

`ExposureRoutePlanner` remains the route decision. D-384 supplies it with **eligible, priced venue candidates**.
The one resolution must serve, in the same step:

- `ScenePlacement.TryResolve` for `private`, `private-if-needed`, and `private-room`;
- `PreconditionWindow.SatisfiedByRelocation` and `ScenePlacement.RelocationApplied`;
- `ExposureRoutePlanner` for frame policy/stuck/D-284/exposure routes;
- `DramaStepOrchestrator`/headless/preview selection, the route successor frame, and the contract.

There is no separate `MostPrivate` branch, no broad `Choose`/`ChooseRoom` fallback, and no second scorer for a
producer. The `routeRequired`/`routeNeeded` decision, named producer, once-only route, occupancy/visible-husband
rule, exposure gate, and `RouteCompletedAtStep` successor stay exactly where D-379/D-385 put them. A route is
reserved only when an eligible producer/destination survives; a failure returns the existing named
`exposure:no-eligible-route`/`presence:scene` style result rather than forcing a venue.

### 2.1 Files and responsibilities

| # | file / area | reconciled change |
|---|---|---|
| 1 | `ScenarioSetup.cs` — `LocationDefinition`, `ScenarioEnvironment` | Replace `EncounterRisk` with `InterruptionOdds`, `DiscoveryCost`, `CoverStory` + `CrowdDependence`, `RouteOdds`. Every venue requires all values (0..100; `RouteOdds` 0 permitted); `CoverStory` may be empty only when the authored dependence is `never`. Add required `ScenarioEnvironment.HusbandPresence` (`active`/`asleep-or-passed-out`). Retire `RiskNote` into cover-story/migration; no runtime read of the old shape. |
| 2 | `ActBudgetPolicy.cs`, `ActBudgetPolicyPacket.cs`, `EncounterFrame.cs`, `BudgetPolicySelection.cs`, `EncounterFrameResolver.cs` | Add `venueDuration.minOpportunity` (`brief`/`some`/`long`) to every policy cell; add required route `targetScope` where the cell routes. Packet selection and frame freeze copy these values. No default cell/fallback. The frame carries the frozen values; no per-beat re-resolution. |
| 3 | `EngineSettings.cs`, `DramaKindDescriptors.cs` | Add required `VenueRiskSettings` with the score coefficients/buckets and private-enough policy values; validate all members and expose them in the EngineSettings editor like `exposureRisk`. No runtime defaults. |
| 4 | `SceneAssetModels.cs`, `SceneAssetRepository.cs`, location service/DTO, Location Studio UI | Persist the new location columns and narrow setters; edit every field including cover/crowd/route/husband environment fields. Keep the Asset Manager row as the single projection author (operator ruling B). Update exact ordinals/shutdown paths; no schema change to a tracked DB. |
| 5 | `DramaLocationsProjector.cs`, `PayloadSchemaValidator.cs`, `GenesisCelState`/`StateCelView` | Project the COMPLETE venue set and REQUIRE every venue field on both pack locations and asset-backed locations; migrate fixtures. Remove the "only private-enough needs risk" rule. `PrivacyFromPathHints` stays an editor-authoring hint, not a production substitute. Update the privacy map with the authored values. |
| 6 | New `DreamGenClone.Domain/RolePlay/Drama/World/VenuePlacement.cs` (exact name at implementation) + `VenueRequirement`/`VenueCandidate`/`VenueRoute` | The one pure candidate resolver: path/route reachability, owner/occupancy, duration fit, exposure/frame floor, target scope, stay/move pricing, and complete `Reasons`. Inputs are authored/config values only; no I/O, clock, randomness, hidden place filter or history. |
| 7 | `AffairPlacement.cs`, `LocationMap.cs` | Repurpose `Score` for one venue candidate, or fold it into `VenuePlacement`; retire `Choose`, `ChooseRoom`, `MostPrivate`, and the old `EncounterRisk` branch. Keep and test `PresenceFor`, `OccupiedByHusband`, `RiskTolerance` only while they have one consumer; share, rather than duplicate, occupancy logic. Every transition caller must migrate in the same slice. |
| 8 | `ExposureRoutePlanner.cs`, `StoryletSelector.cs`, `PreconditionWindow.cs`, `ExposurePolicy.cs` | Feed one `VenueRequirement` into the planner. Preserve identity/producer/once-only semantics. Producer target scope is authored: `private-room` keeps non-shared rooms; `venue-eligible` permits a qualifying shared place (the hot-tub decision). Require the destination's exposure gate and privacy/duration before score. Reuse the same resolution in precondition/relocation. |
| 9 | `DramaStepOrchestrator.cs`, `HeadlessSimulator.cs`, `HeadlessWhatIfPreview.cs`, `DramaPreviewSnapshot.cs` | Build the one environment/exposure/affair context once; pass it to selection, precondition, route, brief and contract. Replace `AffairPlacement.Ambient(agents, null, null)` headless/missing-environment paths with explicit venue-capable contexts; no null-hidden fallback. Account for all 4+1 direct lane entry points and the tests named in §4. |
| 10 | `SceneBrief.cs`, `SceneBriefBuilder.cs`, `ContractBuilder.cs` | Carry the selected venue's authoritative `CoverStory`/route path in frame/brief. The brief reads environment/traffic/walk-in from the shared `ExposureContext`. `RelocationClause` renders the actual leaving/walk/arrival plus the route's cover context; `ContinuityClause` keeps the place dressing and the active cover context. The story is an available explanation, never proof that anyone believed it and never a replacement for the real act/presence checks. No cover text from a stale/non-selected venue. |
| 11 | `DramaEncounterRisk.cs` → new `DramaVenueValues`; `Program.cs`; new `content/drama/location-venues/*.json` | One idempotent, backup-first, conflict-reporting applier for privacy/odds/cost/cover/route and the environment/cell config. Validate ids, counts, ranges, cover/crowd coherence, route topology; refusal leaves DB unchanged. Do not write the snapshot DB. Document the command in dbquery reference. |
| 12 | `content/**` source and generated pack | Author/update Party (13) and Campground (21) venue rows, 67/33 privacy scale, `VenueRiskSettings`, environment husband-presence, policy `venueDuration`/target scope, and the den label. Preserve the two CEL thresholds only if operator confirms; regenerate the pack through the approved source path (no hand-edit of generated `pack.json`, no converter edits without explicit approval). |
| 13 | `AffairPlacementTests.cs` and new `VenuePlacementTests`/`VenueRouteTests`, projection/validator/persistence tests, UI/descriptor tests, privacy-consumer tests | Convert the direct fixture shape explicitly; prove the bands/requirements and the situations in the matrix (§5). Each changed shared primitive gets consumer-family tests (AGENTS.md). Targeted runs only. |
| 14 | Design docs/backlog/decisions | Update D-384 spec/plan, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `ENCOUNTER-ENGINE-REFERENCE.md`, `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md`, `NIGHT-INVARIANTS` if an invariant changes, and append `DECISIONS.md`. Same pass as the code. |

### 2.2 The scoring contract to implement (proposed values, not defaults)

`VenueRiskSettings` supplies all coefficients. The initial proposed shape is:

```
stayCost = (interruptionOdds / 100) * traffic * discoveryCost
           * discretion * tropeDecay * husband * (1 - tolerance / 100)

moveCost = route is a stay ? 0
         : (routeOdds / 100) * pathCost * traffic * husband * (1 - tolerance / 100)

score(candidate) = privacy - stayCost(destination) - moveCost
```

- `pathCost` = the last non-destination node on the resolved path's authored `discoveryCost` (the bunkie walk
  pays the yard's 20). It is not `0.6 × destinationCost`, not the destination's cost, and not a sum of all hops.
  A stay pays no route cost. A missing origin/path is a no-route/config result, never zero-cost.
- `traffic`: proposed High 1.2 / Low 1.0 / None 0.6, read from the selected environment.
- `discretion`: proposed Relaxed 0.9 / Normal 1.0 / Critical 1.15.
- `tropeDecay`: crowd-dependent stories only, proposed guests-up 1.0 / thinning 1.2 / asleep 1.4; `always` 1.0.
  (The three crowds are one named function of the selected environment; it is not a second clock.)
- `husband`: participant 0.15 and no-husband 0.8 remain proposed whole factors; otherwise
  `proximity * state` where proximity is co-present 1.25 / nearby 1.15 / elsewhere 0.9 / absent 0.5 and state is
  active 1.0 / asleep-or-passed-out 0.35. `Unknown` is fixture-only. A visible co-present husband excludes the
  place as a destination before scoring; a concealed one remains visible to the risk price but is not occupancy.
- `RiskTolerance` remains the live pair read; the raw tuple, each coefficient, scaled terms, and final stay/move
  result appear in `Reasons`. No `HouseIsQuiet` extra multiplier is retained in the reconciled proposal; its
  effect is already represented by environment traffic and authored husband presence.
- All numeric parameters above are candidates for `VenueRiskSettings`, not literals. The one-time formula and
  the old D-263 formula cannot coexist. A missing parameter is `DRAMA-CFG-002`.

### 2.3 Privacy re-pins and data requirements

The implementation must do all of the following together:

1. Preserve the proposed 67 private/enclosed and 33 plain-sight semantic edges or obtain an explicit changed
   value from the operator; `SuitableEnoughScore`, `PrivateEnoughPrivacy`, the private cell floors, and
   `VenueRiskSettings.plainSightPrivacy` may not duplicate silent constants.
2. Re-test `ExposurePolicy`, `ActSituationDerivation`, `SceneBriefBuilder`, `IntensityExecutor`,
   `DesireAcceptance`, `StateCelView`/`CelEffects`, `PreconditionWindow`, and `SceneTableau` against the new
   table. `IntensityExecutor` and `DesireAcceptance` are continuous consumers, so their behavior changes are
   reported, not hidden or "corrected" with per-row magic.
3. Confirm or re-author the two explicit CEL thresholds (`wife.invites`, `wife.performs-for-him`); migrate the
   source content through the normal path, not by editing generated pack output.
4. Author the complete campground table and environment/policy mappings BEFORE the `VenueRiskSettings` /
   all-venues requirement lands. Party-only with a later campground is not a valid deployable state.
5. Sync the den label everywhere (asset DB, risk/venue source, room graph) through the writer/applier; identify
   why asset edits drifted before assuming a file edit fixes it.
6. Remove `EncounterRisk` references from projections, validators, tests, docs and migration commands only in
   the approved code slice. Preserve old DB values as migration input; never dual-read them.

## 3. Decisions this plan needs answered before code

**Proposed / settled as design (not authorization to implement):**

- Privacy table (spec §1a), old risk → discovery cost, fresh interruption odds, hot-tub 15 / garden 25 / den 30,
  bunkie split, destination routeOdds 55, `odds/100 × cost`, every venue authored, no `Looking`, path-node
  pricing. These are retained proposed values; each remains operator-tunable.
- 67 private/enclosed, 33 plain-sight, private cell floors 67, and no change to scene-kind precedence.
- Route trigger/producer/once-only semantics stay with D-379/D-385. Venue scoring cannot override a hard
  boundary/consent, visible occupancy, physical exposure cap, or frame policy.
- The formula in §2.2 replaces the D-263 `quiet` term and old hardcoded coefficient path; tolerance remains live.

**Still operator decisions before implementation:**

1. **All authored values.** Approve/tune spec §1a/§5 for BOTH scenarios, including every `routeOdds` cell
   currently shown as `—` and every cover/crowd dependence. Missing cells cannot be implemented as omitted.
2. **The score coefficients.** Approve the §2.2/VenueRiskSettings values. If a term changes (e.g. route need
   discretion), it is changed here and in the persisted config, not silently in code.
3. **Shared venue targets.** Recommended: brief/exposure routes use `venue-eligible`, so the hot tub can be a
   destination; `private-room` remains non-shared rooms only. `CurrentOnly` never routes.
4. **Duration requirements.** Approve the spec §5B cell table or tune it. In particular, confirm `brief.urgent
   some`, `brief.ordinary/lingering long`, and `facade ordinary brief`.
5. **Husband-presence mapping.** Approve Party `party`/`party-winding-down`/`morning` = active,
   `house-asleep` = asleep-or-passed-out, and the campground equivalents.
6. **Privacy-consumer acceptance.** Confirm unchanged 67/33 thresholds; confirm the two display CEL predicates
   remain at 20 under the new values or specify a content change; accept the reported
   Intensity/Desire behavior re-baseline (or specify separate tuning). No 0.5 compatibility factor may be
   invented to preserve old numbers.
7. **The marital bed at dead hours.** Given the proposed values it can outrank the den when the husband is
   elsewhere/asleep. Choose explicitly: allow it (a legal high-fit venue), add a named owner/config term, or
   suppress it by a named route-target rule. Do not let a later agent silently "fix" it.
8. **Across-the-landing.** Either author an adjacency that makes the guest rooms nearby, or accept the graph's
   elsewhere reading. The formula must not assume a special case.
9. **Legacy sessions.** Recommended: old `ResolvedSetupJson` sessions are upgrade-required before any new
   venue-aware step (read-only/export remains). If an in-flight session must continue, approve a separate
   one-time snapshot migration with backup/rollback and journal treatment. No dual runtime read.
10. **Prompt scope.** Recommended: ranking and cover-story wiring land together. Splitting ranks may be safer
    operationally, but it must be a named second approval unit and must not be called the complete feature.
11. **Campground source completeness.** Approve its values/thresholds/environment mappings in the same decision
    unit as the Party values; there is no scope for shipping code while Campground is incomplete.
12. **Data/source writers.** Confirm the existing Asset Manager/catalog/DbQuery paths for all venue/environment/
    policy/VenueRiskSettings writes. If any config has no writer, stop and approve the source/migration path
    rather than editing generated output or adding an app-side fallback.
13. **Den label source.** Confirm the authoritative rename writer and include the em-dash label in the source;
    verify by re-query, not only by file diff.

## 4. Blast radius and consumer checklist

### 4.1 Route/selection consumers

- `StoryletSelector` exposure gate, S2 private-route reservation, D-284/shared scene-exit, manager exposure
  route re-selection; `ScenePlacement` allow-relocation/refusal re-resolution, arena direct location, believed-place
  direct relocation; `PreconditionWindow` remains the same destination/relocation decision.
- `ExposureRoutePlanner` current route state/failures; D-379 route guard, D-386 preserving relocation candidates
  at a spent scene; D-385 occupancy/display separation.
- Harness/preview/headless: `HeadlessSimulator`, `HeadlessWhatIfPreview`, `DramaPreviewSnapshot`,
  `PreconditionWindow`, all direct `LocationDefinition` fixtures and `AffairPlacement.Ambient` callers.
- `SceneBoundary`, `EncounterFrame.Routed`, `StateCommitter` only read the resulting committed route/frame; if
  their behavior changes more than the frozen requirement fields, stop and re-scope.

### 4.2 Privacy consumers (all must be reviewed/re-tested)

- `ExposurePolicy` frame floor; `StoryletSelector` route floor; `ActSituationDerivation` private kind;
  `SceneBriefBuilder` plain-sight/exposure; `IntensityExecutor` continuous intensity; `DesireAcceptance`
  continuous exposure; `PreconditionWindow` private-enough destination; `LocationMap` private-enough reader
  and `MostPrivate` retirement; `ActSituation`/private policy cell floors; `SceneTableau` diagnostics;
  `CelEffects`/`CelEvaluator`/`GenesisCelState`/`StateCelView`/`IgnitionFactView` readers; any CEL expression
  with a privacy threshold (the two named display rows; a pack-wide recheck is still required after regen).
- `PayloadSchemaValidator` range and exposure metadata rules; `DramaLocationsProjector` all-venue requirement;
  `DramaEncounterRisk` retired; every direct fixture that previously omitted `EncounterRisk`.

### 4.3 Persistence/UI/docs

- `SceneAsset` row columns/ordinals/UPDATE/insert/select lists, location service and Location Studio; the
  guided EngineSettings editor and ActBudgetPolicy/Packet editors (venue duration/scope); environment JSON
  field UI; pack seed / `GenesisCatalogBuilder` / `DramaStepCatalog` pinned values.
- D-317 visible-husband occupancy; D-379 frame route; D-385 exposure/display separation and manager retirement;
  D-386 route candidate preservation. These are regression-tested by name.

## 5. Test and acceptance matrix

### 5.1 Focused deterministic tests (must pass before any night)

**Config/projection/persistence**
- Missing/empty/out-of-range value for each new field on a venue ⇒ named `DRAMA-CFG-002`; this includes
  cover/crowd mismatch, missing route odds, malformed environment husband-presence, missing venue duration and
  missing `VenueRiskSettings` member.
- Every shipped Party and Campground asset-backed place projects with every required value; no production
  `EncounterRisk` reference remains; all `ResolvedSetupJson` writes contain the new fields; old snapshot fails
  with the chosen upgrade-required diagnostic.
- Repository round-trip retains every new field through INSERT/UPDATE/Get and Location Studio save; editor
  descriptors expose all fields; DbQuery applier is idempotent, backs up, reports conflicts and rolls back.
- Pack validates; VenueRiskSettings UI round-trips; ActBudgetPolicy cell/packet/frame freeze all carry
  venue duration/scope.

**One resolver / route semantics**
- `ScenePlacement.TryResolve`, `PreconditionWindow`, `RelocationApplied`, `ExposureRoutePlanner`, and the
  contract all name the same destination for each producer. No MostPrivate/Choose/ChooseRoom path remains.
- Stay candidate pays no route; the bunkie move pays yard 20, not 48/80 and not two hops; no path is a named
  no-route; a hidden husband does not create occupancy; a visible husband does.
- Duration bands: long rejects `some`/`brief`; some rejects `brief`; long accepts long/open; route doesn't
  trim after arrival. Missing duration fails.
- A candidate failing exposure/privacy/duration never becomes a route by virtue of score; a route scores only
  eligible candidates; no eligible route returns the named failure; `routeRequired` fails rather than staying
  in a noncompliant place; `RouteIfNeeded` may stay when already compliant.
- `venue-eligible` can select hot-tub for a brief/exposure need; `private-room` cannot select any shared place;
  `CurrentOnly` has no route. The D-379 once-only successor and D-386 route reservation remain green.
- `RouteRequired`, `RouteCompletedAtStep`, `PrivacyFloor`, `MayRouteToPrivate`, and scene-kind values are
  copied unchanged by the new frame requirement fields.
- Absent/undiscoverable history: no location-memory/cooldown eligibility or state is introduced.

**Scoring, privacy, prompt**
- Each odds/cost/traffic/discretion/trope/husband/tolerance term moves only its intended side; expected known
  fixture values are printed. `tolerance = 100` makes cost zero while the winner stays deterministic by
  score/distance/ordinal; stay/move score and route cost cannot double-charge.
- Husband state is read from authored environment; `asleep` 0.35 is not the same as absent; concealed co-present
  does not become absent; missing environment mapping fails.
- Privacy 67/33 edges boundary tests, private floor route test, `IntensityExecutor` and `DesireAcceptance`
  expected re-baseline tests, plus the two display CEL outcomes at the approved threshold.
- Route contract names actual destination/path/walk and the cover story; continuity contract names the active
  place's cover; a cover story never writes `slipped-away`, belief, concealment, exposure permission, or a
  successful lie by itself. No cover text is taken from a stale/non-selected venue.

**Regression consumers**
- `PrivateRouteTests`, `PrivateRouteFrameTests`, `PrivateRouteContentTests`, `OccupancyTests`,
  `EncounterRouteTests`, `ExposureStateTests`, `ExposureRiskTests`, `ExposureRoutePlannerTests`,
  `D142ActSituationTests`, `SceneActBudgetTests`, selected `SceneBrief*`/`SceneFrame*`, `DramaStepOrchestratorTests`,
  `RelocationTests`, `Wardrobe*` where prompt content changes, and `DramaGenesisServiceTests` pin tests.
- Run only targeted filters, rebuilt binaries. Record pre-existing reds separately; never run the full suite
  and never hide a new red.

### 5.2 One operator night (no harness unless explicitly requested)

The night judges behavior, not forced completion of all 12 catalog rows. Observe and record session id + steps:

- At least one genuinely different venue chosen for a different act/window when the manager picks it; no
  weighted/forced replay of a prior place;
- the journal `Reasons` show raw inputs, eligibility, stay vs move, route path/cost and husband state;
- a route (if one arises) uses one valid destination and the prose shows the leaving/walk/arrival and the
  cover story without claiming an unearned alibi;
- hot-tub/shared is used only if the target scope allows it; private-room is never a shared place;
- no place is unreachable in the route report without a named reason (score lower, duration, exposure,
  occupancy, ownership, or path) — never a silent omission;
- no malformed frame, no legacy fallback, no privacy-gate/staging disagreement; D-386/D-379/D-385 transitions
  remain intact where exercised.

Rows not exercised remain explicitly unexercised; they are not inferred from a unit fixture. A fresh
non-harness night after republish is the acceptance, and any defect has its own session evidence.

## 6. Migration rules (binding)

1. Replace, never dual-read. A place/config without all required values fails by name.
2. Old `encounterRisk` migrates once to `discoveryCost`; `riskNote` feeds the authored cover story by review,
   not automatic prose fabrication; odds/privacy are fresh authored values.
3. The live DB is the baseline for operator-tuned values; the applier validates, backs up, reports conflicts
   and never silently overwrites.
4. No been-there/cooldown/location-history eligibility or score term; route-once remains frame-scoped.
5. One route authority; one destination resolution per step; one chance to charge the route; one final
   authoritative cover story.
6. All behavior controls are persisted, UI-backed, all-required config; missing values fail.
7. Old snapshots are upgrade-required or explicitly migrated; they are never executed via hidden old code.
8. Party and Campground ship together. Code, both data sets, UI/config, generated pack and docs form one
   approval unit. No partial production rollout.
9. Content source changes only through the approved source/writer and regeneration path. No generated
   `pack.json` hand edits, no converter/catalog migration edits without an explicit operator request.
10. No harness runs, no app publish/restart, no DB mutation, no full suite unless separately authorized. The
    implementation's targeted tests are separate from the operator's night.

## 7. Order of work (after explicit approval)

0. Historical only: the 2026-12-15 Party risk-file relabel/value edits and `EncounterRiskContentTests` 2/2
   landed; no engine code. They are inputs to the migration, not the venue implementation.
1. Answer §3, including both scenarios and legacy posture. Freeze the exact decision/value sheet.
2. Build the data/source layer: venue files, environment mappings, policy duration/scope, VenueRiskSettings,
   campground; route them through the existing writer/applier path. Validate file ids/ranges/topology and
   room/graph/risk id parity. No production code yet.
3. Code dependency order: Domain payload/config contracts → persistence + projection/validator → one
   `VenuePlacement` resolver → `AffairPlacement`/LocationMap retirement and caller migration → ExposureRoutePlanner
   integration → frame frozen fields → the single shared context into orchestrator/headless/previews → prompt wiring
   → DbQuery applier → UI editors. At each stage, missing-data tests prove fail-fast.
4. Apply to a backed-up dev DB through the named applier; re-query every place/column and regenerate/validate
   the pack. Verify old session behavior matches the approved legacy decision.
5. Run targeted route/selector/privacy/prompt tests, then the broad affected unions (rebuilt, no full
   suite). Build 0 errors. Report pre-existing reds separately.
6. Update the design docs, backlog, verification log, decisions, and HOLISTIC-STATE in the same pass. Only
   then request operator republish/reseed and ONE non-harness acceptance session.

## 8. Explicitly out of scope for this reconciliation

The current turn is documentation only. No code, content, DB, tests, snapshot, app process, publish/restart,
harness, session, or pod changes. "Reconcile" removes design gaps; it does not satisfy the hard rule requiring
the explicit implementation go-ahead.

---

**Superseded statements.** Any earlier line in this document saying that `venueDuration` is inferred from the
frame budget, Campground can follow after code, old sessions continue on an old runtime path, `Looking` exists,
the route uses `0.6 × destination cost`, privacy consumers were only the ranking, or prompt sites are named
later is superseded by the 2026-12-16 reconciliation.
