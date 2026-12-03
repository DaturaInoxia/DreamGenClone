---
kind: Storylet
entryId: husband.watchful
scope: Global
title: Watch her
---

## Description
Keep half an eye on her and on whoever is talking to her.

## Source
- generated: CONTENT-S2.md (section 3.3 husband.watchful; semantic-event secret-voyeur-watch)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003E= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife)","interest":"5","tags":["agenda:watchful"],"checks":[{"id":"beat","class":"Perception","subjectRole":"husband","propensity":"clamp((agent(husband).disposition.perceptiveness / 100 \u002B agent(husband).disposition.attentiveness / 100) / 2, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["Keep half an eye on her and on whoever is talking to her."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: husband, b: wife, beat: \u0027agenda:watchful\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 4)","add(agent(husband).affect.confidence, -2)"],"contract":{"mustInclude":["the noticing does not happen: the moment passes and he explains it away - the small story he tells himself about why nothing is wrong. Do not write the noticing."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to(\u0027husband\u0027, \u0027wife\u0027)"],"contract":{"mustInclude":["Keep half an eye on her and on whoever is talking to her."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
