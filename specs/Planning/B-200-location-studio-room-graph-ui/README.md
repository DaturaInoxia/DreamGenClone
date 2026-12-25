# B-200 — Location Studio: room graph + encounter risk editing

**State:** `implemented` — implemented 2026-12-25 (same day as the review); see §10 for the implementation record.
**Added:** 2026-12-25 (filed as B-199). **Renumbered 2026-12-25:** B-200 — B-199 is already the Composition seed item
([backlog](../backlog.md), the completed row), and the repository rule is that new items take the next free number.
**Surface:** `/locations/{assetId}` — `DreamGenClone.Web/Components/Pages/LocationStudio.razor`
**Owner area:** Location asset manager (B-168 location entity lineage), Drama location bridge (operator ruling B)

---

## 0. Review summary (2026-12-25)

The first draft's core is correct and the feature is worth building: the five concealment columns are authored on the
`SceneAssets` location row, the projector reads them, narrow repository writers already exist, and neither the service
layer nor the Location Studio exposes them. The review verified every line of the draft against the code, re-checked
the dev database, and corrected the following (details in §7):

- the plan was filed under an id already in use (B-199) and is now B-200;
- the repository's room-graph and risk writers are called only by tests — the two DbQuery appliers write the same
  columns by direct SQL, with their own validation, idempotence and conflict rules;
- the draft's per-part "authors an empty list" checkboxes are redundant once there is a graph-level authored toggle:
  an authored part with zero rows IS the empty list (`[]`), and a not-authored part is `NULL`;
- the risk hint must use the **effective** privacy (explicit column, else the path-hint derivation), not only the
  explicit number — the dev DB has rows with a `NULL` privacy whose derived privacy is at or above the private edge;
- serialization/validation belongs in one testable place (the service + a small editor helper), using the existing
  canonical Drama JSON options, with the domain records serialized directly so the property order matches the
  DbQuery appliers' shape;
- the validation details the first draft left implicit are spelled out (id uniqueness across cover zones and
  vantages, `Covers` non-empty, `OccupiedBy`/`BlockedBy` required but possibly empty, `BlockedBy` cover-zone-only,
  one sightline per `(From, To)`, ordinal/case-sensitive vocabularies, capacity > 0, optional `Note` omitted when
  blank);
- the page has no code-behind today (the `@code` block is inline), and the existing spatial-vantage editor is a list
  plus an inline form, not a separate panel.

No schema, migration, content, projector or DbQuery change is required.

## 1. Problem

A Drama place's concealment data — the **room graph** (cover zones, vantages, sightlines, D-239) and the
**encounter risk** pair (`DramaEncounterRisk` + `DramaRiskNote`, D-263) — is authored on the `SceneAssets`
location row but has **no UI**. The Location Studio "Drama" card edits everything else (id, privacy, adjacency, the
six affordances, owner role, garment hints) and shows the voyeur prose, but the five concealment columns are
invisible and uneditable there.

Today they reach the DB only through the DbQuery appliers, which read content files:

- `drama-room-graph` — `DreamGenClone.DbQuery/DramaRoomGraph.cs`, source `content/drama/room-graph/party.json`
- `drama-encounter-risk` — `DreamGenClone.DbQuery/DramaEncounterRisk.cs`, source `content/drama/location-risk/*.json`

Per the repo rule that every RP behavior control must be UI-backed persisted data, this is a gap: the operator
cannot see or correct what the engine reads for concealment and relocation.

## 2. Verified current state (evidence)

| Fact | Evidence |
|---|---|
| Asset row is the single author of a Drama place | `[code]` `DramaLocationsProjector.cs` header (lines 11–16) and ruling-B comment (lines 103–110): prose, voyeur prose, privacy, adjacency, the six affordances, owner role and garment hints all come from the asset row |
| Projector reads the five columns | `[code]` `DramaLocationsProjector.cs:138-144`: `ParseRoomGraphPart<CoverZone/Vantage/Sightline>` plus `EncounterRisk`/`RiskNote` |
| Projector validates the graph | `[code]` `DramaLocationsProjector.cs:149-153` calls `PayloadSchemaValidator.ValidatePlaceAffordanceSet`, which calls `ValidateRoomGraph` at `PayloadSchemaValidator.cs:1980`; the method itself is `PayloadSchemaValidator.cs:2005-2182` |
| Repository write paths exist, unused by the UI | `[code]` `SceneAssetRepository.cs:1197-1235` (`SetDramaRoomGraphAsync`, all-three-or-none enforced) and `:1242-1277` (`SetEncounterRiskAsync`, 0..100 enforced) |
| Repository writers are called only by tests today | `[code]` the only callers of the two methods are `B168LocationNodePersistenceTests.cs:133,166,185,213`; the DbQuery appliers do not call them — `DramaRoomGraph.cs:165-184` and `DramaEncounterRisk.cs:159-171` write the columns by direct SQL |
| Service layer does NOT expose them | `[code]` `ISceneAssetService.cs:368-384` and `SceneAssetService.cs:729-770` expose only `SetDramaLocationMetadataAsync`; `ISceneAssetRepository.cs:169-185` declares only that writer, not the room-graph/risk writers |
| UI card covers the other fields | `[code]` `LocationStudio.razor` Drama card lines 291–403; save via `SetDramaLocationMetadataAsync` at line 649; the facilities-none pattern is lines 334–339 and load line 519; the spatial-vantage list + inline editor is lines 117–209 and 751–835 |
| Vocabulary source | `[code]` `RoomGraph.cs:19-66`: `CoverHeights`, `Opacities`, `Fixities`, `CoveredParts`, `VantageHeights`, `SightlineStates`, `VantageRoles`; `HasAny`/`IsComplete` at lines 69–74 |
| Validation reuses one rule set | `[code]` `ValidateRoomGraph` checks all-three-or-none, unique ids across cover zones and vantages, vocabulary, sightline endpoints, one row per `(From, To)`, `BlockedBy` cover-zone-only, and capacity > 0 (`PayloadSchemaValidator.cs:2010-2181`) |
| Risk required at privacy ≥ 67 | `[code]` `LocationMap.cs:96` (`PrivateEnoughPrivacy = 67m`); projector rule at `DramaLocationsProjector.cs:158-165`; pack rule at `PayloadSchemaValidator.cs:1984-1995` |
| Effective privacy can be derived | `[code]` `DramaLocationsProjector.cs:28-43` (`PrivacyFromPathHints`); `DramaPrivacy` is nullable and is only one input (`LocationStudio.razor:512-514` shows the explicit value) |
| Canonical column shape | `[code]` `DramaRoomGraph.cs:89-96` writes camelCase, non-indented JSON; the applier compares the stored strings byte-for-byte (`:148-150`) and treats a non-empty existing graph that differs as a conflict unless `--force` (`:156-163`), re-applying a cleared row. The risk applier does the same on a non-null existing risk (`DramaEncounterRisk.cs:141-157`), re-applying a cleared risk |
| Shared canonical Drama JSON options | `[code]` `DreamGenClone.Domain/RolePlay/Drama/State/DramaJson.cs:12-31`: camelCase, no indentation, enums as strings |
| Upsert/read round-trip preserves the five columns | `[code]` `SceneAssetRepository.cs` INSERT list at `:844`, parameters at `:917-921`, mapping at `:1764-1769`, DDL at `:2083-2087`, additive migration at `:2155-2160` |
| Existing tests | `[code]` repository round-trips/partial/range at `B168LocationNodePersistenceTests.cs:121-221`; projector carries/partial/risk at `DramaLocationsProjectorTests.cs:341-416`; content validation at `PartyRoomGraphContentTests.cs:22-77`; no direct unit test of `ValidateRoomGraph`'s unknown-vocabulary or dangling-reference rejections, and no Location Studio room-graph/risk UI contract test (`git grep ValidateRoomGraph` in tests finds only the content and capacity tests) |
| Dev DB is already populated | `[journal]` `helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/drama-room-graph-state.sql` (2026-12-25): 13 `Location` rows carry all three room-graph columns as JSON, 21 carry the risk pair with all three graph columns `NULL`, one of the 13 has `cover = "[]"` with non-empty vantages/sightlines, and all 34 rows have a risk value and note. Twelve rows have a `NULL` `DramaPrivacy`; Beach Change Rooms (`PathHints = 175`) derives `FullySecludedPrivate` → privacy 90, so its risk is required although the explicit column is blank. |
| The Party room graph is bigger than the draft implied | `[code]`/`[journal]` the content test pins 13 rooms with 43 cover zones, 50 vantages and 72 sightlines (`PartyRoomGraphContentTests.cs:28-76`), matching the 13 JSON-carrying rows above |

## 3. Data model (what the forms edit)

### 3.1 Authored vs not-authored

- **Not authored:** all three room-graph columns are SQL `NULL` (`DramaLocationsProjector.cs:327-344` treats null/blank as
  "not authored").
- **Authored:** all three columns are JSON arrays. An **empty array is a real authored value** (a corridor has no cover
  zones; Guest Room — Across the Hall already stores `cover = "[]"` `[journal]`).
- **Partial is invalid:** a place that authors any part must author all three. The projector and the pack validator
  refuse half a graph by name (`PayloadSchemaValidator.cs:2015-2020`; `DRAMA-CFG-002` from the projector via
  `ValidatePlaceAffordanceSet`).
- The editor therefore needs ONE graph-level authored control. Per-part "empty list" checkboxes are not needed: once
  the graph is authored, a part with zero rows is `[]`.

The vocabularies are the `RoomGraph` lists and the validator compares them **ordinally** (case-sensitive)
`[code]` `PayloadSchemaValidator.cs:2184-2194`. UI dropdowns must use those exact lowercase strings, not page-local
copies.

### 3.2 CoverZone (10 fields, `ScenarioSetup.cs:209-221`)

| Field | Type | Rule `[code]` (`PayloadSchemaValidator.cs:2024-2072`) |
|---|---|---|
| `Id` | string | required; unique across cover zones AND vantages |
| `Label` | string | required |
| `Kind` | string | required; **free text** (validator does not close it; examples table/sofa/wall/window/counter/fridge/doorway/coats/pool-table/bar/pergola/…) |
| `Height` | string | one of `RoomGraph.CoverHeights` (`lap`, `waist`, `chest`, `shoulder`, `full`) |
| `Opacity` | string | one of `RoomGraph.Opacities` (`opaque`, `translucent`, `reflective`) |
| `Fixed` | string | one of `RoomGraph.Fixities` (`fixed`, `movable`, `door-swing`) |
| `Covers` | string list | at least one item; each in `RoomGraph.CoveredParts` (`lap`, `lower-body`, `standing-grope`, `seated-act`, `whole-body`, `faces`) |
| `Position` | string | required |
| `Note` | string? | optional; omit from JSON when blank/null |
| `MaxCoveredParticipants` | int? (required positive) | required and > 0; **must not be defaulted** — the projector/validator refuse null or 0 (`FacadeCoverCapacityTests.cs:174-193`) |

### 3.3 Vantage (8 fields, `ScenarioSetup.cs:233-242`)

| Field | Type | Rule `[code]` (`PayloadSchemaValidator.cs:2074-2121`) |
|---|---|---|
| `Id` | string | required; unique across cover zones AND vantages |
| `Label` | string | required |
| `Kind` | string | required; free text (examples chair/stool/door/window/pass-through/hearth/bench/standing/stair/bed-edge/seat) |
| `Height` | string | one of `RoomGraph.VantageHeights` (`seated`, `standing`, `kneeling`) |
| `OccupiedBy` | string list | required (must be present); items in `RoomGraph.VantageRoles` (`husband`, `wife`, `other`, `guests`); empty list = unassigned |
| `Facing` | string | required |
| `Position` | string | required |
| `Note` | string? | optional; omit from JSON when blank/null |

### 3.4 Sightline (7 fields, `ScenarioSetup.cs:250-258`)

| Field | Type | Rule `[code]` (`PayloadSchemaValidator.cs:2123-2181`) |
|---|---|---|
| `Id` | string | required; unique among sightlines |
| `From` | string | required; must name a vantage **in this room** |
| `To` | string | required; must name a cover zone **or** another vantage in this room |
| `BlockedBy` | string list | required (must be present); every item must be a **cover zone** id in this room; may be empty; **ordered** (preserve the stored order) |
| `State` | string | one of `RoomGraph.SightlineStates` (`clear`, `partial`, `blocked`) |
| `Reveals` | string | required |
| `Note` | string? | optional; omit from JSON when blank/null |

One row per `(From, To)` pair (`PayloadSchemaValidator.cs:2154-2159`).

### 3.5 Encounter risk (2 fields)

| Field | Type | Rule |
|---|---|---|
| `DramaEncounterRisk` | int? | 0..100 (0 = completely explainable, 100 = unexplainable); repository refuses out-of-range `[code]` `SceneAssetRepository.cs:1249-1253` |
| `DramaRiskNote` | string? | free text (the authored real-world reason; printed in relocation journal reasons `[code]` `AffairPlacement.cs:250`); blank → null |

Required when the place's **effective** privacy is ≥ 67 (`[code]` `LocationMap.cs:96`, requested by
`DramaLocationsProjector.cs:158-165`): the explicit `DramaPrivacy` when set, else
`DramaLocationsProjector.PrivacyFromPathHints(PathHints)`. Absent/optional on a public place. The note is the reason
for the risk, not a standalone field: **risk null clears the note too** (see §4.3).

### 3.6 Stored JSON shape

The columns hold compact camelCase JSON arrays of the domain records, with the optional `Note` omitted when null.
Serializing the `CoverZone`/`Vantage`/`Sightline` records directly keeps the property order the appliers produce
(`…, position, note, maxCoveredParticipants` for a cover zone; `note` last on a vantage/sightline). Use the shared
`DramaJson.Options` for writing (camelCase, no indentation `[code]` `DramaJson.cs:12-31`); its enum converter is a
no-op for these string fields. The DbQuery appliers use the equivalent options `[code]` `DramaRoomGraph.cs:89-96`, so a
UI-authored row and a file-applied row are byte-comparable for the same data. Tests must pin this against the raw
array text in `content/drama/room-graph/party.json`.

## 4. Design (implementation-ready)

### 4.1 Service layer and the editor helper

**Repository interface (expose what exists).** Declare on `ISceneAssetRepository` (default-throw stubs, mirroring
`SetDramaLocationMetadataAsync` at `ISceneAssetRepository.cs:169-185`):

```csharp
Task SetDramaRoomGraphAsync(string assetId, string? dramaCoverJson, string? dramaVantagesJson,
    string? dramaSightlinesJson, CancellationToken cancellationToken = default);
Task SetEncounterRiskAsync(string assetId, int? encounterRisk, string? riskNote,
    CancellationToken cancellationToken = default);
```

The implementations are already in `SceneAssetRepository.cs:1197-1277`; no signature or SQL change is needed.

**Service (one owner of validation + serialization).** Add to `ISceneAssetService` / `SceneAssetService`:

```csharp
Task<SceneAsset> SetDramaRoomGraphAsync(
    string assetId,
    IReadOnlyList<CoverZone>? coverZones,
    IReadOnlyList<Vantage>? vantages,
    IReadOnlyList<Sightline>? sightlines,
    CancellationToken cancellationToken = default);

Task<SceneAsset> SetEncounterRiskAsync(
    string assetId,
    int? encounterRisk,
    string? riskNote,
    CancellationToken cancellationToken = default);
```

The typed-list signature is a review decision (the first draft left it open): the service, not the razor page, owns
validation and serialization, so an invalid graph cannot be written through a different caller and the logic is
unit-testable without rendering the page. The service:

1. Requires the asset id and loads the asset first (so the error prefix names the asset; not found is a named error).
2. For the graph: builds the `LocationDefinition` probe and calls
   `PayloadSchemaValidator.ValidateRoomGraph(prefix, probe, (field, reason) => new DramaConfigurationException(
   "DRAMA-CFG-002", …))`. This is the one rule set: all-three-or-none, unique ids, vocabulary, endpoints, `BlockedBy`
   cover-zone-only, one row per pair, capacity, required text. The probe only needs the three lists (as
   `DramaRoomGraph.cs:59-75` and `PartyRoomGraphContentTests.cs:45-61` already do).
3. Serializes each list with `DramaJson.Options` via the helper: `null` stays null; an empty list becomes `[]`.
4. Calls the narrow repository UPDATE and returns the reloaded asset.
5. For the risk: refuses a value outside 0..100 by name; trims the note and converts blank to null; if the risk is
   null, writes `null` for both risk and note (the note without a risk is meaningless); delegates the narrow UPDATE;
   returns the reloaded asset.

The path-hint privacy edge (≥ 67 requires a risk) is **not** a service refusal; it stays a projection rule, exactly
like the affordance presence rules that `SetDramaLocationMetadataAsync` does not enforce. The page shows the warning
(§4.3). If the operator later wants a hard save guard, that is a deliberate follow-up.

**Editor helper (pure, testable).** Add one small class, e.g.
`DreamGenClone.Web/Application/RolePlay/Drama/DramaRoomGraphEditing.cs`, used by the service and the page:

- `Parse<T>(string? json, string field, out IReadOnlyList<T>? values, out string? error)` — blank/null → null; a JSON
  array → list; malformed JSON → a named error (never silently an empty list); case-insensitive reading like the
  projector's `RoomGraphJsonOptions` (`DramaLocationsProjector.cs:346-349`).
- `Serialize(IReadOnlyList<T>? values)` — `null` → null; list → compact camelCase with `DramaJson.Options`.
- `Validate(prefix, coverZones, vantages, sightlines, invalid)` — the probe + `ValidateRoomGraph` call.
- No duplicated vocabulary: the lists come from `RoomGraph`; no page-local copies.

**Byte shape tests.** A test deserializes the `cover`/`vantages`/`sightlines` arrays from
`content/drama/room-graph/party.json`, re-serializes them through the helper, and asserts the raw text is unchanged.
That pins the helper to the shape the DbQuery applier wrote, without touching the applier.

### 4.2 Location Studio — room graph section

Place it as a new card under the existing Drama card in the right column (`LocationStudio.razor:403`), reusing the
page's list + inline-editor pattern from the spatial vantages (`:117-209`, `:751-835`). Keep the code inline in the
existing `@code` block — the page has no `.razor.cs`.

1. **Graph state.** On load, parse all three columns; `_roomGraphAuthored` is true when any column is non-null (the
   `HasAny` rule, `RoomGraph.cs:69-70`). Show a graph-level checkbox/label "Author a room graph (cover zones,
   vantages, sightlines)".
   - Off: the repeaters are hidden; "Save room graph" writes `null` to all three columns (clears the graph).
   - On: the three repeaters are shown. Each is a list of current rows (select/edit, Remove) and a "New" action that
     opens a blank draft in the inline editor. A zero-row part is saved as `[]`.
   - Do **not** add per-part "authors an empty list" checkboxes; they cannot express anything the graph toggle plus
     row count does not, and a contradictory checkbox would be a second source of truth.
2. **Row editing.** The editor form holds a draft row; "Add/Update row" writes it into the in-memory list, "Remove"
   deletes it. Nothing is written to the DB per row: the three columns are one UPDATE and a partial graph is invalid.
   "Save room graph" is the only DB write. No automatic id, kind, capacity, vocabulary or position defaults — blank
   fields are refused by name.
3. **Fields.**
   - Free text (`Label`, `Kind`, `Position`, `Facing`, `Reveals`, `Note`) through `CommittedTextInput` (the
     repository's text-box rule; the page's other free-text boxes are `@bind` commit-on-change, but new boxes follow
     the committed-text rule). `Note` is optional (blank → null).
   - Controlled vocabularies as `<select>` options from `RoomGraph.CoverHeights/Opacities/Fixities/CoveredParts/
     VantageHeights/SightlineStates/VantageRoles`; a blank "Not chosen" is allowed in the draft and refused by the
     validator at save. Never a default selection.
   - `Covers`, `OccupiedBy`, `BlockedBy`: checkbox lists. Toggling a checkbox adds/removes membership while keeping
     the existing list order; a newly checked value is appended. `Covers` must be non-empty; `OccupiedBy`/`BlockedBy`
     may be empty (explicit `[]`). `BlockedBy` offers only the current room's cover zones.
   - `MaxCoveredParticipants`: nullable integer input; blank is allowed in the draft and refused by name at save.
4. **Sightline pickers.** `From` offers the current room's vantages only. `To` is one combined picker with two
   labelled groups (vantages, cover zones), because the record has one `To` field. `BlockedBy` is the cover-zone
   checkbox list. If stored data references an id that no longer exists, show the unresolved id and let the
   validator refuse the save by name — never silently drop it.
5. **Validation and save.** "Save room graph" calls the helper's validation (and the service validates again), then
   `SetDramaRoomGraphAsync`. Errors are shown by field/name in the section; nothing is written on failure. On
   success, reload the asset and show a status line (`_roomGraphStatus`). A malformed stored column shows a load
   error and disables the graph save; "Clear room graph (not authored)" remains the explicit way to remove bad data.
   A partial stored graph (a corrupt state no supported writer creates) loads with the authored toggle on, its
   present rows shown, and a named warning listing the missing part(s). The page never sends a partial graph: Save
   with the toggle on authors the missing part(s) as `[]` (the operator saw the warning), and Save with the toggle
   off clears all three. The service/helper still refuse a partial input by name (`DRAMA-CFG-002`, "three parts") for
   any other caller.
6. **No geometry computation.** The engine already derives bands and visibility from this data (`RoomGraph`,
   `FrameBands`, `AffairPlacement`); the UI is data entry plus the shared validation.

### 4.3 Location Studio — encounter risk section

A second card under the room-graph card.

1. **Effective privacy display.** Show the effective privacy used by the projection: the explicit `DramaPrivacy` when
   set, otherwise `DramaLocationsProjector.PrivacyFromPathHints(PathHints)` `[code]`. Label a derived value as
   derived. (The card's privacy field is the explicit value only; a blank field is not proof the place is public —
   Beach Change Rooms is 90 from its path hints `[journal]`.)
2. **Requirement hint.** If effective privacy ≥ 67, show "Encounter risk is required for a private place (privacy ≥
   67); the next Drama session refuses the place by name if it is missing." The save remains allowed (the existing
   affordances behave the same way: the projection is the named gate); the hint states the consequence.
3. **Inputs.** Nullable integer 0..100 (blank = not authored; 0 is a real value) and the risk note through
   `CommittedTextInput`. Non-numeric/out-of-range values are refused by name, never coerced or defaulted.
4. **Save.** `SetEncounterRiskAsync`: blank risk clears both columns (including the note); blank note with a risk
   writes only the risk. The status line names what was saved. Reload the asset after a successful save.

### 4.4 Scope guard (deliberately NOT built)

- No geometry/computation algorithm, no new tables/columns, no migration.
- No second validation implementation: `PayloadSchemaValidator.ValidateRoomGraph` + the projector's privacy/risk
  rules are the validators; the UI and service call them.
- No change to the projector, the content files, or the DbQuery appliers. The appliers stay the bulk/file authoring
  path; the UI is the per-place correction surface. They write the same columns; when the stored value is non-empty
  and differs from the content file, the appliers report a conflict and leave it untouched unless `--force` (a
  cleared value is re-applied) `[code]` (`DramaRoomGraph.cs:156-163`, `DramaEncounterRisk.cs:150-157`).
- No renumbering of the existing B-199 (composition seed); only the new plan was corrected to B-200.

### 4.5 Resolved questions from the first draft

| # | Question | Resolution |
|---|---|---|
| 1 | Row editing UX | List + inline editor reusing the spatial-vantage pattern (`LocationStudio.razor:117-209`); no new panel/modal/component. |
| 2 | Kind free text | Free text; the validator requires only non-blank (`PayloadSchemaValidator.cs:2043-2046,2094-2097`). No invented vocabulary. |
| 3 | Sightline `To` | One combined picker with labelled groups (vantages, cover zones); `From` is vantages-only; `BlockedBy` is cover-zones-only. |
| 4 | Migration | None; the columns already hold the data. The canonical-shape test proves a UI-authored row has the applier's shape; the appliers' conflict rule protects a differing operator edit. |
| 5 | DbQuery appliers | Stay; bulk/file path, same columns, no change. |
| 6 | Empty lists | One graph-level authored toggle; zero rows in an authored part = `[]`; no per-part checkboxes. |
| 7 | Serialization/validation owner | Service (typed lists) + pure helper; canonical `DramaJson.Options`; the page does not hand-build JSON. |
| 8 | Page code-behind | Keep the code inline; no `.razor.cs` exists. |
| 9 | Risk requirement at the UI | Effective privacy (explicit else derived) drives a warning; the save is not blocked; the projection refuses by name. |

## 5. Tasks

| # | Task | Files | Exit criteria |
|---|---|---|---|
| T0 | Renumber the plan/backlog and fold in this review (done 2026-12-25) | this README; `specs/Planning/backlog.md` | One row for the feature, id B-200, state `planned`, path points here |
| T1 | Declare the two repository writers on `ISceneAssetRepository` with default-throw stubs | `DreamGenClone.Application/RolePlay/ISceneAssetRepository.cs` | Stubs mirror `SetDramaLocationMetadataAsync`; no SQL change; existing test stubs still compile |
| T2 | Add the editor helper (parse/serialize/validate) | new `DreamGenClone.Web/Application/RolePlay/Drama/DramaRoomGraphEditing.cs` | Round-trips null/empty/non-empty; malformed JSON named; canonical shape test green |
| T3 | Add the two service methods (typed lists; validate → serialize → narrow write → reload) | `ISceneAssetService.cs`, `SceneAssetService.cs` | Default-throw interface stubs; all-three-or-none, vocabulary, dangling refs, capacity and 0..100 refused by name; risk null clears note |
| T4 | Room-graph section in Location Studio | `Components/Pages/LocationStudio.razor` (inline `@code`) | Authored toggle; three repeaters; vocab selects; multi checkboxes; sightline pickers; unresolved ids shown; validate-then-save; malformed/partial load behaviour |
| T5 | Encounter-risk section | `Components/Pages/LocationStudio.razor` | Effective-privacy display + ≥ 67 hint; nullable 0..100; note; blank clears both; out-of-range by name |
| T6 | Tests | `DramaRoomGraphEditingTests.cs` (new), `SceneAssetServiceDramaAuthoringTests.cs` (new, or extend `B168LocationNodePersistenceTests.cs`), `DramaLocationsProjectorTests.cs`, `LocationStudioRoomGraphContractTests.cs` (new) | See §6 for the cases; targeted filters green |
| T7 | Targeted test runs and build | — | Web + Tests build with 0 errors; the targeted filters in §9 pass; no full-suite run |
| T8 | Docs in the same pass | this README, `specs/Planning/backlog.md` | Status/evidence/next action recorded; item is not tracked in HOLISTIC §2/§4 (the engine-side decisions D-239/D-263 are unchanged), so no re-stamp there |

**Not renumbered:** the existing B-199 (Composition seed control) row in the completed table is untouched, and its
id is not reused.

## 6. Tests (cases that must exist)

Repository level already covered (`B168LocationNodePersistenceTests.cs:121-221`): round-trip + survives an ordinary
upsert; half graph refused; risk round-trip; risk 101 refused. Do not duplicate those; add:

1. **Editor helper / canonical shape.**
   - null → null; `[]` → `[]`; a list round-trips equal.
   - Serializing the `party.json` cover/vantages/sightlines arrays reproduces their raw text (byte shape).
   - Malformed JSON names the field, never returns an empty list.
   - Partial graph, unknown vocabulary, dangling `From`/`To`, `BlockedBy` naming a vantage, duplicate id across
     cover/vantage, duplicate `(From, To)`, `Covers` empty, `OccupiedBy` null, `BlockedBy` null, capacity 0/null are
     each refused by name (validator contract; some overlap with content tests is fine).
2. **Service.**
   - Graph save writes canonical JSON, returns the reloaded asset; clearing (all null) nulls all three; all-empty
     arrays write `[]` and are accepted; a partial graph/unknown value/dangling reference writes nothing and names the
     field.
   - Risk save accepts 0 and 100, refuses -1 and 101 by name; blank note → null; risk null clears both risk and note;
     unrelated asset fields are untouched (narrow UPDATE).
3. **Projector equivalence.**
   - A graph produced by the helper from the content rows, stored on a test `SceneAsset` as the three columns,
     projects to the same `LocationDefinition` fields as the file-authored strings (compare cover zones, vantages,
     sightlines, and the risk pair).
4. **UI contract (source-level, like the existing contract tests).**
   - The new section uses `CommittedTextInput` for free text (no `@bind:event="oninput"` and no `value` + `@oninput`
     in the new markup).
   - Vocabulary options come from `RoomGraph.*`, not a local array.
   - The page calls the new service methods; the risk section shows the effective-privacy ≥ 67 hint.
   - The graph control is a single authored toggle; there is no per-part empty-list checkbox.

## 7. Review findings (corrections to the first draft)

| # | First draft said | Review finding | Evidence |
|---|---|---|---|
| 1 | Item id B-199 | B-199 is the Composition seed item already in the completed table; before this review `specs/Planning/backlog.md` carried two B-199 rows (the drafted location row and the completed seed row). The location row was renumbered **B-200** (next free number). | `[code]` `specs/Planning/backlog.md` now has one B-199 (completed seed) and one B-200 (this item); `docs/drama-code-analysis/notes.md:113` records "next free `backlog.md` → B-200" after the B-199 seed item |
| 2 | Repository writes used by "tests + DbQuery" | Only tests call `SetDramaRoomGraphAsync`/`SetEncounterRiskAsync`; the DbQuery appliers write the same columns by direct SQL with their own validation/conflict rules. | `[code]` callers at `B168LocationNodePersistenceTests.cs:133,166,185,213`; direct SQL at `DramaRoomGraph.cs:165-184` and `DramaEncounterRisk.cs:159-171` |
| 3 | Per-part "authors an empty list" checkboxes | Removed. With the graph-level authored toggle, zero rows in an authored part is already `[]`; only the graph-level toggle distinguishes `NULL` from `[]`. | `[code]` `RoomGraph.cs:69-74` (`HasAny`/`IsComplete`); `[journal]` Guest Room — Across the Hall stores cover `"[]"` with non-empty vantages/sightlines |
| 4 | "the card already shows privacy" | The card shows the **explicit** value; the projection uses the effective value (explicit else path-hint derivation). The risk hint must show the effective value and say when it is derived. | `[code]` `DramaLocationsProjector.cs:28-43,93-95`; `[journal]` Beach Change Rooms has `DramaPrivacy NULL`, `PathHints 175` → 90 |
| 5 | CoverZone "(9 fields)" | It is 10 fields (`MaxCoveredParticipants` included). | `[code]` `ScenarioSetup.cs:209-221` |
| 6 | Validation described only at a high level | Spell out the actual rules: unique ids across cover+vantage, `Covers` non-empty, `OccupiedBy` required (may be empty), `BlockedBy` cover-zone-only (may be empty), one sightline per `(From,To)`, ordinal vocabulary, capacity > 0, optional notes omitted. | `[code]` `PayloadSchemaValidator.cs:2010-2181` |
| 7 | "pick one place for serialization" | The service owns validation + serialization, accepting typed lists; a pure helper handles parse/serialize/validate and is unit-tested. No ad-hoc JSON built in the razor page. | This review; `[code]` `DramaJson.cs:12-31`; `DramaRoomGraph.cs:89-96` |
| 8 | "page code-behind" | There is no `LocationStudio.razor.cs`; the page's code is inline. Keep it inline unless the implementer deliberately extracts the editor. | `[code]` file listing under `Components/Pages` |
| 9 | "detail-panel pattern for spatial vantages" | The existing pattern is a list plus an inline form (the editor fields live in the same card), not a separate panel/modal. Reuse that. | `[code]` `LocationStudio.razor:117-209,751-835` |
| 10 | Tests listed only service/projector/validator | Add the helper/canonical-shape tests and a source-level UI contract test; note existing repository coverage so the new tests do not duplicate it. | This review; `[code]` existing tests listed in §2 |
| 11 | Risk note handling unspecified | Risk null clears the note too; blank note → null; the note is the risk's reason. | This review; `[code]` `SceneAssetRepository.cs:1267-1269` already trims/blank→null for the note |
| 12 | "required when privacy ≥ 67" implied save-time | The page warns on the effective privacy; the save is not blocked; the projection refuses the place by name. | `[code]` `DramaLocationsProjector.cs:158-165`; existing affordance save behaviour `SceneAssetService.cs:723-770` |

## 8. Acceptance

- Opening `/locations/{assetId}` for a place with a room graph shows its cover zones, vantages and sightlines, and
  its encounter risk; a place with risk but no graph (Campground rows) shows the graph as not authored and the risk
  as stored `[journal]`. A place with an authored empty part (Guest Room — Across the Hall) shows that part empty,
  not missing.
- Editing and saving persists the values; reloading shows them; re-running `DramaLocationsProjector` over the row
  carries the edited graph/risk (verified by a test, not only by the page), and the next Drama session projects the
  edit.
- A service/helper submission of a partial graph, an unknown vocabulary value, a dangling `From`/`To`/`BlockedBy`
  reference, a duplicate id or sightline pair, an empty `Covers`, a missing/non-positive capacity, and an
  out-of-range risk are all refused by **name** at save time, never defaulted; nothing is written on refusal. A
  corrupt partial stored graph is reported in the section and is never re-saved as partial (Save authors all three
  or clears them).
- Not-authored vs authored-empty round-trips: graph toggle off saves three `NULL`s; an authored part with zero rows
  saves `[]`; an ordinary asset save (upsert) preserves all five columns `[code]` (existing repository test).
- The risk hint uses the effective privacy; a place at/above 67 with a blank risk warns and the projection refuses
  it by name; 0 is a stored value, not "absent"; blank risk clears both columns.
- Targeted tests green and the Web/Tests build has 0 errors; no fallback/default path, no schema/content/projector/
  DbQuery change, and no second validation implementation were introduced.

## 9. Verification commands (targeted only)

After implementation, run only the changed classes (never the full suite):

```powershell
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~DramaRoomGraphEditing"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~SceneAssetServiceDramaAuthoring"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~B168LocationNodePersistence"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~DramaLocationsProjector"
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~LocationStudioRoomGraph"
```

Also run the build of the Web and Tests projects (`dotnet build DreamGenClone.Web`, `dotnet build DreamGenClone.Tests`)
and state any pre-existing reds separately. The read-only DB state query used in this review is
`DreamGenClone.DbQuery/queries/drama-room-graph-state.sql` (`helpers/dbq.ps1 sql …`).

**Acceptance is not a unit test alone:** the page's manual check is the operator opening `/locations/{assetId}` in
the running app after a rebuild, editing a real Party room (living-room or garden) and a risk-only Campground row,
and seeing the values survive a reload; the next session projection is the second half.

---

## 10. Implementation record (2026-12-25)

**Status:** implemented. All tasks T1–T8 complete; targeted tests green; Web and Tests build with 0 errors.

### What was built

| Task | File(s) | Outcome |
|------|---------|---------|
| T1 | DreamGenClone.Application/RolePlay/ISceneAssetRepository.cs | Two default-throw stubs added after SetDramaLocationMetadataAsync: SetDramaRoomGraphAsync and SetEncounterRiskAsync. |
| T2 | DreamGenClone.Web/Application/RolePlay/Drama/DramaRoomGraphEditing.cs (new) | Pure helper: Parse<T>, Serialize<T>, Validate. Canonical shape pinned against party.json raw arrays. |
| T3 | ISceneAssetService.cs, SceneAssetService.cs | Two service methods: typed-list signatures, validates via DramaRoomGraphEditing.Validate, serialises via DramaRoomGraphEditing.Serialize, delegates narrow UPDATE, reloads and returns asset. |
| T4 | LocationStudio.razor (inline @code) | Room-graph card under the Drama card: authored toggle, three repeaters (cover zones, vantages, sightlines), inline editors, vocabulary selects from RoomGraph.*, checkbox lists, sightline pickers, validate-then-save, malformed/partial load behaviour. |
| T5 | LocationStudio.razor | Encounter-risk card: effective-privacy display (explicit else derived), ≥ 67 hint, nullable 0..100 input, risk note via CommittedTextInput, blank clears both. |
| T6 | DramaRoomGraphEditingTests.cs (new), SceneAssetServiceDramaAuthoringTests.cs (new), LocationStudioRoomGraphContractTests.cs (new), DramaLocationsProjectorTests.cs (extended) | 61 targeted tests; all green. |
| T7 | — | Web and Tests build 0 errors; 61 targeted tests pass. |
| T8 | This README, specs/Planning/backlog.md | Status updated; backlog row updated. |

### Pre-existing red found and fixed

Project_CarriesTheAuthoredRoomGraph_OntoThePlace in DramaLocationsProjectorTests.cs had a cover-zone fixture
without maxCoveredParticipants, which the committed D-527 capacity rule requires. The fixture was updated to carry
"maxCoveredParticipants":3 — the same value the party.json content uses.

### Verification

`
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~DramaRoomGraphEditing|FullyQualifiedName~SceneAssetServiceDramaAuthoring|FullyQualifiedName~LocationStudioRoomGraph|FullyQualifiedName~DramaLocationsProjector|FullyQualifiedName~B168LocationNodePersistence"
Passed!  - Failed: 0, Passed: 61, Skipped: 0, Total: 61
`

No schema, migration, content, projector or DbQuery change. No second validation implementation. No fallback/default
path. The DbQuery appliers are unchanged; the UI is the per-place correction surface.
