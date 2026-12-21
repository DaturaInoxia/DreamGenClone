---
kind: DimensionDefinition
entryId: agent.sex.recovery
scope: Global
title: Sex recovery
---

## Description
The Agent dimension 'agent.sex.recovery'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.sex.recovery)

## Payload
```json
{"path":"agent.sex.recovery","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Genesis"],"label":"Sex recovery","help":"How much sex recovery is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
