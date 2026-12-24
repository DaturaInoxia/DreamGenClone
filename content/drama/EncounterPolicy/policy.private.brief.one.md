---
kind: EncounterPolicy
entryId: policy.private.brief.one
scope: Global
title: Private brief — one other man
---

## Description
Private Brief encounter: shared budget 2, one terminal finish, optional private route, privacy floor 50.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 1; operator DQ-2/DQ-3/DQ-10/DQ-13, 2026-12-21)

## Payload
```json
{"id":"policy.private.brief.one","active":true,"priority":100,"match":{"setting":"Private","exposure":"None","husbandRoles":["Absent","KnownWatcher","Participant"],"times":["Brief"],"origins":["Spontaneous","Planned"],"otherManBands":["One"]},"disposition":"Active","actBudget":2,"finishAllowed":true,"finishPolicy":"SingleFinishEnds","locationPolicy":"RouteIfNeeded","privacyFloor":50,"allowPartialDepartureContinuation":true}
```
