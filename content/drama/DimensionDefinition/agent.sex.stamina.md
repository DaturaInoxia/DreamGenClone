---
kind: DimensionDefinition
entryId: agent.sex.stamina
scope: Global
title: Sex stamina
---

## Description
The Agent dimension 'agent.sex.stamina'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.sex.stamina)

## Payload
```json
{"path":"agent.sex.stamina","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Genesis"],"label":"Sex stamina","help":"How much sex stamina is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
