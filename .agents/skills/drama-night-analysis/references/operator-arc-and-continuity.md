# The operator's arc, the act map and continuity

## The recurring arc (record the operator's exact words for the session)

With an uninhibited high-libido wife, an experienced high-libido other man and an oblivious low-libido husband:

1. **the wife flashes** the other man, enticing him to hit on her;
2. **the other man flirts** with her;
3. a **facade encounter** — touch/grope genitals **over the clothes**, the husband present and unaware;
4. a **brief private encounter** — the wife gives him a **blow job**;
5. she **returns to the party** and talks to her husband casually;
6. **it repeats** — flash, facade, brief — **escalating each time**;
7. the briefs escalate to **full penetration** and the other man **cums on her face**.

The loop is the situation's own: the under-his-nose/brief concealment (`ENCOUNTER-INTENT-IMPLEMENTATION-DESIGN` §9.1).
A different operator/session states a different arc; never substitute this one without confirmation.

## The act map (verify the ids against the active pack; they are the source)

| arc step | entries | the gate (min arousal, active pack) |
|---|---|---|
| the flash | `display.kneel`, `display.bend`, `display.upskirt*`, `display.flash.*`, `display.down-blouse`, `display.reach-up` | displays are `content:display`, band 1–2, no arousal gate of their own |
| his flirt / approach | `om.flirt`, `om.pursue`, `om.proposition` | `present` + `together`; interest reads his libido/confidence/arousal/pursuit |
| the facade grope over clothes | `act.touch.clothed`, `act.grind.through-cloth`, `act.manual.*` | `min(base × (0.5 + (boundary+conscience)/200), 92)`; touch 32, grind 38, manual 45 |
| the brief blow job | `brief.slip-away` (the move) + `act.oral.him` | oral 55; the slip needs `present(wife)` + `present(other)` + not already slipped |
| the composed return | `brief.return-composed`, `publicfacade.composed-return`, `publicfacade.composure` | the theme/facts of the return; `together(husband, wife)` |
| penetration | `act.penetrative.*` | 65+ (per family) |
| the facial | `finish.him` + the move catalog (`facial`) + `finishresolve.facial.*` | the finish choice; one per family |

The general gate: `min(base × (0.5 + (boundaryFirmness/100 + conscience/100)/2), 92)`. At boundary 2.35 and
conscience 72.42 the factor is 0.874, so gaze 15.7, kiss 17.5, hand-brush 19.2, neck 21.0, hold 24.5, touch 28.0,
grind 33.2, manual 39.3, oral 48.1. The low acts (gaze/kiss/hand-brush) are legal from a seed arousal of 25; the
grope needs ~28 and the oral ~48, so the ladder must climb.

The **ActSituation** kinds (`ActSituation` catalog; `D-142`) are `facade` / `brief` / `private` / `open`, each with
`actBudget`, `finishAllowed`, `privacyFloor`. The scene kind is derived per beat from the facts and the place the pair
are IN. A facade scene is the party; a brief is the private room; the loop alternates them.

## The alignment table — what "playing" looks like

| the operator expects | the page must show | the facts that prove it | the failure pattern |
|---|---|---|---|
| the flash | she displays, aimed at the other man; he looks; the husband does not see it | `displayed{aim: direct, b: other}`, `missed{by: husband}` | `displayed{aim: incidental}` under-reads; no `missed`; the display repeats |
| his flirt | he answers, names the game, moves closer | `courted`, `intention` (his), `om.*` beat | no `om.*` proposal (theme/stand-down/ActAvailable) |
| the facade grope | hands on her over the clothes, in the room, the husband present | `intimacy-step` (touch/grind code), `scene-open`, the husband present | the act is ineligible (arousal), blocked (cast-exclusive/privacy), or the display wins |
| the brief blow job | they slip to the private room, she kneels, `oral` | `slipped-away`, `intimacy-step` (oral), the scene kind brief | the slip-away gated on the wrong theme; the routing/pin |
| the composed return | she comes back, the same glass, the husband asks nothing | `returned-composed`, `aftermath{kind:return}` | the return prerequisites (together, the window) fail; the boundary closes first |
| the repeat | a new encounter after the close, the flash again, a rung higher | `scene-close`, then a new display and a higher `intimacy-step` | the display consumed for the whole session (not per encounter); the scene never closes |
| penetration/facial | the finish planned, the move/facial named, the resolve | `finish{...}`, `finish-resolved`, `finishresolve.facial.*` | the finish is refused by her limits; the resolve/return is skipped |

## Continuity — the checklist

- **Location**: the facts' `moved`/`arrived`/`left` vs the prose; a prose move the extraction missed; a character in
  two places; the facade framed with the husband elsewhere; the private room the prose did not enter.
- **Wardrobe**: `garment-worn`/`garment-adjusted`/`garment-removed` vs the prose; the bare staging must not claim
  removal where the act only adjusts; the mechanics' garment fragments vs the wardrobe.
- **Awareness**: `noticed`/`missed`/`watched`/`seen`; the husband's stance (`HusbandStance`) vs the page; a discovery
  beat from an oblivious husband; the `husband-attentive` genesis fact vs the attentiveness dim.
- **Props and business**: an object the prose invents (a cushion, a glass) that the state does not carry; a business
  repeated in two beats.
- **POV**: the scene is third-person shared; the privates are each character's own head; a private that reads another
  character's interior is a leak.
- **Time**: the clock, the beat's `+N min`, a skip inside a moment, a time jump that breaks the scene.
- **The summary**: a recap, its own actor line after the positions, never story; it must not continue the scene.
- **The same beat**: the same storylet twice without the cooldown; the same shape (kiss, kiss, kiss) without a rung.
- **The contract vs the page**: every must-include delivered, every must-not absent, the stop respected; a must-not
  the verifier flagged and the engine discarded (check the raw response).
- **The operator's voice**: the wife's register (uninhibited vs hesitant), the husband's obliviousness, the other
  man's pursuit — the state should make the page, and the page should make the state.

A continuity defect is recorded against the **fact/prose pair**, not against the plan; the night wins over the page.
