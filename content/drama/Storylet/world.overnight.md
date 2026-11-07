---
kind: Storylet
entryId: world.overnight
scope: Global
title: The house at night
---

## Description
The house settles; whatever happens now happens in the dark.

## Source
- generated: CONTENT-S2.md (section 3.3 world.overnight)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 600","interest":"6","tags":["content:world"],"checks":[],"effects":[],"contract":{"mustInclude":["The house settles; whatever happens now happens in the dark."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.push","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
