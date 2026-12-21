---
kind: DimensionDefinition
entryId: agent.need.attention
scope: Global
title: Need attention
---

## Description
The Agent dimension 'agent.need.attention'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.need.attention)

## Payload
```json
{"path":"agent.need.attention","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Need attention","help":"How much need attention is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
