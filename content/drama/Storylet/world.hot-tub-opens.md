---
kind: Storylet
entryId: world.hot-tub-opens
scope: Global
title: The hot tub opens
---

## Description
The cover comes off and the water starts steaming into the night air.

## Source
- generated: CONTENT-S2.md (section 3.3 world.hot-tub-opens)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 120","interest":"6","tags":["content:world"],"checks":[],"effects":[],"contract":{"mustInclude":["The cover comes off and the water starts steaming into the night air."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
