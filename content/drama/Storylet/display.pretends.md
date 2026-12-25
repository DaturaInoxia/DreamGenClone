---
kind: Storylet
entryId: display.pretends
scope: Global
title: Display: He watches and gives no sign
---

## Description
She displays in the husband's sight, believing him unaware or not looking; he sees everything and his face does not change. She never catches him watching.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act pretends)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and present(husband) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and (exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) or agent(husband).disposition.attentiveness \u003E= 40) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027pretends\u0027}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 10 * (agent(other).affect.arousal / 100) \u002B 8 * (agent(other).need.attention / 100) \u002B 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:knowledge-pretends","display:witness","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027pretends\u0027, deniability: \u0027deniable\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["She displays for the other man; the display is aimed at him. It stays deniable - anyone else in the room sees only the surface - and she does not notice who is watching her."],"mustNot":["physical contact between her and the other man","the husband giving any sign that he saw","the husband leaving the room","the wife catching him watching","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; the beat may close on his brief answer to it (a look, a step closer, a change in how he watches) - nothing further follows in this beat: no exchange beyond that answer.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
