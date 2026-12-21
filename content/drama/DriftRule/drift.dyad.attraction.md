---
kind: DriftRule
entryId: drift.dyad.attraction
scope: Global
title: drift.dyad.attraction
---

## Description
Attraction grows slowly through continued contact.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.dyad.attraction)

## Payload
```json
{"owner":"Dyad","applies":"true","perHour":["add(dyad(a, b).attraction, 0.5)"]}
```
