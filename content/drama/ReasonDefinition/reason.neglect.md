---
kind: ReasonDefinition
entryId: reason.neglect
scope: Global
title: reason.neglect
---

## Description
She wants attention she is not getting.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.1 reason.neglect)

## Payload
```json
{"subjectRole":"wife","entry":"agent(self).need.attention \u003E= 6","exit":"agent(self).need.attention \u003C= 2","progress":[{"factTypeId":"husband-neglect-felt","condition":null,"amount":"10"},{"factTypeId":"exclusion-felt","condition":null,"amount":"5"},{"factTypeId":"shared-pleasure","condition":null,"amount":"-8"}],"driftPerHour":"2","crossingSupport":"agent(self).disposition.receptivity \u003E= 50"}
```
