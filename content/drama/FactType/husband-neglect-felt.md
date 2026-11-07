---
kind: FactType
entryId: husband-neglect-felt
scope: Global
title: husband-neglect-felt
---

## Description
Legacy semantic event 'husband-neglect-felt'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-husband-neglect-felt (husband-neglect-felt)
- legacy: RPThemeSemanticStatMappings#ow-st-husband-neglect-felt (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027husband-neglect-felt\u0027."}
```
