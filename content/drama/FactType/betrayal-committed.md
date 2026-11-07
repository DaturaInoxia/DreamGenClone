---
kind: FactType
entryId: betrayal-committed
scope: Global
title: betrayal-committed
---

## Description
Legacy semantic event 'betrayal-committed'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-betrayal-committed (betrayal-committed)
- legacy: RPThemeSemanticStatMappings#ow-st-betrayal-committed (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -5)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027betrayal-committed\u0027."}
```
