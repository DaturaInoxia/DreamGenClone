
# D-441 — an encounter cannot just open; it needs a slip/conceal or an accepted offer and a meeting plan

**Status:** CLOSED — superseded by D-447 (2026-12-18) and D-542 (2026-12-24); the universal offer/acceptance/plan gate was removed. The implemented rule is D-447's path-aware accepted advance (established pair, formal `asked` + `desire-spoken`, display answered `taken`, or a band-1 immediate touch/kiss act); a plan is required only for a deferral or a place that cannot host the act.
**Date:** 2026-12-18. **Closed:** 2026-12-24 (D-542).

> **Closure note (2026-12-24).** This document is historical. The universal A+B gate it proposed was removed by D-447; D-441's open questions are closed with the gate. The accepted-advance path is accepted on session `1be74b5d` steps 3-5 (D-542). Do not restore the universal gate without a new operator ruling.

## Operator expectation

The encounter must not start because a ladder act was picked. It needs **a slip away or conceal**, or an **offer and acceptance then a plan to meet**. Playing the nympho wife should make the acceptance and timing **early**, not skip the decision and the move.

## What actually happened (session 241a8285)

Journal sequence: [journal]

| Step | Beat | Place | State |
|---|---|---|---|
| 3 | `display.kneel` | living-room | encounter closed |
| 4 | `om.flirt` (other man's approach) | living-room | encounter closed |
| 5 | `act.gaze` (**wife's** proposal; manager chose it) | living-room | **encounter opens** |
| 6 | `act.hand-brush` | living-room | encounter open |
| 7 | `act.grind.through-cloth` | living-room | encounter open |
| 8 | `brief.slip-away.hungry` | hot-tub | encounter already open |
| 9 | `conceal.watcher.trail` | hot-tub | encounter open |
| 10 | `act.gaze` | hot-tub | encounter open |
| 11 | `act.penetrative.lap` | hot-tub | encounter open |
| 12 | `finish.him` | hot-tub | encounter open |

Step 4's only offer is the other man's `om.flirt` (0.85); the wife's step-4 display 0.945 is excluded because she already acted that round. Step 5's proposals are the wife's `act.gaze` **1.906** and the other man's `om.leading-question` **0.85**; `om.proposition` was not chosen. There is no `asked`/accepted/plan fact before step 5. [journal]

The encounter opens because `SceneBoundary` opens on the first `intimacy-step` for the pair; there is no accepted-offer or plan condition. [code] The slip away is step 8, after the encounter already opened and after two acts in the living room.

The nympho wife's high own-pleasure/arousal makes her act proposals high, and D-294's serving act precedence lets a serving act outrank the approach. But the structural absence of an acceptance/plan gate is independent of her preset: any sufficiently aroused/eager wife can open the encounter on the first ladder act. [code]

## What is missing

The engine has pieces but no required sequence:

- `om.proposition` — an ask (`asked` / `desire-spoken` on a landed Disclosure check; `advance-refused` on a miss). [code/content]
- `wife.meet-me` — an arrangement, but **post-crossing**: requires `crossed` and writes `secret-meeting`; it is not the first-meeting path. [code/content]
- `brief.slip-away` — a route, currently selected after acts; it is not a pre-encounter gate. [journal/code]
- `fling.first-time` — requires `lovers-before` false and `desire-spoken`; the generic ladder acts do not require `desire-spoken`. [code/content]

There is no general **mutual-yes** plus **meeting plan/route** gate before the first encounter act.

## Proposed correction (after D-440 boundary)

1. **Pre-encounter fires (D-440):** gaze/hand-brush and whatever 1-band acts the operator identifies are flirt/foreplay, not ladder; no `intimacy-step`, no scene open.
2. **Offer/acceptance:** a real approach offer (other man or wife) and an answer. The existing `om.proposition` is the natural first-meeting offer; `wife` offer variants may be needed. A declined/deferred ask is a real answer.
3. **Plan/route:** after acceptance, a plan to meet or a slip-away/conceal/private route. For an eager nympho the plan can be immediate (“now, the hot tub”), but it must be a beat/fact, not skipped.
4. **Encounter opens only after:** the accepted offer and the plan/route (or a conceal/slip ready state). Only then may the first real encounter act write `intimacy-step` and open the scene.
5. **Manager/phase:** acts must not be serving/openable while the encounter is only pre-acceptance, or D-294 will keep outranking the offer. This likely narrows D-294 for the pre-scene (D-399), and needs its own operator ruling.

The gate owner is the phase/selection layer, **not** a new fallback in `SceneBoundary` alone: if the manager still proposes the act, SceneBoundary cannot tell whether it was accepted. The fix must prevent the act proposal or make the first-sex acts require the acceptance/plan facts.

## Open questions

1. Is the route required **in addition to** acceptance, or is **either** slip/conceal **or** accepted offer+plan sufficient?
2. Should the offer be the other man's `om.proposition`, the wife's offer, or either?
3. What state proves acceptance — reuse `asked`/`desire-spoken`, or add a mutual `meet-agreed`/`encounter-ready` fact?
4. Should public sex ever be possible after acceptance, or must the plan/route make it private/concealed?
5. For the nympho wife, how many beats is “early”? One acceptance beat plus one plan/route beat is the proposed minimum.
6. For D-440, which 1-band acts are pre-encounter, and what is the first encounter act?

## Not done

No content, code, pack or session change in this pass. Current sessions still open the encounter on the first ladder act.
## Completion of the sequence audit (2026-12-18)

The facts confirm the gap: [journal]

- Step 3: `displayed` (wife's display); no offer.
- Step 4: `courted` (other man's approach); no `asked` / `desire-spoken` / accepted.
- Step 5: `act.gaze` lands, the **encounter-frame** is written, and `scene-open` scene 1 is created for the wife/other pair; the pair are still in the living-room. No acceptance or plan precedes it. The other man's `om.leading-question` (0.85) loses to the wife's `act.gaze` (1.906).
- Step 6: `act.hand-brush` (1b); no offer.
- Step 7: `act.grind.through-cloth` (1g); `mutual-engagement` appears only here, after the encounter opened at step 5.
- Step 8: `brief.slip-away` moves the pair to the hot-tub; this is the first private route.
- Step 9: watcher trail; steps 10-12: acts/finish.

So the sequence is **display → approach → gaze → touch → grind → slip-away → sex**, with the encounter already open at the gaze. That is exactly the operator's complaint: joining the party, seeing a man, grinding him, taking him to the tub and having sex in the first minutes, with no accepted offer or plan.

The nympho presets (`wife.uninhibited`, `sexself.high-libido`) raise the wife's own-pleasure/arousal, which makes the early act proposals high; they do not create the missing gate. An eager wife should accept quickly, then the plan/route can be immediate; fast is not the same as skipped.
## Brief stage versus open scene (operator observation, 2026-12-18)

The operator's model was: the encounter starts at `brief.slip-away` and is **2 sex-act beats + finish** (a quicky). That is the **brief stage**, not the engine's whole open scene.

In `dc4505d7`: [journal]

- `scene-open` at step 5 (`act.gaze`, living room); `scene-close` at step 11 (`finish.him`) — **7 open-scene beats**.
- The brief stage after the slip is steps 7-11: slip-away, watcher trail, `act.penetrative.legs-up`, `act.penetrative.lap`, finish — **2 sex acts + finish** plus the slip and watcher beats.
- The pre-slip steps 5-6 (`act.gaze`, `act.grind.through-cloth`) are facade acts but are still inside the open scene.

In `241a8285`: the open scene is steps 5-12 (**8 beats**); the post-slip brief is steps 8-12, with the current classifications showing acts at 10 (`act.gaze`) and 11 (`act.penetrative.lap`) then finish 12. If gaze is removed as an act (D-440), the brief's act count drops unless the brief's two acts are otherwise staged. [journal]

The `actBudget: 2` on the brief frame matches the operator's **two sex acts**; it is the brief's act budget (a promotion point, not a hard cap). The engine's open-scene count was never 8 sex acts; it was 8 beats including the facade lead-in. Your mental model is correct for the brief stage. The D-441 gate is what makes the open scene begin where the operator expects.
## Consequence of a classification-only fix (2026-12-18)

The operator asked: if gaze and hand-brush are removed from the ladder but kiss 1c remains the next ladder act, would kiss simply start the encounter at step 5?

**Yes, mechanically.** The encounter opens on the first `intimacy-step`; if kiss is the first remaining ladder act and there is no acceptance/plan gate, kiss would write `intimacy-step` and open the encounter at the earliest opportunity (step 5 in this sequence). The bug would move from gaze to kiss, not disappear.

That means the fix needs both layers:

1. **D-440 classification:**
   - gaze and hand-brush remain **playable pre-encounter flirt/foreplay** — do not delete them from the content;
   - no `ladder` tag, no `intimacy-step`, no scene open;
   - they need a pre-encounter goal/alignment so the manager still proposes them; removing the tag alone could drop their utility.
2. **D-441 gate:**
   - the first real encounter act — whichever rung the operator defines, kiss 1c or later — must not be proposed/open until the offer/acceptance and plan/route gate has passed;
   - otherwise the first remaining ladder act opens the encounter at step 5 anyway.

So it is partly the actual issue and partly not: **yes**, classification-only would make kiss the first act; **no**, that is not sufficient, because the missing offer/acceptance/plan gate is the other half. For the nympho, the acceptance and plan can be fast, but kiss/acts still cannot open the encounter before them.
**2026-12-18 — superseded as a patch by D-442.** The acceptance/plan gate is still required but is part of the pre-encounter/encounter separation refactor. See D442-PRE-ENCOUNTER-REFACTOR.md.

**Final status (2026-12-24):** CLOSED/SUPERSEDED by D-447 and D-542; this document is historical.
