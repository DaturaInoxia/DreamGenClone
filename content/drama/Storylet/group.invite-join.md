---
kind: Storylet
entryId: group.invite-join
scope: Global
title: Group: She invites him into the open encounter
---

## Description
The wife invites a co-located man who is outside the open encounter to join. His answer and hers remain separate join-consent decisions; acceptance does not grant consent to a later act.

## Source
- operator-approved: D-527 Phase 6 minimal participant and join-content migration

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":1,"max":1,"scope":"OutsideCurrentEncounter","symmetricSlots":false,"requiresJoinConsent":true},"husband":"Optional","allowInSharedEncounter":true,"budgetCost":1},"preconditions":"present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and exists(fact('scene-open', {a: wife, b: other}))","interest":"1","tags":["agenda:intimacy","advance:join","content:group"],"joinPath":"invitation","checks":[],"effects":[],"contract":{"mustInclude":["The wife clearly invites the outside man to join the open encounter; keep the existing participant and the invited man distinct.","The joining man and the wife each answer the join request independently. An accepted join does not grant consent to any later act."],"mustNot":["the outside man entering before the join is accepted","an existing participant voting on behalf of the wife or the joining man","joining being treated as blanket consent to physical contact"],"stopCondition":"Stop after the invitation and its response; the encounter's participant list changes only on an accepted join.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":5},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":1},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[]}
```
