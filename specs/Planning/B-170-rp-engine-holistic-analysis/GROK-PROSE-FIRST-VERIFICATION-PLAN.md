# Session-Level Prose-First Verification Plan

**Date:** 2026-12-28.
**Status:** IMPLEMENTED 2026-12-28 (the operator's "implement the plan" is the approval of the proposed semantics;
the confirmed session-settings UI, mid-session editing, and Strict creation default are in). Backlog D-599;
DECISIONS D-599; pack `drama-core@2.0.35`. Acceptance owed: rebuild + a new operator session. Open rulings that the
implementation did NOT decide: §6 extraction-attribution remedy (trace before deciding) and §5 soft-deviation
acceptance action (needs its own ruling).
**Classification:** Design gap: explicit session-level acceptance and repair policy.
**Scope of this pass:** This plan only. No code, configuration, catalog, database, app, or test changes.

## 1. Operator goal

> "Grok writes the best prose for this type of session, i will not always use it do want to be able to use it"

> "can i loosen the verify rules by a session or by a model being used? so at least sessions can contnue"

### Confirmed session UI requirement (2026-12-28)

> "the session ui needs a session settings popup form allowing the user to make the changes during as session, it will also be on the session create and default to strict"

The session UI must offer a session-settings popup form that allows verification settings to be changed during
an existing session. The same settings form must also be available during session creation, with **Strict**
selected initially. These are confirmed requirements, not open questions about whether mid-session editing is allowed.

Preserve the option to use Grok for its prose while reducing paid rewrites and unnecessary session interruptions.
Do not remove verification or treat every imperfect page as a state-changing defect.

The proposed distinction is:

- **Literary defects:** measured, visible warnings that need not stop the session.
- **State-changing defects:** remain blocking when accepting the page would contradict the contract or corrupt
  the next beat's state.

All behavior below is a proposal unless explicitly marked as existing evidence or a confirmed operator requirement.

## 2. Evidence and limits of the diagnosis

### 2.1 Observed failure

[journal] Session `8a766ef2-7ebe-4d09-8427-b36713f55ad1`, step `12:1`, storylet `wife.composes`:

- The writer was `x-ai/grok-4.20`; verification and extraction used `qwen4`.
- Verification attempts 1 and 2 rejected an extraction/check attribution mismatch: the confirming `noticed`
  fact did not belong to the subject bound to the composure check.
- Attempt 3 rejected replay of the previous page's closing sentence and already-played dialogue/actions.
  Step 11 contains the drive/rain, drinks/ice, traffic/game, and leg-touch material cited in the verdict.
- The failed step incurred nine render calls, three verifier calls, and two extraction calls.
- Serialized scene request lengths grew from approximately 60,000 to 77,000 to 94,000 characters.
  These are character counts, not token counts or monetary costs.

[inference] This is a mixed pipeline failure. The first two attribution failures do not establish that the
writer alone was responsible. Repeatedly rewriting prose may not correct an extraction-side defect.

[inference] Carrying defective drafts into larger repair prompts may reinforce repetition. This is a hypothesis,
not a proven explanation of Grok's internal behavior.

### 2.2 Length is a separate issue

[journal] In this session, steps 6-9 printed an aim of about 712 words but an acceptable range of 280-1,144.
The committed scenes measured approximately 913-1,084 whitespace-delimited words. Step 11 printed an aim of
about 461 words, accepted 168-754, and produced approximately 576.

[code] Length-only violations already cannot block a beat or trigger a length repair:
[RepairLoop.Repairable / IsLengthViolation](../../../DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/RepairLoop.cs)
and `EffectiveAction`.

This plan does not introduce a word-count rejection, padding repair, or automatic truncation.

### 2.3 Existing policy mechanisms

[code] [VerifierPolicy](../../../DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/VerifierPolicy.cs) contains
`MaxRepairs`, per-class acceptance actions, and deterministic-check settings.

[code] The [guided verifier-policy editor](../../../DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs)
exposes these controls. The authored [default policy](../../../content/drama/VerifierPolicy/verifier.default.md)
rejects `Continuity` and `Disclosure`, while accepting several other classes with a recorded deviation.

[code] [DramaStepCatalog](../../../DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepCatalog.cs)
loads the scenario-scoped, pinned `verifier.default`. Its inspected policy-resolution path does not select a
policy by session preference or writer model.

[code] [RepairLoop](../../../DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/RepairLoop.cs) keeps
act-defining violations blocking, refuses acceptance of unparseable channel output, and carries the previous
draft into prose repairs.

Changing the repair limit alone does not change whether a remaining violation is accepted.

## 3. Proposed policy ownership

### 3.1 Session choice first

Extend the existing session-creation/options flow with an explicit choice of a versioned verification profile:

- **Strict:** preserve existing behavior; do not silently redefine the current policy. This is the confirmed
  initial selection during session creation.
- **Prose-first:** accept explicitly identified literary deviations without paid rewrites.

Store the selected profile identity/version with the session and resolve it through one active policy path.
The profile's behavior settings must be persisted catalog data and editable through the existing guided editor.
Missing, invalid, or unpinned required configuration must fail with an explicit named diagnostic.

Mid-session changes are explicitly required, through the session-settings popup described below. They must not
rewrite committed history or mutate the shared catalog policy. The compatibility strategy for sessions created
before this feature still requires an explicit design decision.

### 3.2 Model selection is not policy selection

Do not automatically weaken verification because the writer is Grok. Changing the writer must not silently
change acceptance rules or repair budgets.

A model-associated suggested profile could be considered later, but the operator must confirm it and the
session must retain the resulting explicit selection. Model-based automation is outside the first implementation.

### 3.3 Session-settings form (confirmed surface requirements)

- Add a **Session settings** action to the existing session UI that opens a popup form.
- Use the same settings form in the session-creation flow; do not build independent forms with divergent controls.
- Session creation initially selects **Strict**. This is an explicit UI selection of configured policy data,
  not a runtime fallback when required policy data is absent.
- The popup loads the existing session's saved settings, not the creation default.
- Allow the operator to change the verification profile during the session and save it for that session only.
- Present the selected profile's acceptance behavior and repair budget clearly, including the boundaries that
  cannot be relaxed. Editable repair-budget overrides remain subject to the open policy ruling in section 9.
- Provide Save and Cancel; Cancel leaves persisted settings unchanged. Validation or save errors must remain
  visible and must not report success.
- Do not reset the selected profile when the writer changes or when the popup is reopened.

Reuse existing dialog/form primitives and extend the existing session flow. Do not add an unrelated settings
page, a second policy resolver, or controls for unrelated RP behavior.

### 3.4 Effective timing and audit (proposed mechanics)

Recommended timing: save a new session-settings revision for the next explicitly started beat or retry.
An in-flight beat and all of its automatic repair rounds retain the settings captured when that beat began.
Opening or saving settings must not trigger a generation call or automatically retry a failed beat.

Persist the effective profile/version and settings revision with each step so journal/replay can explain
which policy accepted or rejected it. Switching back to Strict affects future work, not previously accepted
deviations. A failed draft is not retroactively committed merely because the profile changes.

The timing, concurrency behavior, retry application, and revision representation require implementation-design
approval. The operator has confirmed mid-session editing, not these storage or scheduling details.

## 4. Proposed acceptance matrix

| Finding | Prose-first treatment | Guardrail |
|---|---|---|
| Word count, style, harmless recap or repeated closing text | Record warning; no rewrite | No new events or changed state may be authorized by the warning |
| Replay of an already-played action | Advisory only when demonstrably non-state-changing | Do not duplicate effects, contact progression, moves, or outcomes |
| Wrong location, invented arrival, contradictory presence, state-changing rewind | Block and allow bounded repair | The next beat must not inherit false state |
| Hard boundary, consent/crossing breach, wrong required act | Remain blocking | A profile cannot waive these invariants |
| Unparseable channel output | Remain blocking | No valid render record exists to accept |
| Disclosure, perception, or check-confirmation attribution mismatch | Diagnose writer versus extraction/check cause | Never fabricate confirmation or convert uncertainty into success |

Do not implement prose-first by making the whole `Continuity` class advisory: it contains both repetition
and potentially consequential contradictions. A narrower, evidence-bearing distinction is required.

The advisory classifier must consider the actual contract and journaled state, not merely the verifier's label.
If the finding cannot be established as literary-only, it remains blocking with the uncertainty visible.
This is conservative acceptance, not substitute state or guessed configuration.

## 5. Proposed repair and failure handling

Recommended prose-first budget: **at most one repair round after the initial draft**, configured explicitly.
This is not one API call: a round can render the shared scene and dependent positions.

- Warning-only findings must not trigger a rewrite.
- Blocking findings may consume the configured repair budget.
- At exhaustion, pause with the draft and precise remaining reasons visible; do not automatically buy another round.
- Do not present a withheld draft as committed prose or apply its deltas.
- Do not route to another writer as a hidden fallback.
- Do not infer success for a failed check to let a scene continue.
- Preserve dependency consistency when the shared scene is repaired; dependent position text must match it.

An optional operator action to accept a **soft deviation** may be designed separately. It must be explicit,
journaled, and unable to override hard boundaries, required acts, or unusable output. This action is not part
of the initial recommendation and requires a ruling before implementation.

## 6. Extraction/check attribution

Trace the step-12 mismatch through the planned check, rendered evidence, extraction request/response,
reconciliation, and repair instructions before deciding its remedy.

- If the prose is valid and the extraction attributed its evidence incorrectly, do not classify that as a
  writer-compliance defect.
- If the prose genuinely contradicts the selected check, retain blocking verification.
- Any bounded extraction-specific retry, or explicit unconfirmed outcome, requires its own configured policy
  and decision about whether commit is safe. Neither is authorized by this plan.

Loosening continuity alone would not have addressed step 12's first two failed attempts.

## 7. Proposed implementation sequence and blast radius

1. Confirm the open rulings below and document the approved authority changes.
2. Trace all consumers of verifier policy and continuity classification, including reconciliation and replay.
3. Extend versioned policy data and its validation for the approved advisory distinctions and repair budget.
4. Add the shared session-settings form to creation (initial Strict selection) and the session popup
   (load saved settings); persist explicit mid-session revisions through one policy resolver.
5. Update verification, repair, journaling, and failure presentation together.
6. Add focused tests for each changed decision and affected consumer family.
7. Build, run targeted tests only, and report pre-existing failures separately.
8. Update directly affected design references, decision log, backlog item, and holistic index in the same pass.

Likely affected owners: `VerifierPolicy`, policy schema validation, verification records/classification,
`DramaStepCatalog`, genesis/session persistence, `RepairLoop`, extraction reconciliation, guided editors,
session creation/options, session-settings popup and shared form, inspector/failure presentation, and focused tests.
Exact files and any schema migration must be established in the implementation approval plan.

Do not change writer sampling, prompt style, selection, gate thresholds, encounter policy, or migration
converters as incidental fixes. No publish/restart, database mutation, or paid validation is implicitly approved.

## 8. Verification and acceptance

Focused tests must prove:

- Strict sessions preserve existing acceptance and repair behavior.
- Session creation initially selects Strict and persists the operator's explicit choice.
- Creation and the session popup share the same settings form and validation contract.
- The popup loads saved settings; Save persists only that session's change, and Cancel changes nothing.
- Switching Strict / Prose-first during a session does not rewrite committed steps or alter shared catalog data.
- Reopening the popup or changing writers preserves the saved session settings.
- Under the proposed timing, an in-flight beat retains its captured policy through all automatic repairs;
  the next explicitly started beat or retry uses the saved revision.
- Saving settings neither invokes a model nor automatically retries or commits a failed draft.
- Missing configuration and validation/save failures are visible; Strict is not substituted for invalid data.
- Prose-first literary-only findings commit with visible deviations and zero repair rounds.
- A repeated closing passage cannot duplicate state effects.
- Wrong-place/arrival/state-changing rewinds remain blocking.
- Hard boundaries, wrong required acts, and format failures remain blocking under every profile.
- One configured repair round is exhausted once; warnings do not consume it.
- Changing writer models does not alter the session's selected policy.
- Missing/invalid profile configuration fails explicitly; pinned versions remain stable.
- Attribution uncertainty does not become a fabricated successful check.
- Journal/replay retain the effective profile, findings, acceptance action, and committed state consistently.

Compare **cost per accepted beat**, not just token price: include all renders, verifier calls, extraction calls,
repairs, and failed attempts. Separate writer, verifier, and extraction causes. Record first-pass acceptance,
repair rounds, blocking interruptions, length overshoot, replay, and prose quality.

No monetary improvement threshold has been approved. No live or paid comparison is authorized now.
Any later comparison needs a bounded operator-approved budget and identical saved inputs where practical.
The SessionHarness remains opt-in; the operator's new app session is acceptance, not unit tests alone.

## 9. Open operator rulings before implementation

**Confirmed:** Session-settings popup, the same form on session creation, an initial Strict selection,
and the ability to change settings during an existing session.

1. Approve the proposed profile semantics and no automatic model override?
2. Approve the literary-only acceptance boundary in section 4, including non-state-changing action replay?
3. Approve one configured repair round for prose-first, followed by a visible pause on hard failure?
4. Decide compatibility for older sessions and approve the proposed mid-session effective timing, concurrency,
   retry behavior, and revision audit. Mid-session editing itself is already required.
5. Decide the extraction-attribution remedy after tracing its cause; do not blanket-soften Disclosure.
6. Decide whether a separate, journaled soft-deviation acceptance action is wanted.

**Next action:** Review these rulings, then present the exact implementation file list and blast radius for
explicit approval. Documenting this plan is not that approval.

## 10. D-599 live acceptance failure and correction (2026-12-28)

[journal] Session `df82e9a6-3c51-4de4-9dd1-99813f0f51fb`, step `4:2`, `act.manual.him`, failed after two
verification attempts. Its stored record confirms `verificationProfile: verifier.prose-first` and
`settingsRevision: 1`. The final findings were a 91-word private channel over its 80-word target and replay of
step 3's closing sentence. The quoted closing sentence is present in step 3's committed scene.

[code] `ProseFirstAdvisory.ExtractQuotedProse` required the literal explanatory marker `the prose instead:`.
The actual verifier used `replaying the previous page's closing sentence verbatim: "..."`, so quote extraction
returned no match and the literary replay incorrectly remained blocking. Existing tests used the same narrow
marker as the implementation and did not cover the real response shape.

[code] The private word-count finding was already non-blocking through `RepairLoop.EffectiveAction`.
`BuildRejectionMessage` nevertheless counted and printed every remaining finding, making the warning appear to
be a second cause of rejection.

**Approved correction, implemented at source:**

- Extract the paired straight or typographic double-quoted passage independently of explanatory wording.
  Keep previous-page whitespace-normalized matching, configured replay/recap flags, and Strict behavior.
- Keep place/frame findings blocking, including the engine's `This beat happens in ...` clause when reported
  as `mustIncludeMissing` rather than `locationDrift`.
- Build rejection summaries from findings whose existing effective action is `RejectStep` only.
  Preserve all findings in the attempt journal; do not alter word-count policy or hide warnings there.
- No profile, repair-budget, UI, catalog, database, or model-resolution change.

[code] Verification: `ProseFirstVerificationTests` + `RepairLoopTests` baseline **36/36**; the five new cases
failed before the correction; the full affected-class filter after the correction **41/41**, with zero failed
or skipped tests. The mixed replay/private-overrun case accepts both warnings on the initial verification pass.
The place, boundary, wrong-act, Strict, and repair-budget cases remain green. The test command rebuilt the
affected projects successfully. Pre-existing package/advisory and compiler/analyzer warnings remain unrelated.

**Acceptance still open:** the operator must load the rebuilt application and explicitly retry or start a new
session. No app publish/restart, paid call, harness run, or live journal mutation was performed. Unit proof is not
live acceptance; the failed `4:2` record remains evidence, not a rewritten success.

## 11. Further live failure - quoted contract and perception findings (2026-12-28)

[journal] Session `1c4895ea-bade-4696-beae-2e480a3ce098`, step `6:1`, `act.manual.her`, used
`verifier.prose-first`, revision 0. The first verification attempt marked its replay finding advisory but
remained blocked by staging. The second attempt retained three effective blockers: a closing replay and two
`Perception/knowledgeOutsideView` findings. Word-count findings remained in the journal but were correctly
excluded from the rejection summary.

[code] The preceding correction was incomplete: `ProseFirstAdvisory.ExtractQuotedProse` reads the first quoted
span. Attempt 2's evidence quotes the `Continue:` contract instruction before quoting the replayed prose, so it
extracts the instruction instead. [journal] Step 5 does not contain that instruction; it does contain the
replay prefix quoted later in the finding. This is a quote-attribution defect, not missing Prose-first selection
or a need to introduce approximate matching.

[code] The authored Prose-first policy still maps `Perception` to `RejectStep`; the advisory classifier handles
only `Continuity`. The shared scene template prohibits character interiority. [journal] The verifier's two
findings concern Ken being described as unaware and Becky's restless need being narrated in shared prose.
Correcting replay extraction alone would therefore not make this pass acceptable.

**Next action:** propose quote attribution that distinguishes quoted instructions from quoted rendered evidence,
with an exact multi-quote regression and the existing hard-defect guards. Separately obtain an operator ruling
before changing perception acceptance: narrator emotional color and consequential hidden-knowledge disclosure
must not be blanket-softened together. No code, policy, tests, app, or database changed during this diagnosis.
Live acceptance remains open.

## 12. Root-prompt correction and state-safe narration (2026-12-28)

**Status:** IMPLEMENTED at source after the operator's "implement it" approval; live acceptance remains open.
This follow-up explicitly adds writer/verifier prompt alignment
and narrowly dependent extraction evidence handling to the original scope; section 7's prohibition on incidental
prompt changes does not exclude these now-requested corrections.

**Confirmed operator direction:** address the actual instructions being sent, not just Grok or rejection rules.
The operator selected `limited-interiority`: allow emotional color/interiority for the active pair, but never
invent off-screen actions, disclosure, knowledge changes, or completed acts. Strict creation remains unchanged.
This narration ruling expands the original Prose-first literary boundary; it does not soften the whole Perception
or Leak class.

### 12.1 Actual sent-prompt evidence

[journal] Eight calls at `1c4895ea-bade-4696-beae-2e480a3ce098:step:6:1`: two rounds, each comprising a Grok
shared scene, two Grok positions, and one `qwen4` verifier. The actual requests, not reconstructed prompts, show:

- The shared-scene system says both "never write any one character's interior" and that a short scene "is rejected,
  however good the prose". The character system also says a private segment over 80 words "is rejected".
  The scene STYLE instead says a complete short beat is fine. [code] `RepairLoop.EffectiveAction` already makes
  word-count findings non-blocking. The threats are stale instructions, not the actual acceptance rule.
- PRESENT supplies Ken's "curious observer" casting and explicitly states his current stance is unaware.
  The contract separately demands the pair's side, with the act hidden from him. STATE IN WORDS supplies Becky's
  "Need for novelty - restless"; STYLE asks for the body's experience of desire. The writer has a source for these
  phrases, although the current external-only rule forbids directly narrating the pair's interiority.
- The previous page and handoff themselves contain interiority/anticipation and an assertion that the room is
  unaware. The handoff repeats the previous final paragraph immediately before the contract, while instructing
  the writer not to copy it. [inference] This supplies a strong copying example; it does not establish why Grok
  chooses it internally.
- First scene user text: 61,750 characters, including 24,022 in older INTERACTION HISTORY and 7,246 in PREVIOUS PAGE.
  Repaired user text: 70,987 characters. These are character counts, not tokens or costs.
- The actual repair asks for the chair staging correction only, while requiring other text to survive
  "word for word where you can". [journal] Replay was already advisory in the first verification pass.
  [code] `RepairLoop.WithProseRepair` preserves unmentioned draft text; it does not distinguish the draft's
  literary defects from its established events.
- Both verifier requests contain `stepId, scene, positions, checks, wardrobe, previousPage, placement, openAct`.
  `scene` has only `agentId, contract, render`; perceived context belongs to positions. No explicit narration
  mode or shared-scene source authority is supplied. [code] `VerifierPromptTemplate` defines
  `knowledgeOutsideView` for positions, yet [journal] both latest findings use it on `scene`. The template separately
  defines public private-thought leakage as `privateInPublic/Leak`. The current contract and classification
  therefore do not express the operator's desired narration distinction reliably.

Reproduce the request inspection with `helpers/dbq.ps1 sql
DreamGenClone.DbQuery/queries/drama-head-model-prompts.sql <sessionId>` and parse each JSON record's `request`.
Compare system/user messages, not just the current source templates.

### 12.2 One authority shared by writer, verifier and acceptance

Use the session's already resolved, pinned policy to author the narration choice. Strict remains external-only;
Prose-first explicitly allows limited interiority for the active, bound participants. Expose the authored choice
through the existing policy editor and the existing settings form's profile explanation, not a new model override.
Specify policy-version compatibility before implementation: existing pinned profiles must not silently acquire
new semantics; missing required new configuration must fail explicitly.

Derive one structured narration scope from the selected policy, bound participants, their supplied state, and
the existing scene/view data. Give writer and verifier the same scope. Do not scrape allowed knowledge from
English style lines or use the writer's full privileged context as any character's knowledge.

The rule to express consistently is:

- The engine has chosen this beat's act, participants, place, outcomes and limits. Render that choice; prose
  does not choose another one.
- Prose-first may color the active participants' present feelings from the state actually supplied.
  It may not invent a decision, consent, discovery, disclosure or completed event to explain those feelings.
- Narrator access is not character access. One participant cannot act on another's private information merely
  because the reader can see emotional narration.
- Outsiders' hidden thoughts and knowledge remain outside this limited scope. In particular, supplying Ken's
  stance for staging is not permission to cut to his interior or invent what he now knows.
- Word targets are aims only. No length miss blocks, buys a repair, or changes state. Keep the target but remove
  every contrary threat from scene and position prompts.

Do not globally relabel or accept Perception/Leak findings. Accept only the configured, demonstrably permitted
literary subtype; unsupported claims and consequential contradictions retain existing blocking treatment.

### 12.3 Continuation and repair instructions

Replace literal "continue the last sentence" cues with one consistent temporal handoff: the ending has already
happened; begin with this beat's next action, including any required staging transition. Keep the prior page as
bounded context and distinguish it clearly from instructions and from the failed draft.

Remove conflicting generic STYLE directions that delay an already selected act; preserve its authored mechanics,
register and stop. Do not change intensity values, selection, gate thresholds or encounter budgets.

For a repair, preserve the draft's unaffected events, identities, location and required action, not every
unreported sentence word-for-word. Permit small connective/narration corrections needed for the same contract.
Do not demand length preservation as prose quality, introduce another repair round, or append older failed drafts.
Keep dependent positions aligned with the repaired shared scene. Test the existing anti-stub guard separately
before proposing any change to it; its removal is not part of this plan.

Correct replay attribution using explicit rendered evidence versus clause identity, rather than treating the first
quote in an explanatory string as the passage. If structured fields are added, update producer, parser and journal
together. Validate any quoted span against the actual render and prior page. No fuzzy-match threshold or hidden
guessing branch is approved.

### 12.4 Preserve state at the evidence boundary

[code] `ExtractionPromptTemplate` already excludes facts inferred from earlier steps, memory, atmosphere and mood;
it requires evidence for planned outcomes. `ExtractionClaimGate` rejects engine-only lifecycle claims, invalid
participants and stance regressions. `StateCommitter` applies accepted extraction facts and their effects.
These safeguards are useful, but do not prove that every advisory replay is immune to duplicate effects.

The acceptance proof must establish:

- Permitted emotional narration produces no new knowledge, consent, commitment, move or completed-act fact just
  because it appears in public text. Preserve actual dialogue promises and independently evidenced events.
- A literary replay is not a newly performed event and cannot confirm a new check or duplicate an old effect.
  Carry the specifically attributed advisory material to the existing extraction/reconciliation boundary when
  necessary; do not deduplicate every repeated phrase or forbid a legitimate new occurrence of the same act.
- The actual selected act still needs new, correctly attributed evidence. Advisory acceptance cannot manufacture
  confirmation, waive an act-defining miss, or overwrite an uncertain result.
- Hard boundaries, location/presence, wardrobe continuity, discovery/disclosure and participant knowledge changes
  retain their existing state-safe checks. Journal warnings and rejected claims explicitly.

Any required claim-admission change must be bounded to these evidence cases, with its consumer-family tests.
If the current evidence representation cannot support that distinction safely, stop and present the gap; do not
substitute guessed state or silently drop unrelated facts.

### 12.5 Implementation owners, blast radius and acceptance

**Owners to change together:** `VerifierPolicy` and `PayloadSchemaValidator`; `DramaKindDescriptors` and the
authored Strict/Prose-first policy entries; `DramaScenePromptBuilder` and `DramaPromptBuilder`;
`DramaStepOrchestrator.BuildScenePrompt` and its retry call site; `IDramaVerifierClient`, `VerifierPromptTemplate`
and `DramaVerifierClient`; `ProseFirstAdvisory`, `RepairLoop`, and the verification evidence parser/record if
structured evidence is introduced. Narrow extraction-request/template/reconciliation changes belong in the same
pass only where required by section 12.4. Update the intent, encounter reference, D-599 ledger and decision trail.

**Blast radius:** writer instructions, model-verifier attribution, Prose-first literary acceptance, repair
instructions, and admission of the specifically affected prose claims. Strict retains its acceptance boundary;
only false length threats and unambiguous handoff wording change across profiles. No selector/gate/character-stat
formula change, new UI pipeline, model fallback, migration converter edit, app restart, DB mutation, or paid call
is included.

**Focused proof:** paired Strict/Prose-first narration tests; supplied versus invented interiority; outsider
knowledge and cross-character knowledge leakage; quoted clause before rendered quote; replay-plus-new-action
versus a real rewind; no double effects from replay; no mood-derived fact; required-act confirmation;
hard location/wardrobe/boundary guards; repair preserves events without preserving defective wording;
primary/retry policy parity and pinned-version diagnostics. Run only affected test classes, not the full suite.

**Operator acceptance:** after separately approved content publication and app deployment, a new operator session
must show good prose, fewer literary-only rewrites, and correct act/knowledge/location/wardrobe state in the journal.
No model-compliance or cost improvement is claimed before that evidence. The original planning pass inspected saved
calls only; the separately approved implementation is recorded below.

### 12.6 Approved implementation and verification

[code] Compatibility is an explicit optional extension:
`proseFirst.narration.allowParticipantInteriority`. An older pinned profile without `narration` remains external-only;
a present extension without its Boolean fails `PayloadSchemaValidator` by the exact field name. Strict remains the
creation default. The existing policy editor exposes the Boolean, and the shared session-settings form explains
limited participant feelings only when that flag is explicitly true. No model-specific override or automatic repin.

[code] `DramaStepOrchestrator.BuildScenePrompt` derives one `SceneNarrationContext` from non-watcher scene positions,
present cast and the supplied dimension-band/mood notes. Missing participant state/presence, duplicate positions,
or an empty enabled scope fails `DRAMA-CFG-002`. Both primary and retry use that builder. Writer, repair and verifier
retain the same scope; narrator authority never becomes another character's knowledge. Unsupported interiority,
outsider hidden state, disclosure, wrong acts, place/frame and other consequential defects remain blocking.

[code] Scene/position prompts no longer threaten length rejection. Temporal handoff says the previous ending has
already happened; continuation STYLE omits the conflicting generic pre-explicit delay. Repair preserves unaffected
events/identities/place and permits necessary connective corrections, not defective wording word-for-word.
The existing anti-stub shrink guard and repair budget are unchanged.

[code] Verification carries optional `renderQuote`, `subjectAgentId` and `stateQuote` fields through template,
parser and journal records. `ProseFirstAdvisory.Classify` requires the exact unique current-scene passage; replay must
also match the previous page and authored replay/recap flags. Legacy explanatory quotes are considered together, not
first-quote-wins; ambiguity or an invalid explicit quote remains blocking. `participantInteriority` requires the
enabled extension, an active subject, supplied-state attribution and a literary Perception/Leak finding. It does not
make those whole classes advisory.

[code] Marked passages remain reader-visible but are blanked in an extraction-only scene copy. `LiteraryEvidence`
rejects public fact evidence inside or containing those passages, or absent from the remaining scene, with a journaled
`DRAMA-EXT-004`, before planned confirmation/adjudication and again at the orchestrator boundary.
The existing `ProseClaimGrounding` checks advisory-pass public evidence, including planned checks; this closes their
normal grounding bypass without changing passes with no exclusions. The initial extraction, malformed-answer repair
and empty-result retry carry the exclusions. Mixed broad evidence needs an independent new-event quote; no guessed
partial credit. Independently grounded covert/private evidence is not discarded by a public-scene exclusion.
New action can still confirm a check; replay cannot repeat its effect, and supplied emotion cannot mint a public fact.

[code] Proof: pre-change targeted baseline **183/183**. Final affected writer/verifier/parser/repair/extraction,
policy/schema/editor/settings, primary/retry/reconciliation and state-committer classes rebuilt and passed
**483/483**, zero failed/skipped. The separate `PackValidityTests` run passed **15/15** after extending the real-pack
profile assertion. Tests include quoted contract before replay, strict/old-pin compatibility, unsupported/outsider
state, shared primary/retry authority, actual withheld-versus-new arousal/act effects, repaired extraction and
independent covert evidence. Intermediate failures were new fixture mistakes (wrong branch name, parsing a prefixed
JSON request, and using covert evidence in a public-exclusion test); corrected forward, none left failing.
Existing package/compiler/analyzer warnings remain unrelated; no dependencies changed. No full suite run.

[code] Final combined rebuild after the evidence-grounding review passed **498/498**, zero failed/skipped
(the same 483 affected tests plus 15 pack tests). The extraction regression also rejects invented evidence absent from
the remaining scene on both initial and repaired answers. The outsider test supplies a forged outsider state entry,
so the active-plan membership guard itself is proved, not merely dictionary membership.

[code] Canonical `pack-manifest` validated **985** entries and generated `drama-core@2.0.36`,
hash `a59aa1162d6aefde5376a5a527ac0f6eead8e8796555d192132f7083978e6afc`.
This was manifest generation only: **no dev-DB seed/mutation, app publish/restart, paid call or harness night**.
Next action: separately approved content publication and app deployment, then a new operator session with the updated
pinned Prose-first entry. Older sessions retain their pinned profile semantics; no old journal was rewritten.

### 12.7 D-603 supersession of the limited-feelings wording (2026-12-29, session `9aed5daa` step 14)

[code] Supersedes the "limited feelings only" and "unsupported interiority remains blocking" wording above for the
enabled prose-first narration extension. A listed present participant's own thoughts, decisions, cravings, feelings and
residue are permitted scene narration; the verifier reports none of it (not `privateInPublic`, `covertInPublic`,
`knowledgeOutsideView` or `participantInteriority`), and `ProseFirstAdvisory.Classify` keeps an attributed
`privateInPublic`/`covertInPublic` scene finding as an advisory safety net. An outsider's interiority, an unattributed
finding, a Strict profile or a scene without narration authority still leaks. `ParticipantNarrationRule` invites the
stated shape; the no-invention/knowledge-transfer/outsiders-outside guards remain. See
`D-603-SCENE-INTERIORITY-LEAK-DIAGNOSIS-AND-PLAN.md` section 7 for the implementation and the remaining
`finishresolve.return` contract contradiction. The deeper fact/perception investigation is D-604
(`D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md`).


### 12.8 D-605 near-verbatim replay warning and same-family act exclusion (2026-12-29, session `9aed5daa` step 27)

**Operator ruling.** "This again should NOT stop the session from proceeding and cost money for expensive model like
Grok ... This should not stop the session from proceeding, why does Grok model not follow the intructions (do not repeat
just continue form last scene)". The replay must be a warning, and the engine-side cause of the repeat must be fixed.

**Observed [journal].** `9aed5daa-1168-4463-9620-fdeb0bde2cc2:step:27:2` failed after two attempts with one blocking
`[Continuity] scene: mustIncludeMissing` replay. The scene opened by replaying step 26's last action almost verbatim
("his fingers racing faster against Becky's soaked pussy" against "his hand racing faster against her pussy"), so exact
previous-page containment in `ProseFirstAdvisory.Classify` missed it. Steps 25-27 were three manual acts in a row
(`act.manual.him` -> `act.manual.mutual.other` -> `act.manual.mutual`), and step 27's contract still required
"her response: she matches his pace and loses hers when he changes" - the mechanics step 26 had already played. The
writer followed the must-include; the contract contradicted its own anti-repeat clause.

**Implemented [code].** `ProseFirstAdvisory.IsAlreadyPlayed` accepts exact normalized containment or a deterministic
near-verbatim reuse: the quoted passage has at least 8 words, at least 75% of its words occur in the previous page, and
it shares a contiguous verbatim run of at least 8 words with that page. Place/frame, unavailable previous page,
ambiguous/absent current quote, disabled flags and Strict stay blocking. `StoryletSelector.ApplyActFamilyProgression`
excludes the previous act family (`AgentPolicy.ActFamilyKey`) while another family's ladder act is eligible and
drawable, using the new `act-family:repeat` failure; this enforces D-597's operator ruling rather than relying on the
soft family penalty. This supersedes the earlier "no fuzzy-match threshold" caveat for this one deterministic shared-span
test: it is exact-text evidence, not a similarity score, and it stays under Prose-first.

**Tests.** `ProseFirstVerificationTests` (near-verbatim paraphrase commits with zero repairs; a seven-word shared
opening with new prose stays blocking) + `EscalationIsNeverExcludedTests` (same family excluded while another family is
eligible; repeat still plays when it is the only family) **45/45**; build 0 errors. No content/pack/DB change; no
publish/restart or night. Acceptance: rebuild/republish and retry step 27 or start a new session.


### 12.9 D-606 withdrawal of the same-family selection gate and the same-act continuation contract (2026-12-29, session `9aed5daa` step 27)

**Operator correction.** The D-605 retry `27:3` selected `act.touch.clothed.performative`; the operator ruled that is
the wrong storylet - the step must play `act.manual.mutual` - and that the change must not modify the selection or the
beat. Section 12.8's `ApplyActFamilyProgression` gate is therefore withdrawn. Selection returns to the D-597
soft-preference path (no family exclusion); the step's storylet is again `act.manual.mutual`.

**Root cause of the earlier replay.** The same-act continuation contract re-required the mechanics step 26 had already
played ("her response: she matches his pace and loses hers when he changes; pacing: matched at first, then racing each
other"), so the writer replayed that page. `ContractBuilder.Build` now detects a beat continuing the same open act code
and calls `PhysicalClause(..., continuation: true)`: `her response` and `pacing` are omitted, the ongoing contact
(hands/bodies/sound) remains, and `SameActContinuationClause` tells the writer to continue from the last moment and not
replay the previous page's sentences or opening response/pacing. A different or opening act keeps its full mechanics.
D-605's near-verbatim previous-page replay warning stays.

**Tests.** `ContractBuilderTests.Build_ASameActContinuation_DropsTheAlreadyPlayedResponseAndPacing_ButKeepsTheContact`;
contract/prompt/staging union (`ContractBuilderTests`, `ProseFirstVerificationTests`, `EscalationIsNeverExcludedTests`,
`ActStagingTests`, `SceneFrameContentTests`, `DramaScenePromptBuilderTests`, `D142ActSituationTests`,
`FinishStagingInheritanceTests`) **261/261**; build 0 errors. No content/pack/DB change; no publish/restart or paid call.
Acceptance: rebuild/republish; retry step 27 (or a new session) selects `act.manual.mutual` and commits.
