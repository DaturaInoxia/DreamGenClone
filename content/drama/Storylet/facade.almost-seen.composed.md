---
kind: Storylet
entryId: facade.almost-seen.composed
scope: Global
title: The game of almost-seen, and she never lost her nerve
---

## Description
Her husband's head comes round and the display is already gone — put away in time, by a woman who knew it was coming. The composed register: her confidence and her self-regard are the reason the near miss is a game she is winning, and the room gets nothing to keep.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-facade-exhibition/almost-seen.composed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence \u003E= 0","strength":"1 \u002B agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027facade.under-cover\u0027})) and not exists(fact(\u0027nearly-seen\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.confidence / 100) \u002B 16 * (agent(wife).disposition.selfRegard / 100) \u002B 8 * (agent(husband).affect.tension / 100), 0, 40)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact(\u0027nearly-seen\u0027, {a: wife, b: other, by: husband, what: \u0027her hand already at her hem when his head turned\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, 3)","add(agent(wife).affect.confidence, 1)"],"contract":{"mustInclude":["The register is composed: her husband\u0027s head comes round and the display is already gone \u2014 her hand at her hem, her knees together, her attention on someone else \u2014 and she is not flustered, because she was ready for him to look. Show the near miss as a game she is winning: the easy answer, the sip of her drink, the small amusement she does not let onto her face while he turns back. He has seen nothing, and she knows exactly how close it was."],"mustNot":["physical contact between her and the other man","the husband seeing anything","the display acknowledged out loud","undressing","any sexual act","any tremor, held breath or flinch that would give her away"],"stopCondition":"Stop when he has looked and seen nothing, and she has not given herself away.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
