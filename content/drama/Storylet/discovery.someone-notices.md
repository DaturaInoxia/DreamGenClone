---
kind: Storylet
entryId: discovery.someone-notices
scope: Global
title: Someone notices something
---

## Description
Her husband notices a sign and cannot un-notice it: how she is standing, who she was talking to, the flush that was there and is not. He says nothing yet.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-discovery/someone-notices)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).affect.tension \u003E= 0","strength":"1 \u002B agent(husband).affect.tension"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and exists(fact(\u0027observed-interaction\u0027, {a: husband, b: wife})) and agent(husband).disposition.perceptiveness >= 45 and agent(husband).disposition.attentiveness >= 45 and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife, source: \u0027discovery\u0027})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife})) and not exists(fact(\u0027hides-knows\u0027, {a: husband, b: wife})) and not exists(fact(\u0027watch-response\u0027, {a: husband}))","interest":"clamp(6 \u002B 14 * (agent(husband).affect.jealousy / 100) \u002B 10 * (agent(husband).affect.tension / 100) \u002B 8 * (agent(husband).need.validation / 100), 0, 34)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact(\u0027noticed\u0027, {a: husband, b: wife, source: \u0027discovery\u0027}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Her husband notices a sign and cannot un-notice it: a flush, a look that crossed the room, the way she is standing. He does not say anything yet; the beat is his attention going sharp and staying on her."],"mustNot":["physical contact between anyone","the other man in this beat\u0027s contact with her","undressing","any sexual act","an accusation made out loud"],"stopCondition":"Stop when he has noticed and kept it to himself.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
