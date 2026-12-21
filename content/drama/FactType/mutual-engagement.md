---
kind: FactType
entryId: mutual-engagement
scope: Global
title: mutual-engagement
---

## Description
Two or more characters are both actively involved in the same intimate act, and the prose shows each one's participation. Not one character acting while the other merely allows it.

## Source
- legacy: RPThemeSemanticEventMappings#sv-sem-5 (mutual-engagement)
- legacy: RPThemeSemanticStatMappings#sv-stm-5 (Restraint decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.impulseControl, -1)"],"influence":[],"milestoneCandidate":false,"extractionHint":"Two or more characters are both actively involved in the same intimate act, and the prose shows each one\u0027s participation. Not one character acting while the other merely allows it."}
```
