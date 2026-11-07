---
kind: DimensionDefinition
entryId: agent.need.intimacy
scope: Global
title: Need intimacy
---

## Description
The Agent dimension 'agent.need.intimacy'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.need.intimacy)

## Payload
```json
{"path":"agent.need.intimacy","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Need intimacy","help":"How much need intimacy is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
