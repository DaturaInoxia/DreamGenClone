---
kind: DimensionDefinition
entryId: location.privacy
scope: Global
title: Privacy
---

## Description
The Location dimension 'location.privacy'.

## Source
- generated: DATA-MODEL.md (section 5.1 location.privacy)

## Payload
```json
{"path":"location.privacy","owner":"Location","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":false,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Privacy","help":"How much privacy is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
