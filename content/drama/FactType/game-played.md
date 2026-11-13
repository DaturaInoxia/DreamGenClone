---
kind: FactType
entryId: game-played
scope: Global
title: game-played
---

## Description
A party game was played.

## Source
- generated: CONTENT-S2.md (section 3.2 game-played)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true}],"effects":["add(agent(a).need.attention, 5)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A party game was played."}
```
