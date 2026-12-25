# D-442 — pre-encounter / encounter separation refactor

**Status:** CLOSED — superseded by D-447 (2026-12-18) and D-542 (2026-12-24); the pre-encounter/offer-plan gate and the making-out merge / `content:pre` group are not pursued. The implemented rule is D-447's path-aware accepted advance (established pair, formal `asked` + `desire-spoken`, display answered `taken`, or a band-1 immediate touch/kiss act).
**Date:** 2026-12-18. **Closed:** 2026-12-24 (D-542).

> **Closure note (2026-12-24).** This document is historical. D-447 removed the universal gate; D-527 DQ-12 kept D-442 separate, and the operator closed it in D-542. The accepted-advance path is accepted on session `1be74b5d` steps 3-5. Do not implement the pre-encounter gate, making-out merge, or `content:pre` group from this document without a new operator ruling.
**Operator direction:** "gaze should be like display — we need to refactor and reorg the whole thing."

This supersedes the one-act patches in D-440/D-441. Gaze/hand-brush are the symptoms; the whole early-beat/encounter-start/offer/plan/route model needs one clean boundary.

## 1. What is currently mixed together

1. **Ladder acts**: `act.gaze` (1a), `act.hand-brush` (1b), `act.kiss` (1c), `act.neck` (1d), `act.hold` (1e), `act.touch.clothed` (1f), `act.grind.through-cloth` (1g) — all carry `ladder`, write `intimacy-step`, and are managed as encounter acts. [code]
2. **Display**: `display.kneel`/`display.bend` etc. carry `content:display`, are chosen as the wife's exhibitionist entry, and do not write `intimacy-step`. They are treated as `isAct` in `EncounterPhasePolicy` even though they are pre-encounter. [code]
3. **Approach**: `om.flirt`/`om.proposition` etc. are pre-encounter, `agenda:pursue`/`agenda:opportunity`, no `intimacy-step`. [code]
4. **Encounter open**: `SceneBoundary` opens on the first `intimacy-step` for the pair. [code]
5. **Route/plan**: `brief.slip-away` is a relocation route; `wife.meet-me` is post-crossing and writes `secret-meeting`; `om.proposition` asks for tonight and can write `asked`/`desire-spoken`. None gates the first act. [code/content]
6. **Manager precedence**: D-294's `ServingAct` lets a serving ladder/finish act outrank a non-act proposal; D-399 asked whether an approach should outrank the first act and is still open. [code/decisions]

Consequences in session `241a8285`: wife's `act.gaze` opens the encounter at step 5 in the living room; hand-brush and grind follow; `brief.slip-away` is step 8; no offer/acceptance/plan precedes the open. [journal]

## 2. Target model

Separate **four** concepts the engine currently conflates:

| Layer | Content | State effect | Encounter |
|---|---|---|---|
| **Flirt / display** | gaze, displays, innocent touch (boundary TBD) | `displayed`/attention facts; no `intimacy-step` | closed |
| **Offer / answer** | approach, proposition, invitation, acceptance/deferral | `asked`/`desire-spoken`/accepted; no `intimacy-step` | closed |
| **Plan / route** | plan to meet, slip-away, conceal/private room | `meet-agreed`/route/secret-meeting; no sex | closed |
| **Encounter** | true sex-ladder acts | `intimacy-step`; scene open | open |
| **Finish / resolve** | finish, residue, return | existing | closes/resolves |

### The encounter opens only at the first **true encounter act**, after the offer/acceptance and plan/route have passed.

A nympho can make the offer/answer and plan very fast — even in one or two beats — but the sequence is not skipped.

### Boundary of the 1-band (operator decision)

Current candidate classification:

| Code | Beat | Proposed family |
|---|---|---|
| 1a | `act.gaze` | display/flirt (like `display`) |
| 1b | `act.hand-brush` | display/flirt/innocent touch |
| 1c | `act.kiss` | **decision** |
| 1d | `act.neck` | **decision** |
| 1e | `act.hold` | **decision** |
| 1f | `act.touch.clothed` | **decision** |
| 1g | `act.grind.through-cloth` | **decision** — earlier mapping calls this the physical crossing |

The operator has confirmed gaze and hand-brush are not encounter acts. The remaining 1c-1g boundary and the first true act must be decided before the ladder changes.

### Gaze as display, not as a deleted act

Gaze should become a display/flirt storylet: it is still proposed and played, but it writes a display/flirt fact rather than `intimacy-step`; it does not open the encounter. The same applies to hand-brush if it is classified as innocent touch/display. [operator direction]

The existing display family's behavior is the model: pre-encounter, `content:display`, no scene open; but `EncounterPhasePolicy` currently counts display as `isAct`, so the refactor must separate **display/serving** from **sex-act/serving**.

## 3. Required architectural changes

- **Content classification**: move gaze/hand-brush (and any other pre-encounter 1-band acts) out of `ladder`; remove `intimacy-step`/`act-register` as appropriate; keep them playable as display/flirt; revise descriptions/contracts/effects. Decide IDs (`display.gaze`/new flirt family) vs reclassifying `act.gaze` in place.
- **`ActRungs`/`LadderPolicy`/pack tests**: retire or re-code the 1a/1b (and possibly other) rung codes; every remaining ladder code must have a true encounter act; `NoActCodes`/pack validity updated. The first true act becomes the ladder's first rung.
- **`EncounterPhase`/`EncounterPhasePolicy`**: add the pre-encounter stages or a readiness gate. Separate display/flirt from `isAct`; no ladder act serves until offer/acceptance + plan/route; D-294's `ServingAct` must not override an approach with an act in the pre-scene. D-399 is the open question this resolves.
- **Offer/plan facts**: use existing `asked`/`desire-spoken` where appropriate, add a mutual accepted/meeting plan fact if needed, and give a **first-meeting plan** path. `wife.meet-me` is currently post-crossing, so it cannot be the first-encounter plan; `brief.slip-away` is a route, not a gate.
- **`SceneBoundary`**: opens only on the first true encounter `intimacy-step`; display/flirt must not write it. The gate belongs before selection so the act is not proposed early; SceneBoundary alone cannot tell acceptance.
- **`AgentPolicy`/`AgentDirector`**: category alignments for display/flirt, offer/answer, plan/route, and true encounter acts; `ServingAct`/phase servicing split; start-rung preference applies only to true acts, not flirts.
- **Watcher path**: the concealed watcher may witness the flirting/offer/plan/route before the encounter; trail/take preconditions currently depend on `intimacy-step` and must be re-evaluated. He can watch the pre-encounter with no scene open; his POV cover must not require the encounter to have opened.
- **`SceneBrief`/budget/start-rung**: the brief's act budget applies after the encounter opens; start-rung modes rank true acts only; no D-440 display effects on start-rung.
- **Tests**: `ActCycleTests` (currently says gaze 1a is the true entry), `ActFamilyHygieneTests` (every ladder code has an act), `DramaScenePromptBuilderTests`, `SceneOpeningPolicyTests`, `WatcherPovContractTests`, `WatcherTrailTests`, `AgentDirectorTests`, `EncounterPhaseTests`, `StoryletSelector` tests, `ContractBuilder`/finish tests, pack validity. One new session is acceptance.

## 4. Suggested order

1. **Spec first**: freeze the classification table, the offer/answer/plan definitions and the gate. This document + operator answers.
2. **Add state/phase machinery**: acceptance/plan facts, phase servicing, manager precedence, tests; no content changes yet.
3. **Reclassify content**: gaze/hand-brush (and any confirmed 1-band acts) to display/flirt; rewrite effects/contracts/variants; retain playability.
4. **Retire/re-code the ladder codes and update `ActRungs`/pack tests**; decide the first true act.
5. **Rewire the watcher/route path** and the brief budget/start-rung to the true encounter.
6. Run targeted tests, then a fresh session. Existing sessions are not retrofitted.

## 5. Open decisions

1. **1-band boundary**: gaze and hand-brush are pre-encounter; are kiss, neck, hold, clothed touch, grind pre-encounter or true acts?
2. **First true encounter act**: kiss 1c, grind 1g, or another? This determines the ladder's first rung/code.
3. **Gate**: offer accepted + plan/route required; or either slip/conceal or accepted offer+plan sufficient?
4. **Who offers**: other man's `om.proposition`, wife's offer, or either?
5. **Acceptance fact**: reuse `asked`/`desire-spoken`, or add a mutual `meet-agreed`/`encounter-ready` fact?
6. **Privacy**: can an accepted encounter open in public, or must the plan/route move it to a private/concealed place?
7. **Watcher**: should he witness the pre-encounter (flirt/offer/plan) before sex? What is his hiding/take trigger before an intimacy-step?
8. **IDs**: reclassify `act.gaze` in place, or create `display.gaze`/a flirt family and retire the act ID?
9. **Nympho**: one acceptance beat plus one plan/route beat is the proposed minimum; is that the expected early speed?
10. **Established affairs**: does the same offer/plan gate apply to repeat encounters, or only first encounters?

No content, code, pack or session change in this pass.

---

## 6. Content granularity — the writer treats every 1-band rung as a separate act (operator, 2026-12-18)

The operator added the second main issue: "the writer treats all of them as separate acts."

This is not only a tag problem. Each early 1-band storylet is authored as its own act:

- `act.gaze`, `act.hand-brush`, `act.kiss`, `act.neck`, `act.hold`, `act.touch.clothed`, `act.grind.through-cloth`;
- each has a **"One act, one beat"** description;
- each contract says **"This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues"** and `stopCondition: "the act is on the page and finished"`;
- each register variant repeats that contract for its rung. [code/content]

So simply removing `ladder`/`intimacy-step` from gaze and hand-brush would let them play without opening an encounter, but the writer would still see them as discrete acts, written one per beat and stopped at completion. The pre-encounter must be **authored as pre-encounter**, not as seven mini-encounters.

### Target content model

- **Pre-encounter flirt/foreplay** is its own family (display-like or a new `flirt`/`foreplay` family). It must use display/flirt contracts and facts, not the act contract and not `intimacy-step`.
- **True encounter acts** keep the one-act, one-beat grammar.
- Remove/replace the 1-band act storylets and their register variants; do not just retag them. Decide whether the pre-encounter is:
  - **A. one continuous flirt/foreplay beat** — one storylet covers the look, touch, leaning in, kiss, etc. as one exchange; no separate rung acts; or
  - **B. a small display-like family** — e.g. one display/flirt beat can be followed by one foreplay beat, but neither is an "act" with a rung code; the writer is told this is pre-encounter.
- The manager must not count these as act beats, start-rung acts, or encounter budget; they serve in the pre-encounter phase.
- Once the offer/acceptance and plan/route pass, the **first true act** starts the encounter and uses the one-act contract.

### Open decision

Which granularity does the operator want for the pre-encounter: **one continuous flirt/foreplay beat**, or a small number of display-like beats? Also confirm whether kiss/neck/hold/clothed touch are in that pre-encounter content or are true acts. The writer's contract language changes with that choice, so it is upstream of the D-440 tag edits.
---

## 7. Operator boundary for the 1-band: one making-out beat (2026-12-18)

The operator clarified the early grouping:

- **1a `act.gaze`** — a look; display/flirt (like display).
- **1b `act.hand-brush`** — innocent touch; display/flirt, not an act.
- **1c `act.kiss` + 1d `act.neck` + 1e `act.hold` + 1f `act.touch.clothed` + 1g `act.grind.through-cloth`** — one combined **making-out** act/beat. Kiss can be combined with holding, clothed touch and grinding; 1d was meant as **making out / passionate kissing / necking**, not a separate "neck" act.
- The writer must receive **one making-out contract** covering the kiss, necking, holding, clothed touch and grinding. It must not receive five separate one-act contracts that stop after each gesture.

Current content still has seven separate 1-band act storylets, each with "One act, one beat" and per-gesture stop conditions. That is the writer-granularity problem in section 6. The combined making-out beat is the target content unit.

**Open:** is this combined making-out beat the **first true encounter act** (after the offer/acceptance and plan/route), or is it still pre-encounter foreplay with a later act as the first true act? Also decide whether the combined beat keeps code `1c` / retires 1d-1g, or gets its own first-rung code.
---

## 8. A shared pre-encounter group (operator, 2026-12-18)

The operator wants a whole group of pre-encounter beats: **flirt, display, compliments, damsel in distress** — and both the other man and the wife can draw from it somehow.

This should be its own content family, not scattered across `act.*`, `display.*`, `om.*`, and `wife.*`.

### Proposed group

**Group tag/name:** `content:pre` (family `pre.*`); subtype tags `pre:flirt`, `pre:display`, `pre:compliment`, `pre:damsel`, `pre:rescue`.

**Properties of every member:**
- no `ladder`, no `finish`, no `content:display` act classification (display is represented by `pre:display`, not the encounter-serving `isAct`);
- no `intimacy-step`;
- no scene open;
- no act budget/start-rung/finish promotion;
- playable before any encounter and can repeat across the evening;
- a pre-encounter writer contract, not the “One act, one beat” contract;
- facts that describe the pre beat (e.g. `pre-flirt`, `pre-compliment`, `pre-display`, `pre-damsel`/`pre-rescue`), not encounter facts.

### Subtypes and directions

| Subtype | Wife can draw | Other man can draw |
|---|---|---|
| **Flirt** | wife flirts with other | other flirts with wife |
| **Compliment** | wife compliments other | other compliments wife |
| **Display** | wife displays for other | other can respond / watch; a display is wife-side |
| **Damsel** | wife signals need/vulnerability; other rescues | other as rescuer; optionally other as damsel / wife rescues |
| **Rescue** | wife rescues other (if authored) | other rescues wife |

The group is shared; not every subtype needs to be symmetric. A display is naturally wife-side, and a damsel/rescue is naturally a pair. Per-subtype role variants let each side initiate the symmetric ones and participate in the asymmetric ones.

### Both draw, without the manager mixing them into acts

- Wife proposals: OwnPleasure goal aligns to flirt/compliment/display/damsel via authored tendency weights.
- Other-man proposals: PursueSex goal aligns to flirt/compliment/rescue.
- A subtype is a **pre-encounter beat**, not a ladder act; the manager must treat the group as pre-encounter serving and must not let an act open in its place.
- The group can be drawn on multiple times across the evening; subtype cooldowns prevent the same beat repeating back-to-back.
- The group does not replace the offer/acceptance + plan/route gate. It is the social/foreplay approach; the gate and the first true act come after.

### The writer contract

Each pre beat uses a **pre-encounter contract**, not the act contracts: e.g. a look, a flirt, a compliment, a display, a moment of need and rescue. It tells the writer this is before the encounter and not a sex act; no “this beat covers this act only”, no “the encounter continues” act grammar, no stop-at-completion per gesture.

### Open decisions

1. Does **making-out** (kiss/neck/hold/clothed touch/grind) belong to this pre group or is it the first true encounter act? The 1-band grouping in §7 says those five are one making-out beat; the pre group says flirt/display/compliment/damsel. These can be separate layers, or making-out can be the first true act.
2. Are flirt/compliment symmetric only, or do you want wife-damsel and other-damsel both?
3. Existing `display.*` storylets: move them into this group (`pre.display.*`) or tag them `content:pre` while keeping their IDs?
4. Does the group include the **offer/acceptance** or is that a separate layer? The group feeds the moment; the offer/plan gate still gates the encounter.
5. Should `pre` facts influence the offer/acceptance (e.g. enough flirting makes the proposition more likely), or are they descriptive only?

No content/code changed. This group is a design requirement under D-442; the existing 1-band act storylets remain as they are until the refactor.
---

## 9. Beat granularity: one making-out beat, not a kiss beat then a grind beat (operator, 2026-12-18)

The operator's point: currently the prose would be one beat of kissing, then the next beat of grinding. It should be possible for one beat to be **grinding, making out, hands all over each other** — all together.

The engine currently advances **one storylet per beat**. A storylet whose contract says "one act, one beat" stops at its act. So even if the 1c-1g storylets are grouped conceptually, the writer will still produce sequential beats unless the **storylet and contract** merge them into one.

### Target

- **One combined making-out storylet**, one beat. Its contract allows the kiss to become necking, hands on waist/hip, hands through clothing, grinding — one continuous make-out, not a sequence of stopped gestures.
- The writer contract must not say "this beat covers this act only"; it must say the make-out beat includes those actions as one flow and ends only when the whole make-out has played.
- **One code / one beat / one act-budget unit** for the making-out beat. No separate 1c, 1d, 1e, 1f, 1g storylet beats.
- The register variants (hesitant/hungry/performative) are variants of the **combined making-out** beat, not variants of each gesture.
- This is not merely a prose instruction: the **manager/selector** must select the combined storylet once; otherwise the next beat would ask for the next gesture again.

### Open decisions

- Is this combined making-out beat a **pre-encounter** beat in the pre group, or the **first true encounter act** after the offer/acceptance + plan/route?
- Which code does the combined beat take (clean first rung vs keep 1c and retire 1d-1g)?
- Should there be one make-out storylet with register variants, or a small set of pre-group variants (e.g. hesitant/hungry) which all cover the combined actions?

This is the difference between "these are one family" and "the writer writes them as one beat." The latter requires the content merge above.
---

## STATUS CHANGE — 2026-12-18: back to discovery

The operator: "you are solutioning too early without all the information."

This document is now a **discovery note**, not a settled design. The sections above are hypotheses and candidate shapes only. Do not implement from them until the discovery pass below is complete and the operator has confirmed the intended model.

**Engine research still to complete before proposing again:**
- inventory every pre-encounter/encounter storylet family (`act.*`, `display.*`, `om.*`, `wife.*`, `brief.*`, `discover*`, the `pre` candidates) with tags, initiators, roles, effects, contracts, gates, cooldowns and per-family tests;
- trace the actual paths for: first-time/nympho, reserved/low-desire wife, established affair, sanctioned/stag offer, watcher POV/trail/take/return, group encounters, and public/private encounters;
- map every consumer of `ladder`/`intimacy-step`/`content:display`/`isAct`/`ServesIntent`/`ServingAct`/D-294/D-399, `SceneBoundary`, `EncounterPhase`, `SceneBrief`/act budget/start-rung, finish/resolve, and the watcher path;
- read the current D-294/D-399/D-403/D-142/D-379 records against the current content; what was actually decided vs what was implemented.

**Operator input needed before a design is chosen:**
1. A plain-language intended **first encounter from arriving at the party to finish** — where flirt/display/compliment/damsel, offer/acceptance, plan/route, make-out, first sex act, and finish sit; and where the nympho's early acceptance fits.
2. The same sketch for an **established affair/repeat** and for the **watcher path**.
3. What the **shared pre-encounter group** should contain, how both wife and other man draw from it, whether it repeats, and what it should make happen.
4. What current behavior/content must be preserved and what can be removed or rewritten.

No code, content or pack change has been made. D-440 and D-441 remain subsumed and paused under this discovery.
---

**2026-12-18 — full rung audit added.** The ladder’s inconsistencies are catalogued in `D442-RUNG-AUDIT.md`: 29 codes / 30 base acts (7a duplicate), mixed gestures/bands/options/positions/pace, code-band vs intensity-band conflict at 6-8, 8g pace as top, 2c other-initiated, 2b shared with theme acts, one-act contracts and agenda:pursue tags. The operator's "what is a rung?" definition comes before any replacement model.
---

## 10. The ladder is writer guidance, not a mandatory sequence (operator, 2026-12-18)

The operator clarified the original purpose of the rung/ladder acts: they were a **guide for the LLM** to create encounters that are not repetitive, dry repeats — a picture of basic human sexuality and how an encounter can typically go. Reading the rungs and the steps in each rung, the activity's explicitness rises as intensity rises.

Consequences for the refactor:

- The rungs are **not a script** of 32 required acts. The one-act-per-beat storylet design is the current implementation, not the intent.
- The guide should let the writer compose a natural escalation and variation; the manager/state layer should not force a dry sequence of isolated rung acts.
- The apparent mixed content in the audit (gestures, body tiers, hand/oral options, positions, pace) is the guide's texture, not a defect in itself.
- Willingness/consent (D-443) still constrains what she will do; the guide does not override refusal/compromise. The guide describes how an encounter might go, not what she must do.
- Open: are the rung files reference guide text for the writer, still selectable beats, or both? Can one beat cover several rungs/positions? What does the engine select instead of a single rung act? How do the current codes/contracts/start-rung/act-budget/finish fit if the rungs are guidance?

This is the frame for evaluating all the earlier pre-encounter/group/make-out ideas. No code/content changed.
---

## 11. Scope cut (operator, 2026-12-18): too big at once

The operator: "This will be too big of a change at once, it barely works as it is. I do want gaze and brush out of encounter start; I do NOT want all acts being initiated by wife."

The full D-442 refactor (five phases, pre-encounter group, make-out merge, graded willingness, relayering agency) is **paused**. Immediate scope is limited to two corrections:

1. **Gaze and hand-brush out of encounter start** — no `intimacy-step`, no scene open from them; they must still be playable if possible. This is the D-440 requirement, delivered as a small content correction, not the full pre-encounter architecture.
2. **Stop all ladder acts being wife-initiated.** The target for the first slice must be one of:
   - A) other man initiates every ladder act for now; wife remains the willingness gate (smallest change, but wife cannot initiate sex acts in this slice);
   - B) both sides can initiate via mirrored/relative variants (the real fix; larger);
   - C) only the sex acts move to other-man initiation, while the wife's flirt/display content remains hers.

The act `initiator` and `intention` are both involved: current acts set `initiator: wife`, and the intention predicate/strength also reads `agent(wife).affect.arousal`. Changing only the initiator field without the intention would be incoherent. [code]

**Open for the operator before implementation:**

- Which initiator target (A/B/C) for the first slice.
- With gaze/hand-brush out, `act.kiss` becomes the first ladder act; should the first slice accept that, or also include a gate so the kiss does not open the encounter?
- Does the gaze/hand-brush correction keep them as display/flirt and playable (recommended), or remove them from play until the pre group exists?

No code/content changed in this scope cut.
---

**2026-12-18 — option A withdrawn.** The operator added: the wife must also be able to play flirt/proposition/follow and can initiate the whole encounter; the other man can as well. So the immediate scope is no longer "move all ladder acts to other-man initiation." It is either:
- gaze/brush out first, then the dual-initiation arc; or
- dual-initiation pre-encounter content first, then acts.
Current content is asymmetric (see D-443 §8). No code/content changed.
---

## 13. D-508 note (2026-12-20)

D-508 resolves the display-response precedence slice: a taken display is an exchange, not pair acceptance. The other
man must make his own `om.*` overture (`advance-started`) before contact can open. `PhysicalContact` and
`AcceptedAdvanceGate` enforce that consistently for ladder acts and non-ladder contact (including `om.touch`), and
`ServingAct`/D-294 is removed. This does **not** complete the broader D-442 pre-encounter content merge; it fixes the
selection/consent boundary only.

## 12. Slice 1 implemented (2026-12-18): 1a/1b no longer open the encounter

**Delivered [code/test]:** `ActRungs.OpensEncounter(code)` is the one predicate. `SceneBoundary` now skips 1a/1b for the pair opener and the group opener; `DramaStepOrchestrator.OpensEncounter(storylet)` uses the same predicate, so the plan's `SceneOpens` and the committed `scene-open` agree. `1c` is the first opening rung. [ActRungs.cs, SceneBoundary.cs, DramaStepOrchestrator.cs]

**What this slice is not:** `act.gaze` and `act.hand-brush` are still ladder acts, still write `intimacy-step`, still count as acts, and still have their one-act contracts. This is the **opening exclusion only**. The display/flirt reclassification and the D-440 removal from the ladder remain a later slice. The operator's earlier "no intimacy-step" wording was the larger slice; the implemented slice is smaller and was chosen because the engine barely works and the content fixtures depend on these acts.

**Tests:** `SceneBoundaryTests` 22/22, including the new `GazeAndHandBrush_PlayButDoNotOpenTheEncounter_KissOpensIt`. A targeted union of scene-opening/act-fixture classes was 77/78 with one unrelated `S4FailedActConsistencyTests` red (`act.bare-skin` exposure hard-ceiling, before the boundary path). Group/watcher/agent targeted classes had unrelated pre-existing/content reds (missing theme file, exposure setup, agent policy fixtures); none came from the changed opening predicate. No full suite run.

**Acceptance still owed:** a new session. No publish/restart was done.
---

**2026-12-18 — slice 2 content landed [code/content/test].** Gaze/hand-brush are now pre-encounter `content:flirt` beats and no longer write ladder codes (NoActCodes 1a/1b); `wife.flirt`, `wife.proposition`, `wife.follow-him`, `wife.lead` added with wife initiators; `om` mirrors tagged `content:flirt`; pack 1.9.140 (898). Limitation: D-294 act precedence and the wife's ladder-act utility still outrank the pre beats while acts are eligible; manager priority/pre-scene phase remains open. See D-443 §9 and `PreEncounterContentTests`.

**Final status (2026-12-24):** CLOSED/SUPERSEDED by D-447 and D-542; this document is historical.
