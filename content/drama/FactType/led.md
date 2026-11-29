---
kind: FactType
entryId: led
scope: Global
title: One character leading another somewhere
---

## Description
A PAIR ACTION, not a location: `a` is leading `b` - by the hand, by the wrist, with a nod at the door, with "come with me". It binds them for as long as nothing on the page breaks it, which is the whole point: a close that ends with him being led must not become a beat that opens with her alone. This fact is written but not load-bearing; it carries state until a `following` or a separation supersedes it.

## Source
- generated: B-170 D-076 guard, part 1 (2026-11-26)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Extracted when the pair leaves or moves TOGETHER in a way one of them is directing - he takes her hand and she draws him to the steps, she catches his towel and pushes it into his chest and walks, she says 'come with me' and he comes. Signs: a hand taken, a wrist, 'follow me', a nod at the door, they go up out of the water together. NOT extracted when they merely share a room, and NOT when he follows her without being led (that is `following`)."}
```
