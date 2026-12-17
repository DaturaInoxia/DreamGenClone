---
kind: ActBudgetPolicy
entryId: actbudget.private.ordinary
scope: Global
title: Private ordinary - budget 3, finish allowed, builds low
---

## Description
The private planned rendezvous's ordinary cell: three acts, preferring the lower admitted bands for a slow climb in one
private place. The route is required and happens once. D-379B: this cell's one budget (3, the authored
ActSituation.Private value) and one finish behavior (allowed) are what the encounter frame freezes.

## Source
- operator: D-379B (2026-12-14); D-142's authored Private row (budget 3)

## Payload
```json
{"id":"actbudget.private.ordinary","situationKind":"Private","durationIntent":"Ordinary","variation":"ordinary","actBudget":3,"finishAllowed":true,"startRungMode":"Low","mayRouteToPrivate":true,"routeRequired":true,"privacyFloor":67}
```
