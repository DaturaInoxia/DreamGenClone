---
kind: FactType
entryId: self-reclamation
scope: Global
title: self-reclamation
---

## Description
Legacy semantic event 'self-reclamation'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-self-reclamation (self-reclamation)
- legacy: RPThemeSemanticStatMappings#ow-st-self-reclamation (SelfRespect increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027self-reclamation\u0027."}
```
