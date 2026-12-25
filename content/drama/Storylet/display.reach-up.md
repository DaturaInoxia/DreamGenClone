---
kind: Storylet
entryId: display.reach-up
scope: Global
title: Display: Reaching up, the clothes give
---

## Description
She reaches up for something, and the movement travels through whatever she is wearing: a shirt lifts off the waist, a dress or skirt rides up the thigh, a top draws tight and shows the underside of a breast. Whichever outfit she has on, the reach gives the other man a glimpse of bare skin he was not being shown a moment before.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act reach-up)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and (agent(wife).disposition.exhibitionism \u003E= 40 or agent(wife).affect.thrill \u003E= 45) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027reach-up\u0027}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 10 * (agent(other).affect.arousal / 100) \u002B 8 * (agent(other).need.attention / 100) \u002B 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:witness","display:knowledge-knows-she-does-not","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027reach-up\u0027, deniability: \u0027plain\u0027, aim: \u0027incidental\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["She reaches up for something, and the movement makes her clothes give \u2014 a shirt lifts off the waist, a dress or skirt hem rides up the thigh, a top or bodice draws tight across the chest \u2014 showing a stretch of bare skin that fits what she is wearing; the other man is the one who can see it."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; the beat may close on his brief answer to it (a look, a lifted glass, a shift in how he watches, a step away) - nothing further follows in this beat: no exchange beyond that answer, no bottle handover, no new arrival.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
