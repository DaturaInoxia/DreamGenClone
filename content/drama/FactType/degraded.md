---
kind: FactType
entryId: degraded
scope: Global
title: degraded
---

## Description
Legacy semantic event 'degraded'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-degraded (degraded)
- legacy: RPThemeSemanticStatMappings#ow-st-degraded (SelfRespect decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, -4)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027degraded\u0027."}
```
