---
kind: Storylet
entryId: wife.conceal
scope: Global
title: Keep it hidden
---

## Description
Make sure nothing about the evening shows on her face.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.conceal)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"true","interest":"8","tags":["agenda:conceal"],"checks":[{"id":"beat","class":"Perception","subjectRole":"wife","propensity":"agent(wife).need.attention / 100","outcomes":[{"id":"lands","effects":["fact(\u0027hides-knows\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["Make sure nothing about the evening shows on her face."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["the attempt lands on nobody"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Make sure nothing about the evening shows on her face."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
