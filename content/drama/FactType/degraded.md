---
kind: FactType
entryId: degraded
scope: Global
title: degraded
---

## Description
One character humiliates or uses another in an intimate moment (orders them, demeans them, treats them as an object) and the other submits. Not teasing, a joke, or a game both of them enjoy.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-degraded (degraded)
- legacy: RPThemeSemanticStatMappings#ow-st-degraded (SelfRespect decrease)

## Payload
```json
{"category":"LoadBearing","observability":"Interpretive","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, -4)"],"influence":[],"milestoneCandidate":false,"extractionHint":"One character humiliates or uses another in an intimate moment (orders them, demeans them, treats them as an object) and the other submits. Not teasing, a joke, or a game both of them enjoy."}
```
