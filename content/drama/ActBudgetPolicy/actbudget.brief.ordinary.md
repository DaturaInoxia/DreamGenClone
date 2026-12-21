---
kind: ActBudgetPolicy
entryId: actbudget.brief.ordinary
scope: Global
title: Brief ordinary - budget 2, finish allowed, starts from state
---

## Description
A brief encounter's ordinary cell: two acts, starting from the state the manager picks among eligible acts. It does not
force a private route: the actors may use the current cover or slip, and may take a private route only if the
location/actors support it. D-379B: this cell's one budget (2) and one finish behavior (allowed) are what the encounter
frame freezes.

## Source
- operator: D-379B, D-226 (2026-12-14 - "a 2 budget is an urgent quickie")
- corpus: D142-ACT-IN-PROGRESS-SPEC.md section 11

## Payload
```json
{"id":"actbudget.brief.ordinary","situationKind":"Brief","durationIntent":"Ordinary","variation":"ordinary","actBudget":2,"finishAllowed":true,"startRungMode":"State","mayRouteToPrivate":true,"routeRequired":false,"privacyFloor":0}
```
