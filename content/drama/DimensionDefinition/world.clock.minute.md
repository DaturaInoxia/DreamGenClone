---
kind: DimensionDefinition
entryId: world.clock.minute
scope: Global
title: Clock minute
---

## Description
The World dimension 'world.clock.minute'.

## Source
- generated: DATA-MODEL.md (section 5.1 world.clock.minute)

## Payload
```json
{"path":"world.clock.minute","owner":"World","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Clock minute","help":"How much clock minute is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
