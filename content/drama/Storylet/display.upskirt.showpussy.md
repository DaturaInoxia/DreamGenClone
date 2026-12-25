---
kind: Storylet
entryId: display.upskirt.showpussy
scope: Global
title: Display: Nothing under the skirt
---

## Description
She has prepared for this: her panties are already gone, and when she lets the skirt ride up there is nothing between him and her bare pussy. The register is unmistakable — she holds it for him, and he knows she did it on purpose.

**Audience (operator, 2026-12-25):** the bare flash is allowed in front of the party; the explicit-nudity audience gate (`display_safe_audience`) is removed from the precondition.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act upskirt.showpussy)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027deniable\u0027})) \u003E= 1 and (exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt\u0027})) or exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.unaware\u0027})) or exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.daring\u0027}))) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.showpussy\u0027})) and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027flash.pussy\u0027}))","interest":"clamp(4 \u002B 28 * (agent(wife).disposition.selfRegard / 100) \u002B 14 * (agent(wife).affect.thrill / 100) \u002B 8 * (agent(wife).disposition.exhibitionism / 100) \u002B 12 * (agent(other).affect.arousal / 100) \u002B 8 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:explicit-nudity","display:witness","theme:exhibitionism","theme:public-facade"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027upskirt.showpussy\u0027, deniability: \u0027unmistakable\u0027, aim: \u0027direct\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["The register is unmistakable: she has prepared for this \u2014 she may have taken her panties off before the beat (in the bathroom, under the table, or while he was not looking), and now she lets the skirt ride up and shows him her bare pussy. There is nothing under the skirt; she holds it for him long enough to be seen, and he knows it is on purpose: no accident, no \u0027could have been the way I sat\u0027. No one touches anyone."],"mustNot":["physical contact between her and the other man","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
