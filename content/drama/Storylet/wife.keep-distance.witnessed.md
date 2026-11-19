---
kind: Storylet
entryId: wife.keep-distance.witnessed
scope: Global
title: The distance she keeps in front of him
---

## Description
Ken is in the room. She is aware of Dean beside her; she can close the distance without letting him see, or keep it.

## Source
- generated: CONTENT-S2.md (section 3.3 wife.keep-distance.witnessed; semantic-event near-discovery)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"together(wife, husband) and present(other)","interest":"clamp(2 \u002B 40 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100) \u002B 4 * (dyad(wife, other).attraction / 100) - 2, 0, 60)","tags":["agenda:keep-distance"],"checks":[{"id":"beat","class":"Crossing","subjectRole":"wife","propensity":"clamp((clamp(((1 - agent(wife).disposition.selfRegard / 100) \u002B (1 - agent(wife).disposition.conscience / 100) \u002B agent(wife).sex.libido / 100) / 3, 0, 1)) * clamp(1 - (((agent(wife).disposition.boundaryFirmness / 100 \u002B agent(wife).disposition.conscience / 100) / 2) - 0.55) / (0.90 - 0.55), 0, 1), 0, 1)","outcomes":[{"id":"lands","effects":["fact(\u0027tension-spike\u0027, {a: wife, b: other}, channel: \u0027Private\u0027)","add(agent(wife).affect.arousal, 2)"],"contract":{"mustInclude":["She chooses to close the distance without letting Ken see it: she wants him, the reasons she keeps away have gone quiet, and nothing shows."],"mustNot":[]},"endsEncounter":false},{"id":"falls-flat","effects":["fact(\u0027advance-refused\u0027, {a: wife, b: other, beat: \u0027agenda:keep-distance\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["Ken is in the room. She is aware of Dean beside her; she can close the distance without letting him see, or keep it.","She feels the pull and chooses to keep her distance; she does not close it, so there is nothing for Ken to see, and the moment passes unremarked."],"mustNot":[]},"endsEncounter":false}]}],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)"],"contract":{"mustInclude":["Ken is in the room. She is aware of Dean beside her; she can close the distance without letting him see, or keep it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
