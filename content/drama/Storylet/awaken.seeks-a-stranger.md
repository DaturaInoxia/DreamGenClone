---
kind: Storylet
entryId: awaken.seeks-a-stranger
scope: Global
title: Awakening: She seeks a stranger
---

## Description
She chooses the man she does not know: no history, nothing to fall back on, nobody who could tell her husband her name. Her standards have come down far enough that the stranger is acceptable.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (wife-reawakening act seeks-a-stranger)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty \u003E= 0","strength":"1 \u002B agent(wife).need.novelty"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and agent(wife).disposition.standards \u003C= 66 and agent(wife).need.novelty \u003E= 50 and not exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027stranger\u0027}))","interest":"clamp(8 \u002B 22 * (100 - agent(wife).disposition.standards) / 100 \u002B 14 * (agent(wife).need.novelty / 100) \u002B 8 * (agent(wife).affect.thrill / 100), 0, 44)","tags":["agenda:intimacy","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027stranger\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 3)","add(agent(wife).need.novelty, 2)"],"contract":{"mustInclude":["She chooses the man she does not know: no history between them, nothing to fall back on, nobody who could tell her husband her name. Show her deciding that the not-knowing is part of what she wants, and show the stranger being a stranger \u2014 he does not know her either."],"mustNot":["him already being a friend or a lover","undressing","a full sexual act in this beat","any group or third person","her husband being told or finding out"],"stopCondition":"Stop once she has chosen him and they both know what it is.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
