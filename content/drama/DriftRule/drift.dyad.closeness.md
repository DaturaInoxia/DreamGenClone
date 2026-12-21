---
kind: DriftRule
entryId: drift.dyad.closeness
scope: Global
title: drift.dyad.closeness
---

## Description
Closeness grows slowly through continued contact.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.dyad.closeness)

## Payload
```json
{"owner":"Dyad","applies":"true","perHour":["add(dyad(a, b).closeness, 0.5)"]}
```
