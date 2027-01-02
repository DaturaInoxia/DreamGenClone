# B-201 — Drama production feed: the Drama engine's equivalent of `/roleplay/studio`

**Status:** draft — high-level design agreed (D-640); implementation plan not yet written. No code, content or DB
change.

This is the design of epic [E01](EPIC.md).

## High-level design (agreed 2027-01-02, D-640)

The Drama engine produces image production data as it plays. The four legacy LLM analysis stages (beat catalogue,
production plan, moment discovery, moment enrichment) do not run for Drama sessions.

| Data | Where it comes from | Uses a model? | Phase |
|---|---|---|---|
| Which act, clothing changes, the room | The engine | No | — |
| Who is present and who sees what | The engine, once it records it | No | [P1](S1-recording/P1-presence-record.md), [P2](S1-recording/P2-fact-scope.md) |
| Links to character, wardrobe and location assets | Set up once | No | [P3](S1-recording/P3-studio-identity.md) |
| Posture, facing and where people are | The writer reports it | Yes, small | [P4](S1-recording/P4-placement.md) |
| Which moments to picture, and what is in each | Moment component, after the beat | Yes, small, local | [P5](S1-recording/P5-moments.md) |
| Time of day, lighting, mood, objects | The engine: session state, added where missing (D-641) | To be designed | Not assigned |

- The data must cover what the composer reads: [composer data contract](COMPOSER-DATA-CONTRACT.md) (D-639).
- The session knows these scene details whether or not the prose uses them.
- Every character is in Asset Manager. Only the wife, husband and other man or men get a point of view; background
  characters appear in pictures but have none (D-641).
- Code writes the studio's existing records from the journal (D-641).
- A model step never fails or retries a beat. A missing value is unknown, never guessed.
- Legacy sessions are untouched.

### For the implementation plan to settle

- How the writer reports placement: inside the story response or a small second call (both to be tried, D-635).
- Named spots, and how left/centre/right and front/back are derived for each view.
- The moment component: purposes and levels, which levels are rendered, what a view shows when the character cannot
  see the action.
- Scene details: what the engine records for lighting, mood and objects, where each value comes from and when it
  changes. Today it has a day and minute clock and authored location surfaces `[code: TimeframeProfile.cs;
  ScenarioSetup.cs]`; no scene lighting, mood or object state was found by search `[inference]`.
- Sam's differing id (§10.3), and which step kinds get images (§10.6).

### Which sections below are current

| Sections | State |
|---|---|
| §1 to §3 | Current: operator expectation and how the studio works today |
| §4.1 to §4.4, §5 to §9 | Earlier draft from 2027-01-01. Where they feed evidence to the legacy LLM stages, D-640 replaces them; do not plan from their slices (§7) |
| §4.5 | Current: fact scope (approved, D-633) |
| §10 | Analysis; §10.1 is replaced by §11 |
| §11 | Current detail of this design |

No backfill of existing sessions (D-631).

## 1. The operator's expectation (recorded, near-verbatim)

> "High level Drama Engine need the equivalent of /roleplay/studio, it generates all the required data from the
> session in order to provide all the required data to create images using the roleplay/studio/production/ and
> roleplay/studio/…/production/…/composition tools. Also high level the expectation is that the studio contract or
> data it needs should not need to change (only if it makes things better or to fix something). The data
> transformation of the roleplay/studio beat, moment enrichment needs to do the same things as the drama engine.
> Other main part is that I want the new drama engine to be more capable now of producing the required data as
> beats are generated using its journalling component."

Read as four requirements:

| # | Requirement | Where it lands in this plan |
|---|---|---|
| R1 | The Drama engine produces, from the session, **all the data the studio needs** to create images through the production and composition tools. | §4 (the feed), §5 (the record chain) |
| R2 | The **studio contract stays as it is** — changed only where a change makes things better or fixes something. | §6 Q5, §5.3 (additive-only rule) |
| R3 | The studio's **beat and moment-enrichment transformations do the same things** the Drama engine's data does — the same record kinds, the same outputs, the same gates. | §4.2, §4.3 |
| R4 | The Drama engine becomes **more capable**: it produces the required data **as beats are generated**, using its **journalling component** — not re-derived from the projected transcript after the fact. | §4.1 (journal-driven emission) |

## 2. Why now — the existing hook

- D-627k already reserved this seam: the **N15 production-feed interface** — "any new world/scenario/cut beat kind
  exposes the metadata/data needed by the production feed. The production pipeline (B-100/B-111 and the AVN legs)
  remains its owner; D-627 does not implement image/audio/video generation."
  `[spec: WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md §1.3; DECISIONS.md D-627k]`
- The Drama engine already reaches the image pipeline through two seams: the **compatibility projector** (one
  `RolePlayTurn` + one `RolePlayInteraction` per rendered position per committed step, ids derived from `StepId`,
  recorded on `DramaSteps.TurnId`) `[code: CompatibilityProjector.cs:14-31]`, and the **Scene Image ports**
  (D-135's `ISceneImageWardrobeContext` pair; `SceneImageTurnResolver` resolves the Drama turn;
  `ImagePipelineContractTests` pins the contract on a Drama session) `[code: D135-WARDROBE-STATE-PLAN.md §3.7;
  Tests/RolePlay/Drama/Projection/ImagePipelineContractTests.cs:29]`.
- What does **not** exist yet: a producer that emits the studio's four pipeline records **from the journal**, at
  beat-commit time, with the journal's richer data. Today those records are produced by the legacy batch driver
  walking projected `RolePlayTurn` rows `[code: SceneBeatBatchGenerationService.cs:79-116]`.

## 3. Current state — the studio's data chain (all `[code]`)

Routes (`SceneImageStudio.razor:1-3`):

- `/roleplay/studio/{sessionId}/{interactionId}` — the studio.
- `/roleplay/studio/{sessionId}/{interactionId}/production/{productionGroupId}` — the production POV.
- `/roleplay/studio/{sessionId}/{interactionId}/production/moment/{momentEnrichmentId}` — the moment entry.
- The Composition Composer lives at its own `/compose/{productionGroupId}` route and reads the same production
  group `[code: specs/001-final-writing-instruction/debug/025, 030]`.

The record chain the studio consumes, in order:

| Stage | Record | Key | Producer today |
|---|---|---|---|
| 1 | `SceneBeatCatalogue` | `(sessionId, turnId)` | `ISceneBeatPipelineService` (LLM splits a turn into 2–4 beats) |
| 2 | `SceneBeatProductionPlan` | `(catalogueId, beatId)` | `ISceneBeatProductionPipelineService` (LLM: ordered events, dialogue, soundscape, continuity) |
| 3 | `SceneMomentSet` + `SceneMoment` | `(planId)` | `ISceneMomentDiscoveryPipelineService` (LLM: 2–4 candidate frozen moments) |
| 4 | `SceneMomentEnrichment` | `(momentSetId, momentId, revision)` | `ISceneMomentEnrichmentPipelineService` (LLM: the full frozen-state contract — clothing, positions, contacts, event, lighting, sound, video key states) |
| 5 | `SceneImageProductionGroup` | `(MomentEnrichmentId, Pov)` | the studio's POV selection |
| 6 | compiled brief → attempts | the group | Composition Composer |

The batch driver (`SceneBeatBatchGenerationService`) walks every **completed** `RolePlayTurn` of a session and
enqueues stages 1→4 one item at a time, never replacing an existing record `[code: :79-116, 118-307]`. For a Drama
session the turns it walks are the **projected** turns — one per committed step `[code: CompatibilityProjector.cs]` —
so the studio already works on a Drama session, but only through the transcript projection: the journal's structured
data (the step's plan, facts, state deltas, positions, watcher POV, garment state) is flattened to prose before the
pipeline sees it.

## 4. Design — the Drama production feed

### 4.1 Journal-driven emission (R4)

A new producer beside the compatibility projector — the **Drama production feed** — reads the committed step from
the journal (`IDramaJournalStore.LoadStepAsync`, the same read the projector uses) and emits the pipeline records
**as the beat is generated**:

- **At commit time**, after the projection stage, the feed writes the step's records (stage: emission of the
  catalogue entry and the beat-production plan skeleton; the LLM stages then run as durable jobs exactly as today).
- **Idempotent per `StepId`**, like the projector: re-projecting a step replaces its own records, never appends a
  second set `[inference: the projector's id-derivation rule is the precedent; the feed needs the same rule].`
- **No backfill** (D-631): only sessions created after the feed lands carry its records.
- The feed is a **journal consumer, not a journal writer**: the journal stays the state authority (D-627 boundary
  rule 3) `[spec: master design §1.3]`.

### 4.2 The same transformations (R3)

The four LLM stages keep their contracts, their validators and their gates; only the **evidence source** changes for
Drama sessions:

| Stage | Evidence today (projected transcript) | Evidence with the feed (journal) |
|---|---|---|
| Catalogue | the turn's interactions as prose | the step **is** the beat: one catalogue entry per committed step, derived from the journal (no LLM split — the engine already decided the beat) |
| Beat production | the turn's interactions + cited evidence | the step's plan, prose, facts and state deltas — the same facts the writer and verifier already read |
| Moment discovery | the beat plan + interaction evidence | the same, plus the step's position/POV structure (who was rendered, who watched) |
| Moment enrichment | the moment snapshot + wardrobe port (D-135) | the same, plus journal state: garment state of dress, cover/concealment, privacy, the encounter frame — grounding `clothing` and `event`; `contacts` and posture still come from the prose (§10) |

The output contract of every stage is unchanged (R2): same schema versions, same parsers, same status machine, same
compare-and-set promotion rules. The enrichment's wardrobe grounding keeps going through the existing
`ISceneImageWardrobeContext` port `[code: D135-WARDROBE-STATE-PLAN.md §3.7]`.

### 4.3 The studio contract does not change (R2)

The feed writes the **same tables with the same keys** the batch driver writes. The studio page, the production
route, the composition route, the review deck and the lineage rules all keep working untouched. The only permitted
contract changes are **additive** and only where they make things better or fix something (operator rule); candidates
are listed in §6 Q5 and none is authorized by this draft.

### 4.4 The surface

The "equivalent of `/roleplay/studio`" is the **feed**, not a new page: the existing studio routes already accept a
Drama session (the projected turns resolve) `[code: SceneImageTurnResolver.cs:31-75; ImagePipelineContractTests]`.
With the feed, opening the studio on a Drama session lists the feed's records for that session's steps, and the
production/composition tools work on them exactly as they do on a legacy session. If the operator wants a
Drama-branded entry point (a button on the Drama workspace that opens the studio for the session's latest step),
that is a UI addition under the same contract — decided in §6 Q3.

### 4.5 Shared foundation: stored fact scope (D-631, with D-604)

Each new fact records **where it happened** and **who perceived it**, written by the engine at commit and never changed
afterwards. Being present is not enough to count as having perceived it (cover and concealment apply). Neither is stored
today `[code: DramaState.cs Fact]`.

- **This feed** reads it to set a moment's cast and a character's viewpoint (a watcher's view against the pair's).
- **D-604** uses it to stop characters knowing what they did not perceive.
- It does **not** filter the reader-facing images: an image may show private things, as the narrator may. Only a
  character's viewpoint is limited by what that character could see. [recommendation]

The field-level design and its open decisions live in
[D-604 §17](../../../B-170-rp-engine-holistic-analysis/D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md).
D-604's extractor, writer/verifier parity and private-visibility fixes stay in D-604; the feed does not depend on them.

## 5. Data mapping (Drama → studio records)

| Drama journal fact | Studio record member |
|---|---|
| committed step (`DramaSteps`, `StepId`, `StepIndex`, `Kind`) | the catalogue entry's identity and order; the beat's identity |
| the projected turn (`DramaSteps.TurnId`) | the catalogue's `TurnId` key — unchanged, so the studio's turn-based keys keep working |
| the step's rendered positions (public/private/covert per agent) | the beat plan's events and the moment's cast; the watcher's position when a `WatcherPov` rendered |
| the step's facts and state deltas | the enrichment's continuity and event grounding. Posture, facing, gaze and body contacts are **not** in the journal; they still come from the prose (§10) |
| garment state of dress (D-135 fold) | the enrichment's `clothing`, through the existing wardrobe port |
| the encounter frame (scene kind, privacy, act budget) | the beat plan's continuity boundaries and the moment's exposure context |
| the step's prose (scene + positions) | the narrative evidence the enrichment quotes, as today |

## 6. Open decisions — the operator rules these before any slice

| Q | Question | Recommendation |
|---|---|---|
| Q1 | **Beat identity.** One catalogue per Drama step with exactly one entry (the step is the beat), or keep the turn-level catalogue that LLM-splits steps into 2–4 beats? | One catalogue per step, one entry, journal-derived. The engine already decided the beat; splitting it again would re-introduce the turn-splitting the Drama engine retired. |
| Q2 | **Emission timing.** At commit (a feed stage after the projection stage), lazily on studio open, or both? | At commit. Lazy-on-open stays as the repair path for a failed emission. No backfill (D-631). |
| Q3 | **Surface.** Reuse the existing studio routes (the feed is invisible to the page), or add a Drama-workspace entry button / a `/drama/...` alias? | Reuse the routes; add the workspace button only if the operator wants the one-click path. |
| Q4 | **Enrichment evidence.** Journal-native (facts, state, positions, cover, frame) or the same projected prose the legacy path feeds? | Journal-native — this is the "more capable" half of R4; the output contract is unchanged, only the grounding is richer. |
| Q5 | **Contract additions.** Which additive members are authorized? Candidates: a `SourceKind`/`SourceStepId` lineage member on the catalogue and plan (so a record names the step it came from); a `watcherPov` member on the moment set. Nothing else. | Authorize only the lineage member; the rest waits for a demonstrated need. |
| Q6 | **Relationship to the batch driver.** Does the feed replace the turn-walking batch for Drama sessions (the batch stays for legacy sessions), or run alongside it? | Replace for Drama sessions; the legacy path is untouched. Two producers writing one chain is the defect this plan exists to remove. |
| Q7 | **Scope of "more capable".** Does the feed also emit the audio/video legs' data (beat dialogue/sound cues, video coverage), or images only for now? | Images only for now; the cue/coverage members are additive and can follow per the N15 interface. |

## 7. Staged slices (each independently buildable, targeted-tested, accepted)

In the epic: S0 is the open questions in [EPIC.md](EPIC.md), S0.5 is stage S1 (phases P1 and P2), and slices S1–S4
are stage S2. Stage S1 also has P3 (§10.3).

| Slice | Work | Tests (targeted filters only) |
|---|---|---|
| S0 | This plan; operator rulings on Q1–Q7 recorded in `DECISIONS.md`; backlog item registered. | — |
| S0.5 | Stored fact scope (§4.5): each new fact carries location and observers. Needs the D-604 §17 rulings. | Fact-commit and replay tests for the new members. |
| S1 | The feed's emission: journal read → catalogue entry + beat-plan skeleton + moment-set skeleton, idempotent per `StepId`. | `DramaProductionFeedTests` (new); `CompatibilityProjectorTests` (unchanged, regression). |
| S2 | The LLM stages read journal evidence for Drama sessions: catalogue derived (Q1), beat plan from the step's plan/facts, moment discovery + enrichment from the journal + the existing wardrobe port. Same parsers, same validators. | `SceneBeatPipelineServiceTests`, `SceneMomentDiscoveryPipelineServiceTests`, `SceneMomentEnrichmentPipelineServiceTests` (extended with a Drama-evidence case); `ImagePipelineContractTests` (extended). |
| S3 | The studio surface: opening a Drama session lists the feed's records; production group + composition work unchanged; the workspace button if Q3 authorizes it. | `SceneImageStudioUiContractTests` (extended); a Drama-session studio contract test. |
| S4 | The acceptance night: one new session, studio → production → composition, every committed step carrying its records. | the operator's session is the acceptance; the journal inspected with `helpers/dbq.ps1 drama-steps`. |

## 8. Acceptance

1. A Drama session where every committed step has a catalogue entry and a beat-production plan without anyone
   pressing "Generate Beats" (R4 — emitted as the beat is generated).
2. A selected moment carries a complete enrichment whose clothing and event match the session's committed
   facts, and whose contacts do not contradict them (R3/R4 — journal grounding; §10).
3. The production group and the Composition Composer render from that enrichment with **no studio contract change**
   (R2), unless a Q5 addition was authorized.
4. The legacy batch path is byte-identical for legacy sessions (Q6).
5. Evidence logged: the session id, the steps that mattered, the test filters and their counts — in the backlog
   item and the HOLISTIC page in the same pass.

## 9. References

- `specs/Planning/B-100-progressive-scene-beat-pipeline/` — the pipeline the feed feeds (contract, data model,
  phase 9 enrichment vertical slice, T153 legacy-removal audit).
- `specs/Planning/B-170-rp-engine-holistic-analysis/WORLD-SCENARIO-BEATS-ACTIVITIES-TIMETABLE-DESIGN.md` §1.3 —
  the N15 production-feed interface (D-627k).
- `specs/Planning/B-170-rp-engine-holistic-analysis/D135-WARDROBE-STATE-PLAN.md` §3.7 — the precedent for an
  engine-neutral studio port grounded on the journal.
- §10 (studio needs against the journal) was added 2027-01-01.
- `DreamGenClone.Web/Application/RolePlay/SceneBeatBatchGenerationService.cs`,
  `DreamGenClone.Web/Application/RolePlay/Drama/Projection/CompatibilityProjector.cs`,
  `DreamGenClone.Web/Application/RolePlay/SceneImageTurnResolver.cs`,
  `DreamGenClone.Web/Application/RolePlay/SceneMomentEnrichmentJobHandler.cs` — the code sites named above.

## 10. What the studio needs against what the journal records (analysis, 2027-01-01)

Read-only analysis. Everything under "Recommendation" awaits an operator ruling.

### 10.1 The rule for what goes in the journal

- **The engine decides it** (who, where, who saw, which act, what is worn): commit it to the journal.
- **Only the writer decides it** (gaze, exact posture, distance, hand placement, expression, lighting detail): leave
  it in the prose for the enrichment to read, as today. Adding these to the journal would add writer instructions or
  extraction work, and with them retries. [inference]

### 10.2 Needs and gaps

| The studio needs | The journal today | Gap |
|---|---|---|
| The moment's cast, including people who do nothing | Rendered positions only; `moved` facts can be replayed for location `[code: PlanRecords.cs; CompatibilityProjector.cs]` | No per-step list of who was there and in what role |
| Who could see whom (viewpoint) | Watcher positions and witness decisions, for some cases only `[code: PlanRecords.cs]` | Not recorded generally |
| Each person's location | One `SceneLocationId` per step `[code: PlanRecords.cs]` | A watcher or absent partner elsewhere has no stored location for the beat |
| Clothing at the chosen instant | Garment facts, folded to the end of the step `[code: DramaSceneImageWardrobeContext.cs]` | A moment in the middle of a beat can get the end state. Fact evidence spans may give the order [inference] |
| Act staging | `StagingPosition`, a string, on physical acts only `[code: PlanRecords.cs]` | Reusable as it is |
| Posture, facing, gaze, contacts, lighting | Not recorded | By 10.1, stays with the enrichment |
| A character profile for every person | Profiles come from the app scenario `[code: SceneBeatPipelineService.cs]` | See 10.3 |
| The app location (backdrop) | Drama location ids | No content entry sets `LegacyLocationId` `[code: content/drama]`; session-picked locations not checked |
| Time of day | Clock minutes | Derivable [inference] |
| Dialogue with speaker, sound, video | Prose only | Not needed while the feed is images only (Q7) |

### 10.3 Identity mismatch

- The app scenario "The Party" holds Becky, Dean, Ken and Sam `[journal: dev DB Scenarios a3f6e87d]`. The Drama setup
  also casts Graham, Priya, Marcus and Dana `[code: content/drama/ScenarioSetup/a3f6e87d…]`.
- Sam's id differs: app `20655e1e…`, Drama `28d673b0…` (same two sources). His studio profile and wardrobe may not
  resolve [inference].
- "Campground Intimacy" holds Becky, Ken and Dean; the Drama setup also casts Marnie and Ron (scenario `135a9237`).

So a moment with a background character has no profile to render from. This blocks S1.

### 10.4 Answers to the S0.5 questions (recommendation)

| Question | Answer |
|---|---|
| What is stored? | Location and observers, both |
| Where? | A **per-step presence record**: for each person, location, role (acting, watching, present but unaware) and whom they can see. Each new fact takes its location and observers from it. A person who does nothing creates no fact, so scope on facts alone cannot name the moment's cast |
| Which facts? | Every new fact |
| Who decides? | The engine, at commit, never from prose |
| Later discovery? | A new fact; the old one is not changed |

The cover and concealment rules that decide "present" against "perceived" stay with D-604 §17.

### 10.5 Changes to the slices (proposed)

| Slice | Change |
|---|---|
| S0.5 | The presence record, then fact scope read from it |
| S1 | First: every Drama cast member resolves to a studio profile, and every Drama location to a backdrop or an explicit "none" |
| S2 | Clothing is resolved at the moment's instant, not only at the end of the step |

### 10.6 A further ruling needed

**Q8. Which step kinds get studio records?** "The step is the beat" (Q1) fits opening, moment and closing steps.
Genesis and cast admission have no scene; time skip and montage may span time or places.
Recommendation: records for opening, moment and closing only.

## 11. Journal first (D-633, 2027-01-02)

Evidence and the field-by-field table:
[studio dependencies and POV](../../RESEARCH/studio-image-dependencies-and-pov.md).

- **The Drama engine produces the data as it goes; the four legacy LLM stages do not run for Drama sessions**
  (D-640). This replaces §4.2 and the §7 slices that feed journal evidence into those stages. The engine records what
  it decides when it commits the beat; only placement (the writer's report) and moments (P5) use a model, and neither
  can fail or retry the beat. Code writes the catalogue, plan, moment set and enrichment rows from the journal
  (D-641). The still brief, POV projection, composer and render stay. Legacy sessions are untouched.
- **Prose supplies only what the journal cannot.** Scene details, mood included, are engine state (D-641).
- **Every asset is a resolvable reference** (character, location, garment, prop), or an explicit "none". Never a name
  match, never a substitute.
- **Placement is recorded per person:** spot, posture, facing, relations, sightline (research §5).
- **The writer decides placement and reports it** (D-634). The report is best effort: a missing or unreadable item
  is recorded as unknown, never guessed, and never fails the beat or retries the story model.
- **Moments come from their own component** (D-634, [P5](S1-recording/P5-moments.md)): auto-selected snapshots that
  matter to the plot, found by small calls on the local Qwen model after the beat commits. This replaces the moment
  discovery and enrichment calls for Drama sessions; it reads the beat's prose once, when recording. The studio
  still reads only the journal.
- **Studio fixes:** reference slots follow the viewer's visible list; backdrops bind by asset id.