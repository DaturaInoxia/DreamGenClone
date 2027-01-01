# D-604 — the public-prose / knowledge boundary: investigation and plan (session `9aed5daa`, follow-up to D-603)

**Status:** INVESTIGATION + PLAN (not implemented). This pass changed no engine code and ran no tests; it records the
evidence and proposes the work. D-603 is implemented at source + targeted tests, live acceptance owed; this page does
not reopen D-603 unless the operator rules that it must.
**Origin:** the operator asked, after D-603, whether permitting a listed present participant's own interiority/residue
in the prose-first public scene reintroduces a knowledge leak. The specific concern: the `finishresolve.return` scene
contract still forbids "the room's words" naming the act/finish/residue and still carries the generated must-not "her
private thought or interiority in the shared scene", and Grok ignores those rules while DS obeys them. The operator
wants to know which of these rules are protecting the knowledge boundary and which are merely forcing a prose style.
**Authority:** the session journal, the pinned content and the code are the evidence; this page is the index/plan.
Every claim is tagged `[journal]`, `[code]` or `[inference]`.
**Related:** [D-603 plan](D-603-SCENE-INTERIORITY-LEAK-DIAGNOSIS-AND-PLAN.md), D-603 section 7 (the open contract
contradiction), [DRAMA-ENGINE-INTENT.md](DRAMA-ENGINE-INTENT.md) (the knowledge-not-channel ruling).

## 1. The operator's question

> If the storylet clause and the generated must-not are removed, does that introduce leakage? The prose is third-person
> omniscient. Does the public narrative now become facts that other actors know? The residue ("Dean's cum on her tits",
> "she chose to leave it") is already true. The husband and/or other actors could notice it if they are perceptive
> enough. Does having it in the public prose break the session engine and its fact-leak rules? What needs to be
> prevented, and what is being forced that does not need to be forced?

The operator's standing rule: the engine must not let actors know things they are not supposed to know; but
"no private in public" is not automatically the right mechanism, because the narrator is omniscient and the real
boundary is knowledge.

## 2. Finding in one paragraph

The residue facts are already in state, and the reader-facing scene prose is not itself a fact record. But the engine
has a bridge from public prose to state: the extractor reads the public scene, labels a reported fact with the channel
"where the prose states it" (so `Public`), and `ViewBuilder` treats a `Public` fact as perceived by every agent at the
beat's current scene location. That bridge is real, and the engine already leaks through it independently of the
contract clauses: at step 14 the husband's **verifier** `perceivedContext` contains the step-12 `finish` fact from the
bunkie (`On Tits`, `orgasm`, `wet-pussy`, `desire-spoken`, `mutual-engagement`), although he was not there, while his
**writer** prompt does not contain it. The cause is that public-fact perception uses only the current scene location and
the history window; facts do not persist the location/observers of the beat that wrote them. D-603's verifier change
removes the blocking Leak and therefore widens the extraction path without adding a fact-layer rule that says
"narrator knowledge is not public event knowledge". So the storylet/must-not clauses are a prose guard, not the knowledge
guard; removing them is not inherently unsafe, but doing so before fixing the fact/perception layer would be.

## 3. The three layers (do not conflate them)

| layer | what it is | code / evidence |
|---|---|---|
| reader-facing scene prose | what the reader sees; the scene writer's public output | `VerifierPromptTemplate` for the Leak/interiority rules; `DramaScenePromptBuilder` |
| committed facts | the state record; `DramaFacts` rows with channel, step, clock, args | `ExtractionPromptTemplate`; `DramaExtractionClient`; `DramaState.Facts` |
| character knowledge | which agents perceive which facts, and which beliefs they hold | `ViewBuilder.Perceives`; `BeliefEvidence`; `ActorMemoryBuilder`; `DramaPromptBuilder.ViewSummary` |

- [code] A character's writer prompt carries its own `MEMORY` (prose from steps where it rendered) and `BELIEFS`, not
  the current scene text and not a raw fact log — [DramaPromptBuilder.cs](DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs#L390-L394).
- [code] The writer's memory includes a prior step only when the actor had a rendering position in it; perception for
  non-rendered steps is deliberately not guessed from current presence — [ActorMemoryBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemoryBuilder.cs#L19-L24),
  [ActorMemoryBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemoryBuilder.cs#L76-L81). Facts are omitted
  from writer memory — [ActorMemoryBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemoryBuilder.cs#L119-L121).
- [code] The verifier gets the structured `ActorView`'s raw perceived facts — [DramaPromptBuilder.cs](DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs#L420-L447).
- [code] A `Public` fact is perceived by an agent when the agent's location equals the current scene location —
  [ViewBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs#L569-L581). `Covert` and `Private` facts
  are restricted to covert actors/observers and to the agents named in the fact's args.

## 4. What the journal shows (session `9aed5daa`)

- [journal] Step 12 committed a `finish` fact on the **Public** channel with `a=Dean`, `b=Becky`, `place="On Tits"`,
  `act="grinding"` (engine provenance). The physical fact is already recorded.
- [journal] Step 13 committed `finish-resolved` on the **Private** channel with `a=Becky`, `b=Dean`, `how="leave"`
  (engine provenance). The "she chose to leave it" fact is already recorded and is private to the agents named in it.
- [journal] Step 14 (return beat) committed `aftermath` (Private), `excuse-cover` (Public), `moved` (Public) and the
  `seen` sighting facts; it did not add a new residue/noticing fact in the committed attempt.
- [journal] Step 14 attempt 4, verifier call `d9448e2583cb47b3a01276887c39c21f`: the husband's position
  (`e5043e83-e414-4ced-9f79-239623df0ab3`) `perceivedContext` contains `On Tits` and the step-12 encounter facts
  (`finish`, `orgasm`, `wet-pussy`, `desire-spoken`, `mutual-engagement`).
- [journal] Step 14 attempt 4, the husband's writer prompt (`147cb613b67f4cb6abf74d43e0e3d02f`) does **not** contain
  `On Tits`; the writer does not know the finish.
- [journal] The committed step-14 attempt 5 had an advisory-marked `participantInteriority` finding. Advisory-marked
  passages are the ones excluded from extraction (see 5.4).

## 5. The mechanical leaks

### 5.1 Public fact perception is not time/place scoped

[code] `Perceives` for `Public` compares `agent.LocationId` to `request.SceneLocationId` only; it does not use the
fact's step location or the observers present at that step — [ViewBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs#L577-L581).
[code] `Fact` stores step/clock but no location or observer set — [DramaState.cs](DreamGenClone.Domain/RolePlay/Drama/State/DramaState.cs#L20-L31) —
and the view request carries only the current step's scene location. [journal] This is why the step-12 bunkie facts
appear in the husband's step-14 perceived context when he is in the living room.

### 5.2 Writer and verifier knowledge disagree

[code] Writer memory: "a prior step where the actor was not a rendering position contributes NO memory entry, even if
the actor was present in the scene. Perception for non-rendered steps is not guessed from current presence."
[ActorMemoryBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemoryBuilder.cs#L19-L24).
[code] Verifier view: `Public` facts are perceived by whoever is at the current scene location, for every fact in the
history window. [journal] At step 14 the verifier therefore believes the husband knows the finish while the writer does
not. [inference] If the writer ever inferred or wrote that knowledge, the verifier's `knowledgeOutsideView` check would
not catch it, because the perceived context already contains the fact.

### 5.3 Extraction channel semantics and the missing narration authority

[code] `ExtractionPromptTemplate` tells the extractor that `channel` is "where the prose states it" and that a
prose-originated Public fact must quote the shared scene — [ExtractionPromptTemplate.cs](DreamGenClone.Infrastructure/RolePlay/Drama/Llm/ExtractionPromptTemplate.cs#L68-L71).
[code] `ExtractionRequest` carries no narration-authority/participant-states field — [IDramaExtractionClient.cs](DreamGenClone.Application/RolePlay/Drama/IDramaExtractionClient.cs#L66-L103) —
so the extractor cannot distinguish narrator-stated interiority/residue from a public event for other actors.
[inference] Under D-603 the verifier no longer reports permitted interiority/residue, so the passage stays in the
extraction scene and can become a `Public` fact if it matches a load-bearing fact type. `finish-resolved` is never
extracted by design, but `finish` is extractable and its hint tells the extractor to fold named orgasm/cum aliases into
it, so a return-beat sentence that re-names the finish/residue can still be read as a new `finish`; prose that says
another character notices/discovers/knows can match extractable `noticed`/`discovered`/`evidence-found`.

### 5.4 Advisory blanking only covers reported findings

[code] The orchestrator passes `literaryPassages` derived from `ProseFirstAdvisory.IsMarked` violations into
extraction — [DramaStepOrchestrator.cs](DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs#L7739-L7744).
[code] `DramaExtractionClient` blanks only `ExcludedScenePassages` — [DramaExtractionClient.cs](DreamGenClone.Infrastructure/RolePlay/Drama/Llm/DramaExtractionClient.cs#L62-L65).
[code] The extraction prompt's "blanked passages are not new events" rule therefore applies only to passages with an
advisory marker — [ExtractionPromptTemplate.cs](DreamGenClone.Infrastructure/RolePlay/Drama/Llm/ExtractionPromptTemplate.cs#L74-L76).
[inference] D-603's intended path (verifier reports no violation) produces no marker and therefore no blanking; the
safety-net path (the model still reports a finding) does. The primary path is the one that needs the new rule.

### 5.5 The contract clauses are prose guards, not knowledge guards

[code] The `finishresolve.return` storylet's must-include says "the room's words never name the act, the finish or the
residue" and its must-not forbids "her private thought or the finish named in the room's words or dialogue" —
[finishresolve.return.md](content/drama/Storylet/finishresolve.return.md#L16).
[code] `ContractBuilder.SceneContractFor` adds "her private thought or interiority in the shared scene" whenever a
private-thought clause is dropped — [ContractBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs#L4875-L4907).
[journal] This is the clause the D-603 plan section 7 flagged as contradictory with the new narration rule.
[code] Neither clause prevents the `finish` fact from being Public or from entering the husband's verifier context at
step 14; they only constrain the prose. [inference] They are the reason DS (which obeys contracts) writes the implied
shape while Grok (which ignores them) writes the stated shape; they are not the thing that enforces character knowledge.

## 6. What needs to be prevented vs what is being over-forced

**Prevent:**
- Any character learning or acting on a fact they did not perceive. The source of truth for that is the fact channel
  plus the actor's actual step/place/observer presence and beliefs.
- A `Public` fact from one step/place leaking to characters who arrive later or were elsewhere (the step-12 `finish`
  leak is the observed case).
- Extraction minting a `Public` fact from narrator-only interiority/residue, or from a prose claim that some character
  noticed/discovered/knew something. Under narration authority that is the owning participant's private truth, not a
  public event for other actors.
- The verifier using a leaky `ActorView` as its "legitimate knowledge" reference; the writer and verifier must agree on
  what the character knows, or the knowledge check is meaningless.
- A sentence deciding another character's perception/knowledge; `noticed`/`discovered`/`evidence-found` are load-bearing
  and extractable, and `noticed` drives the husband's awareness — [AwarenessPass.cs](DreamGenClone.Domain/RolePlay/Drama/Journal/AwarenessPass.cs#L152-L178).

**Do not force:**
- "The narrator may never state a present participant's own interiority/residue." That is a prose-style/channel rule,
  not the knowledge boundary. The reader is omniscient; the operator prefers the stated Grok shape.
- The storylet's "the room's words never name…" should mean **character dialogue and character knowledge**, not
  narrator prose. If it forbids narrator text, it is over-broad for the prose-first shape.
- The generated must-not "her private thought or interiority in the shared scene" should be conditional on Strict/no
  narration authority, not a blanket prose-first rule.
- Strict may keep its external-only style and reject interiority; that is a style contract.

**If the operator wants a perceptive husband to notice the residue:** that is an engine decision, not the writer's
sentence. A perception outcome should use his `disposition.perceptiveness`/`attentiveness` and the residue's
visibility, write the appropriate `noticed` (or `near-discovery`/`discovered`) fact on the correct channel/belief for
him, and then the prose renders that decided result. [code] Today `DiscoveryObservation` requires a public wife–other-man
interaction — [DiscoveryObservation.cs](DreamGenClone.Domain/RolePlay/Drama/Journal/DiscoveryObservation.cs#L88-L115) —
and `AwarenessPass` only reacts to already-committed `noticed`/`near-discovery` facts — [AwarenessPass.cs](DreamGenClone.Domain/RolePlay/Drama/Journal/AwarenessPass.cs#L152-L178).
[inference] There is no dedicated residue-perception gate; letting the writer say "Ken noticed" is the shortcut that
would leak.

## 7. Proposed plan (not implemented)

### Workstream A — scope `Public` fact perception (the existing leak)

[code] `ViewBuilder.Perceives`/`Build` needs the location/observer scope of each fact's beat, not only the current
scene location. Candidate shapes (operator decision):
1. persist a scope on the fact (scene step/location and/or observer set) and filter by it; or
2. give the view builder the per-step scene locations/presence from the journal and compute perception per fact.

Required proof: the step-12 `finish` fact must not appear in the step-14 husband's perceived context; a genuinely
current public fact still appears for agents at the beat's scene location. Add/update `ViewBuilderTests` and a
real-journal regression.

### Workstream B — extraction must respect narration authority

Pass the narration authority/participant scope (or an extraction-only statement of which passages are narrator-only)
into `ExtractionRequest`/`ExtractionPromptTemplate`. A narrator-stated participant interiority/residue must not become
a `Public` fact for other actors; it may be omitted or recorded `Private`/`Covert` to the owning participant. A prose
claim that another character notices/discovers/knows must not be minted as an observable fact unless the plan/engine
decided that perception. Required proof: a scene with a permitted interiority/residue line extracts no `Public` fact
that another actor's view receives; a genuinely public event still extracts normally.

### Workstream C — writer/verifier knowledge parity

Decide and implement one knowledge model. [code] Today the writer's `MEMORY`/`BELIEFS` and the verifier's
`ActorView` perceived facts are different projections with different presence rules
([DramaPromptBuilder.cs](DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs#L390-L447),
[ActorMemoryBuilder.cs](DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemoryBuilder.cs#L19-L81)). After A/B, make
sure the verifier's `knowledgeOutsideView` judge and the writer's inputs agree on what the character actually knows.
Required proof: the step-14 husband's verifier context no longer contains the step-12 finish; the writer's legitimate
knowledge is not smaller than the verifier's for facts the actor actually perceived.

### Workstream D — scope the contract clauses (after A–C)

- Rewrite the `finishresolve.return` storylet clause so "the room's words" means character dialogue/character
  knowledge, not the omniscient narrator; and make the must-not say no other character learns/says it rather than no
  narrator text.
- Filter the generated "her private thought or interiority in the shared scene" must-not in
  `ContractBuilder.SceneContractFor` when prose-first narration authority is on (or leave it only for Strict).
- Keep Strict's external-only narration untouched.
- Content change may require a pack version bump and seed; do not do that until A–C are settled and the operator
  approves.

### Workstream E — explicit residue perception path (operator decision, if wanted)

Design a decided perception outcome for "the husband/another actor notices the residue": perceptiveness/attentiveness
vs the residue's visibility; commit `noticed`/`near-discovery` with the right channel/belief for that actor; render the
outcome in prose. Do not let a writer sentence decide it. This is a feature decision, not a prerequisite for removing
the prose clauses.

## 8. Open questions for the operator

1. **Fact scope:** should `Public` facts be scoped to the observers present at their beat, or should encounter/pair
   facts be written on participant-scoped `Private` channels? (This determines Workstream A's shape.)
2. **Residue perception:** do you want the engine to decide whether the husband notices the residue (Workstream E)? If
   yes, at what level (`noticed` sign vs `discovered` specific fact) and with which perception inputs?
3. **Contract wording:** confirm that "the room's words never name…" may be reinterpreted/rewritten to mean character
   dialogue/knowledge, and that the omniscient narrator may name the act/finish/residue under prose-first.
4. **D-603 status:** should D-603 remain "implemented at source + tests, live acceptance owed" while D-604 is built, or
   should D-603 be held until the knowledge boundary is fixed?

## 9. Evidence / reproduction

Journal queries added for this investigation (checked in under `DreamGenClone.DbQuery/queries/`):
`d603-facts-10-14.sql`, `d603-step14-verification.sql`, `d603-step14-writer-prompts.sql`,
`d603-step14-verifier-residue.sql`, `d603-step14-verifier-positions2.sql`, `d603-step14-verifier-ken-contract.sql`,
`d603-step14-husband-contract.sql`, `d603-step14-position-identity.sql`.

No engine code changed and no tests were run in this investigation pass. When the work lands, update this plan, the
D-604 backlog item, `HOLISTIC-STATE` §§2/4, and the verification log in the same pass.

## 10. D-619 follow-up note - liar visibility (2026-12-31)

D-619 removed `lied`'s authored target influence (`content/drama/FactType/lied.md` now has `influence: []`), so the
target no longer receives the authored `lied` belief. This is NOT Workstream A: a retained lie fact's
`ArgsNameAgent` view visibility on its public/private channel can still expose the fact to the named target's actor
view. A general liar-only perception rule for retained lie facts remains open here; do not claim the general
visibility model is solved by D-619. Evidence and scope: `D-619-SILENT-WATCH-AND-WRITER-CONTEXT-PLAN.md` section 4.3.

---

## D-621 note (2026-12-31)

The husband's public-surface perception is now the plan-time `HusbandWitness` (engine-owned `witness-response`,
Private/Backstory; never Public while D-604 Workstream A is unbuilt). `DiscoveryObservation` reads it as the single
authority; the prose-minted `noticed`/`discovered`/`evidence-found` guard closes the witness-beat hole (Q9). Workstreams
A-E remain otherwise open; the witness machinery is what a future Workstream E would reuse. See backlog D-621.
