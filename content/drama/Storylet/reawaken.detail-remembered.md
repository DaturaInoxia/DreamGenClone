---
kind: Storylet
entryId: reawaken.detail-remembered
scope: Global
title: He remembers a detail nobody else does
---

## Description
The other man brings up something small and specific about her that nobody else in the room has kept: a thing she said once, the way she takes her coffee, the name of a place.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act wife-reawakening/detail-remembered)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.intimacy \u003E= 0","strength":"1 \u002B agent(other).need.intimacy"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(other) and present(wife) and together(other, wife) and exists(fact(\u0027attention-taken\u0027, {a: wife, b: other})) and not exists(fact(\u0027admired-detail\u0027, {a: other, b: wife}))","interest":"clamp(6 \u002B 14 * (agent(other).need.intimacy / 100) \u002B 10 * (agent(wife).affect.thrill / 100) \u002B 6 * (agent(wife).need.validation / 100), 0, 32)","tags":["agenda:attention-seeking","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027admired-detail\u0027, {a: other, b: wife, what: \u0027something she said once, kept\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 4)","add(agent(wife).affect.confidence, 4)"],"contract":{"mustInclude":["He brings up something small and specific about her - a thing she said once, the way she takes her coffee, the name of a place - and he is right about it. It is not flattery: it is proof that he was paying attention, and she is caught by it."],"mustNot":["physical contact between them","undressing","any sexual act","a compliment about her looks alone"],"stopCondition":"Stop when the detail has landed and she has answered it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
