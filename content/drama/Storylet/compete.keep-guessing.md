---
kind: Storylet
entryId: compete.keep-guessing
scope: Global
title: Competition: She keeps them both guessing
---

## Description
She gives neither man an answer: a maybe to one, a look to the other, a promise that is not one. Neither suitor is chosen and both believe they might be.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act compete.keep-guessing)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"1 \u002B agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and together(wife, other) and present(other2) and not together(other2, wife) and exists(fact(\u0027compared\u0027, {a: wife})) and not exists(fact(\u0027chose\u0027, {a: wife})) and not exists(fact(\u0027kept-guessing\u0027, {a: wife}))","interest":"clamp(12 \u002B 24 * (agent(wife).need.attention / 100) \u002B 12 * (agent(wife).disposition.manipulativeness / 100), 0, 46)","tags":["agenda:attention-seeking","content:competition","theme:competition"],"checks":[],"effects":["fact(\u0027kept-guessing\u0027, {a: wife, b: other, c: other2, what: \u0027promised-nothing\u0027}, channel: \u0027Private\u0027)","add(agent(wife).need.attention, 3)","add(agent(other).affect.arousal, 2)","add(agent(wife).affect.tension, 1)"],"contract":{"mustInclude":["She gives the man she is with just enough that he still hopes, and no answer: a maybe, a not-yet, a look that promises nothing. Show her keeping the OTHER man in play too \u2014 a message, a glance, a thing said about him \u2014 without either of them in the room at once."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","her choosing in this beat","a clear refusal that ends the contest"],"stopCondition":"Stop once both men still believe they have a chance and she has chosen neither.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
