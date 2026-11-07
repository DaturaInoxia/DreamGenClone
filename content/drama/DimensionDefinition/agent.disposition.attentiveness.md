---
kind: DimensionDefinition
entryId: agent.disposition.attentiveness
scope: Global
title: Disposition attentiveness
---

## Description
The Agent dimension 'agent.disposition.attentiveness'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.attentiveness)

## Payload
```json
{"path":"agent.disposition.attentiveness","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition attentiveness","help":"How much disposition attentiveness is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
