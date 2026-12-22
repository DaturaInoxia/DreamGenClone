---
kind: FactType
entryId: encounter-joined
scope: Global
title: Participant joins an open encounter
---

## Description
An accepted `advance:join` adds one concrete other-man agent to an already-open encounter. `encounter` and `scene` identify the durable encounter; `agent` is the joining participant, `by` is the wife whose consented encounter the participant joins, and `path` is the authored join storylet's join path. This fact is emitted only after the wife and joining man accept. Existing encounter participants do not vote on the join and do not acquire blanket consent to later acts.

## Source
- generated: D-527 Phase 3 join lifecycle (2026-12-21)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"encounter","type":"Text","required":true},{"name":"scene","type":"Number","required":true},{"name":"agent","type":"Agent","required":true},{"name":"by","type":"Agent","required":true},{"name":"path","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. SceneLifecyclePass validates and applies this engine-generated membership transition."}
```
