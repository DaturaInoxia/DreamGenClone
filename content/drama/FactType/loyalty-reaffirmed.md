---
kind: FactType
entryId: loyalty-reaffirmed
scope: Global
title: loyalty-reaffirmed
---

## Description
A character reaffirms loyalty to the marriage in words or a decisive act: turns the other man down, declares the commitment, chooses the husband publicly. Not a warm moment that merely implies it.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-loyalty-reaffirmed (loyalty-reaffirmed)
- legacy: RPThemeSemanticStatMappings#ow-st-loyalty-reaffirmed (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Commitment","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 4)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character reaffirms loyalty to the marriage in words or a decisive act: turns the other man down, declares the commitment, chooses the husband publicly. Not a warm moment that merely implies it."}
```
