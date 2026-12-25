---
kind: FactType
entryId: recorded
scope: Global
title: A recording of the pair exists
---

## Description
A photograph or a video of the pair exists: `a` and `b` are who it shows, `how` how it was made (`camera` / `phone` / `photo` / `video`) and `holder` who holds it. `loc` is where the footage was caught and `source` is the `camera-planted` fact that caught it. It is a STANDING proposition: unlike every other fact it keeps existing after the moment, it can be found, kept, shown and used as leverage, and it sees when nobody is in the room. Cover does not help against it and it makes no sound. D-565: the engine's camera capture pass writes it only after an actual intimate act at the camera's place; planting a camera writes no recording.

## Source
- generated: SCENE-FRAMING-DESIGN.md (S4 recorded)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Perception","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Text","required":true},{"name":"holder","type":"Agent","required":true},{"name":"loc","type":"Location","required":false},{"name":"source","type":"Text","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The engine's camera capture pass writes it (channel Backstory) only after an actual intimate act at a planted camera's place: a recording is a standing proposition, so it is an event the engine ran, not a claim the prose makes. how is camera | phone | photo | video; holder is who has it; loc is where it was caught; source is the camera-planted fact."}
```
