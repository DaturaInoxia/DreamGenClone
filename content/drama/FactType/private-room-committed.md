---
kind: FactType
entryId: private-room-committed
scope: Global
title: The wife committed to a private room
---

## Description
The wife and the bound other man have committed to moving to a private room. `a` is the wife, `b` the other man, and `place` is the scenario-generic destination when authored.

## Source
- d628: encounter route independence and private-room willingness plan

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"place","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. world.commit.a-private-room writes it on the Private channel when the pair commit to a private room."}
```
