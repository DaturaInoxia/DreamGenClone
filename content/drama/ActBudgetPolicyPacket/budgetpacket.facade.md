---
kind: ActBudgetPolicyPacket
entryId: budgetpacket.facade
scope: Global
title: The Facade packet - the under-company cells
---

## Description
The Facade kind's policy packet (D-379B): the matrix cells legal for a facade encounter, and the kind's one visible,
persisted selector. The selector names `actbudget.facade.ordinary` (the D-142-preserving cell: budget 2, finish
allowed). Low/mid/high facade variations are new cells of this packet, never a runtime choice.

## Source
- operator: D-379B (2026-12-14); D-142's authored Facade row (budget 2, finish allowed)

## Payload
```json
{"id":"budgetpacket.facade","situationKind":"Facade","policyIds":["actbudget.facade.ordinary"],"defaultSelector":"actbudget.facade.ordinary"}
```
