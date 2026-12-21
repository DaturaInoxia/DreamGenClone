---
kind: FactType
entryId: consensual-contact
scope: Global
title: consensual-contact
---

## Description
Consensual physical contact that increases desire.

## Source
- legacy: RPThemeSemanticEventMappings#exv2-sem-7 (consensual-contact)
- legacy: RPThemeSemanticEventMappings#sv-sem-1 (consensual-contact)
- legacy: RPThemeSemanticStatMappings#sv-stm-1 (Desire increase)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Consensual physical contact that increases desire."}
```
