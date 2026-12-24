---
kind: FactType
entryId: encounter-joined
scope: Global
title: A participant joins an open encounter
---

## Description
An accepted `advance:join` adds one concrete other-man agent to an already-open encounter. `encounter` and `scene` identify the durable encounter; `agent` is the joining participant, `by` is the wife whose consented encounter the participant joins, and `path` is the authored join storylet's join path. This fact is emitted only after the wife and joining man accept. Existing encounter participants do not vote on the join and do not acquire blanket consent to later acts. It is never inferred from prose.

## Source
- operator-approved: D-527 Phase 6 content migration and Phase 3 join lifecycle; join event contract in handoffs 01, 04, and 05

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"encounter","type":"Text","required":true},{"name":"scene","type":"Number","required":true},{"name":"agent","type":"Agent","required":true},{"name":"by","type":"Agent","required":true},{"name":"path","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. SceneLifecyclePass validates and applies this engine-generated membership transition."}
```
