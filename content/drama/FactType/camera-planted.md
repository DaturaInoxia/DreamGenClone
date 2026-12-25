---
kind: FactType
entryId: camera-planted
scope: Global
title: A hidden camera is planted in the room
---

## Description
A camera or phone hidden by `holder` at `loc`, waiting for something to happen in front of it. This is the DEVICE, not a recording: `frame.camera.plant` writes it, and planting it does not claim that anything has been caught. It is a standing proposition: it does not expire with the beat, the scene or the location, and it records whoever actually performs an intimate act at that place. A recording appears only when the engine's camera capture pass sees one.

## Source
- design: CAMERA-BEATS-DESIGN.md (D-565 camera capture)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Perception","args":[{"name":"holder","type":"Agent","required":true},{"name":"loc","type":"Location","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The camera_plant effect writes it. It is a hidden device, not a recording: no one is told about it in the pair's page and it continues until the camera is found or removed."}
```
