# The Party - cover & sightline design (D-239)

**Status: implemented (2026-12-08).** This is the per-room design pack and the engine-mapping record for the Party's
room graph. The data is `content/drama/room-graph/party.json`; the applier is `DreamGenClone.DbQuery/DramaRoomGraph.cs`
(`drama-room-graph`); the model is `CoverZone`/`Vantage`/`Sightline` on `LocationDefinition`.

## The operator's rulings (2026-12-08)

| question | ruling |
|---|---|
| where the graph is authored | new JSON columns on the Asset Manager location row (`DramaCoverJson`, `DramaVantagesJson`, `DramaSightlinesJson`), projected by `DramaLocationsProjector` - ruling B's single author |
| engine scope | all three: the writer prompt block, the brief's exposure reading, and the deterministic verifier |
| authoring path | a named DbQuery command (`drama-room-graph`), idempotent, backed up, validated |
| rooms | all of them (12 location assets in 9 walkable places + 3 cabins) |

**Non-negotiable (D-236).** The data describes the room; it never decides the beat. `ReadFacade` returns the room's
best covered spot or null, and the caller prints that. Nothing here gates a facade act in, or out; the verifier's check
is a contradiction check (a facade claim the room cannot support), not a selection gate.

## The model

| type | fields |
|---|---|
| `CoverZone` | `id`, `label`, `kind`, `height` (lap/waist/chest/shoulder/full), `opacity` (opaque/translucent/reflective), `fixed` (fixed/movable/door-swing), `covers` (lap/lower-body/standing-grope/seated-act/whole-body/faces), `position`, `note` |
| `Vantage` | `id`, `label`, `kind`, `height` (seated/standing/kneeling), `occupiedBy` (husband/wife/other/guests), `facing`, `position`, `note` |
| `Sightline` | `id`, `from` (vantage), `to` (vantage or cover zone), `blockedBy` (cover ids), `state` (clear/partial/blocked), `reveals`, `note` |

**Facade spots are derived, not stored.** A spot is a (cover zone the couple uses, vantage the husband occupies) pair
whose sightline row states the visible/hidden split. `RoomGraph.ReadFacade(place, role, actFamily)` picks the most
occluded zone that fits the act family's contact; a `clear` best line is returned as null (the room does not offer a
facade spot). `Vantage.OccupiedBy` is how the engine finds the husband's seat instead of guessing one.

## The engine readers

| reader | where | what it does |
|---|---|---|
| the writer prompt | `DramaScenePromptBuilder.Build` - the PLACE block | appends `THE ROOM FROM HERE`: the cover, the vantages and the authored sightlines, in the room's own words (`RoomGraph.Describe`) |
| the exposure reading | `SceneBriefBuilder.Build` | when the scene kind is `facade` and the picked act (or warm-up rung) has a covered spot from a husband vantage, `ExposureOdds` drops from `seen` to `glimpsed`; the brief carries the `RoomSightline` and prints it (`Room sightline: from <vantage> to <zone> the line is <state> - <reveals>`) |
| the verifier | `DeterministicVerifier.CheckFacadeSightline` (class `Continuity`, kind `facadeInPlainSight`) | a `facade` beat whose brief carries no non-clear husband sightline in a room that authors a graph and a husband vantage is a contradiction: he would see the act. Silent when the engine cannot know (no brief/place, no graph, no husband vantage, non-facade kind) |

**Data flow.** `SceneAssets` row -> `SceneAsset` -> `DramaLocationsProjector` (parses the three JSONs, case-insensitive)
-> `LocationDefinition.CoverZones/Vantages/Sightlines` -> `PayloadSchemaValidator.ValidateRoomGraph` (shared with the
pack path; all three or none) -> the brief, the prompt and the verifier.

## The rooms

| room | privacy | undress | cover zones | vantages | sightlines | facade? |
|---|---|---|---|---|---|---|
| `living-room` | 20 | none | 5 | 6 | 9 | yes |
| `kitchen` | 15 | none | 3 | 4 | 5 | yes |
| `hallway` | 10 | none | 2 | 4 | 5 | no |
| `game-room` | 25 | partial | 4 | 5 | 11 | yes |
| `garden` | 90 | full | 4 | 4 | 5 | no |
| `hot-tub` | 85 | partial | 3 | 3 | 3 | no |
| `bunkies` | 85 | full | 4 | 3 | 5 | no |
| `bunkie-one` | 90 | full | 3 | 3 | 4 | no |
| `bunkie-two` | 90 | full | 3 | 3 | 4 | no |
| `bunkie-three` | 90 | full | 3 | 3 | 4 | no |
| `den` | 80 | full | 4 | 4 | 4 | no |
| `guest-room` | 75 | full | 5 | 5 | 5 | no |

The engine's `ReadFacade(place, "husband", ...)` finds a facade spot in exactly **living-room, kitchen and game-room**;
the hallway and every private room return null (no husband vantage, or no cover line from it). This is pinned by
`PartyRoomGraphContentTests.TheFacadeRooms_AreLivingRoomKitchenAndGameRoom`.

### living-room - Living and Dining Room

The dining table is the room's long cover: from the hearth couch the husband sees faces and hands above it, not the lap; the entry sees everything. The two couch backs make a floor spot hidden from the couch the husband is on and only partly covered from the entry. The chimney alcove is the third.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `living-room.dining-table` | the long dining table | table | waist | opaque | fixed | lap, lower-body, seated-act | along the front wall under the window | A long thirty-inch table; a pair on its room side is hidden to the waist from the hearth, and the table runs the length of them, not across. |
| `living-room.couch-back-hearth` | the long couch's back | sofa | chest | opaque | fixed | lap, lower-body, seated-act | the long couch facing the hearth, its back to the open floor | A thirty-four-inch back; a couple on the floor behind it is hidden to the shoulders from the couch side, with the heads over the back. |
| `living-room.couch-back-window` | the second couch's back | sofa | chest | opaque | fixed | lap, lower-body, seated-act | the second couch, its back to the dining end | The same back, facing the other way; it hides a seated pair from the dining end, not from the hearth. |
| `living-room.chimney-alcove` | the chimney-breast alcove | wall | full | opaque | fixed | whole-body | the chimney breast on the west wall | The breast stands out a foot; the alcove behind it is out of the hearth's line and open to the entry. |
| `living-room.front-window` | the wide front window | window | full | translucent | fixed | faces, whole-body | the front wall, over the drive | The glass passes the room's light; from the drive the room is shapes, not detail. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `living-room.hearth-couch` | the long couch at the hearth | seat | seated | husband | the fire and the open floor | the west side of the room, the fire at its face |
| `living-room.dining-end` | the end of the dining table | standing | standing | guests | down the room toward the hearth | the north-east corner by the window |
| `living-room.entry` | the entry by the stairs | standing | standing | guests | west across the open floor | the east wall at the stairs |
| `living-room.kitchen-door` | the kitchen doorway | door | standing | - | north into the room | the south-east corner |
| `living-room.window` | the front window | window | standing | - | south into the room | the front wall, outside and in |
| `living-room.couch-window` | the second couch | seat | seated | guests | the hearth across the room | the north side, under the window |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `living-room.hearth-couch` | `living-room.dining-table` | `living-room.dining-table` | **partial** | faces and hands above the table; the lap and legs below its top hidden | Seated eye about four feet, the table thirty inches at eighteen feet, the pair on the far side. |
| `living-room.hearth-couch` | `living-room.couch-back-hearth` | `living-room.couch-back-hearth` | **blocked** | nothing while he faces the fire; if he turns, the heads over the back and the movement | His own back is to the spot. |
| `living-room.dining-end` | `living-room.couch-back-hearth` | `living-room.couch-back-hearth` | **partial** | heads above the back; the hands and lap behind it hidden | Standing at the table end, the couch back between. |
| `living-room.entry` | `living-room.couch-back-hearth` | `living-room.couch-back-hearth` | **partial** | the back and the heads over it; the near end of the couch shows a lap at the angle | The entry is high and side-on to the couch. |
| `living-room.entry` | `living-room.dining-table` | - | **clear** | the whole table and anyone behind it | The open floor gives the entry the long view. |
| `living-room.kitchen-door` | `living-room.dining-table` | `living-room.dining-table` | **partial** | the near end of the table and the heads beyond it; the far side's lap hidden by the top | The doorway is at the table's end. |
| `living-room.window` | `living-room.couch-back-hearth` | - | **clear** | the room from the front: the couch back, the heads, the floor behind | The window looks down the room. |
| `living-room.hearth-couch` | `living-room.chimney-alcove` | `living-room.chimney-alcove` | **blocked** | nothing in the alcove; a step to the side and the opening shows | The breast stands between. |
| `living-room.dining-end` | `living-room.chimney-alcove` | - | **clear** | the alcove mouth and anyone standing in it | The dining end sees past the breast into the alcove. |

**Facade spots**

- couple behind the dining table, husband on the hearth couch -> **partial**: faces and hands above the table, the lap hidden; the entry sees them clear.
- couple on the floor behind the long couch, husband on it -> **blocked**: he would have to turn; the entry sees heads over the back (partial).
- couple in the chimney alcove, husband on the couch -> **blocked**; the dining end sees the alcove mouth clear.

---

### kitchen - Kitchen

A working kitchen: the long counter is the cover and the dining doorway is the leak. The fridge hides the counter's end from the back hall; the back door opens along the run.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `kitchen.counter` | the long counter | counter | waist | opaque | fixed | lap, lower-body, standing-grope | along the back wall | Thirty-six inches; a pair at it is hidden to the waist from the dining doorway, and to the chest where the counter ends by the fridge. |
| `kitchen.fridge` | the fridge | fridge | full | opaque | fixed | whole-body | the end of the counter run, by the back hall | It stands out thirty inches; it hides the end of the counter from the hall. |
| `kitchen.back-door` | the back door | doorway | full | opaque | door-swing | whole-body | the garden path door at the far end | Open against the wall, the door shields the corner by the fridge from the path. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `kitchen.dining-door` | the doorway from the dining room | door | standing | guests, husband | into the kitchen | the south doorway |
| `kitchen.counter-work` | at the counter | standing | standing | wife | the counter and the wall | the back wall |
| `kitchen.back-hall` | the short hall by the den | standing | standing | husband | back along the counter | the east end |
| `kitchen.garden-door` | the garden door | door | standing | - | into the kitchen | the north end |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `kitchen.dining-door` | `kitchen.counter` | `kitchen.counter` | **partial** | heads and shoulders over the counter; hands at the top; hips hidden | The doorway is low and the counter runs across the view. |
| `kitchen.back-hall` | `kitchen.counter` | `kitchen.fridge` | **partial** | the near end of the counter hidden by the fridge; the far end and heads visible | The fridge stands out at the hall's corner. |
| `kitchen.garden-door` | `kitchen.counter` | - | **clear** | the whole run of the counter | The door opens along the counter. |
| `kitchen.dining-door` | `kitchen.garden-door` | - | **clear** | the back door and the floor between | The kitchen is one open run. |
| `kitchen.counter-work` | `kitchen.dining-door` | `kitchen.counter` | **partial** | the doorway past the counter's end; whoever is in it | She is behind the counter. |

**Facade spots**

- couple at the counter, husband in the dining doorway -> **partial**: heads and shoulders over the counter, the hips hidden.
- couple at the counter, husband in the back hall -> **partial**: the fridge hides the near end.

---

### hallway - Hallway

A corridor. The coat heap hides a crouch from the lamp end only; the stair turn breaks the straight line from the game room to the kitchen. No facade spot is recorded here: the room exists to move through, and to interrupt.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `hallway.coats` | the coat heap on the newel post | coats | waist | opaque | movable | lap, lower-body, seated-act | the stair foot at the front | A shoulder-high pile; it hides a pair crouched behind it from the lamp end, not from the stair side. |
| `hallway.stair-turn` | the stair-turn wall | wall | full | opaque | fixed | whole-body | the turn of the stairs at the front | The stairwell wall breaks the line from the front doors to the back hall. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `hallway.lamp-end` | the far end by the low lamp | standing | standing | - | down the hall | the north end |
| `hallway.newel` | the newel post and coats | standing | standing | - | the hall | the stair foot at the front |
| `hallway.game-door` | the game room door | door | standing | - | into the hall | the west side |
| `hallway.kitchen-door` | the kitchen door | door | standing | - | into the hall | the east side |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `hallway.lamp-end` | `hallway.newel` | `hallway.coats` | **partial** | the stair foot and the newel; a pair crouched behind the coats hidden, a head over the heap visible | The coats break the low line. |
| `hallway.game-door` | `hallway.kitchen-door` | `hallway.stair-turn` | **blocked** | nothing along the straight run; the stair wall turns the hall | The hall bends at the stairs. |
| `hallway.newel` | `hallway.game-door` | - | **clear** | the game room door and the floor before it | The stair foot looks down the west run. |
| `hallway.lamp-end` | `hallway.game-door` | - | **clear** | the game room door | The lamp end sees the west side. |
| `hallway.game-door` | `hallway.newel` | - | **clear** | the newel and the coats | The west door looks back to the stair foot. |

**Facade spots**

- none. The coat heap hides a crouch from the lamp end, but the hall is walked through; a facade here is not plausible and is recorded as such, not forced.

---

### game-room - Game Room

The motivating room. The card table and the couch back are the two facade spots: the card chair sees the couch side-on (clear) but the card table hides the lap (partial); the pool side sees heads over the couch back (partial); the bar sees the card table across the room (partial). The side window is the voyeur line.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `game-room.pool-table` | the pool table | pool-table | waist | opaque | fixed | lap, lower-body, standing-grope | the centre of the room, under the low pendant | Thirty-two inches of slate and rail; from the north side it hides everything below the waist of a pair on its far side. |
| `game-room.card-table` | the card table | table | waist | opaque | fixed | lap, lower-body, seated-act | by the window on the east wall | Thirty inches; a pair on its far side is hidden to the waist from the pool table and the door. |
| `game-room.bar` | the bar | bar | waist | opaque | fixed | lap, lower-body, standing-grope | the north-west corner | Forty-two inches of counter; a pair behind it is hidden to the chest from the card table and the door, and to the waist from the pool table. |
| `game-room.couch` | the low couch | sofa | chest | opaque | fixed | lap, lower-body, seated-act | against the south wall between the door and the card table, its back to the pool table | A thirty-two-inch back; a seated couple is hidden to the shoulders from the north side of the pool table, and visible from the card table and the window. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `game-room.pool-side` | at the pool table | standing | standing | husband, other, guests | the table and the room | the north rail |
| `game-room.card-chair` | the chair at the card table | chair | seated | husband | the table and the window | the east wall |
| `game-room.bar-stool` | the stool at the bar | stool | seated | guests | the room | the north-west corner |
| `game-room.door` | the doorway | door | standing | guests | into the room | the south-west |
| `game-room.window` | the side window | window | standing | - | into the room | the east wall, outside and in |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `game-room.pool-side` | `game-room.couch` | `game-room.pool-table`, `game-room.couch` | **partial** | her head and shoulders above the couch back; the hands in her lap and everything below the back hidden | Standing at the north rail, eye about five and a half feet, the couch back thirty-two inches at twelve feet. |
| `game-room.card-chair` | `game-room.couch` | - | **clear** | them on the couch from the side; her lap in view past the couch's arm | The card chair is side-on to the couch, not behind it. |
| `game-room.bar-stool` | `game-room.couch` | `game-room.pool-table` | **partial** | the heads above the couch back; the pool table's rail cuts the floor between | The bar is across the room at an angle. |
| `game-room.door` | `game-room.couch` | `game-room.couch` | **partial** | the couch back and the heads over it; the near end shows a lap side-on | The door is side-on at the couch's end. |
| `game-room.card-chair` | `game-room.card-table` | `game-room.card-table` | **partial** | faces, shoulders and hands above the table; the lap and below the top hidden | Seated eye about four feet, the table thirty inches at three feet. |
| `game-room.pool-side` | `game-room.card-table` | `game-room.card-table` | **partial** | her head and her hands on the table top; the lap hidden by the far edge | Standing eye at twelve feet. |
| `game-room.bar-stool` | `game-room.bar` | `game-room.bar` | **partial** | heads and shoulders over the bar; hands and hips hidden | The bar is at his own side. |
| `game-room.door` | `game-room.bar` | `game-room.bar` | **partial** | heads over the bar; the pair behind it hidden to the chest | The door is across the room. |
| `game-room.pool-side` | `game-room.bar` | `game-room.pool-table`, `game-room.bar` | **partial** | heads over the bar; the pool table cuts the low line | The diagonal crosses the table. |
| `game-room.window` | `game-room.couch` | - | **clear** | the couch, the heads and the lap, from the side yard | The window looks in. |
| `game-room.window` | `game-room.card-table` | - | **clear** | the card table and the pair behind it | The window is at the card table. |

**Facade spots**

- couple behind the card table, husband at the pool table / in the card chair -> **partial**: her head and hands above the table, the lap hidden; the door and the window see more.
- couple on the couch, husband at the pool table -> **partial**: her head and shoulders over the couch back, the hands in her lap hidden; the card chair is side-on and sees the lap (clear).
- couple behind the bar, husband at the card table / pool table -> **partial**: heads over the bar, hands hidden.

---

### garden - Secluded Garden - Hot Tub Overlook

Private (90). The pergola hides the bench from the house door; the path sees the bench; the bamboo gap is the voyeur line to the tub. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `garden.pergola` | the wisteria pergola | pergola | full | translucent | fixed | whole-body, faces | over the stone bench | The wisteria hangs to head height at the open sides; from the house door the bench is a dark shape, not a body. |
| `garden.bamboo` | the bamboo screen | screen | full | opaque | fixed | whole-body | between the garden and the hot tub deck | Dense stalks; at eye level a gap opens where the screen was thinned. |
| `garden.fountain` | the fountain | fountain | waist | opaque | fixed | lower-body | the centre of the garden | A low basin; crouched behind it a body is hidden to the chest from the path. |
| `garden.roses` | the rose trellis | trellis | shoulder | translucent | fixed | standing-grope | along the wall by the path | Climbing roses on cedar trellis; the flowers break the view at shoulder height, not below. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `garden.bench` | the stone bench under the pergola | bench | seated | wife, other | the fountain and the garden | the west end |
| `garden.house-door` | the garden door from the house | door | standing | - | the garden and the bench | the east end |
| `garden.path` | the flagstone path | standing | standing | guests | the bench and the pergola | the middle of the garden |
| `garden.bamboo-gap` | the gap in the bamboo | pass-through | standing | - | the hot tub deck | the north edge |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `garden.house-door` | `garden.bench` | `garden.pergola` | **partial** | the bench under the vines as a shape; a couple on it hidden above the waist from the door, the heads a dark mass | The vines hang between the door and the bench. |
| `garden.path` | `garden.bench` | - | **clear** | the bench from the open side of the pergola; the whole of anyone on it | The path approaches the pergola's open mouth. |
| `garden.bench` | `garden.bamboo-gap` | `garden.bamboo` | **partial** | the hot tub deck in vertical slices: steam, the rim light, bodies shifting | The bamboo opens at eye level from the bench. |
| `garden.bamboo-gap` | `garden.bench` | `garden.pergola` | **partial** | the bench and a body on it, the vines across | The gap looks back through the vines. |
| `garden.house-door` | `garden.bamboo-gap` | - | **clear** | the path and the gap in the bamboo | The path runs straight. |

**Facade spots**

- none (private). The pergola hides the bench from the house door; that is privacy, not a facade. **D-463 (2026-12-18):** the room graph's `garden.bench`/`garden.pergola` is read as the pair's room cover by `RoomGraph.ReadPairCover` (band **Partly**: the house door and the bamboo gap see the bench partially, the path sees it); the brief/state carry the cover, and the `pergola` frame-cover kind is partial. The garden remains private, not a facade.

---

### hot-tub - Hot Tub Deck

Private (85, partial undress). The water hides the lower body; the steam blurs the far seats; the bamboo gap sees heads and shoulders, not hands. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `hot-tub.water` | the tub water | water | chest | opaque | fixed | lap, lower-body, seated-act | the four-seat tub | The waterline is at the seated chest; under it nothing shows from the deck or the bamboo. |
| `hot-tub.steam` | the steam | steam | full | translucent | fixed | faces, whole-body | rising off the tub | The steam thickens at the far end; shapes, not faces. |
| `hot-tub.bamboo` | the bamboo wall | screen | full | opaque | fixed | whole-body | the garden side of the deck | Dense stalks to the deck edge. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `hot-tub.tub` | in the hot tub | seat | seated | wife, other, guests | the bamboo and the house | the four seats |
| `hot-tub.ledge` | the deck ledge and steps | standing | standing | - | the tub | the deck's edge |
| `hot-tub.bamboo-gap` | the gap in the bamboo | pass-through | standing | - | the tub | the garden edge |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `hot-tub.bamboo-gap` | `hot-tub.tub` | `hot-tub.steam` | **partial** | heads and shoulders above the waterline, the steam blurring the far seats; hands under the water invisible | The gap is at eye level six feet beyond the bamboo. |
| `hot-tub.ledge` | `hot-tub.tub` | - | **clear** | the near seats and the waterline; the far seats in steam | The ledge is at the tub's side. |
| `hot-tub.tub` | `hot-tub.bamboo-gap` | `hot-tub.steam` | **partial** | the gap and the dark garden beyond | The steam rises between. |

**Facade spots**

- none (private).

---

### bunkies - Bunkie's - Tiny Cabins on the Property

The container: each cabin's back wall hides the interior except the vertical gaps; the strip sees the fronts. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `bunkies.cabin-wall-one` | Cabin One's back wall | wall | full | opaque | fixed | whole-body | the back of the first cabin, closest to the house | Shrunk pine boards leave vertical gaps at eye level when crouched. |
| `bunkies.cabin-wall-two` | Cabin Two's back wall | wall | full | opaque | fixed | whole-body | the back of the middle cabin | The same shrunk boards and vertical gaps. |
| `bunkies.cabin-wall-three` | Cabin Three's back wall | wall | full | opaque | fixed | whole-body | the back of the far cabin, against the trees | The tree line is a few steps from the boards. |
| `bunkies.cabin-doors` | the cabin doors | doorway | full | opaque | door-swing | whole-body | the front of each cabin | Solid doors; they lock from inside. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `bunkies.strip` | the grass strip between the cabins | standing | standing | - | the cabins | the row's front |
| `bunkies.tree-line` | the tree line behind the cabins | kneeling | kneeling | - | the cabin backs | the dark edge of the yard |
| `bunkies.door-one` | Cabin One's door | door | standing | - | the strip | the first cabin |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `bunkies.tree-line` | `bunkies.cabin-wall-one` | `bunkies.cabin-wall-one` | **partial** | vertical strips of the interior: light, movement crossing the gaps, the bed frame's creak; not a whole body | Crouched at the back wall, the gaps at eye level. |
| `bunkies.tree-line` | `bunkies.cabin-wall-two` | `bunkies.cabin-wall-two` | **partial** | the same vertical strips in the middle cabin | The middle cabin's back. |
| `bunkies.tree-line` | `bunkies.cabin-wall-three` | `bunkies.cabin-wall-three` | **partial** | the strips in the far cabin; the tree line is a few steps from its boards | The far cabin, closest to the trees. |
| `bunkies.strip` | `bunkies.door-one` | - | **clear** | Cabin One's door and whoever is before it | The strip runs along the fronts. |
| `bunkies.door-one` | `bunkies.strip` | - | **clear** | the strip and the next cabin | The door opens onto the grass. |

**Facade spots**

- none.

---

### bunkie-one - Bunkie One

A private cabin: the door and the window both see the bed; the dresser hides a crouch from the window only. The voyeur line is the back-wall gap recorded in the container. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `bunkie-one.door` | the door | doorway | full | opaque | door-swing | whole-body | the cabin door | Solid pine; it locks from inside. |
| `bunkie-one.dresser` | the dresser | dresser | waist | opaque | fixed | lower-body, seated-act | against the wall opposite the bed | A low dresser; it hides a body crouched behind it from the window. |
| `bunkie-one.bed` | the bed | bed | lap | opaque | fixed | lower-body, seated-act | the full mattress on its low frame | From the door the bed hides little standing; from a crouch in front of it, the lap. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `bunkie-one.on-bed` | the bed | bed-edge | seated | wife, other | the door | the room's centre |
| `bunkie-one.at-door` | the door | door | standing | - | the bed | the south wall |
| `bunkie-one.window` | the window | window | standing | - | the bed | the side wall |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `bunkie-one.at-door` | `bunkie-one.on-bed` | - | **clear** | the bed and anyone on it | A small room, the bed in view. |
| `bunkie-one.window` | `bunkie-one.on-bed` | - | **clear** | the bed from the side | The window looks across the room. |
| `bunkie-one.window` | `bunkie-one.dresser` | `bunkie-one.dresser` | **blocked** | nothing behind the dresser | The dresser stands against the wall. |
| `bunkie-one.at-door` | `bunkie-one.dresser` | `bunkie-one.dresser` | **partial** | the dresser and the floor before it; a body behind it hidden | The dresser's low bulk. |

**Facade spots**

- none.

---

### bunkie-two - Bunkie Two

As Cabin One, with the window onto the other cabins. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `bunkie-two.door` | the door | doorway | full | opaque | door-swing | whole-body | the cabin door | Solid pine; it locks from inside. |
| `bunkie-two.dresser` | the dresser | dresser | waist | opaque | fixed | lower-body, seated-act | against the wall opposite the bed | A low dresser; it hides a body crouched behind it from the window. |
| `bunkie-two.bed` | the bed | bed | lap | opaque | fixed | lower-body, seated-act | the full mattress on its low frame | From the door the bed hides little standing; from a crouch in front of it, the lap. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `bunkie-two.on-bed` | the bed | bed-edge | seated | wife, other | the door | the room's centre |
| `bunkie-two.at-door` | the door | door | standing | - | the bed | the front wall |
| `bunkie-two.window` | the window | window | standing | - | the bed | the side wall, onto the other cabins |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `bunkie-two.at-door` | `bunkie-two.on-bed` | - | **clear** | the bed and anyone on it | A small room, the bed in view. |
| `bunkie-two.window` | `bunkie-two.on-bed` | - | **clear** | the bed from the side | The window looks across the room. |
| `bunkie-two.window` | `bunkie-two.dresser` | `bunkie-two.dresser` | **blocked** | nothing behind the dresser | The dresser stands against the wall. |
| `bunkie-two.at-door` | `bunkie-two.dresser` | `bunkie-two.dresser` | **partial** | the dresser and the floor before it; a body behind it hidden | The dresser's low bulk. |

**Facade spots**

- none.

---

### bunkie-three - Bunkie Three

As Cabin One, with the window onto the tree line and the back-wall gaps closest to the trees. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `bunkie-three.door` | the door | doorway | full | opaque | door-swing | whole-body | the cabin door | Solid pine; it locks from inside. |
| `bunkie-three.dresser` | the dresser | dresser | waist | opaque | fixed | lower-body, seated-act | against the wall opposite the bed | A low dresser; it hides a body crouched behind it from the window. |
| `bunkie-three.bed` | the bed | bed | lap | opaque | fixed | lower-body, seated-act | the full mattress on its low frame | From the door the bed hides little standing; from a crouch in front of it, the lap. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `bunkie-three.on-bed` | the bed | bed-edge | seated | wife, other | the door | the room's centre |
| `bunkie-three.at-door` | the door | door | standing | - | the bed | the front wall |
| `bunkie-three.window` | the window | window | standing | - | the bed | the side wall, onto the tree line |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `bunkie-three.at-door` | `bunkie-three.on-bed` | - | **clear** | the bed and anyone on it | A small room, the bed in view. |
| `bunkie-three.window` | `bunkie-three.on-bed` | - | **clear** | the bed from the side | The window looks across the room. |
| `bunkie-three.window` | `bunkie-three.dresser` | `bunkie-three.dresser` | **blocked** | nothing behind the dresser | The dresser stands against the wall. |
| `bunkie-three.at-door` | `bunkie-three.dresser` | `bunkie-three.dresser` | **partial** | the dresser and the floor before it; a body behind it hidden | The dresser's low bulk. |

**Facade spots**

- none.

---

### den - The Den - Other Man's Overnight Room

The other man's room: the door and the desk see the sofa; the utility panel gives a floor-level strip through the baseboard gap; the drawn blinds pass shapes. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `den.door` | the solid door | doorway | full | opaque | door-swing | whole-body | the back hall door | It locks from inside. |
| `den.sofa` | the sleeper sofa | sofa | waist | opaque | fixed | lap, lower-body, seated-act | made up with sheets, the centre of the room | A low sleeper; from the door it hides the lap of a pair on it at the angle, not the heads. |
| `den.dresser` | the low dresser | dresser | waist | opaque | fixed | lower-body | against the wall by the door | The low dresser hides a body crouched behind it from the desk. |
| `den.blinds` | the drawn blinds | blind | full | translucent | fixed | faces, whole-body | the desk window | The blinds are drawn; the desk lamp throws shapes on them, not detail. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `den.on-sofa` | the sleeper sofa | bed-edge | seated | other | the door | the centre |
| `den.desk` | the desk | chair | seated | - | the sofa | under the window |
| `den.at-door` | the door | door | standing | - | the sofa | the back hall side |
| `den.utility` | the utility-room access panel | pass-through | kneeling | - | the gap under the den's baseboard | the wall cavity |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `den.at-door` | `den.on-sofa` | - | **clear** | the sofa and anyone on it | The den is one room. |
| `den.desk` | `den.on-sofa` | - | **clear** | the sofa from the window side | The desk looks across. |
| `den.utility` | `den.on-sofa` | - | **partial** | a floor-level strip: the edge of the sleeper sofa, feet, movement in the desk-lamp glow | The gap under the baseboard is a quarter inch. |
| `den.desk` | `den.blinds` | `den.blinds` | **partial** | shapes on the blinds, the lamp glow; no detail | The blinds are drawn. |

**Facade spots**

- none.

---

### guest-room - Guest Room

The marriage room: the door and the closet are the two lines; the dresser mirror returns the bed to the door; the curtain passes shapes from the porch roof. No facade.

**Cover zones**

| id | label | kind | height | opacity | fixed | covers | position | note |
|---|---|---|---|---|---|---|---|---|
| `guest-room.bed` | the double bed | bed | lap | opaque | fixed | lower-body, seated-act | the centre of the room | A low bed; from the door it hides the lap at the angle, not the heads. |
| `guest-room.dresser` | the pine dresser | dresser | waist | opaque | fixed | lower-body | against the wall | It hides a body crouched behind it from the door. |
| `guest-room.mirror` | the dresser mirror | mirror | full | reflective | fixed | whole-body | above the dresser, facing the bed | It hides nothing; it returns the room to the door and the closet. |
| `guest-room.closet` | the closet's louvered doors | closet | full | translucent | door-swing | whole-body, faces | the east wall | The slats give a narrow line of sight to the bed and the mirror. |
| `guest-room.curtain` | the thin curtain | curtain | full | translucent | fixed | whole-body, faces | the window over the drive | The porch roof is level with the sash; the lit room shows shapes through the curtain. |

**Vantages**

| id | label | kind | height | occupied by | facing | position |
|---|---|---|---|---|---|---|
| `guest-room.on-bed` | the bed | bed-edge | seated | husband, wife | the door | the room's centre |
| `guest-room.door` | the door | door | standing | - | the bed | the hall side |
| `guest-room.at-dresser` | the dresser | standing | standing | - | the bed | the north wall |
| `guest-room.in-closet` | inside the closet | standing | standing | - | the bed through the louvres | the east wall |
| `guest-room.window` | the window | window | standing | - | the bed | the front wall |

**Sightlines**

| from | to | blocked by | state | reveals | note |
|---|---|---|---|---|---|
| `guest-room.door` | `guest-room.on-bed` | - | **clear** | the bed and anyone on it | The room is small and the bed faces the door. |
| `guest-room.in-closet` | `guest-room.on-bed` | `guest-room.closet` | **partial** | a narrow line through the louvres: the bed, the dresser mirror, movement | The slats are narrow. |
| `guest-room.door` | `guest-room.mirror` | `guest-room.mirror` | **partial** | the bed reflected in the glass: the whole room from the door's angle | The mirror is a reflective cover; it returns the line, not blocks it. |
| `guest-room.window` | `guest-room.on-bed` | `guest-room.curtain` | **partial** | shapes through the curtain; the lit room, the bed's movement | The porch roof is level with the sash. |
| `guest-room.at-dresser` | `guest-room.on-bed` | - | **clear** | the bed from beside the mirror | Standing at the dresser. |

**Facade spots**

- none.

---

## The cross-room pass

The per-room graphs already carry the rooms' own doors. The cross-room edges the party uses:

| edge | reading |
|---|---|
| living-room <-> kitchen (doorway) | clear; the kitchen's dining-door vantage sees the counter's near end |
| living-room <-> hallway (entry) | clear; the entry sees the open floor and the dining table |
| hallway <-> game-room (door) | clear when open; the game room's door is the room's own vantage |
| hallway <-> den / guest-room stairs | clear along the hall; the stair turn breaks the game-room-to-kitchen line |
| kitchen <-> garden (back door) | clear; the back door opens along the counter |
| garden <-> hot-tub (bamboo gap) | partial through the thinned stalks at eye level; the voyeur line |
| bunkies <-> garden (path) | clear; the strip sees the cabin fronts |

**Movement a husband/guest can take during a beat.** The game room's door and the hallway are the interruption path;
the living room's entry and kitchen doorway are the open-floor leaks; the garden door and the bamboo gap are the tub's
only approach. A `walkIn` is the room's door, not a sightline; the two are recorded separately.

## The real-world check (per facade room)

- **living-room**: seated eye about 4 ft, the dining table 30 in at 18 ft - the far side's lap sits below the over-table line; the entry at standing height over the open floor sees it. The couch back is 34 in; from the hearth the spot behind the couch is behind the husband's own back; from the entry the heads clear the back at ~32-34 in and the hands do not.
- **kitchen**: standing eye 5'6" at the dining doorway, the counter 36 in at 6-8 ft - the hips are below the counter edge; the heads and hands above it. From the back hall the fridge (70 in, 30 in deep) occludes the counter's end.
- **game-room**: standing eye 5'6" at the pool rail, the couch back 32 in at 12 ft - the line over the back reaches ~29 in at the couple, so the lap (24-26 in) is hidden and the shoulders are visible; the card table 30 in at 3 ft from a seated 4-ft eye hides the lap and shows the hands. The card chair is side-on to the couch, so it sees the lap; that is recorded as `clear`, not as a facade spot.


## The private relocation: encounter risk (D-263)

The room graph answers **"can the act be seen?"**; it does not answer **"if the pair are seen going in, or the husband
finds them, how bad is the explanation?"** That second question is the reason Bunkie One was the default destination: it is
the most private place in the Party and the least explainable one. D-263 adds the second axis and removes the old owner
bonus, which was its proxy.

`score = privacy - effectiveRisk`, where

```
effectiveRisk = place.encounterRisk
              x husband factor (participant 0.15, co-present 1.25, nearby 1.15, elsewhere 0.9, absent 0.5, unknown 0.8)
              x traffic        (none 0.9, low 1.0, high 1.15)
              x discretion     (relaxed 0.9, normal 1.0, critical 1.15)
              x quiet house    (0.8 when the night has emptied it)
              x (1 - pair risk tolerance / 100)
```

The pair's tolerance is the average of her half (exhibitionism, thrill, a lowered boundary) and his half (pursuit,
assertiveness); the wife's half alone when no other man is cast. The result is a rank, not a probability, and every factor
is written into the journal's `Reasons`.

| place | privacy | encounter risk | what the risk says |
|---|---|---|---|
| den | 80 | **20** | his own room; he has a reason to be there and she could be talking to him |
| garden | 90 | 40 | "we were getting air"; alone at night is noticed but explainable |
| hot-tub | 85 | 35 | "we were in the tub"; a shared amenity, swimwear and steam |
| bunkie-one | 90 | **85** | an unassigned cabin, closest to the house; the walk is seen, the door locks |
| bunkie-two | 90 | 80 | the middle cabin |
| bunkie-three | 90 | 75 | the far cabin; the dark hides the walk, not the explanation |
| guest-room | 75 | **95** | the spare room they are staying in; another man in there is the hardest thing to explain |
| living / kitchen | 20 / 15 | 5 | the party is in these rooms; being there is what everyone is doing |
| game-room | 25 | 10 | a shared party room; the act is the risk, not the presence |
| hallway | 10 | 10 | people pass through |

For a calm pair (husband in the hall, party at high traffic/critical discretion, low tolerance) the den scores ~58, the
garden ~56, the hot tub ~55, the bunkie ~17 and the guest room negative: the pair take the den. A pair whose state earns
the tolerance (exhibitionism, thrill, pursuit) can still take a bunkie. The risk is a **cost in the ranking, never a
gate**: a high-risk room is chosen when the pair's state or the alternatives make it the best read.

The values are authored per place in `content/drama/location-risk/party.json` and `campground.json`, applied by
`drama-encounter-risk`. A private place (privacy >= 67) without a risk is a named projection failure, never ranked as
harmless.

## Open items / follow-ups

- **A new session is the acceptance.** No session was run for this pass (the harness is opt-in); the DB, the projection,
  the brief, the prompt and the verifier are covered by targeted tests, but the prose effect is night-unproven.
- **The act's staging and the room's spot are two descriptions.** `ActStaging` chooses a position from the place's
  surfaces; `ReadFacade` chooses the room's best cover for the act family. They agree in the authored rooms but are not
  yet one computation; a later pass could make the staging prefer the facade spot when the scene is a facade.
- **`Vantage.OccupiedBy` is the typical seat, not the runtime position.** The engine still does not track a character's
  exact spot inside a room; the reading is the room's, and the verifier checks the plan's claim, not the prose's blocking.
- **Other scenarios** author no room graph (the campground pack's `locations[]` is empty); the graph is all-or-none per
  place, so they are unchanged. A place with no graph prints no block and reads as before.
