---
kind: FactType
entryId: cast-admitted
scope: Global
title: A new cast member is admitted mid-session
---

## Description
An atomic mid-session cast admission introduces a new other-man principal to the session after step-0 genesis. `agent` is the concrete admitted agent id, `role` is the admitted cast role (`other`), `definition` is the authored `CharacterDefinition` id, `loc` is the explicit arrival location id or `off-stage`, and `origin` is the authored `OriginType` id for the wife pair. This fact is emitted only by the engine on a `CastAdmission` journal step and never joins an open encounter. It is never inferred from prose.

## Source
- operator-approved: D-527 Phase 5 Slice 5B mid-session cast admission; I-68, DQ-14=A, DQ-16=1+X+R1, DQ-18=A, Handoff 09 section 4

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"agent","type":"Agent","required":true},{"name":"role","type":"Text","required":true},{"name":"definition","type":"Text","required":true},{"name":"loc","type":"Text","required":true},{"name":"origin","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. CastAdmissionBuilder emits this engine-generated durable admission fact on a CastAdmission journal step."}
```
