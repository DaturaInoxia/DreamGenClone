---
kind: FactType
entryId: facade-stepped-aside
scope: Global
title: Briefly separated at the party
---

## Description
The wife and the other man are through the door â€” the hallway, the garden, the den â€” while the husband is still in the party room one room away. The leaving was casual and nobody explained it. `a` is the wife, `b` the other man, `where` the room they stepped into.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (the legacy Public Facade definition: present-and-unaware husband, adjacent space or concealed in plain sight, exhibitionist display, composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (the fact the facade-stepped-aside act writes)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"where","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The public-facade focus act writes it (channel Private)."}
```
