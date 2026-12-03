---
kind: Storylet
entryId: affair.double-life.tender
scope: Global
title: The Affair: The double life at home, and she loves him
---

## Description
The ordinary evening at home that is now a performance, in the tender register: she does it out of love, and that is what makes it unbearable. Her warmth and her attachment are the reason the evening is real and the cover is a kindness she is doing him.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (affair focus act double-life.tender)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.warmth \u003E= 0","strength":"1 \u002B agent(wife).disposition.warmth"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"husband","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(husband) and together(husband, wife) and exists(fact(\u0027lovers-before\u0027, {a: wife})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027affair\u0027})) and exists(fact(\u0027alibi\u0027, {a: wife, b: husband})) and not exists(fact(\u0027excuse-cover\u0027, {a: wife, b: husband}))","interest":"clamp(6 \u002B 22 * (agent(wife).disposition.warmth / 100) \u002B 14 * (agent(wife).disposition.attachment / 100), 0, 38)","tags":["agenda:conceal","theme:affair"],"checks":[],"effects":["fact(\u0027excuse-cover\u0027, {a: wife, b: husband}, channel: \u0027Private\u0027)","add(agent(wife).affect.guilt, 2)","add(agent(husband).affect.tension, 1)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["The ordinary evening at home, and everything about it is managed: the phone face-down, the answer that is a little too ready, the part of her evening she does not describe. The register is tender: she manages it because she loves him and does not want to hurt him, and the kindness is the worst of it \u2014 show the real evening underneath the performance, and the effort of keeping him from it."],"mustNot":["a confession","he finds out","the other man in this scene","a second encounter"],"stopCondition":"Stop once the ordinary evening has been shown for what it now is.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
