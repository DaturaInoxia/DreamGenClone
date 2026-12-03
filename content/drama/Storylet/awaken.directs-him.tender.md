---
kind: Storylet
entryId: awaken.directs-him.tender
scope: Global
title: Awakening: She directs him to come, for him
---

## Description
She tells him: now, like this, for me — and the directing is care. The tender register: her warmth and what she wants from him are the reason she is running the ending for both of them.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (wife-reawakening act directs-him.tender)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).disposition.warmth \u003E= 0","strength":"1 \u002B agent(wife).disposition.warmth"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and agent(wife).need.climax \u003E= 50 and (exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027asks-for-her\u0027})) or exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027offers-to-give\u0027})) or exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027stranger\u0027}))) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, scene: world.scene.number})) and not exists(fact(\u0027shared-pleasure\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 22 * (agent(wife).disposition.warmth / 100) \u002B 14 * (agent(wife).need.intimacy / 100), 0, 42)","tags":["agenda:intimacy","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027shared-pleasure\u0027, {a: wife, b: other}, channel: \u0027Public\u0027)","add(agent(wife).affect.confidence, 3)","add(agent(other).affect.thrill, 2)","add(agent(wife).need.intimacy, 1)"],"contract":{"mustInclude":["She directs it \u2014 now, like this, for me \u2014 and the register is tender: the commands are care, she watches his face for what he needs, and she is giving him the ending as much as taking hers. The encounter ends with both of them feeling it, and she does not look away from what she asked for."],"mustNot":["him deciding when it ends","any group or third person","her husband in the room","a fade before either of them feels it"],"stopCondition":"Stop when he has come by her direction and both of them have felt it land.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
