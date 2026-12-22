---
kind: Storylet
entryId: om.ask-to-join
scope: Global
title: Other man: He asks to join the open encounter
---

## Description
An outside man asks to join the open encounter. The request names the wife and the joining man as separate consent targets.

## Source
- operator-approved: D-527 Phase 6 minimal participant and join-content migration

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":1,"max":1,"scope":"OutsideCurrentEncounter","symmetricSlots":false,"requiresJoinConsent":true},"husband":"Optional","allowInSharedEncounter":true,"budgetCost":1},"preconditions":"present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and exists(fact('scene-open', {a: wife, b: other}))","interest":"1","tags":["agenda:pursue","advance:join","content:om"],"joinPath":"request","checks":[],"effects":[],"contract":{"mustInclude":["The outside man asks the wife and the open encounter's initiator to let him join; keep his request distinct from consent to any act.","The joining man and the wife each answer the join request independently. An accepted join does not grant consent to any later act."],"mustNot":["the outside man entering before the join is accepted","an existing participant voting on behalf of the wife or the joining man","joining being treated as blanket consent to physical contact"],"stopCondition":"Stop after the request and its response; the encounter's participant list changes only on an accepted join.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":5},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[]}
```
