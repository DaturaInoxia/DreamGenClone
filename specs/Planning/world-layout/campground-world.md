# Campground World Placement

**Status:** imported as B-169 plan `campground.world` version 2 (trailhead room renamed), 2026-11-03. The map below is the authoring source; the structured sheet is [`campground-world.json`](campground-world.json).

**Structured data:** [`campground-world.json`](campground-world.json)

**Frame:** “up” is from the trailers toward the shower. Left and right are as seen from the shower, facing the trailers. No compass directions go into RP or image prompts.

## Map

```
                         [ REST AREA — halfway, 30 min ]
                                      |
             [ TRAIL LOOP — 60 min around the campground ]
            /                                                \
   [ BEACH — west ] ---- same path, 10 min from trailers ---- [ SHOWER — center ] ---- 5 min ---- [ HIKING TRAILHEAD / OLDER BATHROOM ]
            \                                                /
             \---- beach path to hiking, part of the loop --/
                                      |
                         [ FIRE PIT ] [ ACTIVITY AREA ]
                              (side of shower, close)
                                      |
                         CAMP ROAD — 3 min, other sites along
                                      |
                            [ H/W ]   [ OTHER ]  (20 ft)
                                      |
                                  [ SHED ]  off property
```

- **Water/beach:** west edge; the shoreline runs horizontally with the tree line; water on the far side of the sand; change rooms at the woods edge.
- **Trailer clearing:** south end; Husband/Wife and Other Man trailers twenty feet apart; shed behind them, off property.
- **Camp road:** from the trailer clearing to the shower, 3 minutes; other trailer sites line the road.
- **Shower:** campground center; the existing Communal Shower Building with Shower Room 4 and Sink Room.
- **Fire pit and activity area:** just west/left of the shower, close, same side clearing; visible from the shower, screened from the trailers by trees.
- **Beach:** west; 10 minutes from the trailers on the same path that passes the shower (about 7 minutes from the shower).
- **Hiking trailhead:** east; 5 minutes from the shower; the Older Bathroom building is separate at the trailhead.
- **Trail loop:** 60 minutes around the campground; the rest area is halfway, 30 minutes; the beach path and hiking path are both parts of the loop.
- **Campground entrance:** out of scope for this map.

## Distances and relations

| From | To | Time / relation |
|---|---|---|
| Trailer clearing | Shower | 3 minutes, camp road; other sites along the way |
| Trailer clearing | Beach | 10 minutes, same path via the shower |
| Shower | Beach | about 7 minutes, same path |
| Shower | Hiking trailhead / Older Bathroom | 5 minutes, right/east |
| Trailhead | Rest area | 30 minutes — halfway around the 60-minute loop |
| Beach | Hiking trailhead | part of the trail loop |
| Trailers | Shed | behind the trailers, off property |

## Locations

| Location | Placement | PathHints |
|---|---|---|
| Husband and Wife Trailer | South, camp road; 20 ft from Other | 195 |
| The Other Man's Trailer | South, camp road; 20 ft from H/W | 225 |
| Maintenance Shed | Behind the trailers, off property | 171 |
| Communal Shower Building | Center, 3 min from trailers | 147 |
| Communal Fire Pit | West/side of shower, close | 211 |
| Activity Area | West/side of shower, beside fire pit | 211 |
| The Beach | West, 10 min from trailers | 211 |
| Beach Change Rooms | SubSpace under The Beach, at the woods edge | 175 |
| Hiking Trailhead / Older Bathroom | East, 5 min from shower | 187 |
| Hiking Trails — Secluded Rest Shelter | Halfway around the 60-min loop | 13 |
| Other trailer sites | Along the camp road | — |
| Campground entrance | Out of scope | — |

## Paths

- **Camp road:** trailer clearing → shower; 3 minutes; other sites along.
- **Shower → beach:** same path as the trailers → beach; about 7 minutes from the shower, 10 from the trailers.
- **Shower → hiking trailhead:** 5 minutes right/east.
- **Beach → hiking:** part of the trail loop.
- **Trail loop:** 60 minutes around the campground; rest area at 30 minutes; passes the beach and the hiking trailhead; the camp road and trailer clearing sit inside the loop; the shed is outside it.

## Fire pit and activity area

Both are new top-level Locations under **Trailer Park**, west/left of the shower.

- **Communal Fire Pit:** stone fire ring, log benches, two picnic tables, woodpile, metal grill, cleared sand and gravel, string lights between the trees. Visible from the shower; screened from the trailers by trees.
- **Activity Area:** open mown lawn, volleyball net, horseshoe pits, picnic tables under the trees, small equipment shed at the edge. Visible from the shower; screened from the trailers.

## B-169 status

Imported as `campground.world`, version 2:

- 10 rooms, 48 anchors, 12 vantages, 8 paths, 2 exterior zones.
- `validate-layout`: VALID, with 12 `vantage-partial` warnings.
- Paths: `cw-camp-road`, `cw-trailer-to-beach`, `cw-shower-to-beach`, `cw-shower-to-hiking`, `cw-shower-to-fire-pit`, `cw-shower-to-activity`, `cw-shower-to-other-trailer`, `cw-trail-loop`.

The two trailer plans remain their own detailed interior plans:

- Husband/Wife: 4 rooms, 10 openings, 51 anchors, 8 vantages, 1 path.
- Other Man: 4 rooms, 10 openings, 85 anchors, 6 vantages, 0 paths.

The world path acceptance test passes: `DescribePathAsync("campground.world", "cw-shower-to-other-trailer")` returns the two ordered stops `cw-path-shower-to-other-trailer` and `cw-path-other-trailer-door`, each with a card and authored prose.

The `vantage-partial` warnings mean the world-level cards are **Partial**. The plan is a 2D site map, not a room-and-opening graph, so cross-node in-frame anchors are not geometrically resolved; the authored `ViewContext` and `ImagePrompt` are still returned. To make the world cards fully `Ok`, the next B-169 world-level step is a zone/sightline model (or explicit outdoor openings), not more rows. The RP `View:` slot and the Studio path picker are separate UI integration work.
