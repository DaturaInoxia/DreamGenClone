---
kind: Storylet
entryId: facade.almost-seen
scope: Global
title: The game of almost-seen
---

## Description
Her husband's head comes round - and the display is gone by the time his eyes arrive. The room does not know, and she knows how close it was.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-facade-exhibition/almost-seen)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"1 \u002B agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027facade.under-cover\u0027})) and not exists(fact(\u0027nearly-seen\u0027, {a: wife, b: other}))","interest":"clamp(8 \u002B 16 * (agent(wife).affect.thrill / 100) \u002B 10 * (agent(husband).affect.tension / 100) \u002B 8 * (agent(wife).need.validation / 100), 0, 40)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact(\u0027nearly-seen\u0027, {a: wife, b: other, by: husband, what: \u0027her hand at the hem of her dress\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["Her husband\u0027s head comes round and the display is gone by the time his eyes arrive: her hand at her hem, her knees together, her attention on someone else. He looks, the room is ordinary, and he turns back."],"mustNot":["physical contact between her and the other man","the husband seeing anything","the display acknowledged out loud","undressing","any sexual act"],"stopCondition":"Stop when he has looked and seen nothing.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
