---
kind: Storylet
entryId: world.guest-arrives
scope: Global
title: World: Someone arrives
---

## Description
D-466 (2026-12-19): a generic world family beat. A guest or member of the scenario's background arrives and changes the room's social weather. No Party-specific place, card table or activity is required.

## Source
- D-466: generic world events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"true","interest":"6","tags":["content:world"],"checks":[],"effects":["fact('scene-beat', {code: 'world.guest-arrives'}, channel: 'Public')"],"contract":{"mustInclude":["Someone arrives - a guest, a neighbour, a friend, a latecomer - and the room re-forms around them for a moment. The existing conversation adjusts to the new person."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
