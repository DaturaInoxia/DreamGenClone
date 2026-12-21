---
kind: FactType
entryId: garment-adjusted
scope: Global
title: garment-adjusted
---

## Description
A worn article's state of dress changes without coming off: unbuttoned, opened, untucked, pulled aside, pushed down. The article stays on the body and the detail carries the new state in words (D-135).

## Source
- generated: D-135 wardrobe state (2026-11-30)

## Payload
```json
{"category":"LoadBearing","observability":"Observable","outcomeClass":"Wardrobe","args":[{"name":"agent","type":"Agent","required":true},{"name":"article","type":"Tag","required":true},{"name":"detail","type":"Text","required":true},{"name":"garment","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"A worn article of clothing is unbuttoned, opened, untucked, pulled aside or pushed down but stays on the body."}
```
