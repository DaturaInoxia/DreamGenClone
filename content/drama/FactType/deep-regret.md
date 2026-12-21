---
kind: FactType
entryId: deep-regret
scope: Global
title: deep-regret
---

## Description
Legacy semantic event 'deep-regret'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-deep-regret (deep-regret)
- legacy: RPThemeSemanticStatMappings#ow-st-deep-regret (SelfRespect decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, -3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027deep-regret\u0027."}
```
