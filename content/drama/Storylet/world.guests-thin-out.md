---
kind: Storylet
entryId: world.guests-thin-out
scope: Global
title: The guests thin out
---

## Description
People start making their excuses; the gathering is visibly ending.

## Source
- generated: CONTENT-S2.md (section 3.3 world.guests-thin-out)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 360 and (exists(fact(\u0027scene-beat\u0027, {code: \u0027world.interruption\u0027})) or exists(fact(\u0027scene-beat\u0027, {code: \u0027world.someone-leaves-the-room\u0027})))","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027world.guests-thin-out\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["People start making their excuses; the gathering is visibly ending."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.push","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
