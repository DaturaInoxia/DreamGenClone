---
kind: FactType
entryId: guilt-recommitment
scope: Global
title: guilt-recommitment
---

## Description
A character turns guilt into repair: apologizes, recommits to the marriage, and acts on it in the scene. Not a passing pang of guilt.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-guilt-recommitment (guilt-recommitment)
- legacy: RPThemeSemanticStatMappings#ow-st-guilt-recommitment (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character turns guilt into repair: apologizes, recommits to the marriage, and acts on it in the scene. Not a passing pang of guilt."}
```
