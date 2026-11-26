---
kind: DimensionDefinition
entryId: agent.memory.lastFinishIntensity
scope: Global
title: Memory lastFinishIntensity
---

## Description
The Agent dimension 'agent.memory.lastFinishIntensity'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.memory.lastFinishIntensity)

## Payload
```json
{"path":"agent.memory.lastFinishIntensity","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect"],"label":"Memory lastFinishIntensity","help":"How much memory lastfinishintensity is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
