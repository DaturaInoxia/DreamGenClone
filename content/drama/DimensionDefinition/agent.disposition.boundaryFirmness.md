---
kind: DimensionDefinition
entryId: agent.disposition.boundaryFirmness
scope: Global
title: Disposition boundaryFirmness
---

## Description
The Agent dimension 'agent.disposition.boundaryFirmness'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.boundaryFirmness)

## Payload
```json
{"path":"agent.disposition.boundaryFirmness","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition boundaryFirmness","help":"How much disposition boundaryfirmness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
