---
kind: Storylet
entryId: stag.joins
scope: Global
title: Stag: He joins in
---

## Description
He stops watching and joins them: the three of them in the same act, no one excluded, and he is glad of every part of it. This is the mode his compersion and his nerve can pay for.

## Source
- generated: STAG-COMPLETE (2026-11-23) (stag focus act joins)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.compersion \u003E= 0","strength":"1 \u002B agent(husband).disposition.compersion"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1},{"name":"other","eligibility":"true","renders":true,"order":2}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027stag-vixen\u0027})) and present(husband) and present(wife) and present(other) and together(husband, wife) and together(wife, other) and exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and exists(fact(\u0027accepted\u0027, {a: husband, b: wife})) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and exists(fact(\u0027offer-answered\u0027, {a: other, b: wife, answer: \u0027accepted\u0027})) and agent(husband).disposition.humiliation \u003C agent(husband).disposition.compersion and (agent(husband).disposition.compersion \u003E= 60 and agent(husband).affect.tension \u003C= 35 and agent(husband).disposition.encouragement \u003E= 45) and not exists(fact(\u0027no-exclusion\u0027, {a: husband, b: wife}))","interest":"clamp(10 \u002B 22 * (agent(husband).disposition.compersion / 100) \u002B 10 * (agent(husband).disposition.encouragement / 100) \u002B 8 * (1 - agent(husband).affect.tension / 100), 0, 48)","tags":["agenda:encourage","content:facilitate","theme:stag-vixen"],"checks":[],"effects":["fact(\u0027no-exclusion\u0027, {a: husband, b: wife}, channel: \u0027Public\u0027)","fact(\u0027consensual-contact\u0027, {a: husband, b: wife}, channel: \u0027Private\u0027)","add(agent(husband).disposition.compersion, 2)","add(agent(husband).affect.arousal, 5)","add(agent(husband).affect.tension, -3)","add(agent(wife).affect.thrill, 3)","add(agent(wife).affect.guilt, -2)"],"contract":{"mustInclude":["He joins them, physically and without ceremony: his hands are on her, she turns between the two of them, and nobody is left on the outside of it. Show his gladness as part of the act rather than as an audience\u0027s verdict, and show all three of them in it."],"mustNot":["male-on-male contact between the two men","the husband watching from outside (that is stag.watches)","any humiliation of the husband","a discovery of an affair","her being left out of it"],"stopCondition":"Stop at the point all three of them are in the act and nobody is excluded.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":5},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
