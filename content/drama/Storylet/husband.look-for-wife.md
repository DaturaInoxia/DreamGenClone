---
kind: Storylet
entryId: husband.look-for-wife
scope: Global
title: He goes looking for her
---

## Description
She is not where she was. He sets his glass down and goes to find her.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003e= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","renders":true,"eligibility":"true","order":0},{"name":"wife","renders":true,"eligibility":"true","order":1}],"preconditions":"present(husband) and not together(husband, wife) and agent(husband).disposition.attentiveness \u003e= 20 and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027watch-response\u0027, {a: husband}))","interest":"clamp(6 + 10 * (agent(husband).disposition.attentiveness / 100) + 8 * (agent(husband).affect.tension / 100), 0, 24)","tags":["agenda:watchful"],"checks":[],"effects":["move_to(\u0027husband\u0027, \u0027wife\u0027)","fact(\u0027stepped-out\u0027, {a: husband}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["He notices she is not where she was and goes to find her: the leaving, the search through the house, and the moment he comes upon her with the other man - alone with him, compromised, the affair not named and not confronted."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a confrontation about the affair or a naming of it","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
