---
kind: ReasonDefinition
entryId: reason.curiosity
scope: Global
title: reason.curiosity
---

## Description
She wants to know what it would be like.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.1 reason.curiosity)

## Payload
```json
{"subjectRole":"wife","entry":"agent(self).need.novelty \u003E= 5","exit":"agent(self).need.novelty \u003C= 2","progress":[{"factTypeId":"desire-spoken","condition":null,"amount":"6"},{"factTypeId":"wife-desire-other","condition":null,"amount":"6"}],"driftPerHour":"0","crossingSupport":"agent(self).disposition.receptivity \u003E= 40"}
```
