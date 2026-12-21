---
kind: DimensionDefinition
entryId: couple.intimacy.frequency
scope: Global
title: Intimacy frequency
---

## Description
The Couple dimension 'couple.intimacy.frequency'.

## Source
- generated: DATA-MODEL.md (section 5.1 couple.intimacy.frequency)

## Payload
```json
{"path":"couple.intimacy.frequency","owner":"Couple","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":true,"overflow":"Clamp","writableBy":["Effect","Drift","Genesis"],"label":"Intimacy frequency","help":"How much intimacy frequency is in play, from 0 (not at all) to 100 (as much as it gets).","example":"50"}
```
