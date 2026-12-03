---
kind: Storylet
entryId: publicfacade.under-cover.shaken
scope: Global
title: Public facade: a hand under the table, and not quite steady
---

## Description
The husband is at the table with them, mid-conversation, and her hand finds the other man under the cover of the cloth — and it costs her: her tension and her guilt are what she is carrying while she keeps her voice level, and the effort shows only to the man beside her. The shaken register of the concealed touch: same act, same gate, same band as the base touch.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.under-cover.shaken)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension \u003E= 0","strength":"1 \u002B agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment \u003E= 20 or exists(fact(\u0027cover\u0027, {a: wife, b: other})) or (exists(fact(\u0027at-table\u0027, {a: wife, b: other, c: husband})) and location(wife).privacy \u003C= 45)) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and not exists(fact(\u0027facade-cover-touch\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 24 * (agent(wife).affect.tension / 100) \u002B 16 * (agent(wife).affect.guilt / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:conceal","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-cover-touch\u0027, {a: wife, b: other, how: \u0027her hand under the table, not quite steady\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 2)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The register is shaken: her husband is at the table with them and her hand is under it, and the doing of it costs her \u2014 her breath is not quite even, the second sentence comes out a beat late, and she is aware of every inch of the table between her face and her hand. Only the other man can feel the tremor; her husband hears a wife answering a question. The effort is the scene, and it stays hidden from him."],"mustNot":["the husband seeing or noticing the touch","the touch acknowledged out loud between them","undressing","any climax","a private room or a closed door","leaving the table"],"stopCondition":"Stop while her husband is still talking and does not know, and the effort of it is still on her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
