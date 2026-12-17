---
kind: ActBudgetPolicyPacket
entryId: budgetpacket.open
scope: Global
title: The Open packet - the public-contact cells
---

## Description
The Open kind's policy packet (D-379B): the matrix cells legal for an open public scene, and the kind's one visible,
persisted selector. The selector names `actbudget.open.ordinary` (the D-142-preserving cell: budget 0, no finish). A
different open behavior is a new cell of this packet, never a runtime choice.

## Source
- operator: D-379B (2026-12-14); D-142's authored Open row (budget 0, no finish)

## Payload
```json
{"id":"budgetpacket.open","situationKind":"Open","policyIds":["actbudget.open.ordinary"],"defaultSelector":"actbudget.open.ordinary"}
```
