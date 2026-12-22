---
kind: Storylet
entryId: act.group.shared-intimacy
scope: Global
title: Group act: Shared intimacy
---

## Description
The wife shares a private, undressed intimate act with every current man in the encounter. This act uses rung code 3b and keeps their separate pairings distinct.

## Source
- operator-approved: D-527 Phase 6 minimal participant and join-content migration

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"AllCurrent","min":2,"max":null,"scope":"CurrentEncounterOnly","symmetricSlots":false,"requiresJoinConsent":false},"husband":"RequiredAbsent","allowInSharedEncounter":true,"budgetCost":1},"preconditions":"present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2)","interest":"1","tags":["agenda:intimacy","ladder","content:group"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '3b', scene: world.scene.number}, channel: 'Private')","fact('intimacy-step', {a: wife, b: other2, code: '3b', scene: world.scene.number}, channel: 'Private')","fact('group-act', {a: wife, b: other, c: other2, what: 'shared-intimacy'}, channel: 'Private')"],"contract":{"mustInclude":["The wife shares an intimate act with every current man. Show each pairing distinctly; neither man is a substitute for the other.","Keep the act private and undressed, and show each participant's willingness as separate from any prior join or display response."],"mustNot":["a fourth person participating","the men touching one another","one man's action or response being assigned to another","a finish or an encounter close"],"stopCondition":"Stop when the shared intimate act is complete and the encounter remains open.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":5},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"exposureTier":"Undressed","publicContact":"Private","groupScene":true,"groupParticipants":["wife","other","other2"]}
```
