---
kind: Storylet
entryId: world.someone-leaves-the-room
scope: Global
title: Someone slips away
---

## Description
One of the guests steps out and the room notices the gap.

## Source
- generated: CONTENT-S2.md (section 3.3 world.someone-leaves-the-room)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 180","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027stepped-out\u0027, {a: Background}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["One of the guests steps out and the room notices the gap."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
