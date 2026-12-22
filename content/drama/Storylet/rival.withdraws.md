---
kind: Storylet
entryId: rival.withdraws
scope: Global
title: Competition: One suitor withdraws
---

## Description
He was outdone, or he saw the choice going the other way, and he takes himself out of it. Withdrawal is an act: he steps back, concedes, and leaves the field.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act rival.withdraws)

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"agent(other2).affect.tension \u003E= 0","strength":"1 \u002B agent(other2).affect.tension"},"roles":[{"name":"other2","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"wife","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other2) and together(wife, other2) and present(other) and (exists(fact(\u0027rival-one-up\u0027, {a: other, b: other2})) or exists(fact(\u0027compared\u0027, {a: wife, b: other2, c: other}))) and not exists(fact(\u0027rival-withdraw\u0027, {a: other2, b: other}))","interest":"clamp(8 \u002B 18 * (agent(other2).affect.tension / 100) \u002B 12 * (1 - agent(other2).drive.persistence / 100), 0, 38)","tags":["agenda:pursue","content:rivalry","theme:competition"],"checks":[],"effects":["fact(\u0027rival-withdraw\u0027, {a: other2, b: other, what: \u0027withdrew\u0027}, channel: \u0027Public\u0027)","add(agent(other2).affect.tension, 3)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["He gives up the contest, and it is a decision the page can see: he concedes to the other man, steps back from her, or leaves the room to them. Show what it costs him, and do not let the beat turn it into a group scene."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","him rejoining the contest in this beat","the two men touching each other","her taking both men"],"stopCondition":"Stop once he has withdrawn and the other man is left the field.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
