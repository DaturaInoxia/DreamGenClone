---
kind: FactType
entryId: theme-window
scope: Global
title: A live theme's window
---

## Description
The theme-life bookkeeping: whether a live theme's next-stage beat was eligible on this beat (window = active) or was not (window = paused). The deadline counts active beats only; a paused beat does not advance it, capped so a theme cannot hold a slot forever. Class/needs are not read from the prose.

## Source
- generated: THEMES-LIVE (operator-approved 2026-11-21) (the per-beat eligibility record the pause reads; a release is still derived from the after step and the deadline)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"theme","type":"Text","required":true},{"name":"window","type":"Text","required":true},{"name":"step","type":"Number","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one theme-window per live theme per beat: active when the theme\u0027s next-stage beat was eligible, paused when it was not."}
```
