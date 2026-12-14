---
kind: FactType
entryId: garment-changed
scope: Global
title: garment-changed
---

## Description
An article slot now holds a different garment: a dress swapped for a robe, shoes for heels. The over argument names what it replaced, so the change is carried forward and nothing silently reappears (D-135).

## Source
- generated: D-135 wardrobe state (2026-11-30)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Wardrobe","args":[{"name":"agent","type":"Agent","required":true},{"name":"article","type":"Tag","required":true},{"name":"garment","type":"Text","required":true},{"name":"assetId","type":"Text","required":false},{"name":"over","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"A character changes an article of clothing for a different one, with the change shown on the page; the over argument names the garment it replaced."}
```
