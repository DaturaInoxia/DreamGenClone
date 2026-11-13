---
kind: Storylet
entryId: ambient.round
scope: Global
title: A round is poured
---

## Description
Someone tops up every glass on the table without being asked, and the room drinks together.

## Source
- generated: CONTENT-S2.md (section 3.3 ambient ambient.round)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact(\u0027drink-taken\u0027, {a: wife}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027ambient.round\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Someone tops up every glass on the table without being asked, and the room drinks together."],"mustNot":[],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":10},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
