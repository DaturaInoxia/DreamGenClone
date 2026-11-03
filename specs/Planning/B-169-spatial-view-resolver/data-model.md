# B-169 — Data model

**Authority:** `spec.md` FR-1/FR-2/FR-3. Additive-only; no destructive migration; no backfill.

---

## 1. Domain types (`DreamGenClone.Domain/RolePlay/Spatial/`)

Pure records and enums — no I/O, no framework packages (Domain references nothing).

```csharp
public enum SpatialWallSide { Back = 0, Front = 1, Outer = 2, Inner = 3 }   // x-min, x-max, y-min, y-max
public enum SpatialOpeningKind { Door = 0, Window = 1, Archway = 2, SlidingDoor = 3 }
public enum SpatialAnchorKind { Furniture = 0, Fixture = 1, StandingPoint = 2, ExteriorFeature = 3 }
public enum SpatialFacing { PlusX = 0, MinusX = 1, PlusY = 2, MinusY = 3 }  // plan frame, never compass
public enum ViewResolutionStatus { Ok = 0, Partial = 1, Impossible = 2 }
```

```csharp
public sealed record SpatialPlan(string Id, string WorldNodeId, string Name, string Units,
    double? ScaleMetersPerUnit, int Version);

public sealed record SpatialRoom(string Id, string PlanId, string LocationNodeId, string Name,
    double X0, double Y0, double X1, double Y1, string? Notes);

public sealed record SpatialOpening(string Id, string PlanId, string RoomId, SpatialWallSide WallSide,
    double AlongStart, double AlongEnd, SpatialOpeningKind Kind, string? ConnectsNodeId,
    double? SillHeight, double? HeadHeight, string? Notes);

public sealed record SpatialAnchor(string Id, string PlanId, string OwnerNodeId, string Name,
    SpatialAnchorKind Kind, double X, double Y, SpatialFacing? Facing,
    double? Width, double? Depth, string? Notes);

public sealed record SpatialVantage(string Id, string PlanId, string LocationNodeId, string Name,
    string AnchorId, SpatialFacing Facing, double? HalfAngleDeg,
    IReadOnlyList<string> InFrameAnchorIds, IReadOnlyList<string> BehindCameraAnchorIds,
    IReadOnlyList<string> OffFrameAnchorIds,
    string? ViewContext, string? ImagePrompt,
    bool IsPrimary, bool Provisional, int? SortOrder);

// Phase 6
public sealed record SpatialExteriorZone(string Id, string PlanId, string Name, string? Kind,
    string? BoundsJson, string? Notes);
public sealed record SpatialPath(string Id, string PlanId, string Name, string? FromZoneId,
    string? ToNodeId, string? Notes);
public sealed record SpatialPathStop(string Id, string PathId, int SortOrder, string? VantageId, string? Notes);

// Per-actor state
public sealed record ActorVantage(string SessionId, string CharacterId, string LocationNodeId,
    string VantageId, string SetBy, DateTime SetUtc);
```

### Resolver output records

```csharp
public sealed record ViewAnchorRef(string AnchorId, string Name, string OwnerNodeId,
    string? ViaOpeningId, string? SliceNote);

public sealed record ViewOpeningRef(string OpeningId, string Kind, string ConnectsLabel,
    IReadOnlyList<ViewAnchorRef> SliceAnchors);

public sealed record ViewResolution(
    ViewResolutionStatus Status,
    string? Reason,
    IReadOnlyList<ViewAnchorRef> InFrame,
    IReadOnlyList<ViewAnchorRef> BehindCamera,
    IReadOnlyList<ViewAnchorRef> OffFrame,
    IReadOnlyList<ViewOpeningRef> VisibleOpenings);
```

## 2. Layout sheet schema v2 (`world-layout/husband-wife-trailer.json`)

Migration from v1 (the current file) is a phase-1 task. Rules:

- `schema` becomes `"world-layout/v2"`.
- Every anchor gains `x`, `y` (plan coordinates, same frame as room bounds) and optional `facing`,
  `width`, `depth`, `kind`. The v1 prose `position` strings move to `notes`. Uncertain values carry
  `"estimated": true` for operator review.
- Openings move from per-wall name lists to a **top-level `openings[]`**. Each entry:
  `id`, `roomId` (owner), `wallSide` (`back|front|outer|inner` in the plan frame), `alongStart`,
  `alongEnd` (0..1 along that wall in the plan frame), `kind` (`door|window|archway|slidingDoor`),
  `connects` (a room id or `"exterior"`), optional `sillHeight`/`headHeight`, `notes`.
  The v1 opening schedule table is the source for `connects`.
- Vantage `camera` becomes `{ "anchorId": "...", "facing": "+x|-x|+y|-y" }` (v1 used prose anchors).
- `inFrame`/`behindCamera`/`offFrame` become objects:
  `{ "anchorIds": [...], "notes": ["free text preserved from v1"] }` — the id arrays drive the
  structured checks; the v1 prose is preserved verbatim in `notes`.
- Room `walls` blocks are dropped (walls are room edges; openings carry the wall side).

Fragment (illustrative, not the full migration):

```json
{
  "schema": "world-layout/v2",
  "id": "campground.husband-wife-trailer",
  "worldNodeId": "6e357034c4764ea6ac9ea863f5261f66",
  "trailerNodeId": "b01a1814d8ee49e4b9389ac1d1e6f986",
  "coordinates": { "x": "0 = back wall, 1 = front wall", "y": "0 = outer wall, 1 = inner wall", "units": "normalized" },
  "rooms": [
    { "id": "bedroom", "nodeId": "8b57a88d982b41089b61f8df1b91b7e2", "name": "Bedroom",
      "bounds": { "x0": 0.0, "y0": 0.0, "x1": 0.26, "y1": 1.0 } }
  ],
  "openings": [
    { "id": "small-window", "roomId": "bedroom", "wallSide": "outer", "alongStart": 0.30, "alongEnd": 0.45,
      "kind": "window", "connects": "exterior", "notes": "faces the other trailer's matching bedroom window" },
    { "id": "bedroom-door", "roomId": "bedroom", "wallSide": "front", "alongStart": 0.40, "alongEnd": 0.60,
      "kind": "door", "connects": "t-junction" }
  ],
  "anchors": [
    { "id": "dresser", "roomId": "bedroom", "name": "low dresser", "kind": "furniture",
      "x": 0.10, "y": 0.06, "estimated": true, "notes": "outer wall, directly under small window" }
  ],
  "vantages": [
    { "id": "hw-bedroom-door", "name": "Bedroom - from the doorway", "location": "bedroom",
      "camera": { "anchorId": "bedroom-doorway", "facing": "-x" },
      "inFrame": { "anchorIds": ["small-window", "dresser", "built-in-closet", "big-window", "bed", "nightstand-1", "nightstand-2", "overhead-cabinets"] },
      "behindCamera": { "anchorIds": ["bedroom-doorway"] },
      "offFrame": { "anchorIds": [] },
      "viewContext": "…v1 text preserved…", "imagePrompt": "…v1 text preserved…",
      "isPrimary": true }
  ]
}
```

Camera-position anchors that v1 named in prose ("side door", "kitchen archway", "second La-Z-Boy",
"bedroom doorway", "bathroom doorway", "living-room opening", "path from the shower facility") become
real `SpatialAnchorKind.StandingPoint` anchors so `camera.anchorId` resolves.

## 3. SQLite schema (`SceneAssetRepository.cs` pattern; new file `Infrastructure/RolePlay/Spatial/SpatialRepository.cs`)

All ids are TEXT GUIDs; timestamps are TEXT UTC (repo conventions). New tables use
`CREATE TABLE IF NOT EXISTS`; no `ALTER TABLE` on existing tables is needed.

```sql
CREATE TABLE IF NOT EXISTS SpatialPlans (
    Id TEXT PRIMARY KEY,
    WorldNodeId TEXT NOT NULL,
    Name TEXT NOT NULL,
    Units TEXT NOT NULL DEFAULT 'normalized',
    ScaleMetersPerUnit REAL NULL,
    Version INTEGER NOT NULL DEFAULT 1,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS SpatialRooms (
    Id TEXT PRIMARY KEY,
    PlanId TEXT NOT NULL,
    LocationNodeId TEXT NOT NULL,
    Name TEXT NOT NULL,
    X0 REAL NOT NULL, Y0 REAL NOT NULL, X1 REAL NOT NULL, Y1 REAL NOT NULL,
    Notes TEXT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialRooms_LocationNode ON SpatialRooms (LocationNodeId);
CREATE INDEX IF NOT EXISTS IX_SpatialRooms_Plan ON SpatialRooms (PlanId);

CREATE TABLE IF NOT EXISTS SpatialOpenings (
    Id TEXT PRIMARY KEY,
    PlanId TEXT NOT NULL,
    RoomId TEXT NOT NULL,
    WallSide TEXT NOT NULL,
    AlongStart REAL NOT NULL,
    AlongEnd REAL NOT NULL,
    Kind TEXT NOT NULL,
    ConnectsNodeId TEXT NULL,          -- NULL = exterior
    SillHeight REAL NULL,              -- present, unused by the slice-1 resolver (spec D2)
    HeadHeight REAL NULL,
    Notes TEXT NULL
);
CREATE INDEX IF NOT EXISTS IX_SpatialOpenings_Room ON SpatialOpenings (RoomId);
CREATE INDEX IF NOT EXISTS IX_SpatialOpenings_Connects ON SpatialOpenings (ConnectsNodeId);

CREATE TABLE IF NOT EXISTS SpatialAnchors (
    Id TEXT PRIMARY KEY,
    PlanId TEXT NOT NULL,
    OwnerNodeId TEXT NOT NULL,
    Name TEXT NOT NULL,
    Kind TEXT NOT NULL,
    X REAL NOT NULL, Y REAL NOT NULL,
    Facing TEXT NULL,
    Width REAL NULL, Depth REAL NULL,  -- present, unused by the slice-1 resolver (furniture occlusion deferred)
    Notes TEXT NULL
);
CREATE INDEX IF NOT EXISTS IX_SpatialAnchors_Owner ON SpatialAnchors (OwnerNodeId);

CREATE TABLE IF NOT EXISTS SpatialVantages (
    Id TEXT PRIMARY KEY,
    PlanId TEXT NOT NULL,
    LocationNodeId TEXT NOT NULL,
    Name TEXT NOT NULL,
    AnchorId TEXT NOT NULL,
    Facing TEXT NOT NULL,
    HalfAngleDeg REAL NULL,
    InFrameJson TEXT NOT NULL DEFAULT '[]',
    BehindCameraJson TEXT NOT NULL DEFAULT '[]',
    OffFrameJson TEXT NOT NULL DEFAULT '[]',
    ViewContext TEXT NULL,
    ImagePrompt TEXT NULL,
    IsPrimary INTEGER NOT NULL DEFAULT 0,
    Provisional INTEGER NOT NULL DEFAULT 0,
    SortOrder INTEGER NULL,
    CreatedUtc TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialVantages_NodeName ON SpatialVantages (LocationNodeId, Name);
CREATE UNIQUE INDEX IF NOT EXISTS UX_SpatialVantages_Primary
    ON SpatialVantages (LocationNodeId) WHERE IsPrimary = 1;
CREATE INDEX IF NOT EXISTS IX_SpatialVantages_Node ON SpatialVantages (LocationNodeId);

-- Phase 6
CREATE TABLE IF NOT EXISTS SpatialExteriorZones (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
    Kind TEXT NULL, BoundsJson TEXT NULL, Notes TEXT NULL
);
CREATE TABLE IF NOT EXISTS SpatialPaths (
    Id TEXT PRIMARY KEY, PlanId TEXT NOT NULL, Name TEXT NOT NULL,
    FromZoneId TEXT NULL, ToNodeId TEXT NULL, Notes TEXT NULL
);
CREATE TABLE IF NOT EXISTS SpatialPathStops (
    Id TEXT PRIMARY KEY, PathId TEXT NOT NULL, SortOrder INTEGER NOT NULL,
    VantageId TEXT NULL, Notes TEXT NULL
);
CREATE INDEX IF NOT EXISTS IX_SpatialPathStops_Path ON SpatialPathStops (PathId, SortOrder);

-- Per-actor vantage state
CREATE TABLE IF NOT EXISTS ActorVantages (
    SessionId TEXT NOT NULL,
    CharacterId TEXT NOT NULL,
    LocationNodeId TEXT NOT NULL,
    VantageId TEXT NOT NULL,
    SetBy TEXT NOT NULL,
    SetUtc TEXT NOT NULL,
    PRIMARY KEY (SessionId, CharacterId)
);
```

Enum columns persist as TEXT enum names (the `SceneAssets.Type`/`Kind` convention); booleans as INTEGER.

## 4. Import mapping (sheet v2 → tables)

| Sheet | Table | Notes |
|---|---|---|
| `id`, `worldNodeId`, `coordinates.units` | `SpatialPlans` | One plan per sheet; re-import bumps `Version`. |
| `rooms[]` | `SpatialRooms` | `nodeId` must exist in `SceneAssets` with `LocationNodeKind` — named error otherwise. |
| `openings[]` | `SpatialOpenings` | `connects: "exterior"` → `ConnectsNodeId NULL`; a room id must be a sibling/adjacent node — the validator checks the boundary actually shared. |
| `anchors[]` | `SpatialAnchors` | `roomId` → `OwnerNodeId`. |
| `vantages[]` | `SpatialVantages` | `camera.anchorId` must exist in the vantage's room; frame-list ids must exist anywhere in the plan (cross-node allowed). |
| `site.*` | (phase 6) `SpatialExteriorZones` | The other trailer's yard features become `SpatialAnchorKind.ExteriorFeature` anchors owned by node `9c6e6a29…`. |

Import is an idempotent upsert keyed by the sheet's ids; re-import updates geometry and **never
overwrites** `ViewContext`/`ImagePrompt` unless the sheet's text changed — drift is reported either way.

## 5. Validation rules (shared by `validate-layout`, the importer, and the prose validator)

1. Every referenced node id exists in `SceneAssets` (named error with the id).
2. Every opening's `connects` is `"exterior"` or an existing room node sharing that boundary.
3. Every vantage's `camera.anchorId` is an anchor owned by the vantage's room.
4. Every `inFrame.anchorIds` entry resolves from the camera per FR-3 (same-room in-frustum, or
   through-opening slice) — else the vantage is flagged `Partial` with the named anchor.
5. No `behindCamera`/`offFrame` anchor **name** appears in the vantage's `imagePrompt` (case-insensitive
   word-boundary match on the anchor name and its room name).
6. No compass term (`north`, `south`, `east`, `west` and compounds) in `viewContext` or `imagePrompt`.
7. No people/observer body terms in `imagePrompt` (`person`, `people`, `man`, `woman`, `observer`,
   `camera operator`, `she`, `he` as a subject — the same vocabulary `SceneImagePromptContractValidator`
   already uses; reuse it, do not re-derive).
8. At most one `IsPrimary` vantage per location node.
