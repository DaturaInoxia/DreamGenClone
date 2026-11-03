# B-168 — Location Entity — Data model

**Authority:** `README.md` §3. Additive-only; no session migration.

---

## 1. Domain types

### 1.1 `LocationNodeKind`

```csharp
public enum LocationNodeKind
{
    World = 1,     // the scenario's shared environment (one per scenario)
    Location = 2,  // a named place in the world (trailer, shed, shelter)
    SubSpace = 3   // a room/area inside a location (living room, interior)
}
```

- Persisted as a TEXT enum name (same convention as `SceneAssets.Type` / `Kind` / `Status`).
- NULL on non-location assets.

### 1.2 `LocationPathHint` — fixed seed, `[Flags]`

```csharp
[Flags]
public enum LocationPathHint
{
    VoyeurOpportunity = 1,        // a hidden vantage exists here
    ExhibitionistOpportunity = 2, // exposure is structurally likely
    FullySecludedPrivate = 4,     // no sightlines or earshot in
    SafeSecure = 8,               // low risk, private, controlled
    PublicRisk = 16,              // high chance of being seen/heard
    CloseQuarters = 32,           // tight space, forced proximity
    OpenSightline = 64,           // two spaces see each other directly
    AudibleNeighbours = 128       // sound carries between spaces
}
```

- Persisted as an INTEGER bitmask (same convention as `SceneAssets.ApprovedUseScope`).
- Fixed seed — no UI to add/remove entries (D7).

---

## 2. Schema changes

### 2.1 `SceneAssets` — five additive, nullable, location-only columns

| Column | Type | Meaning |
|---|---|---|
| `LocationNodeKind` | TEXT NULL | enum name `World` / `Location` / `SubSpace` |
| `NarrativeDescription` | TEXT NULL | the RP text, normal vantage |
| `PathHints` | INTEGER NULL | bitmask of `LocationPathHint` |
| `VoyeurNarrativeDescription` | TEXT NULL | the hidden-vantage RP text |
| `VoyeurImagePrompt` | TEXT NULL | the hidden-vantage Krea brief |
| `SortOrder` | INTEGER NULL | manual order among siblings (null = name order) |

- **Guardrail.** A partial unique index `UX_SceneAssets_ScenarioLocation` on `(ScenarioId, ScenarioLocationId)`
  (where both are non-null) makes a second container for one scenario location impossible. It is created only when
  the data is already clean, so a legacy DB with duplicates is not bricked at open; the create path also pre-checks.

- `Prompt` (existing) is the node's **image prompt** (Krea brief). No rename; semantics documented.
- No JSON for these fields (NFR-B168-05).

### 2.2 `SceneAssetImages` — no change

The voyeur feature is **RP text only**, so images are not tagged or segregated. Every accepted image is an
ordinary image under the same approve + name gate, and the picker is unchanged. (An earlier draft added an
`IsVoyeurView` flag; it was removed.)

### 2.3 Migration mechanics

- Both tables use the existing **pragma-guarded `ALTER TABLE` list** in
  `DreamGenClone.Infrastructure/RolePlay/SceneAssetRepository.cs` (the same mechanism that added
  `ParentAssetId` / `ScenarioLocationId` / `ScenarioId`).
- No destructive migration, no backfill of existing rows (new columns are NULL / 0).

---

## 3. The tree

```
Camp Ground                          (World,     ParentAssetId = null)
├── Husband and Wife Trailer         (Location,  parent = Camp Ground)
│     ├── Living Room                (SubSpace,  parent = Trailer)
│     ├── Kitchen / Dining           (SubSpace)
│     ├── Bathroom                   (SubSpace)
│     └── Bedroom                    (SubSpace)
├── The Other Man's Trailer          (Location)
├── Maintenance Shed                 (Location)   ← exterior images on the node
│     └── Interior                   (SubSpace)   ← indoor images
└── Private Enclosed Showers         (Location)
```

- Hierarchy reuses `SceneAsset.ParentAssetId` — no new FK.
- A simple spot (clothesline) is a named image (`SceneAssetImages.DisplayName`), not a node.
- A room is a node because it needs its own text + multiple angles.

---

## 4. The world-ambient rule (D10)

- The **World node** is the environment. Its `NarrativeDescription` and `Prompt` are always emitted as a
  **separate** element beside any node's own text/prompt.
- **Location / SubSpace nodes are self-contained** — no concatenation with a parent, no chain-walking.
- Two reads, two elements: world once, node once. A node that departs from the world says so in its own
  text; the world element is never merged into the node's prose.

---

## 5. Scenario payload

```
Scenario.Locations[]  =  { Id, Name, LocationNodeId, NarrativeOverride? }
```

- `Id` / `Name` unchanged (the moment→location resolver prefix-matches `Name`; the link keys on `Id`).
- `LocationNodeId` → the location node (`SceneAsset.Id`).
- `NarrativeOverride` (optional): empty = use the node's `NarrativeDescription`.
- `Setting.WorldLocation.AssetContainerId` (B-148) now references the `World` node.

### Legacy read (no migration)

`Location` gains legacy setters (the `LegacyScenarioStyle` pattern already in `Scenario.cs`) so an old
`{ Id, Name, Description, TemplateId }` still deserializes:

- `Description` → `NarrativeOverride` (or seeds the node if none exists yet).
- `TemplateId` → ignored (the profile-template location is retired; the value is retained only to avoid
  data loss until the scenario is re-saved).

---

## 6. Voyeur trigger (per-character, D11)

The trigger is a character fact, not a location fact, and it lives on the existing
`DreamGenClone.Domain/StoryAnalysis/CharacterProfile`:

- **New flag** `CharacterProfile.HiddenVoyeur` (bool, default false) — an explicit "this character is a
  hidden voyeur" marker.
- **Existing dimension** `CharacterProfile.EncounterStats["Voyeurism"]` (`BehavioralDimensionCatalog`,
  TargetRole `Husband`) — the character is on the voyeur path when this value is `> 45`.

A character is on the voyeur path when **either** is true. The effect: that character's own RP prompt
additionally receives the current location's `VoyeurNarrativeDescription` + `VoyeurImagePrompt`. No image
is tagged or segregated.
