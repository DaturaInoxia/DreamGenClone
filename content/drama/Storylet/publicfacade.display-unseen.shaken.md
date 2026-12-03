---
kind: Storylet
entryId: publicfacade.display-unseen.shaken
scope: Global
title: Public facade: a display he is looking past, and her hands are not steady
---

## Description
Her husband is close enough to touch and looking somewhere else, and she gives the other man a display he should not be shown — and it costs her: her tension and her guilt are under it, and the ordinary face she holds over it is the effort. The shaken register of the display under his nose.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.display-unseen.shaken)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension \u003E= 0","strength":"1 \u002B agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027public-facade\u0027})) and present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment \u003E= 20 or exists(fact(\u0027cover\u0027, {a: wife, b: other})) or (exists(fact(\u0027at-table\u0027, {a: wife, b: other, c: husband})) and location(wife).privacy \u003C= 45)) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and not exists(fact(\u0027facade-display\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 24 * (agent(wife).affect.tension / 100) \u002B 16 * (agent(wife).affect.guilt / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-display\u0027, {a: wife, b: other, what: \u0027a display given at a cost, under his nose\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 3)","add(agent(other).affect.arousal, 2)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The register is shaken: her husband is within conversational range and not looking, and she gives the other man a display he should not be shown \u2014 and the doing of it costs her, so the display is short, her hand is not quite steady, and she puts herself back together at once. Show the ordinary face as work: the sentence she has to start again, the swallow, the glance at her husband she does not let become a look. He sees only a wife at a party, a little warm."],"mustNot":["the husband seeing the display","the display acknowledged out loud between them","public nudity","undressing fully","any sexual act"],"stopCondition":"Stop when he has seen it and her husband has not turned round, and she has got herself back together.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
