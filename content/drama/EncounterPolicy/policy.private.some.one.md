---
kind: EncounterPolicy
entryId: policy.private.some.one
scope: Global
title: Private some — one other man
---

## Description
Private Some encounter: shared budget 3, one terminal finish, optional private route, privacy floor 67.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 2; operator DQ-2/DQ-3/DQ-10/DQ-13, 2026-12-21)

## Payload
```json
{"id":"policy.private.some.one","active":true,"priority":100,"match":{"setting":"Private","exposure":"None","husbandRoles":["Absent","KnownWatcher","Participant"],"times":["Some"],"origins":["Spontaneous","Planned"],"otherManBands":["One"]},"disposition":"Active","actBudget":3,"finishAllowed":true,"finishPolicy":"SingleFinishEnds","locationPolicy":"RouteIfNeeded","privacyFloor":67,"allowPartialDepartureContinuation":true}
```
