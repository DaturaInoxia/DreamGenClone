---
kind: Storylet
entryId: compete.compare.confident
scope: Global
title: Competition: Compare them, and like her own position in it
---

## Description
The confident register: the same comparison, the same two suitors one of them in the room, the same committed `compared` record as the base â€” the weighing is an inventory, not a dilemma.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act compete.compare.confident)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"1 \u002B agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and together(wife, other) and present(other2) and not together(other2, wife) and exists(fact(\u0027courted\u0027, {a: other, b: wife})) and exists(fact(\u0027courted\u0027, {a: other2, b: wife})) and not exists(fact(\u0027chose\u0027, {a: wife})) and not exists(fact(\u0027compared\u0027, {a: wife}))","interest":"clamp(6 \u002B 24 * (agent(wife).disposition.selfRegard / 100) \u002B 14 * (agent(wife).affect.arousal / 100), 0, 44)","tags":["agenda:attention-seeking","content:competition","theme:competition"],"checks":[],"effects":["fact(\u0027compared\u0027, {a: wife, b: other, c: other2, what: \u0027weighed-them\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)","add(agent(other).affect.arousal, 2)","add(agent(wife).need.attention, 1)","add(agent(wife).affect.confidence, 2)"],"contract":{"mustInclude":["She is with ONE of them and thinking about both: she compares what this man is like with what the other is like, out loud or in her own head. The comparison is a judgment, not a sex act \u2014 do not put the two men in an act with her. The register is confident: she weighs them and likes her own position in the weighing \u2014 the comparison is not a dilemma but an inventory, and she is in no hurry to stop."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","her choosing in this beat","both men present in the same act with her"],"stopCondition":"Stop once the comparison has landed and she still has not chosen.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
