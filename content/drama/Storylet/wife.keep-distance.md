---
kind: Storylet
entryId: wife.keep-distance
scope: Global
title: The distance she keeps
---

## Description
She is aware of him beside her; she can close the distance or keep it.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.keep-distance; semantic-event tension-spike)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other)","interest":"clamp(2 \u002B 40 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100) \u002B 4 * (dyad(wife, other).attraction / 100), 0, 60)","tags":["agenda:keep-distance"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"wife","propensity":"clamp((clamp(((1 - agent(wife).disposition.impulseControl / 100) \u002B (1 - agent(wife).disposition.selfRegard / 100) \u002B agent(wife).affect.tension / 100 \u002B agent(wife).affect.arousal / 100) / 4, 0, 1)) * clamp((clamp(1 - (((max(0, agent(wife).disposition.boundaryFirmness \u002D (0.35 * agent(wife).affect.arousal \u002B 0.25 * agent(wife).affect.intoxication)) / 100 \u002B max(0, agent(wife).disposition.conscience \u002D (0.35 * agent(wife).affect.arousal \u002B 0.25 * agent(wife).affect.intoxication)) / 100) / 2) - 0.55) / (0.90 - 0.55), 0, 1)) \u002B min(dyad(wife, other).refusalWear / 100 * 0.5, 0.45) \u002B min(agent(wife).need.attentionDeficit / 100 * 0.2, 0.2), 0, 0.95), 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027tension-spike\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 4)"],"contract":{"mustInclude":["She chooses to close the distance: she wants him, and the reasons she keeps away have gone quiet."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027agenda:keep-distance\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.confidence, -4)"],"contract":{"mustInclude":["She is aware of him beside her; she can close the distance or keep it.","She feels the pull and chooses to keep her distance: her reasons hold and she stays where she is."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)"],"contract":{"mustInclude":["She is aware of him beside her; she can close the distance or keep it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
