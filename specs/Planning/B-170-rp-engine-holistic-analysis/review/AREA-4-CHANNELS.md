# AREA-4 — Channels and perception (read-only conformance review)

| Item | Value |
|---|---|
| Area | 4 of 8: channels and perception |
| Spec | `ARCHITECTURE-V2.md` §12.1 (lines 501-523, incl. §12.1a "Who writes Public"), §12.2-12.3 (526-544), §10 belief model (420-444), §3 invariants (163-185), §13-14 (546-567), `DATA-MODEL.md` 3.2 (line 316), 6.3 (213-238), 4.3 (534) |
| Code | `DreamGenClone.Domain/RolePlay/Drama/` (rendering, journal), `DreamGenClone.Web/Application/RolePlay/Drama/` (orchestration, prompts, projection), `DreamGenClone.Infrastructure/RolePlay/Drama/Llm/` |
| Journal evidence | Session A `4b0f8da4-51d2-4cd6-bd8c-8a6944590221` (12 committed steps, 2026-11-09/10); Session B `0e20bdc6-70a8-424e-b918-5eeaabca1a8b` (30 committed steps + 1 failed attempt, 2026-11-08). Dev DB `DreamGenClone.Web/data/dreamgenclone.dev.db`, read-only SELECTs via `DbQuery sql`. No repo, test, content or DB file was modified. |
| Method | One verdict per normative statement; every finding carries a spec citation and a code or journal citation. Journal evidence (FactsJson, DeltasJson, RendersJson, state snapshots, `DramaLlmCalls.RequestJson`) preferred over code reading. |
| Date | 2026-11-09 |

Agent ids used below: `4a3e7417…` = wife (Becky), `e5043e83…` = husband (Ken), `a9e0782a…` = other man (Dean). Names come from the step prompts and `char.*` definitions; roles from the step-0 state snapshot.

---

## 1. Findings

Severity: **S1** breaks the loop or violates an invariant/secrecy rule; **S2** degrades what a player reads; **S3** hygiene.

| ID | Sev | Verdict | Normative statement | One-line consequence |
|---|---|---|---|---|
| F-01 | S1 | IMPLEMENTATION BUG | §12.1: Private = "The author only" | A private fact naming two agents is perceived by **both**; a character's private fact lands in another character's prompt and can form that character's belief |
| F-02 | S1 | IMPLEMENTATION BUG | §12.1: Public = "Agents present at the location" | Public facts are filtered by the **current** step's scene location for the whole history; a character receives public events from a room he was not in (and loses ones he was in) |
| F-03 | S1 | IMPLEMENTATION BUG | §12.3: the scene render "does not see any position's Private or Covert material" | The next scene render receives the previous **omniscient close**, which is written from every position's Private and Covert text |
| F-04 | S2 | IMPLEMENTATION BUG | §12.1: Covert = "the covert action's participants + observers whose noticing check succeeded" | Covert perception is step-scoped, not per action; after the step it falls back to "whoever the args name", so real observers lose it and named non-observers gain it (latent: no covert content exists) |
| F-05 | S2 | IMPLEMENTATION GAP (content) | §12.1 Covert channel; §11.4 noticing checks; I-15 | No active storylet declares a covert action (144/144 empty); 0 covert segments and 0 Covert facts in 42 committed steps; hidden actions are rejected or pushed into `<private>` |
| F-06 | S2 | IMPLEMENTATION GAP | §12.1 channels are perception scopes; §14 extraction reports the fact's channel | Extraction sets the channel from *where the prose states it*, so a public event narrated in a private segment becomes a Private fact invisible to those present (`arrived` at B/16) |
| F-07 | S2 | IMPLEMENTATION BUG | §12.1a: the reader transcript is the scene plus positions' covert/private segments | The compatibility reader transcript (Sessions.PayloadJson, I-11) writes the shared scene **once per position** under each character's name |
| F-08 | S2 | IMPLEMENTATION GAP | §12.2 "relevant beliefs"; §9 `Belief.AboutAgentId/SourceFactId`; DATA-MODEL 4.3 | Beliefs reach the model as raw proposition keys with GUIDs; `AboutAgentId` and `SourceFactId` are always null, so a belief is neither attributable nor traceable |
| F-09 | S2 | IMPLEMENTATION BUG | §12.3: a format violation "triggers repair, then step failure"; §12.1a one writer | A scene render that fails to parse is not repaired or failed; the position's own `<public>` becomes the step's public text |
| F-10 | S2 | IMPLEMENTATION GAP | §14: "told / lied / confessed **with content**" | `told`, `lied`, `confessed` carry only `{a,b}`; a disclosure is recorded and believed with no content, so a character is told something the engine can never restate |
| F-11 | S3 | DESIGN GAP (doc) | §12.1 table lists three channels; DATA-MODEL 6.3 lists `World` and `Backstory` too | `World` is unimplemented (`FactChannels` has no constant, ViewBuilder would throw); `Backstory` is perceived by named agents, a rule §12.1 never states |
| F-12 | S3 | IMPLEMENTATION GAP | §12.1a: "the scene's public text is part of its view" | The scene text is appended to the position's *prompt* but not to `ActorView`, and is absent from the verifier's `perceivedContext` (false `knowledgeOutsideView` risk) |

Counts: **S1 = 3, S2 = 7, S3 = 2** (plus 3 operator questions in §4).

---

### F-01 — A Private fact is perceived by every agent its args name (S1)

**Spec.** §12.1 (503-507): Public — agents present; Covert — the action's participants + observers whose noticing check succeeded; **Private — "The author only"**. §10 (443-444): influence "apply only to agents that perceive the fact". DATA-MODEL 6.3 (213-226) gives `Fact` no author column.

**Code.** `ViewBuilder.Perceives` maps `Private` (and `Backstory`) to `ArgsNameAgent` — any string arg equal to an agent id makes that agent a perceiver (`DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs:419-421`, `:428-439`). The committer's perception pass uses the same rule as a `SortedSet` of every named agent (`DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs:656-684`) and then runs each fact type's `influence` for each of them (`:193-252`). The authoring position **is** known when the fact is extracted — `ExtractedFact.AgentId` (`DreamGenClone.Domain/RolePlay/Drama/Extraction/ExtractedFact.cs:16-24`) — but `BuildCommittedFacts` drops it (`DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs:1280-1291`), so "the author" is never persisted.

**Journal evidence.**
- B/step 10 `DramaFacts` `f10:1`: `noticed{a=e5043e83…(Ken), b=a9e0782a…(Dean)}`, `Provenance=Engine`, `Channel=Private`.
- Dean's step-11 render prompt (`DramaLlmCalls` `step:11:1`, system "Character: Dean") contains, verbatim:
  `Ken and Dean: A character perceives a sign that something is wrong or hidden: a mark, a lie slipping, a mood that does not fit. Not an ordinary glance. [private] (step 10 @ 196)`
  i.e. Dean reads Ken's private noticing of him.
- A/step 6, `hides-knows{a=Becky,b=Ken}` Private. Ken's step-10 prompt contains `Becky and Ken: A character knows and hides that they know. [private] (step 6 @ 77)` and `Becky and Ken: A character tells a lie about something that matters… [private]`. Ken is the person Becky is hiding from.
- The same widening reaches **beliefs**: A/step 6 `DeltasJson.beliefs` holds `{"holderId":"e5043e83…(Ken)","propositionKey":"lied(a=4a3e7417…,b=e5043e83…)", confidence 0.7, level 2}` formed from that Private fact; Ken's step-7 prompt shows it in `## RELEVANT BELIEFS`.

**Consequence.** A player-visible secret (who noticed what, who is hiding that she knows, who lied) is placed in the other character's context as a perceived fact and can drive that character's next render. The player sees an NPC act on information the character was never told. The belief gate ("only perceivers") is satisfied only because the perceiver set itself is wrong.

**The last-few-days change.** Session B (2026-11-08) has **0** belief updates in 30 steps although it contains `told`/`asked` facts; session A (2026-11-09/10) has **5** belief updates (A/3, A/6 ×2, A/9, A/11). The named-holder rule is therefore what makes belief influence fire, as the change intended. It is **not** the specified behaviour: §12.1 makes the *author* the only Private perceiver, and the implementation cannot express that because the author is dropped at commit. Whether "Private" should mean "one character's interiority" or "a secret shared by named parties" is question Q2.

---

### F-02 — Public facts are perceived by wherever the *current* step happens (S1)

**Spec.** §12.1 (505): Public — "Agents present at the location"; §12.2 (528-530): a view contains "others' perceived public segments". A fact is therefore public to the agents at its own location and time, not to whoever is in the current scene.

**Code.** `ViewBuilder.Perceives` tests every window fact against `request.SceneLocationId` — the location of the **step being built** — (`ViewBuilder.cs:409`), not the fact's location, because `Fact` stores no location (`DATA-MODEL.md:213-226`; the comment admits it at `ViewBuilder.cs:82-84, 114-116`). The scene location is resolved per step from the initiator (`DramaStepOrchestrator.cs:548-561`, `:1404`). `StateCommitter` uses the same rule for the step's own facts (`:620-632`) — correct for that step, but the location is not persisted with the fact, so no later view can attribute it.

**Journal evidence.** Session B state snapshots place Dean in `game-room` through step 4 and in `guest-room` from step 5 (`DramaStateSnapshots`, `$.agents[*].locationId`). Dean's step-11 prompt nonetheless contains step-1 **guest-room** public facts, e.g. `Becky: A character leaves somewhere — "guest room" (step 1 @ 14)` and the five `USE ONLY IN A PROLOGUE BEAT … — "arrival"/"situation"/"relationship"/"wants"/"wants" (step 1 @ 11)` lines. He was not in that room when they happened. In the other direction, once the scene moves, public facts from the room the character *was* in drop out of every view.

**Consequence.** A character's prompt carries public events from a room he never entered (and forgets events he witnessed). The player sees NPCs react to something they did not see, and the "no knowledge outside the view" verifier cannot catch it because the view itself is wrong.

---

### F-03 — The scene render is fed the previous omniscient close (S1)

**Spec.** §12.3 (540): the scene render "sees the BeatContract, the location, the named present cast, and the authored voice of each character it writes; **it does not see any position's Private or Covert material**". §5 (221): the Close is "never part of any view". §12.1a (516-520) limits the scene to the contract, the cast and the voices.

**Code.** The close prompt is built from every position's Public, Covert and Private text (`DramaPromptBuilder.cs:262-276`, `PRIVATE:` line). `BuildSceneMemory` then returns the previous step's scene **and close** (`DramaStepOrchestrator.cs:1177-1199`) and the scene prompt embeds it as `WHAT HAS ALREADY HAPPENED … Then it closed: <close>` (`DramaScenePromptBuilder.cs:147-149`, `:249-267`).

**Journal evidence.** A/step 6 close call (`DramaLlmCalls` `Purpose=close`) user prompt contains `PRIVATE: It was the sleeve that undid her, not the words…`. A/step 7's scene call (`Role=DramaRender`, step `step:7:1`, the call whose system begins "You write one moment…") contains step 6's close verbatim (`The landing was darker than the room they'd left…`, one hit by literal count).

**Consequence.** The one writer of Public is given a synthesis of private thoughts and hidden actions from the previous beat. A private fact can be re-narrated as public prose on the next beat, which puts it in every character's view and in the reader's scene — the exact channel crossing §12.3 forbids. (No semantic transfer is proven in these sessions; the breach is at the prompt boundary, so this is graded S1 for the rule it breaks, not for an observed leak.)

---

### F-04 — Covert perception is step-scoped, not per action (S2, latent)

**Spec.** §12.1 (506): Covert — "The covert action's participants + observers whose noticing check succeeded". §9 `CovertActionSpec` (371) is per action; the noticing stream is per action/observer (§11.4, 461-463).

**Code.** For a fact of the current step, `ViewBuilder` uses `covertActors` = actors of **all** covert actions in the storylet and `noticedObservers` = every observer whose **any** noticing check succeeded (`ViewBuilder.cs:411-417`, `:352-381`). A fact of an earlier step falls back to `ArgsNameAgent` (`:417`), so a real observer who is not named in the args stops perceiving it, while a named non-observer starts. The committer merges the same sets (`StateCommitter.cs:634-654`). The data model has no per-fact action id or perceiver list (`DATA-MODEL.md:213-226`), so per-action perception cannot be reconstructed at all.

**Journal evidence.** None possible: no active storylet declares a covert action and both sessions have 0 Covert facts (see F-05). This is a code-only, unexercised defect (see §5).

**Consequence.** When covert content ships, a character who noticed action A will read action B's covert fact, and a participant will lose the memory after the step. Silent today only because covert is empty.

---

### F-05 — Covert is authored content that does not exist (S2)

**Spec.** §12.1 Covert channel; §11.4 noticing checks; §13 covert-leak verification; I-15 ("a slice whose content is not migrated is not done").

**Evidence.** All 144 active `Storylet` catalog entries carry `"covertActions":[]` (`DramaCatalogEntries`, Kind='Storylet', Status='Active'). In the 42 committed moment steps across both sessions there are **0** covert segments in `RendersJson` and **0** `Channel='Covert'` rows in `DramaFacts`. The model does attempt covert: at B/step 13 (Becky) and B/step 23 (Dean) the first-pass render contains one `<covert>` segment, which the deterministic verifier rejects as `unknownCovertAction` because the contract declares none (`DeterministicVerifier.cs:284-312`; `DramaSteps.VerificationJson` for steps 13 and 23 carries `class":"Leak","evidence":"unknownCovertAction: covert action 'none' is not in this position's contract`). After repair, 0 covert segments.

**Consequence.** The reader never sees a covert segment; noticing checks never resolve; covert facts never commit; hidden actions are either rejected or (per the render rules) written into `<private>`. That is also why Private facts in these sessions are two-party events (`hides-knows`, `forbidden-touch`, `intimacy-step`): Private is carrying covert material.

---

### F-06 — Extraction assigns the channel from where the prose states it, not from who perceives it (S2)

**Spec.** §12.1 defines the channels as perception scopes; §14 (558-565) the extractor reports a `Channel` per fact. §13 (548-549) checks covert leakage into public text, i.e. the channel is a claim about perception.

**Code.** `ExtractionPromptTemplate.SystemPrompt` line 46: `"channel" is where the prose states it: Public, Covert, or Private.` `ExtractedFact.ReadFactCore` accepts any of the three without checking the source position or segment (`ExtractedFact.cs:214-221`); the committed `Fact` keeps only the string.

**Journal evidence.** B/step 16 `DramaFacts`: `arrived{a="4a3e7417…(Becky)", loc="guest room"}`, `Provenance=Engine`, `Channel=Private`. The step-16 state snapshot has Ken, Becky and Dean all in `guest-room`; a presence change (outcome class Presence, load-bearing) is thus recorded as Private and is invisible to Ken, who is in the room. In A/step 6 the extractor reported `desire-spoken` from Becky's private interiority with evidence `She wanted to lean into it. She wanted, honestly, to be praised…` — an "openly voices" event inferred from a thought; it was not committed, but nothing in the schema prevents it.

**Consequence.** A public event that a private segment happens to narrate is hidden from the characters who witnessed it, while the reader's scene shows it. The engine state and the shared scene disagree, and downstream beliefs/influence are skipped for a witnessed event.

---

### F-07 — The compatibility reader transcript repeats the shared scene per position (S2)

**Spec.** §12.1a (521): "The reader transcript is the scene render plus every position's covert and private segments, in order." I-11: the Drama Engine writes that reader transcript to the legacy tables.

**Code.** `RepairLoop.PositionRecord` gives every engine position `Public = scene` (`RepairLoop.cs:694-700`). `CompatibilityProjector.ReaderText` includes `render.Public` (`CompatibilityProjector.cs:358-365`) and writes one interaction per rendered position (`:229-287`), plus a separate `Narrative` interaction for the close.

**Journal evidence.** Session A, `Sessions.PayloadJson` interactions for step 6: Becky 3 179 chars and Ken 3 063 chars, **both beginning** with the 1 837-char scene (`The wick drowned in its own wax. The room went from gold to grey…`), then their private text; separate `Narrative` close. Step 12: 4 527 / 3 973 chars against a 2 724-char scene, both beginning with the same scene.

**Consequence.** Any consumer of the compatibility transcript (legacy workspace, export, image pipeline) shows the same beat once per character — the "N contradictory versions of one beat" symptom §12.1a was written to end. The journal-based Drama workspace transcript does not duplicate, so the two readers disagree.

---

### F-08 — Beliefs are unreadable and untraceable in the prompt (S2)

**Spec.** §12.2 (528-530): a view carries "facts it was told (as beliefs), its relevant beliefs"; §9 `Belief { HolderId, … AboutAgentId?, Pretence, SourceFactId }` (396); DATA-MODEL 4.3 (534).

**Code.** `BeliefsBody` prints `belief.PropositionKey` (agent ids inside the key) and `belief.AboutAgentId` (`DramaPromptBuilder.cs:731-749`). `StateCommitter` constructs every `Belief` with `AboutAgentId = null` and `SourceFactId = null` (`StateCommitter.cs:543-551`); `BeliefUpdate` has no such fields (`StateDelta.cs:7-13`).

**Journal evidence.** Ken's step-7 prompt: `## RELEVANT BELIEFS … lied(a=4a3e7417-119a-4a86-a1b0-2284f9032d0b,b=e5043e83-e414-4ced-9f79-239623df0ab3) = true (confidence 0.7, level 2)` — no names, no "about", no source.

**Consequence.** A character's beliefs are present but unusable: the model sees GUIDs and cannot tell who the belief is about, and the inspector cannot trace a belief back to the fact that created it. Belief-driven behaviour degrades to noise.

---

### F-09 — A failed scene parse lets a position write Public (S2, latent)

**Spec.** §12.3 (543): "a format violation triggers repair, then step failure"; §12.1a (511-518): Public has exactly one writer per beat, the scene render, and a position "never writes Public".

**Code.** `RenderSceneAsync` returns `""` on a parse failure instead of repairing/failing (`RepairLoop.cs:410-444`). With an empty scene the verifier falls back to per-position contract checks (`:240-245`) and can pass. `StepProse.From` then keeps a position's own public when it differs from the (empty) scene (`StepProse.cs:94-106`), and `DramaTranscriptBuilder` prints it (`DramaTranscriptBuilder.cs:182-204`).

**Journal evidence.** No committed step in either session has an empty scene (42/42 committed moment steps have a scene; the only null-scene row is B/step 18 attempt 1, `Status=Failed`, no renders), so this is latent.

**Consequence.** On the failure path the reader can again get one public per position instead of the shared scene, and a position's invented account of the beat becomes canonical.

---

### F-10 — Disclosures are recorded without content (S2)

**Spec.** §14 (559-561): "load-bearing types (outcome classes, **told / lied / confessed with content**, presence changes)".

**Code/content.** Active `FactType` entries `told` (v4), `lied` (v2), `confessed` (v2) declare only `{a: Agent, b: Agent}` — no content argument (`DramaCatalogEntries`). Their influence writes `believe(perceiver, fact('told', {a,b}), …)`.

**Journal evidence.** A/step 3 belief `told(a=e5043e83…,b=4a3e7417…)`; A/step 6 `lied(a=…,b=…)`. The fact row carries only the two ids (`DramaFacts` steps 3, 6, 9, 11).

**Consequence.** A character is told something and the engine records only that a telling happened. The belief cannot be restated in a later prompt, cannot be referenced by a storylet, and the reader never learns what the secret was from state — the story's disclosures are contentless.

---

### F-11 — Channel vocabulary is inconsistent between spec and data model (S3)

`ARCHITECTURE-V2` §12.1 specifies three channels; `DATA-MODEL.md:220` allows `Public | Covert | Private | World | Backstory`. `FactChannels` (`StateCommitter.cs:780-789`) has four (no `World`); `ViewBuilder` throws `DRAMA-CFG-002` on any unknown channel (`:423-424`), so a `World` fact would break the view build. `Backstory` facts are perceived by every agent their args name (`ViewBuilder.cs:420-421`), a rule §12.1 never states — in practice genesis backstory (e.g. `husband-neglect-felt{a,b}`) is treated as shared history. **Consequence:** an author following DATA-MODEL can write a channel the engine cannot render, and Backstory perception is unowned.

### F-12 — The scene is not part of the view the spec says it is (S3)

§12.1a (522-523): the scene text "is part of its view". The prompt gets it appended as `SCENE SO FAR` (`RepairLoop.cs:328-334`), but `ActorView`/`PerceivedHistory` does not, and `ViewSummary` — the verifier's `perceivedContext` — is built from the pre-scene prompt (`DramaPromptBuilder.cs:149-176`; `RepairLoop.cs:717-724`; `VerifierPromptTemplate.cs:90-96`). **Consequence:** a render that correctly reacts to the shared scene is judged against a context that lacks the scene, so `knowledgeOutsideView` can fire on legitimate material and send the step into repair.

---

## 2. Design gaps (operator questions in §4)

| ID | Gap | Root cause citations |
|---|---|---|
| D-1 | `Fact` records no perceivers, author, location or covert action, so §12.1's per-fact perception rules cannot be implemented; the engine re-derives them from args and the current step | `DATA-MODEL.md:213-226`; `ViewBuilder.cs:398-439`; `StateCommitter.cs:616-684`; `DramaStepOrchestrator.cs:1280-1291` |
| D-2 | "Private = author only" is incompatible with two-party disclosure beliefs; the content pack emits two-party Private facts and the committer had to reinterpret Private as "named holders" | §12.1 (507); `AgendaStoryletConverter.cs:316-342` (private `told`/`hides-knows`/`lied`); `PrivateFactBeliefTests.cs` |
| D-3 | Operator positions supply public text (§12.3, 544) while §12.1a gives Public one writer; the operator's action is never in the scene prompt and appears as a separate public block | `DramaScenePromptBuilder.Build` (no operator input); `RepairLoop.cs:292-344`; `StepProse.cs:94-106` |

---

## 3. CONFORMANT statements

| ID | Statement (spec) | Code path / evidence |
|---|---|---|
| C-01 | Public is the **shared scene**, rendered once per beat before the positions, and a position's record public is replaced by the scene (§12.1a) | `RepairLoop.RenderAllAsync` renders the scene first (`:306-341`), `PositionRecord` (`:694-700`), `DramaScenePromptBuilder` (scene template + contract/place/present/style/format); 42 scene calls for 42 committed steps (exactly one each); 0 positions carry their own `public` in `RendersJson` |
| C-02 | The scene prompt carries the contract, the place, the named present cast and voices, and no ActorView or rendered fact (§12.3) | `DramaScenePromptBuilder.Build` (99-242); A/step 10 scene prompt inspection |
| C-03 | A position prompt carries only its own view plus the shared scene, never another position's render text (§12.1a) | `DramaPromptBuilder.Build` 131-138; `SceneSoFarSection` receives only scene text (`RepairLoop.cs:328-334`) |
| C-04 | The journal reader transcript is scene + every position's covert/private in order, plus the close, private styled distinctly (§12.2) | `DramaTranscriptBuilder.Build` (45-139), `BuildSegments` (182-204); `TranscriptSegmentStyle.Private` |
| C-05 | Covert noticing is resolved per declared observer with a CEL propensity and a seeded `noticing` draw; `AnyPresent` means everyone at the actor's location except the actor (§11.4, §12.1) | `CheckResolver.Resolve` 110-138, `Observers` 143-173; every draw journaled with stream/index/purpose |
| C-06 | The contract tells an actor whose covert action it is and what it noticed | `ContractBuilder.cs:86-104`, `:148-149`; `BeatContract.CovertActionIds/NoticedActionIds` |
| C-07 | Influence applies only to perceivers, and a perceiver's belief updates run before its influence (§10) | `StateCommitter.cs:193-252` (beliefs 239-243, others 245-249), `Influences` 686-706 |
| C-08 | `Belief` carries believed value, confidence, level 0..2 and pretence, supplied by the catalog's `believe` effect (A-07) | `CelEffects.cs:156`; `StateCommitter.cs:540-552`; catalog influence payloads use confidence 0.7 / level 2; observed `DeltasJson.beliefs` matches |
| C-09 | With no authored geometry, Public perception falls back to co-location (§12.1 parenthetical; S5 owns geometry) | `ViewBuilder.cs:409`; no `SpatialViewResolver` exists in the Drama folders; the two sessions author no B-169 geometry |
| C-10 | Covert/private text cannot appear in the scene: deterministic leak checks plus the LLM verifier's `covertInPublic`/`privateInPublic` | `DeterministicVerifier.cs:211-220, 284-349, 351-370`; `VerifierPromptTemplate.cs:53-58`; no Leak class for text-in-public in either session's verification (only `unknownCovertAction`) |
| C-11 | A rendering position never writes Public in a committed journal row | all 42 committed moment steps: `json_each($.positions)` → `public` is NULL/absent; the only empty-scene row is a failed attempt (F-09) |

---

## 4. Operator questions (DESIGN GAPs)

**Q1 — How should a fact record who perceived it?** (D-1; root cause of F-01, F-02, F-04, F-06)
§12.1 is stated per fact, but `Fact` stores only a channel string. Options:
- **A.** Add `AuthorAgentId`, `LocationId`, `CovertActionId` and/or `PerceiversJson` to `DramaFacts` (and to `Fact`), written at commit from the rendering position, the step's scene location and the resolved noticing results; viewers and the influence gate read it. Most faithful; changes the data model and replay hashes.
- **B.** Keep the derived rules but make them exact: Public by the fact's step location (requires storing the step's scene location per fact), Covert by action + noticing, Private by the authoring position (requires keeping `ExtractedFact.AgentId`). Same schema change for location/author, less for perceivers.
- **C.** Accept the current approximation and amend §12.1 to describe "channels" as event classes rather than perception scopes. Cheapest; abandons the epistemic model in §10 and §13.

**Q2 — What does Private mean, and should the named-holder change stay?** (D-2; the last-few-days change)
§12.1 says "the author only"; the code now treats Private as "everyone the args name", and the content pack writes two-party Private facts (`told`, `hides-knows`, `lied`, `intimacy-step`). Options:
- **A.** Private = one character's interiority (author only). Move two-party events to Covert (participants + noticers) or a new `Shared` channel, including disclosure facts, so belief influence fires for the participant rather than for every named agent. (Keeps §12.1; needs a content migration and a channel for two-party secrets.)
- **B.** Redefine Private as "named holders" in §12.1 and make it a rule that a Private fact may name only its holders; add `AuthorAgentId` and forbid third-party args. (Keeps the fix; requires a validator and a §12.1 amendment, and does not by itself stop the F-01 leak when a holder is the person being hidden from.)
- **C.** Keep the current behaviour as a deliberate "secret between named parties" semantic, accept that it conflicts with §12.1, and document it. (No code change; the spec becomes wrong.)

**Q3 — Who writes Public when the position is operator-controlled?** (D-3)
§12.3 makes operator text public; §12.1a says only the scene render writes Public and the scene does not see operator input. Options:
- **A.** Pass the operator's submitted text into the scene prompt as a must-include event, render the scene once with it, and drop the separate operator public in the transcript. (One public, player action visible to the room; requires a pre-scene operator input step.)
- **B.** Keep operator text as its own public block and amend §12.1a to name operator positions as a second writer. (Honest about the model; the scene can still contradict the player.)
- **C.** Treat an operator position as covert/private by default and let the scene ignore it. (Worst for agency; not recommended.)

**Q4 — What are `Backstory` and `World`?** (F-11)
§12.1 defines three channels; DATA-MODEL allows five; `World` is unimplemented; `Backstory` is perceived by named agents. Options: (A) add both to §12.1 with explicit perception rules, (B) drop `World` from DATA-MODEL and document `Backstory` as "shared history, visible to every named holder", (C) leave as-is and accept that a `World` fact throws at view build.

---

## 5. CONFORMANT-but-unexercised / undetermined

- **B-169 line-of-sight.** `SpatialViewResolver` does not exist in the Drama engine; the two sessions author no geometry, so co-location is the specified fallback (§12.1 parenthetical; §16 places geometry in S5). If geometry is authored in S2, `ViewBuilder` would ignore it → an untested implementation gap. **UNDETERMINED** for S5-authored geometry.
- **Covert runtime behaviour.** No covert content exists (F-05), so F-04 and the covert half of C-05/C-10 have no journal evidence. The code path is correct in isolation (per-rule noticing) but the perception of the resulting facts is wrong (F-04).
- **Operator positions.** Both sessions are 100% Engine-controlled (`SettingsJson.agentControl`), so D-3/F-09 have no runtime instance.
- **`World` channel.** Never produced; a stored World fact would fail the view build (F-11).
- **Close → scene transfer.** F-03 is proven at the prompt boundary; no session shows a specific private sentence re-appearing in a later scene. A corpus search over scene/close pairs could confirm the semantic transfer and is recommended.

---

## 6. Evidence appendix (queries run, read-only)

All via `dotnet run --project DreamGenClone.DbQuery --no-build -- sql <file>` against `DreamGenClone.Web/data/dreamgenclone.dev.db` (one SELECT per file). Key queries:

1. `SELECT Channel, FactTypeId, COUNT(*) FROM DramaFacts WHERE SessionId=? GROUP BY 1,2` → no `Covert` rows; 13 Private (A), 26 Private (B); Public 7 (A) / 12 (B); Backstory 3 each.
2. `SELECT StepIndex, FactTypeId, ArgsJson FROM DramaFacts WHERE Channel='Private'` → two-party Private facts (`told`, `hides-knows`, `noticed`, `exclusion-felt`, `intimacy-step`, `arrived`).
3. `json_array_length(DeltasJson,'$.beliefs')` per step → A: 1/2/1/1 at steps 3/6/9/11; B: 0 for all 30 steps.
4. `SELECT json_extract(DeltasJson,'$.beliefs')` → `lied(a=Becky,b=Ken)` held by Ken.
5. `SELECT … FROM DramaLlmCalls WHERE Role='DramaRender'` + `substr(system, instr(system,'Character:')…)` → per-agent prompts; literal-hit counts for `hides that they know`, `perceives a sign`, `feels excluded`, `[private]`, `changes location`, `The landing was darker…`.
6. `SELECT substr(user, instr(user,'## PERCEIVED HISTORY'), …)` for Ken (A/10), Dean (B/11), Becky (B/15).
7. `SELECT … FROM DramaLlmCalls WHERE Purpose='close'` → close prompt contains `PRIVATE:`.
8. `SELECT s.StepIndex, a.key, json_extract(a.value,'$.locationId') FROM DramaStateSnapshots s, json_each(s.StateJson,'$.agents') a` → location timeline.
9. `SELECT … json_extract(RendersJson,'$.scene')` / `json_each($.positions)` → 42/42 committed steps have a scene, 0 position publics; 42 scene calls for 42 committed steps.
10. `SELECT … FROM Sessions WHERE Id=?`, `json_each($.interactions)` → legacy interaction lengths and identical scene prefixes.
11. `SELECT COUNT(*) FROM DramaCatalogEntries WHERE Kind='Storylet' AND PayloadJson LIKE '%"covertActions":[]%'` → 144/144.
12. `SELECT … FROM DramaCatalogEntries WHERE Kind='FactType' AND EntryId IN ('told','lied','confessed')` → no content arg.

No file in the repository other than this report was created or modified, and no DB row was written.
