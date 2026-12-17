---
kind: ActBudgetPolicy
entryId: actbudget.private.urgent
scope: Global
title: Private urgent - budget 3, finish allowed, starts high
---

## Description
The private planned rendezvous's urgent cell: three acts, starting at the higher admitted bands, in one private place.
The route is required and happens once. D-379B: this cell's one budget (3, the authored ActSituation.Private value) and
one finish behavior (allowed) are what the encounter frame freezes.

## Source
- operator: D-379B (2026-12-14); D-142's authored Private row (budget 3)
- corpus: D142-ACT-IN-PROGRESS-SPEC.md section 11

## Payload
```json
{"id":"actbudget.private.urgent","situationKind":"Private","durationIntent":"Urgent","variation":"urgent","actBudget":3,"finishAllowed":true,"startRungMode":"High","mayRouteToPrivate":true,"routeRequired":true,"privacyFloor":67}
```
