---
kind: FactType
entryId: camera-viewed
scope: Global
title: The holder has watched what the camera caught
---

## Description
The holder has watched the footage a planted camera caught. This is the camera's own viewed marker: it says the camera view beat has happened once, and it is not the general `evidence-found` (a prior note or discovery is not this camera's footage). The camera view beat writes it on the Private channel; it never marks the pair as knowing the camera exists.

## Source
- design: CAMERA-BEATS-DESIGN.md (D-569 camera view marker)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Perception","args":[{"name":"holder","type":"Agent","required":true}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Never extracted. The frame.camera.found* view beats write it (channel Private) when the holder has watched the captured footage. It is the camera-specific viewed marker; a prior evidence-found of another kind must not block the camera view."}
```
