---
kind: Storylet
entryId: publicfacade.under-cover
scope: Global
title: Public facade: a hand under the table
---

## Description
The husband is at the table with them, mid-conversation, and the wife's hand finds the other man under the cover of the cloth: a touch kept below the table while she answers her husband normally. ENTRY act: state only — the husband present and unaware, the pair together, and the table (or a taken cover) is the whole gate.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.under-cover)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.thrill \u003E= 0","strength":"1 \u002B agent(wife).affect.thrill"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment \u003E= 20 or exists(fact(\u0027cover\u0027, {a: wife, b: other})) or (exists(fact(\u0027at-table\u0027, {a: wife, b: other, c: husband})) and location(wife).privacy \u003C= 45)) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and not exists(fact(\u0027facade-cover-touch\u0027, {a: wife, b: other}))","interest":"clamp(8 \u002B 14 * (agent(wife).affect.thrill / 100) \u002B 12 * (agent(wife).disposition.exhibitionism / 100) \u002B 8 * (agent(wife).disposition.receptivity / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-cover-touch\u0027, {a: wife, b: other, how: \u0027her hand under the table\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["Her husband is at the table with them \u2014 the three of them seated at it, close enough to be part of the same conversation \u2014 and he does not see what her hand is doing under it. The touch stays below the table line, the cloth or her own body between it and the room, and her face stays in the conversation while it happens."],"mustNot":["the husband seeing or noticing the touch","the touch acknowledged out loud between them","undressing","any climax","a private room or a closed door","leaving the table"],"stopCondition":"Stop while her husband is still talking and does not know.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
