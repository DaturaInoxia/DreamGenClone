---
kind: Storylet
entryId: husband.encourage
scope: Global
title: Give his blessing
---

## Description
Say the thing that makes it allowed.

## Source
- generated: CONTENT-S2.md (section 3.3 husband.encourage; semantic-event husband-attentive)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention >= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"together(husband, wife)","interest":"8","tags":["agenda:encourage"],"checks":[{"id":"beat","class":"Disclosure","subjectRole":"husband","propensity":"clamp(agent(husband).disposition.conscience / 100, 0, 1)","outcomes":[{"id":"lands","effects":["fact('told', {a: husband, b: wife}, channel: 'Private')","add(agent(husband).affect.tension, 2)","fact('husband-stance', {a: husband, b: wife, stance: 'permits', source: 'engine', knownToWife: 'true'}, channel: 'Private')"],"contract":{"mustInclude":["Say the thing that makes it allowed."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact('advance-refused', {a: husband, b: wife, beat: 'agenda:encourage'}, channel: 'Private')","add(agent(husband).affect.tension, 4)","add(agent(husband).affect.confidence, -2)"],"contract":{"mustInclude":["The attempt IS made and it does not land: the words are not spoken - she does not say it, it stays unsaid, and the moment passes before the truth is on the table. Do not write the confession."],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Say the thing that makes it allowed."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
