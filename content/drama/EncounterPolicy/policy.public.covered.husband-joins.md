---
kind: EncounterPolicy
entryId: policy.public.covered.husband-joins
scope: Global
title: Public covered — husband participates
---

## Description
ACTIVE budget 2, not a forced Private route. Cover hides contact from non-participant outsiders, not the husband.
All active other men must finish; optional private route, floor 0.

## Source
- corpus: d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#3 (row 9; operator DQ-13b/DQ-2/DQ-3/DQ-10, 2026-12-21)

## Payload
```json
{"id":"policy.public.covered.husband-joins","active":true,"priority":105,"match":{"setting":"Public","exposure":"Covered","husbandRoles":["Participant"],"times":["Brief","Some","Long"],"origins":["Spontaneous","Planned"],"otherManBands":["One","Multiple"]},"disposition":"Active","actBudget":2,"finishAllowed":true,"finishPolicy":"AllActiveMenMustFinish","locationPolicy":"RouteIfNeeded","privacyFloor":0,"allowPartialDepartureContinuation":true}
```
