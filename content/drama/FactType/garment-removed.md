---
kind: FactType
entryId: garment-removed
scope: Global
title: garment-removed
---

## Description
A character takes an article of clothing off. The article stays in the session record so the state can say it is not worn; it does not silently reappear (D-135).

## Source
- generated: D-135 wardrobe state (2026-11-30)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Wardrobe","args":[{"name":"agent","type":"Agent","required":true},{"name":"article","type":"Tag","required":true},{"name":"garment","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"A character takes off an article of clothing; the prose shows it coming off the body."}
```
