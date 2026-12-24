---
kind: Storylet
entryId: act.group.shared-touch
scope: Global
title: Group act: Shared touch
---

## Description
The wife shares a covered, lap-level touch with every current man in the encounter. This act uses rung code 1f and keeps each pair distinct.

## Source
- operator-approved: D-527 Phase 6 minimal participant and join-content migration

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"true","strength":"1"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"AllCurrent","min":2,"max":null,"scope":"CurrentEncounterOnly","symmetricSlots":false,"requiresJoinConsent":false},"husband":"RequiredAbsent","allowInSharedEncounter":true,"budgetCost":1},"preconditions":"present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2)","interest":"1","tags":["agenda:intimacy","ladder","content:group"],"checks":[],"effects":["fact('intimacy-step', {a: wife, b: other, code: '1f', scene: world.scene.number}, channel: 'Private')","fact('intimacy-step', {a: wife, b: other2, code: '1f', scene: world.scene.number}, channel: 'Private')","fact('group-act', {a: wife, b: other, c: other2, what: 'shared-touch'}, channel: 'Private')"],"contract":{"mustInclude":["The wife's hands make a covered, lap-level touch with every current man. Describe each man's part separately and keep the men distinct.","The touch stays through clothing; no garment is removed and the act does not advance beyond this touch."],"mustNot":["a fourth person participating","the men touching one another","one man's action or response being assigned to another","bare contact or a later act"],"stopCondition":"Stop when the covered shared touch is complete.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":1,"max":5},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"exposureTier":"None","publicContact":"Covered","groupScene":true,"groupParticipants":["wife","other","other2"]}
```
