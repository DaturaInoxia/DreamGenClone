---
kind: Storylet
entryId: humiliate.wait-in-the-hall.dreading
scope: Global
title: Cuckold: She sends him into the hall, and dreads it
---

## Description
Mild humiliation, the dreading register: she puts her husband outside the door and the exclusion costs her — her guilt and her conscience are what make the waiting hard, and she does it anyway. Same structural exclusion, same mild band and disclosure as the base waiting; the character picks the register.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act wait-in-the-hall.dreading)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt \u003E= 0","strength":"1 \u002B agent(wife).affect.guilt"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and present(other) and together(wife, other) and not together(husband, wife) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife, b: other}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 26 and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027, what: \u0027wait-in-the-hall.dreading\u0027}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.guilt / 100) \u002B 14 * (agent(wife).disposition.conscience / 100), 0, 44)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027mild\u0027, what: \u0027wait-in-the-hall.dreading\u0027}, channel: \u0027Private\u0027)","fact(\u0027excluded\u0027, {a: wife, b: husband, how: \u0027hall\u0027}, channel: \u0027Public\u0027)","add(agent(husband).disposition.humiliation, 1)","add(agent(husband).affect.tension, 5)","add(agent(wife).affect.guilt, 2)"],"contract":{"mustInclude":["The register is dreading: she puts her husband outside the door and the exclusion costs her \u2014 her guilt and her conscience are what make the waiting hard, and she does it anyway. He is present and kept out of the room, the two of them are on the other side of the door, and she does not call him in."],"mustNot":["the husband in the room with them","the husband seeing them","a discovery or a confession","her apologising for it","any touching of him"],"stopCondition":"Stop once he is in the hall and the door is between them.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
