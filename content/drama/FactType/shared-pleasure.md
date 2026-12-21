---
kind: FactType
entryId: shared-pleasure
scope: Global
title: shared-pleasure
---

## Description
Two characters each experience pleasure in the same act and the prose shows both. Not one character's pleasure described from outside.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-2 (shared-pleasure)
- legacy: RPThemeSemanticStatMappings#sv-stm-2 (Desire increase)
- legacy: RPThemeSemanticStatMappings#sv-stm-9 (Restraint decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 3)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Two characters each experience pleasure in the same act and the prose shows both. Not one character\u0027s pleasure described from outside."}
```
