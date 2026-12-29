---
kind: FactType
entryId: cover-change
scope: Global
title: The pair's cover changed
---

## Description
The pair got under a cover, lost it, or got it back. `a` and `b` are the pair, `to` the cover key now in force (`table` / `blanket` / `water` / `counter` / `curtain` / `dark` / `crowd` / `sofa` / `none`), `how` one of `taken` / `slipped` / `failed` / `recovered`, and `scene` the scene it happened in. It records WHY `dyad.concealment` moved, so a cover is an event in the transcript and not a silent number.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.3 cover-change)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"to","type":"Text","required":true},{"name":"how","type":"Text","required":true},{"name":"scene","type":"Number","required":false},{"name":"scope","type":"Text","required":false},{"name":"zoneId","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The pair\u0027s cover changed in the room: taken, slipped, failed or recovered. The room can see them go under it or come out; nobody sees what happens under it. The frame.* beats write it beside the dyad.concealment write; prose cannot claim a cover change."}
```
