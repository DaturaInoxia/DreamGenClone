---
kind: Storylet
entryId: discovery.near-catch
scope: Global
title: The near-catch
---

## Description
He almost walks in on them: a hand on the door, a voice in the hall, the latch moving - and the moment passes with nothing seen.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-discovery/near-catch)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"1 \u002B agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and not exists(fact(\u0027near-discovery\u0027, {a: husband, b: wife, how: \u0027heard\u0027})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife}))","interest":"clamp(8 \u002B 14 * (agent(wife).affect.thrill / 100) \u002B 10 * (agent(wife).affect.tension / 100) \u002B 8 * (agent(husband).affect.tension / 100), 0, 36)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact(\u0027near-discovery\u0027, {a: husband, b: wife, how: \u0027heard\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["He almost walks in on them: a hand on the door, a voice in the hall, the latch moving. They stop, the room holds, and the moment passes with nothing seen - and both of them know how close it was."],"mustNot":["physical contact beyond what already happened","undressing further","any sexual act","him actually seeing them","the door opening"],"stopCondition":"Stop when the near-catch has passed and nothing was seen.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
