---
kind: FactType
entryId: interrupted
scope: Global
title: interrupted
---

## Description
The beat in which someone came in on something that was happening: `a` is the one who walked in, `b` the one they came in on, `how` names what they were to the scene (`unaware`, `aware`, `suspicious`). It records that the encounter was broken into, and - through `husband-stance` - what the intruder understood of it.

## Source
- generated: B-170 D-117 (2026-11-28)

## Payload
```json
{"category":"Texture","observability":"Observable","outcomeClass":"Crossing","args":[{"name":"a","type":"Agent","required":true},{"name":"b","type":"Agent","required":true},{"name":"how","type":"Tag","required":false}],"effects":[],"influence":[],"milestoneCandidate":false,"extractionHint":"Someone came in on something that was already happening. a is the person who walked in, b the person they came in on, how is what they were to the scene: unaware when they registered nothing wrong, aware when they understood it, suspicious when they saw something and could not name it. It is written where the interruption happens, not inferred later."}
```
