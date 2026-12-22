---
kind: Storylet
entryId: compete.courted
scope: Global
title: Competition: One suitor makes his play
---

## Description
The first move: he gets her alone for a minute and says something he means. It is one man courting one woman â€” the other suitor may be elsewhere in the house, and that is the point. The entry is a one-on-one courtship, so it does not require the second man in the room.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act compete.courted)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).drive.pursuit \u003E= 0","strength":"1 \u002B agent(other).drive.pursuit"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"participantSpec":{"otherMen":{"mode":"Exact","min":1,"max":1,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other) and together(wife, other) and not exists(fact(\u0027chose\u0027, {a: wife})) and not exists(fact(\u0027rival-withdraw\u0027, {a: other})) and not exists(fact(\u0027rival-withdraw\u0027, {b: other})) and not exists(fact(\u0027courted\u0027, {a: other, b: wife}))","interest":"clamp(14 \u002B 22 * (agent(other).drive.pursuit / 100) \u002B 12 * (dyad(wife, other).attraction / 100), 0, 46)","tags":["agenda:pursue","content:competition","theme:competition"],"checks":[],"effects":["fact(\u0027courted\u0027, {a: other, b: wife, what: \u0027courted\u0027}, channel: \u0027Public\u0027)","add(agent(other).affect.arousal, 3)","add(agent(wife).need.attention, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["He makes his play to her and only to her: a line with intent in it, a touch that asks, a promise or an offer. Show why she might say yes, and show that she does not answer him yet. This is one man courting her \u2014 do not bring the second man into the scene."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","her accepting him outright (this is the play, not the choice)","a group scene"],"stopCondition":"Stop with his move made and her answer withheld.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
