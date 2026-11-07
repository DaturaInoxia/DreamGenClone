---
kind: ReasonDefinition
entryId: reason.connection
scope: Global
title: reason.connection
---

## Description
She is lonely, and it is not really about sex.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.1 reason.connection)

## Payload
```json
{"subjectRole":"wife","entry":"agent(self).need.intimacy \u003E= 7","exit":"agent(self).need.intimacy \u003C= 3","progress":[{"factTypeId":"husband-neglect-felt","condition":null,"amount":"6"},{"factTypeId":"shared-pleasure","condition":null,"amount":"-10"},{"factTypeId":"intimacy-step","condition":null,"amount":"4"}],"driftPerHour":"1","crossingSupport":"agent(self).disposition.receptivity \u003E= 45"}
```
