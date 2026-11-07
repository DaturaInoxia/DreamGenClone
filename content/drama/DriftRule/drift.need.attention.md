---
kind: DriftRule
entryId: drift.need.attention
scope: Global
title: drift.need.attention
---

## Description
An unmet need for attention grows while she is not noticed.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.need.attention)

## Payload
```json
{"owner":"Agent","applies":"true","perHour":["add(agent(self).need.attention, 2)"]}
```
