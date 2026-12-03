---
kind: Storylet
entryId: humiliate.thank-him.grateful
scope: Global
title: Cuckold: Make him thank her, and mean it gladly
---

## Description
Mild humiliation, the grateful register: she makes him thank her and she takes it as affection rather than degradation — the marriage's love and her own warmth are what let it be said. Same act, same room, same band as the base thanks; the character picks the register.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act thank-him.grateful)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.warmth \u003E= 0","strength":"1 \u002B agent(wife).disposition.warmth"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife, b: other}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 26 and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027, what: \u0027thank-him.grateful\u0027}))","interest":"clamp(6 \u002B 22 * (dyad(husband, wife).love / 100) \u002B 16 * (agent(wife).disposition.warmth / 100), 0, 40)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027mild\u0027, what: \u0027thank-him.grateful\u0027}, channel: \u0027Private\u0027)","add(agent(husband).disposition.humiliation, 1)","add(agent(husband).disposition.selfRegard, -1)","add(agent(wife).disposition.selfRegard, 1)","add(dyad(husband, wife).love, 1)"],"contract":{"mustInclude":["The register is grateful: she makes him thank her and she takes it as affection rather than degradation \u2014 the marriage\u0027s love and her own warmth are what let it be said."],"mustNot":["a discovery of the affair","a confession of the affair","the husband refusing or leaving the scene (this beat is him taking it)","another character touching him beyond what the beat names"],"stopCondition":"Stop once he has thanked her and she has heard it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
