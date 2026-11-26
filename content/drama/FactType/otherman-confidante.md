---
kind: FactType
entryId: otherman-confidante
scope: Global
title: otherman-confidante
---

## Description
The OtherMan builds emotional intimacy by attentively listening and understanding the Wife.

## Source
- legacy: RPThemeSemanticEventMappings#dd3e8634ec7511f535cc3d3d6aea4449 (otherman-confidante)
- legacy: RPThemeSemanticEventMappings#ea1f69ab7d92a0c04d944938ccf1c61e (otherman-confidante)
- legacy: RPThemeSemanticStatMappings#482c57dd5188bf698f85abd93660601b (Loyalty decrease)
- legacy: RPThemeSemanticStatMappings#48bebfe82999976d3c317fe23628cbfa (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#8d9d610a85eacffbcbf6328bb79d0254 (Restraint decrease)
- legacy: RPThemeSemanticStatMappings#c0d1034e3c42946873be8f6e505ab171 (Loyalty decrease)

## Payload
```json
{"category":"Texture","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)","add(agent(a).disposition.impulseControl, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The OtherMan builds emotional intimacy by attentively listening and understanding the Wife.","genesisProposable":true}
```
