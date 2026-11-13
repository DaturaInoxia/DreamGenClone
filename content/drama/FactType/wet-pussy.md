---
kind: FactType
entryId: wet-pussy
scope: Global
title: wet-pussy
---

## Description
A woman's arousal is made visible or described in the scene (wetness). Not a general statement that she is turned on.

## Source
- legacy: RPThemeSemanticEventMappings#7147361D8FA6D2D108A9E045A1502EDD (wet-pussy)
- legacy: RPThemeSemanticEventMappings#ex-sem-13 (wet-pussy)
- legacy: RPThemeSemanticStatMappings#2A03B5F041D7C5DA87827F4AC808BD95 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#3294BF7864A689BFD8D61EEF15468EA4 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-18 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-19 (Restraint decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -2)","add(agent(a).sex.libido, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A woman\u0027s arousal is made visible or described in the scene (wetness). Not a general statement that she is turned on."}
```
