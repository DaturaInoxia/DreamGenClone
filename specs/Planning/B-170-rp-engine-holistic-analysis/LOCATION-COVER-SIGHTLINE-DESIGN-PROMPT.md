# Location Cover & Sightline Design — the implementation discussion prompt

> **Status 2026-12-08: the design was ruled and implemented (D-239).** The operator ruled the data home (new
> `SceneAssets` JSON columns), the engine scope (prompt + exposure + verifier) and the authoring path (the
> `drama-room-graph` command); the model, the readers and the per-room Party data are landed. The per-room design pack
> is `COVER-SIGHTLINE-PARTY-DESIGN.md`, the content is `content/drama/room-graph/party.json`, and the decision is
> `DECISIONS.md` D-239. This prompt remains as the design brief the work was measured against.

**What this is.** A design-discussion prompt to start the cover/sightline work on the location model. It was **not** a
coding task when written; the deliverable was (1) the agreed data model, (2) a per-room design pack for every location
in the scenario, and (3) the engine integration + test plan. No app, pack or code changes were made in the design
sessions; the operator ruled on the open questions, then the implementation started from the ruled design.

**How to use it.** Run it once with the whole scenario (all rooms), or once per room with the room substituted. The
instructions in §6 are re-usable per room; §7 is the per-room output template. Every factual claim about the engine,
content or a night carries `[code]`, `[journal]` or `[inference]` per `AGENTS.md`.

---

## 1. What it is trying to achieve

The facade encounter — an act at the party, in front of the husband, that reads as ordinary — needs the place to make it
**plausible in a real room**. Today the engine knows a place's `privacy`, `surfaces`, `facilities`, `sound`, `walkIn`,
`opportunity`, `undressLimit`, `ownerRole` and `voyeurDescription` `[code,
DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs:109-148]`, but it has no model of:

- **what can hide an act** (the table's edge, the bar, the sofa back, the counter, a doorway, a curtain, the bed, the
  stairs) and how much of the body it hides;
- **who can see what from where** (the husband's chair, the bar stool, the door, the window, the mirror, the pass-through)
  and how the cover objects sit between them;
- **how those sightlines relate to one another** in the same room (the table that hides the lap from the husband's chair
  does not hide it from the guest at the bar; the mirror returns the sightline; the door swing opens one; the fire's
  shadow changes one).

The goal is the **data and the design basis** from which a facade beat can emerge naturally — not a rule that forces one.
The operator's ruling, 2026-12-08: *"i dont want for force facade, are there some location details or attributes that
can be added or test with different characters states."* — see `DECISIONS.md` **D-236**. The facade must be one possible
reading of the room, driven by the place's affordances and the characters' state, like every other beat.

**The concrete outcome wanted.** A room's authored data lets the writer (and the verifier) answer, for a real person in
that room: *if the husband is at his chair and the couple are behind the table, what does he actually see, what does the
guest at the bar see, what does the door reveal, and would the ordinary conversation still read true?* The facade prose
then comes from the room, not from invented blocking.

## 2. Why now — the evidence that motivated it

Session `1d4bfe43`, the party scenario `a3f6e87d`:

- the wife's state already favoured a facade act: `disposition.exhibitionism` **89.02**, `disposition.boundaryFirmness`
  **1.11**, `need.attention` 59.34, arousal 63.88; her husband's `disposition.attentiveness` **17.18** and
  `disposition.perceptiveness` **4.59**; the other man's `drive.pursuit` 63.16 `[journal, state after step 19 dims]`;
- the party rooms are public and low-privacy: living room 20 / `undressLimit` **none**, kitchen 15 / none, hallway 10 /
  none, game room 25 / **partial**; the private rooms are full: guest room 75 / full, bunkies 85 / full, den 80 / full
  `[journal, DB scenario a3f6e87d locations]`;
- step 20 chose `act.penetrative.lap`, a full-undress act, at the **bunkie**; the game room's `partial` could not host it
  `[journal, step 20 plan; code LocationDefinition.UndressLimit + ActStaging]`;
- the facade scene existed on paper (step 19's `brief.actKind: facade`, the husband present) but no **facade act** played;
  the act went private instead (`DRAMA-BACKLOG.md` **D-235**).

So the state is not the blocker; the room's affordances and the act/rung/place choice are. The cover/sightline data is
the missing half of "the room's affordances": `privacy` says how private it is, `surfaces` says what furniture is in it,
but neither says **what the furniture hides and who can see over it**.

## 3. The design basis (read these first)

- `AGENTS.md`; `specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md`; the newest
  `DRAMA-ENGINE-INTENT.md`; `DECISIONS.md` (D-235, D-236, D-228–D-233 for the night's context).
- The location model: `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs` — `LocationDefinition`
  (`Privacy`, `Adjacent`, `Description`, `VoyeurDescription`, `Surfaces`, `Facilities`, `Sound`, `WalkIn`, `Opportunity`,
  `OwnerRole`, `UndressLimit`, `GarmentHints`), `ActivityArena` (`ExpectedRoles`, `Tags`, `Draw`, the clock window),
  `ScenarioEnvironment` (`Traffic`, `Discretion`, `Opportunity`).
- The facade derivation: `DramaStepOrchestrator.SceneSituationFacts` and the `ActSituation` content
  (`actsituation.facade` / `.brief` / `.private` / `.open`): *cover or slip-away = brief; a private place with nobody
  else = private; the husband present = facade; everything else = open* `[code]`.
- The act's place/exposure: `ActStaging` (the exposure reading against the place's `UndressLimit`) and
  `ContractBuilder`'s staging clause `[code]`.
- The scenario's authored rooms (the current data), e.g. the game room: privacy 25, surfaces table/seat/floor/wall,
  sound carries, walk-in true, `undressLimit` partial `[journal, DB scenario a3f6e87d locations]`.
- The night's analysis: `artifacts/analysis/` and the backlog items `D-234`, `D-235`, `D-236`.

**Design stance.** The room is a real place: furniture has height, solidity and position; people sit, stand, lean and
turn; a sightline is blocked by what is between the eye and the body, and the same object can hide one part of the act
and not another. The model must not invent a "facade" flag; it must describe the room well enough that the writer can
stage a plausible facade — and the verifier can say when a staged one is not plausible.

## 4. The model to discuss (proposal, not a decision)

Two authored things per room, plus their relation:

### 4.1 Cover objects (`Cover`)

A physical object that can occlude a body or a body part from a viewpoint.

| field | meaning |
|---|---|
| `id` | stable, e.g. `game-room.pool-table`, `game-room.bar` |
| `label` | the room's word for it ("the pool table", "the bar", "the card table") |
| `kind` | table / bar / counter / island / sofa / chair-back / bed / doorway / curtain / screen / plant / fire / stair / pool-table / towel / blanket … |
| `height` | the occluding height in the room's terms: `lap` / `waist` / `chest` / `shoulder` / `full` (a table hides the lap/waist; the bar hides a standing couple's hips; a chair-back hides a seated lap; a curtain hides the full body) |
| `opacity` | `opaque` / `translucent` / `reflective` (the mirror/window glass) |
| `fixed` | fixed / movable / door-swing |
| `covers` | what it hides from a viewer: `lap` / `lower-body` / `standing-grope` / `seated-act` / `whole-body` / `faces` |
| `position` | where it is in the room, in the room's own terms ("the end of the kitchen run", "between the card table and the window") |
| `note` | the authored detail that makes it real (the card table is 30", the bar is 42", the sofa back is 34", the curtain is floor-length but not closed) |

### 4.2 Sightlines (`Sightlines`)

A line of sight from a **viewpoint** to a **target**, and what sits between.

| field | meaning |
|---|---|
| `id` | stable, e.g. `game-room.husband-chair → sofa` |
| `from` | a viewpoint: a seat/position (the husband's chair, the bar stool, the door, the window, a guest's chair, the pass-through) |
| `to` | a target: a surface/spot (the sofa, the table end, the bar corner, the hearth rug, the bed, the doorway) |
| `blockedBy` | the cover ids that occlude it, in order |
| `state` | `clear` / `partial` / `blocked` |
| `reveals` | what is visible along it (the face and shoulders; the hands above the table; nothing below the table; the reflection of the room) |
| `note` | the real-world reason: the seated eye level, the table height, the angle, the light, the crowd, the door swing |

### 4.3 The room graph, and the facade spots

- **Viewpoints** are the positions a person can occupy in the room — the husband's seat, the guests' seats, the bar, the
  door, the window, the pass-through, the hearth. They are also the `ActivityArena.ExpectedRoles`/`Presence` positions
  where relevant.
- **Facade spots** are the couple's positions that make a facade plausible: behind the table, at the bar with the husband
  on the far side, on the sofa with the back to his chair, in the doorway with the door shielding, behind the counter.
  Each is a (cover, viewpoint, sightline) triple, with the visible/hidden split stated.
- **The relations are the point**: the same cover that hides the lap from the husband's chair may not hide it from the
  guest at the bar, may be revealed by the mirror, may be opened by the door swing, and may be lost when the fire is lit
  or the lamp is turned down. The room graph records those relations, not just a list of furniture.

### 4.4 What the engine should do with it (questions to settle, not to code yet)

- Where does the data live: new `LocationDefinition` fields (`Cover`, `Sightlines`, `Viewpoints`, `FacadeSpots`)? Or a
  separate authored `LocationSightlines` entry? How do they relate to `Surfaces`, `Facilities`, `VoyeurDescription`,
  `Privacy`, `WalkIn`, `Sound` (no duplication; the sightline is the missing "who can see").
- The facade derivation (`husband present = facade`) stays the kind; the sightlines should refine the **exposure reading**
  (the `exposureOdds`/the `seen`/the cover) and the **act admissibility** (the `undressLimit` already gates the full act;
  the cover/sightline gate the *facade* act's plausibility).
- The scene brief and writer prompt: a `COVER & SIGHTLINES` (or `THE ROOM FROM HERE`) block, in the writer's language,
  naming the husband's vantage, the couple's spot and what he can/cannot see — so the prose stages the plausible version
  instead of inventing one.
- The verifier: a facade act staged with the husband's sightline `clear` (he would see) is a contradiction, the same
  class as the `locationDrift`; the deterministic check can read the sightline states. A `Consistency`/`Presence` class
  decision, and whether the current `Presence` `RejectStep` covers it.
- The act/rung/place choice (D-235's other half): the party rooms admit the lower-rung facade act; the full-undress act
  can only go to a full place. The sightlines must not become a back door to forcing the facade — they describe the room.

## 5. Constraints (non-negotiable)

- **No forcing (D-236).** The data describes the room; it never decides the beat. A facade is one possible reading.
- **Authored per place, no defaults.** Every field is authored for that room; a missing value is a load error (AGENTS).
  No "generic table" fallback.
- **Real-world plausibility.** The test is a person: at the husband's chair, in the light, with the crowd, would he see?
  If the data says `blocked`, the furniture, the height and the angle must justify it.
- **No duplication.** `Surfaces`/`Facilities`/`Privacy`/`Sound`/`WalkIn`/`VoyeurDescription` keep their meanings; the new
  data says what they cannot: the occluding objects and the sightline graph.
- **Design only.** No app, pack, code or test changes in the design session. The ruled design is the authority for the
  implementation pass.
- **The room is shared.** The sightlines are from the room's viewpoints (the husband, the guests, the door), not only
  the couple's; the facade must not break another character's plausible view.

## 6. Re-usable instructions — one room at a time

Apply this to every location, one room per pass. `<room>` is the location id/label; `<authored>` is its pack data
(`description`, `surfaces`, `facilities`, `sound`, `walkIn`, `privacy`, `undressLimit`, `ownerRole`,
`voyeurDescription`).

1. **Read the room as authored.** Restate the description, the surfaces, the facilities, the sound, the walk-in, the
   privacy, the undress limit, the owner, the voyeur description. Note what is already in the words and what is missing.
2. **Place the viewpoints.** List every position a person can occupy in the room that matters: the husband's seat/the
   card table, the bar, the door, the window, the pass-through, the hearth, the guests' chairs, the pool table, the bed
   edge. For each, the height (seated/standing), the facing, and what they are doing (cards, drinks, the fire).
3. **Inventory the cover objects.** For each piece of furniture/architecture in the room (from `surfaces` and the
   description, plus what a real room would have), decide: does it hide anything? Give it `kind`, `height`, `opacity`,
   `fixed`/movable, `covers`, `position`, and the real-world note (the height, the depth, the gap, the light).
4. **Draw the sightlines.** From each viewpoint to each candidate couple's spot: the straight line, the cover objects it
   crosses, the state (`clear`/`partial`/`blocked`), and what it reveals (the faces, the hands above the table, the lap
   below, nothing). Record the ones that matter; the room does not need a full N×N matrix, only the viewer/spot pairs the
   party and the facade actually use.
5. **Find the facade spots.** For the couple: which (cover, viewpoint) pairs make the act plausible — the husband sees the
   face and the ordinary talk but not the hands/the lap; the guest at the bar sees more or less; the door reveals on
   entry; the mirror returns it. State the visible/hidden split, the plausible deniability, and the failure mode (the
   husband turning, a guest crossing, the reflection, the lamp).
6. **Relate the sightlines.** The relations are the design: the same cover that hides one pair reveals another; the
   door swing opens a blocked line; the fire/lamplight changes the state; the crowd at the table blocks a view; the
   mirror/window glass returns one. Record the relations in the room graph, with the real-world reason.
7. **Run the real-world test.** At each facade spot: the seated/standing heights, the table/bar heights, the angle, the
   light, the depth of the room, the crowd. Would a person at the viewpoint actually see or not see? Where the answer is
   "no", fix the furniture/position or drop the spot. No magic.
8. **Record the room.** Fill §7 (the authored facts, the viewpoints, the cover objects, the sightline graph, the facade
   spots, the real-world check, the data proposal, the open questions). Keep the room's own words; the data is for the
   engine, the words are for the writer.
9. **Cross-room pass.** After the rooms: the doorway/window/pass-through lines between adjacent rooms, the sound (the
   `sound` carrying), the walk-in (the `walkIn`), the shared sightlines (the open plan, the hall), and the movement a
   guest/husband can make between rooms during the beat. Add the cross-room edges to the room graph.
10. **The engine mapping.** For each proposed field/edge, say which engine reader it feeds (the facade derivation, the
    exposure reading, the scene brief/prompt, the verifier, the act/place choice) and what changes. The questions in §4.4
    are the agenda; the operator rules.

## 7. Per-room output template

```
## <room id> — <label>

### Authored (from the pack)
- description: <verbatim>
- surfaces / facilities / sound / walk-in / privacy / undressLimit / ownerRole / voyeurDescription: <verbatim>

### Viewpoints
| id | label | kind (seat/door/window/bar/…) | height | facing | occupied by |

### Cover objects
| id | label | kind | height | opacity | fixed | covers | position | real-world note |

### Sightline graph
| from | to | blockedBy | state | reveals | real-world note |

### Facade spots
| spot (cover, couple's position) | husband's sightline | what he sees | what is hidden | failure mode |

### Real-world check
- the heights/angles/light/crowd: <the test, per spot>

### Data proposal
```json
{ "cover": [...], "sightlines": [...], "viewpoints": [...], "facadeSpots": [...] }
```

### Open questions for the operator
- …
```

## 8. The cross-room output (after the rooms)

- the adjacent-room sightlines (the door/window/pass-through), the sound, the walk-in;
- the movement paths a husband/guest can take during the beat, and which sightlines they cross;
- the scenarios/rooms that share a wall/opening, and the rooms where a facade is impossible (no cover, the husband's
  clear line) — recorded as such, not forced.

## 9. Engine integration questions (the agenda for the discussion)

1. The data shape: `LocationDefinition` fields vs a separate entry; the ids; the JSON schema; the validator; the pack
   version; the DB projection (the content is the source; a data task is data).
2. The facade derivation and the exposure reading: how the cover/sightline modifies the `exposureOdds`/`seen`/the
   `undressLimit` admissibility; the `ActSituation` kinds stay as they are.
3. The scene brief/writer prompt: the block, the writer's language, the word budget, the place in the prompt.
4. The verifier: does a facade act with a `clear` husband sightline become a `Presence`/`Consistency` violation? Which
   class/policy; the deterministic half.
5. The act/rung/place choice (D-235's other half): the lower-rung facade act in the party rooms; the full-undress act
   only in a full place — where the choice lives (the director/manager) and what the sightlines add.
6. The test plan: the unit tests (the schema/validation; the facade derivation; the sightline relations); the per-room
   data tests; the state matrix (the wife's exhibitionism, the husband's attentiveness/perceptiveness, the other man's
   pursuit) with the harness — **opt-in, one session per row** — measuring the facade-act rate.
7. The acceptance: a new session on the republished build + pack; the facade act reads plausible in a real room; no
   forced facade; the private/open/brief kinds still play.

## 10. Exit criteria for the design session

- the agreed data model (§4) with the field names/shape and the engine readers;
- a completed §7 pack for every room in the scenario (9 locations in `a3f6e87d`), plus the §8 cross-room pass;
- the engine integration answers (§9.1-5) and the test plan (§9.6);
- the operator's rulings recorded in `DECISIONS.md` (append-only) and the backlog item updated;
- the docs re-stamped (`HOLISTIC-STATE` §2/§4, the design doc) in the same pass.

**Do not** implement, edit the app/pack/tests, or run the harness in this session unless the operator asks. The design
is the deliverable; the implementation pass starts from it.
