---
kind: Storylet
entryId: publicfacade.under-cover
scope: Global
title: Public facade: a hand under the table
---

## Description
The husband is at the table with them, mid-conversation, and the wife's hand finds the other man under the cover of the cloth: a touch kept below the table while she answers her husband normally. ENTRY act: state only â€” the husband present and unaware, the pair together, and the table (or a taken cover) is the whole gate.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.under-cover)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill >= 0","strength":"1 + agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment >= 20 or exists(fact('cover', {a: wife, b: other})) or (exists(fact('at-table', {a: wife, b: other, c: husband})) and location(wife).privacy <= 45)) and not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) and not exists(fact('facade-cover-touch', {a: wife, b: other})) and not hidden(husband)","interest":"clamp(8 + 14 * (agent(wife).affect.thrill / 100) + 12 * (agent(wife).disposition.exhibitionism / 100) + 8 * (agent(wife).disposition.receptivity / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact('facade-cover-touch', {a: wife, b: other, how: 'her hand under the table'}, channel: 'Private')","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["Her husband is at the table with them — the three of them seated at it, close enough to be part of the same conversation — and he does not see what her hand is doing under it. The touch stays below the table line, the cloth or her own body between it and the room, and her face stays in the conversation while it happens."],"mustNot":["the husband seeing or noticing the touch","the touch acknowledged out loud between them","undressing","any climax","a private room or a closed door","leaving the table"],"stopCondition":"Stop while her husband is still talking and does not know.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
