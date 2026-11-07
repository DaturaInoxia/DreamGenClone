---
kind: FactType
entryId: mutual-engagement
scope: Global
title: mutual-engagement
---

## Description
All parties are mutually engaged in the same intimate moment.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-5 (mutual-engagement)
- legacy: RPThemeSemanticStatMappings#sv-stm-5 (Restraint decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"All parties are mutually engaged in the same intimate moment."}
```
