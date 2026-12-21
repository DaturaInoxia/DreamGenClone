---
kind: Storylet
entryId: ambient.weather-turn
scope: Global
title: Ambient: The weather turns
---

## Description
D-466 (2026-12-19): a generic ambient family beat. Weather changes outside or around the scenario's place; the room notices it. It names neither the Party nor any room.

## Source
- D-466: generic ambient events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact('scene-beat', {code: 'ambient.weather-turn'}, channel: 'Public')"],"contract":{"mustInclude":["The weather turns: rain starts, the wind picks up, the night gets colder or the sky clears. Someone in the room notices and the ordinary evening adjusts."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
