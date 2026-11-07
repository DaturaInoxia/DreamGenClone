---
kind: Storylet
entryId: om.back-off
scope: Global
title: Back off
---

## Description
Take the refusal seriously and keep his distance.

## Source
- generated: CONTENT-S2.md (section 3.3 om.back-off)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"true","interest":"8","tags":["agenda:back-off"],"checks":[{"id":"beat","class":"Perception","subjectRole":"other","propensity":"agent(other).need.attention / 100","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: other, b: wife}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["Take the refusal seriously and keep his distance."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(other).affect.tension, 4)","add(agent(other).affect.confidence, -2)"],"contract":{"mustInclude":["the attempt lands on nobody"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Take the refusal seriously and keep his distance."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
