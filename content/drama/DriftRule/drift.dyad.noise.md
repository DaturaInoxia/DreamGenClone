---
kind: DriftRule
entryId: drift.dyad.noise
scope: Global
title: drift.dyad.noise
---

## Description
The noise the pair make decays once they stop; a loud room cannot make them quieter than the room.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.dyad.noise)

## Payload
```json
{"owner":"Dyad","applies":"true","perHour":["add(dyad(a, b).noise, -25)"]}
```
