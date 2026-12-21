---
kind: FactType
entryId: cum-on-face
scope: Global
title: cum-on-face
---

## Description
Ejaculation lands on a character's face in the scene. Not a description of sex that does not name it.

## Source
- legacy: RPThemeSemanticEventMappings#3817CEF1FF2CCAC15F60D63E122E2C53 (cum-on-face)
- legacy: RPThemeSemanticEventMappings#ex-sem-12 (cum-on-face)
- legacy: RPThemeSemanticStatMappings#571E5DA388B4C6E3F45A1873C818DDF3 (Desire increase)
- legacy: RPThemeSemanticStatMappings#5f01b70028c247d49edce9d685ba4a68 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#77DE875237D103971DF78213C39A9FE8 (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#F46526B81E4669EDA360D5245BAD287A (SelfRespect decrease)
- legacy: RPThemeSemanticStatMappings#ex-stm-16 (Desire increase)
- legacy: RPThemeSemanticStatMappings#ex-stm-17 (SelfRespect decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).sex.libido, 3)","add(agent(a).disposition.selfRegard, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Ejaculation lands on a character\u0027s face in the scene. Not a description of sex that does not name it."}
```
