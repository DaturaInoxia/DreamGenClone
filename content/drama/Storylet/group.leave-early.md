---
kind: Storylet
entryId: group.leave-early
scope: Global
title: Group: One man leaves early
---

## Description
One active man leaves the encounter while the wife and the remaining man stay together. This content beat records the departure without claiming that the engine's encounter-membership lifecycle has been verified.

## Source
- operator-approved: D-527 Phase 6 minimal participant and join-content migration

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"CurrentEncounterOnly","symmetricSlots":false,"requiresJoinConsent":false},"husband":"RequiredAbsent","allowInSharedEncounter":true,"budgetCost":1},"preconditions":"present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and exists(fact('scene-open', {a: wife, b: other}))","interest":"1","tags":["agenda:back-off","content:group"],"checks":[],"effects":["fact('left', {a: other2})"],"contract":{"mustInclude":["The departing man makes a clear choice to leave early and exits the location; the wife and the remaining man stay together and continue their encounter.","Keep the leaver distinct from the remaining man."],"mustNot":["the wife or remaining man leaving with him","the encounter being described as closed merely because one man leaves","the leaver being silently substituted for the remaining participant"],"stopCondition":"Stop after the man has left and the remaining pair are still together.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":5},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[]}
```
