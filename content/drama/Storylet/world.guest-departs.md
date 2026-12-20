---
kind: Storylet
entryId: world.guest-departs
scope: Global
title: World: Someone leaves
---

## Description
D-466 (2026-12-19): a generic world family beat. A guest/background member leaves; the room thins and the remaining people rearrange. No Party-specific activity is required.

## Source
- D-466: generic world events for the post-encounter regular life (operator scope correction)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"true","interest":"5","tags":["content:world"],"checks":[],"effects":["fact('scene-beat', {code: 'world.guest-departs'}, channel: 'Public')"],"contract":{"mustInclude":["Someone leaves - a guest slips out, a ride is called, a coat is found - and the room thins around the gap. The people still there adjust to who is gone."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a character discovering the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a character confessing the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
