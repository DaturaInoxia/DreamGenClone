---
kind: EncounterPolicy
entryId: policy.public.covered.extended
scope: Global
title: Public covered — extended
---

## Description
Covered public Some/Long encounter: shared budget 3, all active other men finish, optional private route, floor 0.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 8; operator DQ-2/DQ-3/DQ-10/DQ-13, 2026-12-21)

## Payload
```json
{"id":"policy.public.covered.extended","active":true,"priority":100,"match":{"setting":"Public","exposure":"Covered","husbandRoles":["Absent","Outsider","KnownWatcher"],"times":["Some","Long"],"origins":["Spontaneous","Planned"],"otherManBands":["One","Multiple"]},"disposition":"Active","actBudget":3,"finishAllowed":true,"finishPolicy":"AllActiveMenMustFinish","locationPolicy":"RouteIfNeeded","privacyFloor":0,"allowPartialDepartureContinuation":true}
```
