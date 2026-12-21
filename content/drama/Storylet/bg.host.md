---
kind: Storylet
entryId: bg.host
scope: Global
title: Look after the others
---

## Description
Top up drinks and make sure nobody is stranded.

## Source
- generated: CONTENT-S2.md (section 3.3 bg.host; semantic-event husband-attentive)

## Payload
```json
{"initiator":{"role":"background","world":null},"intention":{"predicate":"agent(background).need.attention \u003E= 0","strength":"agent(background).need.attention"},"roles":[{"name":"background","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"together(background, wife)","interest":"8","tags":["agenda:host"],"checks":[{"id":"beat","class":"Perception","subjectRole":"background","propensity":"clamp(agent(background).disposition.conscience / 100, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: background, b: wife}, channel: \u0027Private\u0027)","add(agent(background).affect.tension, 2)"],"contract":{"mustInclude":["Top up drinks and make sure nobody is stranded."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: background, b: wife, beat: \u0027agenda:host\u0027}, channel: \u0027Private\u0027)","add(agent(background).affect.tension, 4)","add(agent(background).affect.confidence, -2)"],"contract":{"mustInclude":["the noticing does not happen and the moment passes unremarked"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Top up drinks and make sure nobody is stranded."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
