---
kind: Storylet
entryId: rival.opportunity
scope: Global
title: Competition: One suitor moves while the other is away
---

## Description
The other man has left the room and he uses it: the move he would not make in front of his rival. He acts because the other man is away.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act rival.opportunity)

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"agent(other2).drive.pursuit \u003E= 0","strength":"1 \u002B agent(other2).drive.pursuit"},"roles":[{"name":"other2","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"wife","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other2) and together(wife, other2) and present(other) and not together(other, wife) and not together(other, other2) and exists(fact(\u0027courted\u0027, {a: other, b: wife})) and not exists(fact(\u0027chose\u0027, {a: wife})) and not exists(fact(\u0027rival-opportunity\u0027, {a: other2, b: other}))","interest":"clamp(12 \u002B 22 * (agent(other2).drive.pursuit / 100) \u002B 10 * (1 - agent(other2).disposition.conscience / 100), 0, 46)","tags":["agenda:pursue","content:rivalry","theme:competition"],"checks":[],"effects":["fact(\u0027rival-opportunity\u0027, {a: other2, b: other, what: \u0027while-he-was-away\u0027}, channel: \u0027Private\u0027)","add(dyad(wife, other2).attraction, 3)","add(agent(other2).affect.arousal, 2)"],"contract":{"mustInclude":["The other man is out of the room and this man moves: a private word, a touch, an offer he would not have made in front of him. Show the absence as the reason \u2014 he checked, or he waited for it. One man, one woman; the other is elsewhere."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","the other man returning in this beat","both men present","a group scene"],"stopCondition":"Stop once the move is made in the other man\u0027s absence.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
