---
kind: Storylet
entryId: world.movement.stays-in-conversation
scope: Global
title: He stays with the conversation
---

## Description
The husband stays exactly where he is, deep in a conversation he is enjoying, while the room shifts around him and the others come and go.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.movement.stays-in-conversation)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0}],"preconditions":"present(husband) and exists(fact(\u0027gathered\u0027, {})) and agent(husband).disposition.sociability \u003E= 50 and not exists(fact(\u0027left-activity\u0027, {a: husband})) and not exists(fact(\u0027joined-activity\u0027, {a: husband, activity: \u0027the conversation\u0027}))","interest":"18 \u002B (agent(husband).disposition.sociability - 50) / 2","tags":["content:world"],"checks":[],"effects":["fact(\u0027joined-activity\u0027, {a: husband, activity: \u0027the conversation\u0027}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.movement.stays-in-conversation\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The husband stays where he is, held by the conversation he is in: show him not moving while the room moves around him."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"drinks"}
```
