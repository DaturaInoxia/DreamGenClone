---
kind: Storylet
entryId: facade.near-catch
scope: Global
title: A glance toward the cover
---

## Description
In a covered facade encounter with the husband in the same room, his head turns toward the cover mid-act. The pair hold still and keep their posture ordinary; he catches only a flicker of movement or stillness that does not quite settle, raising his attentiveness and tension without proving anything yet.

## Source
- decision: D-601 (2026-12-29, session 227283c1: same-room covered facade near-discovery beat so risk stays live inside a facade encounter, feeding `near-discovery` -> `AwarenessPass` and spatially grounded `DiscoveryObservation`)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill >= 0","strength":"1 + agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and colocated(husband, wife) and exists(fact('cover', {a: wife, b: other, scope: 'facade'})) and exists(fact('intimacy-step', {a: wife, b: other, scene: world.scene.number})) and not hidden(husband) and not exists(fact('found-out', {a: husband})) and not exists(fact('watched', {a: husband})) and not exists(fact('discovered', {a: husband})) and not exists(fact('encouragement-known', {a: husband, b: wife}))","interest":"clamp(14 + 18 * (agent(wife).affect.thrill / 100) + 14 * (agent(husband).disposition.attentiveness / 100) + 12 * (agent(husband).affect.tension / 100), 0, 56)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact('near-discovery', {a: husband, b: wife, how: 'saw', what: 'movement behind the cover'}, channel: 'Public')","add(agent(husband).affect.tension, 4)","add(agent(wife).affect.tension, 4)","add(agent(wife).affect.thrill, 5)"],"contract":{"mustInclude":["Mid-encounter at the cover, her husband's gaze swings round toward them across the room. They freeze their hands and hold an ordinary posture above the cover; he does not catch the act itself, but the sudden stillness or glance leaves him with a nagging flicker of suspicion before he looks away."],"mustNot":["physical contact beyond what already happened","undressing further","a new act","any sexual act the beat did not inherit","him actually catching them in the act","a discovery of the affair","a confession of the affair"],"stopCondition":"Stop once his gaze moves on, nothing proved, with the tension hanging over all three of them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":2,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
