# B-169 — Implementation record

**Implemented:** 2026-10-31  
**Authority:** `spec.md`, `data-model.md`, `plan.md`, `tasks.md`.

---

## Phase 0 — seam verification (read-only, before edits)

| Seam | State found | Used by B-169 |
|---|---|---|
| `LocationNodeTextResolver` | B-168 resolver, private `FindActor` (exact + `Name (` prefix) and private `ResolveCurrentNodeAsync` | Extracted to `LocationActorContext`; both B-168 and B-169 read the same character/node |
| `LocationNodePromptComposer` | B-168 `WorldAmbient` / `NodePlace` / `VoyeurText` / `ImagePrompt` | Not forked; B-169 adds a sibling element |
| `PromptBuildContext` | `LocationTexts` (B-168) was the only location element | `ViewTexts` added as a SIBLING (Q17d) |
| `CurrentLocationSlot` | `Setting` / `Scene` / `Hidden vantage`, `Trim` kept everything before `Other locations` | `View:` line added; `Trim` now enforces Q16's tail order |
| `RolePlayContinuationService` (~771/834) | resolves location texts once per prompt and assigns `LocationTexts` | resolves `ViewTexts` in the same place, flag-gated |
| `SceneAssetRepository` schema (~1722) | pragma-guarded additive `ALTER TABLE` list; no spatial tables | New additive spatial tables live in a new `SpatialRepository`; no existing table changed |
| `SceneAssetService` generation | `AddGeneratedImageAsync(assetId, prompt, modelId, imageSize, options)` → compiler `SceneAssetPromptCompiler.Compile` on the job path; `SetImageDisplayNameAsync` is the naming gate | **T0.2 answer:** the vantage render calls `AddGeneratedImageAsync` with the vantage `ImagePrompt` as request text, then `SetImageDisplayNameAsync(vantage.Name)` |
| Dev DB node ids | All eight ids from `world-layout/husband-wife-trailer.json` resolve (`Trailer Park` world, trailer, other trailer, Bedroom, Hall (= T-junction), Bathroom, Kitchen, Living Room) | Import validated against the live DB |

## What shipped

- **Domain** (`DreamGenClone.Domain/RolePlay/Spatial/`): records/enums; sheet v2 parser + serializer + deterministic v1→v2 migration; the 2D aperture resolver; the shared validator (rules 1–8 + drift); the shared prose vocabulary.
- **Content**: `specs/Planning/world-layout/husband-wife-trailer.json` migrated to schema v2 — coordinates authoritative, v1 prose preserved as notes, 49 anchors, 11 openings, 9 vantages (7 trailer + 2 provisional site/path stops), one path with two ordered stops.
- **Persistence**: `SpatialRepository` (additive schema, CRUD, idempotent import that bumps `Version` and preserves authored prose, single-primary enforcement, `ActorVantages` keyed `(SessionId, CharacterId)`).
- **DbQuery**: `validate-layout <sheet.json>` and `import-layout <sheet.json>` (Domain parser/validator + raw SQL; import refuses any sheet with a named error; drift is reported, never reconciled).
- **Web**: `SpatialLayoutService` (authoring + import/export), `SpatialViewService` (`DescribeViewAsync` with optional target anchors, `DescribePathAsync`, per-actor vantage set/clear, cached plan per `Version`, vantage render), `ActorViewTextResolver`.
- **Flags**: `RolePlayFeatureFlags:EnableViewContext` and `SceneImageFeatureFlags:EnableVantagePicker`, both default **false**.
- **UI**: Location Studio Vantages card (list/add/edit/primary/provisional, describe-view card, regenerate-draft into the edit boxes only, render through the shared `ModelPicker`); RP workspace per-actor vantage picker in the Adaptive Location section.
- **Image validation**: `SceneImagePromptContractValidator.ValidateVantageGeometry` — off-frame/behind names, compass terms, people/observer bodies, and whole-room-through-an-aperture are blocking; it is an addition to the one existing validator (D15), not a second one. The render entry refuses by name before queueing.

## Verification evidence

| Check | Result |
|---|---|
| `dotnet build DreamGenClone.sln` | 0 errors |
| B-169 tests (`Spatial`, `VantageGeometry`, `CurrentLocationSlotView`, `ActorViewTextResolver`) | 72 passed / 0 failed |
| `validate-layout` (live dev DB) | VALID; 5 rooms, 11 openings, 49 anchors, 9 vantages, 1 path; no drift |
| `import-layout` (live dev DB) | version 1 → 2 → 3 across runs; counts unchanged; prose preserved on re-import; the provisional warnings are the site/path vantages |
| Resolver acceptance #1 | sliding-doors view: deck, other trailer's sliders/deck/bay, BBQ/chair/cooler, wood chopping, clothesline, garden, trees in frame; kitchen furniture behind the camera |
| Resolver acceptance #2 | second La-Z-Boy: bay + other trailer bay/BBQ/chair/cooler in frame; TV, couch and first chair behind the camera |
| Resolver acceptance #4 | bedroom → living room: `Impossible`; reason names opposite ends, no shared opening, T-junction, Kitchen |
| Acceptance #6 | no-vantage slot output is byte-identical to pre-B-169 (exact-string test); a vantage adds exactly one `View:` line |
| Acceptance #7 | two actors in the Kitchen hold different vantages and get different view texts; persona `Name (Role)` resolves to the canonical character; a node change clears the stale row |
| Acceptance #8 | unknown node/opening/frame anchor produce named errors; drift is reported |
| Acceptance #3/#9 | `DescribePathAsync` returns the two ordered path stops with each stop's card and prose |
| Full suite | 4906 passed / 28 failed — the documented 27 `CharacterLoraCoverage*`/`CharacterLoraCellTemplateSeedTests` baseline plus one pre-existing failure in the uncommitted working tree (`SceneImageResolutionTests.ImageEditorResolver_QmaCameraOn21NativeGraph`, Qwen qualification JSON — outside B-169 and untouched) |

## Deviations / notes

1. **Two site vantages, not one.** The phase-6 path needs an ordered stop sequence with distinct prose per stop, so the site content carries `path-shower-to-other-trailer` (the v1 site vantage, provisional) and `path-other-trailer-door` (provisional). Both hang off the world node and are reported as provisional warnings until the site plan lands.
2. **Frame-list notes are authoring-only.** `SpatialVantage` carries `InFrameNotes`/`BehindCameraNotes`/`OffFrameNotes` so the v2 sheet round-trips and v1 prose survives migration; the persisted table stores the anchor-id arrays the runtime consumes. Export from the DB therefore writes empty notes arrays.
3. **Authored prompt refusal has no corrective retry.** A vantage `ImagePrompt` is operator prose, not model output, so the render entry refuses it by name and the operator edits it. The one-retry corrective pass remains on the generated-prompt path (`SceneImagePromptGenerationJobHandler`).
4. **The render entry executes the one contract validator, then the existing generation seam.** The geometry rules are in `SceneImagePromptContractValidator`; the render calls that same method before `AddGeneratedImageAsync`. A structural test pins that the vantage prompt reaches the asset service as the request text and that the result is named with the vantage name.
5. **`SpatialRepository` owns the runtime schema; the DbQuery command repeats the DDL** because DbQuery references Domain only by design. The two statements are kept in step by the data-model schema; the repository is the runtime owner.
