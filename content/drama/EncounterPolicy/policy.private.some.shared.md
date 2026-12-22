---
kind: EncounterPolicy
entryId: policy.private.some.shared
scope: Global
title: Private some — shared
---

## Description
Private Some shared encounter: one shared budget 4, all active other men finish, optional private route, floor 67.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 5; operator DQ-2/DQ-3/DQ-10/DQ-13, 2026-12-21)

## Payload
```json
{"id":"policy.private.some.shared","active":true,"priority":110,"match":{"setting":"Private","exposure":"None","husbandRoles":["Absent","KnownWatcher","Participant"],"times":["Some"],"origins":["Spontaneous","Planned"],"otherManBands":["Multiple"]},"disposition":"Active","actBudget":4,"finishAllowed":true,"finishPolicy":"AllActiveMenMustFinish","locationPolicy":"RouteIfNeeded","privacyFloor":67,"allowPartialDepartureContinuation":true}
```
