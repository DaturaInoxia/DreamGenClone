---
kind: FactType
entryId: husband-attentive
scope: Global
title: husband-attentive
---

## Description
The husband gives the wife focused attention the scene shows: asks about her, watches her, chooses her over the room. Not routine co-presence or a single kind line.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-husband-attentive (husband-attentive)
- legacy: RPThemeSemanticStatMappings#ow-st-husband-attentive (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The husband gives the wife focused attention the scene shows: asks about her, watches her, chooses her over the room. Not routine co-presence or a single kind line.","genesisProposable":true}
```
