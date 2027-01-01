---
kind: Storylet
entryId: publicfacade.display-unseen.shaken
scope: Global
title: Public facade: a display he is looking past, and her hands are not steady
---

## Description
Her husband is close enough to touch and looking somewhere else, and she gives the other man a display he should not be shown â€” and it costs her: her tension and her guilt are under it, and the ordinary face she holds over it is the effort. The shaken register of the display under his nose.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.display-unseen.shaken)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.tension >= 0","strength":"1 + agent(wife).affect.tension"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment >= 20 or exists(fact('cover', {a: wife, b: other})) or (exists(fact('at-table', {a: wife, b: other, c: husband})) and location(wife).privacy <= 45)) and not exists(fact('noticed', {a: husband, b: wife})) and not exists(fact('evidence-found', {a: husband, b: wife})) and not exists(fact('discovered', {a: husband, b: wife})) and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('knows-she-does-not', {a: husband, b: wife})) and not exists(fact('facade-display', {a: wife, b: other})) and not hidden(husband)","interest":"clamp(6 + 24 * (agent(wife).affect.tension / 100) + 16 * (agent(wife).affect.guilt / 100) + 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact('facade-display', {a: wife, b: other, what: 'a display given at a cost, under his nose'}, channel: 'Private')","add(agent(wife).affect.thrill, 3)","add(agent(other).affect.arousal, 2)","add(agent(other).need.sexual, 2)","add(agent(other).drive.pursuit, 1)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The register is shaken: her husband is within conversational range and not looking, and she gives the other man a display he should not be shown — and the doing of it costs her, so the display is short, her hand is not quite steady, and she puts herself back together at once. Show the ordinary face as work: the sentence she has to start again, the swallow, the glance at her husband she does not let become a look. He sees only a wife at a party, a little warm."],"mustNot":["the husband seeing the display","the display acknowledged out loud between them","public nudity","undressing fully","any sexual act"],"stopCondition":"Stop when he has seen it and her husband has not turned round, and she has got herself back together.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
