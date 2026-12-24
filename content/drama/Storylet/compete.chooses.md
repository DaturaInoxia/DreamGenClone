---
kind: Storylet
entryId: compete.chooses
scope: Global
title: Competition: She chooses one
---

## Description
She makes the choice: one of them, and not the other. It is a choice, not an arrangement â€” she is with the man she chose, and the other man is not in this beat.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act compete.chooses)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.sexual \u003E= 0","strength":"1 \u002B agent(wife).need.sexual"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and together(wife, other) and present(other2) and not together(other2, wife) and exists(fact(\u0027kept-guessing\u0027, {a: wife})) and not exists(fact(\u0027chose\u0027, {a: wife}))","interest":"clamp(12 \u002B 22 * (dyad(wife, other).attraction / 100) \u002B 12 * (agent(wife).need.sexual / 100), 0, 46)","tags":["agenda:attention-seeking","content:competition","theme:competition"],"checks":[],"effects":["fact(\u0027chose\u0027, {a: wife, b: other, unchosen: other2, what: \u0027chose-him\u0027}, channel: \u0027Private\u0027)","add(dyad(wife, other).attraction, 4)","add(agent(other).affect.arousal, 3)","add(agent(wife).affect.confidence, 1)"],"contract":{"mustInclude":["She tells or shows the man she is with that he is the one \u2014 plainly, and with the other man\u0027s name understood between them if it comes up. It is one man chosen and one man not; show the choice as a decision, not as an invitation to a group."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","her keeping both men","a threesome or an arrangement with both"],"stopCondition":"Stop at the choice: one man chosen, the other not, and the other not in the room.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
