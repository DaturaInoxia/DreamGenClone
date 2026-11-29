---
kind: Storylet
entryId: display.kneel
scope: Global
title: Display: She kneels where he can look
---

## Description
She kneels near the other man, close enough to be looked at, and lets him look: a display she does not hide and does not announce.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act kneel)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and (not sees(husband, wife) or hidden(wife)) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and (agent(wife).disposition.exhibitionism \u003E= 40 or agent(wife).affect.thrill \u003E= 45) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel\u0027}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 10 * (agent(other).affect.arousal / 100) \u002B 8 * (agent(other).need.attention / 100) \u002B 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027kneel\u0027, deniability: \u0027plain\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.arousal, 2)","add(agent(other).affect.arousal, 4)"],"contract":{"mustInclude":["She kneels near him and the line of her top or her skirt changes as she does - the neckline dropping, the hem riding up her thigh - so there is one concrete thing to look at; it could have been only the way she knelt, and it is aimed at him. No one touches anyone."],"mustNot":["physical contact between her and the other man","the husband seeing the display","the display acknowledged out loud between them","public nudity","[hard] a stranger watching"],"stopCondition":"Stop when the display has been seen by him and has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
