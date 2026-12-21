---
kind: FactType
entryId: husband-neglect-felt
scope: Global
title: husband-neglect-felt
---

## Description
The husband neglects the wife in a way the scene shows (absorbed elsewhere, dismissive, gone from the moment) and she registers it. Not him being busy for a beat.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-husband-neglect-felt (husband-neglect-felt)
- legacy: RPThemeSemanticStatMappings#ow-st-husband-neglect-felt (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"The husband neglects the wife in a way the scene shows (absorbed elsewhere, dismissive, gone from the moment) and she registers it. Not him being busy for a beat.","genesisProposable":true}
```
