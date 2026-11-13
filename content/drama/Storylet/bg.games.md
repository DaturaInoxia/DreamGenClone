---
kind: Storylet
entryId: bg.games
scope: Global
title: Run the game
---

## Description
Deal the cards and keep the game moving.

## Source
- generated: CONTENT-S2.md (section 3.3 bg.games)

## Payload
```json
{"initiator":{"role":"background","world":null},"intention":{"predicate":"agent(background).need.attention \u003E= 0","strength":"agent(background).need.attention"},"roles":[{"name":"background","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"together(background, husband)","interest":"8","tags":["agenda:games"],"checks":[{"id":"beat","class":"Perception","subjectRole":"background","propensity":"0.4 \u002B (exists(fact(\u0027game-played\u0027, {a: background})) ? 0.2 : 0) \u002B (exists(fact(\u0027advance-refused\u0027, {a: background})) ? 0.15 : 0)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: background, b: husband}, channel: \u0027Private\u0027)","add(agent(background).affect.tension, 2)"],"contract":{"mustInclude":["Deal the cards and keep the game moving."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: background, b: husband, beat: \u0027agenda:games\u0027}, channel: \u0027Private\u0027)","add(agent(background).affect.tension, 4)","add(agent(background).affect.confidence, -2)"],"contract":{"mustInclude":["the noticing does not happen and the moment passes unremarked"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Deal the cards and keep the game moving."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
