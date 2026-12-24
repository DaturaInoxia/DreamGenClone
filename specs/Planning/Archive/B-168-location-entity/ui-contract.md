# B-168 — Location Entity — UI contract

**Authority:** `README.md` §6. Reuses the existing Location Studio / Asset Studio shell; three new
panels, two changed surfaces.

---

## 1. Surfaces

| Surface | Status | Change |
|---|---|---|
| `LocationStudio.razor` (`/locations/{id}`) | Extend | Gains the location editor panels below; still wraps `AssetStudioView` for the image grid. |
| `AssetStudioView.razor` | Reuse | Image grid, generate/upload/edit/name/approve unchanged. |
| `AssetStudio.razor` / `SceneAssetTreeService` | Reuse | Tree now renders `SubSpace` nodes (already renders world→location). |
| `ScenarioEditor.razor` — World section | Change | World becomes a picker to an existing `World` node (or create-new). |
| `ScenarioEditor.razor` — Locations section | Change | Inline `Name`+`Description` replaced by pick-from-library + an override textarea. |

---

## 2. Location editor — new/edited panels

### 2.1 Header

- Node name (editable), `Kind` badge (`World` / `Location` / `SubSpace`), and the parent breadcrumb
  (`Camp Ground → Husband and Wife Trailer → Bedroom`).

### 2.2 Text (two fields, always visible for a location node)

- **Narrative description** — textarea. RP text ("what the place is, what is heard, what it feels like").
- **Image prompt** — textarea bound to `Prompt`. Krea brief ("what a camera sees"). Label states plainly
  that this is the image-prompt register, distinct from the narrative.

### 2.3 Path hints (new, chip multi-select)

- A chip list over the **fixed** `LocationPathHint` enum; clicking toggles a flag.
- No add/remove of hints (D7). Chips carry a one-line tooltip with the hint's meaning.

### 2.4 Sub-space tree (new)

- Lists child nodes; **Add sub-space**, rename, reorder, and delete (delete refuses while images or a
  scenario reference exist — explicit reason, no silent drop).
- Clicking a child navigates into it (same page, node id). Breadcrumb updates.

### 2.5 Voyeur view tab (new, shown when the node declares one)

- Two textareas: `VoyeurNarrativeDescription` + `VoyeurImagePrompt` (text only — no image tagging).
- A toggle to **enable/disable** the voyeur variant; when disabled the tab collapses and the two text
  fields are hidden (not deleted).

### 2.6 Drama card (added 2026-11-09 by the location bridge)

- `DramaInclude` checkbox (default on): include this node when a new Drama session projects locations.
- `DramaLocationId` text: stable Drama id; blank derives a slug from the name.
- `DramaPrivacy` number: 0–100; blank derives from `PathHints`.
- `DramaAdjacent` comma list: explicit Drama location ids; blank derives parent/children.
- Saving calls `SetDramaLocationMetadataAsync`; the card is separate from the narrative/voyeur tabs.

### 2.7 Images

- Unchanged: the node's `Views[]` via `AssetStudioView`. Voyeur images are excluded from this grid and
  live under the voyeur tab.

---

## 3. Scenario editor

- **World** — a picker (existing `World` nodes) + a "create world" action; the chosen node's id is
  written to `Setting.WorldLocation.AssetContainerId`.
- **Locations** — each row is a picker to a library location node + an optional **narrative override**
  textarea (placeholder: "uses the location's own description when empty").
- **Legacy** — an old scenario (inline `Description`) loads as if `NarrativeOverride` was set; the first
  save in the new editor upgrades it to a node reference.
- **Drama Engine card (added 2026-11-09)** — no location-source checkbox. Every new Drama session
  projects the scenario-linked asset nodes and snapshots them; the scenario's location list selects
  the world's places. Edit their prose and Drama metadata in `LocationStudio`.

---

## 4. States

| Region | Empty | Loading | Failure |
|---|---|---|---|
| Narrative / image prompt | textarea, empty allowed | n/a | n/a |
| Path hints | no chips selected | n/a | n/a |
| Sub-space tree | "No rooms — add one." | skeleton | error + `Retry` |
| Voyeur tab | collapsed (disabled) | n/a | n/a |
| World picker | "No world node — create one." | n/a | error naming the reason |
| Location picker | "No locations in the library — create one." | n/a | error naming the reason |

Every failure names the exact reason and remedy (NFR-B168-03).

---

## 5. State keys

- `LocationNodeKind` (read-only badge)
- `LocationSubSpaceOpenId` (the node currently open in the tree)
- `VoyeurTabExpanded` (bool)
- `ScenarioWorldNodeId`, `ScenarioLocationNodeId`, `ScenarioLocationNarrativeOverride`

Refresh preserves each key whose referenced record still exists; a deleted node clears to "no record"
with an explicit note, never an auto-selection.

---

## 6. Accessibility

- Path-hint chips are toggle buttons with `aria-pressed` and a full label ("Voyeur opportunity — a hidden
  vantage exists here").
- The sub-space tree uses a `tree`/`treeitem` pattern with `aria-expanded` and keyboard navigation.
- The voyeur tab follows the existing tablist pattern (`role="tab"`, `aria-selected`, `tabindex`,
  keyboard handling).
- Delete/sub-space actions are real buttons; every refusal announces its reason in the page's status
  region.
