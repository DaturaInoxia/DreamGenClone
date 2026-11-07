---
kind: FactType
entryId: loyalty-reaffirmed
scope: Global
title: loyalty-reaffirmed
---

## Description
Legacy semantic event 'loyalty-reaffirmed'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-loyalty-reaffirmed (loyalty-reaffirmed)
- legacy: RPThemeSemanticStatMappings#ow-st-loyalty-reaffirmed (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 4)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027loyalty-reaffirmed\u0027."}
```
