# World Layout Sheet - Husband and Wife Trailer

**Status:** authoring + import format, schema v2 (approved kitchen/living layout with deck and yard; other trailer sheet separate, 2026-11-01; imported)  
**Structured data:** [`husband-wife-trailer.json`](husband-wife-trailer.json)  
**Related:** `B-168-location-entity` (location model), `B-169-spatial-view-resolver` (the feature this sheet feeds)  
**World placement:** [`campground-world.md`](campground-world.md) — the overall campground map, paths and distances.

## Why this file exists

The app persists room prose and image prompts on `SceneAssets`, but it does not persist the geometry. This sheet is the durable map: the trailer frame, walls, openings, anchors and camera vantages. It is the source of truth for authoring and the input format for B-169.

It is **the v2 import source**: `DreamGenClone.DbQuery validate-layout`/`import-layout` read it into the spatial tables (B-169 phase 2), after which the Studio edits the persisted rows. The RP engine and Krea read the database, never this file. The canonical room prose and image prompts remain on the SceneAssets nodes; this sheet adds the layout and the camera-specific views that the node texts cannot express.

The repo's `data/` folder is gitignored, so this tracked sheet lives under `specs/Planning/world-layout/`. That keeps it versioned, reviewable and readable by a new session.

## The frame - no compass directions

- **Back** = bedroom end. Big window on the back wall; BBQ and maintenance shed beyond.
- **Front** = living-room end. Small window and futon on the end wall; large window on the outer wall; front yard beyond.
- **Outer wall** = long wall facing the yard and the other trailer. Carries the bedroom small window, side door, kitchen sliding doors with vertical blinds, and the living-room large window.
- **Inner wall** = opposite long wall. Carries the bedroom headboard, bathroom, kitchen stainless sink/window and the living-room TV on its entertainment unit.
- **Coordinates:** `x` = 0 at the back wall to 1 at the front wall; `y` = 0 at the outer wall to 1 at the inner wall. They are normalized for authoring, not a measured survey.

No compass directions go into RP text or image prompts. Each camera card translates the frame into **left, right, far, near and behind the camera**. The image prompt never contains `x`, `y`, `north`, `south` or the sheet's frame labels where they would confuse the model.

## Map

```
BACK                                                                          FRONT
+-------------+-----------+--------------------------------------------------+
|  BEDROOM    | T-JUNCTION|          KITCHEN AND LIVING ROOM                 |
|             | (side door|  kitchen zone (back)    | living-room zone (front)|
| big window  |  entry;   |  L-counter/stainless   | large window + one      |
| on back     | bathroom  |  sink/window; table    | La-Z-Boy chair          |
| small window| on inner  |  sliding doors (blinds)| TV/entertainment unit   |
| on outer    | side)     |                        | small window + futon;   |
| door to     |           |                        | end table/lamp; bookshelf|
| T-junction  |           |  (one open room; no wall between the zones)       |
+-------------+-----------+--------------------------------------------------+
 outer wall:  bedroom small window | side door | sliding doors (blinds) | large window
 inner wall:  bedroom headboard    | bathroom  | L-counter/stainless sink | TV/unit
 far wall:    small window | futon | end table/lamp (right) | bookshelf (left)
```

The T-junction is at the side door. The bathroom is directly in from it, on the inner side. The kitchen and living room are one open room through the right-hand archway: the kitchen zone at the back, the living-room zone at the front, with no wall or opening between them.

## Rooms and anchors

| Room | Bounds (x, y) | Outer wall | Inner wall | Back wall | Front wall |
|---|---|---|---|---|---|
| Bedroom | 0.00-0.26, 0-1 | small window; dresser beneath; built-in closet beyond | bed headboard; nightstands; overhead cabinets | big window, blinds almost shut | bedroom door to T-junction |
| T-junction | 0.26-0.40, 0-0.55 | side door | bathroom door | bedroom door | kitchen archway |
| Bathroom | 0.26-0.40, 0.55-1.0 | bathroom door | no window | wall | wall |
| Kitchen and Living Room | 0.40-1.00, 0-1 | sliding doors with vertical blinds; bench table; large window with one La-Z-Boy chair | L-shaped counter, stainless sink/window; TV on entertainment unit | archway; stove and fridge | small window with futon; end table/lamp on the right; corner bookshelf on the left |

One open room: the kitchen zone (back) and living-room zone (front) share the same floor, ceiling and long walls; there is no wall or opening between them.

The approved prompt's **back wall** is the far/front wall ahead of the camera (small window, futon, end table/lamp, bookshelf). The sheet's **back wall** is the T-junction wall; the far wall is the trailer's front wall.

### Opening schedule

| Opening | Wall | Connects | Notes |
|---|---|---|---|
| Bedroom small window | Bedroom outer | outside | faces the other trailer's matching bedroom window and wood chopping station |
| Bedroom big window | Bedroom back | outside | faces the back BBQ and maintenance shed; blinds almost shut |
| Bedroom door | Bedroom front | T-junction | the left-hand door at the T-junction |
| Side door | T-junction outer | outside | regular side door with thin metal steps |
| Bathroom door | Bathroom outer | T-junction | directly in from the side door; no window |
| Kitchen archway | T-junction front | Kitchen and Living Room | right-hand archway; stove and fridge on the combined room's back wall |
| Kitchen sliding doors | Kitchen and Living Room outer | covered deck | deck outside; vertical blinds; sightlines assume open; shut in the approved primary, closed blocks the exterior view |
| Kitchen small window | Kitchen and Living Room inner | outside | above the stainless steel sink, facing left |
| Large window | Kitchen and Living Room outer | outside | near the living-room end; one La-Z-Boy chair in front; faces the other trailer's large window, BBQ, lawn chair and blue cooler |
| Small window | Kitchen and Living Room front | outside | above the futon; end table/lamp on the right, bookshelf on the left |

## Vantage catalog

| Vantage | Location | Camera | Facing | Primary image? |
|---|---|---|---|---|
| `hw-tjunction-side-door` | T-junction | side door | inner | T-junction primary |
| `hw-combined-kitchen-end` | Kitchen and Living Room | kitchen end | front | Combined primary |
| `hw-kitchen-sliders-out` | Kitchen and Living Room | sliding doors | outer | Open-blinds outside view |
| `hw-living-window-chair-out` | Kitchen and Living Room | La-Z-Boy at the large window | turned to the large window | Window-chair view |
| `hw-bedroom-door` | Bedroom | bedroom doorway | back | Bedroom primary |
| `hw-bathroom-door` | Bathroom | bathroom doorway | into room | Bathroom primary |
| `path-shower-to-other-trailer` | Site | path from shower | toward clearing | Provisional world view |
| `path-other-trailer-door` | Site | other trailer yard and door | into the yard | Provisional world view |

## The combined room view

### Primary - from the kitchen end looking front

**Vantage:** `hw-combined-kitchen-end`  
**Camera:** inside the room at the kitchen end, facing the living-room end.

> Photorealistic interior of an open kitchen and living room in a trailer, camera straight and eye level, wide angle. On the right side of the frame, along the right-hand wall: in the foreground, the sliding glass doors with vertical blinds that are shut; in the midground, the square table with bench seating on both sides set against the same wall, the bench seats with solid back rests; near the end on the right side, a large window with one La-Z-Boy chair in front of it, facing left on a slight angle toward the camera. On the back wall, a small window with a futon under it, an end table and lamp on the right side, and a corner bookshelf with books on the left side. On the left side of the frame, in the foreground, along the left-hand wall: the L-shaped counter and stainless steel sink under a window; the sink and window are on the left wall facing left, and the island leg turns toward the table. The left wall has a large TV on an entertainment unit, facing the chair. Thin paneled walls, vinyl floor, low ceiling, simple trailer-style. Natural color, wide angle, no people.

This is the approved view: right foreground sliding doors, their vertical blinds shut in this approved image (they can open), right midground bench table, right background large window with one La-Z-Boy chair; left L-shaped counter with the stainless sink and window; TV on its entertainment unit facing the chair; far/back wall with the small window, futon, end table and lamp, and corner bookshelf. The stove and fridge are behind the camera; the deck is outside the sliders; neither is in this prompt.

## The three requested views

### 1. Sliding doors - looking out, blinds open

**Vantage:** `hw-kitchen-sliders-out`  
**Camera:** at the kitchen sliding doors, vertical blinds open, facing out over the deck.

> Standing at the sliding doors with the vertical blinds open, looking out, the covered deck is underfoot: weathered boards, the white plastic chair, the steps down to the grass. The lawn runs to the other trailer; its sliding doors and small open deck face this one directly. To the right, its large window holds the BBQ, the lawn chair and the blue cooler; the rotary clothesline stands in the grass in front of it. To the left, the vegetable garden runs along this trailer. The trees close behind the other trailer.

**Image prompt:** Photorealistic view from the sliding doors of a single-wide trailer, vertical blinds open, looking out over a covered wooden deck with a white plastic chair and steps down to the grass. Across twenty feet of lawn, the matching trailer faces the camera: its sliding glass doors and small open deck directly opposite; its large window to the right with a BBQ, a lawn chair and a blue cooler on the grass; its small side window to the left with a wood chopping station beneath it. A rotary clothesline stands in the grass in front of the large window; a vegetable garden runs along the left side; tall trees behind. Natural color, wide angle, morning light, no people.

The open kitchen and living room are behind the camera. The approved primary image has the same blinds shut to keep random outside objects out; the doors and blinds operate. Sightlines assume the blinds are open; closed blinds remove this view.

### 2. La-Z-Boy at the large window, looking out

**Vantage:** `hw-living-window-chair-out`  
**Camera:** in the one La-Z-Boy at the large window, turned to the glass.

> From the La-Z-Boy at the large window, turned toward the glass, the large window frame is close. Beyond it, the other trailer's large window sits across the grass, its BBQ, lawn chair and blue cooler in front of it; the rotary clothesline stands in the lawn; the trees close behind. The room is behind you: the TV on the entertainment unit, the futon under the small window, the end table and lamp, the corner bookshelf, the table, and the kitchen beyond.

**Image prompt:** Photorealistic view from a La-Z-Boy chair at a large window in a trailer living room. The large window frame and the chair arm are in the near foreground; beyond the glass, the matching trailer large window across twenty feet of grass, with a BBQ, a lawn chair and a blue cooler in front of it; a rotary clothesline in the lawn; tall trees behind. Natural color, 50mm, shallow depth of field, no people.

The TV/unit, futon, end table and lamp, bookshelf, table and kitchen are behind the camera; the prompt does not name them as visible objects.

### 3. Person walking back from the shower facility to the other trailer

**Vantage:** `path-shower-to-other-trailer` - **provisional**; the outdoor graph is B-169 scope.

> The path comes out of the trees behind the shower block, worn grass and pine needles underfoot. Ahead, the clearing opens: the husband and wife trailer on the left, its long side and covered deck facing the grass; the other trailer ahead and to the right, its small deck, large window, and the wood chopping station under its bedroom window. The gardens and clothesline lie between. The maintenance shed shows through the trees beyond the back of the clearing. The shower block is behind you.

**Image prompt:** Photorealistic view walking along a campground path toward two single-wide trailers, a worn grass and pine-needle path through tall trees. Ahead, the clearing: the husband and wife trailer on the left with its covered deck and long side; the other trailer ahead and to the right with its small open deck, large window, and a wood chopping station under its small side window; a rotary clothesline and gardens in the grass; a maintenance shed through the trees in the distance. Late afternoon light, natural color, no people.

The shower building is behind the camera. The prompt does not name it.

## Deck and yard

The **Deck** is a named image spot on the trailer, not a separate room. The trailerâ€™s exterior RP carries the deck â€” covered boards, white plastic chair, steps at both ends, flower bed, sliding doors with vertical blinds, large window and one La-Z-Boy â€” and the `Deck` spot holds the deck image prompt as a pending image.

The **Yard** is the `The Yard` SubSpace under the trailer, covering the whole property. The front lawn, flower bed, vegetable garden, clothesline, covered deck, back BBQ and maintenance shed are zones in that one location, not separate nodes. The yard and the trailer exterior/deck both use PathHints `195` (Voyeur + Exhibitionist + OpenSightline + Audible); sightlines assume the sliding-door blinds are open.

## Prompt rules this sheet follows

- **One open room:** the kitchen and living room are one space with no wall or opening between. The kitchen zone is the back; the living-room zone is the front.
- **RP text:** describes the room as a place and its connections. It can name the zones and the opening to the T-junction. It does not use camera instructions or compass directions.
- **Image prompt:** contains only what the camera can see. It never names the room behind the camera or an off-frame room. For a visible opening, describe the slice, not the whole room behind it.
- **Far/back wall:** the approved prompt calls the wall ahead of the camera the **back wall**. In the sheet it is the trailer's **front wall** (small window, futon, end table/lamp, bookshelf). The bedroom big window is the far/back wall of the bedroom. Use the camera-relative back/far wall in prompts; use **front wall** only for the trailer's front end.
- **One primary prompt for the combined room** (`Prompt`); the large-window/out view is a named image view with its own prompt. This sheet's `viewContext` is the RP-facing text; `imagePrompt` is the Krea-facing text.
- **No people** in image prompts.
- **No compass directions** anywhere in RP or image text.

## How to add or change a vantage

1. Add or confirm the top-level anchor (with `x`/`y`) and the opening it uses (with `alongStart`/`alongEnd`).
2. Add a vantage with `camera.anchorId` and `camera.facing` in the sheet's frame.
3. Fill `inFrame.anchorIds`/`notes`, `behindCamera` and `offFrame` **before** writing the prompt.
4. Write `viewContext` (RP, may name zones) and `imagePrompt` (in-frame only).
5. Validate the JSON and update the catalog table.
6. If the node's canonical text changes, update the SceneAssets node too. This sheet is a reference; it is not auto-synced to the database yet.

## Confirmed layout decisions

- **Kitchen and living room:** one open room; no wall or opening between. Kitchen zone at the back (L-counter, stainless sink/window, sliding doors with vertical blinds (operable; shut in the approved primary), bench table with seating both sides and solid back rests), living-room zone at the front (large window with one La-Z-Boy chair facing left on a slight angle toward the camera, TV on an entertainment unit facing the chair, small window with futon on the far wall, end table and lamp on the right, corner bookshelf on the left). Primary image from the kitchen end looking front. Voyeur from the other trailer's large window, through the living room to the kitchen beyond.
- **Kitchen table:** bench seating on both sides with solid back rests; on the slider side, past the doors, midground; in line with the L-counter island leg. The sliding doors have vertical blinds; shut in the approved primary, operable.
- **Sightlines:** all sightlines and voyeur opportunities assume the sliding-door vertical blinds are **open**. Closed blinds block the sliding-door outside view and the sliding-door voyeur; the large-window/large window sightline is separate and does not depend on the sliders. The approved primary image's shut blinds are an image state only.
- **One La-Z-Boy:** at the large window, facing left on a slight angle toward the camera; the TV on the entertainment unit faces it. There is no second chair.
- **Node merge:** the separate Kitchen and Living Room SubSpaces were combined into **Kitchen and Living Room** (`02075369639340eb8accabc05e5cf037`); the old Kitchen node was removed and its images moved to the combined node.

## Known open points

- **Node label:** the SceneAsset for the T-junction is still named `Hall` in the tree (`b666b92ef8344e62b95b731516f9e2e1`). The text and this sheet call it the T-junction; rename the asset label if the old name causes confusion.
- **Shared walls:** one opening row is owned by ONE room and `connects` names the other side (or `exterior`), so the importer/resolver never double-counts. The v2 array replaces the v1 per-wall name lists.
- **L-counter orientation:** assumed the long leg is on the sink wall and the island leg turns toward the sliders, with the table on the slider side in line with it; mirror it if the L comes off the slider wall instead.
- **Deck in the primary combined view:** not visible in the approved primary; the blinds are shut there and can open. No combined prompt mentions the deck.
- **Far/back wall in the primary:** the wide view shows the small window, futon, end table and lamp, and corner bookshelf; the large window and one chair are on the right. If Krea over-draws the far end, tighten the wide angle; do not add a wall.
- **Krea composition:** the approved primary prompt uses frame-side depth layers (right foreground sliding doors with vertical blinds, right midground bench table, right background large window with one chair). If Krea still co-locates the table and doors, use a blockout/reference image; text alone cannot guarantee pixel positions.
- **Vertical blinds are operable:** the approved primary image has them shut to keep random outside objects out. `hw-kitchen-sliders-out` is the open-blinds outside view; the sliding-door voyeur is possible when open. Sightlines are modeled with the blinds open; the large window voyeur remains the node's primary voyeur.
- **Coordinates:** normalized, authoritative for the trailer slice; measured metres and the 2D site plan belong to the phase-6 world level (`SpatialPlans.ScaleMetersPerUnit` is carried, unused).
- **Coordinates are now present (Q12 resolved):** every anchor has `x`/`y` and the top-level `openings[]` carries `alongStart`/`alongEnd`/`kind`/`connects`. Values derived from the v1 prose are marked `estimated: true` for operator review.
- **World-level path:** provisional. The two site vantages are imported and reported as provisional warnings until the site plan lands; `DescribePathAsync` already returns their ordered stop sequence.
- **The other trailer** is described by alignment and yard features here; its large window faces this large window; its own interior sheet is [other-mans-trailer.json](other-mans-trailer.json), and its plan is `campground.other-mans-trailer`.

## Other Man's Trailer

The other trailer has its own sheet, [`other-mans-trailer.json`](other-mans-trailer.json), imported as `campground.other-mans-trailer`: 4 rooms, 10 openings, 85 anchors, 6 vantages. It uses the same shell with the living room at the large window, the kitchen at the sliding doors, the bathroom in the middle and the bedroom at the chopping-window end; the small open deck links the side door and sliders.

The child SubSpaces are **T-Junction**, **Bathroom**, **Bedroom**, and **Kitchen and Living Room**. The parent carries the exterior, deck and reciprocal voyeur; the bathroom, bedroom and T-junction PathHints mirror the couple's trailer, while the open kitchen/living room is `225` (no exhibitionist bit).

The v2 `validate-layout` parser currently drops the sheet's 18 `exteriorFeature` anchors from its plan view and reports 67 anchors with partial exterior vantages; the sheet and the imported plan both carry all 85, and the plan rows are present.

## Related backlog

[B-169 brief](../B-169-spatial-view-resolver/README.md) - the feature brief for the spatial graph, view resolver, per-actor vantage, image camera cards and world-level paths.


