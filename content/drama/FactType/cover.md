---
kind: FactType
entryId: cover
scope: Global
title: A pair under cover
---

## Description
A dyad or multi-participant set hidden together: under the table, under the blanket, in the water, behind the counter, behind a sofa. `a` and `b` are the primary pair, optional `participants` carries the canonical semicolon-separated agent ids when 3+ participants share the cover, and `kind` is the short label (table / blanket / water / counter / sofa / none); `none` releases it. All covered participants are concealed from everyone outside the cover group while it is in force, so none are sighted and their acts are not automatically visible to an outside third party in the room; they still see each other.

## Source
- generated: AWARENESS-PROFILES-FIT.md (cover)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"kind","type":"Text","required":true},{"name":"participants","type":"Text","required":false},{"name":"scope","type":"Text","required":false},{"name":"zoneId","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. Content effects write it (channel Private) when a beat puts the pair under one cover; the kind \u0027none\u0027 releases it. The pair are not sighted and their acts are not automatically visible to a third party in the room."}
```
