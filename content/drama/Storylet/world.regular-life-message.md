---
kind: Storylet
entryId: world.regular-life-message
scope: Global
title: World: The ordinary world calls
---

## Description
D-466 (2026-12-19): a generic regular-life/household world family beat. A call, a message, a chore, a delivery or a small ordinary obligation intrudes on the scenario; the model makes it scenario-appropriate. It is not a Party branch and needs no card table.

## Source
- D-466: generic world events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"true","interest":"5","tags":["content:world"],"checks":[],"effects":["fact('scene-beat', {code: 'world.regular-life-message'}, channel: 'Public')"],"contract":{"mustInclude":["The ordinary world intrudes in its small way: a phone buzzes, a message arrives, a chore or errand is remembered, a delivery comes up, a neighbour or family member needs an answer. The scenario's own everyday life reaches the room."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
