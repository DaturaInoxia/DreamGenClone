---
kind: FactType
entryId: wife-orgasm
scope: Global
title: wife-orgasm
---

## Description
The wife reaches orgasm.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-7 (wife-orgasm)
- legacy: RPThemeSemanticStatMappings#sv-stm-6 (Desire increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 4)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The wife reaches orgasm."}
```
