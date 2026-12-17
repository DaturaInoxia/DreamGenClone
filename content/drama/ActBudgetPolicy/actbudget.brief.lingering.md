---
kind: ActBudgetPolicy
entryId: actbudget.brief.lingering
scope: Global
title: Brief lingering - budget 2, finish allowed, builds low
---

## Description
A brief encounter's lingering cell: two acts, preferring the lower admitted bands for a slower build inside the short
window. It does not force a private route: the actors may use the current cover or slip, and may take a private route
only if the location/actors support it. D-379B: this cell's one budget (2) and one finish behavior (allowed) are what
the encounter frame freezes.

## Source
- operator: D-379B, D-226 (2026-12-14 - "a 2 budget is an urgent quickie")
- corpus: D142-ACT-IN-PROGRESS-SPEC.md section 11

## Payload
```json
{"id":"actbudget.brief.lingering","situationKind":"Brief","durationIntent":"Lingering","variation":"lingering","actBudget":2,"finishAllowed":true,"startRungMode":"Low","mayRouteToPrivate":true,"routeRequired":false,"privacyFloor":0}
```
