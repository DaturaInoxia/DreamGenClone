# B-168 — First-class Location Entity

**State:** `implemented` (code shipped; header synced 2026-10-31 — backlog row B-168 added the same day, it had been missing from `specs/Planning/backlog.md`)
**Created:** 2026-10-28
**Scope:** large · **Priority:** high (next after B-148)
**Supersedes the profile-template location model** (`TemplateType.Location`) and the "spots are named
images, never a third level" rule from B-148 D7.

**Deliverables:** `README.md` (this plan) · `spec.md` (requirements) · `data-model.md` · `ui-contract.md`
· `tasks.md`.

---

## 0. One-paragraph summary

Locations stop being profile templates and stop being inline scenario text. A location becomes a
**first-class node in a tree**, where every node carries the three things its consumers need:

- a **narrative description** (what the RP Session injects),
- an **image prompt** (the Krea-compatible rendering brief, aligned with the narrative),
- **named images** (the Studio/Qwen reference images, several angles/viewports).

Nodes nest to arbitrary depth (`world → location → room → …`). The **world node is the ambient
environment** — its "grass and trees" text and image prompt are always injected alongside any
descendant's own, without merging or chain-walking. A location optionally carries a
single, named **VoyeurVariant** (separate text + prompt + images from the hidden vantage, available
only to voyeur-path characters) and a **fixed seed list of path hints** (voyeur, exhibitionism,
secluded-private, safe-secure, …) that the RP engine uses to *choose* locations. Scenarios reference
locations by id with an optional per-scenario narrative override. **No existing RP-session data is
migrated** — only new sessions started after the scenario is updated use the new shape.

---

## 1. Why this exists

Today "location" is three disconnected records (verified against the live dev DB and the code):

| Record | Where | Shape |
|---|---|---|
| Profile template | `Templates` table, `TemplateType.Location` | `Name` + free-text `Content` only |
| Scenario location | `Scenario.Locations` (payload JSON) | `{ Id, Name, Description, TemplateId }` — an inline copy |
| Scene asset container | `SceneAssets` (`Type=Location`) + `SceneAssetImages.DisplayName` | name, hierarchy, scenario mapping, images |

The fracture measured against the real `Campground Intimacy` data:

- **Husband and Wife Trailer** (`b01a1814…`): its 6 approved images are **all exterior**; the interior
  (living room / kitchen / bathroom / bedroom) exists **only as prose** — one blob that also contains
  the shared outside and the voyeur sightlines.
- **Maintenance Shed** (`6dd275ca…`): ~15 approved images spanning outside *and* inside, but its
  container `Prompt` is **empty** (no text) and it is not parented/mapped to any scenario.
- **Hiking Trails — Secluded Rest Shelter**: the voyeur vantage ("the game-trail gap into the back
  wall") is the *last paragraph of the single description*, so the RP injects it unconditionally.
- **Private Enclosed Showers — Under Construction**: the voyeur vantage (the tarp alcove) and the
  exhibitionism hint ("the latch does not catch, the door drifts open") are welded into the appearance
  text rather than being separate, conditional facts.

The narrative text, the image prompt, and the images are never aligned, and nothing separates "the
place" from "the hidden view of the place" from "what this place makes possible."

---

## 2. Settled decisions (operator-confirmed)

| # | Decision |
|---|---|
| D1 | A location is a **first-class node**, owned by its own structure, not a profile template and not inline scenario text. |
| D2 | **Sub-spaces are nodes, not images.** The B-148 D7 "no third level" rule is rescinded. The tree nests to arbitrary depth (to a sensible degree). |
| D3 | The tree is **uniform** — one node type, distinguished only by `LocationNodeKind` (`World` / `Location` / `SubSpace`) and `ParentId`. A simple spot (the clothesline) stays a named image; a complex interior (a room) becomes a node. |
| D4 | Every node carries the same three consumers: `NarrativeDescription`, `ImagePrompt`, `Views[]`. |
| D5 | **One shared outside text.** The `World` node holds the shared environment (vegetation, terrain, light); child nodes do not re-describe it. |
| D6 | `VoyeurVariant` is a **single, named** sub-record on a node (not a general "alternate vantage" list). It is gated to voyeur-path characters. |
| D7 | **Path hints are part of the location** and are a **fixed seed list** (not operator-extendable). They help the RP engine choose/steer locations. |
| D8 | Scenarios **reference** locations by id with an optional per-scenario `NarrativeOverride`; they no longer embed the canonical text. |
| D9 | **No existing RP-session data migration.** Only the scenario payload needs backward-compatible read. |
| D10 | **The world is the ambient environment.** The world node's text and prompt are always injected as a *separate* element beside any node's own; each location/sub-space node is self-contained and never concatenates with its parent. |
| D11 | **Voyeur trigger (per-character).** A character is on the voyeur path when its `CharacterProfile.HiddenVoyeur` is set, OR its `EncounterStats["Voyeurism"]` is `> 45`. That character's **own** RP prompt additionally receives the current location's hidden-voyeur texts. **Drama amendment (2026-11-09):** the Drama prompt uses the same profile rule; `DramaCastVoyeurResolver` resolves it once at session creation and snapshots `CastMember.Voyeur` in `ResolvedSetupJson`. It is not gated by the generated Drama dimension `agent.disposition.voyeurism`. |

---

## 3. Data model

### 3.1 The node (reuses `SceneAsset`)

The existing `SceneAsset` container is the canonical record — images, approval, hierarchy and scenario
mapping already live there. It gains five **nullable, location-only** columns (the same pattern as the
already-added `ParentAssetId` / `ScenarioLocationId` / `ScenarioId`). **None of them is JSON** — every
field is typed, and the app UI edits typed fields, never a blob:

| Column | Type | Meaning |
|---|---|---|
| `LocationNodeKind` | TEXT NULL | `World` \| `Location` \| `SubSpace`. NULL on non-location assets. |
| `NarrativeDescription` | TEXT NULL | The RP text — "what the place is", normal vantage. |
| `PathHints` | INTEGER NULL | Bitmask of `LocationPathHint` flags (the fixed seed list). |
| `VoyeurNarrativeDescription` | TEXT NULL | The hidden-vantage RP text. |
| `VoyeurImagePrompt` | TEXT NULL | The hidden-vantage Krea brief. |

**Drama bridge amendment (2026-11-09):** the Drama location bridge adds four more location-only
columns. These are Drama metadata, not B-168 narrative fields:

| Column | Type | Meaning |
|---|---|---|
| `DramaInclude` | INTEGER NOT NULL DEFAULT 1 | Whether the new-session projector includes this node. |
| `DramaLocationId` | TEXT NULL | Stable Drama location id; blank derives a slug from the name. |
| `DramaPrivacy` | INTEGER NULL | 0–100 Drama privacy; blank derives from `PathHints`. |
| `DramaAdjacentJson` | TEXT NULL | Explicit adjacent Drama location ids; blank derives parent/children. |

`DramaAdjacentJson` is the one list-valued bridge field and is stored as JSON; the B-168 narrative
fields above remain typed, non-JSON columns. See
`../B-170-rp-engine-holistic-analysis/DRAMA-LOCATION-BRIDGE-PLAN.md`.

`Prompt` (existing) is **reinterpreted as the `ImagePrompt`** — the Krea-compatible rendering brief. No
column rename (additive-only rule); its semantics are documented and the migration seeds `Prompt` into
the field's meaning below.

> The Krea brief and the RP narrative are **aligned but different registers**: the narrative says "what
> the place is, what is heard, what it feels like"; the prompt says "what a camera standing there sees".
> They are two fields precisely so one is never pressed into the other's job.

### 3.2 The tree (hierarchy)

```
Camp Ground                          (World,     parent = null)
├── Husband and Wife Trailer         (Location,  parent = Camp Ground)
│     ├── Living Room                (SubSpace,  parent = Trailer)
│     ├── Kitchen / Dining           (SubSpace)
│     ├── Bathroom                   (SubSpace)
│     └── Bedroom                    (SubSpace)
├── The Other Man's Trailer          (Location)
├── Maintenance Shed                 (Location)   ← exterior images on the node itself
│     └── Interior                   (SubSpace)   ← indoor images
└── Private Enclosed Showers         (Location)
```

- `ParentId` is the existing `SceneAsset.ParentAssetId`. No new FK.
- A spot (clothesline) is a **named image** on the node (`SceneAssetImages.DisplayName`), not a node.
- A room is a **node** because it needs its own text + multiple angles.

### 3.3 Views, and the voyeur text (no image tagging)

The voyeur feature is **RP text only**: `VoyeurNarrativeDescription` and `VoyeurImagePrompt` are two text
fields on the node. Images are NOT tagged or segregated — every accepted image of the node is an ordinary
image, offered by the normal reference picker under the same approve-and-name gate. There is no
`IsVoyeurView` column, no second image pool, and no change to the picker.

- The voyeur *prompt* is still available to the RP pipeline (and to Krea when the operator chooses it), but
  it does not affect which images exist or which the Studio offers.

### 3.4 Path hints (fixed seed list)

```csharp
public enum LocationPathHint
{
    VoyeurOpportunity = 1,        // a hidden vantage exists here
    ExhibitionistOpportunity = 2, // exposure is structurally likely (latch fails, door slides open)
    FullySecludedPrivate = 3,     // no sightlines or earshot in
    SafeSecure = 4,               // low risk, private, controlled
    PublicRisk = 5,               // high chance of being seen/heard
    CloseQuarters = 6,            // tight space, forced proximity
    OpenSightline = 7,            // two spaces see each other directly (trailer ↔ trailer)
    AudibleNeighbours = 8         // sound carries between spaces ("everything within earshot")
}
```

- Stored as a **bitmask integer** (`[Flags] LocationPathHint`), the same pattern as
  `SceneAssetApprovedUseScope`. Fixed seed — no UI to add/remove entries (D7).
- The RP engine **reads** these to pick/steer locations; storage and consumption are separate concerns.

### 3.5 The world is the ambient environment (D10)

One rule, and it is the same split the beat pipeline already makes (`location` vs `environment`):

- **The world node is the environment.** Its `NarrativeDescription` and `Prompt` are always injected as a
  *separate* element beside any node's own text — in RP as the ambient world context, in image prompts as
  the environment clause. This is where "grass and trees" lives, once.
- **Each location / sub-space node is self-contained.** Its text describes its own structure and
  placement and does not re-describe the environment, nor concatenate with its parent location.

There is no chain-walking, no ordering, no de-duplication and no override logic: read the world once,
read the node once, emit both as two elements. A node that departs from the world (an underground room,
a windowless interior) simply says so in its own text; the world element remains the surrounding area and
never gets merged into the node's prose.

---

## 4. Scenario incorporation (reference, not embed)

Today `Scenario.Locations` is `List<Location>` with `{ Id, Name, Description, TemplateId }` and the
scenario *owns* the text. That flips:

```
Scenario.Locations[]  =  { Id, Name, LocationNodeId, NarrativeOverride? }
                                    │
                                    └──► the location node (canonical text + prompt + views + sub-spaces + hints)
```

- `Id` / `Name` stay — `SceneMomentLocationResolver` prefix-matches on `Name`, and the moment→location
  link keyed on `Id` is unchanged.
- `LocationNodeId` points at the location node (`SceneAsset.Id`).
- `NarrativeOverride` (optional) is per-scenario text; empty = use the node's `NarrativeDescription`.
- `Setting.WorldLocation` already carries `AssetContainerId` (B-148) and now simply references the
  `World` node that owns the shared outside text.

**Files touched:**

| File | Change |
|---|---|
| `DreamGenClone.Web/Domain/Scenarios/Location.cs` | gains `LocationNodeId` + `NarrativeOverride`; `Description`/`TemplateId` become legacy setters that map the old shape on read. |
| `DreamGenClone.Web/Domain/Scenarios/Setting.cs` | `WorldLocation` references the world node (unchanged shape; doc updated). |
| `DreamGenClone.Web/Application/Scenarios/ScenarioLocationContainerService.cs` | `EnsureContainersAsync` becomes *link-or-create-empty*: an old scenario creates a node from inline `Description`; a new one links `LocationNodeId` to an existing node. |
| `DreamGenClone.Web/Components/Pages/ScenarioEditor.razor` | Locations section swaps free-text for "pick from location library" + an override textarea; World section gains the same picker. |

---

## 5. RP consumption

Three consumers, three reads (D4), plus two new gated reads:

| Consumer | Reads | Gating |
|---|---|---|
| RP narrative | the world node's `NarrativeDescription` (ambient) **+** the current node's `NarrativeDescription` | always (world is a separate, always-on element) |
| Krea (Studio) | the world node's `Prompt` (environment) **+** the current node's `Prompt` | always, compiled per-model by the existing `Krea2SceneImagePromptCompiler` |
| Studio/Qwen reference | `Views[]` (every accepted image) | always, via the existing Location slot |
| **Voyeur path** | `VoyeurNarrativeDescription` + `VoyeurImagePrompt` | injected into a voyeur-path character's **own** prompt (per-character, D11); Drama uses the same profile-derived flag from the snapshot |
| **Location selection** | `PathHints` (bitmask) | consulted by the RP selection/steering step |

- **Voyeur gating** is **per-character** (D11): the voyeur text is injected into the voyeur character's
  own prompt — never the ambient/session description — which is exactly the "included when it does not
  make sense" defect this removes.
- **Drama amendment (2026-11-09):** the Drama prompt follows the same profile rule. The session's
  resolved cast carries `Voyeur` from `DramaCastVoyeurResolver`; `DramaPromptBuilder` uses that flag.
  The generated `agent.disposition.voyeurism` dimension is not the gate.
- **Path hints** feed a location *selection/steering* step that does not exist yet; this item specifies
  the storage and the taxonomy, and the selection consumer is wired as a follow-on to the theme/phase
  machinery that already tracks "voyeurism" (`ThemeCatalogService`, `HusbandAwarenessProfile`).

---

## 6. UI (largely reuse, three new panels)

| Surface | Status |
|---|---|
| `LocationStudio.razor` + `AssetStudioView` | **Extend** — gains Narrative-description, Image-prompt, sub-space tree, path-hints multi-select, and a Voyeur-view tab. |
| `AssetStudio.razor` / `SceneAssetTreeService` | **Reuse** — tree now renders `SubSpace` nodes (already renders world→location). |
| `ScenarioEditor.razor` | **Change** — locations become library-pick + override; world becomes a picker. |
| Sub-space tree panel | **New** (add/rename/reorder child nodes). |
| Path-hints editor | **New but trivial** (chip multi-select over the fixed enum). |
| Voyeur-view tab | **New** (second narrative + prompt + image grid, gated). |

---

## 7. Migration & back-compat (no session migration)

- **Session state: untouched.** `AdaptiveScenarioState` (`CurrentSceneLocation`,
  `CharacterLocationsJson`, …) is not migrated; only new sessions use the new shape.
- **Scenario payload: backward-compatible read only.** Old `Location { Id, Name, Description, TemplateId }`
  deserializes through a legacy setter (the `LegacyScenarioStyle` pattern already in `Scenario.cs`) that
  maps `Description` onto `NarrativeOverride` (or seeds the node). Old scenarios load fine and upgrade
  the next time they are saved in the editor.
- **Schema: additive only.** Five new nullable `SceneAssets` columns + one `SceneAssetImages` column, via
  the existing pragma-guarded `ALTER TABLE` list in `SceneAssetRepository.cs`.

---

## 8. Test plan (summary)

- **Round-trip:** `LocationNodeKind`, `NarrativeDescription`, `PathHints`, `VoyeurNarrativeDescription`,
  `VoyeurImagePrompt` persist and read back.
- **Voyeur is text-only:** no image is tagged or segregated; the normal picker is unchanged.
- **Scenario link:** a scenario referencing `LocationNodeId` resolves the node and its sub-spaces; an
  old scenario (inline `Description`) still deserializes and upgrades.
- **Composition:** the RP narrative slot emits the world (ambient) + the current node's text, and
  **never** the voyeur text unless the voyeur path is active.
- **World-ambient rule:** the world's text and prompt are always emitted as a separate element for any
  node; a node's own text is never merged with its parent's.
- **Path hints:** the seed list is exhaustive and stable (no operator extension); a node's hints are the
  only source the selection step reads.

---

## 9. Relationship to neighbouring items

- **B-145** (named location references) — unchanged; supplies the image naming/approval gate.
- **B-148** (location creation from moment) — the container/hierarchy/moment-link machinery is reused;
  D7's "no third level" rule is **rescinded by this item's D2**.
- **B-139** (360° location reference) — a *candidate source* for any node's `Views[]`, unchanged.
- **Profile templates** (`TemplateType.Location`) — retired for locations; the `Templates` table is left
  in place (dead, harmless), exactly as B-148 retired the bootstrap location tables.

---

## 10. Implementation record (2026-10-28)

**Domain.** `LocationNodeKind`, `[Flags] LocationPathHint` (8 fixed hints) + `LocationPathHintCatalog`
(labels, bitmask ↔ set, unknown-bit refusal); `SceneAsset` gains `LocationNodeKind`,
`NarrativeDescription`, `PathHints`, `VoyeurNarrativeDescription`, `VoyeurImagePrompt`;
`CharacterProfile` gains `HiddenVoyeur`. The voyeur feature is **TEXT ONLY** — no image tagging.

**Persistence.** Additive pragma-guarded ALTERs on `SceneAssets` (5); the four
asset SELECT lists collapsed into one `AssetSelectColumns` constant (fixing a latent ordinal drift in
`ListByCandidateBatchAsync`); narrow writers `SetLocationNodeAsync`, `SetVoyeurVariantAsync`;
the location columns round-trip through an ordinary upsert.

**Scenario.** `Location` gains `LocationNodeId` + `NarrativeOverride` (aliased onto the legacy
`Description` key so pre-B-168 payloads still read). `ScenarioLocationContainerService` is
link-or-create: reuses a pointed-at node, creates a legacy one, sets `LocationNodeKind`, and seeds
`NarrativeDescription` once (never re-stamped). `ScenarioEntityPicker` gains a **From Location
Library** mode (locations only) so a scenario can point at an existing node.

**UI.** `LocationStudio` is the node editor: narrative, image prompt, path-hint chips, sub-space add/list,
a parent-navigation button above the sub-space list, and voyeur narrative + prompt (text only). The
Drama bridge (2026-11-09) adds a **Drama** card with include/id/privacy/adjacency fields. `ScenarioEditor`'s location field is labelled as the
narrative override. The Asset Manager renders location roots as a **collapsible tree** (World → Location →
Sub-space) with role badges, **drag-to-reparent**, **sibling up/down**, and an inspector **move picker** and
**merge** action.

**Maintenance verbs.** `ILocationMaintenanceService`: `RenameAsync` (the node AND every scenario location that
points at it, because the scenario name is the moment-resolver key), `MoveAsync` (reparent with a cycle guard),
`ReorderAsync` (sibling order via `SortOrder`), `MergeAsync` (move images and children, repoint scenarios,
delete the loser), `DeleteAsync`. `SceneAssets.SortOrder` drives sibling order, and
`UX_SceneAssets_ScenarioLocation` is the one-container-per-scenario-location guardrail.

**RP consumption.** `LocationNodePromptComposer` (pure) + `LocationNodeTextResolver` resolve the world
ambient + current node place, and gate the hidden-vantage text per actor — the actor's scenario character
→ `DefaultEncounterProfileId` → `CharacterProfile.HiddenVoyeur` OR `EncounterStats["Voyeurism"] > 45`.
Wired into `RolePlayContinuationService` and `CurrentLocationSlot`; when nothing resolves the slot keeps
its previous output byte-for-byte.

**Evidence.** `dotnet build DreamGenClone.sln` → 0 errors. **35/35 B-168 tests green**
(`B168LocationNodePersistenceTests`, `LocationNodePromptComposerTests`, `LocationNodeTextResolverTests`,
updated `ScenarioLocationContainerServiceTests`, `CurrentLocationSlot_*`). Full suite:
**4799 passed / 27 failed / 0 skipped**, and **every failure is the documented pre-existing
`CharacterLoraCoverage*` / `CharacterLoraCellTemplateSeedTests` baseline** (B-155 reproduced it at HEAD
`8e33f0d` in a clean worktree; B-167/083/157 list the same "27 pre-existing"). **Zero non-LoRA
failures** — B-168 adds no regression.

**Known follow-ups.** (1) A dedicated writer so clearing the image prompt to empty actually clears it
(`UpdateLocationContainerAsync` ignores a blank description). (2) The `ScenarioEntityPicker` still offers
the retired "From Template" mode for locations alongside the new library mode; removing it is cosmetic.
(3) The 27 pre-existing LoRA-coverage failures are out of scope for this item.
