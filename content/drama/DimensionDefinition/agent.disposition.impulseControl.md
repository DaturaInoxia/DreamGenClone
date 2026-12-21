---
kind: DimensionDefinition
entryId: agent.disposition.impulseControl
scope: Global
title: Disposition impulseControl
---

## Description
The Agent dimension 'agent.disposition.impulseControl'.

## Source
- generated: DATA-MODEL.md (section 5.1 agent.disposition.impulseControl)

## Payload
```json
{"path":"agent.disposition.impulseControl","owner":"Agent","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Disposition impulseControl","help":"How much disposition impulsecontrol is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
