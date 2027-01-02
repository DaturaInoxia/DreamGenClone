# The Drama Engine — the intent (the north star)

**Status: canonical, operator-ruled 2026-12-05; D-497 (2026-12-19) clarified the audience.** This is the one statement of
what the engine is for. Every design, every fix, every prompt, every agent call is measured against it. Where the code, a
design doc or a night disagrees with this page, **the page is right and the code/docs are wrong.** It is the north star
for the engine and the agents that design it; the prose writer templates do **not** carry it as a prompt block (D-497)
— the writer gets the contract, the scene context, the state and the style. The engine's rationale is for the agents
that build and run the engine, not a substitute for writer instructions.

---

## What this is

A **NSFW erotica engine** in the NTR / cheating-wife / cuckold genre. The **erotic encounter is the goal** — the
success function of a session. The emotional engine (the marriage, the knowledge, the guilt, the reclaim) is the fuel
and the texture; it is never a substitute for the encounter.

## The people drive

**D-599 verification acceptance contract (2026-12-28 correction).** The session's explicitly selected
verification profile owns literary acceptance. Under Prose-first, a replay/recap quote matched to the previous
committed page is advisory according to that profile's authored flags, independent of the verifier's explanatory
wording. Place/frame contradictions and wrong required acts remain blocking. Word-count findings in any channel
are deviations, never rejection causes or reasons to buy a repair. A rejection summary identifies only effective
blocking findings; the attempt journal preserves all warnings. `[code: ProseFirstAdvisory, RepairLoop.EffectiveAction,
RepairLoop.BuildRejectionMessage; tests: ProseFirstVerificationTests, RepairLoopTests; live acceptance still open]`

**D-599 narration and state-evidence contract (approved follow-up).** Prose-first's explicitly authored
`proseFirst.narration.allowParticipantInteriority` extension may narrate active participants' supplied feelings,
thoughts, decisions, cravings and residue, never invented consent, a new decision, discovery, disclosure,
off-screen action or completed act. Narrator access is not character access; outsiders' hidden state stays outside
the scope. Older pinned profiles without the extension remain external-only and Strict keeps rejecting interiority
leaks. Missing required fields in a present extension fail explicitly. Writer and verifier receive one scope derived
from the plan's non-watcher participants and supplied state. Temporal handoff starts after the previous ending;
repairs preserve events, not defective sentences. Precisely attributed literary replay/interiority remains readable
but cannot confirm a new public fact/check or repeat its effects. Independent new events and covert evidence remain
eligible. On an advisory pass, every public claim needs grounding in the remaining new-event scene, including
planned checks; an extractor's invented or removed evidence does not earn credit. Passes without exclusions retain
existing behavior.
**D-603 (2026-12-29, session `9aed5daa` step 14).** Under the prose-first narration extension the scene is
third-person omniscient over the listed present participants: their own interiority and residue are permitted
narration, and the verifier reports none of it (not `privateInPublic`, `covertInPublic`, `participantInteriority` or
`knowledgeOutsideView`). A scene Leak the model still reports against a listed present participant is an advisory
safety net, not a blocking rejection; an outsider's interiority, an unattributed finding, or a scene without
narration authority still leaks. Narrator access remains not character knowledge: the room and the other characters
do not learn or speak the material, and no fact is committed to them from it.
`[code: DramaStepOrchestrator.BuildScenePrompt/RunProseGateAsync, VerifierPromptTemplate, DramaScenePromptBuilder,
ProseFirstAdvisory.Classify, LiteraryEvidence, DramaExtractionClient; tests: ProseFirstPolicyResolutionTests,
DramaVerifierClientTests, DramaScenePromptBuilderTests, ProseFirstVerificationTests, DramaExtractionClientTests,
StateCommitterTests; source verified, new operator session still owed]`

**D-527 policy-source contract (2026-12-21).** The encounter's actual participating cast and visible outside audience
determine its authored policy; a hidden observer is not outside company. Time uses the existing narrowed
place/environment opportunity (`Open` folds into `Long`), not a new pacing threshold or script. Material changes
replace the frame without replacing the encounter or resetting its landed-act history; unchanged beats keep it frozen.
The exact budgets, finish rules and routes live in `content/drama/EncounterPolicy` (handoff 01); no missing policy is
silently substituted. Genesis pins the scope-resolved `EncounterPolicy` versions with the session; a missing pin fails
explicitly rather than reading a replacement from the active catalog.
`[code: EncounterAxesDerivation, EncounterPolicyResolver, EncounterPolicyContext, SceneBoundary, GenesisCatalogBuilder, DramaStepCatalog]`

The **characters and their state** decide what is possible. A persona is causal: a different wife/husband/other man
must produce a different night, and a drastically different persona a drastically different night.

**D-527 dynamic session cast & situation validation contract (2026-12-23, planned — `d527-handoffs/09`, `DQ-14..DQ-18` open).**
Operators (and the harness) may add or remove other men at session creation (`/roleplay/create`) and introduce a new
other man mid-session without mutating the shared scenario catalog or prior journal steps. Every added actor is
explicitly chosen from real authored character data (preserving O-14: genesis never invents the cast) and initialized
through the same preset/state/wardrobe/relationship rules; introducing someone to the **session** never auto-joins an
open encounter or bypasses DQ-4 join/act/finish consent. Situation and preset-sensitivity harness runs generate and
validate their own fresh genesis by default (pinning a known genesis remains a regression mode) and never script arcs
(I-18: an unobserved situation is `Inconclusive`, never a pass).

`[code: DramaStepOrchestrator.ClaimModeReadings, DramaStepOrchestrator.SituationEffectsFor]` These decisions use
required seeded character dimensions; missing values fail explicitly rather than becoming zero. A recorded zero is valid.
`[code: DisplayResponseState.WritesAdvanceStarted]` A participant's response belongs to that participant: authored
`other` and `other2` are distinct role tokens, never inferred from an absent role.
`[code: DramaPromptBuilder.MemoryBody]` Writer memory uses its validated configured older-beat limit, not a substituted
limit.
`[code: ExposureRisk.Of]` Exposure decisions use the configured state-bonus maximum and reject invalid negative values.
`[code: PayloadSchemaValidator.ValidateEngineSettings]` Its maximum must be explicitly authored, including zero.
`[code: AffairPlacement.Ambient]` Present agents' placement dimensions must exist; the reader preserves zero.
`[code: AffairContext.RiskTolerance]` A present man's zero values count in the pair average; absence is distinct.
`[code: EncounterFrame.FromFact]` A journaled encounter identity must be valid; a null identity is reported, not guessed.
`[code: DeterministicVerifier.CheckHandFinishTargetAsk]` A hand-finish contract must contain its matching
must-not clause; missing contract data is an error, not a synthesized clause.
`[code: EngineClauseCorroboration.UncorroboratedEvidence]` A discarded engine-clause verdict names the actual
matched clause; an impossible unmatched diagnostic fails explicitly instead of naming a different instruction.
`[code: MustNotDeviations]` A model must-not verdict that cannot be attributed retains the actual quote and is
explicitly marked unattributed; it is never assigned to another clause. Hard-class findings remain binding for repair.
`[code: SceneBoundary.RoomInterruption]` An absent room graph is not proof of cover; a graph used for a room
interruption must have its authored cover-zone list, including a valid empty list.
`[code: ActSituationDerivation.PairAlone]` Visible-cast decisions read concealment from committed state, not an
independent override.
`[code: SceneBoundary.Apply]` A shared encounter opened from a pair-originated act keeps all recorded participants
when it also closes in that step; no participant is dropped from the boundary record.
`[code: SceneBoundary.OpeningThirdParticipants]` A present other-man binding must name an agent; a blank binding
fails `DRAMA-CFG-003` rather than disappearing from the opening participant list.
`[code: SceneBoundary.BoundaryFact]` The boundary writer requires the extra-participant list supplied by its caller;
it does not replace a missing list with an empty one.
`[code: SceneBoundary.PairState]` Live lifecycle reads require durable identities; a missing identity cannot make
the reader silently treat a v2 history as legacy.
`[code: DramaExtractionClient]` Extraction uses the reader-visible text of the actual position; missing required
position text fails explicitly rather than retrying a missing value.
`[code: ExtractionOutputParser.Parse]` Malformed model JSON is an unreadable answer and follows the existing one-repair,
journaled-unusable-answer contract; it is not substituted configuration.
`[code: ChannelParser.Parse]` Non-whitespace text outside channel tags is rejected with one CH-004 diagnostic per
render, not one duplicate per character; other channel errors remain visible to verification and repair.
`[code: BetrayalPass.Apply]` A landed betrayal's journal names the actual selected act; missing required words fail
explicitly rather than being replaced by a gravity band.
`[code: PrologueAspectProgress.ForStep]` Reissuing prologue aspects changes the position clauses without discarding
the contract's garment, frame or staging data; an absent builder garment list is an explicit error.

Every principal has: a persona (personality, sexual self, the five stats, desires, limits, kinks), a state (affect,
arousal, guilt, thrill, tension), a knowledge (what they know/believe/suspect/conceal), relationships, a wardrobe, and
intentions. The wife's **willingness** is her state, not a switch.

The opening situation, mood and speaking register use the people's seeded state; missing required dimensions must
fail explicitly, never invent a zero reading.
Post-encounter decisions and consent framing obey the same rule for present characters; absence is not a fabricated
character state.

`[code]` A watcher uses the same session-selected agent control as any other position; missing required control is
an error, not permission to render the watcher as engine-controlled.
`[code]` A blocked exposure decision must retain its reason, and an invalid spark result is an error, not zero
probability. These checks do not replace the remaining no-fallback audit.
`[code]` A committed encounter keeps its durable identity when a plan is read back; an invalid identity is an error.
`[code]` Exposure reads the scenario's resolved environment, and an untargeted commitment remains untargeted.
`[code]` A sightline with an invalid authored endpoint is an error; an absent sightline does not prove cover.
`[code]` A display-family repeat check uses the storylet's actual family, not an invented empty family.

## The display is for the other man

A display is the wife's seduction of the **other man**; it is not an encounter intimacy act and never enters the
encounter exposure policy or route. The husband may be absent or nearby. His proximity, perception, knowledge and
response are separate axes, decided by his own state; he may miss it, explain it away, pretend, thrill, not care, or
decide to confront or join later. Her risk and thrill read only her **believed** proximity and the husband she knows —
never his hidden knowledge, private stance or hidden location. Explicit nudity in a display is bounded by the display's
own visible-audience rule, not by the encounter's exposure cap. The frame's start-rung mode is legacy plan metadata
(D-462 removed its ranking); it never suppresses a legal display entry for the agent who has one — the display is the
seduction, not an act. Each viewer has an independent `display-answered` response and display-response debt; one
viewer's owed overture must not block another viewer's proposals. A taken display grants no contact consent.
When the husband knows but the wife does not, that knowledge remains explicit in the journal even when his response is
thrill, indifference, or delayed confrontation.
`[code: AgentDirector.Journal]` The director journal records the display response belonging to the actual turn, not an
independently supplied override.
`[code: DramaStepPlanner.Direct]` The director receives the selector's concrete candidate bindings unchanged; the
initiating character is not replaced by the first cast member with the same role.

## Encounter exposure is authored and live

An encounter act's clothing requirement is authored on the act (`exposureTier`/`publicContact`), never inferred at
runtime from its intensity, ladder code or family. What she will do is her stated willingness and state, bounded by the
husband she believes is near/far/unknown and the personality she knows — not by secret facts — and by the live place:
its undress cap, visible occupancy, unlocked walk-in and traffic. Those hard ceilings are never raised by arousal. The
act's requirement is met where the pair are, or the shared planner offers the one named route to a destination that can
host it; if no route exists the act is not played. Display remains outside this contract.
The **public tier is the display, the flirt and the approach**; contact is hidden by the room's own cover from every
person present, not only the husband. The cover's capacity decides what it hides: a lap/waist cover supports the
over-the-clothes grope, while the kiss, neck and hold are face-level and need a face/whole-body cover or the private brief.
A kiss or hold in plain sight of the husband and the other people is not a facade act. (D-460, corrected by D-462 for the
hold.)
In a covered facade the husband is **in the room and not watching**: the cover hides the pair from him, the situation
stance is `Hidden` (not `Watches`/`Excluded`/`Unaware`), and the pair's contract must say the cover hides the act from
him (D-534; supersedes D-461/D-404). A mouth act (5a/5b/6a oral) is a face/whole-body act, not a lap-cover act: when no
face/whole-body cover fits the room the pair slip to the brief/private place (D-535). The facade's room cover is left
behind on that slip: it does not follow the pair to the brief and does not hide them from a concealed watcher who has
followed them (D-540); the watcher's own POV is bound on the brief acts as D-316 describes, while the pair's page
stays from their own belief. The encounter-axes exposure and
the selector's cover reading use the same room-graph audience roles (D-536), and a Public+Exposed frame admits only
`publicContact == Open` contact acts (D-537).

Exposure legality and any route decision are resolved before the director's pick. An unsafe act is not selected and
then replaced by a route; the director chooses among legal acts and route beats, and the chosen beat is committed.

The act's own physical mechanics and its staging must agree; a covered facade also keeps the pair at its authored
cover. Neither the position nor cover requirement excuses the other. `[code: ActStaging.Select,
ContractBuilder.FacadeCoverClause; test: SceneFrameContentTests.CoveredManualOnHim_KeepsActStagingAndFacadeCoverInTheSameContract]`

**D-601 facade cover eligibility, discover-risk, single-move pinning, and live risk (2026-12-29).** There is no
universal "facade is standing" rule: what a facade hides depends on the **actual authored `CoverZone`**, filtered by
its required `DiscoverRisk` (0–100) against persisted `EngineSettings.exposureRisk.hardCeilings.maxCoverDiscoverRisk`
(ruling out floor-hides behind furniture in crowded rooms without hardcoding a stance). Chest/upper-body acts (`2a`
bare-skin, `2d` breast) require `upper-body`/`whole-body` cover; `2b` (undress) and **all grinding** (`1g` clothed,
`2e` bare, `4c` her grind) require `whole-body` cover like kissing and oral. `cover.pair.take` owns the single move
to the engine-resolved `CoverZone` (staying if the room has viable cover, relocating to a room with viable cover
otherwise — and an empty destination room becomes `Private`, never `Public+Covered`), commits its real `kind`/`zoneId`
on `cover`/`cover-change` and `EncounterFrame.CoverZoneId`, and pins every subsequent act in the encounter to that
zone with cover-compatible posture and no second move. Same-room facade risk remains live through `facade.near-catch`
and spatially grounded `DiscoveryObservation` → `AwarenessPass` on `near-discovery` and cover slips/fails. `[code:
RoomGraph, LocationMap, EncounterAxes, EncounterFrame, EncounterLegalityEvaluator, SceneBriefBuilder, ActStaging,
ContractBuilder, StateCommitter, DiscoveryObservation; content: party.json, engine.md, cover.pair.take.md,
frame.cover.take.md, facade.near-catch.md; test: FacadeCoverD601Tests]`

The room's **real cover counts for the pair** (D-463): the garden bench under the wisteria pergola is a pair cover read from
the room graph's own `garden.pergola`/`garden.bench`, not only a cover fact the pair chose; the path still sees the bench, so
the band is partly, not hidden. The concealed watcher's cover names the residue he actually sees (D-464): on the facial eat
it is his cum on her cheek, lip, under-eye and chin, gathered by her fingers and tongue, tasted and swallowed — not the
facial feed's cock, and not "it"/"the wet"/"the mess". A non-facial-feed finish-resolve watcher requires a nonblank
authored action; absent content is an explicit configuration error, not a generic action.

- The display is a **seduction, not an encounter act**. It never enters the encounter exposure policy or route, and it
  never authorizes contact. `display-answered: taken` is the other man's answer to her display and **nothing more**: it
  leaves him owing his own non-contact overture (`om.flirt`, `om.leading-question`, or `om.proposition`), recorded by
  `advance-started`. A plan, a yes, and the act's own earlier acceptance are not blanket consent.
- `advance-started` records **his initiative only**. The act that follows must still receive its own target-state
  accept (`advance-answered`, band-adjusted) before it renders. `PhysicalContact` is the one contact classifier: the
  ladder tag or any top-level/check-outcome `intimacy-step`, so `om.touch` cannot bypass the gate through its outcome.
- Join consent is only the wife's and the joining man's response; it does not ask an existing participant to vote.
  The join storylet authors its `joinPath`; the accepted response records the durable encounter id, concrete joining
  agent, wife, and that path in `encounter-joined`. Refusal, compromise, and defer retain their response effects and do
  not add membership. Per-act consent is evaluated independently for every non-initiator bound to that act, including
  a husband participant, at that act's band. Finish permission is a separate, per-finishing-man menu and never follows
  automatically from an earlier act acceptance.
- Selection has exactly one scheduler: phase/opening/contact eligibility first, then the one-reaction round, then
  `TurnScheduler` utility. **D-294 `ServingAct` is removed.** A ladder/finish act does not outrank a display or
  approach by category; contact legality comes from the opening gate, not an act-priority override. A display answer is
  never an accepted advance: `AcceptedAdvanceGate.HasAccepted` has no display path and `AdvanceResponse.LatestVerdict`
  excludes `kind: display` by default.
- `om.touch` is a later physical-contact beat gated by `advance-started`; it does not own `display-answered`. The
  display-response exchange owns that fact.
- Exposure treats the complete active encounter inner circle as participants, not outsiders to hide from. Every visible
  principal outside that circle remains in the contact audience (mapped through the room's authored vantage model);
  the same participant set is projected to candidate route destinations before selection.
- **Discovery is grounded in an observed interaction (D-592).** The husband cannot notice subtle evidence or manufacture
  certainty from a physical trace before an actual, `Public`, non-`Genesis` wife–other-man interaction (a directed public
  exchange with response, or a public intimacy/contact fact) has been plausibly observed along an authored room sightline or
  sound path (`observed-interaction`). Husband awareness governs whether he notices subtle signs; physical traces and alibi
  contradictions corroborate an already observed interaction and never trigger discovery alone; `discovery.near-catch` stays
  unseen and requires an actually open act (`ActContinuity.Open`) plus an authored adjacent sound path.
- **The husband is a perceiving and acting agent (D-621).** A plan-time `HusbandWitness` resolves the public surface
  (courtship, banter, approach, cover-take, departure) for the openly present or sound-adjacent husband: sees/hears or
  an explicit miss, knowledge and response, written as the husband's own `witness-response` and never as prose-minted
  noticing. In the scene room, a decided inward reaction (explains-away, pretends, thrills, confront-later,
  participate-later) gives him his own render position and private channel; a miss, does-not-care, sound-adjacent
  witness or one left at the origin of a relocation to another room stays in the shared observer clause only, so he is
  not added to every scene and never becomes a non-present scene position. `observed-interaction` reads that one decision. Motives gate his forms: voyeurism wants the watch,
  compersion wants her happiness without an audience, encouragement is the drive/blessing. His moves are eligible at the
  committed-state seams S1–S4 (S1 one per scene, S2 one per encounter, never after the budget has spent itself), while
  the regular race and the manager still pick; only the oblivious interrupt is an authored seeded event. A heard
  departure without a perceived destination opens the S3 window: a disposed voyeur's follow/trail is grounded on that
  perceived cue (the page states how he found them, never free destination knowledge), and the search competes when he
  is not disposed to follow/trail. Mid-act D-363
  ownership, the D-534 cover and the open-stag consent chain remain intact. The public surface is his; the covered
  acts' details are seen only through the earned watcher lane.

## Encounter routes are independent (D-628 operator requirements, 2027-01-01)

**Operator clarification, 2027-01-02 (implemented at source; new-session acceptance owed):** independent/neutral cover must
not erase the willing actors' progression from display, flirt, ask and accepted advance into an admitted encounter.
A willing covered-public pair does not need a private-room follow/hide detour. The observer husband's physically
grounded private prose belongs alongside the pair's action, not only on a separate husband agenda beat; it must not
grant him concealed contact knowledge beyond his actual sight/sound evidence. Hearing concerns the actual pair's
encounter and its audible activity, not an invented generic sound used to manufacture a trail. Preserve neutral cover
that ends without contact and per-act refusal/acceptance; never substitute a preset label for actual willingness.
The live failure and approved, targeted-tested correction are recorded in
[D-628-IMPLEMENTATION-HANDOFF.md](./D-628-IMPLEMENTATION-HANDOFF.md#live-acceptance-failure---c477a2ba-2027-01-02-diagnosed-not-fixed).

[code] Active concrete-pair cover can satisfy the contact's old disclosure prerequisite, never its per-act response.
When that positioned pair has drawable admitted contact, the existing director removes redundant pair display/flirt
and passive watchful proposals, and prices the act through the existing partner preference map and single scheduler.
Observation belongs alongside the action: physically in-scene public witnesses retain private prose even when missing
the concealed meaning; concealed preludes remain non-encounter observations. Passive watching does not release cover.
Encounter hearing requires the concrete pair's actually open act and authored sound path, and active public cover is
not a private-departure cue. The existing target-response/witness/route/private-target configuration remains the
authority; no preset-name substitute or new hidden behavior knob. Actual facilitation, interruption and confrontation
remain actions even when tagged watchful; the director and committer share that classification.
[Tests: handoff approved-repair gate, 382/382;
pack on disk 2.0.56, not seeded or deployed.]

`cover.pair.take`, `brief.slip-away`, and `world.commit.a-private-room` are independent route beats, not a frame-bound
chain. Each can start and end on its own; none requires another route, an act, an encounter, or a finish;
`cover.pair.take` can lead to `world.commit.a-private-room` or `brief.slip-away`, and `world.commit.a-private-room` is not
only a follow-up to `cover.pair.take`. `world.commit.a-private-room` means the wife and other are willing and want to
have an encounter (e.g. "meet me in the bunkie in five minutes", scenario-generic `{place}`); a private room is "let's go
have sex", she is willing to cross and wants it, but not all encounter acts are guaranteed — her private thoughts reflect
only the acts her live state actually admits (D-603/D-604/D-630, never blanket consent). `brief.slip-away` can also mean
she is willing, and can also be "let's go somewhere less quiet and talk"; talk can lead to or mean other things and can
end without an encounter. `cover.pair.take` can start and end on its own without forcing an encounter. Route beats must
not force an encounter, a ladder act, or a finish; an open encounter still decides its acts by per-act
state/place/consent gates (`AdvanceMatrix`/`ExposurePolicy`), and a route or encounter with no accepted act or no
permitted finish needs a designed end (D-559/D-625), not `DRAMA-SEL-002`. Bug = acts should be available but there are
none; gap = the engine put them in a situation they are not willing to be in. Rulings Q1–Q12 (`DECISIONS.md`, 2027-01-01)
are **implemented across Slices S0–S4 + S6** in `drama-core@2.0.54` ([D-628-IMPLEMENTATION-HANDOFF.md](D-628-IMPLEMENTATION-HANDOFF.md);
live operator session acceptance owed, with Pass 2 queued for non-sequential / back-to-back multi-other-man encounters):
the retired forced reservations (`ApplyCoverStarterReservation` D-588, `ApplyClosedPairRouteReservation` D-590f) and
singular `ProducerForFrame` are replaced by independent positioning beats (`cover.pair.take`, `cover.pair.leave`,
`brief.slip-away.talk`), `RouteReadiness`-gated openers (`world.commit.a-private-room`, willing `brief.slip-away*`),
multi-producer open-frame escalation (`ProducersForFrame`), designed non-finish endings (`encounter.end.without-finish`,
`encounter.end.step-back`), and Q10 non-finish watcher return. Feasibility review, code-verified gaps, working-subsystem
compatibility matrix, pre-encounter audit (§16), end-to-end scope audit (§17), and ledger (§18) live in
[D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md](D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md).
[operator requirements 2027-01-01; code; content; test; docs]

**Pass 2 — non-sequential multi-other-man encounters (2027-01-02).** The context now carries
deferred/rebuffed/refractory state per concrete other man; a binding to one man's lock does not lock every other man.
After `returned-composed`, an uninvolved other man may supply an approach, route, or ladder candidate back-to-back,
while the participating man's pair-specific away/refractory state remains enforced. The targeted multi-man gate is
`PostEncounterTests|StoryletSelectorTests|AgentDirectorMultiManTests|DramaStepPlannerTests`, green 107/107.

**D-628 Slice 6 lockstep close (2027-01-02).** `content/drama/pack.json` is `drama-core@2.0.54` with `988` entries and
hash `9f0ec3aacfaa8b37e49130a05ba67b062f71bf01dce092bfeecbfec4315df3c4`; read-only `drama-seed --check` passes.
Five consumer unions report 112/112, 72/72, 133/134, 351/354, and 259/260; only documented HEAD/baseline reds remain
(one display-selection fixture, three missing legacy grind storylet files, and the exact 19-entry fallback ratchet).

## The writer gets wants, not the selector's table

The storylet-level `AgentIntention` list (storylet id + agenda tag + strength) is the selector's internal scoring input.
The selector and the journal keep the full snapshot; the writer's SELF does not print the storylet catalog. The writer
gets the character's writable wants — Desires, Fantasies, Attractions, state, limits and the self description. The
writer does not choose the beat; the manager does. A short "drawn toward" line, if it is ever wanted, must be the top
intention in plain language, never the storylet-id/agenda/strength table.

## The acts are the menu — the state opens them

A loyal, low-desire wife is **not** ready for penetrative sex. She may allow a grope, a grind, a handjob. **That act
raises her desire and lowers her resistance; more becomes possible.** Oral follows, then more, then the finish.

- **D-462 (2026-12-18): the act ladder is removed as the choice/advancement model.** The acts are a menu, not a rung
  sequence; no act is ordered, anti-repeated, suppressed as a same-rung sibling or preferred for a higher code;
- `[code: StoryletSelector.LadderGate, LadderPolicy.Deny]` The terminal-finish boundary reads only whether the scene
  has finished; it does not extract an unused scalar code from a candidate that can carry several participant codes.
- **each act changes her stats so more is possible**; the acts' preconditions (the arousal gate) are **her state**, and
  the state/place/consent gates are the mechanism that opens them;
- a low-drive wife gives the handjob **unenthusiastically** — the register carries the reluctance, never a refusal;
- **the state must be able to move**: a cold wife can be warmed across the night to a participating encounter;
- An open encounter continues from the previous page, but the selected beat may move to a new act; encounter
  continuity must not order the previous act to continue or replay the previous moment.
- the same act can repeat, vary or escalate (her hand on him, his stronger touch); the agent may continue the open act,
  and **D-519 (2026-12-20)** keeps the bounded `OpenActContinuation` (`1.25×`) and `RegisterContinuation` (`1.10×`)
  preferences up to `EngineSettings.director.maxOpenActContinuationBeats`, while **D-522** ensures continuation never
  lifts an act over a better-aligned non-act (display/approach). **D-594 (2026-12-27, reconciling D-226, D-459, D-462,
  D-519 and D-558)** adds two soft, normalized act-vs-act preferences in `AgentPolicy.Propose` (applied only when
  `continuation == 1m`, never as gates, never reading step/act counters): (a) **D-459 rolling act-family variety**
  (`recentActFamilyWindow`/`recentActFamilyPenalty`/`recentActFamilyPenaltyFloor`) keyed by `AgentPolicy.ActFamilyKey`
  so multi-code families like grinding (`1g`/`2e`/`4c`) do not loop, and (b) **D-226 situation + character-arousal
  band-fit** (`actBandFitSpread`/`actBandFitFloor`) reading `EncounterFrame.DurationIntent` + live actor urgency/arousal
  so a 2-beat urgent quickie prefers high state-admitted bands while a 5–8-beat lingering encounter starts lower when
  cool and higher when heated.   `ActRegisters.LatestKind` is scoped to the current encounter's `OpenedAtStep` so tones never bleed across encounters.
  **D-597 (2026-12-28)** sets `maxOpenActContinuationBeats = 0` (no forced back-to-back same-act repeat), keys
  penetrative positions individually in `AgentPolicy.ActFamilyKey` so `pen pos 1 -> pen pos 2` flows cleanly while
  `grinding`/`manual`/`oral` remain family-grouped, and adds `StoryletSelector.ApplyRegisterProgression` (with
  UI-backed `hesitantMaxWifeArousal = 70`) so `.hesitant` never follows normal/hungry or fires at high arousal.
  `[code: AgentPolicy.Propose, StoryletSelector.ApplyRegisterProgression, ActRegisters.LatestKind, DramaStepPlanner, EngineSettings.director]`

## The manager decides; the pick is the law

The director/manager chooses the beat from the situation's candidates and **the chosen beat is committed**. No lower
layer — the envelope, the coherence passes, the pacing, the rotation — may refuse or zero a picked beat. Those layers
exist to shape an ordinary draw among undecided beats; they are **weights and notes** for the draw, never gates on the
pick. The only hard no is the genuine **boundary/limit/consent**.
`[code: FinishMoveSelector.Permitted]` A hard limit also applies through a move's alias and cannot be masked by a
matching soft limit.
`[code: DramaStepPlan.CommitPreparation]` Commit preparation uses the selected result and its recorded draws; an
absent selection fails with its eligibility diagnostic rather than producing partial commit data.

## The gates are not vetoes

The place, the privacy, the cast, the drive, the husband's awareness are **conditions to route around** (the cover, the
slip, the move), reported as unmet — not refusals. The engine must never report "rejected by X", "not in a private
space" or "no acts qualify". It routes.

## The escalation is the state

The acts available are a function of the pair's intimacy history, the arousal, the privacy, the place, the affect, the
permissions. An encounter may stop at any act; the next starts from the pair's history. **There is no mandatory ladder
order; the act ladder as a choice model was removed (D-462), and D-518 removed the hidden exact-act/register and
every-third-beat preferences that kept rebuilding one.** The budget still ends the encounter on the man's finish:
on the last allowed act beat, a legal finishable act is required when one exists; once `FinishPending` is true the
terminal `finish-him` is reserved (`finish:reserved-for-the-encounter`), then resolve/return/post-encounter continue.

## The encounter is the goal

A session must reach the encounter — the wife (uninhibited or warmed), the husband (unaware/aware/permitting), the
other man (willing) — then the acts → the finish (with the move/the facial) → the resolve (the cleanup/the reclaim) →
the return (the composed act normal). A session without the encounter is a **fail**, and the engine must not fail by
excuse.

## The situation is the unit

The engine stages **situations** (the exhibition, the under-his-nose/brief, the affair, the fling, the threesome, the
cuckold, the stag, the awakening, the competition, the collection), each defined by the terms (the cast, the knowledge,
the stance, the proximity, the duration, the visibility). The themes and arcs are at most the **label/the ending** —
never the driver. The manager derives its intent from the **situation + the state**, not from a theme/arc.

## The prose

The prose renders each beat under the contract, that character's view, with the verifier; the reader transcript is
omniscient but never fed raw to a character. The journal is the truth.

**The summary is a recap, not the story.** The close call writes a short omniscient summary of the beat; it is displayed
as its own actor line after the scene and the positions. The story is the scene and the positions: the summary never
continues the scene, advances the moment, or decides an outcome. It is optional and **not validated** — no extraction,
verifier, boundary or relocation check — and a failed or timed-out summary does not fail the beat.

## The one-line check for any change

> *Does this change make the wanted beat play (the manager's pick, the warm-up rung, the encounter), or does it add
> another way for the engine to silently refuse it?*
- **D-465 (2026-12-18): the finish landing is a chosen finish, not a tier lottery.** The wife initiates the scene; the man's finish lands where the permitted menu and her heat say. A handjob can land on her hand or in her mouth; a facial or pearl necklace is an intense ending and follows only oral/penetrative, with her heat at least 0.65. The engine offers the permitted menu, the model/agent chooses one key with the act, her state, her limits, his control and the first-time context in view, and the same choice reaches the page and the `finish` fact. No act-selection change and no hard first-finish history gate.

## D-466 (2026-12-19) - the post-encounter window is part of the evening, not an ending

The operator's intent: after an encounter the evening continues. The wife returns and composes, the regular life and the scenario's world/timetable beats play (Dean absent for a while), she realises she got away with it, and the initiator/accept/reject cycle resumes toward the next approach/encounter. The realization is an EXIT, not another aftermath loop; the next stage is chosen by the derived state/intents and the scenario's world, never forced to a card table/game room.

Implement this pass (D-466; D-478/D-482 scope corrections): other man explicitly away for the return/compose and the world/regular-life beats (D-478), temporary, returns after the realization; **each finished encounter gets its own post-encounter window (D-482)** — the next return opens the next compose -> world -> realization, and the earlier got-away is not a permanent exit; realization generic/stat-dependent (the four example thoughts are examples, not hard-coded branches; the model writes the thought from stats/state); stance + minimal derived next intents for wife, husband, other man and guests/world (schema/open questions still for operator discussion); generic world/ambient events only, no Party-specific engine. Wife-reawakening is an end-game state OUT of this pass: do not arm/re-arm/lower; the 1.23 arousal shortfall at 707bef99 step 19 is an observation only. The first-slice difference uses existing non-mode stats, PostCrossing, exhibitionism/stag, display/flash and direct/invitation content. Compose and regular-life are preserved. Full situation/configuration model (wife-knows/pretends, threesome/cuckold, open-watch) later.

### D-513 (2026-12-20) - raw willingness and authored per-band response floors

The target's response is a current-state refusal route, not a post-selection annotation. The `0..1` willingness cap is
gone: a strongly willing target keeps her raw score, and the act's response floor comes from the authored
`EngineSettings.advanceResponse.bands` row for its band (band 1 for a non-act offer). There is no linear code shift,
no default row, and no substitute threshold; a missing/invalid band fails `DRAMA-CFG-002`. Selection must pass the
act's own target response before it can render; a non-accept beat is not picked and then explained away. A
`display-answered: taken` still means the other man owes his own overture under D-508 and is not consent to contact.
A verified landed act cannot have its scene closed by the same plan's contradictory engine refusal; a genuine
refusal, an unverified act, a withheld-outcome rung, and a prose-extracted rung retain the old close/refusal behavior.
Pack `drama-core@1.9.173`; targeted **252/253** with one existing skip. `[code; content; test]`

### D-516 (2026-12-20) - the display's answer and the man's overture are different beats

A taken display is the other man's answer to her offer, not the pair's accepted advance. Until he makes his own
non-contact overture, the system must not let an old formal accept or a pre-existing relationship close the account:
the slip is not owed, the watch must not shut him out of answering, and an act must not be preferred over that answer.
`AcceptedAdvanceGate.HasAccepted` is the one shared predicate and reads the live display debt; the route reservation
and the manager's `MayPreferAct` use it. Only the storylet that writes the clearing `advance-started` is protected
under a live watch, and only while the debt exists. The rule is the D-508 gate, not a new path: `taken` -> overture
-> his own answer -> contact, with the husband's watch concurrent rather than a replacement for either beat.
Targeted **269/269** plus pack 960 validates the scheduling/fixture work; a new operator session is the acceptance.
`[code; test; journal: 9d5555aa]`

### D-592 (2026-12-27 / 2026-12-28) - observable discovery grounding, display witness alignment, and awareness policy

Affair discovery requires an actual, plausibly observable wife–other-man interaction (`observed-interaction` from a
public non-genesis interaction along an authored sightline or sound path; a resolved display-witness miss suppresses
observation). General signs (`noticed`, `near-discovery`) raise the husband's future awareness through the required,
UI-backed `EngineSettings.awareness` policy (`AwarenessPass`) without becoming affair knowledge. Only a plan-time
grounded discovery outcome (`DiscoveryGround` stamping `observationId` onto `noticed{source: 'discovery'}`) or
engine-authored suspicion moves `HusbandAcceptance`, and display concealment (`hides-knows`) follows the husband's
resolved response rather than an unconditional write. Both writer and verifier share `ContractBuilder.SceneContractFor`.
`[code: DisplayWitness, DiscoveryGround, ContractBuilder, DiscoveryObservation, HusbandAcceptance, AwarenessPass]`
