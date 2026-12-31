---
kind: Storylet
entryId: display.kneel.daring
scope: Global
title: Display: She kneels where he will look
---

## Description
She kneels near the other man and stays there, the neckline deliberately left as it is, so that he has to look. The register is daring: the display is aimed, and her thrill and self-regard are the reason.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act kneel.daring; EROTIC-ARC PHASE 3 register 'daring')

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.unaware\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.daring\u0027}))","interest":"clamp(4 \u002B 24 * (agent(wife).affect.thrill / 100) \u002B 16 * (agent(wife).disposition.selfRegard / 100) \u002B 8 * (agent(wife).disposition.exhibitionism / 100) \u002B 6 * (agent(other).affect.arousal / 100) \u002B 4 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:witness","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel.daring\u0027, deniability: \u0027plain\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["The register is daring: she kneels near him and makes the angle a decision \u2014 the neckline left as it falls, the weight shifted onto the hip that shows the line of her thigh, the glance she gives him and does not take back. She knows he is looking, she wants him to, and she does not once pretend it was the way she knelt. No one touches anyone."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
