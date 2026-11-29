---
kind: Storylet
entryId: bg.notice
scope: Global
title: Notice what is going on
---

## Description
Watch the room and see who is standing where.

## Source
- generated: CONTENT-S2.md (section 3.3 bg.notice; semantic-event secret-voyeur-watch)

## Payload
```json
{"initiator":{"role":"background","world":null},"intention":{"predicate":"agent(background).need.attention \u003E= 0","strength":"agent(background).need.attention"},"roles":[{"name":"background","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"together(background, other) and (exists(fact(\u0027tension-spike\u0027, {})) or exists(fact(\u0027near-discovery\u0027, {})) or exists(fact(\u0027cover-change\u0027, {})) or exists(fact(\u0027moved\u0027, {})) or exists(fact(\u0027arrived\u0027, {})) or exists(fact(\u0027noticed\u0027, {})) or exists(fact(\u0027suspected\u0027, {})))","interest":"8","tags":["agenda:socialize"],"checks":[{"id":"beat","class":"Perception","subjectRole":"background","propensity":"clamp(agent(background).sex.libido / 100, 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027noticed\u0027, {a: background, b: other}, channel: \u0027Private\u0027)","add(agent(background).affect.tension, 4)"],"contract":{"mustInclude":["Watch the room and see who is standing where."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: background, b: other, beat: \u0027agenda:socialize\u0027}, channel: \u0027Private\u0027)","add(agent(background).affect.tension, 8)","add(agent(background).affect.confidence, -4)"],"contract":{"mustInclude":["the noticing does not happen and the moment passes unremarked"],"mustNot":[]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Watch the room and see who is standing where.","Notice something that is already in the room: the tension that is already there, a thing someone is already carrying, or the change the last beat made. Do not invent a new injury, a mark, an object or an off-screen event to notice."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)","a new injury, a new physical condition, a new object, or an off-screen event that is not already in the room (unfounded detail; the resolved perception is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
