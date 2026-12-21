---
kind: Storylet
entryId: world.activity-moves
scope: Global
title: The party moves to the next thing
---

## Description
The host calls the party through to whatever comes next, and the rooms and the evening turn over with it.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","renders":true,"eligibility":"true","order":0}],"preconditions":"true","interest":"2","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027world.activity-moves\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The evening moves on: the host moves the party to the next thing, rooms and glasses change, and the next activity is the one the house is doing now."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
