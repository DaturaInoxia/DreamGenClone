---
kind: Storylet
entryId: om.befriend
scope: Global
title: Make a friend
---

## Description
Talk to the husband like a person he likes.

## Source
- generated: CONTENT-S2.md (section 3.3 om.befriend; semantic-event otherman-confidante)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"together(other, husband)","interest":"clamp(3 \u002B 10 * (agent(other).disposition.warmth / 100) \u002B 12 * (dyad(other, husband).trust / 100), 0, 25)","tags":["agenda:befriend"],"checks":[{"id":"beat","class":"Perception","subjectRole":"other","propensity":"clamp(((1 - agent(other).disposition.conscience / 100) \u002B (1 - agent(other).disposition.impulseControl / 100)) / 2, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: other, b: husband}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["Talk to the husband like a person he likes."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: husband, beat: \u0027agenda:befriend\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 4)","add(agent(other).affect.confidence, -2)"],"contract":{"mustInclude":["the noticing does not happen and the moment passes unremarked"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Talk to the husband like a person he likes."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
