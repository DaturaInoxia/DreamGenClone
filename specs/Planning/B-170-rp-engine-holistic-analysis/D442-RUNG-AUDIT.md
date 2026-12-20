# D-442 rung audit — all ladder codes (2026-12-18)

**Status:** discovery evidence, not a proposed design. No content/code change.
**Operator direction:** all rungs need revisiting on a holistic, consistent approach.

## 1. Active ladder codes

`ActRungs.Order` lists 32 codes; 29 have base acts. `NoActCodes = 4a, 4b, 4d`. [code]

| Band | Base acts (each has hesitant/hungry/performative register variants unless noted) |
|---|---|
| **1** | 1a `act.gaze`, 1b `act.hand-brush`, 1c `act.kiss`, 1d `act.neck`, 1e `act.hold`, 1f `act.touch.clothed`, 1g `act.grind.through-cloth` |
| **2** | 2a `act.bare-skin`, 2b `act.undress`, 2c `act.show.him`, 2d `act.breast`, 2e `act.grind.bare` |
| **3** | 3a `act.manual.him`, 3b `act.manual.her`, 3c `act.manual.mutual` |
| **4** | 4c `act.grind.her` only (4a/4b/4d declared no-act) |
| **5** | 5a `act.oral.her`, 5b `act.oral.him` |
| **6** | 6a `act.oral.mutual`, 6b `act.penetrative.missionary` |
| **7** | 7a `act.penetrative.behind`, **7a `act.penetrative.bent-over`**, 7b `act.penetrative.standing` |
| **8** | 8a legs-up, 8b prone, 8c wall, 8d ride, 8e spoon, 8f lap, 8g pounding |

Current counts: 30 base acts on 29 ladder codes because **7a is used by two acts**. Each base act has register variants; 7a has eight files because both base acts have four. [code]

## 2. Structural inconsistencies found

### 2.1 A rung is four different things at once

The list mixes:

- **gestures/foreplay** (gaze, hand-brush, kiss, neck, hold, clothed touch, dry grind);
- **body escalation** (bare skin, undress, breast, bare grind);
- **parallel hand/oral variants** (manual him/her/mutual; oral her/him/mutual);
- **penetrative positions and one pace** (missionary, behind, bent-over, standing, legs-up, prone, wall, ride, spoon, lap, pounding).

A "rung" currently means all of these. The operator wants one consistent meaning before the content is reorganized. [code/content]

### 2.2 Code band and intensity band disagree at the top

`ActRungs.BandOf` reads the leading digit of the code, and `LadderPolicy` uses that band for the "cannot descend" rule. [code] But:

- 6b missionary, 7a behind/bent-over, 7b standing and all 8a-8g positions have **intensityBand 5-5** in content; they are not higher intensity than each other. [code/content]
- 8f lap -> 7a behind is treated as a **lower band** (`8 -> 7`) and would be denied as `ladder:down`, even though LadderPolicy's own comment names "lap -> behind -> bend over -> prone" as a **same-band lateral** example. [code]

So the current code digits order positions as if they were escalating bands, while their authored intensity is the same and the design text calls some of them lateral.

### 2.3 The top rung is "pounding", a pace

8g is `act.penetrative.pounding`; it is the ladder's **top code**, and `LadderPolicy` says once the top code has landed no further act is legal — the finish is next. [code] But 8g is described as "not a position but a pace"; it is the only pace act among a set of positions. The top of the ladder is therefore a pace, not a position or a clear final act.

### 2.4 Duplicate and shared codes

- **7a** is used by both `act.penetrative.behind` and `act.penetrative.bent-over`; the archive has 8 files under 7a (4 each). The code cannot distinguish the two. [code/content]
- **2b** is used by ladder `act.undress` and by the theme acts `fling.first-time` and `affair.meets-again` (non-ladder, different contracts). A code is not unique across families. [code/content]
- 4c is the only act in band 4; 4a/4b/4d are declared absent. [code]

### 2.5 One-act contract on every rung

Every ladder base act, including the 1-band and the 8-band positions, uses:

- "One act, one beat";
- "This beat covers this act only: show the act, then stop at its completion";
- stop condition "the act is on the page and finished". [code/content]

This is the writer-granularity problem: even where acts are related (kiss/neck/hold/touch/grind, or manual/oral variants), the writer is instructed to produce one and stop. Removing a tag does not change that.

### 2.6 Agency and cast — current content vs the design (operator correction, 2026-12-18)

- Current content sets all ladder base acts to **`initiator: wife`** with roles wife/other, except **2c `act.show.him`**, which is other-initiated. [code/content]
- That is **not** the intended agency model. The design (`ARCHITECTURE-V2` A-39 and `CONTENT-MIGRATION-PLAN` §10) makes the initiator **whichever of the pair holds the pursue intention**, with the partner's **willingness** checked from active state. The operator: "they were never meant to be wife initiated, there is supposed to be a willingness of what she is willing to do based on her active stats." [code/design]
- D-405 then changed the hand-brush contract to "her fingertips on his forearm / her hand on his arm" to match the wife-initiated payload — it preserved the agency regression in the direction of the action. [code/decisions]
- So the audit's "wife-initiated" observation is a **current-content defect/regression**, not a design constraint. Initiator/agency and willingness are separate axes and must be revisited together with the rung model.

### 2.7 Tags still say agenda:pursue

All base ladder acts currently carry `agenda:pursue`, `agenda:intimacy`, `ladder`, `content:om`. Earlier D-403 recorded that ladder acts should no longer carry `agenda:pursue`; the current content still does. Either the content/pack is stale relative to that record, or the record and content diverged. [code/content]

### 2.8 Early 1-band vs operator intent

Operator rulings now on record:

- gaze and hand-brush are flirts/display, not encounter acts;
- kiss can be combined with hold, clothed touch and grind;
- 1d was meant to be **making out / passionate kissing / necking**, not a separate neck act;
- the 1c-1g group is one combined **making-out** beat, and the writer currently writes them as separate acts.

This is one specific mismatch inside the larger rung inconsistency.

## 3. Questions that must be answered before a new rung model

1. **What is a rung?** Is it a sequential intensity step, or a **band** with parallel options inside it? The current content uses both meanings.
2. **Which acts are bands, which are options?** E.g. are manual him/her/mutual three options at one band, or a sequence? Are oral her/him/mutual options? Are all penetrative positions options at the same intensity band?
3. **What is the top?** Is the top a position, a finish, or a pace? If pounding is a pace, is it a rung or a modifier?
4. **Should positions be separate codes at all, or options inside a penetration band?** How should position changes be represented (D-426 position-change feature)?
5. **The 1-band:** gaze/hand-brush (flirt/display), 1c-1g (combined making-out), and what is the first true act? Is making-out pre-encounter or the first encounter act?
6. **Agency:** should the ladder remain wife-initiated, or should other-man/husband/group acts exist? Should wife and other man both draw pre-encounter beats?
7. **Contracts:** should every act remain one-beat/one-act, or should combined beats be first-class (e.g. making out, undress + touch, position change)?
8. **Code integrity:** how should duplicate 7a, shared 2b, and the 4a/4b/4d gaps be handled? Do we retire/recode, or move to a band+option model?
9. **Tags:** what is the current authoritative tag convention for ladder acts vs display/pre-encounter/approach? Resolve the agenda:pursue mismatch with D-403.
10. **What must be preserved** in the engine's behavior (act budget, start-rung, finish promotion, watcher, D-294, D-399) while the model changes?

## 4. Not done

This is an inventory and inconsistency report. No rung model, no grouping, no code/content changes have been decided. The operator's answer to the "what is a rung?" questions comes before design.

---

## 5. Operator correction — the ladder is writer guidance (2026-12-18)

The operator: "the rung and ladder acts were also just meant as a guide for llm to create encounters that are not repetitive dry repeats and just basic human sexuality and how an encounter can typically go; if you read the rungs and steps in each rung it does read that way, as intensity increases the activity explicitness increases."

This changes how sections 2-3 must be read:

- The rungs are a **guide to typical human sexuality and escalating explicitness**, not a mandatory 32-step sequence.
- The steps inside each rung describe possible unfoldings/variations (hands, body, sound, response, pacing). The apparent mix of gestures, body tiers, hand/oral options, positions and pace is the guide's content, not by itself a defect.
- The defect is the **implementation**: one storylet per rung, one act per beat, one-act/stop-at-completion contracts, fixed initiator, code-order/start-rung/act-budget machinery, and the manager selecting a single rung act. That makes the writer repeat dry discrete acts instead of using the guide to compose an encounter.
- The audit's code-technical findings (7a duplicate, 2b shared, 4a/b/d gaps, band/intensity mismatch) still matter **if** the rungs remain selectable codes. If the rungs become writer guidance, those may cease to be structural problems.
- The design is **not** to reorganize 32 rungs into a better fixed ladder. It is to decide what the rungs are for and who reads them. That is an open discovery question, not a settled answer.

No new model is proposed here.
---

## 6. Operator guide map vs current content (2026-12-18)

The operator's reading of the guide:

| Tier | Operator's reading |
|---|---|
| 1 | look, touch, kiss, making out |
| 2 | bare skin, undress, touch |
| 3 | hands (erogenous) |
| 4 | (not known by the operator as her orgasm) |
| 5 | oral sex |
| 6 | penetration |
| 7-8 | positions and pace |

Current content differs in two places:

- **Band 4** has exactly one active act: **4c `act.grind.her`** — "she grinds herself on his cock until she comes, bare, and he is not inside her — the finish that is hers, not his." [code/content] It writes `intimacy-step 4c`, not a terminal finish; the encounter continues. [code] The other band-4 codes, 4a/4b/4d, are declared no-act; the old handjob/fingering/two-hands content was moved to 3a/3b/3c (D-160). [code] So band 4 is not a full tier; it is a **leftover single her-orgasm act** in an otherwise retired band.
- **Band 6** is not only penetration: **6a `act.oral.mutual`** (both mouths at once) sits beside **6b `act.penetrative.missionary`**. [code/content] So mutual oral is a 6a act; penetrative missionary is 6b.

This is a mapping question, not a proposed regroup. Open: whether band 4 should remain a her-orgasm stage, be removed/moved, or become a finish/peak; and whether mutual oral belongs in band 5 (with oral) or band 6.
---

## 7. Operator's revised guide map (2026-12-18, supersedes section 6 reading)

The operator revised the guide:

| Tier | Reading |
|---|---|
| 1 | look, touch, kiss, making out |
| 2 | bare skin, undress, touch |
| 3 | hands on genitals |
| 4 | (not listed by the operator) |
| 5 | oral sex |
| 6 | penetration |
| 7 | positions |
| 8 | climax |
| 9 | (cuddle/clean-up — to confirm) |
| 10 | (cuddle/clean-up — to confirm) |

Current content differences:

- Current band 4 is only 4c `act.grind.her` (her grind-to-orgasm); no 4a/4b/4d. It is not a full tier. The operator's map leaves 4 unlisted.
- Current band 6 is 6a mutual oral + 6b missionary. The operator's "6 penetration" leaves mutual oral to place.
- Current band 7 is positions; current band 8 is positions plus 8g pounding (pace). The operator's 7 positions, 8 climax shifts the ending. The current 8g is not a climax finish family.
- No cuddle/clean-up/aftercare storylet was found in `content/drama/Storylet`; the current post-finish path is finishresolve/return, not cuddle/clean-up. [code/content]

**Open questions:**
1. Is 4 deliberately removed, or is a 4 missing? If removed, do the tiers stay numbered 1-3, 5-10 with a gap, or renumber?
2. Are 9 and 10 **cuddle** and **clean up** in that order?
3. Is "8 climax" one climax (his/her/both) or the terminal finish? Does the encounter end at 8 or continue through 9-10?
4. Where does mutual oral (6a) go: 5, 6, or stay as its own act?
5. Are 9-10 **part of the encounter guide** or post-encounter aftercare?
6. Does the guide end the encounter at climax and then cuddle/clean up, or can aftercare be separate beats after the finish?
---

## 8. Operator phase summary: flirting, foreplay, sex, climax, cleanup (2026-12-18)

The operator summarized the guide as five phases:

**flirting → foreplay → sex → climax → cleanup**

This is a different level from the rung list: the tiers are details inside the phases, not the structure. The current engine has no phase objects for these; it has rung acts, terminal finishes, and finish-resolve/return. [code]

Candidate reading of the operator's tiers into the phases (to confirm):

| Phase | Likely guide tiers |
|---|---|
| **Flirting** | 1 look/touch/kiss? plus the pre-encounter group (flirt/display/compliment/damsel) |
| **Foreplay** | making out, bare skin, undress, touch, hands, oral? |
| **Sex** | penetration and positions |
| **Climax** | 8 — one/both orgasms |
| **Cleanup** | 9-10 cuddle/clean up |

Open boundaries:

1. Does **flirting** end at first touch, at first intimate act, or at acceptance? Making out could sit in flirting or foreplay.
2. Is **oral sex** foreplay or sex? Where does **mutual oral** (6a) sit?
3. Are **positions** the sex phase itself (options within it), rather than separate rungs?
4. Is **climax** one orgasm (his / hers / both) and does it end the sexual encounter?
5. Is **cleanup** part of the encounter or post-encounter aftercare? No cuddle/clean-up content exists today.
6. What happens to current 4c her grind-to-orgasm — a mid-foreplay climax, a sex-phase event, or removed?
7. Does the guide keep the 1-10 tiers under phase names, or replace the tier list with phases?
---

## 9. Cleanup correction and author brainstorming (2026-12-18)

**Correction:** earlier audit sections said there was no cleanup content. That is wrong. Cleanup already lives in the `finishresolve` family: `finishresolve.body.clean` (wipes it off her body), `finishresolve.pussy.clean` (cleans up after a creampie), `finishresolve.facial.wipe`, and `finishresolve.return` (back beside the husband). What does **not** exist is a **cuddle/afterglow** beat. [code/content]

**Author opinion (brainstorm, not operator ruling):**

- The five phases are the right **narrative** frame; the rung list should become a writer's menu/examples inside them, not an engine-required sequence.
- Suggested mapping:
  - **Flirting**: pre-encounter social/display beats (look, display, compliment, damsel, approach, light touch); no encounter open.
  - **Foreplay**: making out, bare skin, undress, hands, oral. This is sustained physical sexual closeness before penetration.
  - **Sex**: penetration and positions.
  - **Climax**: the finish — his, hers, or both; `finish.him` and `finish.her` both exist. A her-orgasm like 4c can be a **nonterminal peak** rather than a phase.
  - **Cleanup/aftercare**: wipe/clean up, cuddle, dress, return. The cleanup half already exists in `finishresolve`; the cuddle half does not.
- Making out belongs at the **start of foreplay**, not flirting: it is sustained sexual contact, and it is the bridge into the encounter. If it stays in tier 1, the flirting/foreplay boundary moves with it.
- Oral is the main semantic fork: if "sex" means **penetration**, oral is foreplay/foreplay-height; if "sex" means **all genital sex**, oral starts the sex phase. The narrative phase does **not** have to match the engine's `crossed` fact (first genital contact), which counts a hand or mouth. My preference: **oral in foreplay, sex = penetration**, with the crossing fact kept separate.
- The phases should be **soft** descriptive directions. Only consent/willingness, place/exposure and the genuine boundaries are hard stops. A quickie may compress them; a slow encounter expands them; she may come in foreplay and continue.
- The architectural tension: if the rungs are guide-only, the manager still needs to select something. My tentative view is that the **phase + situation/intent** becomes the selected beat, and the writer composes one or more guide details within it — with willingness deciding what she will actually do. That is a larger shift than re-tagging acts and is not settled.
- The per-act single-initiator and one-act-beat model are separate defects; the phase model does not fix them by itself.