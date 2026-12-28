# D-592 display witness, discovery and awareness plan

Status: implemented at source + content + pack `drama-core@2.0.30` + dev DB seed (`upgraded=7`) + targeted tests
(**299/299 passed**, 0 build errors); live acceptance on a new observant, non-voyeur session remains open.

## Evidence and objective

- [journal] Session `1e8c835b-fb91-4c75-a492-3900673875c3` step 3 recorded display knowledge while the scene and
  extracted fact said the husband missed it. Step 10 recorded a general noticed sign without an awareness increase.
- [code] `DisplayWitness` and the discovery/acceptance commit paths need a consistent distinction between an observed
  interaction, a generic sign, and knowledge that an actor actually conceals.
- Preserve general noticing, but do not turn an unrelated sign, private fact or historical fact into witnessed
  affair-specific knowledge. Character disposition determines whether knowledge is concealed.

## Approved implementation

1. Remove forced knowledge from ordinary `display.reach-up` and `display.kneel`; retain explicit knowledge rows.
   Resolve witness knowledge and concealment from the actual outcome and actor response, not an unconditional
   `hides-knows` write.
2. Provide the writer and verifier one consistent scene-level witness outcome without leaking private information or
   adding contradictory clauses.
3. Keep the shared `noticed` fact. Distinguish the three discovery-specific noticing variants and their repetition
   guard, and prevent generic `noticed` or `suspected` from being treated as affair evidence without a genuinely
   qualifying observed interaction. Verify pair, partner, source, timing and visibility semantics before editing;
   stop if the existing model cannot safely express the distinction.
4. Add required, UI-backed `EngineSettings.awareness` and a deterministic commit pass. Approved values are:
   - noticed: attentiveness +5, perceptiveness +2;
   - near discovery: attentiveness +3, perceptiveness +1;
   - per-step caps: attentiveness +10, perceptiveness +4.
   Qualify only newly observed husband-to-wife facts, avoid counting the same sign twice, enforce dimension bounds,
   verify interaction with `PostCrossing`, and preserve journal/replay determinism. Inspect `near-discovery` sources
   and fact provenance; do not infer observation from private, historical, duplicate or unrelated facts.
5. Wire required configuration through the production, retry and headless commit paths; validate missing/invalid
   values explicitly. Update persisted pack content, catalog validation and the existing guided editor.
6. Inventory shared consumers and run targeted tests for each changed family: witness outcomes, writer/verifier
   contracts, concealment, discovery repetition, acceptance, awareness increments and caps, missing configuration,
   schema/editor, pack validity, commit wiring and replay. No full test suite.
7. Update the append-only decision log and affected intent, component, encounter, invariant, issue, backlog and
   holistic documents in the same pass. Re-manifest using the next available pack version and seed only the dev DB;
   verify the resulting catalog state.

No app publish/restart or harness session is authorized by this plan. A new app-visible session with an observant,
non-voyeur husband is still required for live acceptance and must be separately authorized.

## Blocker discovered before implementation

- [code] `FactType/observed-interaction.md` links an observation to an interaction fact and names the other man.
  `FactType/noticed.md` has only perceiver and subject; `FactType/suspected.md` adds an optional evidence category but
  not an interaction or partner link. `Fact.EvidenceSpan` is prose, not a structured cross-fact reference.
- [code] `DiscoveryObservation.HasObservedInteraction` matches only husband and wife against any recorded observation.
  Gating a generic `noticed` or `suspected` on that predicate would also accept an unrelated sign following a different
  interaction or partner. Labeling only the discovery storylet does not establish that causal link.
- [code] `DiscoveryObservation.Apply` uses a same-step public interaction and a spatial path, but does not check the
  resolved `DisplayWitnessDecision.Perception`; a possible path alone is not proof of the separate witness decision.
- Operator ruling: general signs raise awareness only; explicitly linked discovery outcomes can affect affair
  acceptance. Define and verify the link; do not infer it from co-occurrence, an arbitrary old observation, or prose
  keyword matching.
- [code] The three `discovery.someone-notices` storylets bind husband and wife only, specify a generic sign, and use
  `exists(fact('observed-interaction', {a: husband, b: wife}))`; they neither select an interaction nor tell the
  writer or verifier which interaction the sign refers to. The observation's source points in the opposite direction,
  from observation to interaction. A source-id field assigned afterwards would not establish that the generated sign
  actually refers to it.
- Next: design and approve how a specific observed interaction is selected, represented in the scene contract and
  verified against the outcome, including multiple eligible partners and observations. Then implement the complete
  approved change. A generic historical match is not that link.

## Resolution (2026-12-28)

- Operator approved plan-time observation grounding (`DiscoveryGround`) with once-per-couple repetition guard.
- Implemented across `DisplayWitness`, `DiscoveryGround`, `PlanRecords`, `ContractBuilder.SceneContractFor`,
  `DiscoveryObservation`, `HusbandAcceptance`, `AwarenessPass`, `StateCommitter`, `EngineSettings`,
  `PayloadSchemaValidator`, `DramaKindDescriptors`, `DramaStepOrchestrator`, `DramaStepOrchestrator.Retry`,
  `RepairLoop`, `HeadlessSimulator`, `HeadlessRunner`, `DramaPreviewSnapshot`, `HeadlessWhatIfPreview`, and 7 content
  pack entries (`EngineSettings/engine`, `FactType/noticed`, `display.reach-up`, `display.kneel`, and the three
  `discovery.someone-notices*` storylets).
- Re-manifested `drama-core@2.0.30` (`4af953617c9af85704cacb65fbf8f6599d5e2322999e7894e8fda96328dc02aa`), seeded dev DB
  (`upgraded=7`), targeted test union **299/299 passed**, 0 build errors, zero new fallback findings. No app restart or
  harness run. Live acceptance remains open.
