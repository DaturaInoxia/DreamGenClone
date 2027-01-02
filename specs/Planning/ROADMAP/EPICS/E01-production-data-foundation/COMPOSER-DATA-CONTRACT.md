# E01 — Composition Composer data contract

**Status:** draft
**Role:** main source of requirements for E01 images (D-639)
**Example studied:** production group `1ef13a48-dd22-4e61-a38e-ba455d1a495b` (session `0b960363-0d3a-4891-afbd-913bd87280d4`, beat `b5`, moment `m2`, Omniscient, 7 images)

`[live]` = read from the running page, `[journal]` = read from the database, `[code]` = read in the implementation,
`[inference]` = not verified. Nothing was generated, saved or written.

## 1. Rule

Whatever records a Drama beat must supply everything the composer reads for this example, without reading prose later.

## 2. The record chain the page needs

`/production/{group}/composition` loads a production group, then compiles (once) a still brief from **five current,
completed records**. Any one missing or out of date stops the page `[code: SceneImageProductionService.GetOrCreateStillBriefAsync]`.

| Record | Table | Supplies to the image |
|---|---|---|
| Beat catalogue and beat | `SceneBeatCatalogues`, `SceneBeatCatalogueEntries` | Lineage |
| Beat production plan | `SceneBeatProductionPlans` | Typed references (`TypedReferencesJson`) |
| Moment set and moment | `SceneMomentSets`, `SceneMoments` | Temporal anchor, participants, composition rationale, production roles |
| Moment enrichment | `SceneMomentEnrichments` | The frozen state (§3) |
| Production group | `SceneImageProductionGroups` | Point of view, bound location image, saved prompt draft |

The brief (`CompiledMediaBriefs`) copies these and adds the frame ("blocking"). The prompt model reads a fact sheet made
from the brief, and code appends staging, reference and camera blocks
`[code: DeterministicMultimodalMediaCompiler.cs; StillBriefFactSheet.cs; SceneStagingStatement.cs]`.

## 3. Fields the beat must supply

"Trial" is whether the D-638 moment trial produced it.

| Field | Example | Used for | Drama source [inference] | Trial |
|---|---|---|---|---|
| **Per person** | | | | |
| `profileKey`, `characterId`, `name` | `p1`, id, Dean | Joins every reference to the person | Scenario character link | Name only |
| `involvement` | active, observer | Who is placed first | Presence record (P1) | No |
| `physicalLocation` | at the workbench | Fact sheet | Location reference and spot (P3, P4) | No |
| `at.anchor` | workbench | Staging | Named spot id (P4) | Partly |
| `at.posture` | bent over, feet flat | Staging | Writer's placement report (P4) | No |
| `facing.toward` | `p0`, workbench | Staging and **which face and body view is picked** | P4: a person, the camera or a spot | No |
| `position` | behind Becky, a foot apart | Fact sheet, view pick | P4 relations | Partly, as text |
| `actionOrObservation` | hand at her jaw | Fact sheet | Moment component (P5) | Yes |
| `sightline` | down at her mouth | Fact sheet, view pick | P1 / P5 | No |
| `visibleCharacterNames` | Becky | Character point of view | Presence record, who sees whom (P1) | As a hidden list |
| `clothing` | dress bunched at waist | Fact sheet, staging, nude or clothed wording | Garment record and state at that instant (P3) | No |
| `viewpointPitch`, `viewpointSubjectDistance` | empty | Character camera | Derived from placement | No |
| **Per moment** | | | | |
| `contacts[]` (from, part, to, target part, manner) | mouth on mouth, press | Staging | Act record plus P5 | No |
| `event.line`, `event.anchor` | tips her hips back, at the edge | The one event sentence | P5 | Partly |
| `location`, `timeOfDay` | maintenance shed, morning | Fact sheet | Location asset and clock | No |
| `lighting`, `environment`, `mood`, `objects` | sun strip; oil smell; hose | Fact sheet | Engine scene state (D-641) | No |
| `temporalAnchor`, `compositionRationale` | `e4`; why this instant | Brief, frame | P5 | Purpose only |
| `visualDescription`, `continuityState` | paragraph | Shown on the page only; removed from the brief | P5 | Picture text |
| **References** | | | | |
| Identity per person | pack v9 | Face and body images | Character in Asset Manager with an approved pack | No |
| Wardrobe per person | asset id | Clothing image | Garment asset id (P3) | No |
| Location | asset and image id | Background image | Location asset id (P3) | No |
| Voice per speaker | `voice-p1` | Audio later | Character voice | No |

## 4. What the page adds itself (the beat need not supply it)

| Input | Source today `[code]` |
|---|---|
| Image model, size | Operator, from Model Manager |
| Framing choices, camera height, placement override | Composition staging profile and operator |
| Left/right/depth seats | Code, from the cast list and involvement, **not from the story** |
| Face and body picks | Auto-filled from the approved pack using `facing` and the seat, only on models that take reference images |
| Location image | Seeded from the group's bound backdrop, which the operator binds |
| Wardrobe image | Operator only |
| Scene LoRA, pose, seed, explicitness, prompt edits, intent | Operator |
| Appearance text for a person without a reference | Scenario character |

## 5. Faults seen on the example page

These show what the recorded data must fix.

| Fault | Evidence | Requirement |
|---|---|---|
| Saved prompt names `<image4>` to `<image6>`, 3 images would be sent | `[live]` warning. Earlier images sent 6 `[journal]`, so the prompt was probably written then `[inference]` | Decide references before writing the prompt; recompile when they change |
| Becky gets no face or body reference | `[live]` "facing is toward workbench ... records no side" | Facing must always give a side relative to the camera |
| Prompt says "wide establishing shot"; the camera block says "medium shot" | `[live]` | One recorded framing |
| Becky, bare below the waist, is called "the clothed person" | `[live]`; only "nude/naked/unclothed" counts `[code: SceneStagingStatement.IsNude]` | Record clothing state as data |
| Dean is left and Becky right by rule, not by story | `[code]` see §4 | The recorded placement must drive the seats (studio change) |

Useful: the location image's binding already lists its features with left/centre/right and depth ("wooden workbench
in the center") `[journal]`. P4's named spots should come from that analysis.

## 6. Answer: is the trial moment data enough?

**No.** It gives who, the action, a rough layout and a hidden list. It lacks posture, facing, contacts, clothing,
sightline, place details and every reference. The composer would have no face or body picks and no staging.

## 7. What changes

| Phase | Change |
|---|---|
| P1 | Also record involvement and who sees whom |
| P3 | Character, garment and location asset ids; voice later |
| P4 | Posture, spot, facing and relations in the shape of §3 |
| P5 | The moment component's output is the §3 contract, not free text |
| S2 | Builder writes the §2 records by code (D-641); seats come from recorded placement; wardrobe auto-picked |
| Not assigned | Scene details (time of day, lighting, mood, objects) become engine state (D-641) |

Next check [inference]: rerun the moment trial asking for every §3 field on one beat, then, with approval to write test
records, open that moment in the composer and render it.

## 8. Not checked

- The enrichment parser's required-field rules, and whether the plan's other columns are validated on load.
- A character point-of-view page live.
- Pose, LoRA and sampler details; audio and video inputs.
