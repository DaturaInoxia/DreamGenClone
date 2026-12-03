---
kind: Storylet
entryId: awaken.asks-for-it.ashamed
scope: Global
title: Awakening: She asks for what she wants, and hears herself
---

## Description
She says what she wants done to her — and hears her own voice doing it. The ashamed register: her guilt and her conscience are the reason the words cost her, and she almost takes them back.

## Source
- generated: AWAKENING COMPLETE (2026-11-23) (wife-reawakening act asks-for-it.ashamed)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).affect.guilt \u003E= 0","strength":"1 \u002B agent(wife).affect.guilt"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and agent(wife).need.climax \u003E= 34 and exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027first-move\u0027})) and not exists(fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027asks-for-her\u0027}))","interest":"clamp(6 \u002B 22 * (agent(wife).affect.guilt / 100) \u002B 14 * (agent(wife).disposition.conscience / 100), 0, 40)","tags":["agenda:intimacy","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027initiative-taken\u0027, {a: wife, b: other, what: \u0027asks-for-her\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.confidence, 2)","add(agent(wife).affect.arousal, 2)","add(agent(wife).affect.guilt, 1)"],"contract":{"mustInclude":["She asks for it in words \u2014 what she wants, where, how long \u2014 and the register is ashamed: she hears her own voice saying it and the words cost her, and she almost takes them back when he hears. Not a hint and not a request for permission; the thing itself, said badly, and she does not withdraw it."],"mustNot":["him guessing instead of her asking","undressing","a full sexual act","any group or third person"],"stopCondition":"Stop when the words are out and he has heard them.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"exclusivePair":true}
```
