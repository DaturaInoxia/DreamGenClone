---
kind: Storylet
entryId: rival.status
scope: Global
title: Competition: One suitor measures himself against the other
---

## Description
The two of them end up dealing with each other with no woman in it: a story told a little too well, a glass refused, a question about the other's work that is not friendly. One pushes, the other holds. Neither of them is courting her in this beat.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act rival.status)

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"agent(other2).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(other2).disposition.assertiveness"},"roles":[{"name":"other2","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(other) and present(other2) and together(other, other2) and not exists(fact(\u0027rival-withdraw\u0027, {a: other})) and not exists(fact(\u0027rival-status\u0027, {a: other2, b: other}))","interest":"clamp(10 \u002B 20 * (agent(other2).disposition.assertiveness / 100) \u002B 12 * (agent(other2).disposition.selfRegard / 100) \u002B 8 * (agent(other2).affect.jealousy / 100), 0, 40)","tags":["agenda:pursue","content:rivalry","theme:competition"],"checks":[],"effects":["fact(\u0027rival-status\u0027, {a: other2, b: other, what: \u0027measured\u0027}, channel: \u0027Public\u0027)","add(agent(other2).affect.confidence, 2)","add(agent(other).affect.tension, 3)"],"contract":{"mustInclude":["The two men deal with each other directly - no woman in the exchange, no contact, no group scene: one pushes at the other\u0027s standing and the other holds or gives ground. The thing is small and public enough that the room notices, and neither of them explains it."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","her in this exchange","the two men touching each other","a group scene","either man courting her in this beat"],"stopCondition":"Stop once the measure has been taken and one of them has given ground.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
