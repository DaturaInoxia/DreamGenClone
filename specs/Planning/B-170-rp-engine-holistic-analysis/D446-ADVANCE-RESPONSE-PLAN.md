# D-446 - Advance / response / optional plan

**Status: stages 2-5 IMPLEMENTED 2026-12-18 (D-446); D-467 (2026-12-19) fixed F1/F2 and added band/higher-act and act target responses; the remaining full act-content/agency and rendered-response/headless items are recorded at the end.** The design record below is kept; the implementation record is §16. `AdvanceResponse` (engine-side, pure, target-state verdict), the `advance-answered` fact, the compromise ceiling, the plan-needed route reservation, the mirrored wife pre-advance content, the engine-authored propositions and the inspect "Advance response" section are in source/content/tests. Pack `drama-core@1.9.148` (903 entries). No publish, restart or new session: the operator's new session is the acceptance.
**Earlier status (kept as history):** DRAFT design plan - operator discussion 2026-12-18. The standalone gate slice is implemented (D-447); the full response/defer/compromise model was still draft.
**Purpose: a single document to refine and analyse the model and its implementation status.**
**Implemented in D-447 (2026-12-18):** the universal A+B gate and its `PreEncounterGate`/`opening:no-*` failures are gone; `AcceptedAdvanceGate` is live. It accepts established pairs, same-step engine formal ask/yes pairs in either direction, `displayed` + `display-answered how:'taken'`, and band-1 immediate touch/kiss acts. The plan is no longer a gate input. The full target-response, compromise/defer, and content-symmetry work in this plan was open at D-447 and is implemented in §16.

This plan replaces the universal A+B offer/acceptance/plan gate with a symmetric, path-aware model. It does not remove the formal ask path; it stops a single path from being the gate for every encounter.

---

## 1. Operator intent (verbatim)

The operator's design direction, preserved here so the document is not re-read through a narrower implementation:

> "offer -> acceptance -> plan -> act. this takes out the concept of spontaneity, what if they just happen to find themselves alone in the hottub, he has to sill offer? but on the other hand offer does not have to mean 'Hey do you wanna?' it could just be a touch or kiss, she either accepts by kissing back or letting him touch or rejects by walking away"

> "like i was trying to model her display or flash is her Offer"

> "Ok but what if we do also want the tradition or formal ask 'hey you wanna?', 'Yes I do', 'Ok meet me downstairs in 5 minutes'"

> "advance (offer) -> response (accept / refuse / compromise or defer) -> optional plan -> act - to be cleare depending on the wife state she can be the one doing the advance any of the types not just display, also wife should have the same pre-advance options like flirt"

The key rulings embedded in that discussion:

1. Spontaneity must be possible: no verbal "do you want to?" is required when the offer is a touch, kiss, or display.
2. A formal ask is still a valid path: ask -> explicit yes -> optional plan ("meet downstairs in 5") -> act.
3. **Either partner in the wife-other pair can make the advance.** The advance type is not role-locked to one gender; the wife can choose touch, kiss, verbal ask, display, etc.
4. **The wife gets the same pre-advance options** (flirt and the other lead-in forms), not only displays.
5. The target's state decides the response; the initiator's state decides whether to advance.
6. The response can be **accept, refuse, compromise, or defer**.
7. A **plan is optional**; it is logistics, not a universal stage.
8. A plan or a "yes" to meet is not blanket consent; the act still checks current willingness.
9. The thread classifier is not consent and must not be used as the acceptance test.
10. A is not sacred: pre-advance priority may be soft, not hard act-ineligibility.

---

## 2. Terms

| Term | Meaning in this plan |
|---|---|
| **Pre-advance** | A lead-in that signals interest but does not yet offer a specific act: flirt, seek attention, read-the-room, lead/follow, invite, approach. Available to both roles. |
| **Advance** | The offer itself: a display/flash, a verbal ask/proposition, a touch, a kiss, or another authored offer type. It may be verbal or nonverbal. |
| **Response** | The target's answer, driven by the target's state: **accept**, **refuse**, **compromise**, or **defer**. |
| **Plan** | Optional logistics that makes a not-immediate or not-private act possible: "meet me downstairs in 5", a scheduled meeting, or a private relocation. It is not consent. |
| **Act** | The encounter act. If the place and state permit it, it can open the encounter. Its willingness is current, not inherited from an earlier yes. |
| **Initiator** | The wife or other man making the pre-advance or advance; chosen by that person's state. |
| **Target** | The wife or other man who responds; their state decides accept/refuse/compromise/defer. |
| **Formal path** | Ask/proposition -> explicit acceptance -> optional plan -> act. One path, not the universal path. |
| **Implicit path** | Display/touch/kiss -> answer/response -> act, with a plan only if needed. |

---

## 3. The model

```
pre-advance (optional)
        |
        v
     advance  (offer: verbal / display / touch / kiss / other)
        |
        v
     response (target state)
   /      |        \        \
accept  refuse   compromise  defer
  |        |        |          |
  |        |        |          +--> optional plan / appointment
  |        |        |          |
  |        |        +--> lower/different act (counter-advance)
  |        |                   |
  |        +--> no encounter (later re-advance remains possible)
  |
  +--> immediate act, or optional plan if deferred/private
                  |
                  v
                 act
```

The encounter opens on the **accepted advance/act**, not on a universal set of three facts. A plan is generated only when the accepted outcome is not immediate/here.

### 3.1 The offer is not always verbal

- **Touch** is an advance. Letting the touch stay, or touching back, is acceptance.
- **Kiss** is an advance. Kissing back, leaning in, or letting it continue is acceptance.
- **Display/flash** is an advance. The other man's answer and the wife's reaction decide whether it becomes contact.
- **Verbal ask/proposition** is an advance. "Yes" is acceptance; "meet me in 5" is an optional plan.
- **Pre-advance flirts** can lead to any of the above; they are not themselves an encounter act.

### 3.2 Response outcomes

- **Accept** - the target reciprocates or allows the offered contact. If the place/state supports it, the act can happen now.
- **Refuse** - the target pulls away, turns, leaves, or says no. No encounter opens; the manager continues (a later re-advance may still be possible if state changes).
- **Compromise** - the target accepts a different/lower act instead of the one offered. The counter-act is the act to select; no higher act is rendered and then negotiated down in prose.
- **Defer** - not now/not here. A defer may include a plan ("downstairs in 5") or may be a soft not-now with no commitment. A defer is not a refusal by definition.

### 3.3 Plans

- A plan is required only when the accepted act is **not immediate** or the place cannot host it.
- A plan can be a **time/place commitment** ("meet downstairs in 5") or a **route to privacy** (the existing relocation path).
- A plan never substitutes for the act's current willingness check.
- If the response is accept and the place hosts the act, there is no plan.
- If the response is defer, a plan may be created; a defer without a plan leaves the encounter unopened.
- If a plan is accepted and the time arrives, the act still happens only if the target's state accepts at that moment.

---

## 4. Role symmetry and menus

### 4.1 Both sides can initiate

The initiator is not fixed by role. The wife may make any advance type from her state; the other man may do the same. The existing "all acts wife-initiated" and "all acts other-man-initiated" assumptions are both outside this model. This plan concerns the **wife-other pair**; the husband's witness/own agenda is separate unless a later decision extends it.

- If the wife advances, the **other man's** state decides accept/refuse/compromise/defer.
- If the other man advances, the **wife's** state decides.
- A display is one form of her advance, not her only available form.
- The other man's response is not assumed to be an automatic yes.

### 4.2 Same pre-advance options

The wife should have the same pre-advance menu as the other man, including the flirt/approach/lead-in family. The exact list is an open content decision, but it must be an audit and parity question, not a role assumption.

Current code/content has a much larger other-man pre-advance menu (`om.flirt`, `om.leading-question`, `om.proposition`, `om.pursue`, `om.pursue.patient`, `om.opportunity`, `om.read-the-room`, `om.follow-her`, `om.touch`). The wife has displays and the newer `wife.flirt`, `wife.proposition`, `wife.follow-him`, and `wife.lead`, but not the same breadth. [code]

### 4.3 Advance types are not gender-locked

The model does not assume "other man pursues, wife displays". The wife can initiate touch, kiss, verbal ask, display, or another authored advance; the other man can initiate the same kinds where the type is role-neutral. Whether display is authored for both of them is an open decision.

### 4.4 Relative versus mirrored encoding is open

D-443 leaves agency encoding unresolved: **initiator-relative** content versus **mirrored content**. This plan requires the behavioural symmetry, not a specific encoding. Options:

- **Mirrored:** wife and other-man copies of each pre-advance/advance, with role-specific wording; easiest content-first path, more duplication.
- **Relative:** one family reads the initiator/target; fewer copies, larger engine/content change and a contract rewrite.

Implementation must not silently decide this in a content slice. Record the choice before authoring.

---

## 5. Paths and examples

### 5.1 Spontaneous display path (already partly authored)

1. Wife displays/flashes (advance; `displayed` written).
2. Other man answers: takes it or refuses (`display-answered`).
3. Wife's reaction check decides acceptance, refusal, or compromise.
4. If accepted and the place supports contact, the act can open the encounter; no plan.

The current content has `displayed` (her offer), `display-answered` (his answer, `taken`/`refused`), and `om.touch` (`reaction` check on the wife; lands writes `intimacy-step 1f` and `display-answered taken`; falls-flat writes `advance-refused` and ends). [code]

Current gap: only `om.touch` writes `display-answered`; other answer types (a kiss, a verbal acceptance, another approach) do not. The display can sit unanswered when its one answer beat is ineligible. [code/journal]

### 5.2 Immediate touch/kiss path

1. One partner makes the physical advance.
2. The target's response check accepts, refuses, compromises, or defers.
3. If accepted and the place supports it, the act opens now; no plan.

This requires the opening act to be allowed to act as its own offer. A hard gate that forbids acts until a verbal ask is withdrawn.

### 5.3 Spontaneous hot-tub case

They find themselves alone in the hot tub. No one has to say "hey, do you wanna?" The first touch/kiss is the offer; a kiss back or letting the touch stay is acceptance; the act opens there. If the other pulls away, no encounter. If the act would require something the place cannot host, the route/plan handles that.

### 5.4 Formal ask path

1. A asks: "You wanna?" (advance; formal).
2. B responds: "Yes" (accept), "No" (refuse), "Only a handjob" (compromise), or "Not now" (defer).
3. If B says "meet me downstairs in 5", that is a plan (optional but present because the act is deferred).
4. At the meeting, the act still requires B's current response; the earlier yes is not a blanket consent.
5. If they are already alone and the place fits, the formal yes may lead directly to the act with no plan.

### 5.5 Refuse / compromise / defer examples

- **Refuse:** she pulls her hand back and steps away. The encounter does not open.
- **Compromise:** she says "not that - my hand", and the hand act is the selected act; the negotiation is before rendering.
- **Defer:** "not here, later"; no encounter now. If she names a place/time, a plan exists; otherwise no scheduled plan.
- **Defer with plan:** "downstairs in five"; appointment; act at the plan time if still willing.
- **Wife initiates:** she flirts, then touches or asks him; his state can accept/refuse/compromise/defer. His disposition must not be an automatic accept.

---

## 6. What A and B were, and what this plan does with them

### 6.1 Historical A+B implementation (removed in D-447)

Before D-447, A+B was one gate. `PreEncounterGate` was called from `StoryletSelector.OpeningGate`; it required an opening act/finish for the pair to have:

- offer: `asked`;
- acceptance: `desire-spoken`;
- plan: `slipped-away` or `secret-meeting`;
- exemptions: `crossed` or `lovers-before`.

The gate's refusal reasons are `opening:no-offer`, `opening:no-acceptance`, `opening:no-plan`. [code]

- **A** was "pre-scene priority": because the gate makes ladder/finish acts ineligible, pre-encounter beats outrank acts while it is unmet. The stop rule is gate satisfaction.
- **B** was the three-fact opening gate itself.

### 6.2 Why it fails the operator's model

- The offer/acceptance facts are **verbal, other-man-initiated path facts**; they do not recognise the wife's display as the offer.
- The plan fact is **universal**, so an immediate hot-tub or facade encounter cannot open without a plan.
- The `asked` fact can be prose-extracted; session `df4bfa94` step 5 accepted `"Are you happy?"` as `asked`, so the gate accepted a leading question as an offer. [journal]
- In session `9cc8eeaa`, after the thread fix made the wife's pre beats visible, `asked` + `desire-spoken` were Engine facts at step 9, but the plan route `brief.slip-away` was eligible and **never proposed**; the gate then correctly held the acts on `opening:no-plan`. [journal]
- The hard gate makes a **spontaneous act impossible** even when the act itself is the offer.

### 6.3 D-447 implementation (landed 2026-12-18)

- **The universal A+B gate is removed.** `PreEncounterGate` is deleted; the old `opening:no-offer` / `opening:no-acceptance` / `opening:no-plan` failures no longer exist. The new failure is `opening:no-accepted-advance`. [code]
- **The formal path remains** as one branch. A same-step, engine-authored `asked` + `desire-spoken` pair passes in either direction; the proposition's check is on the target role, so its landed pair is the target's yes. A prose-extracted `asked` and a `desire-spoken` from a different step do not pass. [code]
- **Display acceptance** is `displayed` + engine `display-answered how:'taken'`; a refused answer does not pass. [code]
- **Touch/kiss acceptance** is currently approximated by the band-1 immediate act itself (kiss, neck, hold, clothed touch, clothed grind). No pre-act target-response fact exists yet; the act's authored state/contract gates stand for the response until the D-446 response-check slice. [code]
- **A's hard priority is gone.** Pre-advance priority is not enforced as act-ineligibility; band-1 acts can open directly and the higher acts use the accepted-advance gate. Pre-advance weighting/parity remains open. [code]
- **Plan is no longer a gate input.** The deferred case is owned by `secret-meeting`/`EncounterPhase.Deferred`; the place case is owned by the exposure route. A plan alone does not satisfy the gate. [code]
- **Prose `asked` is fixed for this gate**: it must be Engine-authored. [code]

The full response-check, compromise/defer, pre-advance parity, and target-response-fact work is still open (see §9-§11).

---

## 7. Current implementation facts and gaps

### 7.1 Display model already exists

- `displayed` - a visual display the wife makes for the other man; `what`, `deniability`, `aim`; Private channel; never extracted. [content]
- `display-response` - the **husband's** perception/response to a display, separate from the other man's answer. [content]
- `display-answered` - the **other man's** answer to a display: `taken` or `refused`; currently written by `om.touch`. [content]
- `om.touch` - other man's hand under cover; precondition includes `count(displayed) > count(display-answered)` and the husband's attentiveness; check `reaction` subject wife; lands writes `intimacy-step 1f` and `display-answered taken`; falls-flat writes `advance-refused` and `display-answered refused`. [content]

### 7.2 Formal facts and the role/fact ambiguity

- `asked` and `desire-spoken` are the current formal-path pair facts.
- `om.proposition` has a check subject of **wife** and, on `lands`, writes `asked {a: other, b: wife}` and `desire-spoken {a: wife, b: other}`. That is the other-man-offer / wife-acceptance path. [code/content]
- `wife.proposition` has a check subject of **other** and, on `lands`, writes `asked {a: wife, b: other}` and `desire-spoken {a: wife, b: other}`. The check is on the other man, but the only persisted "acceptance-like" fact is still `desire-spoken` with `a: wife`; there is no target-side `response` fact for his answer. [code/content]
- The pair facts alone do not name a target-side answer. The former A+B gate read any pair `asked` + `desire-spoken` and could be satisfied by the wife's own formal proposition plus her own desire. [code]
- D-447 changes the gate reading: it requires both facts to be **Engine-authored at the same step**, and both proposition storylets put their landed pair at the same step. That landed pair is the current evidence of the target check's yes in both directions. A desire-spoken from a different step no longer counts. [code]
- The general `asked` fact can be prose-extracted; D-447 rejects Prose provenance for this gate. [code]
- `slipped-away` / `secret-meeting` remain plan inputs, but D-447 no longer makes them gate inputs.
- A true target-specific response/acceptance fact (and the full response mechanics) is still open; the current landed-pair equivalence is a bridge, not the final data model (see §9.5-9.6).

### 7.3 Thread classifier

- `SceneThread.TagRules` classifies by tags; `content:flirt` now maps to Escalation before the Social attention rule. [code]
- At session `9cc8eeaa`, the thread report shows wife pre beats continuing the live Escalation thread; they are no longer eliminated. [journal]
- The thread is a **continuity/coherence** layer: it weights (continue 3x, resolve 2x, world 0.35x) and can exclude mismatched candidates. It is **not** consent, acceptance, or an offer fact.
- The plan must keep thread and consent separate. Whether the thread should exclude or only weight is a separate open design question, not part of the advance/response decision.

### 7.4 Manager, round, and priority

- `AgentDirector` runs `ServingAct` first (a serving ladder/finish act) and then `TurnScheduler`; `AgentPolicy` produces one proposal per agent.
- `TurnScheduler` removes round-acted agents before comparing utility; when every proposer has acted, the round resets and the highest proposal plays. [code]
- `AgentPolicy` is role-shaped (wife own-pleasure, other pursue-sex). A symmetric advance model needs both roles to have access to pre-advance/advance choices; the current menu is not symmetric.
- D-447 removes the hard gate, so band-1 acts can be offers and can outrank pre beats; higher acts still need an accepted advance. The soft-priority/manager rule and the per-role advance menu remain open.

### 7.5 Plan and route

- `brief.slip-away` is the route to a brief/private scene; it is a plan/route candidate, not the encounter act itself.
- In `9cc8eeaa`, `brief.slip-away` was eligible but never in any proposal at steps 0-19; `AgentPolicy` chose `act.gaze` (0.70) or `display.*` (0.705-0.982) over the route's 0.60, and the other man proposed at 0.85. [journal]
- `om.touch` was ineligible on its own preconditions at the display steps; e.g. step 4 husband attentiveness 87.67 against the authored ceiling 45. [journal/code]
- Therefore a conditional plan needs an explicit decision about **who proposes it and how it is prioritized when it is required**. The mere fact that a plan is eligible is not enough (the route-never-proposed defect).
- D-447 removes the plan from the opening gate, so this does not block the immediate/formal path. The deferred-plan priority/selection problem remains for the deferred case.

### 7.6 Other unrelated issues observed (not this plan's scope)

- Act budget 2 vs SceneBrief pacing 8 at the opening beat: the writer prompt can say 8 while the frame allows 2. [journal/code]
- D-444 thread classifier inspect view and D-445 round decision view are display-only; they did not change behaviour.

---

## 8. Proposed architecture and implementation status

This section is **proposal**, except where explicitly marked **landed in D-447**.

### 8.1 Accepted-advance predicate (partially landed in D-447)

Recognise an encounter-opening advance from either path:

- **formal**: an engine-authored inquiry/proposition has been accepted by the target - **landed**: same-step Engine `asked` + `desire-spoken`, either direction, with the proposition's target check landing;
- **display**: a `displayed` offer has been answered (`display-answered taken`) and the target's reaction accepts - **landed** for `taken`;
- **touch/kiss**: the first physical advance's target response check accepts - **not yet**: D-447 uses the band-1 act itself as an interim equivalent; no target-response fact exists;
- **other authored advance**: its check/outcome explicitly accepts - still open.

No universal `asked` or `desire-spoken` requirement. The encounter can open on the accepted advance itself. D-447 landed this predicate with the band-1 equivalence; the target-response-check version remains open.

### 8.2 Response checks

- Add or normalize a **target response check** for both directions:
  - wife-initiated: other man's state decides accept/refuse/compromise/defer;
  - other-man-initiated: wife's state decides.
- Response outcomes must be engine-authored; never accept a prose-extracted `asked` as an offer.
- A refusal branch writes a refusal (and no `intimacy-step`/`scene-open`); a compromise branch selects the counter-act; a defer branch may create an appointment/plan.
- The act's current willingness is checked at the act; a plan/yes does not bypass it.

### 8.3 Optional plan (gate removal landed; deferred/place ownership existing)

- Generate a plan only when the accepted outcome is not immediate/here or the place cannot host the act.
- D-447 removed the plan from the opening gate. The existing owners remain: `secret-meeting`/`EncounterPhase.Deferred` for the deferred case, and the exposure route for a place that cannot host the act.
- If the plan becomes due, serve the appointment/route; at that point the act checks current willingness.
- If the response is defer without a plan, no encounter opens.
- Plan-needed **selection/priority** when a plan is required (the route-never-proposed problem) remains open.

### 8.4 Priority rules (hard removal landed; soft rules open)

- Remove hard A/B act-ineligibility. **Landed in D-447.**
- Pre-advance can be weighted; acts can still be the offer. Band-1 acts are immediate; higher acts use the accepted-advance gate. The soft pre-advance weighting is still open.
- A **plan-needed priority** is required when a plan is required: otherwise the route can be eligible but never proposed (the 9cc8 defect). The priority must be path-aware, not a universal fact gate. Still open.
- The round scheduler remains; plan priority must specify how it interacts with `RoundActed` and the per-agent one-proposal rule.

### 8.5 Manager / policy

- Give both roles access to the pre-advance/advance menu. Options: mirror content now (D-443 relative encoding still open), or make the policy/goal mapping role-neutral.
- The manager chooses proposals; the response is the target's check outcome. The act's acceptance is not a lower layer silently overriding the manager's pick; it is the authored outcome of the advance.
- `ServingAct`/utility priority must be reviewed: if acts always outrank pre-advance, the wife's flirts will be offered but not played. Decide how much pre-advance preference remains.

### 8.6 Inspect

- Show the advance path: initiator, advance type, target, response outcome, and optional plan.
- Show whether the act's action is immediate, deferred pending a plan, or refused.
- Keep the D-444 thread report and D-445 round decision; neither is a consent path.
- Do not let the final pinned eligibility report hide the path; the journal must record the path decision.

---

## 9. Open decisions after D-447

These questions remain for the model beyond the landed standalone gate. Each is deliberately separate.

### 9.1 The central question

**Does the encounter open on an accepted advance directly, with a plan only when needed?**
or
**Should a universal accepted-offer + (conditional) plan gate still be required?**

**Resolved for the standalone gate by D-447:** the universal gate is removed; the encounter can open on the accepted advance; a plan is not a gate input. The target-response/compromise/defer part of the model remains open.

### 9.2 Path-aware gate vs no gate

- **Path-aware gate**: accepted formal offer, display answer, or touch/kiss check opens; requires no plan if immediate. **D-447 landed a version of this for formal/display/band-1 acts.**
- **No gate**: acts are governed only by their own state/response checks and place rules. Still a possible future simplification for the full response model.
- **Keep A+B unchanged**: rejected by the operator's design intent; this would preserve the current deadlock and kill spontaneous offers.

### 9.3 Encoding

- Mirrored content (wife vs other-man copies) vs initiator-relative content.
- This is D-443's unresolved relative-vs-mirrored question; do not silently choose.

### 9.4 Advance type catalogue

Which are pre-advance, which are advance, and which role may use which:

- pre-advance: flirt, lead, follow, read-the-room, invite, seek attention, other;
- advance: verbal ask/proposition, display/flash, touch, kiss, other;
- is display available to both, or authored for the wife?
- are there other advance types (e.g. a written note, a gesture, a direct invitation)?

**D-447 interim position:** band-1 acts (kiss, neck, hold, clothed touch, clothed grind) are immediate accepted advances; formal and display paths are accepted; pre-advance parity is not yet implemented.

### 9.5 Response mechanics

- What active-state formula decides accept / refuse / compromise / defer?
- Is it a check with outcome branches, a precondition, a propensity draw, or a mix?
- How does the target's state differ by role?
- How does a compromise become an act selection (lower/different) without prose negotiation?
- How is a refusal represented so it is not a "failed page"?
- What is the exact difference between defer and refuse?
- Does defer without a plan create any fact/phase?

**Status after D-447:** none of the full response-check mechanics is implemented. Band-1's state gates are the interim willingness test; formal/display checks are the current acceptance signals. Target-response, compromise, and defer remain open.

### 9.6 Formal inquiry

- Which storylets/facts form the formal path? `om.proposition` and `wife.proposition`; `asked`/`desire-spoken`; or new canonical `offer`/`acceptance` facts?
- How does the other man accept/refuse/compromise/defer a wife-initiated formal ask? This path is currently not symmetric.
- Provenance: engine-only offer facts; no prose extraction for `asked`/acceptance.

**D-447 interim position:** both proposition storylets use the same-step Engine `asked` + `desire-spoken` landed pair, in either direction. Prose `asked` is rejected; a desire-spoken from a different step is not acceptance. A target-specific response/refusal/compromise/defer fact is still open.

### 9.7 Plans

- What counts as a plan (appointment, route, both)?
- When is it required? (defer, private-only, time-jump, place cannot host)
- Who proposes/owns it? The initiator, the target, or the manager's route planner?
- How is it prioritized when required (so 9cc8 does not repeat)?
- Expiry, cancellation, a later refusal, and re-negotiation.
- How does a plan interact with `EncounterFrame`/act budget? (It should affect timing/route, not silently reset budget.)

**D-447 interim position:** a plan is no longer a gate input; the old universal plan requirement and `opening:no-plan` failure are gone. Deferred ownership remains `secret-meeting`/`EncounterPhase.Deferred`; place ownership remains the exposure route. Plan-needed selection/priority is still open.

### 9.8 Manager/round

- How does a formal/deferred plan interact with `RoundActed`, `TurnScheduler`, and the one-proposal-per-agent policy?
- Should pre-advance get a soft preference after acts stop being gated?
- Should plan-needed priority reserve the beat for the plan producer?
- How are target-response choices accounted in the journal and inspect?

### 9.9 Thread

- Should the thread only weight (no exclusion) in this new model?
- If it excludes, can an advance be hidden before the manager? The current thread is not consent; decide its authority separately.

### 9.10 Scope

- This plan covers pre-encounter/encounter offer and response semantics.
- It does not cover: the 2/3-act frame budgets, exposure contract, writer pacing-budget mismatch, or a full phase/rung refactor.
- D-443 graded willingness and the act's active-stat checks remain dependencies.

---

## 10. Staged delivery and current status

Do not implement the remaining stages in one pass. D-447 completed a standalone Stage 1 slice; the rest is open.

### Stage 0 - Freeze this model

- Operator resolves §9.1-9.3 and the advance catalogue (§9.4).
- Inventory all current pre-advance/advance content and facts (no behaviour).
- Document the existing formal and display paths with real storylet ids.

### Stage 1 - Stop the universal gate from being the model (partially landed in D-447)

- Decide replacement: path-aware accepted-advance gate. **D-447: path-aware accepted-advance gate.**
- Do not remove `PreEncounterGate` before a replacement exists. **Done: `PreEncounterGate` was deleted in the same change as `AcceptedAdvanceGate`.**
- Preserve the formal path as a branch. **Done: same-step Engine formal pair, both directions.**
- Fix engine-authorship for formal offer facts. **Done for the gate: Engine provenance required.**
- Tests: formal ask/accept; display accepted; immediate touch accepted; refusal; no universal plan when place fits. **AcceptedAdvanceGateTests 12/12; band-1 has no target-response check yet.**
- **Remaining:** full target-response/compromise/defer mechanics, pre-advance parity, plan-needed selection/priority.

### Stage 2 - Symmetric pre-advance menu (LANDED in D-446, §16; other-man touch/kiss acts remain D-443)

- Audit and mirror (or relative-encode) the wife's pre-advance options.
- Make the other man's response to her advances evaluable.
- Ensure both roles can initiate any role-neutral advance type.

### Stage 3 - Response mechanics (LANDED in D-446, §16; band-1 rendered response and higher-act graded willingness remain open)

- Add target response checks (accept/refuse/compromise/defer).
- Compromise selects the lower/different act.
- Defer with/without plan.
- Ensure a plan/yes does not bypass the act's current check.

### Stage 4 - Conditional plan/priority (LANDED in D-446, §16)

- Add the conditional plan/route and the plan-needed priority.
- Verify the plan route is proposed and selected when required.
- Ensure immediate encounters require no plan.

### Stage 5 - Inspect and acceptance (inspect LANDED in D-446; new-session acceptance still owed)

- Show the advance/response/plan path in inspect.
- Run a new session acceptance; not only unit tests.

---

## 11. Test and acceptance plan

**D-447 landed test evidence:** `AcceptedAdvanceGateTests` 12/12. Affected union 159 passed / 6 pre-existing failures (four SceneThread fixture reds, one AgentPolicy fixture red, one retired privacy-veto AgentDirector red). No publish and no new session; the running app is not yet the acceptance.

### 11.1 Unit/content tests

- Formal ask -> explicit yes -> no plan when already alone -> act.
- Formal ask -> explicit yes -> "meet in 5" plan -> no act until the meeting -> act then, if still willing.
- Formal ask -> refuse -> no encounter.
- Formal ask -> defer -> optional plan/no plan.
- Formal ask by the wife -> the other man's state accepts/refuses/compromises/defers.
- Display -> other man's answer -> wife's reaction -> accept/refuse.
- Display -> no answer -> no encounter; display/answer lifecycle.
- Touch/kiss -> target accepts/refuses/compromises.
- Compromise selects the lower act; the higher act is not rendered first.
- Plan/yes does not skip the later act's current willingness check.
- No `asked` accepted from prose; no universal `desire-spoken` requirement for the display/touch path.
- Immediate private place -> no plan requirement.
- Place cannot host -> plan/route; accepted act does not play unsafe.
- Wife's pre-advance/advance menu is present; other-man's response is not always accept.
- Manager/round: plan-needed priority when a plan is required; no deadlock; round-acted behavior shown.
- Thread report: an advance is not excluded by a harmless live thread; thread is not consent.

### 11.2 Integration / real content

- Real pack storylet payloads for display, om.touch, proposition, formal facts.
- Orchestrator with real selection/check/commit: no scene-open without accepted advance; accepted advance opens; refusal writes no act.
- Formal plan appointment and route.
- New session after implementation; both implicit and formal paths (separate sessions if needed).

### 11.3 Acceptance criteria

A new session must demonstrate:

1. A spontaneous advance (touch/kiss/display) can open an encounter without a verbal ask and without a universal plan, when place/state permit.
2. A formal ask can still run: ask, response, optional plan, act; it is not mandatory for other paths.
3. Either the wife or the other man can initiate, and the target's state can refuse/compromise/defer.
4. The wife's pre-advance/advance menu is not display-only.
5. A plan is only required for deferred/private logistics; a yes/plan does not bypass later willingness.
6. No prose-extracted `asked` is treated as an offer.
7. Existing thread inspect/round inspect still show the decision; thread is not used as consent.

---

## 12. Risks and anti-patterns

- **Early-act regression:** removing the hard gate can make acts open immediately, as in earlier sessions. Decide the soft preference/response checks before removal.
- **Two pipelines:** keeping `asked`/`desire-spoken` and adding a separate advance path creates drift and asymmetric behavior. Map or unify them deliberately.
- **False offer:** generic `asked` from prose (e.g. "Are you happy?") must never satisfy the formal path. [journal]
- **Plan deadlock:** the route can be eligible but not proposed (9cc8). A plan requirement without a priority/deadlock rule is not enough. [journal]
- **Role lock:** wife as display-only or other man as pursue-only violates operator intent. [code/intent]
- **Automatic other-man acceptance:** wife's advances need his state response; do not assume yes.
- **Consent flattening:** a formal plan/yes or a display is not blanket consent. Every act still checks current willingness.
- **Plan conflated with consent:** meetings/route are logistics; not permission.
- **Thread as consent:** thread is continuity; do not use it as the acceptance predicate.
- **Content duplication:** mirrored content can drift; relative encoding is not decided. Do not settle it in a content slice.
- **Manager pick law:** make sure a response check is an authored outcome/branch, not a lower layer silently rejecting the manager's pick.
- **Gate regression:** the universal `PreEncounterGate` was removed in D-447 with `AcceptedAdvanceGate` and its tests in the same change. Future response-check work must keep the accepted paths explicit and must not reintroduce a single universal fact gate.

---

## 13. Out of scope / separate items

- Act budget policy values and the writer's opening SceneBrief using 8 while the frame uses 2.
- The current thread classifier as a coherence layer and its inspect report.
- The round scheduler and its inspect display.
- The full rung/phase refactor, cuddle/cleanup, dialogue variation, and other D-437/D-439/D-442 work.
- Migration/converter code and pack regeneration.
- Any decision about the exact number of acts in a frame.

These may interact with the plan but are not part of the offer/response/plan design.

---

## 14. References and evidence

- `DRAMA-ENGINE-INTENT.md` - manager is law; only boundaries/limits/consent are hard no; gates are routes; display is for the other man.
- `DECISIONS.md` - D-443 (agency, graded willingness, pre-encounter), D-444 (thread inspect), D-445 (round inspect), D-447 (standalone accepted-advance gate), D-262/display-answered content, D-379 of frame/budget.
- `D443-ACT-AGENCY-AND-WILLINGNESS.md` - graded willingness and open agency encoding.
- `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` - frame/budget; not this plan.
- `content/drama/FactType/displayed.md`, `display-answered.md`, `display-response.md`.
- `content/drama/Storylet/om.touch.md` - display answer and wife reaction check.
- `content/drama/Storylet/display*.md` - wife display offer group.
- `AcceptedAdvanceGate` (D-447) / `StoryletSelector.OpeningGate` / `SceneThread` / `AgentDirector` / `TurnScheduler` - current implementation. `PreEncounterGate` is historical (deleted in D-447).
- Session evidence:
  - `1fc8eec5` - new wife beats eligible but not proposed; kiss opened.
  - `df4bfa94` - false prose `asked`; plan route selected once; thread exclusion hid wife beats until the mapping fix; two-act frame.
  - `9cc8eeaa` - thread fix; wife pre beats offered; fair `asked`+`desire-spoken`; no plan; route never proposed; no scene.
- Notes: `artifacts/analysis/df4bfa94-beat-by-beat-notes.md`, `artifacts/analysis/9cc8eeaa-beat-by-beat-notes.md`.

---

## 15. Next action

1. D-447 is source-only; rebuild/restart and run a new session to see the accepted-advance gate. Acceptance is a new session, not a unit test alone.
2. Continue with the open decisions in §9, especially:
   - §9.4/§9.5: pre-advance menu parity and target-response checks (accept/refuse/compromise/defer);
   - §9.6: a true target-side formal response fact (the same-step landed pair is the current bridge);
   - §9.7: plan-needed selection/priority for the deferred/private case, now that the plan is no longer a gate input.
3. Record each ruling in `DECISIONS.md` (append-only) and update this plan.
4. Do not reintroduce a universal fact gate while implementing those stages.

**D-447 landed the standalone accepted-advance gate; the remaining response/defer/compromise and content-symmetry work is still open.**

---

## 16. Implementation record - D-446 stages 2-5 (2026-12-18)

**Operator rulings on the §9 decisions.** Engine-side response resolver (not a multi-outcome check); willingness = the existing proposition/touch blend plus the role terms (wife: receptivity/marriage satisfaction/attention; other man: pursuit/trust/stakes), bands accept >= 0.55 / compromise >= 0.35 / defer >= 0.20 / else refuse; the engine selects/plays the compromise counter-act (no prose negotiation of the higher act); mirrored wife/other content with display wife-side; the target's defer writes an appointment (`secret-meeting` with `atMinute`) and the plan route is reserved when needed; stages 2-5 delivered incrementally. For an act at a higher band the three verdict floors shift by 0.15 per band above 1 (`AdvanceResponse.BandStep`) so a low-willingness target refuses/defers the higher act before it can be rendered and leaves the lower act as the counter.

**Stage 2 - symmetric pre-advance menu.** `wife.leading-question`, `wife.pursue.patient`, `wife.opportunity` and `wife.read-the-room` mirror the other-man pre-advance options; all carry `content:flirt` (Escalation thread), wife initiator, no ladder/intimacy-step. The existing `wife.flirt`/`wife.proposition`/`wife.follow-him`/`wife.lead` and the wife-side displays complete the menu. Display remains wife-side (operator); the other man's advances are the verbal/approach family and `om.touch`. Other-man-initiated touch/kiss *acts* remain the D-443 act-agency dependency.

**Stage 3 - response mechanics.** New `AdvanceResponse` (Domain/Director): `Willingness` reads the target's own state; `VerdictForScore` returns accept/refuse/compromise/defer; `Resolve` produces `AdvanceResponseDecision` with effects and contract clauses. `advance-answered {a, b, kind, beat, verdict, score}` is the new FactType (engine-only; a prose-extracted `asked` is not an offer to `AcceptedAdvanceGate`). Formal accepts write `desire-spoken`; display accepts/refusals write `display-answered taken/refused`; formal refusals write `advance-refused` with the D-299 `agenda:pursue:approach` marker; defer writes `secret-meeting` at clock+60; compromise writes the verdict only. The decision is plan data (`StepPlan.AdvanceResponse`), the contract clauses reach the initiator/target positions, and the orchestrator resolves once after selection with the retry re-committing the plan's effects. `AcceptedAdvanceGate` treats the latest engine verdict as authoritative: accept/compromise pass, refuse/defer fail, and a later refusal overrides an older formal pair. A spontaneous band-1 immediate offer is checked against the target's state and fails with `opening:response-<verdict>`; its response is the gate check rather than a separate rendered response beat. Higher acts keep their authored state gates as the current-willingness check (D-443 dependency).

**Stage 4 - conditional plan / priority.** The plan is not a gate input (D-447). `StoryletSelector.ApplyAdvanceCompromiseCeiling` withholds the highest eligible act band while the latest answer is a pending compromise and no act has landed since, so the lower counter-act is the one selected; an accept does not withhold it. `ApplyPlanNeededReservation` runs after the ordinary passes: when the pair are in the pre-scene with an accepted advance, no real act is eligible and a proposeable relocation route exists, the route is reserved (salience >= 1) and every other candidate is excluded as `plan:needed`. An eligible act leaves the route unforced. This closes the 9cc8eeaa route-never-proposed shape without reintroducing a fact gate.

**Stage 5 - inspect and content.** `DirectorPanelViewBuilder` projects `DirectorAdvanceResponseView` (initiator, kind, target, verdict, willingness, appointment) from the plan; `DirectorPanel` renders an "Advance response" section with accept/compromise/defer/refuse path text; the D-444 thread and D-445 round sections remain. `om.proposition`/`wife.proposition` now carry `advance:formal`, no checks and only the `asked` offer effect; the answer is the engine's. Pack `drama-core@1.9.148` (903 entries, hash `55012623...`); `drama-seed --check` 903.

**Evidence.** `AdvanceResponseTests` 12/12; `AdvancePlanTests` 4/4; `AcceptedAdvanceGateTests` 12/12; `PreEncounterContentTests` 26/26; `PackValidityTests` 9/9; the inspector view-builder test and panel-wiring assertion; D-446 targeted union 66/66. Wider affected union 67 passed / 16 pre-existing reds (13 orchestrator `char.becky speechProfile` fixture `DRAMA-SEED-001`; 2 stale selector pin/band reds; 1 pre-existing AgentPolicy/AgentDirector red). The content-count integrity families (`AgendaPropensityDerivationTests`, `ConsequenceWiringTests`) were already red on stale counts before this pass and remain separate. No publish, no restart, no new session.

**Still open / not in this pass.** A rendered refusal/compromise beat for a band-1 touch/kiss offer (today the gate excludes it); per-act graded willingness on higher acts and other-man-initiated touch/kiss acts (D-443); defer-without-plan is not separately emitted (the engine's defer schedules the +60 appointment; a soft not-now is the refusal/rebuff path); the headless simulator path was not extended; one new session must demonstrate the implicit and formal paths (acceptance criteria §11.3). The thread remains a continuity layer, not consent.

---

## 17. Night validation — session `673b3591-eca3-4c27-a75a-dfec500f4817` (head 6, pack 1.9.148)

**Result: partial validation.** The session (Running, head 6, pinned `drama-core@1.9.148` with `advance-answered`, `wife.leading-question`, `wife.proposition` v2, `om.proposition` v7) played a display → other man's answer → pre-advance flirt → wife's kiss opening the encounter; the full beat notes and evidence are `artifacts/analysis/673b3591-beat-by-beat-notes.md`. Full tags are in the notes; this is the design-record summary.

**Validated.** Step 3 `display.kneel` carries the D-446 plan `advanceResponse` (kind display, wife→other, `accept`, willingness 0.9148255) and commits Engine `advance-answered`, `display-answered taken`, `displayed` and the witness `display-response`; the gate treats that accepted advance as the opening acceptance. The wife's pre-advance menu is pinned and eligible at steps 3–5 (wife.flirt/lead/leading-question/pursue.patient/read-the-room/proposition). The other man's pre-advance `om.flirt` played at step 4 after the wife's round was consumed. The inspect page renders the "Advance response" section (step 6 shows "no advance"); the round and thread reports are intact; no prose `asked` was treated as an offer. Formal propositions were eligible but never selected.

**Night findings (open, not fixed in the validation pass).**
1. **F1 — D-446 display accept clause contradicts the display's must-not.** Step 3's pair contracts contain the response clause "The other man takes the display: his answer is visible on the page (a look back, a word, a step closer), and the display lands." while the display's mustNot says "the display acknowledged out loud between them." The page has the "Coasters" spoken exchange; the verifier flagged `Commitment mustNotPresent` in both attempts; attempt 2 was stored `pass=true, violations=[]` with the finding only in `attempts[].discardedMustNots` (the deterministic corroboration dropped it; `RepairLoop.cs` 457–479). This is a contract with two contradictory instructions and a discarded Commitment. The D-446 clause must be reconciled with the display's own mustNot/stopCondition (D-449 allows the brief closing answer; the mustNot still forbids the out-loud acknowledgment). Remedy: content/code, test with the real `display.kneel` payload; not applied.
2. **F2 — the step-5 kiss's own target response was not checked or journaled.** The step-3 display verdict `accept` made `AcceptedAdvanceGate.Fail` return before the band-1 target check (`AcceptedAdvanceGate.cs` 50–77); step 5 `act.kiss` has `advanceResponse: null` and no `advance-answered` fact, while the kiss opened scene 1 (`intimacy-step 1c` Engine, `scene-open`). The other man's pre-step state was still high (arousal 33.0, libido 75.65, directed other→wife attraction 85.12, stakes 83.72), so the beat is not wrong, but the plan's "the act still checks current willingness" is not implemented for an opening immediate offer after an accepted advance. Remedy: code/test; evaluate/journal the response for the opening band-1 act even with an earlier accepted advance. Not applied.
3. **Pre-existing (not D-446):** the extractor still returns `intimacy-step 1a` on the 1c/1e kiss/hold beats; `StateCommitter` drops the extracted rung for a landed act and commits the storylet's own 1c/1e, while the `DRAMA-EXT-015` deviation says the page rung is kept (F3, misleading diagnostics; state not corrupted). Step 2 `following` is reversed and step 5 Prose `desire-spoken` is other-first (F4); the step-6 `desire-spoken` grounding discard and `intention` horizon discards are F5; `act.hold` over the higher-salience `act.neck` is the AgentPolicy tie, not D-446 (F6).

**Acceptance still owed.** This session does not exercise a formal proposition, a refuse/compromise/defer verdict, a deferred/private plan or the plan-needed route; it only validates the engine-side display accept and the opening on the kiss (via the display accept). Fix F1 and F2, re-manifest if content changes, and run a new session that plays a non-accept response and the kiss-as-own-offer path. The thread remains a continuity layer, not consent.

D-462 later corrected the hold (1e) to face-level like kiss/neck and removed the act ladder as the selection/advancement model (repeat/down/at-top/one-per-rung/start-rung/rung preference). The D-446 advance/response model stands; the act-choice assumptions in this plan's validation are superseded by D-462 (pack 1.9.150). The D-446 F1/F2 findings remain open and separate.

---

## 18. D-460 correction — the step-5 kiss was in plain sight (operator, 2026-12-18)

The operator rejected the step-5 kiss in plain sight of the husband and the other people. D-460 (DECISIONS.md) supersedes D-187's public-facade contact tier: the display/flirt/approach remain public, but contact is hidden by the room's own cover capacity and all visible audience vantages (the husband and the guests). The lap-level over-the-clothes crotch grab (`act.touch.clothed` 1f) behind the couch back remains legal with Ken and the guests present; the kiss (`act.kiss` 1c) and neck (`act.neck` 1d) are face-level, the waist/chest cover leaves the faces visible and the guests at the dining end see the heads, so they are not legal there. The fix wires `RoomGraph.FacadeFamily`/`ReadFacadeForAudience` into the selector, brief and verifier and changes the five low contact families to `publicContact=Covered`; pack `drama-core@1.9.149`. The D-446 step-3 display validation stands; the step-5 kiss is **not** an accepted D-446 path, and the D-446 formal/refusal/compromise/defer paths remain untested. Session `673b3591` remains pinned to 1.9.148; a new session after republish on 1.9.149 is the acceptance for D-446 and D-460 together. The D-446 F1/F2 findings remain open and separate from the place/contact correction.

---

## 19. D-467 completion update (2026-12-19)

**F1 fixed.** `AdvanceResponse.Clauses` no longer asks for a word or an out-loud acknowledgment in the display accept; `display.kneel`'s stop condition no longer names a word. The display's own must-not remains.

**F2 fixed.** `AdvanceResponse.KindOf` now recognises every ladder act as an `Act` advance; the target's response is calculated at the act's own band. `AcceptedAdvanceGate` checks an act's own target response before an earlier display/formal acceptance or crossed-pair shortcut, so `act.kiss` (and every act) carries its own target response/`advance-answered` and cannot open on a stale display accept. A band-1 act is still gate-checked; a higher act raises its acceptance floors by `BandStep`.

**Target response.** Every ladder act now resolves a target verdict from the target's active stats (`AdvanceResponse.Willingness` with role terms). The target's accept is the only verdict that lets that act render; compromise leaves the lower counter to the selector; refuse/defer are current answers and the engine keeps trying under changed conditions. `AdvanceResponse` and `AcceptedAdvanceGate` tests cover F1, F2, band-1 refusal after display acceptance, higher-band willingness and a later accept after an earlier refusal.

**Still open.** A separately rendered band-1 response beat (the response is the gate + `advance-answered` + contract clause), the higher-act other-man-initiated content/action-direction parity and the full D-443 ladder rewrite remain; the headless simulator path is not extended. D-443's new other-initiated kiss/touch and the act-preference policy are the partial content/agency answer.

---

## 20. D-468 update (2026-12-19)

The full actor-owned ladder landed. Every ladder act (the original wife-action and other-action bases, the new other-man counterparts, and their registers) is an `AdvanceResponse.Act` and gets the target response at its own band from the target's active stats; the D-467 F1/F2 and gate behavior are unchanged. No D-446 code change was needed. The rendered band-1 response beat and the headless extension remain open; the D-443 ladder is complete under the actor-owned model.

## 21. D-508 update (2026-12-20)

`display-answered: taken` does not complete the advance. It is the other man's answer to the display and leaves him
owing his own non-contact overture. D-508 supersedes the D-447 display-acceptance path:

- `DisplayResponseState` reads the display answer and, only after `taken`, requires a later engine
  `advance-started {a: other, b: wife, kind: overture|formal, beat}` (his `om.flirt`, `om.leading-question`, or
  `om.proposition`). Missing/invalid data fails `DRAMA-CFG-002`.
- Contact is classified once by `PhysicalContact`: ladder tag or any top-level/check-outcome `intimacy-step`. This
  includes `om.touch`, which now requires `advance-started` and no longer writes `display-answered`.
- `AcceptedAdvanceGate` returns `opening:display-response-owed` for all contact while the debt is owed, before the
  established-pair shortcut and formal/immediate paths. `HasAccepted` has no display path;
  `AdvanceResponse.LatestVerdict` excludes `kind: display` by default. The act still gets its own target-state response.
- D-294 `ServingAct` is removed. The round and `TurnScheduler` are the only cross-agent scheduler path; a
  higher-utility approach beats a lower-utility act. Contact legality belongs to the opening gate, not a category
  override. `AgentPolicy.MayPreferAct` scopes D-467's act-over-second-approach preference to the state after an
  accepted advance/display-clearing overture; open-act continuation is independent.
- Inspect/journal carries `DisplayResponse` (owed, answer step/how/what, overture step/beat). Tests: isolated D-508
  union **160/160**, `PackValidityTests` **5/5**, inspector **14/14**, accepted-advance **12/12**, om-touch **4/4**,
  display-answer-chain **3/3**, overture-content **3/3**. Real app acceptance is still owed.

## 22. D-513 update (2026-12-20) - raw, uncapped willingness and an authored per-band response table

The D-446 stage notes still describe the old linear `0.15`/band floors and a clamped score; that is superseded.
The operator's decision (D-513 is recorded with a would-be D-514 belief-evidence plan, so D-513 remains this response
policy item) is raw, UNCAPPED willingness plus one authored row per act band in
`EngineSettings.advanceResponse.bands`, not a linear formula. The starting rows are:

| band | accept | compromise | defer |
|---|---|---|---|
| 1 | 0.55 | 0.35 | 0.20 |
| 2 | 0.65 | 0.45 | 0.30 |
| 3 | 0.75 | 0.55 | 0.40 |
| 4 | 0.85 | 0.65 | 0.50 |
| 5 | 0.95 | 0.75 | 0.60 |
| 6 | 1.05 | 0.85 | 0.70 |
| 7 | 1.15 | 0.95 | 0.80 |
| 8 | 1.25 | 1.05 | 0.90 |

`AdvanceResponseSettings.ForBand` and `PayloadSchemaValidator` require contiguous bands from 1, ordered floors and
monotonic non-decreasing floors; missing/duplicate/invalid -> `DRAMA-CFG-002`, no fallback. Non-act advances use band
1. `AdvanceResponse.Willingness` preserves the raw value, including >1, in the plan and `advance-answered`. The
step-11 state of session `4f9d522b` computes 1.462995, not the earlier estimate 1.485995; both accept band 8. The
open-scene ladder path now calls `AcceptedAdvanceGate`, so the act's target response is evaluated at selection. The
same persisted policy is required by the orchestrator, headless and preview paths. `StateCommitter` suppresses the
same plan's engine refusal only when the rung actually lands (verified, authored top-level or a non-withheld
outcome); `SceneBoundary` ignores that refusal only with a same-step Engine `intimacy-step` for the pair. D-508
`display-answered: taken` remains "not pair acceptance" and the overture debt is separate. Pack
`drama-core@1.9.173` (960, hash `029114e5abcef0d4ba3c29e1b02c73eee71a0a6fcff5a16e9d6a1f1a096c8a9d`); targeted
**252 passed / 1 pre-existing skipped**; build 0 errors; `drama-seed --check` 960. Rebuild + reseed + one new
operator session is the acceptance.

## 23. D-516 update (2026-12-20) - display debt blocks the route and the act preference

D-513's "D-508 debt is unchanged" still holds, but the D-508 consumer was incomplete in two places:
`AcceptedAdvanceGate.HasAccepted` did not read the display debt, so an old formal accept kept `MayPreferAct` true
and `ApplyPlanNeededReservation` reserved the route while the other man still owed his overture. `ApplyThread`
also omitted that overture from the watch concurrent lane. On session `9d5555aa` step 9 this produced
`brief.slip-away.hungry` with `plan:needed` on `om.flirt`/`om.leading-question`/`om.proposition`; step 10 took
`conceal.watcher.trail`, then the watch thread excluded the overtures as `thread:watch` and contact failed
`opening:display-response-owed`. The wife had already acted that round, so the manager had no overture proposal.

D-516 makes `HasAccepted` the one shared acceptance predicate and display-debt aware: a taken display returns it
to false until the later `advance-started` from the other man to the wife clears the debt, even for an established
pair or an older accept/compromise. `ApplyPlanNeededReservation` consumes that predicate and does not reserve the
route while the debt is unpaid. `ApplyThread` protects only the exact debt-clearing overture (top-level or outcome
`advance-started {a: other, b: wife}`) under a live watch; an ordinary `agenda:pursue` beat is not privileged, and
once cleared the ordinary thread rules return. `ApplyWatcherTrailReservation` is unchanged; the removed premature
slip is what prevents the trail state. Pack/content unchanged (shared tree 1.9.175). Targeted union **269/269**;
`drama-seed --check` 960. Acceptance is rebuild + reseed current pack + one new operator session: with an old formal
accept and the wife already having acted, the other man's overture is drawable and proposed; no `plan:needed`
slip; the watch does not exclude the required overture; after `advance-started`, contact/route resumes.
