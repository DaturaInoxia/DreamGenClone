---
kind: Storylet
entryId: world.interruption-noise
scope: Global
title: World: The room interrupts
---

## Description
D-466 (2026-12-19): a generic interruption/opportunity world family beat. A noise, someone in or out, a request or a change of activity cuts across the current beat. It is generic content for any scenario.

## Source
- D-466: generic world events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"true","interest":"6","tags":["content:world"],"checks":[],"effects":["fact('scene-beat', {code: 'world.interruption-noise'}, channel: 'Public')"],"contract":{"mustInclude":["Something cuts across the room: a noise from another space, someone stepping in or out, a request for help, or a change of activity that pulls attention. It is an interruption or an opening, not a new sex act."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
