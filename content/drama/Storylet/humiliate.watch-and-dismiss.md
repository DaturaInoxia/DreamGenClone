---
kind: Storylet
entryId: humiliate.watch-and-dismiss
scope: Global
title: Cuckold: Make him watch, then send him out
---

## Description
Extreme humiliation: she makes him watch the encounter and then dismisses him â€” the dismissal is the register the humiliation dimension's top band admits, and it is earned by a committed mild act first.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act watch-and-dismiss)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife, b: other}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 56 and (agent(husband).disposition.humiliation - agent(husband).disposition.compersion) \u003E= 30 and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027extreme\u0027, what: \u0027watch-and-dismiss\u0027})) and exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027}))","interest":"clamp(12 \u002B 20 * (agent(wife).disposition.assertiveness / 100) \u002B 22 * (agent(husband).disposition.humiliation / 100) \u002B 8 * (agent(husband).disposition.voyeurism / 100), 0, 50)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027extreme\u0027, what: \u0027watch-and-dismiss\u0027}, channel: \u0027Private\u0027)","fact(\u0027excluded\u0027, {a: wife, b: husband, how: \u0027dismissed\u0027}, channel: \u0027Public\u0027)","add(agent(husband).disposition.humiliation, 3)","add(agent(husband).disposition.selfRegard, -2)","add(agent(husband).affect.arousal, 5)"],"contract":{"mustInclude":["She makes him watch, and then she sends him out of the room. Show the whole arc in one beat: what he is made to see, the sentence that ends it, and him going. He does not refuse and she does not comfort him."],"mustNot":["a discovery of the affair","a confession of the affair","the husband refusing or leaving the scene (this beat is him taking it)","another character touching him beyond what the beat names"],"stopCondition":"Stop once he has been sent out and the door is shut on him.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
