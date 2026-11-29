---
kind: Storylet
entryId: awaken.offers-to-give
scope: Global
title: Awakening: She offers to make him come
---

## Description
She offers before he asks: her mouth, her hand, the promise of it. Giving him pleasure has become its own appetite, not a thing she does because he wants it.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (wife-reawakening act offers-to-give)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.toGive \u003E= 0","strength":"1 \u002B agent(wife).need.toGive"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and agent(wife).need.toGive \u003E= 34 and exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027first-move\u0027})) and not exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027offers-to-give\u0027}))","interest":"clamp(8 \u002B 22 * (agent(wife).need.toGive / 100) \u002B 10 * (agent(wife).affect.arousal / 100) \u002B 6 * (agent(wife).affect.confidence / 100), 0, 42)","tags":["agenda:intimacy","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027offers-to-give\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.arousal, 4)","add(agent(wife).affect.thrill, 4)","add(agent(other).affect.arousal, 6)"],"contract":{"mustInclude":["She offers it before he asks: her mouth, her hand, the promise of it, in her own words. Show that giving him this is what she wants \u2014 the appetite is hers, and the offer is not a favour she is doing him."],"mustNot":["him having to ask first","undressing","any group or third person","her doing it as a duty"],"stopCondition":"Stop once the offer is made and he has answered it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
