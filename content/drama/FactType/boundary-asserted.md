---
kind: FactType
entryId: boundary-asserted
scope: Global
title: boundary-asserted
---

## Description
Legacy semantic event 'boundary-asserted'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-boundary-asserted (boundary-asserted)
- legacy: RPThemeSemanticStatMappings#ow-st-boundary-asserted (SelfRespect increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027boundary-asserted\u0027."}
```
