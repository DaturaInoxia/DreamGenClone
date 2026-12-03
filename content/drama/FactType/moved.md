---
kind: FactType
entryId: moved
scope: Global
title: moved
---

## Description
A character relocates from one place to another across the beat: to another room, another building, another part of the grounds. Not a change of posture or a step across the room.

## Source
- generated: CONTENT-S2.md (section 3.2 moved)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"loc","type":"Location","required":false}],"effects":[],"influence":[],"milestoneCandidate":true,"extractionHint":"A character relocates from one place to another across the beat: to another room, another building, another part of the grounds. Not a change of posture or a step across the room. When several characters walk to a new place together, EACH walker gets their own moved fact naming the destination in loc - one arrival never carries the others.","presenceEffect":"Move"}
```
