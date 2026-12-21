---
kind: DimensionDefinition
entryId: agent.disposition.manipulativeness
scope: Global
title: Disposition manipulativeness
---

## Description
The Agent dimension 'agent.disposition.manipulativeness'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.manipulativeness)

## Payload
```json
{"path":"agent.disposition.manipulativeness","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition manipulativeness","help":"How much disposition manipulativeness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
