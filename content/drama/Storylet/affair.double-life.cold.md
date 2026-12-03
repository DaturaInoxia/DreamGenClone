---
kind: Storylet
entryId: affair.double-life.cold
scope: Global
title: The Affair: The double life at home, run like a job
---

## Description
The ordinary evening at home that is now a performance, in the cold register: she manages it. Her confidence and her self-regard are the reason the phone, the answers and the parts of her evening she does not describe are all in order.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act double-life.cold)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.confidence \u003E= 0","strength":"1 \u002B agent(wife).affect.confidence"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and together(husband, wife) and exists(fact(\u0027lovers-before\u0027, {a: wife})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027affair\u0027})) and exists(fact(\u0027alibi\u0027, {a: wife, b: husband})) and not exists(fact(\u0027excuse-cover\u0027, {a: wife, b: husband}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.confidence / 100) \u002B 14 * (agent(wife).disposition.selfRegard / 100), 0, 38)","tags":["agenda:conceal","theme:affair"],"checks":[],"effects":["fact(\u0027excuse-cover\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.guilt, 2)","add(agent(husband).affect.tension, 1)","add(agent(wife).affect.confidence, 1)"],"contract":{"mustInclude":["The ordinary evening at home, and everything about it is managed: the phone face-down, the answer that is a little too ready, the part of her evening she does not describe. The register is cold: she runs it like a job and runs it well, and there is nothing in her manner that asks him to look closer. Show the performance as competence, not as guilt."],"mustNot":["a confession","he finds out","the other man in this scene","a second encounter"],"stopCondition":"Stop once the ordinary evening has been shown for what it now is.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
