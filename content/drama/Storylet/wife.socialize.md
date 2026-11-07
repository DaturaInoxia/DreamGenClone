---
kind: Storylet
entryId: wife.socialize
scope: Global
title: Mingle with the guests
---

## Description
Work the room, keep the conversation easy, and enjoy being among people.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.socialize)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"true","interest":"8","tags":["agenda:socialize"],"checks":[{"id":"beat","class":"Perception","subjectRole":"wife","propensity":"agent(wife).need.attention / 100","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["Work the room, keep the conversation easy, and enjoy being among people."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["the attempt lands on nobody"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Work the room, keep the conversation easy, and enjoy being among people."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something they were not told about","a character hiding what they know"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
