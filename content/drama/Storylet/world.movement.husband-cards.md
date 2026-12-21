---
kind: Storylet
entryId: world.movement.husband-cards
scope: Global
title: The husband takes a seat at the cards
---

## Description
Someone offers the husband a seat at the card table and he takes it: the game is already going, the glass is in his hand, and the room behind him carries on without him.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.movement.husband-cards)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0}],"preconditions":"present(husband) and exists(fact(\u0027gathered\u0027, {})) and (agent(husband).need.attention \u003E= 45 or agent(husband).disposition.sociability \u003E= 55) and not exists(fact(\u0027joined-activity\u0027, {a: husband, activity: \u0027cards\u0027}))","interest":"20 \u002B (agent(husband).need.attention - 45) / 2 \u002B (agent(husband).disposition.sociability - 50) / 4","tags":["content:world"],"checks":[],"effects":["fact(\u0027joined-activity\u0027, {a: husband, activity: \u0027cards\u0027}, channel: \u0027Public\u0027)","fact(\u0027left-activity\u0027, {a: husband, activity: \u0027the drinks\u0027}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.movement.husband-cards\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The husband takes the seat at the card table that is offered to him and the game absorbs him: show him choosing the table over the room he was in."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"cards"}
```
