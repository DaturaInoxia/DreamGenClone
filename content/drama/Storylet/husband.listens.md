---
kind: Storylet
entryId: husband.listens
scope: Global
title: He listens at the door
---

## Description
POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §5): the watcher family's LISTEN. He knows, he keeps it secret, and he cannot help going to where he can hear them: the door, the wall, the window. The `overheard` fact records what he heard (a is her voice, `by` is him); his arousal and tension move while he listens and he is not seen. It is the same knowledge register as the watch, with the eyes replaced by the ears.

## Source
- generated: POST-CROSSING-PLAN.md (section 5, additive content; section 6, the knowledge register)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.voyeurism >= 0","strength":"clamp(agent(husband).disposition.voyeurism + agent(husband).affect.arousal, 1, 200)"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":false,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and not together(husband, wife) and exists(fact('crossed', {a: wife, b: other})) and (exists(fact('hides-knows', {a: husband, b: wife})) or exists(fact('knows-she-does-not', {a: husband, b: wife}))) and not exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'})) and not exists(fact('overheard', {a: wife, by: husband}))","interest":"clamp(7 + 16 * (agent(husband).disposition.voyeurism / 100) + 8 * (agent(husband).affect.arousal / 100) + 6 * (agent(husband).affect.tension / 100), 0, 34)","duration":{"min":3,"max":10},"tempo":"tempo.steady","gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":[],"tags":["agenda:watchful"],"checks":[],"effects":["fact('overheard', {a: wife, by: husband, what: 'her voice through the door'}, channel: 'Private')","add(agent(husband).affect.arousal, 3)","add(agent(husband).affect.tension, 2)"],"contract":{"mustInclude":["He goes where he can hear them and stays: the door left a hand's width open, the wall, the window, the sound of her voice and the other man's. The page shows him listening - still, breathing carefully, not going in - and what the sounds do to him.","He is not seen. She does not know he is there."],"mustNot":["a confrontation","the pair seeing or hearing him","a new sexual act staged for him","telling her he knows"],"stopCondition":"Stop when the decision is made and the page has shown it.","covertActions":[]}}
```
