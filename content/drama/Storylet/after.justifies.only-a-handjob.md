---
kind: Storylet
entryId: after.justifies.only-a-handjob
scope: Global
title: It was only a handjob
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §2.1): the TENSION between the state and the story. The scenario's `cheatingLine` is higher than what actually happened — a hand, not what her own line calls cheating — so the state truthfully records the contact (`sexual-contact manual` and `crossed`) while she tells herself it does not count. "It was only a handjob", "I did not cheat". It is her rationalisation, not a denial of the pleasure and not a contradiction of the fact: the reader knows what she did, and she knows the line she is standing behind.

## Source
- generated: POST-CROSSING-PLAN.md (section 2.1, the crossing line — state vs story)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt >= 0","strength":"clamp(agent(wife).affect.guilt, 1, 100)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0}],"preconditions":"present(wife) and exists(fact('sexual-contact', {a: wife, what: 'manual'})) and exists(fact('cheating-line', {what: 'penetrative'})) and agent(wife).affect.guilt >= 25 and not exists(fact('aftermath', {a: wife, kind: 'justified-handjob'}))","interest":"clamp(9 + 20 * (agent(wife).affect.guilt / 100) + 10 * ((100 - agent(wife).disposition.conscience) / 100), 0, 38)","duration":{"min":2,"max":8},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["aftermath","agenda:couple-time"],"checks":[],"effects":["fact('aftermath', {a: wife, kind: 'justified-handjob'}, channel: 'Private')","add(agent(wife).affect.guilt, -2)"],"contract":{"mustInclude":["She tells herself it does not count, and the page shows the argument in her own voice: it was only a handjob - not sex, not what she promised, not what her line calls cheating - and the words are the point. She is not lying to the reader; she is standing behind a line the reader can see.","The page leaves the fact where it is: her hand, his body, what happened. The rationalisation is hers and it does not erase it."],"mustNot":["a confession to the husband","the other man in this beat","a denial that she wanted it","a new sexual act"],"stopCondition":"Stop when the beat has said what it is for.","covertActions":[]}}
```
