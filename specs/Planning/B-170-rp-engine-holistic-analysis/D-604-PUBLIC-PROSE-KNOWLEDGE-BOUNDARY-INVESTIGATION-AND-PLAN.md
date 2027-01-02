# D-604 — the public-prose / knowledge boundary: investigation and plan (session `9aed5daa`, follow-up to D-603)

**Status:** INVESTIGATION COMPLETE + IMPLEMENTATION PLAN REFINED (not implemented). The 2027-01-01 feasibility pass
changed no engine code and ran no tests; it verifies the evidence, records post-D-604 code findings (D-619/D-621), and
proposes the work. D-603 is implemented at source + targeted tests, live acceptance owed; this page does not reopen
D-603 unless the operator rules that it must.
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

---

## D-604 feasibility pass (2027-01-01)

**Status:** INVESTIGATION COMPLETE; IMPLEMENTATION PLAN REFINED; NO CODE CHANGE MADE.

Authority: the session journal, pinned content, the Drama Engine code and the binding documents are the evidence;
this section is the implementation plan. Every claim below is tagged `[journal]`, `[code]`, `[document]`, or
`[inference]`.

### 11. Verdict

The change described by D-603 and questioned here is feasible, and the knowledge boundary can be separated cleanly
from narrator prose. The proposed work remains valid, but D-604 must be implemented by two independent mechanisms:

1. **Narration authority** controls what the reader-facing prose may state about listed present participants.
2. **Knowledge/perception state** controls what facts actors perceive and what facts the extractor may create.

Permitting omniscient narration is safe only if the second mechanism is also correct. Removing the contract clauses
before Workstreams A-C above are implemented would widen prose and extraction without closing the existing public-fact
leak. `[code]` [D-603](D-603-SCENE-INTERIORITY-LEAK-DIAGNOSIS-AND-PLAN.md) already widened verifier narration
authority; D-604 is where the fact/perception boundary catches up.

The authority for this verdict is the north star, not this plan:

- `[document]` [DRAMA-ENGINE-INTENT.md](DRAMA-ENGINE-INTENT.md) states that the characters drive and each character
  has knowledge, that the journal is truth, and that narrator access is not character access.
- `[document]` [ARCHITECTURE-V2.md](ARCHITECTURE-V2.md) section 12 defines the channel/perception model:
  `Public` facts are perceived by agents present at the location, subject to line of sight; `Covert` facts belong to
  covert participants and successful observers; `Private` facts belong to the named author/participant scope.
- `[document]` [DATA-MODEL.md](DATA-MODEL.md) section 6.3 defines `Fact` by fact id/type/args/provenance/channel/truth,
  step and clock. It does not carry a fact-location or observer set.

### 12. Verified implementation gaps

#### 12.1 Public facts are location-only at the current beat

`[code]` [ViewBuilder.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs) in `Perceives`
compares `Public` facts against `agent.LocationId == request.SceneLocationId`. It does not compare the fact's own step,
the fact's beat location, the observers present at that beat, concealment, or a recorded witness decision.

`[code]` [DramaState.cs](../../../DreamGenClone.Domain/RolePlay/Drama/State/DramaState.cs) stores no beat-location or
observer set on `Fact`; [DATA-MODEL.md](DATA-MODEL.md) section 6.3 describes the same shape. A later agent who is at
the current location receives every in-window `Public` fact, regardless of whether that agent was present or could
perceive it at the fact's beat.

`[journal]` The original D-604 reproduction remains valid: session `9aed5daa` step 12 committed a `finish` fact on
`Public` at the bunkie, and at step 14 the husband in the living room had the step-12 finish facts in verifier
`perceivedContext`, while the husband's writer prompt did not contain them.

**Safe implementation shape:** derive per-fact perception from the committed replay data rather than adding a new
mutable fact scope field:

- replay step 0's agent locations;
- apply each later committed step's `DeltasJson.Moves`;
- read each beat's `StepPlan.SceneLocationId`;
- apply the beat's concealment and witness decision;
- use sightline/sound-path data where authored cover and spatial geometry exist.

This shape needs no `Fact`-schema migration, no `DramaState` hash-field migration, and retrofits existing sessions
when replaying old journal rows. `[code]` The replay and hash chain live in [JournalReplay.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/JournalReplay.cs),
[DramaJournalDelta.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/DramaJournalDelta.cs), and
[DramaReplayer.cs](../../../DreamGenClone.Web/Application/RolePlay/Drama/Journal/DramaReplayer.cs).

#### 12.2 Public facts also need covered-facade and witness rules

Current-location scoping alone is insufficient for shared-room facades. `[code]` A husband who is in the living room
at a covered-facade beat is physically co-located, but a table/body cover can conceal the pair's intimate act. Public
visibility must therefore intersect:

- presence at the beat's location;
- whether the fact is a public surface event or a covered physical event;
- the step-time `ConcealmentState`;
- line-of-sight/sound rules;
- the engine-decided `HusbandWitness` or `DisplayWitness` result.

`[code]` [ViewBuilderTests.cs](../../../DreamGenClone.Tests/RolePlay/Drama/Rendering/ViewBuilderTests.cs) already
covers the required cover model for a concealed watcher: he sees the `cover-change` but not the pair under the cover.
The D-604 implementation should reuse that coverage rather than inventing a second presence model.

#### 12.3 The `finish` fact is owned by the engine but is currently Public

`[code]` [DramaStepOrchestrator.cs](../../../DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs)
writes engine-owned `finish` facts with `channel: 'Public'`. This is the direct source of the step-12 bunkie finish
fact reported in D-604.

`[code]` Encounter acts are already participant-scoped: `intimacy-step` is written `Private` in [act.breast.md](../../../content/drama/Storylet/act.breast.md),
and `finish-resolved` is `Private` in [finish-resolved.md](../../../content/drama/FactType/finish-resolved.md).
The clean correction is to author the male/female finish fact as `Private` for the participants, while retaining an
engine-owned public encounter/return signal in its own fact type if one is required. Do not solve this by letting
prose extraction mint a duplicate `finish`.

This correction must be replay-safe: all existing `finish` facts remain in replay, but a `ViewBuilder` scope fix applies
its new visibility rules to old and new facts. `[inference]`

#### 12.4 Private facts expose named agents without a holder-only scope

`[code]` [ViewBuilder.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs) sends a `Private` or
`Backstory` fact to every agent named in its args, even for holder-only knowledge facts such as:

- `lied`;
- `hides-knows`;
- `noticed`;
- `suspected`;
- `alibi`;
- `husband-stance` with `knownToWife: false`;
- `witness-response`;
- `observed-interaction`.

D-621 introduced an explicit exception for `witness-response` and `observed-interaction`, but the general fact model
still lacks an authored holder/target scope.

The no-fallback fix is to add an explicit, UI-backed/viewable visibility mode to the fact-type payload, with an
unambiguous scope such as `holder-only(a)`, `named-agents`, or `target-only(b)`. C# must validate that the required
args exist and may not guess a scope. `[inference]`

#### 12.5 Extraction does not carry narration authority

`[code]` [ExtractionRequest](../../../DreamGenClone.Application/RolePlay/Drama/IDramaExtractionClient.cs) carries
scene text and position text but no `SceneNarrationContext`; [ExtractionPromptTemplate.cs](../../../DreamGenClone.Infrastructure/RolePlay/Drama/Llm/ExtractionPromptTemplate.cs)
therefore tells the extractor that channel means "where the prose states it" but cannot deterministically apply
narration authority.

Under D-603, D-604 must pass narration authority into extraction and prompt it to treat narrator-stated participant
interiority/residue as **literary evidence, not a new public fact**. It must also reject:

- public residue/interiority becoming a `finish` fact;
- narrator prose becoming an other's `noticed`, `discovered`, or `evidence-found` fact;
- a character's private thought becoming another character's belief;
- a non-observable return-beat line becoming an `observed-interaction`.

Advisory blanking alone is insufficient. D-603's normal path produces no advisory marker, so the primary path needs
deterministic reconciliation rather than relying on `LiteraryEvidence.WithoutPassages`.

#### 12.6 The D-621 prose-perception guard has a remaining hole

`[code]` [FactReconciler.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Extraction/FactReconciler.cs) now discards
prose-minted husband perception facts when `HusbandWitness.Perception == "misses"`.

This does not cover a beat where `HusbandWitness` is `null`:

- [finishresolve.return.md](../../../content/drama/Storylet/finishresolve.return.md) has no active other-man role;
- [brief.return-composed.md](../../../content/drama/Storylet/brief.return-composed.md) has no `other` role;
- [wife.composes.md](../../../content/drama/Storylet/wife.composes.md) has no active `other` role.

On such beats, a prose-minted `noticed`, `discovered`, or `evidence-found` fact can still enter reconciliation.
`[code]` [AwarenessPass.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/AwarenessPass.cs) will raise husband
awareness from a qualifying `noticed` fact. The guard must cover every engine-authorized perception path, not only
`HusbandWitness == misses`.

### 13. Feasibility of each workstream

#### Workstream A - Public fact and private-fact scope

**Feasibility:** High.

**Classification:** `[code]` IMPLEMENTATION GAP for the location-only `Public` path. `[document]` A
holder-only/target visibility rule for `Private` facts is a design gap where the fact-type payload has no scope field
today.

**Required implementation:**

1. Rebuild per-step location/presence from replay journal data.
2. Apply beat-time cover, line-of-sight/sound, and engine witness decisions.
3. Move engine-owned `finish` from `Public` to participant-scoped `Private`.
4. Add explicit visibility scope to fact types and validate every fact against it.
5. Align commit-time perceiver influence updates with `ViewBuilder` so beliefs and verifier/writer views use the same
   knowledge model.

**Existing proof seams:** [ViewBuilderTests.cs](../../../DreamGenClone.Tests/RolePlay/Drama/Rendering/ViewBuilderTests.cs),
[HusbandWitnessTests.cs](../../../DreamGenClone.Tests/RolePlay/Drama/Director/HusbandWitnessTests.cs),
[DiscoveryObservation.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/DiscoveryObservation.cs), and a real
`9aed5daa` step 14 journal replay.

**Required test proof:**

- Step-12 bunkie `finish` is absent from step-14 husband's `ActorView`/verifier context.
- A genuinely current public fact remains visible to an agent at that beat's location and unobscured by the
  cover/witness decision.
- A covered-facade husband does not receive pair-act facts he cannot perceive.
- A holder-only `lied`, `hides-knows`, or `noticed` fact reaches only its authorized holder.
- (Superseded by section 17: no old-session replay proof.)

#### Workstream B - Extraction narration authority

**Feasibility:** High.

**Classification:** `[code]` IMPLEMENTATION GAP: the extraction request and reconciler lack explicit narration
authority and a general engine-perception guard.

**Required implementation:**

1. Add `SceneNarrationContext?` to `ExtractionRequest`.
2. Include the active participant ids, supplied state and authority scope in extraction prompt input.
3. Rule out narrator-stated participant residue/interiority as a new `Public` fact.
4. Rule out `finish` re-extraction on return/beating-down beats.
5. Generalize the D-621 prose-perception guard in `FactReconciler` for every beat:
   - if the plan did not decide a perception, prose may not mint `noticed`/`discovered`/`evidence-found`;
   - if the plan decided a miss, prose may not mint husband perception;
   - if the plan decided a sees/hears/grounds result, only engine or grounded fact construction may supply it.

**Required test proof:**

- Narrator-stated residue/interiority on a listed present participant extracts no public `finish`, `orgasm`,
  `noticed`, `discovered`, or other actor knowledge fact.
- A genuinely public event in the shared scene still extracts normally.
- A prose claim of "Ken noticed" is rejected on a miss/no-perception beat and journaled as an extraction discard.
- A return-beat line restating a prior finish does not create a second `finish`.

#### Workstream C - Writer/verifier knowledge parity

**Feasibility:** Medium-high.

**Classification:** `[document]` DESIGN SCOPE decision between the existing D-500 projections and a broader
writer-memory extension.

**Recommended scope C1:** keep D-500's two projections but make the verifier projection and writer beliefs agree on
facts truly perceived by that actor.

- Writer memory remains each actor's own committed prose memory.
- Verifier view remains the structured perceived-fact projection.
- A fixed `Public` fact becomes truly perceived only by the beat's observers.
- Verifier knowledge is never larger than the actor's corrected `ActorView`.
- Non-rendered prior co-located scenes remain omitted from writer memory unless a later operator-authorized D-500
  scope extension is approved.

Scope C2 (matching every truly perceived fact into older writer memory) is feasible but is a larger prompt-budget and
memory-profile change. It should not be mixed into D-604 without explicit operator approval.

**Required test proof:**

- Step-14 husband writer memory/BELIEFS and verifier `ViewSummary` agree that he does not know the step-12 finish.
- Wife/Dean memories retain only facts they actually perceived or privately authored.
- Writer and verifier disagree only by projection shape, never by the underlying fact scope.

#### Workstream D - Contract clause scope

**Feasibility:** High after Workstreams A-C.

**Classification:** `[document]` CONTENT/CONTRACT DESIGN decision; the code currently contradicts D-603.

`[code]` [ContractBuilder.SceneContractFor](../../../DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs)
currently:

- strips `Her private thought` and residue clauses from scene contracts;
- appends `"her private thought or interiority in the shared scene"` unconditionally;
- uses the same scene contract in the scene writer and verifier repair path.

The generated must-not must be conditional on the narration authority:

- Prose-first with `allowParticipantInteriority=true`: narrated listed-participant interiority/residue is permitted;
  no character knowledge or new fact follows.
- Strict/external-only narration: retain the existing blanket external-only/private-in-public rule.
- Character dialogue and character knowledge: narrator permission never licenses another character to say or learn it.

Content updates must cover all affected return/composure storylets, not just D-604's original `finishresolve.return`:

- [finishresolve.return.md](../../../content/drama/Storylet/finishresolve.return.md);
- [brief.return-composed.md](../../../content/drama/Storylet/brief.return-composed.md);
- [wife.composes.md](../../../content/drama/Storylet/wife.composes.md);
- any additional return/beating-down storylet found by one targeted grep for `"room's words"`/`"private thought"`
  phrases.

#### Workstream E - Residue perception

**Feasibility:** Separate follow-up; no-prerequisite implementation should not be combined with A-D.

`[code]` D-621 already gives the engine:

- plan-time `HusbandWitness`;
- `witness-response` as Private/Backstory evidence;
- a shared husband response policy;
- inward reaction render positions;
- a reconciler guard for prose-minted perception.

Those pieces can be reused for residue perception, but D-604 Workstream E needs additional design:

- an authored residue visibility table:
  - finish place;
  - resolved residue state;
  - cover/garment state;
  - line of sight;
  - husband state and perceptiveness/attentiveness;
- a non-discovery sign result such as `noticed` plus awareness gain for ambiguous residue;
- an explicit `discovered` result only if D-592 permits it;
- a render position only for an engine-decided `HusbandWitness` or residue-witness result.

Do not let the writer decide whether Ken noticed. `[document]` D-592 says physical traces alone do not trigger
discovery, and a visible physical trace can at most support an already-grounded observation or yield a sign-level
`noticed`/near-discovery unless the operator rules otherwise.

### 14. Scope corrections to D-604

The original plan is directionally correct, but it is incomplete in these places:

- **Workstream A must include `finish` channel ownership and asymmetric `Private` visibility.** These are as important
  as step/location scoping.
- **Workstream A must include cover/concealment in `Public` perception.** Location alone is not the knowledge boundary
  in a covered facade.
- **Workstream B must include deterministic reconciliation.** Advisory marking is a safety net, not a fix for the
  extraction bridge.
- **Workstream C should not expand D-500 memory.** Keep C1 as the implementation unit.
- **Workstream D includes more than `finishresolve.return`.** Affected return/composure storylets must be audited and
  converted together.
- **Workstream E remains a separate feature and should not block D-603/D-604 A-D.**

### 15. Recommended implementation sequence

1. Add a new classified issue entry and evidence trail for D-604 in `ISSUES.md`, before code.
2. Implement Workstream A in [ViewBuilder.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Rendering/ViewBuilder.cs),
   [StateCommitter.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs), fact visibility payload
   validation, and finish fact channel ownership.
3. Implement Workstream B in [IDramaExtractionClient.cs](../../../DreamGenClone.Application/RolePlay/Drama/IDramaExtractionClient.cs),
   [ExtractionPromptTemplate.cs](../../../DreamGenClone.Infrastructure/RolePlay/Drama/Llm/ExtractionPromptTemplate.cs),
   [DramaExtractionClient.cs](../../../DreamGenClone.Infrastructure/RolePlay/Drama/Llm/DramaExtractionClient.cs), and
   [FactReconciler.cs](../../../DreamGenClone.Domain/RolePlay/Drama/Extraction/FactReconciler.cs).
4. Run a real-journal D-604 regression for session `9aed5daa` step 14 and targeted `ViewBuilderTests`,
   `FactReconcilerTests`, `ExtractionClaimGateTests`, `ProseFirstVerificationTests`, and
   `StateCommitterTests`.
5. Implement Workstream C only after A-B proof (recommended C1).
6. Audit and implement Workstream D in content, and manifest/seed a new pack version.
7. Add Workstream E only under a separate operator ruling and backlog item.

No live harness run or app publication is part of this investigation pass. No session will be claimed as accepted until
the real journal and an operator-owned app session show the corrected knowledge boundary.

### 16. Open decisions retained for the operator

1. **Fact scope:** approve replay-derived per-step presence and per-beat concealment/witness rules rather than migrating
   `Fact` and `DramaState`?
2. **`finish` channel:** approve moving engine-owned `finish` to participant-scoped `Private` for the fact/perception
   model, preserving an independently authored public encounter signal if required?
3. **Private visibility:** approve a catalog-authored holder/target scope for fact types rather than a C# allowlist?
4. **Writer/verifier parity:** approve C1 (corrected same projection; retain D-500 memory scope), or open C2
   (broaden non-rendered co-located public memory)?
5. **Contract scope:** approve the omniscient narrator for listed present participants under prose-first, while
   keeping Strict external-only and prohibiting character knowledge transfer?
6. **Affected content:** approve audit-and-rewrite for `finishresolve.return`, `brief.return-composed`,
   `wife.composes`, and any additional matching return storylets?
7. **Residue perception:** keep Workstream E deferred until after A-D, or authorize a separate D-592-compatible sign
   and visibility model?

### 17. Stored fact scope, shared with the production feed (D-631, 2027-01-01)

This section supersedes the "safe implementation shape" in 12.1, open decision 1, Workstream A step 1 and every
old-session replay proof. The operator starts new sessions after code changes, so no retrofit or migration is needed.

**Direction:** each new fact stores where it happened and who perceived it, written by the engine at commit and never
changed afterwards. It is the first slice (S0.5, now stage
[E01-S1](../ROADMAP/EPICS/E01-production-data-foundation/S1-recording/STAGE.md)) of the
[B-201 production feed](../ROADMAP/EPICS/E01-production-data-foundation/DESIGN.md), which reads the same data for a
moment's cast and a character's viewpoint.

**Already done by D-630:** the generated "her private thought or interiority" must-not and the private wording in the
return/composure storylets named in Workstream D are removed. The rest of A-C and E is unchanged.

**Open decisions before S0.5:**

1. What is stored: observer set, location, or both (recommended: both).
2. Which facts: every new fact, or only `Public` (recommended: every new fact).
3. Who decides the observers: the engine at commit from presence, cover, line of sight/sound and the witness result
   (recommended), with no value taken from prose.
4. Later discovery: a new fact for the discoverer, never an edit to the original (recommended).
5. The remaining D-604 rulings (2-7 above).
