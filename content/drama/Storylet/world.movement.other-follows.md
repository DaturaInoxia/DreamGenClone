---
kind: Storylet
entryId: world.movement.other-follows
scope: Global
title: The other man follows her out
---

## Description
He has watched her go out and he follows: the terrace is dark past the path light, and the two of them end up out there together with the party behind them.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.movement.other-follows)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and not together(other, wife) and exists(fact(\u0027joined-activity\u0027, {a: wife, activity: \u0027the terrace\u0027})) and (agent(other).affect.arousal \u003E= 35 or dyad(other, wife).attraction \u003E= 50)","interest":"24 \u002B (agent(other).affect.arousal - 35) / 2 \u002B (dyad(other, wife).attraction - 50) / 2","tags":["content:world"],"checks":[],"effects":["fact(\u0027joined-activity\u0027, {a: other, activity: \u0027the terrace\u0027}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.movement.other-follows\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["He follows her out to the terrace: show him choosing to go after her, and the two of them out there together with the party going on inside."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"terrace"}
```
