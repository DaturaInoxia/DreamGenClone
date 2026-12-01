---
kind: Storylet
entryId: humiliate.tell-him
scope: Global
title: Cuckold: Tell him what she did
---

## Description
Extreme humiliation, the deliberate told-after: she tells him what happened and what she wants him to do about it, knowing he knows and wanting him to hear it. Gated on an exclusion he was kept in, so the telling is the aftermath of the exclusion rather than a substitute for it.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act tell-him)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and together(husband, wife) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife})) or exists(fact(\u0027desire-spoken\u0027, {a: wife})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 56 and (agent(husband).disposition.humiliation - agent(husband).disposition.compersion) \u003E= 30 and exists(fact(\u0027intimacy-step\u0027, {a: wife})) and exists(fact(\u0027excluded\u0027, {b: husband})) and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027extreme\u0027, what: \u0027tell-him\u0027})) and exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027}))","interest":"clamp(12 \u002B 18 * (agent(wife).disposition.assertiveness / 100) \u002B 22 * (agent(husband).disposition.humiliation / 100), 0, 46)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027extreme\u0027, what: \u0027tell-him\u0027}, channel: \u0027Private\u0027)","add(agent(husband).disposition.humiliation, 3)","add(agent(husband).disposition.selfRegard, -2)","add(agent(wife).disposition.selfRegard, 2)"],"contract":{"mustInclude":["She tells him what she did, in detail, and what she wants him to do about it \u2014 and he takes it. Show her saying it plainly rather than cruelly, and show him receiving it without defending himself."],"mustNot":["a discovery of the affair","a confession of the affair","the husband refusing or leaving the scene (this beat is him taking it)","another character touching him beyond what the beat names"],"stopCondition":"Stop once she has told him and he has taken it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
