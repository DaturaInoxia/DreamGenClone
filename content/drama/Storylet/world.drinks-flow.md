---
kind: Storylet
entryId: world.drinks-flow
scope: Global
title: The drinks keep coming
---

## Description
Glasses are refilled; the room gets louder and warmer.

## Source
- generated: CONTENT-S2.md (section 3.3 world.drinks-flow)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 30","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027drink-taken\u0027, {a: Background}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Glasses are refilled; the room gets louder and warmer."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
