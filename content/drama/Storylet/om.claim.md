---
kind: Storylet
entryId: om.claim
scope: Global
title: Press his claim
---

## Description
Ask her to choose, and push the husband while he is at it.

## Source
- generated: CONTENT-S2.md (section 3.3 om.claim; semantic-event boundary-asserted)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003E= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":false,"order":2}],"preconditions":"present(other) and present(wife) and not exists(fact(\u0027accepted\u0027, {a: husband, b: wife}))","interest":"clamp(3 \u002B 13 * (agent(other).disposition.assertiveness / 100) \u002B 8 * (agent(other).disposition.selfRegard / 100), 0, 25)","tags":["agenda:claim"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"other","propensity":"clamp(agent(other).disposition.selfRegard / 100, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027asked\u0027, {a: other, b: wife}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["Ask her to choose, and push the husband while he is at it."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: other, b: wife, beat: \u0027agenda:claim\u0027}, channel: \u0027Private\u0027)","add(agent(other).affect.tension, 4)","add(agent(other).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)","fact(\u0027stepped-out\u0027, {a: other}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Ask her to choose, and push the husband while he is at it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
