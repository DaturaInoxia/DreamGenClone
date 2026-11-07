---
kind: Storylet
entryId: world.games-start
scope: Global
title: The games start
---

## Description
Someone clears a table and the games begin, with stakes that are mostly social.

## Source
- generated: CONTENT-S2.md (section 3.3 world.games-start)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":false,"order":0}],"preconditions":"world.clock.minute \u003E= 60","interest":"6","tags":["content:world"],"checks":[],"effects":["fact(\u0027game-played\u0027, {a: Background}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Someone clears a table and the games begin, with stakes that are mostly social."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
