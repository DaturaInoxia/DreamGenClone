---
kind: FactType
entryId: guilt-recommitment
scope: Global
title: guilt-recommitment
---

## Description
Legacy semantic event 'guilt-recommitment'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-guilt-recommitment (guilt-recommitment)
- legacy: RPThemeSemanticStatMappings#ow-st-guilt-recommitment (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027guilt-recommitment\u0027."}
```
