---
kind: Storylet
entryId: rival.one-ups.desperate
scope: Global
title: Competition: Up the other man, because there is nothing left
---

## Description
The desperate register: the same raised stakes, the same two suitors and the same committed `rival-one-up` record as the base â€” he outbids because he is losing.

## Source
- generated: MULTIPLE OTHER MEN / COMPETITION (2026-11-23) (the competition family's act rival.one-ups.desperate)

## Payload
```json
{"initiator":{"role":"other2","world":null},"intention":{"predicate":"agent(other2).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(other2).disposition.assertiveness"},"roles":[{"name":"other2","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":false,"order":1},{"name":"wife","eligibility":"true","renders":true,"order":2}],"participantSpec":{"otherMen":{"mode":"Exact","min":2,"max":2,"scope":"AnyEligiblePool","symmetricSlots":false,"requiresJoinConsent":false},"husband":"Optional","allowInSharedEncounter":false,"budgetCost":1},"preconditions":"present(wife) and present(other2) and together(wife, other2) and present(other) and not exists(fact(\u0027chose\u0027, {a: wife})) and (exists(fact(\u0027rival-interrupt\u0027, {a: other, b: other2})) or exists(fact(\u0027rival-opportunity\u0027, {a: other, b: other2})) or exists(fact(\u0027rival-status\u0027, {a: other, b: other2}))) and not exists(fact(\u0027rival-one-up\u0027, {a: other2, b: other}))","interest":"clamp(6 \u002B 22 * (agent(other2).affect.tension / 100) \u002B 14 * (agent(other2).affect.jealousy / 100), 0, 48)","tags":["agenda:pursue","content:rivalry","theme:competition"],"checks":[],"effects":["fact(\u0027rival-one-up\u0027, {a: other2, b: other, what: \u0027raised-the-offer\u0027}, channel: \u0027Public\u0027)","add(agent(wife).need.attention, 2)","add(agent(other2).affect.confidence, 2)","add(agent(other).affect.tension, 3)","add(agent(other2).affect.tension, 2)"],"contract":{"mustInclude":["He answers the other man\u0027s move with a bigger one, and the answer is aimed at HER, not at him: a better offer, a bolder gesture, something the other man cannot match. Show that he is doing it because of what the other just did. The register is desperate: the raised stakes are the last thing he has \u2014 he outbids because he is losing, and the page shows the calculation running out."],"mustNot":["both other men in an intimate act with her at once","a threesome or any group act","contact between the two other men","the beat staged as her being with both men at the same time","the two men touching each other","a group scene","the other man outbidding him in this beat"],"stopCondition":"Stop once the raised stakes have landed on her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
