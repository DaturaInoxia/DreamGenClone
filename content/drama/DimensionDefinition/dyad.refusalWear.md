---
kind: DimensionDefinition
entryId: dyad.refusalWear
scope: Global
title: Wear
---

## Description
The Dyad dimension 'dyad.refusalWear'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.refusalWear)

## Payload
```json
{"path":"dyad.refusalWear","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":true,"overflow":"Clamp","writableBy":["Effect"],"label":"Wear","help":"How far persistence has worn her down: \u002B6 on every advance she refuses, x0.85 on every beat that refuses nothing (floor 0). The crossing gate adds min(wear / 100 x 0.5, \u002B0.45), so ten refusals open it by about \u002B0.30 and it can never open past 0.95 on wear alone.","example":"50"}
```
