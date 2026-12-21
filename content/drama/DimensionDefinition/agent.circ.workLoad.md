---
kind: DimensionDefinition
entryId: agent.circ.workLoad
scope: Global
title: Circ workLoad
---

## Description
The Agent dimension 'agent.circ.workLoad'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.circ.workLoad)

## Payload
```json
{"path":"agent.circ.workLoad","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Circ workLoad","help":"How much circ workload is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
