---
kind: DimensionDefinition
entryId: agent.drive.pursuit
scope: Global
title: Drive pursuit
---

## Description
The Agent dimension 'agent.drive.pursuit'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.drive.pursuit)

## Payload
```json
{"path":"agent.drive.pursuit","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Drive pursuit","help":"How much drive pursuit is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
