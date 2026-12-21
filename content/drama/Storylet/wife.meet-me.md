---
kind: Storylet
entryId: wife.meet-me
scope: Global
title: Meet me — the whisper and the place
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3/§5): her invitation in words — the whisper, the time and the place, given to the man she has already had. It is the ARRANGEMENT, not the act: the beat ends with the meeting set, exactly as `secret-meeting` records it, and the encounter itself is the next scene. His answer is the check (he can be too careful or too visible to come); a deferral is an answer and the page shows it. Nothing gates on the husband here — the arrangement is hers to make.

## Source
- generated: POST-CROSSING-PLAN.md (section 3, what the crossing changes; section 5, additive content)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.arousal >= 0","strength":"clamp(agent(wife).affect.thrill + agent(wife).disposition.impulseControl, 1, 150)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and exists(fact('crossed', {a: wife, b: other})) and not exists(fact('secret-meeting', {a: wife, b: other}))","interest":"clamp(7 + 12 * (agent(wife).affect.arousal / 100) + 10 * (agent(wife).disposition.impulseControl / 100) + 8 * (agent(wife).disposition.riskTolerance / 100) + 5 * (dyad(wife, other).attraction / 100), 0, 36)","duration":{"min":2,"max":6},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:opportunity","content:om"],"checks":[{"id":"answer","class":"Commitment","subjectRole":"other","propensity":"clamp((agent(other).affect.arousal / 100 + agent(other).drive.pursuit / 100 + dyad(wife, other).attraction / 100 + (100 - agent(other).affect.tension) / 100) / 4, 0, 1)","outcomes":[{"id":"lands","effects":["fact('secret-meeting', {a: wife, b: other, place: 'the room upstairs'}, channel: 'Private')","add(agent(wife).affect.thrill, 4)","add(agent(other).affect.arousal, 4)"],"contract":{"mustInclude":["She puts it to him in words a room cannot hear - the whisper, the time, the place - and he answers in kind. The page shows the arrangement being made: where, when, and what each of them will do to get there."],"mustNot":["the husband hearing it","a sexual act in this beat","a proposition made loudly"]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(wife).affect.tension, 3)","add(agent(wife).affect.confidence, -2)"],"contract":{"mustInclude":["He does not take it, or he takes it carefully and the arrangement does not close: a caution, a look at the room, a not-here. She hears the answer for what it is."],"mustNot":["a refusal that ends the night","a sexual act in this beat"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["Her invitation in words: the whisper, the time, the place."],"mustNot":["a sexual act in this beat","a discovery by the husband"],"stopCondition":"Stop when the arrangement is made or clearly not made.","covertActions":[]}}
```
