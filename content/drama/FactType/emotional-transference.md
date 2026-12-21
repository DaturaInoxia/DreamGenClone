---
kind: FactType
entryId: emotional-transference
scope: Global
title: emotional-transference
---

## Description
A character's feeling for one person is displaced onto another and the scene shows it: seeking from the other man what the husband no longer gives, or answering the husband as if he were the other man. Not ordinary tenderness.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-emotional-transference (emotional-transference)
- legacy: RPThemeSemanticStatMappings#ow-st-emotional-transference (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character\u0027s feeling for one person is displaced onto another and the scene shows it: seeking from the other man what the husband no longer gives, or answering the husband as if he were the other man. Not ordinary tenderness."}
```
