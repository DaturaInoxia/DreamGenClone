---
kind: FactType
entryId: boundary-asserted
scope: Global
title: boundary-asserted
---

## Description
A character states and holds a limit in the scene: refuses an act, names what they will not do, and the other party accepts it. Not a passing hesitation, and not a limit stated and then overridden. A wish to postpone or a plan for later ("not now", "come back at midnight", "after the party") is not a boundary: it is a deferral and belongs to the plan/decision facts. A boundary is a NO to the act in this scene.

## Source
- legacy: RPThemeSemanticEventMappings#ow-ev-boundary-asserted (boundary-asserted)
- legacy: RPThemeSemanticStatMappings#ow-st-boundary-asserted (SelfRespect increase)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true}],"effects":["add(agent(a).disposition.selfRegard, 3)"],"influence":[],"milestoneCandidate":false,"extractionHint":"A character states and holds a limit in the scene: refuses an act, names what they will not do, and the other party accepts it. Not a passing hesitation, and not a limit stated and then overridden. A wish to postpone or a plan for later (\"not now\", \"come back at midnight\", \"after the party\") is not a boundary: it is a deferral and belongs to the plan/decision facts. A boundary is a NO to the act in this scene."}
```
