---
kind: Storylet
entryId: husband.confront
scope: Global
title: Ask her a direct question
---

## Description
Stop pretending and ask.

## Source
- generated: CONTENT-S2.md (section 3.3 husband.confront)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003E= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"true","interest":"8","tags":["agenda:confront"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"husband","propensity":"agent(husband).need.attention / 100","outcomes":[{"id":"lands","effects":["fact(\u0027asked\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["Stop pretending and ask."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(husband).affect.tension, 4)","add(agent(husband).affect.confidence, -2)"],"contract":{"mustInclude":["the attempt lands on nobody"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Stop pretending and ask."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
