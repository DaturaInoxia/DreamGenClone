---
kind: Storylet
entryId: humiliate.compare
scope: Global
title: Cuckold: Compare him to the other
---

## Description
Mild humiliation: she compares him to the other man, out loud, and lets the comparison stand.

## Source
- generated: CUCKOLD-COMPLETE (2026-11-23) (cuckold focus act compare)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.assertiveness \u003E= 0","strength":"1 \u002B agent(wife).disposition.assertiveness"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027threesome-exclusion\u0027})) and present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and (exists(fact(\u0027facilitated\u0027, {a: husband})) or exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) or exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) or exists(fact(\u0027wife-desire-others\u0027, {a: wife, b: other}))) and agent(husband).disposition.humiliation \u003E= agent(husband).disposition.compersion and agent(wife).disposition.assertiveness \u003E= 30 and not exists(fact(\u0027boundary-asserted\u0027, {a: wife, scene: world.scene.number})) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and agent(husband).disposition.humiliation \u003E= 26 and not exists(fact(\u0027humiliation\u0027, {b: husband, kind: \u0027mild\u0027, what: \u0027compare\u0027}))","interest":"clamp(8 \u002B 18 * (agent(wife).disposition.assertiveness / 100) \u002B 16 * (agent(husband).disposition.humiliation / 100) \u002B 6 * (agent(husband).affect.jealousy / 100), 0, 40)","tags":["agenda:watchful","content:humiliate","theme:threesome-exclusion"],"checks":[],"effects":["fact(\u0027humiliation\u0027, {a: wife, b: husband, kind: \u0027mild\u0027, what: \u0027compare\u0027}, channel: \u0027Private\u0027)","add(agent(husband).disposition.humiliation, 2)","add(agent(husband).affect.jealousy, 3)","add(agent(wife).affect.thrill, 2)"],"contract":{"mustInclude":["She compares them, out loud, and does not soften it: what the other man does, what her husband does not, said in front of both of them. Show the sentence landing and show her not taking it back."],"mustNot":["a discovery of the affair","a confession of the affair","the husband refusing or leaving the scene (this beat is him taking it)","another character touching him beyond what the beat names"],"stopCondition":"Stop once the comparison is on the page and no one has undone it.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
