---
kind: Storylet
entryId: brief.lie-where
scope: Global
title: The lie about where she was
---

## Description
Her husband asks where she got to, and she answers with a place she was not: the laundry, the phone, the garden. He believes it.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act brief-disappearance/lie-where)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt \u003E= 0","strength":"1 \u002B agent(wife).affect.guilt"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(husband) and together(wife, husband) and exists(fact(\u0027returned-composed\u0027, {a: wife}))","interest":"clamp(6 \u002B 12 * (agent(wife).affect.guilt / 100) \u002B 8 * (agent(wife).affect.confidence / 100) \u002B 6 * (agent(husband).affect.tension / 100), 0, 32)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027lying-to-husband\u0027, {a: wife, b: husband}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Her husband asks where she got to and she gives him a place she was not. The answer is short, ordinary and said without a stumble; he takes it and the conversation moves on."],"mustNot":["physical contact with anyone","the husband doubting her","undressing","any sexual act"],"stopCondition":"Stop when the lie is told and believed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
