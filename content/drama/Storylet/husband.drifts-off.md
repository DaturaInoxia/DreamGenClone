---
kind: Storylet
entryId: husband.drifts-off
scope: Global
title: He drifts off
---

## Description
He sinks back, his eyes going to the fire and the middle distance, and stops watching her.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).need.attention \u003e= 0","strength":"agent(husband).need.attention"},"roles":[{"name":"husband","renders":true,"eligibility":"true","order":0},{"name":"wife","renders":true,"eligibility":"true","order":1}],"preconditions":"present(husband) and together(husband, wife)","interest":"clamp(2 + 10 * (1 - agent(husband).disposition.attentiveness / 100), 0, 12)","tags":["agenda:socialize"],"checks":[],"effects":["add(agent(husband).disposition.attentiveness, -6)","add(agent(husband).affect.tension, -2)"],"contract":{"mustInclude":["He sinks back and stops watching: his eyes go to the fire, the glass, the middle distance, and the room goes on around him without him in it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":4,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
