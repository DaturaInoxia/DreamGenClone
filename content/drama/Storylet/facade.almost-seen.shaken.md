---
kind: Storylet
entryId: facade.almost-seen.shaken
scope: Global
title: The game of almost-seen, and her heart is going
---

## Description
Her husband's head comes round and the display is gone by a hand's width — hers, not planned, and the near miss leaves her heart going. The shaken register: her tension and her guilt are what she is carrying out of it, and the room gets nothing to keep but her own fear.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-facade-exhibition/almost-seen.shaken)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension \u003E= 0","strength":"1 \u002B agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and exists(fact(\u0027displayed\u0027, {a: wife, b: other, what: \u0027facade.under-cover\u0027})) and not exists(fact(\u0027nearly-seen\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.tension / 100) \u002B 16 * (agent(wife).affect.guilt / 100) \u002B 8 * (agent(husband).affect.tension / 100), 0, 40)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact(\u0027nearly-seen\u0027, {a: wife, b: other, by: husband, what: \u0027her hand at her hem, and her hand was shaking\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(husband).affect.tension, 3)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The register is shaken: her husband\u0027s head comes round and her hand gets the hem down by a width, not by design, and the near miss goes through her like a shock \u2014 the breath she holds, the laugh that comes out half a beat late, the way she cannot look at the other man for a moment afterwards. He looks, the room is ordinary, and he turns back; she is the only one who knows how close it was, and the fear is still in her hands."],"mustNot":["physical contact between her and the other man","the husband seeing anything","the display acknowledged out loud","undressing","any sexual act"],"stopCondition":"Stop when he has looked and seen nothing, and the fear of it is still on her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
