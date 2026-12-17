---
kind: FactType
entryId: encounter-frame
scope: Global
title: The encounter's stable frame
---

## Description
D-379: the per-kind packet's selected cell, frozen as one stable record for one encounter. It is written once, beside
the scene-open fact, when the encounter opens, and carries the selected policy cell's id, the ONE budget, the ONE
finish behavior, the start-rung mode, the location policy and the current/route locations. Every argument is a string
or a decimal (booleans persist as numeric 0/1); the writer and the reader use exactly these names; readers take the
LATEST encounter-frame fact for the open encounter.

## Source
- operator: D-379B ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN (2026-12-14, the persistence contract in its sections 2A.4 and 2B.5)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"encounter","type":"Number","required":true},{"name":"scene","type":"Number","required":true},{"name":"policyId","type":"Text","required":true},{"name":"situation","type":"Text","required":true},{"name":"durationIntent","type":"Text","required":true},{"name":"actBudget","type":"Number","required":true},{"name":"finishAllowed","type":"Number","required":true},{"name":"startRungMode","type":"Text","required":true},{"name":"locationPolicy","type":"Text","required":true},{"name":"routeRequired","type":"Number","required":true},{"name":"mayRouteToPrivate","type":"Number","required":true},{"name":"privacyFloor","type":"Number","required":true},{"name":"openSceneLocationId","type":"Text","required":true},{"name":"currentLocationId","type":"Text","required":true},{"name":"routeDestinationId","type":"Text","required":false},{"name":"routeCompletedAtStep","type":"Number","required":false},{"name":"budgetReason","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one encounter-frame when an encounter opens; it is the stable policy and place record every continuation beat reads."}
```
