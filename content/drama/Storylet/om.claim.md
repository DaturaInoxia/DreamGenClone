---
kind: Storylet
entryId: om.claim
scope: Global
title: Press his claim
---

## Description
Ask her to choose, and push the husband while he is at it.

## Source
- generated: CONTENT-S2.md (section 3.3 om.claim)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"true","interest":"8","tags":["agenda:claim"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"agent(other).need.attention / 100","outcomes":[{"id":"lands","effects":["fact(\u0027asked\u0027, {a: other, b: wife}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["Ask her to choose, and push the husband while he is at it."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(other).affect.tension, 4)","add(agent(other).affect.confidence, -2)"],"contract":{"mustInclude":["the attempt lands on nobody"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Ask her to choose, and push the husband while he is at it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
