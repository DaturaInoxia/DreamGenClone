---
kind: DimensionDefinition
entryId: agent.drive.persistence
scope: Global
title: Drive persistence
---

## Description
The Agent dimension 'agent.drive.persistence'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.drive.persistence)

## Payload
```json
{"path":"agent.drive.persistence","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Drive persistence","help":"How much drive persistence is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
