---
kind: DimensionDefinition
entryId: agent.disposition.compersion
scope: Global
title: Disposition compersion
---

## Description
The Agent dimension 'agent.disposition.compersion'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.compersion)

## Payload
```json
{"path":"agent.disposition.compersion","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition compersion","help":"How much disposition compersion is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
