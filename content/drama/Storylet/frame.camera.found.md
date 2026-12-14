---
kind: Storylet
entryId: frame.camera.found
scope: Global
title: He watches it back
---

## Description
Surfaces the `recorded` fact's consequence: the recording is found and an `evidence-found` at observed confidence is the lever.

## Source
- generated: SCENE-FRAMING-DESIGN.md (F.4 S4 frame.camera.found)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and agent(husband).disposition.voyeurism \u003E= 45 and exists(fact(\u0027recorded\u0027, {a: wife, b: other})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife}))","interest":"clamp(12 \u002B 16 * (agent(husband).affect.jealousy / 100), 0, 32)","tags":["content:frame","agenda:watchful"],"checks":[],"effects":["fact(\u0027evidence-found\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 6)","add(agent(husband).affect.jealousy, 5)"],"contract":{"mustInclude":["He watches it back, or looks at what it caught: show him alone with the recording and the thing it proves. It can be kept, shown, or used \u2014 the beat is that he now has it, not that he acts on it yet."],"mustNot":["a discovery of the affair in front of anyone else","a confession of the affair","the recording being destroyed in this beat"],"stopCondition":"Stop once he has seen it and knows what he has.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":6,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
