---
kind: VerifierPolicy
entryId: verifier.prose-first
scope: Global
title: Verifier policy (prose-first)
---

## Description
The Prose-first verification profile: at most ONE repair round after the initial draft. Literary replay/recap is a journaled warning, not a rewrite. Limited emotional narration may use the active participants' supplied state, but never invents consent, knowledge, disclosure, off-screen events or completed acts. Advisory passages are not new extraction evidence. Hard boundaries, wrong required acts, unparseable channel output, place drift and other state-changing defects stay blocking. Older pinned versions without the narration extension retain external-only narration.

## Source
- generated: GROK-PROSE-FIRST-VERIFICATION-PLAN.md (sections 4-5, 12)

## Payload
```json
{"maxRepairs":1,"perClass":{"ActDefining":"RejectStep","Boundary":"RejectStep","Commitment":"AcceptWithDeviation","Continuity":"RejectStep","Crossing":"RejectStep","Disclosure":"RejectStep","Format":"RejectStep","Leak":"RejectStep","Perception":"RejectStep","Presence":"AcceptWithDeviation","Staging":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","WardrobeContinuity":"RejectStep"},"deterministic":{"wordBandTolerancePercent":30,"absentNameCheck":false,"covertLeakCheck":true,"mustIncludeTermCheck":false,"mustNotTermCheck":true},"proseFirst":{"advisoryReplay":true,"advisoryRecap":true,"narration":{"allowParticipantInteriority":true}}}
```
