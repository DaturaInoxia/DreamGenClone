# B-197 — Character Poses tab (per-character pose image studio)

Status: **planned** (plan written 2026-11-15, not yet authorized for implementation)
Origin: operator request 2026-11-15.

## 1. What this is

A new **Poses** tab on the character page (`/characters/{id}` — `CharacterStudio.razor`, whose sections are
`["Faces", "Body", "Wardrobe", "LoRA images", "LoRAs", "Packs"]`; `Poses` joins that array). The tab is the
character's own pose-image studio: generate, import, review, tag and search pose images that belong to the
character — with **no new generation UI and no second image pipeline**. Everything visual and functional is
the asset studio's existing shared components, hosted against a per-character container.

## 2. Persistence — a per-character pose container (no new image pipeline)

**A real `SceneAsset` per character**, exactly the way the Playground got its own container (B-135):

- New `SceneAssetType.CharacterPoses = 11` — additive, appended (the column persists the enum's NAME; the same
  pattern as `Playground = 10`). A real asset means the tab inherits the whole existing loop — storage, tags,
  the generation job handler, candidates, gates, lineage — instead of inventing a second mechanism.
- **Why not `CharacterPose = 9`**: that type is the *bindable pose asset* the reference pickers list
  (`ImageStepComposer.AssetTypeFor` maps the CharacterPose slot to it). Using it for the container would make
  every pose container appear in those pickers. `CharacterPoses` is the container; `CharacterPose` stays the
  bindable asset.
- One per character, auto-created: `ISceneAssetService.EnsureCharacterPosesContainerAsync(characterTemplateId)`
  — idempotent (find by `Type = CharacterPoses` + `CharacterProfileId = template id`, create when missing),
  named `"<character> poses"`. The character page resolves the route id to the canonical template id (B-127)
  and addresses the container with it, the same key the identity pack uses.
- `RenderTagBuilder`'s owner switch gains `CharacterPoses` → `character:<name>` (the images belong to the
  character, same as Character/CharacterFace/CharacterBody today).

## 3. Shared image list — extracted once, tag filter added

**Extract `ImageCardList.razor`** (Components/Assets) from `AssetStudioView`'s Images section — the card grid,
`ImageCardStatusFilter`, the visible-images narrowing, per-card wiring, the tags block (with the CORRECTED
`@image.TagsJson` bindings — the literal-binding bug fixed 2026-11-15), and the shared `ImageInspector`.
`AssetStudioView` then hosts the extracted component; the Poses tab hosts the same one. No host keeps a
private copy.

Parameters: `Images`, `Busy`, `ShowName`, opt-in callbacks (accept/shortlist/reject/edit/review/download/
video/load-into-generator/use-as-reference/revoke/delete/rename — a host wires what its entity has), a
per-item `BodyContent` fragment (AssetStudioView's location-analysis extra stays host-specific), and:

**New: tag filter** — a filter box beside the status filter that narrows the LOADED images by tag. Matching
uses the same word rules as the tag search (value-start + dash-segment, plus search synonyms), via one shared
matcher on `ImageTagCatalog` (e.g. `ValueMatches(tag, term)`) so the SQL search and the client filter cannot
drift into two definitions of "matches".

## 4. The tab's composition — defaults set by the character

- **Generator**: hosts `PromptAssetCreator` (already host-agnostic: `AssetId`, `SubjectActor`, `Draft`,
  `RequestedLocationReference`, `SeedUserInput`, `ImagesChanged`) with the pose container's id and the
  character as `SubjectActor`. That is the full model list, the one composer, all Qwen tabs, character and
  scene LoRAs, presets — nothing re-created.
- **Defaults**: the subject pre-selected to this character; the Face/Body slots pre-bound from the
  character's APPROVED identity pack via the existing `IdentityPackSlotPrefill` path (the same pre-bind the
  pose-library test and the wardrobe slot use). The operator can still change the subject.
- **Image list**: the shared `ImageCardList` over the pose container's images (`ShowName = true`, full card
  feature set). "Load this Prompt" round-trips inside the tab (the card → `ImageGenerationDraft` → the
  hosted generator), exactly as the asset studio does.

## 5. Import from Playground containers — copies, idempotent

- **UI** on the Poses tab: a picker of Playground-type containers (`SceneAssets WHERE Type = 'Playground'`,
  newest first) + an Import button + a per-run report ("imported N, skipped M already imported", skips named).
- **Service**: `ISceneAssetService.ImportPlaygroundImagesAsync(sourceAssetId, targetAssetId, …)`:
  - Copies **Complete** source images only (a failed/pending row is a copy of nothing).
  - Each copy: the source bytes re-saved under the pose container's storage folder (a NEW file), a NEW
    `SceneAssetImage` row — Prompt, DisplayName and **TagsJson carried over**, `Status = Complete`,
    `CandidateDecision` cleared (a copy is not a review-batch candidate).
  - **Dedupe**: new additive column `SceneAssetImages.ImportedFromImageId TEXT NULL` (+ index) recording the
    source image id. An import skips sources already imported into THIS container; re-importing the same
    container adds only what is new.
  - **Independence**: copies are new rows pointing at new files — deleting the playground container (its rows
    and files) leaves the character's copies untouched. No references, no lineage back-pointer.

## 6. Files (estimated)

| Area | File | Change |
|---|---|---|
| Domain | `SceneAssetModels.cs` | `SceneAssetType.CharacterPoses = 11`; `SceneAssetImage.ImportedFromImageId` |
| Infrastructure | `SceneAssetRepository.cs` | additive column + index; ensure-container query; import dedupe query |
| Web services | `ISceneAssetService.cs` / `SceneAssetService.cs` | `EnsureCharacterPosesContainerAsync`, `ImportPlaygroundImagesAsync` |
| Web services | `RenderTagBuilder.cs` | `CharacterPoses` → `character:<name>` owner tag |
| Web components | **NEW** `Components/Assets/ImageCardList.razor` | extracted shared list + tag filter |
| Web components | `AssetStudioView.razor` | host the extracted list (no behavior change) |
| Web components | `CharacterStudio.razor` | `Poses` section: generator + list + import picker |
| Tests | repository/service/contract tests | container ensure + import (independence, dedupe, tags carried), tag-filter matcher, owner tag, re-pointed AssetStudioView contracts |

## 7. Out of scope

No new generation pipeline or job type; no changes to the Playground itself (its containers keep working
exactly as they are); no changes to the pose SUITE / playground run flow; no migration of existing images.

## 8. Execution order (proposed)

1. Persistence: enum + column + ensure-container + owner tag (+ tests).
2. Shared list extraction with the tag filter, AssetStudioView re-hosted (+ contract tests) — shippable alone.
3. The Poses tab hosting generator + list (+ contract tests).
4. Playground import (+ tests).
