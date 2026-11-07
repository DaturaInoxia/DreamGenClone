---
kind: DimensionDefinition
entryId: world.clock.day
scope: Global
title: Clock day
---

## Description
The World dimension 'world.clock.day'.

## Source
- generated: DATA-MODEL.md (section 5.1 world.clock.day)

## Payload
```json
{"path":"world.clock.day","owner":"World","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Clock day","help":"How much clock day is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
