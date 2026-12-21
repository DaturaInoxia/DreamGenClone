# B-168 — Location Entity — Tasks

**Authority:** `README.md`, `spec.md`, `data-model.md`, `ui-contract.md`. Additive-only; no session
migration; every phase leaves the suite green (NFR-B168-04).

---

## Phase 0 — Verify

| # | Task |
|---|---|
| T0.1 | Re-confirm the live seams against the dev DB: `SceneAssetRepository` idempotent `ALTER TABLE` list, `SceneAssetTreeService` location roots, `ScenarioLocationContainerService`, and `LocationStudio.razor`. |
| T0.2 | Confirm the two real fixtures (`b01a1814…` trailer, `6dd275ca…` shed) as acceptance data for the upgrade path. |

## Phase 1 — Domain

| # | Task |
|---|---|
| T1.1 | Add `LocationNodeKind` (World/Location/SubSpace) and `[Flags] LocationPathHint` (8 seeds) to `DreamGenClone.Domain/RolePlay/SceneAssetModels.cs`. |
| T1.2 | Add `LocationNodeKind`, `NarrativeDescription`, `PathHints`, `VoyeurNarrativeDescription`, `VoyeurImagePrompt` to `SceneAsset` (voyeur is text only — no image field). |
| T1.3 | Change `DreamGenClone.Web/Domain/Scenarios/Location.cs`: add `LocationNodeId` + `NarrativeOverride`; legacy setters map old `Description`/`TemplateId` on read (the `LegacyScenarioStyle` pattern). |
| T1.4 | Add a `LocationPathHints` reader/validator (bitmask ↔ enum set), refusing unknown bits by name. |

## Phase 2 — Persistence

| # | Task |
|---|---|
| T2.1 | `SceneAssetRepository.cs`: add the five `SceneAssets` columns to the pragma-guarded `ALTER TABLE` list, the SELECT/read/write paths, and the `INSERT … ON CONFLICT` ownership split (mirror `DisplayName` — a narrow writer, never a full-upsert overwrite). |
| T2.2 | No image-column change: the voyeur feature is text only. |
| T2.3 | Add narrow writers: `SetLocationNodeAsync(...)` (kind/narrative/path-hints), `SetVoyeurVariantAsync(...)`, `SetImageVoyeurViewAsync(imageId, bool)`. |
| T2.4 | Refresh the DB snapshot (`.github/instructions/db-snapshot-workflow.instructions.md`) after implementation. |

## Phase 3 — Services

| # | Task |
|---|---|
| T3.1 | Extend `ISceneAssetService`/`SceneAssetService` with the narrow writers (blank-name refusal at the boundary; explicit messages). |
| T3.2 | `ScenarioLocationContainerService.EnsureContainersAsync` → *link-or-create-empty*: a new scenario links `LocationNodeId` to an existing node; an old scenario creates the node from inline `Description`. |
| T3.3 | Add a small **world-ambient resolver** (world node + current node → two elements) implementing D10; no merging. |
| T3.4 | Retire the profile-template location path: stop reading `TemplateType.Location` for locations (leave the `Templates` table in place, dead — same as B-148's bootstrap retirement). |

## Phase 4 — UI

| # | Task |
|---|---|
| T4.1 | `LocationStudio.razor` + a location-editor component: narrative/image-prompt textareas, path-hint chips, sub-space tree, voyeur tab. |
| T4.2 | `SceneAssetTreeService` / `AssetStudio.razor`: render `SubSpace` nodes in the location tree. |
| T4.3 | `ScenarioEditor.razor`: world picker + location picker + narrative-override textarea; legacy load path. |
| T4.4 | Reference picker / bind gate unchanged — the voyeur feature does not tag images. |

## Phase 5 — RP consumption

| # | Task |
|---|---|
| T5.1 | RP narrative slot: emit world (ambient) + current node text (two elements). |
| T5.2 | Voyeur slot: inject `VoyeurNarrativeDescription`/`VoyeurImagePrompt` into a voyeur-path character's **own** prompt — `CharacterProfile.HiddenVoyeur` set, OR `EncounterStats["Voyeurism"] > 45`. Drama reuses this profile rule, snapshotted as `CastMember.Voyeur` (bridge amendment 2026-11-09). |
| T5.3 | Studio render path: Krea compiles the node's image prompt (+ world environment clause) per-model; Qwen binds the node's views. |

## Phase 6 — Validation

| # | Task |
|---|---|
| T6.1 | Round-trip tests for all five `SceneAssets` columns; bitmask reader refuses unknown bits. |
| T6.2 | Confirm no image is tagged or segregated; the normal picker is unchanged. |
| T6.3 | Scenario tests: `LocationNodeId` resolves the node + sub-spaces; old inline `Description` deserializes and upgrades. |
| T6.4 | Composition tests: RP emits world + node and never voyeur unless the path is active. |
| T6.5 | Path-hint tests: fixed seed, no extension; the only source the selection step reads. |
| T6.6 | Full suite green; `dotnet build DreamGenClone.sln` 0 errors. |
