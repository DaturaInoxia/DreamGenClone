---
kind: DimensionDefinition
entryId: dyad.concealment
scope: Global
title: Cover
---

## Description
The Dyad dimension 'dyad.concealment'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.concealment)

## Payload
```json
{"path":"dyad.concealment","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":true,"overflow":"Clamp","writableBy":["Effect"],"label":"Cover","help":"How hidden the pair are: \u003C=33 exposed, 34-66 partly, \u003E=67 hidden. Lifts the place\u0027s undress limit (partly one step, hidden all the way) and lowers the odds of being walked in on.","example":"50"}
```
