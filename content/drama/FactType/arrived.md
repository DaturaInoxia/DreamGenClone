---
kind: FactType
entryId: arrived
scope: Global
title: arrived
---

## Description
A character enters the scene's location on the page: walks in, comes through the door, joins the people already there. Not a room being described, a door closing, or someone who was already present.

## Source
- generated: CONTENT-S2.md (section 3.2 arrived)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"loc","type":"Location","required":false}],"effects":[],"influence":[],"milestoneCandidate":true,"extractionHint":"A character enters the scene\u0027s location on the page: walks in, comes through the door, joins the people already there. Not a room being described, a door closing, or someone who was already present.","presenceEffect":"Arrive"}
```
