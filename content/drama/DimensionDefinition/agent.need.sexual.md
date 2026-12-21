---
kind: DimensionDefinition
entryId: agent.need.sexual
scope: Global
title: Need sexual
---

## Description
The Agent dimension 'agent.need.sexual'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.need.sexual)

## Payload
```json
{"path":"agent.need.sexual","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Need sexual","help":"How much need sexual is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
