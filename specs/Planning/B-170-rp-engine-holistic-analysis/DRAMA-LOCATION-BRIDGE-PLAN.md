# Drama location bridge — implementation spec

**State:** implemented 2026-11-08/09 — see §12 for the implementation record and verification. The
voyeur amendment is profile-driven: `CastMember.Voyeur` comes from the scenario character's
encounter profile, not from a generated Drama dimension. No content-pack regeneration is needed per
location edit; new sessions project the current asset tree.
**Scope:** every Drama scenario. The Party was the first proof; Campground Intimacy is now migrated
too. A scenario's `Locations` list selects the places in its world; their canonical records are the
linked Asset Manager nodes. There is no per-scenario opt-in.
**Related:** B-170 engine, B-179 Party walking skeleton, B-192 content migration, B-168 location
entity.

## Current implementation at a glance (2026-11-09)

- **Location source:** `DramaLocationsProjector` in
  `DreamGenClone.Web/Application/RolePlay/Drama/DramaLocationsProjector.cs` projects the
  scenario-linked `SceneAssets` location nodes plus descendants at session creation. `DramaInclude`
  filters; explicit id/privacy/adjacency win; missing prose fails by name.
- **Snapshot:** `DramaSessionCreation.CreateAsync` writes `ResolvedSetupJson` to `DramaSessions`;
  `DramaStepCatalog` and `GenesisCatalogBuilder` prefer it. Empty snapshot = legacy active-setup path.
- **Asset metadata:** `SceneAssets` has `DramaInclude`, `DramaLocationId`, `DramaPrivacy`,
  `DramaAdjacentJson`; Location Studio edits them.
- **Voyeur gate:** `DramaCastVoyeurResolver` reads the scenario character's
  `DefaultEncounterProfileId` encounter profile and evaluates
  `LocationNodePromptComposer.IsVoyeurPath` (`HiddenVoyeur` or `Voyeurism > 45`). The result is
  snapshotted as `CastMember.Voyeur`; `DramaPromptBuilder.LocationBody` uses that flag. The generated
  `agent.disposition.voyeurism` dimension is **not** the gate.
- **Operator visibility:** the Drama workspace shows `Place:`/`Places:` and a "Where everyone is"
  table from the committed state. The per-actor prompt prints `Location: <id>` and
  `Place: <label>` before the place prose; the close prompt's `## PLACE` section carries the id,
  label and description.
- **Party data:** Ken uses Hidden Voyeur (`d1bdedc4-6e41-419d-8863-3b095e9a8309`, Voyeurism 100);
  new Party sessions project 12 locations. **Campground Intimacy is migrated too:** its 9 linked
  top-level asset nodes plus 12 descendants project as 21 locations, with the legacy start-presence
  ids (`trailer-home`, `trailer-other`, `fire-pit`, etc.) preserved. The per-scenario
  `DramaLocationsFromAssets` opt-in was removed; every scenario uses its linked assets.
- **Runtime requirement:** the app must be rebuilt/restarted after code changes; existing sessions
  without a snapshot stay on the legacy setup.

---

## Editing workflow (data-only after the code is deployed)

No code change, rebuild, content-pack edit or `drama-seed` is needed for a location edit:

1. **Add a top-level place** — create/choose a `Location` asset in Asset Manager, give it a
   `NarrativeDescription` (required), optional voyeur prose, and a unique `DramaLocationId` if the
   name is not unique. Add/link it in the scenario's `Locations` list. A new Drama session projects
   it.
2. **Add a sub-place** — create it under a scenario-linked location node (Location Studio). It is
   included through the parent; no scenario-list change is needed.
3. **Change a place** — edit its name, prose, voyeur prose, privacy or adjacency in Location Studio.
   The next new session uses the new values; the place id stays stable unless you change it.
4. **Remove a place** — remove the scenario link or the asset. If the base setup's start presence
   still names it, creation fails with a named `DRAMA-CFG-002`; update start presence first.
5. **Existing sessions do not change** — they keep `ResolvedSetupJson`. Only a new session rereads
   the scenario and asset tree.

The legacy `ScenarioSetup.locations` prose is not consulted for asset-backed places; edit the asset,
not the setup row. The setup remains authoritative only for cast/pairs/couples/opening/tendencies and
for `IsDramaOnly` locations.

## 0. Operator requirements (settled)

1. **Locations are live.** Locations in a scenario can be added, removed and edited, and the **next
   Drama session** uses the current set. This must not be a one-time content-pack edit.
2. **Drama-only places are supported, but the Hallway is now a real location.** The Hallway was
   added to the asset tree and the scenario's location list on 2026-11-08, so it is asset-backed and
   no longer the drama-only example. The projection still supports authored drama-only places for
   any future location the scenario does not carry as an asset.
3. **Voyeur path comes from the character's encounter profile**, the same attribute the RP path reads:
   `HiddenVoyeur` or `EncounterStats["Voyeurism"] > 45` on the scenario character's
   `DefaultEncounterProfileId` profile. A character with a high enough profile value gets the
   hidden-vantage prose in its own session prompt.
4. **The overlay is explicit.** Drama metadata values (stable id, privacy, adjacency) must not be
   guessed silently.

These requirements rule out the v1 design (authored code overlay + one-time pack generation). The
active `ScenarioSetup` is a pinned catalog version; rewriting it for every location edit would also
break every running session pinned to the old version. The bridge therefore has two parts:

- **live asset metadata** for the asset-backed locations, and
- **a per-session resolved setup snapshot** so each new session sees the current locations while
  existing sessions keep the setup they started with.

---

## 1. Current state (verified 2026-11-09)

- Asset Manager: 13 Party location nodes (world + seven top-level + five sub-spaces), each with
  `NarrativeDescription`, `Prompt`, `VoyeurNarrativeDescription`, `VoyeurImagePrompt`, `PathHints`,
  `SortOrder`, `ScenarioLocationId`, plus the new Drama metadata columns. The Hallway was added as
  the seventh top-level node and the seventh scenario location on 2026-11-08.
- Active Drama setup: `DramaCatalogEntries` v15, ContentPack, seven locations (`living-room`,
  `kitchen`, `game-room`, `guest-room`, `hot-tub`, `garden`, `hallway`) with code-authored prose.
  It is retained only as the **legacy path** for sessions created before the snapshot; new sessions
  project **12** locations from the asset tree.
- The bridge now exists:
  - `LocationDefinition` carries `VoyeurDescription` and `IsDramaOnly`.
  - `DramaLocationsProjector` rebuilds asset-backed locations from `SceneAssets` at session creation.
  - `DramaSessions.ResolvedSetupJson` snapshots the resolved setup; `DramaStepCatalog` and
    `GenesisCatalogBuilder` read it.
  - `DramaCastVoyeurResolver` writes each cast member's profile-derived `Voyeur` flag into that
    snapshot.
- The RP/Studio path and the Drama prompt path now share the same voyeur source: the scenario
  character's `DefaultEncounterProfileId` profile, via
  `LocationNodePromptComposer.IsVoyeurPath` (`HiddenVoyeur` or `Voyeurism > 45`).
- `Opening.LocationId` is null because the Drama locations' legacy ids are slugs, not scenario GUIDs;
  the projected setup validates start presence and does not require an opening location.

---

## 2. Architecture

```
Scenario assets (live)
  SceneAssets location nodes
    ├─ DramaInclude / DramaLocationId / DramaPrivacy / DramaAdjacent
    ├─ NarrativeDescription ──────► LocationDefinition.Description
    └─ VoyeurNarrativeDescription ► LocationDefinition.VoyeurDescription
                    │
Active ScenarioSetup (authored base)
  cast · pairs · couples · opening · premise · tendencies
  drama-only locations (none in the Party now)
                    │
                    ├── DramaCastVoyeurResolver
                    │     Scenario character.DefaultEncounterProfileId
                    │       └─ profile.HiddenVoyeur || EncounterStats["Voyeurism"] > 45
                    │             └─ CastMember.Voyeur
                    ▼
     DramaLocationsProjector (at session creation)
                    │
                    ▼
     Session.ResolvedSetupJson (immutable snapshot)
                    │
                    ▼
     DramaStepCatalog / prompts / prologue read the snapshot
```

- The active setup remains the authored source for everything **except asset-backed locations**.
- Asset-backed locations are projected from the live asset rows every time a **new** session is
  created.
- The asset set is defined by the scenario's own location links: every node named by
  `Scenario.Locations[].LocationNodeId` and its descendants. An orphaned asset node that remains
  under the world after its scenario location was removed is **not** in the Drama set. This is what
  makes a scenario removal actually remove the place next session even though the Asset Manager row
  still exists.
- Drama-only locations (if any) live in the active setup and survive projection; they are editable
  in the existing Drama setup card. The Party has none now: the Hallway is asset-backed.
- The resolved setup is stored on the session; the engine never reads live assets during play, so
  replay and pinned-version semantics are preserved.
- Existing sessions keep their snapshot. A location edited after a session starts does not mutate
  that session.

---

## 3. Data model

### 3.1 `SceneAsset` — explicit Drama metadata

Add four nullable/defaulted columns through the repository's existing pragma-guarded `ALTER TABLE`
list:

| Column | Type | Meaning |
|---|---|---|
| `DramaInclude` | INTEGER, default 1 | Whether a scenario-linked node participates in a Drama session. World nodes are never projected; sub-spaces of a linked location default included. |
| `DramaLocationId` | TEXT, nullable | Stable Drama id used by presence, storylets and `legacyLocationId` mapping. Seeded for the current seven; new nodes get a deterministic slug if left blank. |
| `DramaPrivacy` | INTEGER, nullable | Explicit 0–100 privacy score. If null, project a documented value from `PathHints` (the operator can override). |
| `DramaAdjacentJson` | TEXT, nullable | Explicit adjacent Drama ids, JSON array. If null, derive from the parent/children tree (the engine does not consume adjacency yet). |

- `SceneAsset` model gains the fields; repository projections/mappings and the additive migration
  are updated.
- **Location Studio** gains a small "Drama" section: include toggle, location id, privacy, adjacency.
  The scenario editor's "Add Location" creates the node and can prefill identity/privacy from the
  node's path hints; the operator can adjust it.
- Membership is **scenario-linked only**: a node enters the Drama set when its id is named by
  `Scenario.Locations[].LocationNodeId`, and sub-spaces enter through their linked parent. Deleting
  the scenario location removes it from the next session even if the Asset Manager row is retained.
- Seed the current Party values so existing ids stay stable:
  - `living-room` → Living and Dining Room
  - `kitchen` → Kitchen
  - `game-room` → Game Room
  - `guest-room` → Guest Room
  - `hot-tub` → Hot Tub Deck
  - `garden` → Secluded Garden
  - `hallway` → Hallway (`SceneAsset` id `7a1f3c9e5b2d4f6081a2b3c4d5e6f708`, scenario location
    id `d2e4f6a8-1b3c-4d5e-9f70-8192a3b4c5d6`, added 2026-11-08)
- New asset locations added later are automatically included with a stable id and defaults; no code
  change and no content-pack edit is required.

### 3.2 `LocationDefinition` — voyeur and provenance

```csharp
public sealed record LocationDefinition(
    string Id,
    string Label,
    string? LegacyLocationId,
    decimal Privacy,
    IReadOnlyList<string> Adjacent,
    string Description,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? VoyeurDescription = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    bool IsDramaOnly = false);
```

- `VoyeurDescription` = node `VoyeurNarrativeDescription`.
- `IsDramaOnly` marks a base location as authored-only. The projector keeps `IsDramaOnly = true`
  entries and drops every asset-backed base entry, because asset-backed places are rebuilt from the
  live tree. The Party has no `IsDramaOnly` entry after the Hallway addition.
- Both fields are optional; old payloads parse unchanged.
- `PayloadSchemaValidator` accepts `voyeurDescription`; `DramaKindDescriptors` adds the voyeur and
  drama-only fields to the location editor.

### 3.3 Session snapshot

Add to `DramaSessionRecord` (and the `DramaSessions` table):

```text
ResolvedSetupJson TEXT NOT NULL DEFAULT ''
```

- Written at session creation by the projector.
- `DramaStepCatalog` and `GenesisCatalogBuilder` read the session snapshot instead of the active
  setup. `DramaSceneImageNarrativeContext` only reads the pinned intensity rung, so it needs no
  location change.
- Existing sessions without a snapshot keep the legacy active-setup path. New sessions always write
  one; a snapshot that is present but unreadable is a named `DRAMA-CFG-002` failure (no fallback
  that silently reads live assets).
- The snapshot is immutable; replay and pinned-version checks stay deterministic.

### 3.4 Voyeur source

`CastMember` gains a snapshotted flag:

```csharp
public sealed record CastMember(
    string AgentId,
    string DisplayName,
    string CharacterDefinitionId,
    string Role,
    CastControl Control,
    bool Principal,
    IReadOnlyList<PropositionSeed> StatedFacts,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    bool Voyeur = false);
```

It is derived at session creation from the same source the RP path uses: the scenario
character's encounter profile (`DefaultEncounterProfileId`), evaluated by
`LocationNodePromptComposer.IsVoyeurPath`:

```
profile.HiddenVoyeur || profile.EncounterStats["Voyeurism"] > 45
```

- The flag is written into the session's resolved cast snapshot, so it is deterministic for the
  session and does not depend on a generated dimension.
- A character with no `DefaultEncounterProfileId` is not a voyeur (false); this is the RP rule too.
- The Party husband (Ken) is assigned the existing **Hidden Voyeur** profile
  (`d1bdedc4-6e41-419d-8863-3b095e9a8309`, Voyeurism 100). Becky and Dean remain unassigned in this
  pass.
- The drama dimension `agent.disposition.voyeurism` may still be generated by genesis, but it is not
  the gate. The `sexself.voyeur` content addition was reverted because the husband personality
  presets already declare that dimension; it caused `GEN-007`.
- **Amendment history (2026-11-09):** the first bridge draft gated the prompt on
  `agent.disposition.voyeurism > 45`. That was rejected as the wrong source: the product rule is the
  character's encounter profile. The dimension and its presets remain ordinary genesis state only.

---

## 4. Projection algorithm

Runs at **new session creation**, before the session row/settings are written.

### 4.1 Inputs

- The scenario's **active** `ScenarioSetup` (cast, pairs, couples, tendencies, opening, premise,
  drama-only locations).
- The scenario's live asset location nodes **linked by the scenario**: every node named by
  `Scenario.Locations[].LocationNodeId`, plus all descendants of those nodes. Nodes under the world
  that no scenario location links are not part of the Drama set.

### 4.2 Build the asset-backed list

For each linked node where `Type=Location`, `DramaInclude != 0`, and the node is not the world:

- `Id`: `DramaLocationId`; if blank, a deterministic slug from `Name` (collision is a named
  `DRAMA-CFG-002` failure, never a suffix).
- `Label`: node `Name` (blank is a named failure).
- `LegacyLocationId`: node `ScenarioLocationId` (null for sub-spaces).
- `Privacy`: `DramaPrivacy` if set; otherwise the documented `PathHints` mapping (see 4.4).
- `Adjacent`: parsed `DramaAdjacentJson` if set; otherwise parent/children derived, with an empty
  list allowed (the engine does not use it yet).
- `Description`: `NarrativeDescription` (blank is a named failure; Drama cannot render a place with
  no prose).
- `VoyeurDescription`: `VoyeurNarrativeDescription` (null allowed).

### 4.3 Merge with the active base

- Start with the projected asset locations. The active base's asset-backed locations are dropped and
  rebuilt from the live tree, so a removed or renamed location is reflected next session.
- For each base location with `IsDramaOnly = true`: keep it unchanged.
- Preserve existing Drama ids for existing places; new places get their asset-derived id.
- A base location that is neither projected nor marked `IsDramaOnly` is simply absent from the
  resolved setup; its prose was the old authored copy and is no longer authoritative.

### 4.4 Defaults when explicit metadata is absent

These are documented projection rules, not hidden fallbacks:

| Signal | Default |
|---|---|
| `DramaPrivacy` null | `FullySecludedPrivate` → 90; `SafeSecure` → 75; `CloseQuarters` → 65; `AudibleNeighbours` → 50; `OpenSightline` → 35; `PublicRisk` → 25; base 50; clamp 0–100. |
| `DramaAdjacentJson` null | parent + children (mutual), else empty. |
| `DramaLocationId` blank | slug of the node name; collision → named failure. |

The operator can set any of these explicitly in Location Studio; the defaults make a newly added
location usable immediately without a code change.

### 4.5 Validation

- Every `StartPresence.LocationId` must exist in the resolved list. A removed location that still
  has a presence row fails at session creation, naming the agent and location; the operator updates
  the Drama setup's start presence.
- `Opening.LocationId` (if set) must map through the resolved `LegacyLocationId` values. If not, the
  named prologue error stands; no guess.
- Every asset-backed location must have non-blank prose.
- More than one active base setup remains an error; the projector does not create setup versions.

### 4.6 Snapshot

- Serialize the resolved `ScenarioSetup` to `ResolvedSetupJson` and write it with the session header.
- The pinned catalog still records the base setup version for everything else; the snapshot is the
  authoritative location payload for this session.
- A location edit after the session starts only affects the **next** session.

---

## 5. Voyeur prompt behaviour

`DramaPromptBuilder.LocationBody` is per-actor. The location section starts with the stable id and
the human label (`Location: trailer-home`, `Place: Husband and Wife Trailer`), then the place prose,
then the other destinations. The close prompt's `## PLACE` section carries the id, label and
description. The workspace shows the same labels from the committed state. After the place description:

```csharp
var voyeur = view.Setup.Cast
    .FirstOrDefault(member => member.AgentId == view.AgentId)
    ?.Voyeur == true;

if (voyeur && here?.VoyeurDescription is { Length: > 0 } hidden)
{
    body.AppendLine();
    body.Append("Your hidden vantage: ").AppendLine(hidden);
}
```

- Only the voyeur character's own prompt receives it; other characters' prompts and the public
  scene prompt (`DramaScenePromptBuilder`) do not.
- **Current location only (settled).** The voyeur text appears for the place the character is in.
  If the character is elsewhere, the prompt’s “You could go to …” list still offers the place, and
  the text appears once they are there. All-vantage listing is explicitly out of scope.

Section budget: `location` is 2000 characters; the tight place prose (~300) plus voyeur prose
(~350) fits. A test asserts the composed section stays within budget.

---

## 6. Generation and migration

This is **not** a content-pack regeneration per location edit. It is a one-time schema/code
migration plus live projection.

1. Add the four `SceneAssets` columns and the session snapshot column via pragma-guarded additive
   migrations.
2. Seed the current Party drama ids/privacy on the asset rows and add the Hallway asset/scenario
   location (done 2026-11-08). The active v15 setup is left in place for legacy sessions; new
   sessions snapshot the projected setup.
3. Assign Ken `DefaultEncounterProfileId` = Hidden Voyeur
   (`d1bdedc4-6e41-419d-8863-3b095e9a8309`, Voyeurism 100) in the Party scenario payload. Both the RP
   path and the Drama resolver read this profile.
4. Existing sessions without a snapshot keep the legacy active-setup path; they are not rewritten.
   New sessions always write `ResolvedSetupJson`.
5. Deploy the projector, cast-profile resolver and prompt changes.
6. Create a new Party Drama session: it projects the 12 non-world asset location nodes, snapshots
   them, and passes the prologue/start validation.
7. Add a location in the Scenario Editor/Location Studio, edit its prose, remove another, create a
   new Drama session: the new session reflects the change; the previous session's snapshot is
   untouched.

No `drama-seed` loop is required for asset edits, and no per-location code entry is required.

---

## 7. Tests

| Area | Test |
|---|---|
| Asset metadata | Repository round-trips the four new columns; additive migration reaches an existing DB. |
| Projection | Added asset appears; removed asset disappears; edited name/prose/voyeur updates; explicit privacy/adjacency wins; defaults apply when absent; slug collision fails. |
| Projection | Start presence/opening referencing a removed location fails with a named error at session creation. |
| Projection | A drama-only base location (`IsDramaOnly`) survives an asset-only projection and is never dropped; the Party Hallway is asset-backed and updates from its asset. |
| Snapshot | New session stores `ResolvedSetupJson`; step catalog/prompt/prologue read it; editing an asset after creation does not change the session. |
| Migration | New sessions store the snapshot; an existing session without one keeps the legacy active-setup path; a present-but-unreadable snapshot is a named failure. |
| Voyeur | The cast flag resolved from the encounter profile appends the current location's voyeur text in that actor's prompt only; a non-voyeur and the public scene prompt do not. Profile Voyeurism 45 is not above the threshold; 100 is. |
| Voyeur | A character with no `DefaultEncounterProfileId` is not a voyeur; an explicit `HiddenVoyeur` profile flag is also a source. |
| Editor | Location Studio shows/round-trips the Drama fields; Drama card still edits drama-only locations. |
| Live | Party session with the new snapshot reaches the prologue and first step with no `DRAMA-CFG-002`. |

---

## 8. Acceptance criteria

1. Adding, renaming, editing prose/voyeur, or removing a Party asset location is reflected in the
   **next** Drama session without a code change or content-pack edit.
2. Existing Drama sessions continue to use their snapshot and are unaffected by later edits.
3. The Party session contains the 12 non-world asset-backed locations, including the new Hallway;
   no world node is projected and no drama-only entry is required for the Party.
4. Asset descriptions and voyeur descriptions are byte-for-byte the ones authored in Location
   Studio; no duplicate copies are maintained in `ScenarioConversionSpecs`.
5. A character whose encounter profile is on the voyeur path gets the hidden-vantage text in its own
   prompt; other characters and the public scene prompt do not.
6. RP/Studio behaviour is unchanged **except** for the intended profile wiring: The Party's Ken now
   points at the Hidden Voyeur encounter profile, so the RP voyeur text can fire for him. No other
   character's profile or RP location text changes.
7. `DRAMA-CFG-002` errors name the exact missing/removed location, agent or opening; no silent
   substitution.

---

## 9. Settled decisions (2026-11-08)

| # | Decision |
|---|---|
| D1 | **Drama metadata lives on the `SceneAsset` rows** (`DramaInclude`, `DramaLocationId`, `DramaPrivacy`, `DramaAdjacentJson`), edited in Location Studio. No separate overlay table, no per-location code entry. |
| D2 | **Voyeur path is the scenario character's encounter profile** (`HiddenVoyeur` or `Voyeurism > 45`), resolved once at session creation and snapshotted on the cast. No generated-dimension gate and no hard-coded flag. Ken uses the existing Hidden Voyeur profile (Voyeurism 100). |
| D3 | **Voyeur text is current-location only.** The voyeur's prompt carries the place they are in; all-vantage listing is out of scope. |
| D4 | **Drama-only places remain supported, but the Hallway is now a real location.** The Hallway was added to `SceneAssets` and the scenario's `Locations` on 2026-11-08; it is projected like the other asset-backed places. Runtime-invented location ids remain out of scope. |
| D5 | **Privacy defaults to the documented `PathHints` mapping** when `DramaPrivacy` is null; the operator may override it. |
| D6 | **A removed location with a start presence fails session creation** with a named diagnostic; no silent replacement. |
| D7 | **Every scenario projects from its linked Asset Manager locations.** No per-scenario opt-in and no second authored location list after migration. Campground is migrated; Party was the first proof. |
| D8 | **Existing Drama ids are preserved** (`living-room`, `kitchen`, `game-room`, `guest-room`, `hot-tub`, `garden`, `hallway`). New asset locations get explicit ids or a deterministic name slug. |
| D9 | **No content-pack regeneration per location edit.** Only the one-time schema migration and the per-session snapshot are written; the active setup stays as the legacy fallback for pre-existing sessions. |

---

## 10. Implementation phases

### Phase 0 — Verify and snapshot (no code)

- Re-read the current `SceneAssets` Party rows (13 nodes including the new Hallway) and active Drama
  setup; record the seven asset-backed ids. There is no Party drama-only location after the Hallway
  addition.
- Confirm the `SceneAssets` additive-column mechanism and the `DramaSessions` schema.
- Back up the dev DB before schema/data work.

### Phase 1 — Asset Drama metadata

- Add the four columns to `SceneAssets` through the existing pragma-guarded `ALTER TABLE` list;
  update the model, repository projections/mappings, and tests.
- Add the **Location Studio Drama section**: include toggle, stable Drama id, privacy, adjacency.
- Seed the Party rows:
  - `living-room`, `kitchen`, `game-room`, `guest-room`, `hot-tub`, `garden`, `hallway` with their
    current Drama ids and privacy values (Hallway privacy 10);
  - `den`, `bunkies`, `bunkie-one/two/three` with their ids and explicit privacy;
  - `DramaInclude = 1` on all non-world Party nodes.
- Add defaulting rules in one place (`DramaLocationMetadata` helper): id slug, privacy from path
  hints, adjacency from the parent/children tree; collisions fail.

### Phase 2 — Session projection and snapshot

- Add `ResolvedSetupJson` to `DramaSessions` (additive column) and `DramaSessionRecord`.
- Add `DramaLocationsProjector` (Web/Application/RolePlay/Drama): loads the active setup, the
  scenario-linked asset set, merges with drama-only base entries, validates, and returns the
  resolved `ScenarioSetup`.
- Wire it into `DramaSessionCreation.CreateAsync` before the session row is written; persist the
  snapshot.
- Make `DramaStepCatalog` and `GenesisCatalogBuilder` read the snapshot when present; sessions
  without one keep the legacy active-setup path. No runtime fallback to live assets.
- Add `IsDramaOnly` to `LocationDefinition` so a base location can be preserved as authored-only.
  The Party's existing base locations are asset-backed and are dropped by the projection; no v16
  base update is needed. The active v15 setup remains the legacy-session payload.
- The projector drops every asset-backed base entry and rebuilds from the scenario-linked tree; an
  asset-backed location that is removed or no longer linked disappears from the next session.

### Phase 3 — Voyeur

- Add `VoyeurDescription` to `LocationDefinition`; validator and location editor field.
- Add `DramaCastVoyeurResolver`: resolve each cast member's scenario character
  `DefaultEncounterProfileId` through `ICharacterProfileService`, evaluate
  `LocationNodePromptComposer.IsVoyeurPath`, and write the boolean onto the resolved cast.
- `DramaSessionOptions` applies the resolver before snapshotting. `DramaPromptBuilder.LocationBody`
  appends the current location's voyeur text only for a cast member whose flag is true.
- Assign the existing Hidden Voyeur profile to Ken in the Party scenario payload. Do not add a
  second `disposition.voyeurism` source to `char.party-husband`; a `sexself.voyeur` addition was
  tried and reverted because it caused `GEN-007` on Create.
- Add prompt/resolver tests: profile-driven voyeur gets text, non-voyeur does not, no profile does
  not, public scene prompt does not, section budget holds.

### Phase 4 — End-to-end validation (Party and Campground)

- Create a new Party Drama session; confirm the resolved setup has the 12 non-world asset-backed
  locations (including Hallway), the start presence validates, and the prologue opens in the Guest
  Room.
- Create a new Campground Drama session; confirm it has **21** asset-backed locations (9 top-level +
  12 descendants), all top-level start-presence ids resolve, and no duplicate location id.
- Confirm Ken's snapshotted `CastMember.Voyeur` is true from the Hidden Voyeur profile, and the
  Guest Room prompt includes the hidden vantage.
- Add a location, edit its prose/voyeur, remove another, create a new session: the new session
  reflects it; the prior session's snapshot is unchanged.
- Confirm no `DRAMA-CFG-002` and no duplicate active setup issues.
- Run the RolePlay/Drama test suites; confirm existing sessions' snapshots and the RP payload are
  unchanged.

### Phase 5 — Documentation and follow-up

- Update the B-170 data model/editor docs with the four asset columns, `voyeurDescription`,
  `isDramaOnly`, and the session snapshot.
- Campground migration is part of this pass (assets seeded, 21 projected); no separate follow-up.

---

## 11. Risks / controls

- **Snapshot column:** existing sessions without a snapshot keep the legacy active-setup path; new
  sessions always write one. An unreadable snapshot is a named failure.
- **Prompt budget:** location section is 2000; place + voyeur text is ~650. Test the composed
  section.
- **Privacy defaults:** the path-hint mapping is documented and tested; explicit values always win.
- **Asset deletion:** a scenario-linked node removed from the asset table drops from the next
  session; a still-running session keeps its snapshot.
- **Start presence drift:** removing a location with a presence row fails at creation; this is
  intentional and names the exact row.
- **Drama-only base:** supported for future places; the Party has none because the Hallway is now
  asset-backed. A drama-only entry keeps its authored prose if one is added later.

---

## 12. Implementation record (2026-11-08)

Implemented in this pass:

- `SceneAssets`: `DramaInclude`, `DramaLocationId`, `DramaPrivacy`, `DramaAdjacentJson` columns,
  repository round-trip, additive migration, and the Location Studio Drama section.
- Party seed: all 12 non-world asset locations carry a drama id, privacy and adjacency; the world
  has `DramaInclude = 0`. The Hallway was added as asset `7a1f3c9e5b2d4f6081a2b3c4d5e6f708` and
  scenario location `d2e4f6a8-1b3c-4d5e-9f70-8192a3b4c5d6`.
- `DramaLocationsProjector` projects the scenario-linked asset nodes + descendants, merges authored
  `IsDramaOnly` base locations, validates start presence/opening, and refuses missing prose / duplicate
  ids / id collisions by name.
- `DramaSessions.ResolvedSetupJson` + repository/session-store support; `DramaStepCatalog` and
  `GenesisCatalogBuilder` read the snapshot. New sessions always snapshot; pre-existing sessions keep
  the legacy active-setup path.
- `LocationDefinition.VoyeurDescription` and `IsDramaOnly`; schema validator and Drama editor fields.
- `DramaPromptBuilder.LocationBody` prints `Location: <id>` and `Place: <label>` before the place
  prose; the close prompt's `## PLACE` carries the id, label and description. The workspace shows
  `Place:`/`Places:` and a "Where everyone is" table from the committed state.
- `DramaCastVoyeurResolver` resolves each cast member's scenario character profile through
  `ICharacterProfileService` and `LocationNodePromptComposer.IsVoyeurPath`; the boolean is written onto
  the resolved cast snapshot. `DramaPromptBuilder.LocationBody` appends the current location's
  hidden-vantage text only for a voyeur cast member. The public scene prompt is unchanged.
- Ken is assigned the existing Hidden Voyeur profile (`d1bdedc4-6e41-419d-8863-3b095e9a8309`,
  Voyeurism 100). The `sexself.voyeur` content addition was tried, caused `GEN-007` because the
  husband personality presets already declare that dimension, and was reverted. The drama dimension
  remains ordinary generated state; it is not the voyeur gate.
- `DramaSessionOptions` applies the cast-profile voyeur resolver, then **always** projects the
  scenario's linked asset locations. The per-scenario `DramaLocationsFromAssets` opt-in was removed;
  Campground is migrated. New sessions snapshot their resolved setup; running sessions are untouched.
- Campground assets now carry explicit Drama ids for all 21 linked nodes: the 9 top-level ids match
  the base setup (`trailer-home`, `trailer-other`, `bathhouse`, `showers`, `beach`, `shed`,
  `fire-pit`, `activity-area`, `hiking-shelter`), and the 12 descendants use path-scoped ids
  (`trailer-home-bedroom`, `trailer-other-bathroom`, `showers-sink-room`, etc.). Top-level privacy and
  adjacency are copied from the base setup; descendants derive privacy from `PathHints`.
- The Party scenario payload assigns Ken `DefaultEncounterProfileId` =
  `d1bdedc4-6e41-419d-8863-3b095e9a8309` (Hidden Voyeur, Voyeurism 100). Becky and Dean remain
  unassigned.
- Content pack version bumped to `1.2.2`; `drama-seed` upgraded exactly one entry
  (`char.party-husband`, active v4) and left the other 423 unchanged. Existing sessions pinned to the
  previous character-definition version were re-pinned to the new active version so they continue to
  open. The reverted v4 definition has no duplicate voyeur dimension source.

Verification run:

- Drama suite: **973/975**; the two failures are the content pacing/variety acceptance tests
  (`PacingAcceptanceTests`, `SelectionVarietyTests`), which measure ladder/storylet balance and do not
  exercise the voyeur resolver or prompt gate.
- Projector tests: **8/8** (linked membership, orphan exclusion, voyeur/prose, privacy defaults,
  drama-only retention, start-presence, blank-prose and empty-scenario failures).
- Drama prompt voyeur tests: **19/19** (profile flag on/off, public prompt, budget) and the workspace
  location display contract: **6/6**.
- `DramaCastVoyeurResolver` tests: **3/3** (profile Voyeurism source, missing profile / strict 45
  threshold, explicit HiddenVoyeur flag).
- Pack/seed/pack-validity/editor/list tests: **27/27**.
- B168 location persistence (including the new Drama columns): **4/4**.
- Real-data projection checks against the dev database:
  - Party: 7 scenario links, 7 authored base locations, **12 projected locations**; start presence
    validates.
  - Campground: 9 scenario links, **21 projected locations** (9 top-level + 12 descendants); every
    start-presence id resolves; no duplicate id.
  - Both have asset prose and voyeur text; labels render in the workspace and prompts.
- Scenario/asset/location tests: **323/323**.
- No-fallback guard: **4/4**. Studio location-stage contracts: **37/37**.

Known boundaries: every scenario with linked locations projects them; there is no
`DramaLocationsFromAssets` flag. A scenario with no locations (Forbidden Renovation has no Drama
setup/locations) has nothing to play. The live app needs a rebuild/restart to load the new code and
the additive schema changes on first start (the dev DB has already been migrated). Existing sessions
without a snapshot keep their legacy setup; a **new** session is required to pick up the asset
locations and the profile-derived voyeur flag. The old Campground session referenced here
(`d6cbaa86…`) therefore still has its 9-location legacy snapshot. Becky and Dean have no encounter
profile in this pass.



---

## 13. Operator ruling B (2026-11-30): the Asset Manager is the single author of a Drama place

D-134 measured the split authority this plan built (asset prose/privacy/adjacency vs authored setup affordances/owner
role, with nothing reconciling them) and the operator ruled the asset row is the single author. What changed on top of
the section 1 implementation:

- **The asset row carries the six affordances and the owner role** (`SceneAssets.DramaSurfacesJson`,
  `DramaUndressLimit`, `DramaFacilitiesJson`, `DramaSound`, `DramaWalkIn`, `DramaOpportunity`, `DramaOwnerRole`).
  Location Studio's Drama card edits all of them. The projection reads them with fail-fast named errors
  (`DRAMA-CFG-002` naming the asset node), sharing the pack validator's one affordance rule set
  (`PayloadSchemaValidator.ValidatePlaceAffordanceSet`). Sub-rooms (descendants of a linked node) project exactly like
  directly linked places - the S2-19 authored-place gate is gone, so authoring a place once in Location Studio is the
  only step (the editing workflow in section 1 is true again, verbatim).
- **D-239 (2026-12-08): the room graph rides on the same row.** `SceneAssets.DramaCoverJson`,
  `DramaVantagesJson`, `DramaSightlinesJson` (cover zones, vantages, sightlines; all three or none) are projected into
  `LocationDefinition.CoverZones`/`Vantages`/`Sightlines` by the same projection and validated by the shared
  `PayloadSchemaValidator.ValidateRoomGraph`. The Party's 12 assets are authored in
  `content/drama/room-graph/party.json` and applied by `dotnet run --project DreamGenClone.DbQuery -- drama-room-graph`
  (idempotent, backup first); the per-room pack is `COVER-SIGHTLINE-PARTY-DESIGN.md`.
- **D-263 (2026-12-08): the encounter risk rides on the same row.** `SceneAssets.DramaEncounterRisk` (0..100) +
  `DramaRiskNote` are projected into `LocationDefinition.EncounterRisk`/`RiskNote` and REQUIRED for a private-enough place
  (privacy >= 67; a missing one is a named `DRAMA-CFG-002`). The private relocation ranks by `privacy - effectiveRisk`
  (husband distance, traffic, discretion, quiet house, the pair's tolerance), not by the old owner bonus. The data is in
  `content/drama/location-risk/party.json` and `campground.json`, applied by `drama-encounter-risk`.
- **The pack's locations[] is drama-only only.** The Party and the Campground author no drama-only places, so both
  ScenarioSetup payloads carry `"locations": []`. The arena and start-presence place checks moved to the projection
  (V-013's place half, `BuildActivities`' check, `BuildPresence`'s membership), which is the only code that sees the
  asset tree.
- **The one-time data migration** (`dotnet run --project DreamGenClone.DbQuery -- drama-location-affordances`,
  idempotent, takes an online backup first): the 18 linked rows got their values from the last pack that authored
  them; the 15 un-authored sub-rooms inherited their nearest complete ancestor. The projection itself never defaults.
- **The editing workflow for a place is unchanged from section 1** - edit the asset, the next new session uses it -
  with one addition: a NEW place or sub-room needs its affordances authored on the row (Location Studio), or the next
  session creation fails by name telling the operator exactly which row is incomplete. That failure is the design, not
  an error.
- **The manifest tool**: the pack directory is the union of converter output and 55 authored entries the converters
  never emit; the manifest is now rebuilt from the directory by
  `dotnet run --project DreamGenClone.SessionHarness -- pack-manifest --dir content/drama --version <v>` (reads and
  validates every entry, the converter's own count/hash recipe) - pack manifests are never hand-maintained again.
  Pack at this ruling: `drama-core@1.9.0`.

Follow-up in flight at the time of writing: the content-test suite's migration to the projected-setup pattern (the
tests read runnable setups; under B they must run the projection the app runs - `DramaPartyAssets` in the test project
carries both scenarios' trees). The full record: DRAMA-BACKLOG D-134 (Update 2026-11-30).