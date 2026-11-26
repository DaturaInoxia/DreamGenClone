---
kind: Storylet
entryId: world.gather-back
scope: Global
title: The room is called back together
---

## Description
The party rounds the three of them up again: a round is poured, someone calls dinner, a game is suggested, and the room comes back together with the three of them in it.

## Source
- generated: STEP 1 - THE PARTY AS CONCURRENT ARENAS (world.gather-back)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(husband) and present(other) and exists(fact(\u0027left-activity\u0027, {})) and not (together(wife, husband) and together(wife, other))","interest":"45","tags":["content:world"],"checks":[],"effects":["fact(\u0027gathered\u0027, {a: wife, b: other, c: husband}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.gather-back\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Something calls the room back together - a round poured, a call to eat, a game suggested - and the three of them end up in the same room again."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"arena":"drinks"}
```
