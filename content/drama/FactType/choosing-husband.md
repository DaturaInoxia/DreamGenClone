---
kind: FactType
entryId: choosing-husband
scope: Global
title: choosing-husband
---

## Description
Legacy semantic event 'choosing-husband'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-choosing-husband (choosing-husband)
- legacy: RPThemeSemanticStatMappings#ow-st-choosing-husband (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027choosing-husband\u0027."}
```
