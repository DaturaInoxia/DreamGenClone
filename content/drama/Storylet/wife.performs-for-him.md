---
kind: Storylet
entryId: wife.performs-for-him
scope: Global
title: The show is for him now
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §6): the OPEN SECRET's display. She has caught him watching and neither of them has said it, so what used to be a display for the room becomes a display for an audience of one who is pretending not to watch: she gives him the show he has been taking, and he keeps his face still. It is the `mutual-pretense` state's own display — the pretence family's third beat — and it is still an ordinary candidate, never forced.

## Source
- generated: POST-CROSSING-PLAN.md (section 6, the knowledge register)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill >= 0","strength":"clamp(agent(wife).affect.thrill + agent(wife).disposition.exhibitionism, 1, 200)"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and exists(fact('crossed', {a: wife, b: other})) and exists(fact('mutual-pretense', {a: husband, b: wife})) and not exists(fact('displayed', {a: wife, b: other, what: 'performs'})) and (location(wife).privacy >= 20 or dyad(wife, other).concealment >= 20)","interest":"clamp(10 + 14 * (agent(wife).disposition.exhibitionism / 100) + 12 * (agent(wife).affect.thrill / 100) + 8 * (agent(wife).disposition.receptivity / 100) + 6 * (agent(husband).affect.tension / 100), 0, 44)","duration":{"min":2,"max":8},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:attention-seeking","content:display","theme:exhibitionism"],"checks":[],"effects":["fact('displayed', {a: wife, b: other, what: 'performs', deniability: 'deniable', aim: 'direct'}, channel: 'Private')","fact('watched', {a: husband, b: wife}, channel: 'Covert')","add(agent(wife).affect.thrill, 5)","add(agent(wife).affect.arousal, 2)","add(agent(other).affect.arousal, 4)","add(agent(other).need.sexual, 4)","add(agent(other).drive.pursuit, 2)","add(dyad(wife, other).attraction, 2)"],"contract":{"mustInclude":["The display is for him now and both of them know it: she shows him what she is doing with the other man - the bare skin, the position, the look over her shoulder - and her husband keeps his face still because he has decided he does not know.","The pretence holds on both sides: neither of them names it, and the room has no idea."],"mustNot":["the husband giving a sign that he knows","either of them saying it out loud","a third character noticing","a new sexual act in this beat"],"stopCondition":"Stop when the beat has said what it is for.","covertActions":[]}}
```
