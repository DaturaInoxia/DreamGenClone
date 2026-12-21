---
kind: ActBudgetPolicyPacket
entryId: budgetpacket.brief
scope: Global
title: The Brief packet - the quickie's cells
---

## Description
The Brief kind's policy packet (D-379B): the matrix cells legal for a brief encounter, and the kind's one visible,
persisted selector. The selector names `actbudget.brief.ordinary` (the neutral D-142-preserving cell); the editor's
picker can move it to the urgent or lingering cell, and low/mid/high variations are new cells of this packet, never a
runtime choice.

## Source
- operator: D-379B (2026-12-14); D-142's authored Brief row (budget 2)

## Payload
```json
{"id":"budgetpacket.brief","situationKind":"Brief","policyIds":["actbudget.brief.urgent","actbudget.brief.ordinary","actbudget.brief.lingering"],"defaultSelector":"actbudget.brief.ordinary"}
```
