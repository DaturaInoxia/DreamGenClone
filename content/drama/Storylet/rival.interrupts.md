---
kind: Storylet
entryId: rival.interrupts
scope: Global
title: Competition: One suitor interrupts the other
---

## Description
He walks in on the other man's moment with her and breaks it up: a word, a drink, a question that needs an answer. He does it because the other man got there first.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act rival.interrupts)

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"agent(other2).affect.jealousy \u003E= 0","strength":"1 \u002B agent(other2).affect.jealousy"},"roles":[{"name":"other2","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"wife","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and present(other2) and together(wife, other) and together(wife, other2) and exists(fact(\u0027courted\u0027, {a: other, b: wife})) and not exists(fact(\u0027chose\u0027, {a: wife})) and not exists(fact(\u0027rival-interrupt\u0027, {a: other2, b: other}))","interest":"clamp(12 \u002B 24 * (agent(other2).affect.jealousy / 100) \u002B 14 * (agent(other2).disposition.assertiveness / 100), 0, 48)","tags":["agenda:pursue","content:rivalry","theme:competition"],"checks":[],"effects":["fact(\u0027rival-interrupt\u0027, {a: other2, b: other, what: \u0027walked-in\u0027}, channel: \u0027Public\u0027)","add(agent(other2).affect.arousal, 2)","add(agent(other).affect.tension, 4)","add(agent(wife).affect.tension, 2)"],"contract":{"mustInclude":["The second man breaks up the first man\u0027s moment with her, and it is deliberate: he comes in, takes the conversation, or simply refuses to leave. All three are in the room, but the men do not touch each other and neither of them takes the other\u0027s part."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","the two men touching each other","her mediating a group scene","both men courting her at once in this beat"],"stopCondition":"Stop once the interruption has landed and the first man\u0027s moment is broken.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
