---
kind: Storylet
entryId: display.kneel
scope: Global
title: Display: She kneels where he can look
---

## Description
She kneels near the other man, near enough to be looked at, and lets him look: the neckline falls open and shows him the tops of her breasts; the hem rides up the outside of her thigh, and she does not pull either back. The register is plain — not a flash and not quite an accident: she never arranges the view, and it could have been only the way she knelt.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act kneel)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and (agent(wife).disposition.exhibitionism \u003E= 40 or agent(wife).affect.thrill \u003E= 45) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.unaware\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.daring\u0027}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 10 * (agent(other).affect.arousal / 100) \u002B 8 * (agent(other).need.attention / 100) \u002B 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:witness","display:knowledge-knows-she-does-not","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel\u0027, deniability: \u0027plain\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["The register is plain: she kneels near him, near enough to be looked at, and lets him look \u2014 the neckline falls open and shows him the tops of her breasts; the hem rides up the outside of her thigh, so there is something concrete for him to look at, and she does not tug the top or the skirt back into place. It could have been only the way she knelt, and it is aimed at him; no one touches anyone."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; the beat may close on his brief answer to it (a look, a lifted glass, a shift in how he watches) - nothing further follows in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
