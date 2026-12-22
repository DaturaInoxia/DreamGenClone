---
kind: FactType
entryId: encounter-joined
scope: Global
title: A participant joined an open encounter
---

## Description
Engine-authored membership event for an accepted join: `encounter` and `scene` identify the open encounter, `agent` is the joining participant, `by` is the initiator, and `path` records the join route. It is never inferred from prose.

## Source
- operator-approved: D-527 Phase 6 content migration; join event contract in handoffs 01, 04, and 05

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"encounter","type":"Number","required":true},{"name":"scene","type":"Number","required":true},{"name":"agent","type":"Agent","required":true},{"name":"by","type":"Agent","required":true},{"name":"path","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The encounter lifecycle writes this only after a join beat is accepted by the required participants."}
```
