---
kind: Storylet
entryId: wife.retire
scope: Global
title: Call it a night
---

## Description
Decide she has had enough and go to bed.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.retire; semantic-event sexual-release)
- decision: D-585 (gated to world.clock.hour >= 23; it fired at step 4 right after the husband's camera beat and sent the wife to bed mid-scene)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"together(wife, husband) and world.clock.hour >= 23","interest":"5","tags":["agenda:look-after-self"],"checks":[{"id":"beat","class":"Perception","subjectRole":"wife","propensity":"clamp((1 - agent(wife).sex.libido / 100), 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["Decide she has had enough and go to bed."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: husband, beat: \u0027agenda:look-after-self\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["the noticing does not happen and the moment passes unremarked"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Decide she has had enough and go to bed."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
