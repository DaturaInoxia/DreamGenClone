---
kind: FactType
entryId: dual-stimulation
scope: Global
title: dual-stimulation
---

## Description
A character is stimulated in two ways at once in the scene (two partners, hands and mouth, touch with penetration) and the prose shows both. Not a single act described at length.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-8 (dual-stimulation)
- legacy: RPThemeSemanticStatMappings#sv-stm-10 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#sv-stm-7 (Desire increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -1)","add(agent(a).sex.libido, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character is stimulated in two ways at once in the scene (two partners, hands and mouth, touch with penetration) and the prose shows both. Not a single act described at length."}
```
