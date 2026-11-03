# B-169 — Tasks

**Authority:** `spec.md`, `data-model.md`, `plan.md`. Every phase ends with the suite green
(no new failures vs. the documented `CharacterLoraCoverage*` baseline) and, from phase 3 on, with the
phase's acceptance criteria demonstrated. Phases 2–5 are the first vertical slice; 6 is the world level.

---

## Phase 0 — Verify seams (read-only)

| # | Task | Exit |
|---|---|---|
| T0.1 | Re-read the in-flight B-168 state of `CurrentLocationSlot.cs`, `PromptBuildContext.cs`, `LocationNodeTextResolver.cs`, `RolePlayContinuationService.cs` (~line 771–834), `LocationStudio.razor`, `SceneAssetRepository.cs` (schema ~1722), `SceneImagePromptContractValidator` — record the exact current shapes in the task notes. | Notes recorded; no edits. |
| T0.2 | Confirm the location-image generation entry point the node `Prompt` uses today (`SceneAssetService`/`SceneImageService` path) and name the exact method the vantage render will call. | Entry point named in notes. |
| T0.3 | Confirm the dev-DB node ids from the sheet still resolve (`DbQuery sql`) — the eight ids in `world-layout/husband-wife-trailer.json`. | All eight resolve. |

## Phase 1 — Domain: model, sheet v2, resolver, validators

| # | Task | Files |
|---|---|---|
| T1.1 | Add the spatial records/enums (`data-model.md` §1). | `Domain/RolePlay/Spatial/SpatialModel.cs` |
| T1.2 | Sheet v2 parser/serializer + v1→v2 migration helper (prose preserved verbatim; `estimated` markers). | `Domain/RolePlay/Spatial/SpatialLayoutSheet.cs` |
| T1.3 | Layout validator (rules 1–8, named errors, drift report). | `Domain/RolePlay/Spatial/SpatialLayoutValidator.cs` |
| T1.4 | View resolver per `plan.md` §2 (frustum, aperture slices, depth-2 propagation, impossible reasons). | `Domain/RolePlay/Spatial/SpatialViewResolver.cs` |
| T1.5 | Prose rules: compass/people/off-frame-name checks (reuse the contract validator's vocabulary). | `Domain/RolePlay/Spatial/VantageProseRules.cs` |
| T1.6 | Migrate `world-layout/husband-wife-trailer.json` to v2: derive anchor coordinates from the v1 prose positions (mark `estimated: true` where uncertain), promote the seven prose camera anchors to `StandingPoint` anchors, convert openings to the top-level array using the v1 opening schedule for `connects`, convert vantage frame lists to anchor-id arrays + preserved notes. | `specs/Planning/world-layout/husband-wife-trailer.json` |
| T1.7 | Tests: `SpatialViewResolverTests`, `SpatialLayoutSheetTests`, `SpatialLayoutValidatorTests`, `VantageProseRulesTests`. | `Tests/RolePlay/Spatial/` |

**Exit:** resolver fixture tests for acceptance #1/#2/#4 pass against the migrated sheet; suite green.

## Phase 2 — Persistence + import (no UI)

| # | Task | Files |
|---|---|---|
| T2.1 | `SpatialRepository`: schema (`data-model.md` §3), CRUD for plans/rooms/openings/anchors/vantages, `ActorVantages` get/set/clear, plan-version read. | `Infrastructure/RolePlay/Spatial/SpatialRepository.cs` |
| T2.2 | DbQuery named commands `validate-layout <sheet.json>` and `import-layout <sheet.json>` (Domain parser/validator + node-existence callback over raw SQL + idempotent upsert; drift reported, prose never silently overwritten). | `DreamGenClone.DbQuery/Program.cs`, `DreamGenClone.DbQuery/SpatialLayoutCommands.cs` |
| T2.3 | Run `validate-layout` then `import-layout` for the trailer sheet against the dev DB; fix named errors forward-only. | dev DB (via DbQuery only) |
| T2.4 | Tests: `SpatialRepositoryTests` (real-SQLite), `SpatialLayoutServiceTests`. | `Tests/RolePlay/Spatial/` |

**Exit:** acceptance #8 — the sheet imports; the 7 trailer vantages validate; the site vantage stays
provisional; re-import is idempotent and bumps `Version`; suite green.

## Phase 3 — `describe_view` service

| # | Task | Files |
|---|---|---|
| T3.1 | `ISpatialViewService.DescribeViewAsync(locationNodeId, vantageId)` → camera card + authored prose + validation flags; plan cached per `Version` (NFR-2). | `Web/Application/RolePlay/Spatial/ISpatialViewService.cs`, `SpatialViewService.cs` |
| T3.2 | DI registration. | `Web/Program.cs` |
| T3.3 | Tests: service-level acceptance #1/#2/#4 through the real repository (real-SQLite). | `Tests/RolePlay/Spatial/` |

**Exit:** the two trailer example queries return correct cards; bedroom→living room returns
`Impossible` with the named reason; suite green.

## Phase 4 — Image Studio vantage picker + prompt validation

| # | Task | Files |
|---|---|---|
| T4.1 | `SceneImageFeatureFlagsOptions` + registration + `appsettings.json` entry (default false). | `Infrastructure/Configuration/SceneImageFeatureFlagsOptions.cs`, `Web/Program.cs`, `Web/appsettings.json` |
| T4.2 | Vantages tab in `LocationStudio.razor` (list/add/edit/primary/provisional; describe-view preview; regenerate-draft-into-edit-boxes; render entry) behind `EnableVantagePicker`. Follow the razor-editing instructions (full-context reads, diff-only steps). | `Web/Components/Pages/LocationStudio.razor` (+ `.razor.cs`) |
| T4.3 | Vantage render: the vantage `ImagePrompt` becomes the request text of the existing location-image generation path (entry point from T0.2); result stored as a `SceneAssetImage` with `DisplayName = vantage.Name`. | `Web/Application/RolePlay/SceneAssetService.cs` / render seam from T0.2 |
| T4.4 | `SceneImagePromptContractValidator` gains the geometry rules (behind/off-frame names, compass, people, slice-vs-whole-room) with the vantage context attached to the request; one corrective retry then named refusal. | `Web/Application/RolePlay/Evaluation/SceneImagePromptContractValidator.cs` |
| T4.5 | Tests: validator extensions; `VantageProseRulesTests` integration; a render-request test proving the vantage prompt reaches the compiler as request text. | `Tests/RolePlay/` |

**Exit:** acceptance #5 — a vantage render compiles in-frame-only; an off-frame-naming prompt is
refused by name after one retry; suite green.

## Phase 5 — RP `ViewContext` + per-actor vantage

| # | Task | Files |
|---|---|---|
| T5.1 | `RolePlayFeatureFlagsOptions.EnableViewContext` (default false) + `appsettings.json`. | `Infrastructure/Configuration/RolePlayFeatureFlagsOptions.cs`, `Web/appsettings.json` |
| T5.2 | Extract the shared actor finder (name + `Name (` persona variant) from `LocationNodeTextResolver.FindActor` into one helper; both resolvers use it. | `Web/Application/RolePlay/` |
| T5.3 | `ActorViewTextResolver` per `plan.md` §3 (flag gate → character id → ActorVantages row → node match → prose; every miss returns null, never a fallback). | `Web/Application/RolePlay/Spatial/ActorViewTextResolver.cs` |
| T5.4 | `PromptBuildContext.ViewTexts` sibling + `RolePlayContinuationService` resolution call (flag-gated). | `Web/Application/RolePlay/Prompts/PromptBuildContext.cs`, `RolePlayContinuationService.cs` |
| T5.5 | `CurrentLocationSlot`: `View:` line after `Hidden vantage:`; `Trim` ordered `Setting > Scene > Hidden vantage > View > Other locations`. | `Web/Application/RolePlay/Prompts/Slots/CurrentLocationSlot.cs` |
| T5.6 | Per-actor vantage picker in the RP workspace (operator sets/clears; writes via `ISpatialViewService.SetActorVantageAsync`/`ClearActorVantageAsync`). | `Web/Components/Pages/RolePlayWorkspace.razor` (+ `.razor.cs`) |
| T5.7 | Tests: `CurrentLocationSlotViewTests` (byte-identical regression #6, trim tiers), `ActorViewTextResolverTests` (flag, identity, node mismatch, missing prose), per-actor acceptance #7. | `Tests/RolePlay/` |

**Exit:** acceptance #6 and #7; with the flag off the prompt is byte-identical (snapshot test); suite green.

## Phase 6 — World-level zones, paths, path views

| # | Task | Files |
|---|---|---|
| T6.1 | Exterior zones + paths + path stops: domain records already exist; repository CRUD + service (`DescribePathAsync` returning the ordered stop sequence with each stop's camera card). | `SpatialRepository.cs`, `SpatialViewService.cs` |
| T6.2 | Author the site content: the other trailer's yard features as `ExteriorFeature` anchors owned by its node; the shower→other-trailer path with 2–4 stops (tree line, clearing, the other trailer's yard, the door) as a v2 sheet section; import via DbQuery. | `specs/Planning/world-layout/` (site sheet or section), DbQuery |
| T6.3 | Cross-node frame lists: the trailer's outdoor vantages reference the other trailer's anchors (already supported by the schema; add validator coverage). | `SpatialLayoutValidator.cs` |
| T6.4 | Tests: path ordering, stop cards, cross-node references; acceptance #3 and #9. | `Tests/RolePlay/Spatial/` |

**Exit:** acceptance #3 and #9; suite green.

## Phase 7 — (out of scope, recorded) RAG/MCP adapters

Deferred per spec D8. No tasks in this plan.

---

## Definition of done (first vertical slice, phases 2–5)

- [x] Sheet v2 migrated and imported; validator green; drift reporting demonstrated.
- [x] `describe_view` answers acceptance #1, #2, #4 with correct cards and reasons.
- [x] Vantage picker renders acceptance #1/#2 images in-frame-only; off-frame naming refused by name.
- [x] RP `View:` line appears only for an actor with a vantage; flag off / no vantage → byte-identical prompt.
- [x] Two actors in one location hold different vantages; the voyeur gate is untouched.
- [x] Full suite: no new failures vs. the documented baseline; new suites listed in the phase notes.
- [x] `specs/Planning/backlog.md` B-169 row updated to `implemented` with evidence, matching the B-168 row pattern.

**Implementation record:** `implementation-notes.md` (phase-0 seams, shipped surface, evidence, deviations).
