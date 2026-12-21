---
kind: DriftRule
entryId: drift.couple.satisfaction
scope: Global
title: drift.couple.satisfaction
---

## Description
A couple's satisfaction drifts down while nothing renews it.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.couple.satisfaction)

## Payload
```json
{"owner":"Couple","applies":"true","perHour":["add(couple(a, b).intimacy.satisfaction(a), -1)","add(couple(a, b).intimacy.satisfaction(b), -1)"]}
```
