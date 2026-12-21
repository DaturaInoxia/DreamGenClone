---
kind: Storylet
entryId: ambient.music
scope: Global
title: The music changes
---

## Description
The music shifts to something older and slower, and the mood of the room shifts with it.

## Source
- generated: CONTENT-S2.md (section 3.3 ambient ambient.music)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact(\u0027scene-beat\u0027, {code: \u0027ambient.music\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["The music shifts to something older and slower, and the mood of the room shifts with it."],"mustNot":[],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":10},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
