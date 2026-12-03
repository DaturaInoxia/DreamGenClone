---
kind: Storylet
entryId: awaken.directs-him.commanding
scope: Global
title: Awakening: She directs him to come, because she is the one deciding
---

## Description
She tells him: now, like this, for me — and the directing is command. The commanding register: her self-regard and her manipulativeness are the reason the encounter ends when she says it does.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (wife-reawakening act directs-him.commanding)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.selfRegard \u003E= 0","strength":"1 \u002B agent(wife).disposition.selfRegard"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and agent(wife).need.climax \u003E= 50 and (exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027asks-for-her\u0027})) or exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027offers-to-give\u0027})) or exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027stranger\u0027}))) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, scene: world.scene.number})) and not exists(fact(\u0027shared-pleasure\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 22 * (agent(wife).disposition.selfRegard / 100) \u002B 14 * (agent(wife).disposition.manipulativeness / 100), 0, 42)","tags":["agenda:intimacy","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027shared-pleasure\u0027, {a: wife, b: other}, channel: \u0027Public\u0027)","add(agent(wife).affect.confidence, 3)","add(agent(other).affect.thrill, 2)","add(agent(wife).disposition.selfRegard, 1)"],"contract":{"mustInclude":["She directs it \u2014 now, like this, for me \u2014 and the register is commanding: it is an order, and she watches him obey it. The encounter ends when she says it does, and she is the one who decides what he is allowed to do on the way there. Both of them feel it land, and she does not pretend she was not the one holding it."],"mustNot":["him deciding when it ends","any group or third person","her husband in the room","a fade before either of them feels it"],"stopCondition":"Stop when he has come by her direction and both of them have felt it land.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
