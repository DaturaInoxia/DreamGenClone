---
kind: Storylet
entryId: publicfacade.display-unseen
scope: Global
title: Public facade: a display he is looking past
---

## Description
Her husband is close enough to touch and looking somewhere else, and she gives the other man a display he should not be shown: a flash, a bend, a hand where it should not be, held while her husband keeps talking. ENTRY act: state only.

## Source
- legacy: RPThemes#infidelity-public-facade-v4 (family public-facade; the present-and-unaware husband, the adjacent space and the concealed in-plain-sight modes, the exhibitionist display and the composed facade)
- generated: PUBLIC-FACADE-ACTS (2026-11-23) (public-facade focus act publicfacade.display-unseen)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.exhibitionism \u003E= 0","strength":"1 \u002B agent(wife).disposition.exhibitionism"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"present(wife) and present(other) and present(husband) and together(wife, other) and together(wife, husband) and (dyad(wife, other).concealment \u003E= 20 or exists(fact(\u0027cover\u0027, {a: wife, b: other})) or (exists(fact(\u0027at-table\u0027, {a: wife, b: other, c: husband})) and location(wife).privacy \u003C= 45)) and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife})) and not exists(fact(\u0027evidence-found\u0027, {a: husband, b: wife})) and not exists(fact(\u0027discovered\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and agent(husband).disposition.attentiveness \u003C= 45 and not exists(fact(\u0027facade-display\u0027, {a: wife, b: other})) and not hidden(husband)","interest":"clamp(8 \u002B 10 * (agent(wife).affect.thrill / 100) \u002B 14 * (agent(wife).disposition.exhibitionism / 100) \u002B 8 * (agent(wife).need.attention / 100) \u002B 6 * (1 - agent(husband).affect.tension / 100), 0, 44)","tags":["agenda:attention-seeking","content:display","theme:public-facade"],"checks":[],"effects":["fact(\u0027facade-display\u0027, {a: wife, b: other, what: \u0027a flash from under his nose\u0027}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 3)","add(agent(other).affect.arousal, 2)","add(agent(other).need.sexual, 2)","add(agent(other).drive.pursuit, 1)"],"contract":{"mustInclude":["Her husband is within conversational range and not looking, and she shows the other man something he should not be shown \u2014 a flash of breast or thigh, a bend held a beat too long, a hand between her legs. The display is aimed at the man who sees it and depends on the man who does not; his voice is still in the conversation while it happens."],"mustNot":["the husband seeing the display","the display acknowledged out loud between them","public nudity","undressing fully","any sexual act"],"stopCondition":"Stop when he has seen it and her husband has not turned round.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
