---
kind: PacingBudget
entryId: pacing.collapse
scope: Global
title: Collapse â€” 1-2 beats, many stages each
---

## Description
One or two compressed beats carry the whole encounter: the most stages per beat and the shortest prose (wordScale 0.5). The budget is narrative granularity, never a duration.

## Source
- generated: SCENE-FRAMING-DESIGN.md (E.1(c) / C.2)

## Payload
```json
{"mode":"Collapse","targetBeats":{"min":1,"max":2},"stagesPerBeat":{"min":4,"max":8},"density":"Summary","wordScale":0.5}
```
