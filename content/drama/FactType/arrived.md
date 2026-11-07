---
kind: FactType
entryId: arrived
scope: Global
title: arrived
---

## Description
A character changes location: enters or leaves a place. A door closing, or a room being described, is not an arrival.

## Source
- generated: CONTENT-S2.md (section 3.2 arrived)

## Payload
```json
{"category":"LoadBearing","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"loc","type":"Location","required":false}],"effects":[],"influence":[],"milestoneCandidate":true,"extractionHint":"A character changes location: enters or leaves a place. A door closing, or a room being described, is not an arrival."}
```
