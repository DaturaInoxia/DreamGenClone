---
kind: FactType
entryId: emotional-transference
scope: Global
title: emotional-transference
---

## Description
Legacy semantic event 'emotional-transference'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-emotional-transference (emotional-transference)
- legacy: RPThemeSemanticStatMappings#ow-st-emotional-transference (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027emotional-transference\u0027."}
```
