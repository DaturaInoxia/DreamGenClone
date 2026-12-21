# The Party - location inventory (what every room already has)

**Source.** Generated from the dev DB (`DreamGenClone.Web/data/dreamgenclone.dev.db`), scenario
`a3f6e87d-a6b0-4161-9888-efec7db35039` - the scenario's linked location nodes plus every descendant,
`DramaInclude = 1`, authored sort order. The Asset Manager row is the single author of a Drama place (operator
ruling B, 2026-11-30; `DramaLocationsProjector`), so this is the data the engine actually projects at session
creation - not the pack's `locations[]` (empty for the Party).

**What this file is.** The inventory for the cover/sightline design pass. It records what each room already
authors; the design (cover objects, viewpoints, sightlines, facade spots) is added room by room, after the
operator's rulings, in `COVER-SIGHTLINE-PARTY-DESIGN.md`.

**Count.** 12 location assets in 9 walkable places plus 3 bunkie cabins as sub-rooms of the `bunkies`
container: living-room, kitchen, hallway, game-room, garden, hot-tub, bunkies (container), bunkie-one/two/three,
den, guest-room. `Locations[]` links 7 nodes (living-room, hallway, game-room, garden, bunkies, den, guest-room);
kitchen is a child of living-room and hot-tub a child of garden; the three cabins are children of bunkies.

**Field vocabulary (as authored today).**

| field | vocabulary |
|---|---|
| `privacy` | 0..100 (0 = no privacy, 100 = fully private) |
| `undressLimit` | `none` / `partial` / `full` |
| `sound` | `quiet` / `muffled` / `carries` |
| `walkIn` | bool - someone can come in unannounced |
| `opportunity` | `brief` / `some` / `long` / `open` |
| `ownerRole` | `husband-wife` / `other` / `shared` / `none` |
| `surfaces` | the body can be put against/on: `table`, `seat`, `floor`, `wall`, `bed`, `counter`, `bench`, `water`, `ledge`, `tree` |
| `facilities` | `water`, `shower`, `mirror`, `blind`, `lock` |
| `garmentHints` | wardrobe hint (e.g. `Swimwear`) |

---

## bunkie-one - Bunkie One

| | |
|---|---|
| asset id | `d4e5f6a7b8c94abb22aabbccddeeff04` |
| drama id | `bunkie-one` |
| parent | `0418de7f155a4544a9ac65bbbecdb14a` |
| scenario location id | (sub-room, none) |
| privacy | 90 |
| undressLimit | `full` |
| sound | `muffled` |
| walkIn | 1 |
| opportunity | `long` |
| ownerRole | `none` |
| garmentHints | (none authored) |
| pathHints | 41 |
| surfaces | ['bed','floor','wall','bench'] |
| facilities | ['lock'] |
| adjacent | ['bunkies'] |

**Description (verbatim).**

> The first cabin, closest to the house: a full mattress on a simple frame, a dresser, a wall heater, and a hook on the door. Pine paneling, a plywood floor, one window facing the yard. The heater ticks; the room is close and warm.

**Voyeur description (verbatim).**

> At the back wall of the first cabin, the shrunk pine boards leave vertical gaps at eye level when crouched. Interior light spills through them; movement crosses the strips. The floor seam near the bed carries the frame's creak, and the grass behind is quiet.

---

## hot-tub - Hot Tub Deck

| | |
|---|---|
| asset id | `c3d4e5f6a7b849aa11aabbccddeeff03` |
| drama id | `hot-tub` |
| parent | `9ad981cc7450441ca0ca7ad39c6dfb08` |
| scenario location id | (sub-room, none) |
| privacy | 85 |
| undressLimit | `partial` |
| sound | `carries` |
| walkIn | 0 |
| opportunity | `some` |
| ownerRole | `shared` |
| garmentHints | `Swimwear` |
| pathHints | 171 |
| surfaces | ['water','ledge','floor'] |
| facilities | ['water'] |
| adjacent | ['garden'] |

**Description (verbatim).**

> A cedar deck six feet beyond the bamboo, with a four-seat hot tub, steam rising and the jets running. The bamboo reads as a solid green wall from here, and the deck is private from the house. A single low light warms the water.

**Voyeur description (verbatim).**

> (none authored)

---

## living-room - Living and Dining Room

| | |
|---|---|
| asset id | `a1b2c3d4e5f6478899aabbccddeeff01` |
| drama id | `living-room` |
| parent | `f16664f4e9004c3191f2bef0f20e1a0a` |
| scenario location id | `8f2c4a61-3b7d-4e95-9c08-6a1d2e3f4b5c` |
| privacy | 20 |
| undressLimit | `none` |
| sound | `carries` |
| walkIn | 1 |
| opportunity | `brief` |
| ownerRole | `shared` |
| garmentHints | (none authored) |
| pathHints | 210 |
| surfaces | ['floor','seat','table','wall'] |
| facilities | [] |
| adjacent | ['kitchen','hallway','garden'] |

**Description (verbatim).**

> The front of the house is one open room: a long dining table pushed to one side, two couches around a fireplace, and a wide front window with the drive beyond. The party is loudest here. The kitchen is through a doorway at the back; the stairs and the back hall are off the entry.

**Voyeur description (verbatim).**

> (none authored)

---

## bunkie-two - Bunkie Two

| | |
|---|---|
| asset id | `e5f6a7b8c9da4bcc33aabbccddeeff05` |
| drama id | `bunkie-two` |
| parent | `0418de7f155a4544a9ac65bbbecdb14a` |
| scenario location id | (sub-room, none) |
| privacy | 90 |
| undressLimit | `full` |
| sound | `muffled` |
| walkIn | 1 |
| opportunity | `long` |
| ownerRole | `none` |
| garmentHints | (none authored) |
| pathHints | 41 |
| surfaces | ['bed','floor','wall','bench'] |
| facilities | ['lock'] |
| adjacent | ['bunkies'] |

**Description (verbatim).**

> The middle cabin: a full mattress, a dresser, a wall heater, a hook on the door. Pine paneling and a plywood floor, one window facing the yard and the other two cabins. The heater ticks; the room is close and warm.

**Voyeur description (verbatim).**

> At the back wall of the middle cabin, the pine boards leave thin vertical gaps at eye level when crouched. Light and movement show through them; the bed frame creaks through the floor seam. The tree line is close and the grass is quiet.

---

## game-room - Game Room

| | |
|---|---|
| asset id | `7f12b3288b4647619a40bb79f2f47906` |
| drama id | `game-room` |
| parent | `f16664f4e9004c3191f2bef0f20e1a0a` |
| scenario location id | `f396764c-4584-4612-b6e5-918a4196054a` |
| privacy | 25 |
| undressLimit | `partial` |
| sound | `carries` |
| walkIn | 1 |
| opportunity | `some` |
| ownerRole | `shared` |
| garmentHints | (none authored) |
| pathHints | 168 |
| surfaces | ['table','seat','floor','wall'] |
| facilities | [] |
| adjacent | ['living-room','hallway'] |

**Description (verbatim).**

> A converted back room with a pool table under a low green pendant, a card table by the window, and a small bar in the corner. The door closes, but the party is still audible through the wall. The window looks out on the side yard and the path to the garden.

**Voyeur description (verbatim).**

> (none authored)

---

## kitchen - Kitchen

| | |
|---|---|
| asset id | `b2c3d4e5f6a7489900aabbccddeeff02` |
| drama id | `kitchen` |
| parent | `a1b2c3d4e5f6478899aabbccddeeff01` |
| scenario location id | (sub-room, none) |
| privacy | 15 |
| undressLimit | `none` |
| sound | `carries` |
| walkIn | 1 |
| opportunity | `brief` |
| ownerRole | `shared` |
| garmentHints | (none authored) |
| pathHints | 160 |
| surfaces | ['counter','floor','wall'] |
| facilities | ['water'] |
| adjacent | ['living-room','hallway'] |

**Description (verbatim).**

> The kitchen runs behind the dining room: a long counter, a stove, a fridge covered in magnets, and a back door onto the garden path. The party is muffled here. A short hall at the far end leads to the den and the back door.

**Voyeur description (verbatim).**

> (none authored)

---

## bunkie-three - Bunkie Three

| | |
|---|---|
| asset id | `f6a7b8c9daeb4cdd44aabbccddeeff06` |
| drama id | `bunkie-three` |
| parent | `0418de7f155a4544a9ac65bbbecdb14a` |
| scenario location id | (sub-room, none) |
| privacy | 90 |
| undressLimit | `full` |
| sound | `muffled` |
| walkIn | 1 |
| opportunity | `long` |
| ownerRole | `none` |
| garmentHints | (none authored) |
| pathHints | 41 |
| surfaces | ['bed','floor','wall','bench'] |
| facilities | ['lock'] |
| adjacent | ['bunkies'] |

**Description (verbatim).**

> The far cabin, back against the trees: a full mattress, a dresser, a wall heater, a hook on the door. Pine paneling, a plywood floor, one window facing the yard and the dark tree line beyond. The heater ticks; the room is close and warm.

**Voyeur description (verbatim).**

> At the back wall of the far cabin, the tree line is a few steps from the pine boards. The shrunk boards leave vertical gaps; interior light and movement show through them. The bed frame carries through the floor seam; the footing outside is pine needles and quiet.

---

## guest-room - Guest Room

| | |
|---|---|
| asset id | `930bde5e5c3b4674ae5ed60ba1c3e7a6` |
| drama id | `guest-room` |
| parent | `f16664f4e9004c3191f2bef0f20e1a0a` |
| scenario location id | `591db697-f95e-4aff-b8b6-34ad4c53d3e8` |
| privacy | 75 |
| undressLimit | `full` |
| sound | `muffled` |
| walkIn | 1 |
| opportunity | `long` |
| ownerRole | `husband-wife` |
| garmentHints | (none authored) |
| pathHints | 41 |
| surfaces | ['bed','wall','floor','seat'] |
| facilities | ['mirror','lock'] |
| adjacent | ['hallway'] |

**Description (verbatim).**

> A quiet upstairs bedroom at the front of the house: a double bed with a quilted coverlet, a pine dresser and mirror, a closet with louvered doors, and a window over the drive. The party is a murmur through the floor; the door has a privacy lock.

**Voyeur description (verbatim).**

> From the closet, the louvered door leaves a narrow line of sight to the bed and the dresser mirror. The porch roof outside the window is level with the sash; when the room is lit, the thin curtain shows shapes. The party below covers small sounds, but the upstairs hall is quiet.

---

## den - The Den — Other Man's Overnight Room

| | |
|---|---|
| asset id | `d80dd80e401c477a91dbfcab4f114c04` |
| drama id | `den` |
| parent | `f16664f4e9004c3191f2bef0f20e1a0a` |
| scenario location id | `92ae907b-2411-436f-ae99-7637dfefe4ec` |
| privacy | 80 |
| undressLimit | `full` |
| sound | `muffled` |
| walkIn | 1 |
| opportunity | `long` |
| ownerRole | `other` |
| garmentHints | (none authored) |
| pathHints | 173 |
| surfaces | ['bed','seat','floor','wall'] |
| facilities | ['lock'] |
| adjacent | ['hallway'] |

**Description (verbatim).**

> A ground-floor room off the back hall, converted from a home office: a sleeper sofa made up with sheets, a low dresser, and a desk under a window with the blinds drawn. The door is solid and locks from inside. The wall it shares with the utility room has a water-heater access panel.

**Voyeur description (verbatim).**

> In the utility room, the water-heater access panel comes off with four turn-latches. Crouched in the wall cavity with the insulation pushed aside, a quarter-inch gap under the den's baseboard gives a floor-level strip of the room: the edge of the sleeper sofa, feet, movement in the desk-lamp glow. Voices carry clearly through the open cavity; the water heater covers the rest.

---

## hallway - Hallway

| | |
|---|---|
| asset id | `7a1f3c9e5b2d4f6081a2b3c4d5e6f708` |
| drama id | `hallway` |
| parent | `f16664f4e9004c3191f2bef0f20e1a0a` |
| scenario location id | `d2e4f6a8-1b3c-4d5e-9f70-8192a3b4c5d6` |
| privacy | 10 |
| undressLimit | `none` |
| sound | `carries` |
| walkIn | 1 |
| opportunity | `brief` |
| ownerRole | `shared` |
| garmentHints | (none authored) |
| pathHints | 176 |
| surfaces | ['wall','floor'] |
| facilities | [] |
| adjacent | ['living-room','game-room','guest-room','kitchen','den'] |

**Description (verbatim).**

> A narrow carpeted hall at the centre of the house: a low lamp at the far end, coats heaped on the newel post, and doors to the living room, game room, guest room and kitchen. The party is a muffled roar through the walls; the stairs to the guest room are at the front.

**Voyeur description (verbatim).**

> (none authored)

---

## bunkies - Bunkie's — Tiny Cabins on the Property

| | |
|---|---|
| asset id | `0418de7f155a4544a9ac65bbbecdb14a` |
| drama id | `bunkies` |
| parent | `f16664f4e9004c3191f2bef0f20e1a0a` |
| scenario location id | `f3d6db69-2ee8-4cf3-938d-f0684e146029` |
| privacy | 85 |
| undressLimit | `full` |
| sound | `muffled` |
| walkIn | 1 |
| opportunity | `long` |
| ownerRole | `none` |
| garmentHints | (none authored) |
| pathHints | 173 |
| surfaces | ['bed','floor','wall','bench'] |
| facilities | ['lock'] |
| adjacent | ['garden','hallway'] |

**Description (verbatim).**

> Three small sleeping cabins stand in a row along the tree line at the back of the property. Wood siding, metal roofs, one door and one window each, with a narrow strip of grass and pine needles between them and the trees.

**Voyeur description (verbatim).**

> From the tree line behind the cabins, the gaps in the pine board walls show thin vertical lines of interior light. Crouched at the back wall, movement inside crosses the gaps; the bed frame carries through the floor. The grass crossing is open, the footing pine needles and quiet.

---

## garden - Secluded Garden — Hot Tub Overlook

| | |
|---|---|
| asset id | `9ad981cc7450441ca0ca7ad39c6dfb08` |
| drama id | `garden` |
| parent | `f16664f4e9004c3191f2bef0f20e1a0a` |
| scenario location id | `7c08e220-e1ea-4786-99a1-30f1273d4051` |
| privacy | 90 |
| undressLimit | `full` |
| sound | `carries` |
| walkIn | 0 |
| opportunity | `long` |
| ownerRole | `shared` |
| garmentHints | (none authored) |
| pathHints | 139 |
| surfaces | ['bench','tree','floor','wall'] |
| facilities | [] |
| adjacent | ['living-room','hot-tub','bunkies'] |

**Description (verbatim).**

> A walled garden behind the house: a flagstone path, jasmine and climbing roses on cedar trellises, a stone bench under a wisteria-draped pergola, and a small fountain. A dense screen of bamboo separates it from the hot tub deck; from the bench, the stalks open at eye level.

**Voyeur description (verbatim).**

> From the stone bench under the pergola, the bamboo screen opens at eye level. Six feet beyond, the hot tub deck is in vertical slices: steam, the rim light on the water, bodies shifting in the tub. The fountain covers breathing but not the jets cycling or water displacement; the gravel path from the house is the only approach.

---

