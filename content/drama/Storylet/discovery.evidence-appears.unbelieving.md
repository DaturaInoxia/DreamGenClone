---
kind: Storylet
entryId: discovery.evidence-appears.unbelieving
scope: Global
title: Evidence appears, and he will not believe it
---

## Description
Something physical turns up that should not be there â€” and he holds it and cannot make it mean what it means. The unbelieving register: his attachment and his conscience are the reason the evidence is not yet true.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-discovery/evidence-appears.unbelieving)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.attachment \u003E= 0","strength":"1 \u002B agent(husband).disposition.attachment"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and exists(fact(\u0027observed-interaction\u0027, {a: husband, b: wife})) and agent(husband).disposition.perceptiveness >= 45 and agent(husband).disposition.attentiveness >= 45 and (exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) or exists(fact(\u0027facade-held\u0027, {a: wife}))) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife}))","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.attachment / 100) \u002B 14 * (agent(husband).disposition.conscience / 100), 0, 36)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact(\u0027evidence-found\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","add(agent(husband).affect.guilt, 1)"],"contract":{"mustInclude":["Something physical turns up that should not be there and her husband is the one holding it: a glass, a door, a mark, a message. The register is unbelieving: he loves her and he is a fair man, so the thing in his hand is not yet what it is \u2014 he turns it over, finds the innocent reading, and hears himself doubting her. It is small enough to explain and he cannot quite explain it away."],"mustNot":["physical contact between anyone","undressing","any sexual act","the evidence being destroyed"],"stopCondition":"Stop when he has the evidence in his hands and has not let it be true.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
