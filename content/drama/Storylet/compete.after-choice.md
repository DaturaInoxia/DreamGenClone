---
kind: Storylet
entryId: compete.after-choice
scope: Global
title: Competition: The other man's reaction
---

## Description
The man who was not chosen takes it: he withdraws from the contest, or he does not take it well. He is alone with the fact of the choice, not with her and the other man.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act compete.after-choice)

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"agent(other2).affect.jealousy \u003E= 0","strength":"1 \u002B agent(other2).affect.jealousy"},"roles":[{"name":"other2","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"wife","eligibility":"true","renders":false,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(other2) and not together(other, other2) and not together(wife, other2) and exists(fact(\u0027chose\u0027, {a: wife, b: other, unchosen: other2})) and not exists(fact(\u0027rival-withdraw\u0027, {a: other2, b: other}))","interest":"clamp(10 \u002B 18 * (agent(other2).affect.jealousy / 100) \u002B 12 * (1 - agent(other2).disposition.warmth / 100), 0, 40)","tags":["agenda:pursue","content:rivalry","theme:competition"],"checks":[],"effects":["fact(\u0027rival-withdraw\u0027, {a: other2, b: other, what: \u0027lost-and-left\u0027}, channel: \u0027Public\u0027)","add(agent(other2).affect.tension, 4)","add(agent(other2).affect.jealousy, 4)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The unchosen man reacts to losing: he concedes, or he leaves, or he says the gracious thing that is not gracious. He is NOT in a scene with her and the other man together; show him with the fact, alone or with someone else."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","him joining her and the chosen man","a confrontation staged as a group scene","her taking both men"],"stopCondition":"Stop once the unchosen man has answered the choice in his own way.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
