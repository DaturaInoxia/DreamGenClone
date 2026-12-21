# Encounter Intent — implementation design

**Status:** design for review (2026-12-04). Implements the written policy, not a new one:

- `EncounterManager.cs:6` — *"The manager's intent is DATA, never a beat list… the goal, with whom, the outcome, the secrecy, by when, and the conditions that must hold — and the manager checks proposals against it… it vetoes only the hard conditions (cast exclusivity, the place's undress limit)."*
- `REASSESS-2026-12-03.md` §6 — *"Agent policies first… then the manager (encounter conditions, cast, the arc's intent, the encounter's end). The selector becomes the resolver. Acceptance is an intent-based probe, not a pinned sequence."* Decisions: urgency + one reaction per round; the wife's acceptance is her policy; the manager vetoes hard conditions only; goal weights are pack-authored; the manager's intent is a declarative goal + conditions + outcome, never a beat list.

**What this document is.** The implementation-level design for the six lines above: the data shapes, the derivation, the checks, the interfaces, the tests. It is not code and it does not re-open the policy.

---

## 0. Grounding — the goal the Drama engine exists for

`ARCHITECTURE-V2.md` §1: the legacy loop let *the prose model decide what happens over an omniscient shared transcript*, with extraction reading it back. The Drama engine changes that loop:

- **A-01** the engine decides load-bearing outcomes before generation (seeded checks over computed propensities);
- **A-02** the prose renders under a per-position beat contract, a verifier, a bounded repair, per-class deviation policy;
- **A-03** every character prompt is that character's view; public/covert/private channels; the reader transcript is omniscient and never fed raw to a character;
- **A-04** Layer 2 is a **deterministic storylet director** (authored situations: preconditions, roles, checks, effects);
- **A-05/A-06** one social-state model + CEL; the step journal is the source of truth;
- **A-38** arcs observe, they never steer — no stage/phase/cursor state; milestones are facts;
- **A-39** **characters drive selection** — every storylet names an initiator role (or World), eligibility = the initiator's intention, intention strength is the main salience term; every principal has agendas not about the transgression;
- **A-40** counters and thresholds are never causes;
- **A-41** escalation and intensity come from the situation — the pair's intimacy history, privacy, arousal, affect; an encounter can stop at any rung;
- **A-42** several endings — terminal basins;
- **A-43** contracts describe only the moment; arc-direction language is rejected by the validator;
- **A-44** prove it headless.

**Consequences for this design (non-negotiable):**

1. The manager never names beats and never stores a stage/phase/cursor (A-38, A-43). Its intent is **conditions + goal + outcome** — the *state* the encounter wants, not the route to it.
2. The **characters' intentions** propose the situations (A-39); the **seeded checks** decide (A-01); the **selector** resolves; the manager's conditions/end are the authority over *whether* a proposal serves the encounter.
3. The end is **recognized from facts**, not advanced by a counter (A-38, A-40, A-42).
4. Everything is journaled (A-06) and provable headless (A-44).

---

## 1. The manager's intent — the policy

### 1.1 The data

`EncounterIntent` (already in `EncounterManager.cs`; no new fields):

| field | meaning | source (derivation, §1.3) |
|---|---|---|
| `Goal` | what the encounter is for, in state terms | the live arc + the theme slot |
| `WithRole` | the role the encounter is with | the arc/theme (the other, the husband, the audience) |
| `Outcome` | the terminal state the encounter seeks | the arc's terminal basin (A-42) |
| `Secrecy` | what the world may see | the scenario's arrangement + the arc |
| `Urgency` | how soon it must land | the theme window's remaining beats / the scene budget |
| `Conditions` | the conditions that must hold | the place's privacy/the undress limit, the cast exclusivity, the alone/cover requirement |

`Goal`/`Outcome`/`Secrecy` are **state predicates** (the CEL vocabulary / the terminal basins), never storylet ids. This is the A-43 line.

### 1.2 The check

`EncounterManager.Check(proposal, intent, place, coLocated)` returns a **verdict**, not a selection:

- **the hard vetoes** (the only vetoes): `privacy` (the place's undress limit cannot hold the act's requirement) and `cast-exclusive` (the encounter's stage requires the pair alone and the co-located set breaks it);
- **the intent match** (journaled, never a veto): does the proposal's goal serve `Goal`; do its bindings include `WithRole`; does its storylet's outcome lead to `Outcome`; does its secrecy fit the place; is it within `Urgency`;
- **the unmet condition** (journaled): the condition the beat fails (the pair not alone, the place not private, the cast wrong).

The design's *"it cannot veto an agent's choice among legal actions"* is literal: a **mismatch is a note/weight**, the **two hard conditions are the veto**.

### 1.3 The derivation (B — runtime, no authored per-scenario content)

`EncounterIntentBuilder.Build(themeState, arcs, setup, sceneContext, place, coLocated, clockMinute, stepIndex)` — pure, deterministic, in `Domain/RolePlay/Drama/Director/`:

- reads the live theme slots (`ThemeIgnition.Read`), the committed arcs (`driftState.Arcs`), the open scene (kind/stage/step), the place (`undressLimit`), the presence (the roles/the co-located), the scenario's arrangement/premise, the clock;
- maps the **arc → the intent** through one finite table (the only authored mapping): `arc.affair` → *the encounter / the finish / concealed*; `arc.discovery` → *the discovery / the evidence / exposed*; `arc.sanctioned` → *the sanctioned / the join / shared*; a display-only theme → *the display / the landing / seen*;
- the mapping table is **state, not beats**: the outcomes are the terminal basins; nothing in the table names a storylet.

The builder is **the only place** the arc→intent mapping lives. It is tested with a fixture per arc, and the journal records the derived intent next to the verdict so a night shows *the intent the engine acted on*.

---

## 2. The roles — the manager's four jobs

### 2.1 The conditions

- **the place's privacy / undress limit** — the hard condition from the place data;
- **the cast** — the with-role present, the co-located set;
- **the alone** — the pair together, the third parties accounted for (the A-41's the pair's intimacy history/privacy);
- **the cover/secrecy** — the A-41's the cover, the scenario's arrangement.

The conditions are **state readings**, not beats. The manager reads them from the state (the facts/the place/the presence), never from the selection.

### 2.2 The cast

The cast is the roles the encounter requires (the wife/the other/the husband, or the audience for the display) — the **A-03** views decide who perceives what; the manager reads the co-located set, and the selector resolves the presence (the `Presence`/the `LocationMap`).

### 2.3 The arc's intent

The live arc's **recognized** intent — the terminal basin (A-42) and the milestones (A-38) — never a stage cursor. The manager reads the recognized arc from the committed facts (`the ThemeIgnition/the ArcInstance`/the `ArcRecognizer`), and the intent's `Outcome` is that basin. The arc does not steer; the intent's outcome describes the state the encounter is heading for.

### 2.4 The encounter's end

The end is **recognized from facts** (A-38/A-40):

- the finish: `finish` (the engine provenance) + the act family;
- the resolve: `finish-resolved` + the resolve beat;
- the return: `returned-composed`/the return beat;
- the terminal basin: the arc's recognizer over the facts.

The manager reads the end state and reports it (`RecognizedEnd`: the finish/resolve/return/terminal); it does **not** advance a counter.

**The finish is the encounter's satiety.** A committed `finish` closes the pair's scene whatever its act family - the scenario's authored satiety is a second trigger, not the only one. A finish that OPENS the scene in the same step keeps it open (S1b's finish-opens rule; the pair-scoped open/close count guard stays idempotent on a retry). Reason: session `c645aadc` step 9's finish was `act: grinding`, the Party satiety named only manual/oral, and the scene stayed open while every act was `ladder:closed-by-finish`.

**The return puts her back with him.** The return is a beat that brings the wife to the husband (`move_to('wife', 'husband')`): the beat's place resolves to his room, she is in the plan's `ArrivedAgentIds`, and the contract stages the arrival. `finishresolve.return` is the duality beat (her private thought naming what just happened over the ordinary surface with Ken); `brief.return-composed` and `publicfacade.composed-return` are the theme-gated variants and carry the same movement. The gate must not demand the co-location the movement creates.

### 2.5 The interface

- `EncounterManager.Check(...)` → `EncounterVerdict(Allowed, FailedCondition)` + the **intent match** + the **unmet condition** (the fields journaled);
- `EncounterIntentBuilder.Build(...)` → the intent;
- the orchestrator's `AgentDirectedSelection` builds the intent and passes it through the `AgentTurnInput`/the `SelectionRequest` (as the derived context, not as a selection).

---

## 3. The division — the selector becomes the resolver

### 3.1 The chain (who does what)

1. **Characters' intentions** (A-39) — the world/agents propose situations; the intention strength is the main salience;
2. **Agent policies** (the D-168) — each agent proposes its beat (the other man's pursuit, the wife's acceptance, the husband's agenda);
3. **Director** (`AgentDirector`) — the scheduler picks one reaction, journals the proposals;
4. **Manager** — the intent's conditions/the hard vetoes/the end; it says whether the beat serves the encounter and whether a hard condition is broken;
5. **Selector** — the **resolver**: the candidates/the place/the staging/the `PickedStoryletId`/the re-selection (the D-168's "the selector becomes the resolver");
6. **Engine checks** (A-01) — the seeded outcomes/the contract;
7. **Prose + verifier + repair** (A-02/A-03) — the render/the channels/the gate;
8. **Journal** (A-06) — the step's truth.

### 3.2 What the manager must not do

- it must not emit a storylet/beat list (A-38/A-43);
- it must not store a stage/cursor (A-38);
- it must not veto a legal action for not serving the intent (only the hard conditions veto) — the mismatch is a note/weight.

### 3.3 What the selector must do

- resolve the manager's conditions: the place/the staging/the candidate that serves the intent's `Goal`/`Conditions`;
- keep the intentions' salience (A-39) — the selector ranks, it does not author the story;
- honor the hard vetoes (the manager's) before the draw.

---

## 4. The requirement — "the pair alone in a private place"

### 4.1 The condition

The condition is a **state reading**:

- **together** — the pair's co-location (the `Presence`/the `LocationMap`);
- **private** — the place's `undressLimit` (the A-41), the cover, the privacy, the third parties' absence/awareness;
- **alone** — the co-located set = the pair (the husband accounted for by the place/cover/awareness).

### 4.2 The unmet condition

When the condition is unmet, the manager journals **the unmet condition** (e.g. `alone`/`private`). The engine then:

- the **characters' intentions** keep proposing the condition-serving beats (the wife's slip/cover, the other man's follow) — A-39;
- the **selector** resolves the destination/staging (the `brief.slip-away`'s `private-if-needed`/the `om.follow-her`'s `move_to`);
- once the condition is met, the act beats are legal; then the end (the finish/the resolve/the return).

This is **not** a beat list: the condition is the state; the beats are the intentions'/the policies' proposals.

### 4.3 The engine's existing material (to fix, not to invent)

- `brief.slip-away` — the engine-authored `private-if-needed` move (the plan resolves the private place + the arrival). **Currently gated on `theme-ignited: public-facade`** — the gate belongs on the facade variant, not the generic move. *(Landed 2026-12-07, pack `drama-core@1.9.45`: the generic move is `present(wife) and present(other) and not slipped-away`.)*
- `om.follow-her` — the `move_to('other','wife')`/the following. **It must target the wife's new place** (after the slip), not her current one.
- `wife.get-air` — the cover line ("fresh air"). **It has no move/cover effect today**; it must carry the cover (the A-41's cover), not the relocation.
- `publicfacade.slip-aside`/`under-cover`/`cover.pair.slip` — the facade variants/the cover.

The design's content changes: the generic slip-away ungated (or an authored twin for the affair/fling arcs), the get-air carrying the cover, the follow targeting the post-slip place.

---

## 5. Goal weights — pack-authored

### 5.1 What moves

The `AgentGoals`/the goal weights/the goal→candidate alignment currently in the code (`AgentPolicy`) become **content entries** (the pack): the A-39's the tendencies/goals per role/the scenario. The schema: the role/the goal/the weights/the tag biases. The loader reads them from the catalog; the policy reads the catalog's weights.

### 5.2 The rules

- **no fallback**: a missing goal/weight entry fails loudly (the `DRAMA-CFG-001`-class);
- the weights are the **operator-chosen biases** (the A-39's the tendencies), capped by the session's the `TendencyInfluenceCap`;
- the policy's the `Proposal` uses the pack's weights, the role's the goal, the dims.

---

## 6. Acceptance — the intent-based probe, not a pinned sequence

### 6.1 The probe (A-44 headless + the night)

- a fresh session from the current pack, no pinned catalog; the harness;
- the derived intent journaled (the goal/with/outcome/secrecy/urgency/conditions);
- the conditions: the pair alone in a private place (the slip-away/the follow/the destination);
- the act (the engine's contract + the verifier);
- the finish (`finish`, the engine provenance), the resolve (`finish-resolved`), the return (`returned-composed`);
- the terminal basin recognized (A-42).

**Pass:** the intent fields derived + journaled; the conditions met; the acts legal; the finish→resolve→return recognized; no `DRAMA-VER-001`; no prose-minted finish.

**Fail:** the first unmet invariant names itself (the condition/the cast/the intent/the end).

### 6.2 The assertions (the acceptance test)

- the intent's fields ≠ the defaults (derived from the live arc/theme);
- the `Check`'s the verdict/the unmet condition journaled;
- the `the pair alone in a private place` the condition met before the act;
- the end recognized from the facts (not a counter);
- the headless run (the A-44) + the real night (the A-02/the verifier).

---

## 7. Implementation order, files, tests

1. **The intent + the derivation** — `EncounterIntentBuilder` (new), the mapping table, the orchestrator's the wiring; tests: the arc → the intent per arc.
2. **The check** — `EncounterManager.Check` uses the fields; the hard vetoes; the journal; tests: the match/the veto/the unmet.
3. **The privacy/cast/cover conditions** — the condition read/the unmet; the content fixes (the slip-away/the get-air/the follow); the tests. The old universal `alone` condition was retired in Display Slice 1 (2026-12-15).
4. **The end** — the recognized end (the finish/the resolve/the return/the basin); the tests.
5. **The pack weights** — the content schema/the loader/the policy; the tests.
6. **The acceptance** — the headless + the night; the `the intent-based probe`.

**Files:** `Domain/RolePlay/Drama/Director/EncounterManager.cs`, a new `EncounterIntentBuilder.cs`, `AgentPolicy.cs`/`AgentGoals` (the pack read), `Web/.../DramaStepOrchestrator.cs` (the intent source), the content (`content/drama/...`), the tests (`AgentDirectorTests`, `AgentPolicyTests`, a new the intent/the acceptance).

**Not touched:** the selector's the resolver (except the condition-serving resolution), the prompt builders, the contract, the verifier.

## 8. Open decisions (operator)

1. **The mapping table** — the arc -> the goal/outcome/secrecy per arc. The finite table:
   `arc.affair` -> *the encounter / the finish / concealed*;
   `arc.discovery` -> *the discovery / the evidence / exposed*;
   `arc.sanctioned` -> *the sanctioned / the join / shared*;
   a display-only theme -> *the display / the landing / seen*.
   Confirm, amend, or add arcs.
2. **The "alone" predicate** — the exact reading of *the pair alone in a private place*: the co-located set = the pair, **and** the place's `undressLimit` holds the act's requirement, **and** the cover/secrecy is in force (A-41). Confirm whether the cover alone (with a third party present but covered) satisfies "alone", or whether the pair must physically be the only two.
3. **The pack goal entries** — the schema and the home of the goal weights (a new catalog kind vs a field on the role/scenario preset), and whether the weights are per role, per goal, or per storylet tag.

Everything else is decided by the written policy (`EncounterManager.cs:6`, `REASSESS-2026-12-03.md` S6) and the ARCHITECTURE-V2 invariants (A-01..A-06, A-38..A-44).

---

## 9. The arc flows - one spine, three entries

Every arc runs the same **segment spine** (ARC-MODEL-V2 S2, the `segment` layer). What differs is the **entry** and the
**frame** (knowledge/stance/tension), never the acts - the acts always come from the content library (ARC-MODEL-V2 S1:
an arc never invents a sex act).

```
entry (the situation: the slip / the display / the approach)
  -> act(s)            (the content library: act.*, drawn by A-41's rung and the segment's budget)
  -> finish            (finish.him / finish.her, the finishing move, the facial)
  -> resolve           (aftercare / cleanup / reclamation / composure)
  -> return / act normal (the facade, the composed return, the reclaim)
```

### 9.1 The entry, per arc

| arc | the entry | the frame |
|---|---|---|
| **Brief disappearance** (Under his nose / cheating; unaware, concealed) | the cover (`wife.get-air`, "going for fresh air") + the slip (`brief.slip-away`, `private-if-needed` -> the plan resolves the private place) + the other follows (`om.follow-her`/`om.opportunity`) | the husband stays at the party, unaware; the concealment is the tension ("getting away with it") |
| **Fling** (the one night; no concealment needed) | `fling.approach` -> `fling.first-time` (the approach, the first time) | no third party; the tension is the one night itself |
| **Exhibitionism** (the display inviting the act; show, audience) | the display acts (`display.*`, `act.show.him`) and the invitation (`om.pursue`; the wife's own initiation) | the audience (the husband/the room); the tension is "being seen" |

### 9.2 The acts - how they escalate

- The acts are the **content library** (`act.*`, the authored rows with roles/checks/effects/bodies).
- The escalation is the **per-pair causal partial order** (A-41): the pair's prior intimacy facts (the `intimacy-step` codes) define what can come next. An encounter may stop at any rung; the next starts from the pair's history; rungs can be skipped when the state supports it.
- The **rung** = f(storylet band, place privacy, arousal, the pair's intimacy history, affect), clamped by the timeframe's intensity window.
- The **segment budget** (ARC-MODEL-V2) bounds how many acts one encounter plays; the beat's brief says how many stages.
- What differs per arc is the **permission** (which acts are visible to whom, ARC-MODEL-V2 S3 `content permissions`) and the **frame** (who knows), not the acts.

### 9.3 The finish - who, the move, the facial

- **Who**: `finish.him` / `finish.her` - the storylet whose initiator is the finisher; the finish is planned (the plan's `FinishChoice`/the move), never prose-minted.
- **The move**: the finishing-move catalog (`FinishMoveSelector`: the location, the tier, the control, the facial type); the finish's must-include states the landing.
- **The facial**: the facial landing's type (the `FinishFacialTypes`), carried in the finish choice and the contract; the `finishresolve.facial.*` beats (the feed/the eat/the wipe/the show).
- The finish is **one per act family** (the finish system), and the finish-resolve beats are **place-matched** to the finish, never by role order.

### 9.4 The resolve, the cleanup, the reclaim, the act normal

- **The resolve** (ARC-MODEL-V2's `resolve` - aftercare / cleanup / reclamation / composure): the `finishresolve.*` beats (the body: `finishresolve.body.clean`/`.leave`; the pussy: `finishresolve.pussy.clean`/`.hold`/`.leak`; the facial: `finishresolve.facial.feed`/`.eat`/`.wipe`/`.show`), the `after.*` beats (`after.glad`/`after.justifies`/`after.regret`/`after.terms`), and `fling.aftermath`.
- **The cleanup**: the resolve beats that restore the body/the place (`finishresolve.body.clean`, `finishresolve.pussy.clean`).
- **The reclaim**: the frame's return - the wife's reclamation (`after.terms`, `publicfacade.pretends`), the husband's reclaim (`husband.*`) where the knowledge allows (the mutual/open states).
- **The act normal**: `publicfacade.composed-return` / `brief.return-composed` / `finishresolve.return` - the composed facade, the residue named, the party resumed. The **knowledge** decides the register: unaware (the wife composed, the husband oblivious), secret/mutual (the double performance), open (the acknowledged). The `theme.exhibitionism.after`/the `publicfacade.*` close the theme.

### 9.5 The manager's role in every arc

- The manager's `EncounterIntent` carries the **frame**: the goal (the arc's state), the with (the role), the outcome (the terminal basin), the secrecy (the knowledge), the urgency (the segment's window), the conditions (the alone/private/the cast).
- The entry/acts/finish/resolve/return are the **content library's beats**; the manager's the **conditions and the end** (the recognized state), never the beat list (A-38/A-43).
- The selector resolves the entry's place and the staging; the policies propose the beats; the engine checks decide; the verifier and the journal record.

### 9.6 What this needs (the gaps)

- **The entry**: `brief.slip-away` is gated on `theme-ignited: public-facade` - the generic rendezvous move must be ungated (or twinned for the affair/fling arcs) *(done 2026-12-07, pack 1.9.45)*; `wife.get-air` carries no cover effect; `om.follow-her` must target the wife's post-slip place.
- **The resolve/the aftermath**: the beats exist (`finishresolve.*`/`after.*`/`fling.aftermath`) but the **segment's resolve stage** is not part of the manager's end (it reads the finish, not the resolve/return).
- **The knowledge coupling**: ARC-MODEL-V2 S4's `mutual` state and the second-order belief are not representable yet.
- **The segment budget**: ARC-MODEL-V2 is proposed, not implemented - the segment's budget/entry/resolve are not in the engine.

## D-466 - post-encounter intent and the minimal per-actor next intents

The manager's `EncounterIntent` is still the situation intent: the post window uses `EncounterIntentBuilder.PostEncounter()` (`aftermath`), and the next encounter is rebuilt from the actual `SituationKnowledge`/`SituationStance` (not the old hardcoded Unaware). The per-actor B state is `ActorIntent` (`Role`, `ActorId`, `Goal`, `WithRole`, `Mode`, `Stance`, `Urgency`, `Basis`) with the coarse `ActorIntentKinds` vocabulary; `PostEncounterState.NextIntents` derives wife (compose; then seek/withdraw/socialize from the existing stats), husband (watch/hide; regular-life when unaware), other (away while Settling; pursue/direct post-crossing), and guests/world (regular-life ambient/activity). The four operator thoughts are examples/interpretations the model may write from the readings, not engine branches. This is deliberately minimal: the state is exposed on the B state and the next intent is rebuilt, but the intents are not yet a selection/agent-policy input. Open questions for the operator: exact goal/mode/stance vocabulary; curiosity/satisfaction/one-time-ness as data or model interpretation; how the intents feed the agent policy/selection; guests/world actor shape; physical presence vs phase rule for the other man; later configurations. No full intent/configuration model in this pass.

---

## D-467 (2026-12-19) - post-encounter handoff and the retired actor-intent projection

The D-466 `ActorIntent`/`NextIntents` projection is retired. `PostEncounterState` no longer carries `NextIntent`/`NextIntents`; after `got-away` the orchestrator uses the normal `EncounterIntentBuilder.Build(terms)` from the real knowledge/stance, not a stored next intent. The active post window still uses `EncounterIntentBuilder.PostEncounter()` (`aftermath`). D-443/D-446 now own the next approach/advance/act: either side can pursue via actor-authored content, the target's active state answers at the act's band, and the engine keeps trying under changed conditions. The husband's arrange/suggest/watch/join/stop are existing `stag`/`group`/`facilitate`/confront beats, served beside an available act by `EncounterPhasePolicy.Serves` and proposed by his policy; no new per-actor intent enum. The north star is unchanged: a refusal is a current verdict, not a permanent withdrawal; only a genuine boundary/limit/consent is a hard no.

---

## D-468 (2026-12-19) - full actor-owned ladder

D-443's ladder is complete under the actor-owned model. Every original base act and its three registers has an actor-authored other-man-initiated form; every wife-initiated base/register has an other counterpart; no wife-only act family remains. The male-action acts (breast, neck, hold, undress, bare-skin, male-action penetrative positions) are other-initiated under D-405; the wife initiates her own action acts. The D-467 target response applies to every ladder act/register in either direction. See D-443/D-446 and the D-468 decision.
