---
kind: DimensionDefinition
entryId: agent.disposition.receptivity
scope: Global
title: Disposition receptivity
---

## Description
The Agent dimension 'agent.disposition.receptivity'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.receptivity)

## Payload
```json
{"path":"agent.disposition.receptivity","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition receptivity","help":"How much disposition receptivity is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
