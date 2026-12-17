---
kind: ActBudgetPolicyPacket
entryId: budgetpacket.private
scope: Global
title: The Private packet - the planned rendezvous's cells
---

## Description
The Private kind's policy packet (D-379B): the matrix cells legal for a private planned rendezvous, and the kind's one
visible, persisted selector. The selector names `actbudget.private.ordinary` (the neutral D-142-preserving cell); the
editor's picker can move it to the urgent or lingering cell, and longer ladders are new cells of this packet, never a
runtime choice.

## Source
- operator: D-379B (2026-12-14); D-142's authored Private row (budget 3)

## Payload
```json
{"id":"budgetpacket.private","situationKind":"Private","policyIds":["actbudget.private.urgent","actbudget.private.ordinary","actbudget.private.lingering"],"defaultSelector":"actbudget.private.ordinary"}
```
