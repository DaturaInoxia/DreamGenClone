---
kind: FactType
entryId: theme-ignited
scope: Global
title: A theme took a slot
---

## Description
The ignition engine's bookkeeping: a theme became live in the dominant or secondary slot, on this beat. Its class decides the gate it passed (a scene-opening or ambient theme ignites between scenes, a scene-transforming theme may ignite mid-scene and adds its condition to the scene).

## Source
- generated: THEMES-IGNITE (operator-approved 2026-11-21) (the live-slot record; a release is derived from the after theme-step and the deadline, never a second fact)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Presence","args":[{"name":"theme","type":"Text","required":true},{"name":"slot","type":"Text","required":true},{"name":"class","type":"Text","required":true},{"name":"step","type":"Number","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one theme-ignited when a theme takes a slot."}
```
