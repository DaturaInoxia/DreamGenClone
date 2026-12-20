# D-443 — act agency: initiator is not fixed to the wife; willingness comes from active stats

**Status:** COMPLETE (D-468, 2026-12-19) - the actor-owned ladder is complete: every original base act and its three registers has an actor-authored other-man-initiated form, every wife-initiated base/register has an other counterpart, and the male-action families are other-initiated under D-405. The wife initiates her action acts and the other man his; no wife-only act family remains. The wife does not get a mirrored act where the action is the other man's (breast, neck, hold, undress, bare-skin, the male-action penetrative positions); D-405 assigns those actions to him. A wife-initiated mirror of those exact physical actions would be new content beyond D-443.
**Date:** 2026-12-18.
**Operator correction:** "they were never meant to be wife initiated, there is supposed to be a willingness of what she is willing to do based on her active stats."

## 1. Current content vs design

Current ladder base acts (all except 2c `act.show.him`) have:

- `initiator: { role: wife }`;
- an `intention` predicate/strength reading the wife's arousal;
- role bindings wife + other;
- willingness-style preconditions on the wife's state (e.g. `affect.arousal >= min(18 * (0.5 + ((boundaryFirmness/100 + conscience/100)/2)), 92)`);
- no checks (`checks: []`). [code/content]

That is a **fixed wife initiator**. The original design is different:

- `ARCHITECTURE-V2` A-39: characters drive selection through their intentions; eligibility = preconditions + **the initiator's intention** + boundaries + bindings. [code/design]
- `CONTENT-MIGRATION-PLAN` §10 worked example: a ladder act has **initiator = whichever of the pair holds the pursue intention** (attraction/opportunity high, guilt low enough); roles **initiator / partner**; the partner's **willingness** is a check/propensity from desire, attraction, impulse control, guilt and other active state. [design]

So the current fixed-wife initiator is a **content/agency regression**, not the intended model. The wife's active stats belong in the **willingness** decision, not in a fixed initiator label.

D-405 then fixed `act.hand-brush` by making the action "her fingertips on his forearm / her hand on his arm" to match the wife-initiated payload. That made the contract consistent with the wrong agency; the original design would have the **initiator's** action in the contract, with the partner's willingness checked. [code/decisions]

## 2. What the current "willingness" is

The current acts use a **hard eligibility threshold**, primarily:

- `affect.arousal` vs a rung-scaled threshold built from `disposition.boundaryFirmness` and `disposition.conscience`;
- location/privacy/cover conditions for higher acts;
- no per-act acceptance/refusal check; `checks` are empty. [code/content]

That is not the full active-stat willingness model. It reads only a narrow subset, it is a gate (the act is eligible or not), and the fixed wife initiator also controls who proposes.

The older willingness model was retired (B-034); the architecture says crossing-class check propensities replace it (A-40). The current act content has neither a full active-state willingness formula nor an accept/refuse check. [design/code]

## 3. Consequences in the sessions

- The wife's own-pleasure/arousal proposals are the only ladder-act proposals; the other man only approaches (`om.flirt`, `om.leading-question`, etc.).
- In `241a8285` step 5, the engine selected the wife's `act.gaze` and attributed the opening to her. That is what the **current content** does, not what the design intends.
- D-405's hand-brush direction is therefore also suspect: the action direction follows the fixed initiator, not the initiator's role in the moment. [journal/code]
- The nympho preset raises the wife's act proposal utility, but that is separate from the agency defect. [code/content]

## 4. What must be decided

1. **Who may initiate an act?** The other man only, the wife only in some states, either of the pair (the original "whichever holds the pursue intention"), or the world? The operator's "never meant to be wife initiated" needs exact scope: never fixed-to-wife, or never wife at all?
2. **What is the willingness state?** Which active stats feed it per rung: `sex.libido`, `affect.arousal`, `disposition.receptivity`, `disposition.boundaryFirmness`, `disposition.conscience`, `affect.guilt`, `need.sexual`, dyad attraction/trust, marriage satisfaction, and so on?
3. **Is willingness a gate, a check, or a propensity?** Does a willing/not-willing check produce accept/refuse outcomes (with consequences), or is it only an eligibility threshold?
4. **How is the act's agency encoded?** One storylet with initiator/partner roles and an initiator-relative contract, two mirrored variants (wife-initiated / other-initiated), or an initiator-agnostic act whose contract names the initiator's action?
5. **What happens to D-405?** Reinstate a role-relative hand-brush contract: if she initiates, her hand on him; if he initiates, his hand on her; the fact/writer follows the initiator.
6. **How does this interact with the pre-encounter group and the offer/plan gate?** The pre group has both sides draw; acts should have the same agency question answered consistently.
7. **Does the wife ever initiate when her own pursuit/own-pleasure is high?** The original design says whoever holds the pursue intention; the operator's correction says not wife-initiated. This needs a clear ruling before content changes.

## 5. Not done

No content/code/pack change. This is a discovery finding under D-442; it must be resolved with the rung model, not patched one act at a time.

---

## 6. Operator decisions (2026-12-18)

Confirmed:

- **Initiator is not fixed to the wife.** Either side can pursue/propose; the wife can initiate an act when her own pursuit intention is high.
- **D-405 follows the initiator:** if she initiates hand-brush, it is her hand on him; if he initiates, it is his hand on her.
- **Agency encoding:** the operator leans toward **one initiator-relative storylet** (initiator/partner roles, with action descriptions relative to the initiator) rather than mirrored wife/other variants, but has not settled it.

### Willingness is graded, not binary

The operator's examples:

- she can **refuse**;
- she can **compromise** — e.g. the proposal is penetration, and she is only willing to give a handjob;
- she can **do a lesser act reluctantly, with guilt**;
- and so on.

This means willingness is not just an eligibility gate. It needs an outcome/verdict such as:

| Verdict | Meaning |
|---|---|
| accept / willing | the proposed act happens |
| accept reluctantly | the proposed act happens, with reluctance/guilt in the state and prose |
| compromise | the willing act is a different/lower act; the actual rendered act is that counter-act, not the original proposal |
| refuse | no act; the refusal is a real outcome with consequences |
| defer/redirect | optional — an answer that moves the decision to later or elsewhere |

**Rendering implication:** if the proposal is penetration and she will only handjob, the engine must **select/play the handjob storylet**, not play penetration and have the prose negotiate it away. The willingness verdict and the actual act must be decided before rendering; otherwise the act's staging, fact, and verifier will disagree with the prose.

### Still to decide

1. Which **active stats** decide willingness per rung, and how they combine (libido, arousal, receptivity, boundaryFirmness, conscience, guilt, need, dyad attraction, relationship satisfaction, etc.).
2. Whether the mechanism is a **check with verdicts**, a propensity, or a gate plus check. The examples imply accept/compromise/refuse outcomes, but the mechanism is not settled.
3. **Who accepts a compromise?** If she counters handjob, can the initiator accept/refuse the counter, or does the engine play the counter automatically?
4. Is willingness checked on the **partner only** (the wife when he initiates, the man when she initiates), or both sides of the pair?
5. Does **reluctance/guilt** persist as state after the act, and how does it affect future willingness?
6. Is the handjob a **lower rung** of the same ladder or a **different act option** selected as the counter?
7. Final choice of **initiator-relative storylet vs mirrored variants**, and how the initiator-relative contract handles acts whose action is inherently asymmetric (hand-brush, show.him).

No code/content changed.
---

## 7. Reading against the canonical intent (needs operator confirmation)

`DRAMA-ENGINE-INTENT` says the wife's willingness is her **state**, the acts are the ladder, and a low-drive wife gives the handjob **unenthusiastically** — "the register carries the reluctance, never a refusal." That line can coexist with the operator's graded-willingness examples if it means:

- the **proposed higher act** may be refused;
- she may **counter with a lesser act** (handjob) and give that reluctantly with guilt;
- the lesser act is not itself a refusal.

If the operator intends full refusal — no lesser act, the encounter stops — that is also a real outcome and is the genuine consent/boundary hard no the intent names. Either way the engine must record the verdict and play the willing/counter act, not render the proposed act and negotiate it in prose.

Still open: the active-stat willingness formula, the mechanism, whether refusal ends the encounter, and the encoding.
---

## 8. Both can initiate the whole encounter (operator, 2026-12-18)

The operator: "the wife should also be able to play the flirt and proposition, follow, etc, she can be the initiator of the whole encounter, the other man can be as well."

This withdraws the "other man initiates all ladder acts" first-slice option (A). The rule is not just "not fixed to wife" for sex acts: **either character can originate the whole encounter** — flirt, proposition, follow, the encounter, and the acts.

Current content asymmetry [code/content]:

| Beat | Other-man version | Wife version |
|---|---|---|
| Flirt | `om.flirt` | none (displays/`wife.seek-attention` exist, but not a flirt) |
| Proposition | `om.proposition` (asks for tonight) | none pre-encounter; `wife.meet-me` is post-crossing |
| Follow | `om.follow-her` | none |
| Pursue/lead | `om.pursue`, `om.leading-question` | `wife.waiting`, `fling.approach`; not equivalent |
| Display | none | `display.*`, `wife.invites` |
| Ladder acts | `act.show.him` only | all other base acts; fixed wife initiator |

So the wife currently **cannot take the lead** through the pre-encounter initiation arc in the way the other man can, and all ladder acts are wife-initiated except 2c. A whole-arc change needs both:

- wife-going versions (or an initiator-relative form) of flirt/proposition/follow/lead;
- both-going versions (or initiator-relative form) of the ladder acts.

This is larger than the two-correction slice. Open: first slice order (gaze/brush first vs dual initiation first), per-act dynamic initiation vs one initiator carrying the sequence, relative vs mirrored encoding, and what "follow" means for the wife (follow him to a private place vs leave the party).
---

## 9. Slice 2 implementation (2026-12-18): dual pre-encounter content

**Delivered [code/content/test]:**

- `act.gaze` and `act.hand-brush` (all register files) are now pre-encounter `content:flirt` beats: no `ladder` tag, no `intimacy-step`, no `act-register`, no `exposureTier`/`publicContact`, and no act contract. They still play, with their existing look/brush descriptions and mechanics.
- `ActRungs.NoActCodes` now includes `1a` and `1b`; `1c` is the first ladder rung. [ActRungs.cs]
- New wife-initiated beats: `wife.flirt`, `wife.proposition`, `wife.follow-him`, `wife.lead`, all `content:flirt`, roles wife/other, no `intimacy-step`. [content/drama/Storylet]
- Existing other-man mirrors `om.flirt`, `om.proposition`, `om.leading-question`, `om.follow-her`, `om.pursue` carry the same `content:flirt` tag.
- Pack manifest refreshed to `1.9.140`, 898 entries, hash `a8aaed262726ad72b7a92dbc235a9a47fb3b5486599ac9012df3ce7d8d61c076`.
- New `PreEncounterContentTests` proves gaze/hand-brush are not ladder acts and the four wife beats exist with wife initiators in the group.

**Tests:** `PreEncounterContentTests` 11/11; `PackValidity`/`ActFamilyHygiene`/`ActCycle`/`SceneBoundary` 40/41 — the one red is the pre-existing repo-wide mojibake audit. `LadderPolicyTests`/`SiblingInterestLintTests` 15/15. The directly affected director/watcher/agent union was 132/140; the eight reds are pre-existing/unrelated (exposure setup, pre-D-195 phase expectations, agent-policy fixtures, S4 exposure). No full suite.

**Important limitation:** the wife's pre-encounter beats are eligible and proposable, but `AgentDirector.ServingAct`/D-294 still lets a ladder or finish act outrank a non-act proposal whenever one is eligible. Since the ladder acts remain wife-initiated in this slice, the wife may still choose/favor a ladder act over her new flirt/proposition/follow/lead. Making pre-encounter initiation actually lead requires the pre-scene priority/phase decision (D-399/D-442), not this content-only slice. The agent-policy ordering was not changed.
---

## 10. Session 1fc8eec5 — predicted limitation confirmed (2026-12-18)

Session `1fc8eec5-4333-40be-894b-4edeed885741`, head 5, pinned pack `1.9.140` (contains the new wife beats). [journal]

- Step 3: `display.kneel` (0.99556) chosen.
- Step 4: other man's `om.flirt` (0.85) chosen; `advance-refused`.
- Step 5: wife's only proposal is **`act.kiss` 1.91771125**; other proposes `om.leading-question` 0.85; the kiss opens the encounter in the living-room (`intimacy-step 1c`, `scene-open`). [journal]
- The new wife beats were **eligible but not proposed**: `wife.flirt` (salience 1309.846), `wife.lead` (1850.27), `wife.proposition` (490.306); `wife.follow-him` ineligible. [journal]
- There is no planned `desire-spoken`/`secret-meeting`/route before the opening; `asked` exists only as extracted prose. [journal]

This is the limitation in §9: `AgentPolicy` gives the ladder act a higher own-pleasure score than `content:flirt`, and `AgentDirector.ServingAct` (D-294) gives ladder/finish acts precedence over non-act proposals. The content alone cannot make pre-encounter initiation lead. The next change is the pre-scene priority/phase and/or the offered+accepted+plan gate.

Notes: `artifacts/analysis/1fc8eec5-beat-by-beat-notes.md`.
---

## 11. A+B implemented (2026-12-18): pre-scene gate

The operator agreed A (pre-scene priority) and B (opening gate). Implemented as one selector gate, `PreEncounterGate`:

- An opening ladder act or finish for the wife/other pair now fails until the pair has:
  - an offer — an `asked` fact for the pair;
  - an acceptance — a `desire-spoken` fact for the pair;
  - a plan/route — a `slipped-away` fact (the `brief.slip-away` route) or a `secret-meeting` fact. [code]
- Named failures: `opening:no-offer`, `opening:no-acceptance`, `opening:no-plan`. [PreEncounterGate.cs]
- The check runs in `StoryletSelector.OpeningGate` only when the pair is together and no scene is open. A pair already established by `crossed` or `lovers-before` is exempt. [code]
- **A priority is delivered by the gate:** while the gate fails, the ladder/finish act is ineligible, so the pre-encounter beats are the legal path. **The stop rule is the gate:** once offer+acceptance+plan exist, opening acts are legal again and their existing own-pleasure utility (0.90+) outranks the pre beats (0.70). No separate pre-beat utility multiplier was added, so there is no permanent pre-beat advantage. [code]
- The plan route is the existing `brief.slip-away`/`slipped-away`; `secret-meeting` is also accepted. No new plan fact was invented.

**Tests:** `PreEncounterGateTests` (offer/acceptance/plan stages, slip route, secret meeting, crossed/lovers-before exemptions, pair order) pass; `PreEncounterContentTests` pass. The final gate/S4/content targeted set was 31 passed / 1 failed — the remaining S4 failure is the pre-existing `act.bare-skin` exposure hard-ceiling, not this gate. The S4 failed-act rejection test now seeds `lovers-before` so it still exercises rejection, not the gate. Selector suite: 126/127 (one pre-existing Escalation test now fails at the gate: `opening:no-offer` instead of its earlier facade no-cover red).

No publish or new session. Existing session `1fc8eec5` predates the gate; a new session must show the gate and the pre-beat path.
---

## 12. Session df4bfa94 review — gate holds, A still missing, offer fact false (2026-12-18)

Session `df4bfa94-cf63-47fc-865d-390a86874c4f`, head 6, pinned 1.9.140 with the wife beats. [journal]

- Step 3: `display.kneel`; `act.kiss` failed `opening:no-offer`.
- Step 4: `om.flirt`; `act.kiss` still `opening:no-offer`.
- Step 5: `om.leading-question` chosen; **the `act.kiss` gate was still `opening:no-offer` before the step; after the step the `asked` fact arrived from prose** with evidence `"Are you happy?"` and `Provenance = Prose`. `desire-spoken` is the engine effect of the leading-question lands. [journal]
- Step 6: `brief.slip-away` chosen; `act.kiss` failed `opening:no-plan` before the step, then `slipped-away` landed and moved the pair to the garden. [journal]

**Findings:**

1. **B is too permissive on the offer.** The gate reads a generic `asked` fact; the leading question produced a prose `asked` (`"Are you happy?"`) that is not a proposition. At head 6 the gate now sees asked + desire-spoken + slipped-away and will allow the next act, though no proposition storylet played. The gate should require an **engine-authored offer fact** (a new `offer-made`/proposed fact from `om.proposition` and `wife.proposition`), not any prose `asked`.
2. **A is not delivered by the gate alone.** At steps 3-6 the wife's new beats were eligible but not proposed: step 5 `wife.flirt` salience 1372.9, `wife.lead` 1829.6, `wife.proposition` 515.7; the wife's only proposal was `brief.slip-away` (0.60). The other man's `om.leading-question` (0.85) was chosen. Step 6 the wife again proposed only `brief.slip-away`; the other man proposed `om.proposition` (0.85). The gate removes the ladder act, but the manager still does not prefer/select the wife's pre beats. [journal]
3. **No act has opened by head 6; the next beat can open on the false gate.** The route plan is `brief.slip-away`; the state now has asked/desire/slipped-away.

Next: (a) an engine offer fact for B; (b) manager/selector pre-priority for content:flirt so the wife's beats are proposed (and the stop rule); then a new session. Notes: `artifacts/analysis/df4bfa94-beat-by-beat-notes.md`.
---

## 13. df4bfa94 head 10 — the behavior did not change (2026-12-18)

Operator: "we did some changes and essentially barely changed the behaviour at all."

- Step 8: `act.hold` was selected and planned to open (`sceneOpens: true`) but committed no `intimacy-step`/`scene-open` after three failed verification attempts. Step 9 `act.manual.her` wrote `intimacy-step 3b` + `scene-open`; the encounter started at step 9. [journal]
- The trajectory is still display → other man `om.leading-question` → `brief.slip-away` → act. The wife's new beats were still never proposed; the gate passed on the prose-extracted `asked` ("Are you happy?") from the leading question, and `brief.slip-away` supplied the plan. [journal]
- So the gate delays the act but does not make the wife's pre beats the manager's choice; the "offer" is not an engine proposition; and `act.hold` silently failed to write its rung. The A+B implementation changed eligibility, not selection behavior. [code/journal]
---

## 14. Why wife.flirt was not offered — root and fix (2026-12-18)

**Root [code/journal]:** `SceneThread.TagRules` checks `agenda:attention-seeking` (Social) before `agenda:opportunity` (Escalation). The new wife beats carry both tags (attention for own-pleasure alignment, opportunity for pre-encounter approach), so `SceneThread.KindOf` classified them **Social**. At step 4 `om.flirt` started a live **Escalation** thread. At step 5 `ApplyThread` excluded the Social wife beats from the first-pass report the manager reads; `om.leading-question` and `brief.slip-away` are Escalation and survived. The final pinned report skips the thread pass, so `EligibilityJson` showed `wife.flirt`/`wife.lead`/`wife.proposition` eligible even though the manager never saw them. [journal/code]

**Fix [code/test]:** a `content:flirt` → Escalation `SceneThread.TagRules` entry precedes the Social attention rule. `PreEncounterContentTests` now pins gaze/hand-brush and the wife flirt/lead/proposition as Escalation (16/16). Existing `SceneThreadTests` has 4 pre-existing/unrelated reds (missing watch.watch content, consent:none, and the pre-D-195 pre-scene flirt test). A new session is still needed to verify the proposal change.

**Two sex acts [journal]:** the step 9 encounter frame is `actbudget.brief.ordinary`, actBudget **2**, finishAllowed. Step 9 `act.manual.her` + step 10 `act.penetrative.legs-up`, then step 11 `finish.him`. The gate delayed the opening (step 5 → step 9) but did not change the frame budget; the route/watcher beats do not count. Longer needs a different frame/budget, not a gate change.
---

## 15. Budget clarification — brief 8 vs frame actBudget 2 (2026-12-18)

Operator: "but last budget was 8." In `df4bfa94` step 9, `PlanJson.brief.actBudget` is 8 but `PlanJson.encounterFrame` is `actbudget.brief.ordinary` with **actBudget 2**. At the opening step there is no open encounter, so no `EncounterActBudget` is frozen and the brief prints the pacing/scene budget (8); at step 10 the open frame makes the brief print 2. The resolved frame, not the printed pre-open brief, governs the encounter. [journal/code]

Authored ActBudgetPolicy: brief.*/facade.ordinary 2, private.* 3, open.ordinary 0; none 8. [code] So two acts then finish is the 2-act frame, not the gate. Longer requires a policy/frame change; the brief's 8 at open is a misleading reporting field.
---

## 16. Correction — the 8 leaked into the opening writer prompt (2026-12-18)

Earlier this section called step 9's `brief.actBudget = 8` a pre-open/pacing display. It is worse: the journaled step-9 writer prompt says "This kind allows 8 act beats before the matching finish is promoted"; steps 10-11 say "This kind allows 2 act beats". The pending frame was `actbudget.brief.ordinary` with actBudget 2. `SceneBriefBuilder` uses the pacing budget when no `EncounterActBudget` is open; the real frame is only threaded after the scene opens. So the opening beat told the writer a different allowance than the frame enforced. [journal/code]

The thread is independent: it classifies/filters candidates before the manager and does not set or count the act budget. The frame's 2 is why df4bfa94 had two acts; the 8 in the opening brief is a wiring defect to fix. Not changed in this pass.
---

## 17. Session 9cc8eeaa — pre beats now offered, but the plan route is never proposed (2026-12-18)

Session `9cc8eeaa-09cd-4db9-8037-69cc3dc9a33a`, head 19, pack 1.9.140 with the D-444 thread report present. [journal]

- The thread classification fix worked: the wife's `wife.flirt`/`wife.lead`/`wife.proposition` and the pre flirts `act.gaze`/`act.hand-brush` now continue the live Escalation thread in the thread reports. [journal/code]
- Step 5 gives `om.leading-question`; step 6 the wife's `act.gaze` is selected; step 9 `om.proposition` gives **`asked` + `desire-spoken` (both Engine)**. From step 10 the opening acts fail **`opening:no-plan`**. No `slipped-away`, no `secret-meeting`, no `scene-open`, no `intimacy-step`; every step has `sceneOpen=false`, `sceneOpens=false`. [journal]
- The plan route `brief.slip-away` is eligible at many steps (salience 694-1117) and **never appears in any agent's proposals**. `brief.slip-away`, `.hungry`, `.escaping` and `world.commit.a-private-room` have zero proposal entries in steps 0-19. The wife's per-agent policy proposes a higher-utility pre beat (`act.gaze` 0.70 or `display.*` 0.705-0.982) over the route's 0.60; the other man proposes 0.85. Since `AgentPolicy` emits one proposal per agent, the route is not even offered. [journal/code]

**Cause.** The thread fix removed the accidental exclusion of `act.gaze`; that exposed the missing **plan-needed priority**. A+B gated the opening act on a plan, but did not make the plan route the serving pre-encounter proposal once the offer and acceptance exist. The gate then refuses the act for `opening:no-plan`; no act means no scene. This is the old failure's mirror image: the wife's pre beats are now visible, but the route is not prioritized. [code/journal]

**Next.** Add a plan-needed reservation/priority after `asked` + `desire-spoken` with no scene, so the plan route is proposed and selected; show gate state plus route eligibility/proposal on inspect. Do not revert the thread classification. No code changed in this review.

---

## D-467 update (2026-12-19) - what actually landed

**Requirement confirmed.** The operator clarified that "the wife initiates everything" was a description of the current implementation, not the intent. The D-443 ruling stands: the initiator is not fixed to the wife; either side may pursue; the wife may initiate when her pursuit is high; D-405's action follows the initiator; the actual act must be the willing/counter act before rendering.

**Landed.** `act.kiss.other` and `act.touch.clothed.other` are other-man-initiated, action-authored mirrors (his mouth on hers; hands on each other), with the wife as the target whose active state answers them. `AgentPolicy.PursueSex` now prefers an available ladder act over a second approach, so the other man's own acts are proposed; the D-443 policy test now uses the other-initiated kiss. `AdvanceResponse`/`AcceptedAdvanceGate` answer every ladder act from the target's state at its own rung band, so the wife's active stats decide the target side and the act's own target response is checked before rendering. The wife's existing kiss/touch bases and all their register variants remain.

**Still open.** The rest of the ladder content is still wife-initiated and action-authored from her side: the other base acts and their three register variants, the D-405 action-direction mapping for the wife-fixed acts whose action is the other man's, higher-act other-initiated parity, and the full all-acts rewrite. The engine-side preference/target-response now supports either side when the content authors an actor-specific act; the next pass must add those content/action forms. No full D-443 closeout is claimed.

---

## D-468 (2026-12-19) - full actor-owned ladder

**Coverage.** All 30 original base acts and their 90 register variants now have an actor-authored other-man-initiated form. `act.kiss.other` and `act.touch.clothed.other` gained their three registers. New other-man bases (base + three registers) cover the wife/mutual action families: `grind.bare`, `grind.her`, `grind.through-cloth`, `manual.mutual`, `oral.mutual`, `penetrative.lap`, `penetrative.ride`, `gaze`, `hand-brush`. `manual.him`/`oral.him` keep the wife's hand/mouth acts; their paired `manual.her`/`oral.her` are now other-initiated (his hand/mouth). `act.show.him` was already other-initiated.

**D-405 direction mapping.** 16 base families and their registers switched to the other man because the action is his: `bare-skin`, `breast`, `hold`, `neck`, `undress`, `manual.her`, `oral.her`, and the penetrative `behind`, `bent-over`, `legs-up`, `missionary`, `pounding`, `prone`, `spoon`, `standing`, `wall`. The intention and interest now read the other man; the target is the wife, and `AdvanceResponse` resolves her active-state willingness at the act's band. The wife's companion acts remain her own action acts (`manual.him`, `oral.him`, `kiss`, her grind/lap/ride, etc.).

**Authored other actions.** For the six wife-action families where the physical action had to belong to the initiator, the other base authors his lead: `grind.bare.other` (his cock/hips), `grind.her.other` (he moves her), `penetrative.lap.other` (he pulls her into his lap), `penetrative.ride.other` (he lifts/guides her), `gaze.other` (his look), `hand-brush.other` (his hand). The mutual families keep their mutual action with the other man as initiator. The D-405 hand-brush direction is now both ways.

**Tests.** `ActAgencyContentTests` now includes a pack-wide coverage test: every wife-initiated base/register has an other counterpart, every other-initiated base/register is other, and no wife-only base remains. `SiblingInterestLintTests.ExpectedGroups` adds the 11 new counterpart pivots; `ActFamilyHygieneTests` count is 108 other-family bases; `PackValidityTests` hand-brush expectations are role-aware. Main requested filter: 108/109; the one red is the pre-existing `NoPackEntryCarriesMojibake` over existing entries (the new acts are not in its offender list). `ActCycleTests`, `SiblingInterestLintTests`, `ActFamilyHygiene` (except mojibake), `AdvanceResponse`, `AcceptedAdvanceGate`, `AgentPolicy`, `PreEncounterContent`, `PostEncounter`/`PostEncounterContent`, `PackValidity` pass. D-465 target 77/77; D-463 union 220/226 (6 pre-existing); D-464 union 150/151 (1 pre-existing); `drama-seed --check` 959. The test project compiles with 0 errors; the full solution build is currently blocked by unrelated concurrent Web Razor edits in `DramaWorkspace.razor` and `RolePlaySessionsList.razor` (not touched by D-468).

**D-443 is closed** under the actor-owned model. No wife-fixed initiator remains; every wife-initiated base/register has an other counterpart; no wife-only family remains. The male-action families are other-initiated by D-405, not duplicated for the wife. A future request for the wife to initiate those exact male physical actions would be a new content/agency extension.
