---
kind: DimensionDefinition
entryId: world.clock.hour
scope: Global
title: Clock hour
---

## Description
The World dimension 'world.clock.hour'.

## Source
- generated: DATA-MODEL.md (section 5.1 world.clock.hour)

## Payload
```json
{"path":"world.clock.hour","owner":"World","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Clock hour","help":"How much clock hour is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
