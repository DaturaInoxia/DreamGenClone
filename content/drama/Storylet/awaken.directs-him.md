---
kind: Storylet
entryId: awaken.directs-him
scope: Global
title: Awakening: She directs him to come
---

## Description
She tells him: now, like this, for me. The encounter is already under way and she is the one deciding when it ends — and it ends with both of them feeling it.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (wife-reawakening act directs-him)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.climax \u003E= 0","strength":"1 \u002B agent(wife).need.climax"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and agent(wife).need.climax \u003E= 50 and (exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027asks-for-her\u0027})) or exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027offers-to-give\u0027})) or exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027stranger\u0027}))) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other, scene: world.scene.number})) and not exists(fact(\u0027shared-pleasure\u0027, {a: wife, b: other}))","interest":"clamp(10 \u002B 22 * (agent(wife).need.climax / 100) \u002B 12 * (agent(wife).affect.arousal / 100) \u002B 8 * (agent(wife).disposition.assertiveness / 100), 0, 46)","tags":["agenda:intimacy","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027shared-pleasure\u0027, {a: wife, b: other}, channel: \u0027Public\u0027)","add(agent(wife).affect.confidence, 3)","add(agent(other).affect.thrill, 2)"],"contract":{"mustInclude":["She directs it: now, like this, for me. The encounter is already under way and she is the one who decides when it ends; it ends with both of them feeling it, and she does not look away from what she asked for."],"mustNot":["him deciding when it ends","any group or third person","her husband in the room","a fade before either of them feels it"],"stopCondition":"Stop when he has come by her direction and both of them have felt it land.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
