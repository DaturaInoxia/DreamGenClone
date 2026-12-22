---
kind: EncounterPolicy
entryId: policy.private.long.one
scope: Global
title: Private long — one other man
---

## Description
Private Long (including Open opportunity): shared budget 5, one terminal finish, required private route, floor 67.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 3; operator DQ-2/DQ-3/DQ-10/DQ-13, 2026-12-21)

## Payload
```json
{"id":"policy.private.long.one","active":true,"priority":100,"match":{"setting":"Private","exposure":"None","husbandRoles":["Absent","KnownWatcher","Participant"],"times":["Long"],"origins":["Spontaneous","Planned"],"otherManBands":["One"]},"disposition":"Active","actBudget":5,"finishAllowed":true,"finishPolicy":"SingleFinishEnds","locationPolicy":"RouteRequired","privacyFloor":67,"allowPartialDepartureContinuation":true}
```
