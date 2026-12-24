---
kind: EncounterPolicy
entryId: policy.private.long.shared
scope: Global
title: Private long — shared
---

## Description
Private Long shared encounter: one shared budget 6, all active other men finish, required private route, floor 67.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 6; operator DQ-2/DQ-3/DQ-10/DQ-13, 2026-12-21)

## Payload
```json
{"id":"policy.private.long.shared","active":true,"priority":110,"match":{"setting":"Private","exposure":"None","husbandRoles":["Absent","KnownWatcher","Participant"],"times":["Long"],"origins":["Spontaneous","Planned"],"otherManBands":["Multiple"]},"disposition":"Active","actBudget":6,"finishAllowed":true,"finishPolicy":"AllActiveMenMustFinish","locationPolicy":"RouteRequired","privacyFloor":67,"allowPartialDepartureContinuation":true}
```
