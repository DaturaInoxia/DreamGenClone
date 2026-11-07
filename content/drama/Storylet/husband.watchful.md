---
kind: Storylet
entryId: husband.watchful
scope: Global
title: Watch her
---

## Description
Keep half an eye on her and on whoever is talking to her.

## Source
- generated: CONTENT-S2.md (section 3.3 husband.watchful)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003E= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"true","interest":"8","tags":["agenda:watchful"],"checks":[{"id":"beat","class":"Perception","subjectRole":"husband","propensity":"agent(husband).need.attention / 100","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["Keep half an eye on her and on whoever is talking to her."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(husband).affect.tension, 4)","add(agent(husband).affect.confidence, -2)"],"contract":{"mustInclude":["the attempt lands on nobody"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Keep half an eye on her and on whoever is talking to her."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
