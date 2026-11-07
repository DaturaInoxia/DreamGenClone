---
kind: FactType
entryId: consensual-corruption
scope: Global
title: consensual-corruption
---

## Description
A character is willingly corrupted or drawn into transgression.

## Source
- legacy: RPThemeSemanticEventMappings#0C51B09F52E2C14CC74565059F4F99C1 (consensual-corruption)
- legacy: RPThemeSemanticEventMappings#ex-sem-11 (consensual-corruption)
- legacy: RPThemeSemanticStatMappings#3E6EE9A19741A5C2D6F81392AD53B1B9 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#BA4DDDE6F10ABECF0705B2DD1D2B990F (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#ex-stm-14 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#ex-stm-15 (SelfRespect decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, -2)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character is willingly corrupted or drawn into transgression."}
```
