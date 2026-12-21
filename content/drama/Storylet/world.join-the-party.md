---
kind: Storylet
entryId: world.join-the-party
scope: Global
title: The couple joins the party
---

## Description
The couple come in from the hall and join the party: the room is already full, the other man is among the guests, and the three of them end up in the same room with the evening in front of them.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.join-the-party)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(husband) and present(other) and not exists(fact(\u0027displayed\u0027, {a: wife})) and not exists(fact(\u0027scene-open\u0027, {a: wife})) and not exists(fact(\u0027scene-beat\u0027, {code: \u0027world.join-the-party\u0027}))","interest":"250","tags":["content:world","content:arrival"],"checks":[],"effects":["fact(\u0027arrived\u0027, {a: wife}, channel: \u0027Public\u0027)","fact(\u0027arrived\u0027, {a: husband}, channel: \u0027Public\u0027)","fact(\u0027gathered\u0027, {a: wife, b: other, c: husband}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.join-the-party\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The couple comes in from the hall into the room where the party is: they may come in one after the other - Becky first, Ken a moment later (the previous page may leave him behind with the bag to bring down) - the guests are already there with drinks in their hands, the room is loud, and it takes them in.","The other man is among the people in that room, and the three of them end up together in it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"drinks"}
```
