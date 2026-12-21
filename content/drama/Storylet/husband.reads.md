---
kind: Storylet
entryId: husband.reads
scope: Global
title: He reads her on the way back
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §7): HIS READ on the return. It only fires when he is present and attentive — an inattentive husband does not read anything — and it reads the signs her composure left: the flush, the late answer, the way she is standing. It may write his suspicion (`husband-stance suspects` beside `noticed`), which is the read path of the knowledge register; it never writes that he knows. It can miss, and a miss is not a discovery.

## Source
- generated: POST-CROSSING-PLAN.md (section 7, the return; section 6, the knowledge register)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.attentiveness >= 0","strength":"clamp(agent(husband).disposition.attentiveness + agent(husband).affect.tension, 1, 200)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and exists(fact('crossed', {a: wife})) and exists(fact('returned-composed', {a: wife})) and agent(husband).disposition.attentiveness >= 45 and not exists(fact('noticed', {a: husband, b: wife}))","interest":"clamp(7 + 14 * (agent(husband).disposition.attentiveness / 100) + 10 * (agent(husband).disposition.perceptiveness / 100) + 6 * (agent(husband).affect.tension / 100), 0, 34)","duration":{"min":3,"max":8},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:watchful","content:return-settle"],"checks":[{"id":"read","class":"Perception","subjectRole":"husband","propensity":"clamp((agent(husband).disposition.attentiveness / 100 + agent(husband).disposition.perceptiveness / 100 + agent(husband).affect.tension / 100 + (exists(fact(\u0027overheard\u0027, {a: wife, by: husband})) ? 1 : 0)) / 4, 0, 1)","outcomes":[{"id":"lands","effects":["fact('noticed', {a: husband, b: wife}, channel: 'Private')","fact('husband-stance', {a: husband, b: wife, stance: 'suspects', source: 'read', knownToWife: 'false'}, channel: 'Private')","add(agent(husband).affect.tension, 3)"],"contract":{"mustInclude":["He reads her and the page shows the reading being assembled: one small thing at a time - the flush, the answer a half-beat late, the way she is holding her glass - and the idea forming behind his face that something happened. He does not accuse her and he does not know what it was."],"mustNot":["a confession","an accusation out loud","a discovery of the affair","a new sexual act"]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(husband).affect.tension, 1)"],"contract":{"mustInclude":["He looks at her and reads nothing he can hold: the evening is ordinary, she is ordinary, and the moment passes. The page must not hint at what he almost saw."],"mustNot":["a suspicion","a discovery of the affair","a new sexual act"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["The husband's read on the return - present and attentive, sign by sign."],"mustNot":["a new sexual act","a confession"],"stopCondition":"Stop when he has read something or read nothing.","covertActions":[]}}
```
