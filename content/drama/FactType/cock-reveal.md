---
kind: FactType
entryId: cock-reveal
scope: Global
title: cock-reveal
---

## Description
A character's erection is revealed or exposed.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-10 (cock-reveal)
- legacy: RPThemeSemanticStatMappings#sv-stm-8 (Desire increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 5)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character\u0027s erection is revealed or exposed."}
```
