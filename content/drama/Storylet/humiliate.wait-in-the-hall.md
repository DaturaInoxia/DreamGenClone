---
kind: Storylet
entryId: humiliate.wait-in-the-hall
scope: Global
title: Cuckold: She sends him into the hall
---

## Description
Mild humiliation, and the purest exclusion: she takes the other man into the room and puts her husband outside it — present, one door away, told to wait where he can hear. The gate requires him in a different place from the two of them, so the exclusion is the state the beat fires in.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act wait-in-the-hall)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and present(other) and together(wife, other) and not together(husband, wife) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife, b: other}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 26 and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027, what: \u0027wait-in-the-hall\u0027}))","interest":"clamp(8 \u002B 16 * (agent(wife).disposition.assertiveness / 100) \u002B 18 * (agent(husband).disposition.humiliation / 100) \u002B 6 * (100 - agent(wife).disposition.warmth) / 100, 0, 44)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027mild\u0027, what: \u0027wait-in-the-hall\u0027}, channel: \u0027Private\u0027)","fact(\u0027excluded\u0027, {a: wife, b: husband, how: \u0027hall\u0027}, channel: \u0027Public\u0027)","add(agent(husband).disposition.humiliation, 1)","add(agent(husband).affect.tension, 5)"],"contract":{"mustInclude":["She sends him out and he goes: the sentence, the door, the place in the hall where he stands, and the two of them on the other side of it. He is present and kept out of the room \u2014 not watching from the doorway, not in the room at all \u2014 and she does not come to check on him. Show the waiting itself: the minutes, what he can hear, and the fact that nobody calls him in."],"mustNot":["the husband in the room with them","the husband seeing them","a discovery or a confession","her apologising for it","any touching of him"],"stopCondition":"Stop once he is in the hall and the door is between them.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
