---
kind: EncounterPolicy
entryId: policy.private.brief.shared
scope: Global
title: Private brief — shared
---

## Description
Private Brief shared encounter: one shared budget 3, all active other men finish, optional private route, floor 50.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 4; operator DQ-2/DQ-3/DQ-10/DQ-13, 2026-12-21)

## Payload
```json
{"id":"policy.private.brief.shared","active":true,"priority":110,"match":{"setting":"Private","exposure":"None","husbandRoles":["Absent","KnownWatcher","Participant"],"times":["Brief"],"origins":["Spontaneous","Planned"],"otherManBands":["Multiple"]},"disposition":"Active","actBudget":3,"finishAllowed":true,"finishPolicy":"AllActiveMenMustFinish","locationPolicy":"RouteIfNeeded","privacyFloor":50,"allowPartialDepartureContinuation":true}
```
