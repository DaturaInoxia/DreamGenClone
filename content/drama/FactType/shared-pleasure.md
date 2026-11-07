---
kind: FactType
entryId: shared-pleasure
scope: Global
title: shared-pleasure
---

## Description
Pleasure is shared between the participants.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-2 (shared-pleasure)
- legacy: RPThemeSemanticStatMappings#sv-stm-2 (Desire increase)
- legacy: RPThemeSemanticStatMappings#sv-stm-9 (Restraint decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 3)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Pleasure is shared between the participants."}
```
