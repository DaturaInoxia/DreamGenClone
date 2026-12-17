---
kind: ActBudgetPolicy
entryId: actbudget.open.ordinary
scope: Global
title: Open ordinary - budget 0, no finish, contact only
---

## Description
The public/open complement: contact only. D-379B: this cell's one budget (0, the authored ActSituation.Open value) and
one finish behavior (NOT allowed) are what the encounter frame freezes — an open scene never promotes a finish and
never takes a private route.

## Source
- operator: D-379B (2026-12-14); D-142's authored Open row (budget 0, no finish)

## Payload
```json
{"id":"actbudget.open.ordinary","situationKind":"Open","durationIntent":"Ordinary","variation":"ordinary","actBudget":0,"finishAllowed":false,"startRungMode":"Any","mayRouteToPrivate":false,"routeRequired":false,"privacyFloor":0}
```
