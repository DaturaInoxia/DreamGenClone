---
kind: FactType
entryId: betrayal-committed
scope: Global
title: betrayal-committed
---

## Description
A character commits a betrayal of the marriage or of a trust: a sexual or romantic act with someone else, or a deliberate breach of a promise that matters. Not a small letdown, a white lie, or a secret kept to spare someone's feelings.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-betrayal-committed (betrayal-committed)
- legacy: RPThemeSemanticStatMappings#ow-st-betrayal-committed (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -5)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character commits a betrayal of the marriage or of a trust: a sexual or romantic act with someone else, or a deliberate breach of a promise that matters. Not a small letdown, a white lie, or a secret kept to spare someone\u0027s feelings."}
```
