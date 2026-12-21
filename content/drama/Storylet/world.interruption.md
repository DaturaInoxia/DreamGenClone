---
kind: Storylet
entryId: world.interruption
scope: Global
title: An interruption
---

## Description
A knock, a dropped glass, a joke that lands badly - something breaks the moment.

## Source
- generated: CONTENT-S2.md (section 3.3 world.interruption)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 240 and (exists(fact(\u0027scene-beat\u0027, {code: \u0027world.someone-leaves-the-room\u0027})) or exists(fact(\u0027scene-beat\u0027, {code: \u0027world.arrival\u0027})))","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027world.interruption\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["A knock, a dropped glass, a joke that lands badly - something breaks the moment."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
