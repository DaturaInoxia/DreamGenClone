---
kind: FactType
entryId: otherman-competent
scope: Global
title: otherman-competent
---

## Description
The OtherMan demonstrates physical competence, strength, or acts of service that draw the Wife.

## Source
- legacy: RPThemeSemanticEventMappings#929fc487c9ce2e159cb6b01c4f35c1f8 (otherman-competent)
- legacy: RPThemeSemanticEventMappings#e099c75436b636e12e22af71c7cb8c2c (otherman-competent)
- legacy: RPThemeSemanticStatMappings#92e028cfdfb60f68ddabd6d8a6f8dfed (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#ba24c78ac7c557b4bf6929b7287e4a58 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#c4a61579358f745cd0b8b4e393457076 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#d36bf9959d6e0969a195a7ea04f92845 (Restraint decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan demonstrates physical competence, strength, or acts of service that draw the Wife.","genesisProposable":true}
```
