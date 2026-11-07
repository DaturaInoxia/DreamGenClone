---
kind: FactType
entryId: lying-to-husband
scope: Global
title: lying-to-husband
---

## Description
Legacy semantic event 'lying-to-husband'.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-lying-to-husband (lying-to-husband)
- legacy: RPThemeSemanticStatMappings#ow-st-lying-to-husband (Loyalty decrease)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Disclosure","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.conscience, -3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Legacy semantic event \u0027lying-to-husband\u0027."}
```
