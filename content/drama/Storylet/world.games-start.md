---
kind: Storylet
entryId: world.games-start
scope: Global
title: The games start
---

## Description
Someone clears a table and a game begins, with stakes that are mostly social.

## Source
- generated: CONTENT-S2.md (section 3.3 world.games-start)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 60 and (exists(fact(\u0027scene-beat\u0027, {code: \u0027world.drinks-flow\u0027})) or exists(fact(\u0027scene-beat\u0027, {code: \u0027world.gather\u0027})) or exists(fact(\u0027scene-beat\u0027, {code: \u0027ambient.round\u0027})))","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027game-played\u0027, {a: background}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027world.games-start\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Someone clears a table and a game begins, with stakes that are mostly social."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
