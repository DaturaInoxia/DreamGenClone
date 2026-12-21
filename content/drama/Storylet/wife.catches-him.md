---
kind: Storylet
entryId: wife.catches-him
scope: Global
title: She catches him watching
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §6): the CATCH. He has kept the knowledge secret and she was not meant to know — and then she sees him: the dark of the doorway, the door left a hand's width open, his face where no face should be. It writes `mutual-pretense`: both of them now know, and both of them will pretend. From this beat the pretence family is live — her performance for an audience of one, his feigned ignorance — and the secret is over.

## Source
- generated: POST-CROSSING-PLAN.md (section 6, the knowledge register)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension >= 0","strength":"clamp(agent(wife).disposition.perceptiveness + agent(wife).affect.tension, 1, 200)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and exists(fact('crossed', {a: wife})) and (exists(fact('hides-knows', {a: husband, b: wife})) or exists(fact('knows-she-does-not', {a: husband, b: wife}))) and not exists(fact('mutual-pretense', {a: husband, b: wife})) and not exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'}))","interest":"clamp(9 + 14 * (agent(wife).disposition.perceptiveness / 100) + 10 * (agent(wife).affect.tension / 100) + 8 * (agent(wife).affect.thrill / 100), 0, 34)","duration":{"min":2,"max":8},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:watchful"],"checks":[{"id":"catch","class":"Perception","subjectRole":"wife","propensity":"clamp((agent(wife).disposition.perceptiveness / 100 + agent(wife).affect.tension / 100 + (100 - agent(husband).disposition.discretion) / 100) / 3, 0, 1)","outcomes":[{"id":"lands","effects":["fact('mutual-pretense', {a: husband, b: wife}, channel: 'Private')","add(agent(wife).affect.thrill, 3)","add(agent(wife).affect.tension, 3)","add(agent(husband).affect.tension, 4)"],"contract":{"mustInclude":["She sees him seeing her. The page holds the instant of it - his face in the gap, her eyes finding him, the knowledge crossing both ways - and then both of them do the same thing: pretend it did not happen. He does not step out. She does not say his name.","From this beat both know, and both keep pretending. The performance is what is left."],"mustNot":["a confrontation out loud","anyone telling the other what they know","a new sexual act","a third character in the room"]},"endsEncounter":false},{"id":"falls-flat","effects":["add(agent(wife).affect.tension, 1)"],"contract":{"mustInclude":["She does not see him. The moment goes by and the page stays in her view: whatever she was doing, whatever she was thinking, and no sign of him at all."],"mustNot":["a confrontation","the husband in this beat at all","a new sexual act"]},"endsEncounter":false}]}],"effects":[],"contract":{"mustInclude":["She catches him watching, or she does not."],"mustNot":["a new sexual act","a confrontation"],"stopCondition":"Stop when she has seen him or the moment has gone.","covertActions":[]}}
```
