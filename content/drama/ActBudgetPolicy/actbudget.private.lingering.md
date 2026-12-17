---
kind: ActBudgetPolicy
entryId: actbudget.private.lingering
scope: Global
title: Private lingering - budget 3, finish allowed, builds low
---

## Description
The private planned rendezvous's lingering cell: three acts (the authored ActSituation.Private budget), preferring the
lower admitted bands for a slow build. The route is required and happens once. D-379B: this cell's one budget (3) and
one finish behavior (allowed) are what the encounter frame freezes; a longer private ladder is a new authored cell of
this packet, never a runtime choice.

## Source
- operator: D-379B (2026-12-14); D-142's authored Private row (budget 3)

## Payload
```json
{"id":"actbudget.private.lingering","situationKind":"Private","durationIntent":"Lingering","variation":"lingering","actBudget":3,"finishAllowed":true,"startRungMode":"Low","mayRouteToPrivate":true,"routeRequired":true,"privacyFloor":67}
```
