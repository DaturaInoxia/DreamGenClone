---
kind: Storylet
entryId: display.unaware
scope: Global
title: Display: He does not see it
---

## Description
She displays for the other man while the husband is present but absorbed elsewhere: his attention is on the room, the phone or the conversation, and the display is concealed from him by the moment itself.

## Source
- generated: DISPLAY-ACTS (operator request 2026-11-21) (exhibitionism focus act unaware)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and together(wife, other) and present(husband) and (location(wife).privacy \u003E= 20 or dyad(wife, other).concealment \u003E= 20) and count(fact(\u0027displayed\u0027, {a: wife, b: other, deniability: \u0027plain\u0027})) \u003E= 1 and agent(husband).disposition.attentiveness \u003C= 39 and not exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027unaware\u0027}))","interest":"clamp(6 \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 10 * (agent(other).affect.arousal / 100) \u002B 8 * (agent(other).need.attention / 100) \u002B 6 * (dyad(wife, other).concealment / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","display:knowledge-unaware","display:witness","theme:exhibitionism"],"checks":[],"effects":["fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027unaware\u0027, deniability: \u0027deniable\u0027, aim: \u0027incidental\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 1)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["She shows the other man something she would not show in front of her husband; the display is for him and is never announced."],"mustNot":["physical contact between her and the other man","the husband seeing the display","the display acknowledged out loud between them","public nudity","a stranger watching"],"stopCondition":"Stop when the other man has seen the display and it has passed; nothing follows it in this beat.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
