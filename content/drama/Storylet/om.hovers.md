---
kind: Storylet
entryId: om.hovers
scope: Global
title: He hovers and waits to be read
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§5): the awkward direct move for a pair that has already crossed. He does not lead and does not ask plainly — he reads her and waits, and he can MISS: a low-assertiveness man who has been given the truth by the crossing still has to act on it, and sometimes the moment goes by. His confidence decides that he hovers, not whether she wants him; the miss is a real miss (no refusal is recorded, because she refused nothing).

## Source
- generated: POST-CROSSING-PLAN.md (section 3, what the crossing changes; section 5, additive content)

## Payload
```json
{"initiator":{"role":"other","world":null},"intention":{"predicate":"agent(other).affect.arousal >= 0","strength":"clamp(50 - agent(other).disposition.assertiveness + agent(other).affect.arousal, 1, 150)"},"roles":[{"name":"other","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(other) and present(wife) and together(other, wife) and exists(fact('crossed', {a: wife, b: other})) and agent(other).disposition.assertiveness <= 55","interest":"clamp(5 + 10 * ((100 - agent(other).disposition.assertiveness) / 100) + 6 * (agent(other).affect.arousal / 100) + 4 * (agent(wife).affect.arousal / 100), 0, 26)","duration":{"min":5,"max":15},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:pursue","content:om"],"checks":[{"id":"beat","class":"Perception","subjectRole":"other","propensity":"clamp((agent(other).affect.arousal / 100 + agent(wife).affect.arousal / 100 + agent(other).sex.sexualConfidence / 100 + (100 - agent(other).affect.tension) / 100) / 4, 0, 1)","outcomes":[{"id":"lands","effects":["fact('courted', {a: other, b: wife, what: 'waited until she looked at him'}, channel: 'Public')","add(agent(wife).affect.arousal, 4)","add(agent(wife).affect.thrill, 2)","add(agent(other).affect.confidence, 2)"],"contract":{"mustInclude":["He waits for her to read him: close, not asking, not leading, giving her the chance to close the last step herself. She takes it, or she does not - this branch is the one where she does, and the page shows her moving."],"mustNot":["a proposition","a demand","the husband hearing it"]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(other).affect.confidence, -3)","add(agent(other).affect.tension, 3)","add(agent(wife).affect.tension, 1)"],"contract":{"mustInclude":["He waits too long and the moment goes by: she does not read him, or she reads him and does nothing, and there is no refusal on the page because she refused nothing. Show the miss as an ordinary, slightly awkward beat of a room."],"mustNot":["a refusal","an accusation","the husband hearing it"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The crossed pair's hover: he waits to be read, and the beat can miss."],"mustNot":["a refusal recorded as a no","a sexual act in this beat"],"stopCondition":"Stop when she reads him or the moment has gone by.","covertActions":[]}}
```
