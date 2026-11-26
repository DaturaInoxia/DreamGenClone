---
kind: Storylet
entryId: world.movement.wife-garden
scope: Global
title: The wife steps out for air
---

## Description
The room has got hot and she has had enough of it: she takes her glass out through the open door into the garden, where the air is cold and the party is only a noise.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.movement.wife-garden)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"present(wife) and exists(fact(\u0027gathered\u0027, {})) and (agent(wife).affect.tension \u003E= 40 or agent(wife).need.attention \u003E= 55) and not exists(fact(\u0027joined-activity\u0027, {a: wife, activity: \u0027the terrace\u0027}))","interest":"22 \u002B (agent(wife).affect.tension - 40) / 2 \u002B (agent(wife).need.attention - 55) / 2","tags":["content:world"],"checks":[],"effects":["fact(\u0027joined-activity\u0027, {a: wife, activity: \u0027the terrace\u0027}, channel: \u0027Public\u0027)","fact(\u0027left-activity\u0027, {a: wife, activity: \u0027the drinks\u0027}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.movement.wife-garden\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["She leaves the room she was in and goes out into the garden for the air: show the leaving and the cold outside, and that nobody follows her out at once."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"terrace"}
```
