---
kind: Storylet
entryId: humiliate.told-blind
scope: Global
title: Cuckold: He is told, and she does not know he knows
---

## Description
The accidental humiliation, and a different, crueller scene: she tells him what she did not knowing that he already knows. She thinks she is confessing, or being honest, or being cruel; she is humiliating a man who found out before she started. The contract forbids every line that would tell her.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act told-blind)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and together(husband, wife) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife})) or exists(fact(\u0027desire-spoken\u0027, {a: wife})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and (exists(fact(\u0027knows-she-does-not\u0027, {a: husband, b: wife})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife}))) and exists(fact(\u0027intimacy-step\u0027, {a: wife})) and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027, what: \u0027told-blind\u0027}))","interest":"clamp(8 \u002B 14 * (agent(wife).disposition.assertiveness / 100) \u002B 18 * (agent(husband).disposition.humiliation / 100) \u002B 6 * (agent(wife).affect.thrill / 100), 0, 42)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027mild\u0027, what: \u0027told-blind\u0027}, channel: \u0027Private\u0027)","add(agent(husband).affect.tension, 4)","add(agent(husband).disposition.selfRegard, -1)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["She tells him what she did and why, in her own words, believing she is telling him something he does not know: the other man, what they did, what she wanted. Show him taking it and saying nothing that would tell her he already knew \u2014 no question that gives it away, no look that says it, no confession of his own. The cruelty is that she does not know she is doing it, and she must not find out in this beat."],"mustNot":["her learning that he knows","him saying or implying that he knew","him asking about it as a man who already knew","a third person telling her","a discovery in this beat (it already happened)","any line that makes her knowingly cruel"],"stopCondition":"Stop once she has told him and he has kept what he knows.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
