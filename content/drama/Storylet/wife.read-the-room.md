---
kind: Storylet
entryId: wife.read-the-room
scope: Global
title: Read the room before she moves
---

## Description
A pre-advance, not an act: she takes the room in before she moves - who is watching, where the husband is, how much time they have - and what she decides to do with it. Nothing is touched and the encounter does not open.

## Source
- generated: D-446 (2026-12-18, mirrored pre-advance parity for the advance/response model)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003e= 0","strength":"1 + agent(wife).need.attention"},"preconditions":"present(wife) and present(other) and together(wife, other)","interest":"clamp(4 + 10 * (agent(wife).disposition.discretion / 100) + 8 * (agent(wife).disposition.perceptiveness / 100), 0, 22)","tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[],"effects":["add(agent(wife).disposition.discretion, 1)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["She takes the room in before she moves: who is watching, where the husband is, how much time they have, and what she decides to do with it."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair"],"stopCondition":"Stop when the moment has passed.","covertActions":[],"mustIncludeByRung":null},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}]}
```
