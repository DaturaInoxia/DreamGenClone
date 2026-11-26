---
kind: DimensionDefinition
entryId: dyad.opportunity
scope: Global
title: The window
---

## Description
The Dyad dimension 'dyad.opportunity'.

## Source
- generated: DATA-MODEL.md (section 5.1 dyad.opportunity)

## Payload
```json
{"path":"dyad.opportunity","owner":"Dyad","type":"Number","min":0,"max":100,"precision":2,"enumValues":null,"symmetric":true,"overflow":"Clamp","writableBy":["Effect"],"label":"The window","help":"How long the pair have before the world comes back: 0-24 brief, 25-49 some, 50-79 long, 80-100 open. Written by events (a message, a last guest leaving, someone coming), never by a clock or a drift.","example":"50"}
```
