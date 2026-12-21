# Drama Engine refactor — master implementation plan

**Status:** PROPOSED — awaiting operator approval of the decision queue. No runtime implementation is authorised by this
file. Created 2026-12-21 from the code review and the operator's requirement that an encounter may hold one to N other
men, including several at the same time.

**Planning unit:** this is the **single master plan for the whole Drama Engine refactor**, not only the other-man work.
It covers the complete model and pipeline: actor/genesis state, encounter derivation, dynamic policy, binding,
legality, director/scheduler, frame, finish, rendering/verification/extraction, commit/replay, content/catalogs,
editors, and acceptance. Multi-other-man support is one core requirement thread throughout that whole refactor, not
a narrower companion plan or an `other2` workaround.

The plan deliberately preserves the working foundations — CEL, immutable state, seeded RNG, facts/journal/replay,
ActorView and channel scoping, genesis, content packs and the render/verify/extract/commit pipeline — while replacing
the conflated encounter/policy model and decomposing the committer. Phases are ordered so each has a targeted proof;
the completed engine is only accepted when a real operator session reaches the full intended encounter cycle.

### Scope index — this plan covers the whole thing

| Workstream | Where in this plan |
|---|---|
| Five-axis encounter model (Private/Public, Covered/Exposed, Company, Time, Origin) | §4, §6 Phase 1/3; companion `ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md` |
| Dynamic encounter policy, budget and finish (not hardcoded `DefaultSelector`) | §4.5, §6 Phase 3, decision queue §7 |
| 1–N other men, independent actors, pool-aware one-man content, simultaneous shared encounters | §4.1–4.7, §4.2A, §5, §6 Phases 1–5 |
| Multi-target advance, joining, consent and display response | §4.6, §6 Phase 4 |
| Director/scheduler, manager pick and one legality/routing path | §4.5, §6 Phase 4; related current-code findings in §3 |
| Participant-aware frame, scene identity, watcher/exposure, finish/resolve/return | §4.4/§4.7, §6 Phases 3–5 |
| StateCommitter decomposition and journal/replay-compatible commit pipeline | §4.7, §6 Phase 6; the tagged 2,003-line `StateCommitter.cs` |
| Content, catalogs, generated pack and guided editors | §5, §6 Phase 7 |
| D-514 belief evidence and actor-local knowledge/prompt behavior | §6 Phase 6 (belief pass), with D-500/D-514 references |
| Tests, migrations, old sessions, and real-night acceptance | §6 Phase 8, §8 |
| What is preserved, refined or replaced | §9 |
| Decisions still needed and the next action | §7 and §10 |

The multi-man requirement is therefore fully covered, but it is **one row in the master scope**, not the plan's whole
subject.

---

## 1. Authority and scope

Read with, in order:

1. [DRAMA-ENGINE-INTENT.md](DRAMA-ENGINE-INTENT.md) — the north star.
2. [DECISIONS.md](../../../DECISIONS.md) — the append-only operator rulings.
3. [ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md](ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md)
   — the five-axis setting/exposure/company/time/origin proposal.
4. [ENCOUNTER-ENGINE-REFERENCE.md](ENCOUNTER-ENGINE-REFERENCE.md) — the current lifecycle and change seams.
5. [SECOND-OTHER-MAN-DESIGN.md](SECOND-OTHER-MAN-DESIGN.md) — the M1/M2/M2b fork and the earlier two-man findings.
6. [D446-ADVANCE-RESPONSE-PLAN.md](D446-ADVANCE-RESPONSE-PLAN.md), [D443-ACT-AGENCY-AND-WILLINGNESS.md](D443-ACT-AGENCY-AND-WILLINGNESS.md)
   and [ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md](ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md).
7. [D500-PER-CHARACTER-MEMORY-HANDOFF.md](D500-PER-CHARACTER-MEMORY-HANDOFF.md) and
   [D514-BELIEF-EVIDENCE-PLAN.md](D514-BELIEF-EVIDENCE-PLAN.md) for actor-local knowledge/evidence.

Where older docs describe a mandatory ladder, use the newer D-462/D-518 rulings. The ladder codes are identity and
history until retired; they are not the choice/advancement model.

### The operator requirement

The engine supports **1–N other men**, with N allowed to reach at least 3 and a hard upper bound in single digits.
“Supports” means all three levels:

1. **Pool:** several other men can be cast, each with independent persona, state, knowledge, intentions, dyads,
   wardrobe, history and eligibility.
2. **One-man encounters:** the wife may encounter/display/pursue/act with any one of them. The current one-man content
   must not silently bind the first cast-order man; it binds the man the scene is about.
3. **Shared encounters:** after the required offer/response/acceptance, the encounter may contain 1, 2, 3 or more other
   men at the same time. A shared scene has one encounter identity, one policy, one budget and one finish lifecycle,
   but participant-scoped acts, consent, knowledge and contact facts. Men are never merged into one synthetic
   “other man.”

The upper limit is a scenario/config validation rule, not a repetition of code such as `other2`, `other3` or `other4`
in the engine. It must be authored, editable and validated. No other-man count is a hardcoded runtime default.

## 2. What the current code already proves

- `[code: DreamGenClone.Domain/RolePlay/Drama/DramaRoles.cs]` The other-man pool supports `other`, `other2`, `other3`,
  … and `PoolSlots(castCount)` is not capped at two.
- `[code: DreamGenClone.Domain/RolePlay/Drama/Director/RoleBinder.cs]` `other` is pool index 1, `other2` index 2 and
  so on, in scenario cast order. A missing Nth man makes that slot ineligible; two slots cannot bind the same man.
- `[code: tests/RolePlay/Drama/Content/MultiOtherMenCompleteTests.cs]` The Party test cast has two other men with
  independent character definitions, presets and dyads; two-man competition/rivalry and group-family test coverage
  exists.
- `[code: content/drama/Storylet/group.takes-two.md]` Existing content explicitly renders two other men with the wife,
  writes two `intimacy-step` facts (`group-2a`, `group-2b`) and adds attraction per dyad. The content therefore
  disproves the assumption that all content is pair-only.
- `[code: DreamGenClone.Domain/RolePlay/Drama/Director/SceneBoundary.cs]` `GroupFactType` and group scene opens exist;
  a group can open one encounter rather than one encounter per pair.
- `[code: DreamGenClone.Domain/RolePlay/Drama/Journal/GroupPass.cs]` `GroupPass` writes participants as dynamic args
  `a`, `b`, `c`, then further characters, rather than a hard two-person `other` fact.
- `[code: DreamGenClone.Domain/RolePlay/Drama/Journal/BeatBookkeeping.cs]` Some pair reads were made pool-aware via
  `DramaRoles.OtherBinding` so an `other2` beat does not silently use `other`.
- `[code: DreamGenClone.Infrastructure/RolePlay/Drama/Genesis/GenesisDraftBuilder.cs]` Cast-driven genesis can produce
  a preset/origin/click for each other man if the scenario declares his pairs.

## 3. Why the current implementation is not sufficient

### 3.1 The slot model is present; the encounter identity is still pair-shaped

- `[code: StoryletSelector.cs: SceneSelectionContext.For]` The scene context chooses one wife and one other man:
  open pair first, then co-located man, then ordinal id. `Encounter` and `OtherAgentId` carry only that pair.
- `[code: SceneBudget/SceneSelectionContext]` Budget, finish, display response, compromise and accepted advance are
  keyed to the selected woman/man pair. A shared encounter has one frame, not multiple independently budgeted pair
  scenes.
- `[code: EncounterFrame.cs]` `EncounterFrame` has `SituationKind`, `PolicyId`, one budget, one finish flag and route
  fields. It has no participant set, no per-participant role, no per-participant consent, no shared-contact set.
- `[code: SceneBoundary.PairSceneState/PairState]` Pair identity is useful for dyads, but the top-level encounter must be
  neither an arbitrary pair nor a global singleton.

### 3.2 The single-man content binds the first man, not the man with her

- `[code: RoleBinder.cs]` `other` is always the first scenario other-man, `other2` always the second. There is no
  dynamic crew/encounter binding.
- `[code: content/drama/Storylet/display.*]` The display family (and most acts/finishes/`om.*`) binds `other` only;
  the second-man document proves it cannot currently display for `other2` because no downstream act/finish path
  follows.
- `[code: SECOND-OTHER-MAN-DESIGN.md §2]` Competition is still structurally “one suitor + one rival”:
  `compete.courted` and `compete.chooses` only resolve on `other`.
- `[code: RoleBinder]` One-man families are not allowed to be pool-aware next to a second man, so “she goes with
  whichever man” remains a design proposal (M2), not shipped behavior.

### 3.3 Shared scenes exist, but only as rigid three-person shapes

- `[code: content/drama/Storylet/group.*]` `group.*` binds `wife`, `other`, `other2`, and often `husband`; it writes
  multiple intimate acts and a `group-act` fact. These are useful fixtures for the new participant model.
- `[code: GroupPass.cs]` A valid group scene requires at least three co-located participants and writes args in
  positional order. That is too weak for N participants, explicit participant role, consent and actor identity, but it
  is a useful migration input.
- `[code: SceneBoundary.cs]` Group opening says “primary pair plus remaining participants” rather than a participant
  set. That gives one shared identity but still privileges the first pair.
- `[code: Storylet payloads]` Group content is authored in a way that cannot scale by hand to 1–9 simultaneous men;
  positional `other`, `other2`, … content would multiply combinatorially.

### 3.4 Consent and response assume one target

- `[code: AcceptedAdvanceGate.cs]` Accepted advance is one wife/other pair read. It is not defined for “other men
  discuss/agree/join” or “the wife accepts A now, B may join, C must be asked.”
- `[code: AdvanceResponse.cs]` Target role is `wife` or `other`, one target id, one verdict. A participant-specific
  response is required for every joining actor; one man's yes must never consent for another.
- `[code: DisplayResponseState]` Display response debt is pair-scoped. Display to multiple men needs distinct
  per-viewer answers and obligations.

### 3.5 We must not hard-code another arbitrary ceiling

- `[code: DramaRoles]` The slot names are open-ended, but the domain readers often use singular `OtherBinding`,
  first-other, `other2`, fixed group args or “the man.”
- I am proposing a single configured maximum N (operator requirement: single-digit; a sensible range is 1–9) checked
  when a scenario/session is validated. Casting more than the configured maximum fails explicitly with the cast ids;
  no truncation and no “first N” fallback.

## 4. Target model — participant sets, not a chain of extra “other2”s

### 4.1 Encounter participants

Replace the wire-level “the pair” with a set:

```text
EncounterParticipants
  WifeAgentId
  Husband: Participant | KnownWatcher | HiddenObserver | Absent | Unknown
  OtherMen: [OtherParticipant]
  Others: [ThirdParticipant]

OtherParticipant
  AgentId
  Slot                                 // only an authoring/binding hint: other, other2, ...
  Presence                             // present, believed-present, hidden, absent
  Participation                       // participant, known-watcher, hidden-observer, invited, declined, departed
  Initiator | Target                  // per beat/encounter role
  AdvanceState                        // not-offered, offered, accepted, compromised, deferred, refused
  DisplayResponses                     // per viewer
  JoinedAtStep | LeftAtStep
  Consent / current willingness       // per actor and per act
  JoinPath                            // spontaneous, invited, accepted, witnessed-known, arranged
  ActHistory / knowledge / dyad state // references, never a copy of state
```

The state remains the source of truth: these fields are **derived from committed facts** or persisted as explicit
enounter-frame members. They are not a mutable dictionary changed outside the journal.

Rules:

- `WifeAgentId` is not inferred from `other` or cast order.
- Husband-participant and hidden-watcher are different participation states.
- Every man has his own target-state response to an advance or joining action.
- No contact fact can name an unbound/unconsenting man by position alone; facts must name the participant set or
  an explicit actor relation.
- A character’s private/hidden state never leaks into another’s ActorView merely because both are in the encounter.

### 4.2 Two kinds of multi-man encounter

The design must distinguish:

1. **Concurrent separate encounters.** The wife is with A, then B; or A and B are in different places/arenas. They may
   share a night, but not the same encounter frame or finish lifecycle.
2. **Shared encounter.** A, B, … are in the same scene and can act with the wife in one encounter, sequentially or
   simultaneously. This is the operator's “1, 2, 3 at the same time” requirement. A shared scene could finish with
   one man, multiple men, or a group-specific finish policy while remaining one encounter.

The old M1/M2 distinction (rival vs peers) becomes a **content/source decision**, not an engine limit. Competition
may choose one man, but the new engine must also permit shared scenes.

### 4.2A Worked example — Public + Covered (facade) with two other men

This is the operator's concrete question. The answer is **yes**, and it is not a special-case "second man" family.

- The participants are the wife, man A, man B, and any authored husband/audience relation. The audience can see the
  people, but the contact must be inside the room's cover reading. Cover is evaluated for each physical contact and
  each visible outsider, not just once for the encounter. If the cover cannot hide the selected act, the act is not
  legal there; the existing route/cover/reposition mechanisms apply. The act must not silently become Exposed.
- The one-man storylets are semantic participant bindings: `wife + one eligible other man` binds Becky to Dean or
  Sam according to the current encounter, state and consent. They are not copied as `act.touch.dean`,
  `act.touch.sam` or `act.touch.other2`, and they do not automatically use cast order.
- A second man joins through an authored join/invite/advance/response path. His acceptance is his own; a first man's
  consent is not his. A multi-person storylet declares cardinality/semantic roles (for example `wife + exactly two
  other men`, `man-a`, `man-b`, optional husband/audience) and the binder fills `man-a = Dean`, `man-b = Sam` at
  runtime. The same storylet can therefore serve either two-man arrangement without a storylet per combination.
- There is one shared encounter identity, frame, policy and budget for the three people. A one-man act inside the
  shared scene remains in that encounter. A separate act elsewhere by another man is a different encounter with its
  own frame. The men's acts, consent, state, dyads and finish facts remain participant-scoped even though the
  encounter identity is shared.

**The ordinary storylet is a template over participants; joining/leaving is authored; the binder supplies concrete
agent identities. The answer is neither "one storylet per man" nor "one storylet per N/combination" nor "one synthetic
other that merges men."**

### 4.3 Binding: dynamic pool selection

Keep the slot vocabulary only as authoring-side prototypes. Introduce a pure `EncounterBinder`:

- Input: the current encounter participants, presence/visibility, role eligibility, state and the storylet's
  declared participant requirements.
- Output: zero or more complete participant bindings for this beat.
- A one-other storylet can bind any eligible man **of the current encounter**, not an arbitrary cast-order man.
- A storylet requiring N other men produces an explicit set; the binder never clones one agent or fills a missing slot
  with another.
- A shared encounter candidate must bind the same current encounter/frame. A new man cannot “join” by appearing in
  a beat without an explicit joining advance/response fact.
- The ordinary one-man content and `om.*`/display/acts/finishes are pool-aware. The second man is not a rival-only
  detail.

No-undermine rule: this replaces the current deterministic “one man = cast slot N” assumption for pooled content.
The old behavior can remain only in a clearly versioned migrated-content compatibility adapter during the refactor;
it cannot be a hidden runtime fallback after migration. Tests must prove the old behavior was not load-bearing.

### 4.4 Encounter frame must be participant-aware

Replace the current frame's implicit pair with:

```text
EncounterFrame
  FrameId / EncounterId / SceneNumber
  Participants (required)
  Setting / Exposure / Company / TimeWindow / Origins
  PolicyId / PolicyVersion
  ActBudget / ActsLanded / FinishPolicy
  CurrentLocation / Route policy
  Join/Leave events (append-only)
  Consent/response snapshot per participant
  MaterialChangeSequence
```

- One shared encounter has one frame and one budget because the operator asked for a shared encounter flow.
- Per-participant act records remain separate where useful (`intimacy-step`, `act-in-progress`, consent/response).
- The frame may be succeeded on a material change (setting/exposure/company/time) without changing identity.
- Multiple separate encounters remain possible concurrently and have independent frames and budgets.

### 4.5 Policy and budget with multiple men

`EncounterPolicy` resolves from the complete axes, not from the `other` count. It includes:

- allowed participant count range (minimum/maximum other men, husband participation, known watchers);
- participant role rules (who may initiate/join/be present);
- allowed act families with participant semantic roles (wife, other-man, all-other-men, husband, etc.);
- whether contact can be per-participant, simultaneous, sequential, or group-only;
- finish policy: one man, any one man, one chosen man, multiple men, group-specific; who decides;
- budget unit (recommendation: one landed intimate action beat per step, not one per man unless explicitly authored);
- per-participant consent and current willingness requirements;
- route requirements for the whole participant set, not only wife/first other.

The budget answer must distinguish a “multi-man action” from multiple acts in one beat:

- **Recommended unit:** one **landed intimate-act step** spends one budget unit, regardless of how many participants
  the authored act binds. A separate multi-act beat can declare its own budget cost if content needs it.
- This avoids inflating cost by participant count and preserves an authored budget for the shared encounter.
- Landed state still records each participant action/fact separately.

### 4.6 Advance, consent and display with N men

- An advance is from initiator to one or more **named targets**; each target has its own response.
- Joining a shared scene is an advance (or an authored invitation/accept path) with its own target response. It is not
  inferred from salience, presence, or another man's acceptance.
- Display may have multiple viewers; each may respond, but a display response never becomes blanket consent for
  physical contact. Each subsequent contact requires its own accepted advance/current response.
- “The pair has accepted” is retired as a general predicate. Replace with:

```text
AdvanceMatrix.HasAccepted(initiator, target, action/beat)
Participant.MayProceed(target, action)
```

- A pending/refused/deferred participant cannot be silently bypassed; eligibility must explain which participant
  blocked it and whether a route/join path exists.

### 4.7 Scene identity and finish lifecycle

- `scene-open` must carry a stable participant set or an encounter id, not just `a`, `b`, `c` positional fields.
- A one-man act inside a shared encounter does not open a second scene.
- Separation/closure is participant-aware: one man leaving may or may not end the encounter depending on remaining
  participants and policy; all leaving, an authored terminal event, or the policy's end condition closes it.
- Finish is a shared encounter lifecycle even for a per-man finish move: record who finished, with whom, where, and
  whether the encounter's finish policy is now satisfied. Resolve/return/post-encounter derive from the participant set.

## 5. Content strategy — avoid the combinatorial explosion

Do not create `display.other2`, `act.other3`, etc. as the final model. Do not duplicate the full act library per man.

Use authored semantic roles/participant selectors instead:

```text
This beat requires: wife + one other man.
Eligible other man: any participant with advance: accepted, current state accepts.

This beat: wife + two other men.
Participant roles: man-a (initiator), man-b (joining).
Both must be accepted; their ids and state are bound at selection.

This group act: wife + N current participants (N from policy).
Clauses name each participant by id/role, never "the other men" as one body.
```

Role positions such as `a`, `b`, `c` may remain an authored **presentation order** but not identity. Every fact,
clause, consent check, hidden observer rule and extracted actor must reference the bound agent ids.

The existing `group.*` and `compete.*` content are migration inputs, not templates to copy N times. New multi-man
content needs only:

- participant cardinality/roles;
- per-participant consent/state predicates;
- distinct per-man mechanics and contract clauses;
- explicit contact/no-contact rules between participants;
- shared/per-participant finish options.

## 6. Required implementation phases

### Phase 0 — decision, baseline and design registration

**Type:** design/governance, no runtime code.

- Operator resolves the decision queue below.
- Record the refactor as a new backlog id (next free, no renumbering); record implementation proposals/options in
  `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` DECISION QUEUE/RULING LOG where cast parity/variety overlaps.
- Mark old four-kind `ActSituation` and pair-only encounter docs as historical/superseded. Do not rewrite history.
- Create a clean commit/branch baseline from the current dirty tree before coding; `StateCommitter.cs` and several
  encounter files already carry uncommitted changes.
- Inventory every behavior default in Drama code and classify as config, invariant, fixture-only or infrastructure.
- Define exact migrations for `scene-open`, `encounter-frame`, `group-scene`, `act-in-progress`, `finish`,
  `advance-answered`, `display-answered`, and extraction fact args. Old journals must either replay unchanged or be
  explicitly supported by a named version policy — never silently rebound.

### Phase 1 — participant domain model and validation

**No selection behavior change yet.**

- Add domain records for `EncounterParticipantSet`, `OtherManParticipant`, `ParticipationKind`, `JoinPath`,
  per-participant advance state and frame membership.
- Add `maxOtherMen` to persisted scenario/session configuration with UI editor, validation, provenance and seed.
  The operator's configured single-digit upper bound is required; there is no code default.
- Validate scenario cast count and unique agent ids; no implicit truncation. Fail `DRAMA-CFG-002` with ids/count.
- Make `DramaRoles` an authoring helper over pool state, not the encounter source of truth.
- Add pure derivations from current facts for participant state. Keep facts as strings/decimals (`Fact`/`FactArgs`).
- Tests: 1/2/3/9 configured men; missing pair data; duplicate ids; over-limit fail; pool slots unbound.

### Phase 2 — dynamic encounter binding

- Implement `EncounterBinder` and system-scoped `StoryletParticipantRequirement` payloads:
  - cardinality (`one`, `at-least`, `exact`, `all-current`);
  - participation requirements;
  - per-participant eligibility/advance requirements;
  - same-encounter binding.
- Migrate display/`om.*`/acts/finish/competition to pool-aware binding so any eligible man can be the one-man
  encounter counterpart.
- Preserve group/competition content through explicit multi-participant bindings.
- Remove first-man dependence from selected encounter identity. Multiple concurrent encounters use their own bindings.
- Tests: one-man content with multiple cast; Sam-only scene; two-man display target; competition can choose either
  man; no silent first-man fallback; one-man night unchanged.

### Phase 3 — participant-aware frame and dynamic policy

- Implement five-axis derivation plus participant set (the ACT-SITUATION design) and replace `ActSituationKind` as
  the policy key.
- Implement dynamic `EncounterPolicyResolver` over authored catalog rules/CEL; remove `DefaultSelector` as the runtime
  decision path. Scenario-selected policies remain explicit authored config, not fallback.
- Frame carries participants, policy, budget, finish policy, route set, material-change sequence and consent snapshot.
- Freeze policy at open; append successor frames on material Setting/Exposure/Company/Time/participant changes.
  Preserve landed act history.
- Budget counts landed intimate-act **steps** for the shared encounter, with optional authored per-act cost. Do not
  multiply by men.
- Tests must pin every §5.5 situation plus simultaneous 2/3-man policy, joining/leaving, one shared budget, and no
  per-man duplicate budget.

### Phase 4 — unified advance, consent and legality

- Replace `AcceptedAdvanceGate` pair semantics with participant-scoped `AdvanceMatrix`:
  `HasAccepted(initiator, target, action)` and target-state response per joining actor.
- Display responses become per-viewer obligations; none is blanket consent.
- Build one pure `EncounterLegalityEvaluator` used by selector, agent director and orchestrator:
  authored preconditions → boundaries/limits → participant advance/consent → setting/exposure/company → route
  requirements → phase/intent → utility.
- Route candidates are selected before the manager pick; remove post-selection act replacement in
  `ResolveExposureSelection`.
- A participant's missing consent must yield a named route/join candidate or a genuine boundary stop, never silent
  substitution of another man.
- Tests cover each existing consumer family: display, immediate contact, formal advance, group join, route, finish.

### Phase 5 — shared encounter lifecycle and finish

- Replace group “primary pair + extras” with participant-scoped scene identity.
- One shared encounter can have 1–N other men. Joining/leaving updates the participant set through journaled facts;
  it does not fork a second encounter or reset the frame.
- Finish policy supports single, chosen, sequential, simultaneous/group finishes and resolve/return/post-encounter
  for the participant set. One man's finish does not settle another's unless policy says so.
- Watcher, exposure, scene brief and contract builders consume the participant set and only the intended viewer's
  permitted knowledge.
- Existing group.* content is adapted to the new participant contract and keeps distinct actor ids.
- Tests: one shared frame/budget through join; two-man simultaneous act; one leaves; one finishes; policy completes;
  no second scene; replay agrees.

### Phase 6 — StateCommitter decomposition

- Extract the 2,003-line `StateCommitter` into deterministic passes without changing the journal truth:
  `EffectComposer`, `ExtractionClaimGate`, `PresenceIntegrityPass`, `PerceptionAndBeliefPass`, `KnowledgePass`,
  `SceneLifecyclePass`, `PostEncounterPass`, `ProjectionPass`, `StateComposer`.
- Commit consumes authoritative plan values (advance, consent, rung, policy, frame, route, participants); it stops
  inferring outcomes from unrelated effect strings.
- Replace positional `CommitInput` with a versioned `CommitContext`.
- Preserve existing stage order and journal compatibility where required; add equivalence tests before moving each
  pass. Do not rewrite the model in one commit.
- D-514 belief evidence lands in `PerceptionAndBeliefPass` with actor-scoped evidence only.

### Phase 7 — content, editors and migration

- Add participant cardinality/participant requirement to guided storylet editors with pickers, validation and
  previews. No raw-id-only authoring.
- Migrate group/competition content to named participant sets with per-man state/consent formulas.
- Add only content required for the approved acceptance scenarios. Do not multiply the act library by man slot.
- Regenerate content pack through the authoritative path; never hand-edit generated output.
- Ensure scenario create/edit supports 1–N other-man cast and pairs/dyads with wife, husband and each other man.

### Phase 8 — operator-path acceptance

Targeted tests only; never the full suite. Harness only with explicit approval, one run. The final proof is a new
operator session.

Required acceptance matrix:

1. One other man behaves as before.
2. Two other men are independent; display/acts follow the man with her, not cast order.
3. A **Public+Covered/facade** scene with the wife and two other men: cover is checked per contact and visible
   outsider, a failing act is routed/changed rather than silently exposed, and the two men are never merged.
4. A one-man scene can transition to a two-man scene through explicit invitation/consent, one shared frame/budget.
5. The same two-man scene can play a group act through one semantic multi-participant storylet bound to the two real
   agents (not per-man copies), then finish/resolve/return.
6. Three other men in one shared encounter, with all distinct actor state/consent/clauses and no silent identity
   substitution.
6. Public vs hidden observers and per-character belief leakage stay correct for every participant.
7. Persona divergence: changing man B changes B’s acts/consent/prose without changing man A’s identity; adding a man
   opens group/competition opportunities.
8. Replay of the accepted sessions is deterministic and state hashes match.
9. Over-limit cast fails `DRAMA-CFG-002` by name; no truncation.
10. Authored social/compact scenes with multiple men that are not sexual still work.

## 7. Decisions the operator must make

These are DESIGN GAPS. The implemented plan must not choose them silently.

1. **Maximum N.** Is 9 the required single-digit ceiling, and does the authored max apply per scenario or globally?
   Recommendation: required scenario setting with global validation, explicit value, no default.
2. **One budget per shared encounter?** Recommendation: yes, one encounter budget, with a `budgetCost` per act
   (default authored, not code) for rare multi-act beats; per-man budget is only a future authored policy variant.
3. **Finish policy.** May one man’s finish complete the shared encounter, does it close only his participation, or
   must the finish policy decide? Recommendation: policy-controlled; the normal NTR goal remains the man’s finish,
   while group policy may require multiple/participants.
4. **Joining.** Is every additional man a separate advance/response, or can an accepted group proposition bind all
   named participants at once? Recommendation: one advance may name a participant set, but every target must answer;
   no blanket consent.
5. **Pair vs group identity.** The plan recommends one shared participant frame plus per-participant state/dyads.
   Confirm this over separate simultaneous pair frames. Shared frame is required for simultaneous men in one room.
6. **Content scope.** Does the first implementation support only pair-plus-one (3 men) or full N? Recommendation:
   engine N from the first data model, current content validates 1/2/3 and old group content is migrated; new group
   content is authored by N semantics thereafter.
7. **Existing sessions.** Are old sessions read-only/replay-only after the migration, or do they need a migration?
   Recommendation: replay-only for old pair/group shapes, explicit schema version, no silent rebinding.
8. **Old slot semantics.** Keep `other`, `other2` as stable authored slot names only (recommended), or remove them
   from content. The runtime should stop using cast order as the encounter-binding key.
9. **No-contact rules.** Should the current prohibition against men touching each other remain content-level and
   per-scene, or become a hard participant boundary? Recommendation: content-authored per act/participant, not a
   global assumption.

## 8. Evidence and verification strategy

- One change, one proof. Every phase lists exact direct consumers and one failing-without-the-change test per
  consumer family.
- Targeted tests only (`dotnet test DreamGenClone.Tests --filter ...` on changed classes/namespaces). Never the full
  suite unless explicitly requested and approved.
- Report pre-existing reds separately; do not claim a fix without named test/journal evidence.
- Harness is opt-in and exactly one session when approved. A real operator session on a rebuilt, reseeded app is the
  acceptance.
- Required evidence tags for every claim: `[code]`, `[journal]`, or `[inference]`.

## 9. What to reuse/refine/replace

**Reuse:** CEL, state snapshots, append-only facts, journal/replay, deterministic random streams, ActorView and
channel scoping, genesis, content/catalog pipeline, verifier, semantic group content, current group/competition tests.

**Refine:** role binder → dynamic encounter binder; frame → participant-aware frame; scene boundary → participant
identity; advance/display response → per-participant matrix; director intent → axis/participant derived.

**Replace:** four-kind `ActSituation` policy key, `DefaultSelector` selection, pair-only scene/budget/finish,
single `OtherAgentId`, `FirstOtherAgentId` decision paths, post-selection exposure substitution, outcome inference
inside `StateCommitter`.

`StateCommitter.cs` is not to be deleted. Its deterministic composition is the foundation; its broad special-case
outcome logic is the refactor target.

## 10. Immediate next action

Resolve the nine decisions in §7. Then write the derivation/policy/participant tables into the five-axis design and
append the operator rulings to `DECISIONS.md`; only then request a separate explicit **go** for phase 1 code.