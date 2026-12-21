---
kind: DimensionDefinition
entryId: agent.sex.libido
scope: Global
title: Sex libido
---

## Description
The Agent dimension 'agent.sex.libido'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.sex.libido)

## Payload
```json
{"path":"agent.sex.libido","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Sex libido","help":"How much sex libido is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
