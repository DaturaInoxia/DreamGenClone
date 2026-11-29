---
kind: Storylet
entryId: husband.couple-time
scope: Global
title: Take a moment with his wife
---

## Description
Find a quiet minute with her.

## Source
- generated: CONTENT-S2.md (section 3.3 husband.couple-time; semantic-event loyalty-reaffirmed)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003E= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife)","interest":"8","tags":["agenda:couple-time"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"husband","propensity":"clamp(agent(husband).disposition.conscience / 100, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027told\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 4)"],"contract":{"mustInclude":["Find a quiet minute with her."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027agenda:couple-time\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 8)","add(agent(husband).affect.confidence, -4)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to(\u0027husband\u0027, \u0027wife\u0027)"],"contract":{"mustInclude":["Find a quiet minute with her."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
