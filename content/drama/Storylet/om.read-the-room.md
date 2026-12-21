---
kind: Storylet
entryId: om.read-the-room
scope: Global
title: He reads the room
---

## Description
He takes the room in before he moves: who is watching, where the husband is, how much time he has.

## Source
- generated: D-186 idle beats (2026-12-04)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).need.attention \u003e= 0","strength":"agent(other).need.attention"},"roles":[{"name":"other","renders":true,"eligibility":"true","order":0},{"name":"wife","renders":true,"eligibility":"true","order":1}],"preconditions":"present(other) and present(wife) and together(other, wife)","interest":"clamp(4 + 10 * (agent(other).disposition.discretion / 100) + 8 * (agent(other).disposition.perceptiveness / 100), 0, 22)","tags":["agenda:opportunity"],"checks":[],"effects":["add(agent(other).disposition.discretion, 1)","add(agent(other).affect.tension, 2)"],"contract":{"mustInclude":["He takes the room in before he moves: who is watching, where the husband is, how much time they have, and what he decides to do with it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair","a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)","a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)","a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)","a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)"],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
