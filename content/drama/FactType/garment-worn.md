---
kind: FactType
entryId: garment-worn
scope: Global
title: garment-worn
---

## Description
A character puts on an article of clothing, or is first shown wearing it in the session. The article names the body slot from the fixed wardrobe vocabulary; the garment carries the descriptive words the prose used. State of dress is tracked per article (D-135).

## Source
- generated: D-135 wardrobe state (2026-11-30)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Wardrobe","args":[{"name":"agent","type":"Agent","required":true},{"name":"article","type":"Tag","required":true},{"name":"garment","type":"Text","required":true},{"name":"assetId","type":"Text","required":false},{"name":"detail","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"A character puts on or is shown wearing an article of clothing, with the dressing shown on the page."}
```
