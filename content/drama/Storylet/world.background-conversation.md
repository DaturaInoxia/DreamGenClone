---
kind: Storylet
entryId: world.background-conversation
scope: Global
title: World: A conversation forms
---

## Description
D-466 (2026-12-19): a generic world family beat for the background social life. A group forms around a conversation, a drink or a small screen; a rumour or someone looking for someone can ride in it. It is content for any scenario, not a Party branch.

## Source
- D-466: generic world events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"true","interest":"6","tags":["content:world"],"checks":[],"effects":["fact('scene-beat', {code: 'world.background-conversation'}, channel: 'Public')"],"contract":{"mustInclude":["A group forms around a conversation, a drink or a small screen; a rumour starts, or someone asks after someone else. The room's social surface moves."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
