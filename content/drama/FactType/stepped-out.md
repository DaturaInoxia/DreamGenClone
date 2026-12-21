---
kind: FactType
entryId: stepped-out
scope: Global
title: stepped-out
---

## Description
A character stepped outside for air.

## Source
- generated: CONTENT-S2.md (section 3.2 stepped-out)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true}],"effects":["add(agent(a).affect.tension, -5)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character stepped outside for air."}
```
