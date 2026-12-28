---
kind: Storylet
entryId: discovery.evidence-appears.certain
scope: Global
title: Evidence appears, and settles it
---

## Description
Something physical turns up that should not be there â€” and it settles the question. The certain register: his self-regard and his assertiveness are the reason he holds the evidence and knows what he will do with it.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-discovery/evidence-appears.certain)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.selfRegard \u003E= 0","strength":"1 \u002B agent(husband).disposition.selfRegard"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and exists(fact(\u0027observed-interaction\u0027, {a: husband, b: wife})) and agent(husband).disposition.perceptiveness >= 45 and agent(husband).disposition.attentiveness >= 45 and (exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) or exists(fact(\u0027facade-held\u0027, {a: wife}))) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife}))","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.selfRegard / 100) \u002B 14 * (agent(husband).disposition.assertiveness / 100), 0, 36)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact(\u0027evidence-found\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","add(agent(husband).disposition.assertiveness, 1)"],"contract":{"mustInclude":["Something physical turns up that should not be there and her husband is the one holding it: a glass, a door, a mark, a message. The register is certain: it settles the question, and he is the man who holds it \u2014 his hand does not shake and he is already deciding what he will do. It is small enough to explain and he does not explain it away."],"mustNot":["physical contact between anyone","undressing","any sexual act","the evidence being destroyed"],"stopCondition":"Stop when he has the evidence and knows what it means.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
