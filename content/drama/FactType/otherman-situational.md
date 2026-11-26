---
kind: FactType
entryId: otherman-situational
scope: Global
title: otherman-situational
---

## Description
The OtherMan exploits proximity or circumstance as the seduction catalyst.

## Source
- legacy: RPThemeSemanticEventMappings#8e43e207f118c44ab47e757ade507c1e (otherman-situational)
- legacy: RPThemeSemanticEventMappings#92045f07998900015891f157b450dc2d (otherman-situational)
- legacy: RPThemeSemanticStatMappings#1b0b166c41c68ab272a0b39296b13348 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#6d5ac9f4b8355f022600f47fc78d2222 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#f5223016011f7df83ab943479526d426 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#fd2f492609334d0f944e6257f11d1891 (Loyalty decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -2)","add(agent(a).disposition.conscience, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan exploits proximity or circumstance as the seduction catalyst.","genesisProposable":true}
```
