---
kind: Storylet
entryId: husband.settle-in
scope: Global
title: He settles in
---

## Description
He takes a chair where he can see the room, sets his drink down and stays put. He is not going anywhere.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003e= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","renders":true,"eligibility":"true","order":0},{"name":"wife","renders":true,"eligibility":"true","order":1}],"preconditions":"present(husband) and together(husband, wife)","interest":"clamp(3 + 8 * (agent(husband).need.attention / 100) + 6 * (agent(husband).disposition.attentiveness / 100), 0, 12)","tags":["agenda:socialize"],"checks":[],"effects":["add(agent(husband).disposition.attentiveness, 2)","add(agent(husband).affect.tension, 1)"],"contract":{"mustInclude":["He settles in where he can see the room and stays: the chair, the glass he does not drink, the party going on around him. He is not going anywhere."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
