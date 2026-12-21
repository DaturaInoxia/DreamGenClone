---
kind: ActBudgetPolicy
entryId: actbudget.facade.ordinary
scope: Global
title: Facade ordinary - budget 2, finish allowed, no private route
---

## Description
A facade encounter under visible company: at most two acts, starting from state. It does not take a private route.
D-379B: this cell's one budget (2, the authored ActSituation.Facade value) and one finish behavior (allowed, the
authored facade permission) are what the encounter frame freezes.

## Source
- operator: D-379B (2026-12-14); D-142's authored Facade row (budget 2, finish allowed)

## Payload
```json
{"id":"actbudget.facade.ordinary","situationKind":"Facade","durationIntent":"Ordinary","variation":"ordinary","actBudget":2,"finishAllowed":true,"startRungMode":"State","mayRouteToPrivate":false,"routeRequired":false,"privacyFloor":0}
```
