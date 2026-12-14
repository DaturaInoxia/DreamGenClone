---
kind: Storylet
entryId: publicfacade.slip-aside
scope: Global
title: Public facade: she steps into the next room with him
---

## Description
The party is loud enough that leaving it for a minute is nothing: she and the other man are in the hallway, the garden, the den â€” the husband still in the party room one room away â€” and neither of them says how long they will be. ENTRY act: the separation IS the state (<c>not exists(fact('at-table', {a: wife, b: other, c: husband}))</c>).

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.slip-aside)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty \u003E= 0","strength":"1 \u002B agent(wife).need.novelty"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":false,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and not exists(fact('at-table', {a: wife, b: other, c: husband})) and location(wife).privacy \u003C= 45 and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and not exists(fact(\u0027facade-stepped-aside\u0027, {a: wife, b: other})) and not hidden(husband)","interest":"clamp(8 \u002B 12 * (agent(wife).affect.thrill / 100) \u002B 8 * (agent(wife).disposition.receptivity / 100) \u002B 12 * (agent(wife).need.novelty / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100) \u002B 12 * (1 - agent(husband).disposition.attentiveness / 100) \u002B 30 * (exists(fact(\u0027displayed\u0027, {a: wife, b: other})) ? 1 : 0), 0, 70)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-stepped-aside\u0027, {a: wife, b: other, where: \u0027the next room\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["The party is one room away and her husband is still in it. She and the other man are through the door \u2014 the hallway, the garden, the den \u2014 close enough that the party is still audible and far enough that nobody can see them. The leaving is casual, and nobody explains it."],"mustNot":["the husband following them","the husband noticing her go","a room the party cannot reach","a door that shuts the party out for long","any climax"],"stopCondition":"Stop when they are through the door and the party is still going on without them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
