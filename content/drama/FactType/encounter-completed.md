---
kind: FactType
entryId: encounter-completed
scope: Global
title: encounter-completed
---

## Description
A sexual encounter reaches its end in the scene: release, a clear finish, and the pair separating. Not a scene that cuts away before it is over.

## Source
- legacy: RPThemeSemanticEventMappings#exv2-semencountercompleted,exv3-semencountercompleted (encounter-completed)
- legacy: RPThemeSemanticStatMappings#B98F53FC30A84F35626DF462B13D69AF (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-20 (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A sexual encounter reaches its end in the scene: release, a clear finish, and the pair separating. Not a scene that cuts away before it is over."}
```
