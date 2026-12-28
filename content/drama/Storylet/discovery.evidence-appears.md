---
kind: Storylet
entryId: discovery.evidence-appears
scope: Global
title: Evidence appears
---

## Description
Something physical turns up that should not be there: a glass where none should be, a door left unlocked, a mark on the sill, her phone face-up with a message on it.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-discovery/evidence-appears)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"1 \u002B agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and exists(fact(\u0027observed-interaction\u0027, {a: husband, b: wife})) and agent(husband).disposition.perceptiveness >= 45 and agent(husband).disposition.attentiveness >= 45 and (exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) or exists(fact(\u0027facade-held\u0027, {a: wife}))) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027watch-response\u0027, {a: husband}))","interest":"clamp(6 \u002B 12 * (agent(husband).affect.jealousy / 100) \u002B 10 * (agent(husband).affect.tension / 100) \u002B 8 * (location(wife).privacy / 100), 0, 30)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact(\u0027evidence-found\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Something physical turns up that should not be there and her husband is the one holding it: a glass, a door, a mark, a message. It is small enough to explain and he does not explain it away."],"mustNot":["physical contact between anyone","undressing","any sexual act","the evidence being destroyed"],"stopCondition":"Stop when he has the evidence in his hands.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
