---
kind: Storylet
entryId: humiliate.thank-him
scope: Global
title: Cuckold: Make him thank her
---

## Description
Mild humiliation: she makes him thank her for it — for the night, for the room, for letting it happen — and makes him mean it.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act thank-him)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife, b: other}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 26 and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027, what: \u0027thank-him\u0027}))","interest":"clamp(8 \u002B 18 * (agent(wife).disposition.assertiveness / 100) \u002B 16 * (agent(husband).disposition.humiliation / 100), 0, 38)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027mild\u0027, what: \u0027thank-him\u0027}, channel: \u0027Private\u0027)","add(agent(husband).disposition.humiliation, 1)","add(agent(husband).disposition.selfRegard, -1)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["She makes him thank her for it \u2014 for the night, for the room, for letting it happen \u2014 and makes him mean it. Show what it costs him to say and what it does to him to be made to say it."],"mustNot":["a discovery of the affair","a confession of the affair","the husband refusing or leaving the scene (this beat is him taking it)","another character touching him beyond what the beat names"],"stopCondition":"Stop once he has thanked her and she has heard it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
