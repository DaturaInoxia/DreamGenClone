---
kind: Storylet
entryId: husband.socialize
scope: Global
title: Keep things moving
---

## Description
Talk to the people around them and keep the evening moving.

## Source
- generated: CONTENT-S2.md (section 3.3 husband.socialize; semantic-event otherman-charmer)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003E= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"together(husband, wife)","interest":"8","tags":["agenda:socialize"],"checks":[{"id":"beat","class":"Perception","subjectRole":"husband","propensity":"clamp(((1 - agent(husband).disposition.conscience / 100) \u002B (1 - agent(husband).disposition.impulseControl / 100)) / 2, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["Talk to the people around them and keep the evening moving."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027agenda:socialize\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 4)","add(agent(husband).affect.confidence, -2)"],"contract":{"mustInclude":["the noticing does not happen: the moment passes and he explains it away - the small story he tells himself about why nothing is wrong. Do not write the noticing."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Talk to the people around them and keep the evening moving."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
