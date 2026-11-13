# B-169 - Spatial scene graph, view resolver, and vantage-aware context

**State:** `implemented` (2026-10-31 — see `implementation-notes.md` for seams, evidence and deviations)  
**Created:** 2026-10-31  
**Priority:** high  
**Scope:** large  
**First content artifact:** [`specs/Planning/world-layout/`](../world-layout/README.md)  
**Spec artifacts (2026-10-31):** [`spec.md`](spec.md) · [`data-model.md`](data-model.md) · [`plan.md`](plan.md) · [`tasks.md`](tasks.md) — the brief's §16 deliverables; §14/§14a questions are dispositioned in `spec.md` §6/§8.  
**This file is the brief, not the spec.** The next agent writes `spec.md`, `plan.md`, `data-model.md` and `tasks.md` from it. Completeness questions added 2026-10-31 after a review against the layout sheet, the data-model sketch and the integration code are in **§14a**; Q12 is a phase-2 blocker.

> **Amendment 2026-11-09:** B-169 remains the RP spatial/vantage resolver. The Drama prompt's
> voyeur text is **not** produced by this resolver; it is gated by the scenario character's
> encounter profile (`HiddenVoyeur` / `Voyeurism > 45`) and snapshotted as `CastMember.Voyeur` by
> `DramaCastVoyeurResolver`. See `../B-170-rp-engine-holistic-analysis/DRAMA-LOCATION-BRIDGE-PLAN.md`
> §3.4. The statements below that the voyeur text is RP-only describe the B-169 scope, not the
> Drama bridge.

---

## 1. Summary

Give DreamGenClone a **persisted spatial model of its world** and a **view resolver** that answers, deterministically, what a camera or character can see from a named place and facing. Feed the result into two consumers:

1. **RP prompts** - a compact `ViewContext` element beside the current-location text, so the narrator knows what is visible, what is behind the camera, what is occluded and what cannot be seen from here.
2. **Image prompts** - a camera card and an in-frame-only prompt, so the Studio can render a named vantage without naming off-frame rooms.

The first slice is the **Husband and Wife Trailer**, its yard and the other trailer's facing exterior, using the persisted layout sheet already written at `specs/Planning/world-layout/husband-wife-trailer.json`. The full world-level graph (campground paths, shower block, the other trailer's interior, maintenance shed) follows.

## 2. Why now

The B-168 location model is a **containment hierarchy**: World → Location → SubSpace. It carries excellent prose and image prompts, but it has no geometry:

- The RP prompt injects the current node's `NarrativeDescription` plus the World ambient. It has no line-of-sight, no vantages, no occluders.
- The image prompt is authored text. It cannot be generated from a camera position, and it must be hand-checked so it does not name the room behind the camera.
- The voyeur variant is exactly one hidden vantage per node (`VoyeurNarrativeDescription` / `VoyeurImagePrompt`), not a general vantage system.
- `SceneAssetImages` are named images, but they are not spatial vantages the engine can reason from.

The operator is now doing this reasoning by hand: "camera at the sliding doors, what can be seen?", "second La-Z-Boy looking out the window", "walking back from the shower block". The content is at the point where the lack of a map causes contradictions: bedroom vs living room, T-junction vs living room entry, front wall vs back wall, kitchen slice vs full living room.

## 3. Current state to read first

| Area | What exists | Why it matters |
|---|---|---|
| Location model | `DreamGenClone.Domain/RolePlay/SceneAssetModels.cs` - `SceneAsset` (Id, Name, `LocationNodeKind`, `ParentAssetId`, `NarrativeDescription`, `Prompt`, `VoyeurNarrativeDescription`, `VoyeurImagePrompt`, `PathHints`, `SortOrder`) and `SceneAssetImage` | Reuse these nodes. Do not create a second location tree. |
| Repository | `DreamGenClone.Infrastructure/RolePlay/SceneAssetRepository.cs` (raw SQLite; schema creation around line 1722) | New spatial tables and the import utility live near this layer. |
| RP location text | `DreamGenClone.Web/Application/RolePlay/LocationNodeTextResolver.cs`, `LocationNodePromptComposer.cs` | Resolves World ambient, NodePlace and the per-actor voyeur text. Extend this, do not fork it. |
| RP prompt slot | `DreamGenClone.Web/Application/RolePlay/Prompts/Slots/CurrentLocationSlot.cs` (Slot 7, Zone B, trimmable) | Writes `Setting`, `Scene`, `Hidden vantage`. The `ViewContext` belongs here or in a sibling slot. |
| Image pipeline | `DreamGenClone.Web/Application/RolePlay/SceneImagePromptCompilers.cs`, `SceneImageService.cs`, `SceneAssetService.cs` | The camera card / prompt compiler integration point. |
| Layout content | `specs/Planning/world-layout/` | Persisted trailer frame, openings, anchors and eight vantages; the first import/validation target. |
| Location spec | `specs/Planning/B-168-location-entity/README.md` | The rules this feature must preserve: world is a separate ambient element; no parent-chain merge; node text is canonical; the voyeur text is per-actor and profile-gated (RP and Drama; see the amendment above). |

## 4. Goals

- A **persisted spatial graph** for the campground, starting with the trailer: rooms, walls, openings, anchors, exterior zones and paths.
- A **view resolver** with one clear API: given a location, an anchor and a facing, return a camera card and a `ViewContext`.
- **Impossible-view detection** with a reason. Example: a bedroom view of the living room is impossible - opposite ends, no shared wall or window, bathroom/kitchen between.
- A **vantage catalog**: named camera positions (at the sliding doors, second La-Z-Boy, bathroom doorway, path from the shower block) with authored `viewContext` and `imagePrompt`.
- **RP integration**: per-actor vantage → `ViewContext` prompt element; fallback to the room text when no vantage is known.
- **Image integration**: the Studio can pick a vantage and get an in-frame-only prompt; the primary `Prompt` remains the primary view; additional angles are named views.
- **World-level**: outdoor zones, paths and sightlines, so the walk from the shower facility to the other trailer resolves to a place-and-view sequence.
- **Optional adapters**: a read-only RAG/MCP surface over the same graph. Not required for the MVP.

## 5. Non-goals

- Full 3D, physics, real-time ray tracing or a game engine.
- Replacing the authored room prose or the existing B-168 location texts.
- Per-frame character animation or body/pose geometry.
- Auto-generating prose without an LLM step; the resolver returns facts, the writer writes.
- A general-purpose map editor for arbitrary worlds in the first slice. The trailer and campground are the proof.
- Changing the voyeur gate. A vantage is not the voyeur path; the two can coexist.

## 6. Users and use cases

1. **Operator authoring a view** - "camera at the sliding doors of the husband and wife trailer, describe what can be seen." Gets a camera card: in-frame, behind camera, off-frame, `ViewContext`, `imagePrompt`.
2. **RP narrator** - "second La-Z-Boy looking out the window." The prompt gets the bay view: the other trailer's bay, BBQ, lawn chair, blue cooler, clothesline, trees; the TV/couch are behind the camera.
3. **World walk** - "walking back from the shower facility to the other man's trailer." Gets the path view: trees, the clearing, the two trailers, the other trailer's yard and wood chopping station, the maintenance shed.
4. **Impossible request** - "from the bedroom, describe the living room." The resolver rejects it with a reason, and the RP prompt does not invent a sightline.
5. **Image production** - the Studio selects `Living room - second La-Z-Boy looking out the bay` and renders from the stored `imagePrompt`; the prompt never names the kitchen/TV/couch behind the camera.

## 7. Functional requirements

### FR-1 - Persisted spatial graph

- Locations reuse `SceneAssets` (world, location, sub-space) and their IDs.
- New spatial records: room bounds, wall segments, openings (door/window/archway/sliding door), anchors, vantages, exterior zones and paths.
- A 2D plan is the required model. Coordinates are metres, with `x` along the trailer (back → front) and `y` across it (outer wall → inner wall). Heights may be added for window sill/head and occlusion, but are optional in the first slice.
- The existing layout sheet's normalized 0..1 coordinates are authoring placeholders; the spec should define the measured-unit import or a mapping.
- Typed location fields must not become JSON blobs (B-168 NFR). The layout sheet JSON is an authoring/import format, not the runtime store.

### FR-2 - Vantage catalog

- A vantage is a named camera position plus a facing: `VantageId`, `LocationNodeId`, `Name`, `AnchorId`, `Facing`, `ViewContext`, `ImagePrompt`, `IsPrimary`, `Provisional`, `SortOrder`.
- Each vantage records:
  - `inFrame` - what the camera sees.
  - `behindCamera` - what exists but must never appear in the image prompt.
  - `offFrame` - what is outside the frustum.
  - `viewContext` - RP-facing prose; may name adjacent rooms.
  - `imagePrompt` - Krea-facing text; only in-frame objects.
- The catalog must cover the eight vantages in the layout sheet, plus the ability to add variants without a schema change.

### FR-3 - `describe_view` query

- Input: `locationNodeId`, optional `anchorId` or `vantageId`, `facing` (a direction in the sheet frame or a named anchor to look at), optional `eyeHeight`, optional `timeOfDay`.
- Output:
  - `cameraCard`: visible anchors, visible openings, through-opening slices, behind-camera set, off-frame set, occluders.
  - `viewContext`: compact natural-language block for the RP prompt.
  - `imagePrompt`: in-frame-only text for Krea.
  - `status`: `ok`, `partial`, `impossible`; `reason` for impossible/partial.
- The resolver must detect:
  - **Visible through an opening**: only the slice that the opening frames; not the whole next room.
  - **Occluded**: a wall or furniture blocks the anchor.
  - **Behind the camera**: exists, but is not described as visible.
  - **Impossible**: no shared opening or window, or a wall between the camera and the target.
- The resolver must be deterministic and testable; no LLM call in the geometry path.

### FR-4 - RP `ViewContext`

- Add a `ViewContext` element to the resolved location texts (or a sibling slot) and write it in the current-location prompt slot.
- The `ViewContext` is compact: 2-5 sentences, visible anchors first, then the opening slice, then what is behind/out of sight only if useful.
- It never contains coordinates, `x`/`y`, `north`/`south`, or the sheet's frame labels.
- The actor's vantage is resolved per actor. Add a per-actor `VantageId` (or equivalent) to the session/adaptive state. If absent, fall back to the room's `NarrativeDescription`; existing sessions must not change.
- The voyeur text remains separate and gated as today. A vantage is not a voyeur path.
- Trimming: the slot is trimmable; `ViewContext` is lower priority than the room text but higher than `Other locations`.

### FR-5 - Image camera cards

- The Studio can list vantages for a location and select one.
- The selected vantage's `imagePrompt` becomes the prompt (or the compiler's camera-card input), with the same in-frame-only rule.
- The primary `Prompt` remains the primary view. Alternate angles are named `SceneAssetImages`; the display name is the vantage name.
- The prompt validator must reject:
  - off-frame room names (e.g. "kitchen" when the kitchen is behind the camera),
  - compass directions,
  - people/observer bodies,
  - a full room described through a narrow opening when only a slice is visible.
- The existing prompt-element ownership rules (B-166) and scene-fact model (B-167) still apply; this feature adds geometry, not a second prompt compiler.

### FR-6 - World-level graph

- The World node is the root; buildings (shower facility, trailers, maintenance shed) are locations; paths and outdoor zones are nodes/edges with anchors.
- Outdoor vantages: deck, sliding doors looking out, clothesline, the path from the shower block to the other trailer, the other trailer's yard.
- The resolver supports a **path view**: a sequence of vantages along a route, each with a `ViewContext`.
- The world-level graph is a later phase; the trailer slice must not block on it.

### FR-7 - Authoring and validation

- The layout sheet is the authoring format. A `validate-layout` utility checks:
  - every room/opening/anchor references a real `SceneAsset` node,
  - every opening connects two existing locations or the exterior,
  - every vantage's anchor exists in its room,
  - every `inFrame` item is visible from the camera (or explicitly allowed as an opening slice),
  - no `behindCamera` item appears in `imagePrompt`,
  - no compass terms in RP/image text.
- The utility can import the sheet into the spatial tables (idempotent) and export it back for review.
- Drift between the DB and the sheet is reported, not silently overwritten.

### FR-8 - Optional RAG/MCP adapters

- **RAG:** retrieve nearby anchors, room notes and lore for a view. Useful for large worlds; not a substitute for the resolver.
- **MCP:** expose `describe_view`, `list_vantages` and `get_layout` as read-only tools for external agents. The internal RP pipeline calls the service directly; MCP is an adapter, not the core.
- Neither adapter is required for the MVP.

## 8. Data model sketch

The spec must choose exact names/columns; this is the shape to preserve.

```
SpatialPlan
  Id, WorldNodeId, Name, Units, Version, CreatedUtc

SpatialRoom            (or reuse SceneAssets for identity; this table carries geometry)
  LocationNodeId (FK SceneAssets.Id), X0, Y0, X1, Y1, Z0, Z1, Notes

SpatialWall
  Id, LocationNodeId, X1, Y1, X2, Y2, Height, Thickness, IsExterior

SpatialOpening
  Id, LocationNodeId, WallId, Kind (door/window/archway/sliding),
  StartX/Y, EndX/Y, SillHeight, HeadHeight, ConnectsNodeId?, IsExterior

SpatialAnchor
  Id, LocationNodeId, Name, Kind (furniture/fixture/standing-point),
  X, Y, Z, Facing, Width, Depth, Notes

SpatialVantage
  Id, LocationNodeId, Name, AnchorId, Facing, ViewContext, ImagePrompt,
  IsPrimary, Provisional, SortOrder

ActorVantage           (or a field on the session/actor state)
  SessionId, ActorName, VantageId, SetBy, SetUtc
```

Rules:
- `SceneAssets.Id` remains the location identity; do not duplicate the tree.
- Openings are the only way a view crosses a wall. An opening with `ConnectsNodeId` is interior; exterior openings face the site plan.
- **Shared walls** appear on both adjacent rooms in the authoring sheet. The importer must merge them into one wall (or one opening with two sides); the resolver must not treat the duplicate as a second occluder.
- The resolver's frustum is a simple 2D cone plus wall/opening clipping. A window is an aperture; a door/archway is a full-height aperture; a sliding door is a wide aperture.
- Heights are optional in the first slice; a 2D plan with `IsWindow` / `IsDoor` flags can already reject impossible views and produce slices.

## 9. RP integration design

Today:

```
LocationPromptTexts(WorldAmbient, NodePlace, VoyeurText)
  → CurrentLocationSlot:
      Setting: WorldAmbient
      Scene: NodePlace
      Hidden vantage: VoyeurText (only when the actor is on the voyeur path)
```

Target:

```
LocationPromptTexts(WorldAmbient, NodePlace, VoyeurText, ViewContext)
  → CurrentLocationSlot:
      Setting: WorldAmbient
      Scene: NodePlace
      View: ViewContext (when the actor has a vantage)
      Hidden vantage: VoyeurText (unchanged)
```

- `LocationNodeTextResolver.ResolveAsync` already takes `actorName`; add the per-actor vantage lookup there.
- The `ViewContext` is generated from the vantage or the resolver, cached per vantage, and stored on the `SpatialVantage` row as authored prose. The resolver can regenerate it when anchors change.
- If no vantage is set: no `View:` line; the prompt is byte-identical to today. This is the regression guard.
- The actor's vantage can be set by:
  1. a staged direction / scene direction (explicit `VantageId`),
  2. the narrative model's structured request (not free text),
  3. a default primary vantage for the location, only if the product wants a default.
- The session is shared across actors; the vantage map must be per actor, not per session. Follow the existing per-actor voyeur gate pattern.
- The `ViewContext` is RP text only. It must not leak into the image prompt automatically; the image path uses the vantage's `ImagePrompt`/camera card.

## 10. Image integration design

- Primary image: `SceneAssets.Prompt` stays the primary view. If a primary vantage exists, the spec may define `Prompt` as generated from it; otherwise it remains authored.
- Alternate angles: one `SpatialVantage` per angle; the Studio creates/uses a `SceneAssetImage` with `DisplayName = vantage.Name` and `Prompt = vantage.ImagePrompt`.
- The camera-card prompt must be in-frame only. The validator (FR-5) rejects off-frame room names.
- The image pipeline's existing reference/composition rules (B-166/B-167) are unchanged; this feature adds a geometry-derived prompt source.
- The Studio UI: a "View" picker on the location asset page, listing primary and alternate vantages; a "describe this view" preview before rendering.

## 11. World-level design

- `World` node = root. `Location` nodes = buildings/zones. `SubSpace` nodes = rooms. Add path/zone records rather than forcing every outdoor area into a room.
- Outdoors, the plan is a 2D site map: trailer footprints, shower block, maintenance shed, tree lines, paths, gardens, clothesline.
- A path is a polyline of anchor points with an ordered list of vantages. `describe_path(from, to)` returns the sequence and the surroundings.
- The walk from the shower facility to the other trailer must be expressible as a path with 2-4 view stops: the tree line, the clearing, the other trailer's yard, the door.
- The existing World ambient text stays; the graph adds facts, not a replacement.

## 12. Phases and first vertical slice

| Phase | Deliverable | Exit criteria |
|---|---|---|
| 0 | This brief + the layout sheet | Operator confirms the frame and the eight vantages (path provisional) |
| 1 | Spec, data model, plan, tasks | Reviewed; open questions resolved or deferred |
| 2 | Trailer spatial tables + importer/validator | Layout sheet imports; the seven trailer vantages validate; path stays provisional; no UI |
| 3 | `describe_view` service + tests | The two trailer examples return correct cards; bedroom→living room rejected; path example deferred to phase 6 |
| 4 | Image Studio view picker + prompt validator | Primary and alternate images render from vantages; no off-frame room names |
| 5 | RP `ViewContext` slot + per-actor vantage | Vantage prompt shows `View:`; no-vantage sessions unchanged; tests |
| 6 | World-level site graph + path views | Shower→other-trailer path returns a sequence |
| 7 | Optional RAG/MCP adapters | Read-only tools; no core dependency |

**First vertical slice:** phases 2-3 for the trailer and its facing exterior. No RP or image UI change yet. The slice proves the graph and resolver against the two trailer example queries and the impossible view; the path example is phase 6. It is safe to ship behind a feature flag.

**Phase-2 prerequisite:** the importer cannot run until Q12 is settled - the sheet carries no anchor coordinates and no aperture extents, so there is nothing to import into `SpatialAnchor` / `SpatialOpening` as sketched in §8. Resolve Q12 in phase 1.

## 13. Acceptance criteria

1. **Sliding doors view:** `describe_view(hw-trailer, hw-kitchen-sliders-out)` returns the covered deck, the lawn, the other trailer's sliding doors/small deck, its bay with BBQ/lawn chair/blue cooler, its bedroom window with wood chopping station, the clothesline and the gardens; the kitchen is behind the camera and absent from `imagePrompt`.
2. **Second La-Z-Boy view:** the bay frame/curtains and the other trailer's bay/BBQ/chair/cooler are in frame; the TV, couch and first chair are behind the camera and absent from `imagePrompt`.
3. **Shower path view:** the path, trees, clearing, both trailers, the other trailer's yard/wood chopping, the clothesline/gardens and the maintenance shed are described; the shower block is behind the camera and absent from `imagePrompt` (or explicitly handled as a path stop).
4. **Impossible view:** `describe_view(bedroom, living-room)` returns `impossible`, reason = opposite ends, no shared opening/window, T-junction/kitchen between. The RP prompt must not invent the living room.
5. **No off-frame leakage:** no image prompt generated from a vantage names a room in `behindCamera` or `offFrame`; no compass terms; no people.
6. **RP fallback:** with no vantage, the prompt is byte-identical to today's `CurrentLocationSlot` output. With a vantage, it adds the `View:` block and nothing else changes.
7. **Per-actor:** two actors in the same location can have different vantages and get different `ViewContext` blocks; the voyeur gate still works independently.
8. **Authoring:** the layout sheet validates against the DB; an unknown node/anchor/opening is a named error, not a silent skip.
9. **World path:** the shower→other-trailer route returns an ordered set of 2-4 views.
10. **Tests:** resolver geometry/occlusion tests; prompt-slot snapshot tests; importer/validator tests; a regression test for the no-vantage prompt.

## 14. Open questions for the spec owner

1. **Measured units:** the layout sheet is normalized. Who surveys the trailer (approximate metres are enough)? Or keep normalized coordinates for the first slice and only add metres for the site plan?
2. **2D vs 2.5D:** do window sill/head heights matter for the first slice, or is a 2D aperture model enough? The bay window and the kitchen window are the hard cases.
3. **Primary vs alternate:** does `SceneAssets.Prompt` become generated from the primary vantage, or stay hand-authored with the vantage as a separate image? Recommendation: stay authored in the first slice.
4. **Actor vantage tracking:** staged direction vs structured model request vs default per location. What sets it, and what clears it when the actor moves? **Recommendation in Q17.**
5. **Vantage count:** 3-6 per room, or as many as the operator wants? How is a vantage named and kept stable across sessions?
6. **Room prose duplication:** the layout sheet's `viewContext` overlaps the room `NarrativeDescription`. Is the sheet the source for vantages only, with room prose remaining canonical on the node? Recommendation: yes.
7. **Outdoor occlusion:** trees and trailers; a simplified 2D site plan or a hand-authored path view sequence? Recommendation: start with authored path stops, then add a site plan.
8. **RAG/MCP:** is an external adapter actually needed, or is the internal service enough? Recommendation: defer; expose read-only tools only after the resolver is stable.
9. **Migration:** the layout sheet is a file; the DB is live. Is the first import a one-off operator action, or a background sync? Recommendation: one-off import + validator; no automatic sync.
10. **Feature flag:** the RP `ViewContext` and the image view picker should ship behind separate flags. Confirm the flag names/ownership.
11. **Kitchen table content (resolved):** the table is on the same side as the sliding doors, past the doors, inside the room, in line with the L-shaped counter's island leg. The L's long leg runs along the sink wall and its island leg turns toward the sliders. The kitchen image prompt says "inside the kitchen," not "kitchen entrance," and does not use "small"; it names the living room front wall beyond the kitchen. Confirm the L orientation if it is mirrored.

### 14a. Completeness questions added 2026-10-31

These came from a completeness review of this brief against the layout sheet, the data-model sketch and the code the
feature must integrate with. Each carries a recommendation; the spec should adopt it or record the deviation.

12. **Authoring format cannot supply the geometry the data model requires (BLOCKER).** `SpatialAnchor` needs `X, Y, Z, Facing, Width, Depth` and `SpatialOpening` needs `StartX/Y, EndX/Y, SillHeight, HeadHeight, ConnectsNodeId` - but the sheet's anchors carry only prose (`"centered"`, `"outer wall, directly under small window"`), openings appear only as *name lists attached to walls* (`"openings": ["big-window"]`), `ConnectsNodeId` exists only in the README's prose opening schedule, and there is no aperture extent anywhere. Without aperture extent, FR-3's "only the slice the opening frames" cannot be computed. **Recommendation: extend the sheet to schema v2** - per anchor `x`, `y` (optional `facing`, `width`, `depth`); a top-level `openings[]` array carrying `id`, `roomId`, `wallSide`, `alongStart`/`alongEnd` (0..1 position along that wall), `kind`, `connectsRoomId` or `connectsExterior`, optional `sillHeight`/`headHeight`. Keep the prose `position` strings as human-readable `notes`; coordinates become authoritative. One `SpatialPlan.Units` scale factor maps normalized to metres, so Q1 becomes a data change, not a code change. Rejected alternatives: a hand-maintained prose-to-geometry mapping table (duplicates truth) and measuring at import (hides geometry in code).

13. **The data-model sketch is missing tables its own FRs require.** FR-1 lists "exterior zones and paths" and FR-6 needs them, but §8 sketches no zone or path record. Separately, vantages must see things belonging to *another* node (the other trailer's bay, BBQ, wood chopping station) while `SpatialAnchor.LocationNodeId` is single-valued. **Recommendation: add `SpatialExteriorZone` (`Id, WorldNodeId, Name, Bounds/Polyline, Notes`), `SpatialPath` + `SpatialPathStop` (`PathId, FromZoneId, ToZoneId`; stops are an ordered list of `VantageId`s), and a `SpatialAnchor.OwnerNodeId` that a *different* node's vantage may reference in `inFrame`.** The other trailer's yard features become exterior anchors owned by its node and referenced by the husband-and-wife trailer's vantages - one anchor, one owner, cross-node visibility.

14. **Two sources of truth for `ViewContext` / `ImagePrompt`.** FR-2 says vantages carry *authored* prose; FR-3 says the resolver *returns* `viewContext` and `imagePrompt`; §9 says the resolver "can regenerate it when anchors change" while the row stores "authored prose". That is a drift conflict against this repo's one-active-decision-path rule. **Recommendation: split ownership by kind.** The resolver owns **facts only** (`cameraCard`: visible anchors, visible openings, through-opening slices, behind-camera set, off-frame set, occluders, `status`/`reason`) and emits no prose. The row owns **authored prose** (`ViewContext`, `ImagePrompt`). A **validator cross-checks** prose against facts. Regeneration is an **explicit operator action** ("regenerate from geometry", which drafts text for the operator to edit) - never automatic on anchor change, and never silently overwriting authored text.

15. **FR-5's image validator has no home.** A vantage `ImagePrompt` is authored text the Studio uses *directly* (§10), so it never passes through a prompt compiler and the B-166/B-167 contract validation never sees it. **Recommendation: route the vantage `ImagePrompt` through the existing compiler as its camera-card input**, so `SceneImagePromptContractValidator` and the B-166 ownership rules apply unchanged. Add the geometry rules (off-frame room name, compass term, people/observer body, whole room through a narrow opening) as **additional rules in that one validator**, not a second validator. Add the missing "no people" check to FR-7's sheet validator so both surfaces enforce the same rules.

16. **Trim priority conflicts with the voyeur text.** FR-4 ranks `ViewContext` below room text and above "Other locations", but `CurrentLocationSlot.Trim()` keeps every line before the "Other locations" header with no intra-section ordering - so inserting `View:` before `Hidden vantage:` makes trim pressure drop the gated voyeur text first. **Recommendation: define an explicit line-level order** `Setting` > `Scene` > `Hidden vantage` > `View` > `Other locations`, extend `Trim()` to enforce it, and add a snapshot test per tier. The voyeur text is a product feature and must not be trimmed before the new element.

17. **Actor vantage: setter, clearer, identity and attach point (expands Q4).** **Recommendation:** (a) the setter is a **staged/scene direction carrying an explicit `VantageId`** - operator-controlled, no hidden default; the narrative model's structured request is a later phase; (b) the vantage **clears when the actor's resolved location node changes** (the row is node-scoped, so a node change invalidates it) - explicit, never guessed; (c) key on the **same actor identity the voyeur gate resolves** - `LocationNodeTextResolver.FindActor` matches `Name + " ("` prefix variants, so store the canonical character id, not the raw display name, or two actors will collide or split; (d) **attach `ViewContext` as a sibling on `PromptBuildContext`, not only inside `LocationTexts`** - today the slot renders nothing when `LocationTexts` is null (semantic inference off, or no node resolved), and a vantage must still render.

18. **No NFRs.** The resolver runs inside RP prompt building, per actor, per turn. **Recommendation: add an NFR block** - geometry is pure in-memory (no I/O in the hot path; the plan loads once and caches per `SpatialPlan.Version`); camera cards cache per vantage and invalidate on plan version bump; indexes on `SpatialAnchor(LocationNodeId)`, `SpatialOpening(LocationNodeId)`, `SpatialVantage(LocationNodeId)`, `ActorVantage(SessionId, ActorId)`; the resolver is read-only and takes no locks in the turn path.

19. **`describe_view` has dead parameters.** `timeOfDay` and `eyeHeight` are inputs, but nothing in the data model or sheet stores time-dependent visibility or heights (heights are explicitly optional in slice 1; the bathroom night-alignment is prose only). Accepting a value nothing consumes contradicts the no-fallback rule. **Recommendation: remove both from the MVP signature**; reintroduce `eyeHeight` with the 2.5D phase (Q2) and `timeOfDay` only when a time-visibility model exists.

20. **UI-backed configuration (repo hard rule).** RP behavior controls must be UI-backed persisted data; vantage-driven `ViewContext` feeds RP prompts. **Recommendation: name the editing surface** - vantage authoring lives in the extended `LocationStudio.razor` as a **Vantages tab beside the B-168 Voyeur-view tab**, backed by persisted `SpatialVantage` rows. The JSON sheet + one-off import (Q9) is the **bulk-seed path only**, never the runtime editor.

21. **Consistency and phase tagging.** (a) FR-2's "eight vantages" and phase 2's "seven trailer vantages validate" are both correct but read as a mismatch - the spec should say **7 trailer + 1 site (provisional)**. (b) Acceptance #3 and #9 belong to phase 6; #1, #2, #4, #5, #6, #7, #8, #10 are the slice-1 definition of done - tag them so the slice's exit is unambiguous. (c) Name the flags: RP side follows `RolePlayFeatureFlags:*` (e.g. `EnableViewContext`); the image side has no existing flags object and needs one (e.g. `SceneImageFeatureFlags:EnableVantagePicker`).

## 15. Risks

- **Geometry drift:** the sheet and the DB can diverge. Mitigate with the validator and a single source for vantages.
- **Prompt bloat:** the `ViewContext` competes with room text and other locations in the trimmable slot. Keep it short and lower priority than the room text.
- **Over-modeling:** a full 3D engine is unnecessary. The 2D aperture model is enough for the acceptance cases; resist adding physics.
- **Actor position is not tracked today.** The first slice should not pretend it is. Use authored vantages and explicit setting; fall back cleanly.
- **World-level scope creep.** The trailer slice must be shippable before the campground graph.
- **Image prompt leakage:** the model will draw any room it reads. The validator and the in-frame-only rule are not optional.
- **Authoring format vs data model (blocker):** the sheet has no anchor coordinates and no aperture extents, so phase 2's importer has nothing to import as §8 sketches. Decide Q12 before the spec is written, not during phase 2.
- **Prose/fact divergence:** authored `ViewContext`/`ImagePrompt` can silently contradict the geometry (Q14). Without the validator cross-check the graph becomes decorative - the RP prompt would still describe rooms the camera cannot see.
- **Actor identity splitting:** if `ActorVantage` keys on a display name rather than the identity the voyeur gate resolves, disambiguated actor variants get separate vantages (Q17c).

## 16. Deliverables for the next agent

Create under `specs/` (use the next free spec number; the planning brief stays here):

1. `spec.md` - problem, goals, FRs/NFRs, data model, API, UI, migration, acceptance, open questions (resolved or deferred).
2. `plan.md` - phased implementation, file map, test strategy, feature flags, rollback.
3. `data-model.md` - exact tables/columns/relations, indexes, migration/backfill, import mapping from the layout sheet.
4. `tasks.md` - ordered, estimable tasks for the first vertical slice and the follow-on phases.
5. A short **design review note** for the operator covering the open questions in §14 (including §14a) with recommendations.

**Definition of done for the spec:** every FR has a testable acceptance; the data model and migration are concrete; the RP slot and image picker are designed; the impossible-view rule is specified; the world-level path is scoped; the first slice is small enough to ship behind a flag.

## 17. References

- `specs/Planning/B-168-location-entity/README.md` - location model, no parent-chain merge, world ambient, voyeur text rules, path hints.
- `specs/Planning/world-layout/README.md` and `husband-wife-trailer.json` - the persisted trailer frame, openings, anchors and eight vantages.
- `DreamGenClone.Domain/RolePlay/SceneAssetModels.cs` - `SceneAsset`, `SceneAssetImage`, `LocationNodeKind`, `LocationPathHint`.
- `DreamGenClone.Infrastructure/RolePlay/SceneAssetRepository.cs` - SQLite schema and repository.
- `DreamGenClone.Web/Application/RolePlay/LocationNodeTextResolver.cs` - per-actor location text resolution.
- `DreamGenClone.Web/Application/RolePlay/LocationNodePromptComposer.cs` - world ambient / node place / voyeur composition.
- `DreamGenClone.Web/Application/RolePlay/Prompts/Slots/CurrentLocationSlot.cs` - Slot 7, Zone B, trimmable.
- `DreamGenClone.Web/Application/RolePlay/SceneImagePromptCompilers.cs`, `SceneImageService.cs`, `SceneAssetService.cs` - image prompt and asset integration points.
- Related backlog: B-166 (prompt element ownership), B-167 (scene-data facts / prompt compiler), B-157 (composition blocking), B-148 (location creation), B-124 (asset manager shell).
