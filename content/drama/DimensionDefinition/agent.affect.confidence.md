---
kind: DimensionDefinition
entryId: agent.affect.confidence
scope: Global
title: Affect confidence
---

## Description
The Agent dimension 'agent.affect.confidence'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.affect.confidence)

## Payload
```json
{"path":"agent.affect.confidence","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Affect confidence","help":"How much affect confidence is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
