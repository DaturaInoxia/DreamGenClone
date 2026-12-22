---
kind: Storylet
entryId: compete.compare
scope: Global
title: Competition: She compares them
---

## Description
She weighs them: what one has that the other does not, said to one of them or kept to herself. The two men are separate in her mind, and the comparison is the thing she cannot settle.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act compete.compare)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"1 \u002B agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and together(wife, other) and present(other2) and not together(other2, wife) and exists(fact(\u0027courted\u0027, {a: other, b: wife})) and exists(fact(\u0027courted\u0027, {a: other2, b: wife})) and not exists(fact(\u0027chose\u0027, {a: wife})) and not exists(fact(\u0027compared\u0027, {a: wife}))","interest":"clamp(10 \u002B 20 * (agent(wife).need.attention / 100) \u002B 14 * (agent(wife).need.sexual / 100) \u002B 8 * (1 - min(abs(dyad(wife, other).attraction - dyad(wife, other2).attraction) / 50, 1)), 0, 44)","tags":["agenda:attention-seeking","content:competition","theme:competition"],"checks":[],"effects":["fact(\u0027compared\u0027, {a: wife, b: other, c: other2, what: \u0027weighed-them\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.tension, 2)","add(agent(other).affect.arousal, 2)","add(agent(wife).need.attention, 1)"],"contract":{"mustInclude":["She is with ONE of them and thinking about both: she compares what this man is like with what the other is like, out loud or in her own head. The comparison is a judgment, not a sex act \u2014 do not put the two men in an act with her."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","her choosing in this beat","both men present in the same act with her"],"stopCondition":"Stop once the comparison has landed and she still has not chosen.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
