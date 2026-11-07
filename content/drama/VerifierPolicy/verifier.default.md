---
kind: VerifierPolicy
entryId: verifier.default
scope: Global
title: Verifier policy (default)
---

## Description
Reject the step on a crossing, disclosure, perception, commitment, presence, format, leak or boundary violation; accept style and tempo deviations with a journaled record; at most two repair re-renders.

## Source
- generated: CONTENT-S2.md (VerifierPolicy verifier.default)

## Payload
```json
{"maxRepairs":2,"perClass":{"Boundary":"RejectStep","Commitment":"AcceptWithDeviation","Crossing":"AcceptWithDeviation","Disclosure":"AcceptWithDeviation","Format":"RejectStep","Leak":"RejectStep","Perception":"AcceptWithDeviation","Presence":"AcceptWithDeviation","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation"},"deterministic":{"wordBandTolerancePercent":15,"absentNameCheck":false,"covertLeakCheck":true,"mustIncludeTermCheck":false,"mustNotTermCheck":false}}
```
