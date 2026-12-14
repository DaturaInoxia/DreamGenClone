---
kind: FactType
entryId: time-jump
scope: Global
title: The clock jumped past the scene's band
---

## Description
The engine's record that a beat's elapsed story time went past what its scene band could hold: a declared skip (the deferred appointment, the night between days), a montage, a clamped cue, or an over-band draw. The page states the jump; the journal records why. Never extracted from prose.

## Source
- generated: TIME-SYSTEM-DESIGN.md (section 4.2 time-jump)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"minutes","type":"Number","required":true},{"name":"band","type":"Text","required":true},{"name":"reason","type":"Text","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine writes one when a beat's elapsed story time passes its scene band (a declared skip, a montage, a clamped cue, or an over-band draw); the page states the jump."}
```
