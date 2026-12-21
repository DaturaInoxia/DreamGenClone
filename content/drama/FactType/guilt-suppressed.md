---
kind: FactType
entryId: guilt-suppressed
scope: Global
title: guilt-suppressed
---

## Description
Legacy semantic event 'guilt-suppressed'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-guilt-suppressed (guilt-suppressed)
- legacy: RPThemeSemanticStatMappings#ow-st-guilt-suppressed (Loyalty decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027guilt-suppressed\u0027."}
```
