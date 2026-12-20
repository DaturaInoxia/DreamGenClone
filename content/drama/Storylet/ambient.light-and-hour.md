---
kind: Storylet
entryId: ambient.light-and-hour
scope: Global
title: Ambient: The hour and the light
---

## Description
D-466 (2026-12-19): a generic world/ambient family beat. The hour changes the light in whatever room the scenario is in; no scenario-specific place, card game or prop is named. The engine's post-encounter window draws it through the ordinary world/ambient lane.

## Source
- D-466: generic world events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact('scene-beat', {code: 'ambient.light-and-hour'}, channel: 'Public')"],"contract":{"mustInclude":["The hour shows in the light: the room warms or cools, the lamps catch, a window greys or brightens. The people in the room feel the time move without anything that needs privacy happening."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
