---
kind: FactType
entryId: otherman-dominant
scope: Global
title: otherman-dominant
---

## Description
The OtherMan uses confident, direct physical presence and certainty.

## Source
- legacy: RPThemeSemanticEventMappings#1dd269787e6011eaf8bd4ea3330324df (otherman-dominant)
- legacy: RPThemeSemanticEventMappings#3906d022c465b824ef2eef87a39e1c7b (otherman-dominant)
- legacy: RPThemeSemanticStatMappings#3ebb11f8d69d33a278aabdf6868c3cd5 (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#4ac5252bf1c09a6aa7a1dabdb64bb8ab (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#a73ec0387dd783ec8762756be36f968d (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#e8acb7fba265a9b5e46086367e249eef (Restraint decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan uses confident, direct physical presence and certainty.","genesisProposable":true}
```
