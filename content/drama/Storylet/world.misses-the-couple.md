---
kind: Storylet
entryId: world.misses-the-couple
scope: Global
title: Someone notices the couple are both gone
---

## Description
Someone in the living room looks round and asks where the two of them have got to: the wife and her husband are both out of the room, and the question hangs in the air.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.misses-the-couple)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0}],"preconditions":"exists(fact(\u0027both-absent\u0027, {})) and present(background) and world.clock.minute \u003E= 90","interest":"26","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027world.misses-the-couple\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Someone in the room looks round and asks where the wife and her husband have both got to: show the question asked and the room noticing the two empty places."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"drinks"}
```
