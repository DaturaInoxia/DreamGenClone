---
kind: Storylet
entryId: wife.couple-time
scope: Global
title: Steal time with her husband
---

## Description
Get him alone for a few minutes and remember why she married him.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.couple-time)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"true","interest":"8","tags":["agenda:couple-time"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"agent(wife).need.attention / 100","outcomes":[{"id":"lands","effects":["fact(\u0027told\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["Get him alone for a few minutes and remember why she married him."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["the attempt lands on nobody"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Get him alone for a few minutes and remember why she married him."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
