---
kind: FactType
entryId: otherman-mysterious
scope: Global
title: otherman-mysterious
---

## Description
The OtherMan draws the Wife in through mystery and controlled revelation.

## Source
- legacy: RPThemeSemanticEventMappings#0b8d324d961538a6bcc988de0fd38ac5 (otherman-mysterious)
- legacy: RPThemeSemanticEventMappings#226dc38b19d1373594f61333ad7c0771 (otherman-mysterious)
- legacy: RPThemeSemanticStatMappings#846a2d198a3c72a4916663a5657d48b2 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#8b6008b2f4714640af72366500faae05 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#a0918efb3770a06382dcf2ca1cd51168 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#d30f8a28ce25bfbeed02bc9a854f6a70 (Restraint decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -2)","add(agent(a).disposition.conscience, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan draws the Wife in through mystery and controlled revelation.","genesisProposable":true}
```
