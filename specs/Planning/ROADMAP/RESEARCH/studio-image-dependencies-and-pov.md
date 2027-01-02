# What the studio needs to render an image, Omniscient and per character

**Status:** draft
**Date:** 2027-01-02
**For:** [E01](../EPICS/E01-production-data-foundation/EPIC.md), requirements E01-R1..R4 (D-633)

Read-only analysis. `[code]` means the implementation was read (by three delegated traces on 2027-01-02). Nothing was
run, and no database row was checked. `[inference]` marks proposals and anything not verified.

## 1. How an image is made today

| Step | Reads prose? | Output |
|---|---|---|
| 1. Catalogue (LLM) | Yes, the turn's interactions | Beats |
| 2. Production plan (LLM) | Yes | Events, dialogue, continuity |
| 3. Moment discovery (LLM) | Yes | Frozen moments |
| 4. Enrichment (LLM) | Yes, cited evidence and narrative | The frozen state: a JSON contract |
| 5. Still brief and POV projection (code) | No | One brief, projected per viewpoint |
| 6. Prompt (LLM) | No, only the fact sheet, appearance, settings, refinement and references | Image prompt |
| 7. Composer and render | No | Image |

`[code: SceneBeatCatalogueContract.cs; SceneBeatProductionContract.cs; SceneMomentDiscoveryContract.cs;
SceneMomentEnrichmentContract.cs; DeterministicMultimodalMediaCompiler.cs; SceneImagePromptGenerationJobHandler.cs;
SceneImageRenderingJobHandler.cs]`

An older prompt path still loads the full turn `[code: NaturalLanguageSceneImagePromptBuilder.cs]`.

**So the journal can replace steps 1 to 4 and leave 5 to 7 as they are** [inference]. A production group requires the
catalogue, plan, moment set and enrichment rows `[code: SceneImageProductionService.cs]`, so a Drama builder would
write those rows from the journal with no LLM.

## 2. The frozen state, field by field

`[code: SceneMomentEnrichment.cs; SceneImagePovProjection.cs; StillBriefFactSheet.cs]`

| Field | Form today | On the Drama journal today | Needed |
|---|---|---|---|
| Cast: id, name, profile key | ids and text | Rendered positions only | Presence record with character references |
| Involvement (active or observer) | text | Position kind, some witness decisions | Role in the presence record |
| Physical location | text | One location per step; each agent has a location id | Location asset reference per person |
| Anchor, posture, facing toward | text | Only in encounters (a staging key), plus `at-table`, `concealed`, `vantage` facts | Placement (§5) |
| Position, action or observation | text | Partly, through the act | Act reference and placement |
| Sightline, visible character names | text, names | Location graph has sightlines; not recorded per beat | `sees` list of character references |
| Clothing | text | Garment facts, folded to the end of the step | Garment asset reference and state, at the instant |
| Contacts (from, part, to, target, manner) | keys and text | Not structured | Contacts declared by the act and staging |
| Event anchor and line | text | The act and step | Derived from the act |
| Location, time of day, environment | text | Location id, clock | From the location asset and clock |
| Lighting, mood | text | Not recorded | Location or clock setting, or left empty |
| Objects | text list | Not structured | Asset references or none |
| Viewpoint pitch, subject distance | optional | Never produced: the enrichment schema does not ask and the parser leaves them empty `[code]` | Derive from placement |
| Visual description, continuity state | text | n/a | Not used by the still compiler; skip |

## 3. Omniscient and character views

| | Omniscient | Character |
|---|---|---|
| Camera | External | That character's location, stance and sightline |
| Cast | All except remote observers | Only names in their visible list |
| Holder | n/a | Hidden; body parts may come from recorded contacts |
| Mood and event line | Used | Normally removed |
| Face, body, wardrobe slots | Every cast actor with an approved pack | Same, without the holder |
| Reference placement words in the prompt | From external blocking | None |

Gaps:

- **Left, centre, right and front, back are not taken from the scene.** Omniscient seats active characters before
  observers, in cast-list order; position text, anchor and facing do not drive seats `[code: SceneBlockingBuilder.cs;
  SceneBlockingResolver.cs]`. A character view has no seats, and the prompt model decides where people sit in frame
  `[code: SceneImagePovProjection.cs]`. The composer has left/right and depth selectors to override Omniscient
  `[code: StepPromptFramePreview.razor]`.
- The composer's slot cast is not filtered by the visible list, so a character the viewer cannot see may still get
  reference slots `[code: CompositionComposer.razor]`.
- A person without an approved identity pack gets no slot at all `[code: CompositionComposer.razor]`.
- An older brief builder keeps the camera holder in view while the current projection hides them
  `[code: SceneImageRenderBriefBuilder.cs; SceneImagePovProjection.cs]`.

## 4. Whether references resolve

| Asset | Chain to a file | Break for Drama |
|---|---|---|
| Character face and body | Owner id → template → identity pack → asset image → file | Drama agent ids are not owner ids by themselves. Background cast (`host`, `guest-1`) has no supported owner path `[code: CharacterIdentityOwnerResolver.cs]` |
| Wardrobe | Template → wardrobe link → asset → approved image | Replay returns garment text, not an asset id `[code: ISceneImageWardrobeContext.cs]`; the catalogue takes the first linked item, not the one worn `[code: SceneBeatCatalogueSnapshotBuilder.cs]`; principals only |
| Location | Location asset → image → file | Drama keeps a location id (or name slug) and an optional scenario location id, not the asset id `[code: DramaLocationsProjector.cs]`; the studio matches on location text `[code: SceneMomentLocationService.cs]` |
| View within a location | Vantage → image | No link. A rendered vantage view is named after it but does not store its id; Drama vantages have no image field; no 360 resolver was found `[code]` |
| Props | Operator picks an asset | Recorded objects are plain strings, never matched `[code]` |
| Pose | Pose preset → skeleton file | Resolves when chosen; nothing chooses it from the beat |

A scenario character with no template or link makes wardrobe resolution fail with an error `[code]`.

## 5. Where people are

What exists:

- The Drama location graph: rooms with adjacency, cover zones, vantages and sightlines that have ids. Surfaces and
  facilities are plain words with no ids. No coordinates `[code: ScenarioSetup.cs]`.
- A staging choice (position, control, exposure, garments) during encounters. Only the position key is stored as a
  field; its clauses go into the writer's contract `[code: ActStaging.cs; PlanRecords.cs]`.
- A separate spatial model with rooms, anchors and coordinates (B-169). Drama does not use it (no reference found by
  search) `[code]`.

What does not exist: outside encounters, no record of who is near whom, facing whom, posture or occupied spot.

Proposed record, per person per beat [inference]:

| Member | Value |
|---|---|
| Character | Resolvable character reference |
| Location | Location asset reference |
| Spot | Id of a surface, cover zone or vantage in that location |
| Posture | From a configured list |
| Facing | A character or spot |
| Relations | Per other person: beside, across, behind, in front, on, under; touching, near or far |
| Sees | Character references |
| Garments | Garment asset reference and state |
| Role | Acting, watching, present but unaware |

No coordinates at first. Surfaces and facilities need ids, which is a content change.

## 6. What this forces

1. **Placement comes from the writer, best effort** (D-634). It reports what it wrote; gaps are recorded as unknown
   and never cause a retry. Moments come from their own component
   ([P5](../EPICS/E01-production-data-foundation/S1-recording/P5-moments.md)).
2. **Content work is required:** spot ids, posture vocabulary, contacts per act, identity for background cast.
3. **Studio fixes are required:** the visible-list filter, and binding backdrops by asset id instead of text.
4. **Not every asset exists.** A person or garment with no image needs an explicit "none" that shows in the studio,
   never a substitute.

## 7. Not established

- Every render setting (models, LoRA, pose conditioning) was not traced to its source.
- Whether database rows happen to make any background id resolve.
- Audio and video inputs.
