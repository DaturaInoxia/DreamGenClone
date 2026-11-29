---
kind: Storylet
entryId: wife.couple-time
scope: Global
title: Steal time with her husband
---

## Description
Get him alone for a few minutes and remember why she married him.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.couple-time; semantic-event loyalty-reaffirmed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"together(wife, husband)","interest":"8","tags":["agenda:couple-time"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"wife","propensity":"clamp(agent(wife).disposition.conscience / 100, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027loyalty-reaffirmed\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 4)"],"contract":{"mustInclude":["Get him alone for a few minutes and remember why she married him."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: husband, beat: \u0027agenda:couple-time\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 8)","add(agent(wife).affect.confidence, -4)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Get him alone for a few minutes and remember why she married him."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
