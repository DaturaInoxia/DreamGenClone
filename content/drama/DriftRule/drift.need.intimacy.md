---
kind: DriftRule
entryId: drift.need.intimacy
scope: Global
title: drift.need.intimacy
---

## Description
An unmet need for closeness grows while she is alone in a room of people.

## Source
- generated: CONTENT-S2.md (section 3.6 drift.need.intimacy)

## Payload
```json
{"owner":"Agent","applies":"agent(self).need.intimacy \u003E 20 and agent(self).need.intimacy \u003C 95","perHour":["add(agent(self).need.intimacy, 1)"]}
```
