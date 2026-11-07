---
kind: ReasonDefinition
entryId: reason.revenge
scope: Global
title: reason.revenge
---

## Description
She wants to get back at a husband who strayed first.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.1 reason.revenge)

## Payload
```json
{"subjectRole":"wife","entry":"agent(self).affect.jealousy \u003E= 5","exit":"agent(self).affect.jealousy \u003C= 2","progress":[{"factTypeId":"evidence-found","condition":null,"amount":"8"},{"factTypeId":"loyalty-reaffirmed","condition":null,"amount":"-12"}],"driftPerHour":"1","crossingSupport":"agent(self).affect.jealousy \u003E= 6"}
```
