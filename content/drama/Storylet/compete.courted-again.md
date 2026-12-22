---
kind: Storylet
entryId: compete.courted-again
scope: Global
title: Competition: The other suitor takes his turn
---

## Description
The second man's move. He knows the first has made his, and his play is an answer to it: different in kind, not a copy. One man courts her; the other is elsewhere.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act compete.courted-again)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).drive.pursuit \u003E= 0","strength":"1 \u002B agent(other).drive.pursuit"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other2","eligibility":"true","renders":false,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and together(wife, other) and present(other2) and not together(other2, wife) and not exists(fact(\u0027chose\u0027, {a: wife})) and not exists(fact(\u0027rival-withdraw\u0027, {a: other})) and exists(fact(\u0027courted\u0027, {a: other2, b: wife})) and not exists(fact(\u0027courted\u0027, {a: other, b: wife}))","interest":"clamp(14 \u002B 22 * (agent(other).drive.pursuit / 100) \u002B 12 * (dyad(wife, other).attraction / 100), 0, 46)","tags":["agenda:pursue","content:competition","theme:competition"],"checks":[],"effects":["fact(\u0027courted\u0027, {a: other, b: wife, what: \u0027took-his-turn\u0027}, channel: \u0027Public\u0027)","add(agent(other).affect.arousal, 3)","add(agent(wife).need.attention, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["The second suitor makes his own play, and it is visibly a different kind of move from the first man\u0027s. Show that he knows he is second and is answering the first man anyway. One man, one woman, no second man in the room."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","him copying the first suitor\u0027s move","her accepting him outright","a group scene"],"stopCondition":"Stop with his move made and her answer still withheld.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
