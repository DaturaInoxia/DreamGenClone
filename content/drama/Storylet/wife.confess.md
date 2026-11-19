---
kind: Storylet
entryId: wife.confess
scope: Global
title: Tell him
---

## Description
Decide to say out loud what has been happening.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.confess; semantic-event wife-desire-others)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"together(wife, husband) and count(fact(\u0027intimacy-step\u0027, {a: wife})) \u003E= 1","interest":"8","tags":["agenda:confess"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp((agent(wife).sex.libido / 100 \u002B (1 - agent(wife).disposition.conscience / 100) \u002B (1 - agent(wife).disposition.selfRegard / 100)) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027told\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","fact(\u0027confessed\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["Decide to say out loud what has been happening."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: husband, beat: \u0027agenda:confess\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Decide to say out loud what has been happening."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
