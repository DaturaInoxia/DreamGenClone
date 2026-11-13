# B-169 — Implementation plan

**Authority:** `spec.md`, `data-model.md`. Phased so every phase leaves the suite green
(NFR-5) and ships behind flags (NFR-6).

---

## 1. Architecture and file map

Layering is unchanged: `Web → Infrastructure → Application → Domain`; `Tests → Web`.

| Layer | New files | Purpose |
|---|---|---|
| Domain | `DreamGenClone.Domain/RolePlay/Spatial/SpatialModel.cs` | Records + enums (`data-model.md` §1). Pure. |
| Domain | `DreamGenClone.Domain/RolePlay/Spatial/SpatialLayoutSheet.cs` | Sheet v2 parse/serialize + v1→v2 migration helper. Pure. |
| Domain | `DreamGenClone.Domain/RolePlay/Spatial/SpatialLayoutValidator.cs` | The §5 validation rules over an in-memory plan + a node-existence callback. Pure. |
| Domain | `DreamGenClone.Domain/RolePlay/Spatial/SpatialViewResolver.cs` | The FR-3 geometry. Pure, deterministic, no I/O. |
| Domain | `DreamGenClone.Domain/RolePlay/Spatial/VantageProseRules.cs` | Compass/people/off-frame-name text checks (shared vocabulary with `SceneImagePromptContractValidator`). Pure. |
| Infrastructure | `DreamGenClone.Infrastructure/RolePlay/Spatial/SpatialRepository.cs` | SQLite schema (`data-model.md` §3) + CRUD + `ActorVantages`. |
| Web | `DreamGenClone.Web/Application/RolePlay/Spatial/ISpatialLayoutService.cs` + `SpatialLayoutService.cs` | Authoring surface: plans/rooms/openings/anchors/vantages CRUD, validate, import, export. |
| Web | `DreamGenClone.Web/Application/RolePlay/Spatial/ISpatialViewService.cs` + `SpatialViewService.cs` | `DescribeViewAsync`, `DescribePathAsync` (phase 6), `ResolveActorViewAsync`, `SetActorVantageAsync`, `ClearActorVantageAsync`. |
| Web | `DreamGenClone.Web/Application/RolePlay/Spatial/ActorViewTextResolver.cs` | Per-actor `ActorViewTexts` for the prompt (flag-gated). |
| Web | edits: `PromptBuildContext.cs`, `Prompts/Slots/CurrentLocationSlot.cs`, `RolePlayContinuationService.cs` | `ViewTexts` sibling + `View:` line + trim order + resolution call. |
| Web | edits: `Application/RolePlay/Evaluation/SceneImagePromptContractValidator.cs`, `SceneAssetService`/image render seam | Geometry rules + vantage render entry. |
| Web | edits: `Components/Pages/LocationStudio.razor` (+ `.razor.cs`) | Vantages tab (list/add/edit/primary/provisional/regenerate-draft). |
| Web | edits: `Components/Pages/RolePlayWorkspace.razor` (+ `.razor.cs`) | Per-actor vantage picker. |
| Web | edits: `Program.cs`, `appsettings.json` | DI + flags. |
| Infrastructure | edits: `Infrastructure/Configuration/RolePlayFeatureFlagsOptions.cs`; new `SceneImageFeatureFlagsOptions.cs` | Flags. |
| DbQuery | edits: `Program.cs` dispatcher + `SpatialLayoutCommands.cs` | `validate-layout` / `import-layout` named commands (Domain parser + raw SQL; DbQuery references Domain only). |
| Tests | `DreamGenClone.Tests/RolePlay/Spatial/*.cs` | See §6. |

**Dependency notes**
- The resolver, validator and sheet parser live in **Domain** so `DbQuery` (which references Domain
  only) can run `validate-layout`/`import-layout` without duplicating logic.
- The importer's SQL writes live in the DbQuery command (one-off seed); the runtime edit path is the
  Web service over `SpatialRepository`. The **validator is the single shared decision path**; the two
  write paths are seed vs. runtime editing, not duplicated resolution logic.
- `SceneImagePromptContractValidator` gains rules; it is not forked (spec D15).

## 2. View resolver algorithm (Domain, pure)

Frame: plan coordinates, x 0→1 back→front, y 0→1 outer→inner. Camera = anchor position + `SpatialFacing`
(+ optional `HalfAngleDeg`, default 55°).

```
Resolve(plan, cameraRoom, cameraPos, facing, targetAnchorIds?)
  1. Build the camera ray set: the frustum is the cone (halfAngle around the facing axis),
     clipped to the camera room's rectangle.
  2. Same-room anchors: inside the cone → InFrame; behind the camera plane (dot < 0) → BehindCamera;
     in front but outside the cone → OffFrame.
  3. Openings on the room's walls whose along-extent intersects the cone → VisibleOpenings.
     For each, the aperture's angular extent from the camera defines a slice cone into the
     connected space:
       - connects = exterior → the slice is reported (SliceNote = "through <opening>"), no anchors
         beyond (exterior anchors arrive in phase 6 via cross-node frame lists).
       - connects = room → anchors of the connected room inside the slice cone → InFrame with
         ViaOpeningId; the rest of that room is OffFrame ("outside the <opening> slice").
         Propagation depth: 2 openings maximum (room → next room → stop). Deeper chains are
         OffFrame with reason "beyond <first opening>".
  4. Requested targets (acceptance #4 path): a target whose room has no opening-chain path from the
     camera room → Status = Impossible, Reason names the separating rooms
     ("opposite ends; no shared opening; T-junction/kitchen between").
  5. Status: Impossible if any requested target is unreachable; Partial if an inFrame-listed anchor
     did not resolve; else Ok.
```

- Determinism: no randomness, no time, no culture-dependent parsing (invariant only).
- Furniture occlusion is **not computed** in this slice (anchors carry `Width`/`Depth` for later);
  wall/opening reachability is the occlusion model (FR-3).
- The resolver never reads or writes prose. It returns facts only (spec D14).

## 3. RP integration design

Today (verified against the working tree):

```
RolePlayContinuationService (line ~771)
  → _locationNodeTextResolver.ResolveAsync(scenario, session, actorProfile.ActorName)
  → PromptBuildContext.LocationTexts
  → CurrentLocationSlot: "  Setting: …" / "  Scene: …" / "  Hidden vantage: …"
```

Target:

```
RolePlayContinuationService
  → locationTexts   (unchanged)
  → viewTexts = _actorViewTextResolver.ResolveAsync(scenario, session, actorProfile.ActorName)   // new, flag-gated
  → PromptBuildContext { LocationTexts = …, ViewTexts = … }
  → CurrentLocationSlot:
        Setting: …
        Scene: …
        Hidden vantage: …        (unchanged, voyeur-gated)
        View: …                  (new, only when ViewTexts != null)
        Other locations …
```

- `ActorViewTextResolver.ResolveAsync`:
  1. Flag `RolePlayFeatureFlags:EnableViewContext` false → return null (prompt unchanged).
  2. Resolve the actor's `Character` via the same matching `LocationNodeTextResolver.FindActor` uses
     (extract that static into a shared helper rather than duplicating it) → `Character.Id`.
  3. Load `ActorVantages (SessionId, CharacterId)`; if absent → null.
  4. Resolve the actor's current location node the same way `LocationNodeTextResolver.ResolveCurrentNodeAsync`
     does (shared helper again); node mismatch → null (stale vantage, explicit no-view).
  5. Load the `SpatialVantages` row; `ViewContext` null/empty → null (a vantage without prose is not a
     silent fallback to room text — it is simply not shown; the operator sees the gap in the Studio).
  6. Return `new ActorViewTexts(vantage.ViewContext, vantage.Name)`.
- `CurrentLocationSlot`: write the `View:` line after `Hidden vantage:`; extend `Trim` to the ordered
  sections `Setting` > `Scene` > `Hidden vantage` > `View` > `Other locations` (drop from the tail
  first under pressure). Snapshot tests pin each tier.
- The B-169 RP voyeur gate is untouched: `VoyeurText` resolution, gating and text are unchanged.
  (Drama uses the same profile rule through the B-170 bridge; see that plan's §3.4. B-169 does not
  own the Drama prompt.)

## 4. Image integration design

- **Picker (flag-gated):** `LocationStudio.razor` Vantages tab lists the node's vantages with
  name, anchor, facing, primary/provisional badges, and per-vantage actions:
  - *Describe this view* → calls `ISpatialViewService.DescribeViewAsync(vantageId)` and shows the
    camera card + authored prose (read-only preview).
  - *Render this vantage* → starts the **existing** location-image generation flow with the vantage's
    `ImagePrompt` as the request text (the same entry point the node's `Prompt` uses today — verified
    seam: `SceneAssetService` image generation / `SceneImageService`; the coding agent confirms the
    exact method in phase 0 and records it in the task notes).
  - *Regenerate draft from geometry* → builds a draft `ViewContext`/`ImagePrompt` from the camera card
    into the **edit boxes only**; nothing is saved until the operator saves (spec D14).
- **Validation:** the compiled prompt passes through `SceneImagePromptContractValidator`, which gains:
  - the vantage context (behind/off-frame anchor and room names) when the request came from a vantage;
  - rejections: behind/off-frame room or anchor name, compass term, people/observer body, whole-room
    description where only an aperture slice is visible;
  - one corrective retry, then a named refusal (B-166 proportions).
- **Result storage:** the render becomes a normal `SceneAssetImage` with `DisplayName = vantage.Name`
  (the existing naming gate applies). The primary `SceneAssets.Prompt` is untouched (spec D3).

## 5. Feature flags and configuration

| Flag | Where | Default | Effect when false |
|---|---|---|---|
| `RolePlayFeatureFlags:EnableViewContext` | `RolePlayFeatureFlagsOptions` (existing class, new property) | `false` | No `ViewTexts` resolution; prompt byte-identical. |
| `SceneImageFeatureFlags:EnableVantagePicker` | new `SceneImageFeatureFlagsOptions` (`SectionName = "SceneImageFeatureFlags"`), registered in `Program.cs` | `false` | Vantages tab hidden; no vantage render entry. |

Both are UI-independent config (appsettings), consistent with the existing flags pattern; the *behavior
controls* (vantages, actor assignments) are UI-backed persisted data per the repo hard rule.

## 6. Test strategy (`DreamGenClone.Tests/RolePlay/Spatial/`)

| Suite | Covers |
|---|---|
| `SpatialViewResolverTests` | Frustum classification (in/behind/off), aperture slices, propagation depth 2, impossible-view reasons, determinism (same input → same output), the two trailer acceptance views (#1, #2) and the impossible view (#4) against a fixture built from the migrated sheet. |
| `SpatialLayoutSheetTests` | v2 parse round-trip; v1→v2 migration preserves all prose verbatim; malformed sheet = named error. |
| `SpatialLayoutValidatorTests` | §5 rules 1–8, each with a named-error assertion; drift reporting. |
| `SpatialRepositoryTests` | Real-SQLite (the `LocationImageAnalysisStorageTests` pattern): schema creation, CRUD round-trips, unique indexes (node name, single primary), `ActorVantages` PK behavior. |
| `SpatialLayoutServiceTests` | Import idempotency; re-import bumps `Version`; prose not overwritten silently. |
| `CurrentLocationSlotViewTests` | Snapshot: flag off / no vantage → byte-identical to the pre-B-169 output (#6); vantage → exactly one added `View:` line; trim order drops `View` before `Hidden vantage`, and `Hidden vantage` before `Scene`. |
| `ActorViewTextResolverTests` | Flag gate; per-actor identity (two characters, persona `Name (Role)` variant); node mismatch → null; missing prose → null. |
| `VantageProseRulesTests` | Compass/people/off-frame-name detection vocabulary. |
| `SceneImagePromptContractValidatorTests` (extend) | Geometry rejections + retry-then-refuse proportions. |

Baseline: the suite's known pre-existing failures (`CharacterLoraCoverage*` /
`CharacterLoraCellTemplateSeedTests`, 27) are the documented baseline (NFR-5) — every phase must show
**no new failures** against it.

## 7. Rollback

- Both flags default false → shipping any phase changes no RP prompt and no Studio surface.
- Spatial tables are additive; dropping the feature leaves orphan tables (harmless, no reads).
- The one-off import writes only new tables; `SceneAssets` is never modified by B-169.

## 8. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Sheet coordinates are estimates | `estimated: true` markers + operator review after phase 1; the resolver's acceptance cases do not depend on sub-room precision. |
| Prose/fact divergence | Validator cross-check (§5 rules 5–7) + explicit-only regeneration (spec D14). |
| Actor identity splitting | Keyed on `Character.Id` via the shared finder helper (spec D4). |
| Prompt bloat | `ViewContext` is 2–5 sentences, trimmable below the voyeur text (spec D16). |
| Scope creep into a 3D engine | The 2D aperture model is the whole geometry; furniture occlusion and heights are explicitly deferred. |
| In-flight B-168 work touching the same seams | Phase 0 re-verifies `CurrentLocationSlot` / `PromptBuildContext` / `LocationStudio.razor` state before editing; B-169 edits are strictly additive to the B-168 shape. |
