---
kind: Storylet
entryId: wife.get-air
scope: Global
title: Step out for air
---

## Description
Take a breath somewhere quieter than the party.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.get-air; semantic-event focus-shift)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"together(wife, other)","interest":"clamp(2 + 12 * (agent(wife).affect.tension / 100) + 4 * (agent(wife).disposition.boundaryFirmness / 100), 0, 18)","tags":["agenda:look-after-self"],"checks":[{"id":"beat","class":"Perception","subjectRole":"wife","propensity":"clamp(((1 - agent(wife).disposition.assertiveness / 100) \u002B agent(wife).sex.libido / 100 \u002B (1 - agent(wife).disposition.impulseControl / 100)) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["Take a breath somewhere quieter than the party."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027agenda:look-after-self\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 8)","add(agent(wife).affect.confidence, -4)"],"contract":{"mustInclude":["the noticing does not happen and the moment passes unremarked"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Take a breath somewhere quieter than the party."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
