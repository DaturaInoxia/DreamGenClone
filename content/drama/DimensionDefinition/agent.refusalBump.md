---
kind: DimensionDefinition
entryId: agent.refusalBump
scope: Global
title: Refusal afterglow
---

## Description
The Agent dimension 'agent.refusalBump'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.refusalBump)

## Payload
```json
{"path":"agent.refusalBump","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect"],"label":"Refusal afterglow","help":"The afterglow of the last refusal: the part of the \u002B4 tension / \u002B3 thrill / \u002B2 arousal bump that has not been given back yet. It decays x0.85 on every beat that refuses nothing and the decay is subtracted from those three stats in the same 4:3:2 ratio, so her base affect is never permanently eroded.","example":"50"}
```
