---
kind: DimensionDefinition
entryId: agent.sex.sensitivity
scope: Global
title: Sex sensitivity
---

## Description
The Agent dimension 'agent.sex.sensitivity'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.sex.sensitivity)

## Payload
```json
{"path":"agent.sex.sensitivity","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Genesis"],"label":"Sex sensitivity","help":"How much sex sensitivity is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
