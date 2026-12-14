---
kind: Storylet
entryId: ambient.time-pass
scope: Global
title: The evening moves on
---

## Description
Drinks are refilled, the conversation drifts to other things, and the clock moves on around them.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","renders":true,"eligibility":"true","order":0}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027ambient.time-pass\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Time passes in the room: drinks are refilled, the conversation drifts to other things, and the clock moves on. Nothing that needs privacy happens in this beat."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
