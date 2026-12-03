---
kind: Storylet
entryId: after.glad
scope: Global
title: Aftermath: He is glad for her
---

## Description
The husband's side of the aftermath: her night with the other man pleased him, and he tells her so. Compersion is at or above his humiliation and at the glad threshold, so this is the marriage that can hold what the night was for her without turning it into a degradation. It raises the couple's trust and his confidence, and it is the exact complement of regret: when one of them is eligible, the other is not.

## Source
- generated: EROTIC-ARC PHASE 2 (2026-12-02) (the aftermath family's glad beat)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.compersion \u003E= 0","strength":"1 \u002B agent(husband).disposition.compersion"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":false,"order":2}],"preconditions":"exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and present(wife) and present(husband) and together(husband, wife) and not together(other, wife) and (agent(husband).disposition.compersion \u003E= agent(husband).disposition.humiliation and agent(husband).disposition.compersion \u003E= 55) and not exists(fact(\u0027aftermath\u0027, {a: wife, kind: \u0027glad\u0027}))","interest":"clamp(10 \u002B 24 * (agent(husband).disposition.compersion / 100) \u002B 10 * (dyad(husband, wife).trust / 100), 0, 44)","tags":["aftermath","agenda:couple-time"],"checks":[],"effects":["fact(\u0027aftermath\u0027, {a: wife, b: husband, kind: \u0027glad\u0027}, channel: \u0027Private\u0027)","add(dyad(husband, wife).trust, 2)","add(agent(husband).affect.confidence, 2)"],"contract":{"mustInclude":["He is glad for her, and the page shows it as HIS: the night is over, the husband and wife are together again, and he tells her \u2014 in his own words, not as a verdict she has to earn \u2014 that what she had was a thing he wanted for her."],"mustNot":["a new sexual act beginning (this is the aftermath)","the other man in this room (the beat is the couple\u0027s)","any humiliation of the husband (he is glad, not degraded)","a discovery or a confession of an affair","male-on-male contact"],"stopCondition":"Stop once he has said what her night was to him and she has heard it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
