---
kind: FactType
entryId: choosing-husband
scope: Global
title: choosing-husband
---

## Description
A character deliberately chooses the husband over the other man in a moment that could have gone either way: declines the other's invitation, leaves with the husband, ends the affair. Not routine marital affection.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-choosing-husband (choosing-husband)
- legacy: RPThemeSemanticStatMappings#ow-st-choosing-husband (Loyalty increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character deliberately chooses the husband over the other man in a moment that could have gone either way: declines the other\u0027s invitation, leaves with the husband, ends the affair. Not routine marital affection."}
```
