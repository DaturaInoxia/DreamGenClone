---
kind: Storylet
entryId: brief.return-composed
scope: Global
title: She comes back as if nothing happened
---

## Description
She walks back into the room where her husband is and picks her evening up where she left it: the same glass, the same ease, no explanation offered.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/return-composed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.validation \u003E= 0","strength":"1 \u002B agent(wife).need.validation"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(husband) and exists(fact(\u0027slipped-away\u0027, {a: wife})) and not exists(fact(\u0027returned-composed\u0027, {a: wife}))","interest":"clamp(6 \u002B 10 * (agent(wife).need.validation / 100) \u002B 8 * (agent(wife).affect.confidence / 100) \u002B 6 * (agent(wife).affect.thrill / 100), 0, 30)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027returned-composed\u0027, {a: wife, b: husband, what: \u0027composed\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.confidence, 2)"],"contract":{"mustInclude":["She comes back into the room where her husband is and takes up her evening again: a word to whoever she left, her glass, her place. Her face gives nothing away and nobody asks her where she was."],"mustNot":["physical contact with anyone","the husband noticing anything wrong","undressing","any sexual act"],"stopCondition":"Stop when she is back in the room and her husband has not noticed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
