# The Drama Engine — components: what each does, how, and why

**Status: reference, 2026-12-05.** Paired with `DRAMA-ENGINE-INTENT.md` (the north star). For every part: **the user's
intent** (what the player should feel/get), **the design** (the rule it must follow), **how it does it** (the code), and
**the current state** (whether it behaves).

**Phase 0C update (2026-12-22).** `[code]` The orchestrator resolves watcher control from
`SessionSettings.AgentControl`, `ExposureRoutePlanner` and `StoryletSelector` require a blocked gate's failure reason, and
`SparkFormulas` rejects nonnumeric CEL results. The 205-test affected-consumer filter passes; the fallback guard
now reports 143 findings. The exposure and route consumer filter passes 29/29; encounter-id serialization consumers
pass 91/91. The original profile filter now reaches a different `ActRungs` error (4 pass / 6 fail); three pack-dependent
spark tests also remain open. The exposure-environment and commitment consumer filter passes 66/66; room-graph and
prompt consumers pass 30/30, and display-family consumers pass 27/27. `[code]` Orchestrator claim-mode and situation
effects read required dimensions from seeded agent state; the affected filter passes 199/199. These results do not
prove a running session.

`[code; test]` `ActStaging.Select` filters code `3a` to explicitly hosted positions, and `FrameBands.Positions`
provides its surface-qualified `At His Hip` row. `ContractBuilder` continues to compose facade cover independently.
The staging/contract/finish consumer filter passed 80/80; live acceptance remains open (D-594).

`[code; test]` `ContractBuilder`'s `Continue:` clause and `SceneBrief.Render` continue the encounter from the
previous page without requiring the same act; the selected act's own continuity clause distinguishes a continued
act from a new one. The act/finish/scene-prompt/verifier filter passed 135/135; the corrected clause was present
on the new-act step 21 attempt 2 committed in resumed session `1e8c835b`. Uninterrupted new-session acceptance is open.

`[code]` `SceneBoundary.OpeningThirdParticipants` rejects blank present other-man bindings with `DRAMA-CFG-003`;
an absent extra slot remains absent. `BoundaryFact` requires its caller's explicit extra-participant list.
Boundary/registry/orchestrator/binder tests passed 110/110; source completeness and live acceptance are open.

`[code; test]` `SceneBoundary.PairState` reads durable v2 identities and rejects missing required identities;
`LegacyPairState` is an explicit historical reader limited to the requested head. `HeadlessSimulator` now carries
authored encounter policies into production commit preparation. The affected filter passed 188/188; full live-path
parity is not established.

`[code; test]` `AgentDirector.Journal` records the actual turn display rather than an independent override;
director/headless tests passed 36/36. Per-viewer live acceptance is still open.

`[code; test]` `DramaStepPlan.CommitPreparation` requires the selected result and preserves its bindings and draws;
headless/preview/orchestrator tests passed 59/59. This is not live-session parity proof.

`[code; test]` `ActSituationDerivation.PairAlone` uses the supplied state's committed concealment facts, not an
independent override; the visibility/scene-brief filter passed 39/39 after a fixture correction.

`[code; test]` `BetrayalPass` requires the selected act's actual words instead of substituting a gravity band;
betrayal/commit/disclosure tests passed 57 with 20 pre-existing skips. Live acceptance remains open.

`[code; test]` `FinishMoveSelector` gives a matching hard direct or alias limit precedence over any matching soft
limit; finish-selector tests passed 35/35. Live acceptance remains open.

`[code; test]` `DramaExtractionClient` rejects null required position text while accepting an empty string, and
reuses the garment's resolved reader text. Extraction consumer tests passed 32/32; live acceptance remains open.

`[code]` `DeterministicVerifier.CheckHandFinishTargetAsk` requires the must-not clause paired with the hand-finish
must-include; a missing clause fails `DRAMA-CFG-003` rather than fabricating a violation clause.
`[code]` `EngineClauseCorroboration.UncorroboratedEvidence` requires the actual matched engine clause; it fails
`DRAMA-CFG-003` instead of naming the first unrelated clause. Repair-loop consumers passed 32/32.
`[code]` `MustNotDeviations` records unmatched model claims without assigning an unrelated clause, and preserves
hard-class semantic findings for repair. Boundary and verifier consumers passed 159/159; live acceptance remains open.
`[code]` `SceneBoundary.PairCoverZone` requires the cover-zone list after `RoomInterruption` confirms a complete
room graph; an absent graph and an authored empty list remain distinct. The separately tracked group-rung tests fail
before the room-boundary path; live acceptance remains open.
`[code]` `SceneBoundary.Apply` carries the group participants of a pair-originated open into a same-step close and
closes its acts against stamped step facts. Boundary/policy/registry/orchestrator tests passed 97/97.
`[code]` `PrologueAspectProgress.ForStep` preserves contract metadata; the orchestrator requires the builder's
garment assertion list, including a valid empty list.

`[code]` `DisplayResponseState.WritesAdvanceStarted` requires an explicit role and matches a complete role token.
`DisplayResponseMap.For` distinguishes an absent pair from an invalid present null response (`DRAMA-CFG-003`).
`AgentPolicy`, `AdvanceMatrix`, and `StoryletSelector` consume that predicate; their targeted filter passes 131/131.
`[code]` Writer memory uses the validated configured older-beat limit directly; its prompt-builder filter passes 42/42.
`[code]` `ExposureRisk.Of` requires a nonnegative configured state-bonus maximum; the exposure consumer filter passes
52/52.
`[code]` `PayloadSchemaValidator` rejects an omitted exposure state-bonus maximum with `DRAMA-CFG-002`, rather than
deserializing it as zero; the schema and exposure consumer filter passed 142/142.
`[code]` `AffairPlacement.Ambient` requires the dimensions it reads from present agents; its targeted placement,
occupancy, location-map and private-route filter passed 25/25.
`[code]` `AffairContext.RiskTolerance` distinguishes an absent other man from present zero dimensions and rejects
partial or out-of-range risk inputs. The updated targeted filter passed 32/32; the 128/128 broader consumer/retry
run masked an unintended dominance requirement. After its removal the broader filter passed 129/129.
`[code]` `EncounterFrame.FromFact` reports a null encounter identity as `DRAMA-CFG-003`; frame/registry/boundary tests
pass 69/69.

---

## 0. The layers

```
content pack (Storylet / Location / Character / FactType / Theme / Vocabulary)
  -> Domain (the state, the facts, the journal, the replay, the CEL, the models)
    -> Director (the selector, the agent policies, the manager, the scheduler, the intensity)
      -> Web (the orchestrator, the prompt builders, the panel, the editors)
        -> SessionHarness (the headless simulator, the runner)
```

The **state** is the truth; the **journal** is the record; the **prose** is the rendering; the **content** is the world.

---

## 1. The content pack

**The user's intent:** the world and the people — who they are, where they are, what can happen — authored as data, so
the engine stages a story rather than inventing one.

**The design:** every entry is a situation or a fact of the world, with preconditions/effects; the engine never needs
code for new content.

| kind | what it is | its part |
|---|---|---|
| `Storylet` | one authored beat (an act, a display, a world event, a finish) | the unit the selector picks |
| `Location` | a place (privacy, surfaces, undress limit) | where a beat happens |
| `Character` | a persona (personality, sexual self, stats, limits) | who the people are |
| `FactType` | a fact family (intimacy-step, knows, cover, …) | the state's vocabulary |
| `Theme` | a family of staged beats (legacy) | now a label/register, not the driver |
| `Vocabulary` | the finish moves, the registers, the rungs | the act's own data |

**Current state:** the content is rich but the **theme-keyed** organisation remains legacy; the situations/terms
coexist alongside it.

---

## 2. The Domain — the state and the record

### 2.1 `DramaState`

**Intent:** the one truth of the night — who is where, what they feel, what they know, what has happened.

**Design:** immutable, derived from the committed facts; every step produces a new state.

**How:** `DramaState` holds the agents (`AgentRuntime`: role, location, dims), the dyads/couples, the beliefs, the
facts (append-only), the cooldowns, the RNG, the clock, the step index, the completion. The `Arcs` field is
**removed** (the recognizer is gone).

**State:** the state is the authority; the arcs removal is in, the tests are being repaired.

### 2.2 `AgentRuntime` / the state's people

**Intent:** each character is an actor with a persona and a state (`Dims`), not a script.

**How:** the `Dims` dictionary carries the stats (desire, restraint, arousal, guilt, …); the location/presence; the
knowledge is derived from the facts.

**State:** the dims are read by the acts' preconditions (the arousal gate) — the warm-up ladder's mechanism.

### 2.3 The facts / the journal / the replay

**Intent:** what happened is recorded and can be replayed exactly.

**Design:** facts are append-only events; the step journal is the truth; replay re-applies the journaled deltas.

**How:** `Fact` + `DramaJournalDelta` + `StateCommitter.ApplyDelta` + `JournalReplay`; the state hash pins the step.

**State:** the replay works; the `Arcs` removal touched the delta/replay and is being settled. D-565 adds the camera's
own engine pass: `CameraRecordingPass` runs in `StateCommitter` after the step/watcher pass and writes the footage
(`recorded`) from a planted `camera-planted` device; the plant's `camera_plant` effect never writes footage. D-570 adds
the placement: `CameraPlacement.AnticipatedPlace` + the `anticipated-place` relocation target the expected encounter
place (a known plan or his evidence, else the room he is in), move only the husband, and `camera_plant` writes at the
beat's `SceneLocationId`. D-589 adds the husband-only action anchor: the plant's preconditions require a `husband-stance`
off `unaware`, a `suspected` fact, or actual evidence on the pair, and `ContractBuilder` names the bound husband as the
camera's actor/owner on his position (for the plant and the `found*` view) with an impersonation prohibition. Design:
[CAMERA-BEATS-DESIGN.md](CAMERA-BEATS-DESIGN.md).

### 2.4 The CEL (the condition language)

**Intent:** the content declares conditions over the state (who is present, what is known, the privacy), and the
engine evaluates them without code.

**How:** `CelEvaluator`/`CelFunctions` — `present`, `together`, `alone`, `unobservable`, `location(x).privacy`, `has`,
`count(fact(...))`, `beats_since(...)`.

**State:** correct; the `unobservable`/`privacy` clauses are the ones the acts use. D-565 adds `camera_here(agent)`,
the holder-at-their-own-camera access predicate the separate camera view beat reads.

### 2.5 The situations / the terms (`SituationTerms`/`SituationResolver`)

**Intent:** the scenario type (the exhibition/the under-his-nose/the affair/the fling/the threesome/the cuckold/the
stag/the awakening/the competition/the collection) derived from the people + state.

**How:** the `SituationTerms` (the situation + the modes: the proximity/knowledge/stance/duration/visibility); the
resolver derives the type.

**State:** the model exists; it is **not yet the engine's input** — the manager still builds the terms inline.

---

## 3. The Director

### 3.1 `StoryletSelector` — the resolver

**Intent:** choose the beat that serves the moment — the escalation, the finish, the interruption, the warm-up.

**Design:** eligibility (the authored preconditions) → salience (the five-term product: the intention × the interest ×
the envelope × the tendency) → the coherence passes (the thread/the scene/the escalation/the pacing) → the draw.

**How:** `TrySelect`; the `PickedStoryletId` is the explicit override (the pin).
`LadderGate` retains the terminal-finish decision through `LadderPolicy.Deny` without an unused scan of the candidate
catalog; the current candidate's scalar code is still read and multi-code group handling remains unresolved.
`ContractBuilder.WatcherPovPosition` requires an authored nonblank residue action for non-facial-feed finish-resolve
beats; missing content is `DRAMA-CFG-002`.

**State:** the layers can still **zero/exclude an eligible beat** (the envelope zeroes the salience; the coherence
passes set `Eligible=false`); the pin now bypasses them.

### 3.2 `IntensityExecutor` — the envelope

**Intent:** the night's intensity arc — the early party is the lower rungs, the late night the higher.

**Design:** `EnvelopeFit(band, window)` = the overlap fraction; **a salience weight, never an eligibility**.

**How:** the timeframe's `IntensityEnvelope`; the fit multiplies the salience.

**State:** **the bug** — a band outside the window returns 0, zeroing the salience (the act can never be drawn). It
should floor, not zero.

### 3.3 The coherence passes — the thread/the scene/the escalation/the pacing

**Intent:** the night coheres — the scene forms, the escalation lands, the beats don't repeat, the husband returns.

**Design:** the exclusions/weights for the **ordinary draw**; a pin is an explicit override.

**How:** `ApplyThread`/the scene-continuity/`ApplyEscalationShare`/`ApplyAlternation`/`ApplyHusbandRotation`/
`ApplyRecentRepeatExclusion`/`ApplyFinishVariation`/the reservations.

**State:** they still apply to a pinned beat (the bug class); the pin now returns early.

### 3.4 `AgentDirector` / `AgentPolicy` / `TurnScheduler` — the characters propose

**Intent:** each principal acts on its own goal (the other man's pursuit, the wife's pleasure, the husband's agenda);
the scheduler plays the highest utility, one reaction per round.

**Design:** the policy proposes; the manager checks; the scheduler picks.

`[code]` `DramaStepPlanner.Direct` passes the selector's candidate bindings unchanged to `AgentDirector.Decide`;
the director requires a concrete initiator binding and reports `DRAMA-CFG-002` if it is missing.

**How:** `AgentPolicy.Propose` (the goal-alignment × the urgency × the feasibility); the `AgentGoals.ForRole`; the
`TurnScheduler.Next`. D-390: when the agent has a legal `content:display` candidate, the frame's start-rung preference
is not applied to that agent's candidates; the display entry is decided by the D-182 own-pleasure alignment, and the
preference resumes when no display is offered. D-458: an equal-utility tie is broken by a seeded draw from the
`director.agent-tiebreak` stream (one draw per agent per agent-directed beat, journaled), not by candidate order; the
orchestrator supplies the stream's next index and appends the draws to the result. The near-tie utility window and the
recent-use preference (D-459) are not implemented.

**State:** works; the goals/weights are code constants (the pack weights are a planned move); the start-rung preference
never suppresses a legal display entry; exact ties now vary by session seed and are journaled.

### 3.5 `EncounterManager` / `EncounterIntentBuilder` — the manager

**Intent:** the manager decides what the encounter needs — the goal, with whom, the outcome, the secrecy, the
conditions — and the pick is the law.

**Design:** the intent is **data** (the goal/with/outcome/secrecy/urgency/conditions); the hard no is the genuine
boundary/limit/consent. The old soft privacy/cast/cover conditions are retired (D-385): the live exposure gate and the
shared `ExposureRoutePlanner` own those needs from authored metadata and the live context. `alone` was retired in Slice
1. The manager reports no soft unmet.

**How:** the `EncounterIntentBuilder.Build(terms)` from the situation terms; `EncounterManager.Check` returns
`Allowed`/`FailedCondition` (no soft `Unmet` in current beats); `DramaStepPlanner` pins the pick and
`StoryletSelector` routes exposure needs through `ExposureRoutePlanner`.

**State:** the intent is derived from the terms; the manager's soft-unmet routing and D-189 substitution are retired; the
pick is unconditional and the exposure route is the one named route path.

**Display seam:** `DisplayWitness` is the display's own optional openly-nearby-husband reader/response (perception from
his awareness pair, knowledge and response from his state, a `display-response` fact). `DisplayRisk` reads her believed
proximity and known husband personality; `DisplayAudience` is the explicit-nudity audience rule (kept in code; since the 2026-12-25 operator ruling the four explicit rows no longer call `display_safe_audience` — the bare flash is allowed in front of the party). None of the three reads
the encounter exposure policy or route, and the display is not an encounter act. `DisplayStoryletConverter` generates 16
husband-optional rows and 3 knowledge rows that require him.

**Encounter exposure seam (D-385, complete in source/content/tests):** `ActExposure` is the one reader of the authored
`exposureTier`/`publicContact`; `ExposureContextReader` reads the live place/environment/clock/traffic/occupancy/
`WalkIn`+`lock`/cover/frame; `ExposureRisk` adds the wife/state/other-man terms and the husband she believes
near/far/unknown plus his known personality (`SituationKnowledge.Open` is the only Open; secret stance is not read);
`ExposurePolicy.Evaluate` is the live place/actor/hard-ceiling gate. `ExposureRoutePlanner` is the shared route decision
for the selected exposure act, S2 and D-284; the D-189 manager-unmet substitution, manager soft privacy/cast unmet,
`NoUndressBand`, `SoftPrivacy` and `SoftCast` are retired. `SceneBriefBuilder` consumes the same `ExposureContext`.
`StoryletSelector` keeps the direct gate for the non-agent path. `EngineSettings.exposureRisk` is the required authored
actor-risk block, with a required JSON field in `DramaKindDescriptors`. D-386 fixes the `64fcc280` facade budget loop.

### 3.6 `CompletionCheck` — the ending

**Intent:** the night ends when it has ended — the span end/the horizon — and the operator takes the ending.

**Design:** the ending is offered (the basin/the operator's take) or forced at the span end; **no stored progress**.

**How:** `CompletionCheck.Evaluate`; the terminal-basin offer **removed** with the recognizer (the `DramaState.Arcs`
gone).

**State:** the completion is the timeline end/the take; the offer-from-basin is dead.

---

## 4. The Web

### 4.1 `DramaStepOrchestrator` — the step

**Intent:** one step = one beat: the state → the selection → the director/manager → the contract → the prose → the
verification → the commit.

**How:** `PlayStepAsync` → `DramaStepPlanner`/the selector → the plan → the prompt builders → the LLM → the
verifier → the `StateCommitter` → the journal.

**State:** the shared planner owns the agent-directed path; the uncalled legacy orchestrator selection block was
removed. An empty planner outcome fails with its own eligibility report; the orchestrator does not re-run selection.
Required-cast reservation tests only actual initiator roles, and blank configured role entries fail explicitly.
Phase 0C audit and running-session acceptance remain open.

### 4.2 The prompt builders — the prose

**Intent:** each render is a character's view (the scene: the room's view), under the contract, with the verifier.

**Design:** the scene prompt (the room) and the position prompts (each character); the contract; the style; the
output format; **the engine's intent in every call**.

**How:** `DramaScenePromptBuilder` (the `SceneTemplate`) / `DramaPromptBuilder.RenderPrompt` (the `RendererTemplate`);
the sections; the budgets. D-387: the writer's SELF omits the selector's storylet-level `AgentIntention` table
(`storylet id + agenda tag + strength`); the selector and the journal keep the full snapshot, and the writer keeps the
writable wants (Desires/Fantasies/Attractions/state).

**State:** the intent block is added to both; the render pipeline works; the writer SELF carries no storylet-intention
table.

### 4.3 The panel / the inspector

**Intent:** the operator can see why a beat was chosen — the director's proposals, the manager's intent/the unmet, the
pick.

**How:** the `DirectorPanelView`/the `DirectorPanel.razor` (the proposals/the chosen/the verdict/the intent/the unmet).

**State:** the intent/the unmet fields exist; the running build's journal doesn't carry the intent yet.

### 4.4 The editors

**Intent:** the content is authorable in the UI.

**How:** the `DramaKindDescriptors`/the purpose-built editors/the CEL plain language.

**State:** the ArcRecognizer kind removed.

---

## 5. The SessionHarness

**Intent:** prove the night headless (the A-44) — no LLM, the planned facts committed.

**How:** the `HeadlessSimulator`/the `DramaRunner` — the same selector/the state/the completion, with the facts.

**State:** builds; the arc removal touched it.

---

## 6. What is right and what is wrong (the honest audit)

**Right:** the state/the journal/the facts/the CEL; the prompt view/the contract/the verifier; the director/the
policies/the manager; the intent doc.

**Wrong (the bugs):**
1. the **envelope zeroing** the salience (the warm-up acts can't be drawn);
2. the **coherence passes** applying to a pin (the pick lost) — now bypassed;
3. the **intent not journaled** (the panel can't show it);
4. the **situation terms not the input** (the manager builds the under-his-nose inline);
5. the **tests** still carrying the removed arcs;
6. the **situations/themes** still mixed (the legacy theme families).

**The order to fix:** 1 (the envelope floor) → 3 (the intent journal) → 4 (the terms input) → 5 (the tests) → 6 (the
content).

---

## 7. D-592 witness, discovery grounding, and awareness components (2026-12-28)

- **`DisplayWitness`** (`Director/DisplayWitness.cs`): resolves openly-nearby husband perception/knowledge/response on
  display beats, writes `hides-knows` only when `response == pretends`, and emits public `SceneClauses` for
  `ContractBuilder.SceneContractFor` (shared by `DramaStepOrchestrator.BuildScenePrompt` and `RepairLoop`).
- **`DiscoveryGround`** (`Director/DiscoveryGround.cs`): deterministically selects the most recent committed
  `observed-interaction` at plan time for `discovery.someone-notices*`, grounds the scene contract on that interaction
  and other man, and links the committed `noticed{source: 'discovery'}` via `observationId` in `StateCommitter`.
- **`AwarenessPass`** (`Journal/AwarenessPass.cs`): deterministic commit pass driven by required UI-backed
  `EngineSettings.awareness` (`attentiveness` and `perceptiveness` gains on qualifying husband→wife `noticed` and
  `near-discovery` facts, deduplicated and capped per step).
