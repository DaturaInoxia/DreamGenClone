---
kind: Storylet
entryId: world.background-activity
scope: Global
title: World: An activity takes the room
---

## Description
D-466 (2026-12-19): a generic world family beat for background social activity - a game, a shared task, a drink or food put out for people to gather around. It names no Party-specific table and no card game.

## Source
- D-466: generic world events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"true","interest":"6","tags":["content:world"],"checks":[],"effects":["fact('scene-beat', {code: 'world.background-activity'}, channel: 'Public')"],"contract":{"mustInclude":["Something to do takes the room: a game starts, drinks or food go around, or a shared small task pulls two or three people in. The evening acquires a centre for a few minutes."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
