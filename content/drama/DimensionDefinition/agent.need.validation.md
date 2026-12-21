---
kind: DimensionDefinition
entryId: agent.need.validation
scope: Global
title: Need validation
---

## Description
The Agent dimension 'agent.need.validation'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.need.validation)

## Payload
```json
{"path":"agent.need.validation","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Need validation","help":"How much need validation is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
