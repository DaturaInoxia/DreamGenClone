---
kind: Storylet
entryId: world.movement.husband-turns-in
scope: Global
title: The husband turns in
---

## Description
The husband has had enough: he says his goodnights and goes up to the room they are staying in, leaving the party still going on behind him.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.movement.husband-turns-in)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0}],"preconditions":"present(husband) and exists(fact(\u0027gathered\u0027, {})) and agent(husband).affect.tension \u003E= 45 and not exists(fact(\u0027joined-activity\u0027, {a: husband, activity: \u0027bed\u0027}))","interest":"20 \u002B (agent(husband).affect.tension - 45) / 2","tags":["content:world"],"checks":[],"effects":["fact(\u0027joined-activity\u0027, {a: husband, activity: \u0027bed\u0027}, channel: \u0027Public\u0027)","fact(\u0027left-activity\u0027, {a: husband, activity: \u0027the party\u0027}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.movement.husband-turns-in\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The husband decides he has had enough and goes up to bed: show his goodnights and the party carrying on without him."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"turn-in"}
```
