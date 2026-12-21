---
kind: Storylet
entryId: world.gather
scope: Global
title: The party draws together
---

## Description
The group draws together: everyone finds their way to where the wife is standing, and the gathering contracts around her.

## Source
- generated: CONTENT-S2.md (section 3.3 world.gather)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":false,"order":0},{"name":"husband","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"world.clock.minute \u003E= 40","interest":"10","tags":["content:world"],"checks":[],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)","move_to(\u0027husband\u0027, \u0027wife\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.gather\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The group draws together: everyone finds their way to where the wife is standing, and the gathering contracts around her."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
