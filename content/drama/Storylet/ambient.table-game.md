---
kind: Storylet
entryId: ambient.table-game
scope: Global
title: A table game starts
---

## Description
A deck of cards comes out and a few people pull their chairs in to play.

## Source
- generated: CONTENT-S2.md (section 3.3 ambient ambient.table-game)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"background","eligibility":"true","renders":true,"order":0}],"preconditions":"true","interest":"1","tags":["content:ambient"],"checks":[],"effects":["fact(\u0027game-played\u0027, {a: background}, channel: \u0027Public\u0027)","fact(\u0027scene-beat\u0027, {code: \u0027ambient.table-game\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["A deck of cards comes out and a few people pull their chairs in to play."],"mustNot":[],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":10},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
