---
kind: Storylet
entryId: display.upskirt.unaware
scope: Global
title: Display: Her skirt rides up, and she does not notice
---

## Description
She shifts on the seat and her skirt rides up so that the other man sees the bare inside of her thigh, and she carries on talking. The register is unaware: she has not looked down, and the glimpse is his, not hers.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act upskirt.unaware; EROTIC-ARC PHASE 3 register 'unaware')

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and present(husband) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.unaware\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.daring\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.showpussy\u0027}))","interest":"clamp(4 \u002B 24 * (1 - agent(wife).disposition.attentiveness / 100) \u002B 14 * (agent(wife).affect.intoxication / 100) \u002B 8 * (agent(wife).disposition.exhibitionism / 100) \u002B 6 * (agent(other).affect.arousal / 100) \u002B 4 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","theme:exhibitionism","theme:public-facade"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.unaware\u0027, deniability: \u0027deniable\u0027, aim: \u0027incidental\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(wife).affect.arousal, 1)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["The register is unaware: she shifts on the seat, tucks one leg under her, leans forward for her drink \u2014 ordinary movements, made because she is comfortable \u2014 and the skirt rides up and stays up, giving him the bare inside of her thigh, and she does not look down and does not know. No panties are shown: the view is only her thigh. Show her talking, absorbed, at ease; show the glimpse arrive without her handing it over; and let only he notice."],"mustNot":["physical contact between her and the other man","the husband seeing the display","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the display has been seen by him and has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
