---
kind: FactType
entryId: husband-attentive
scope: Global
title: husband-attentive
---

## Description
Legacy semantic event 'husband-attentive'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-husband-attentive (husband-attentive)
- legacy: RPThemeSemanticStatMappings#ow-st-husband-attentive (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 2)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027husband-attentive\u0027."}
```
