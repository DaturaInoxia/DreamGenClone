---
kind: Storylet
entryId: discovery.someone-notices.suspicious
scope: Global
title: Someone notices something, and starts watching
---

## Description
Her husband notices a sign and cannot un-notice it â€” and becomes a man watching. The suspicious register: his perceptiveness and his possessiveness are the reason the detail does not escape him.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act public-discovery/someone-notices.suspicious)

## Payload
```json
{"initiator":{"role":"husband","world":null},"intention":{"predicate":"agent(husband).disposition.perceptiveness \u003E= 0","strength":"1 \u002B agent(husband).disposition.perceptiveness"},"roles":[{"name":"husband","eligibility":"true","renders":true,"order":0},{"name":"wife","eligibility":"true","renders":true,"order":1}],"preconditions":"present(husband) and present(wife) and together(husband, wife) and exists(fact(\u0027observed-interaction\u0027, {a: husband, b: wife})) and agent(husband).disposition.perceptiveness >= 45 and agent(husband).disposition.attentiveness >= 45 and not exists(fact(\u0027noticed\u0027, {a: husband, b: wife, source: \u0027discovery\u0027})) and not exists(fact(\u0027encouragement-known\u0027, {a: husband, b: wife}))","interest":"clamp(6 \u002B 22 * (agent(husband).disposition.perceptiveness / 100) \u002B 14 * (agent(husband).affect.jealousy / 100), 0, 36)","tags":["agenda:watchful","branch:discovery"],"checks":[],"effects":["fact(\u0027noticed\u0027, {a: husband, b: wife, source: \u0027discovery\u0027}, channel: \u0027Public\u0027)","add(agent(husband).affect.tension, 1)"],"contract":{"mustInclude":["Her husband notices a sign and cannot un-notice it: a flush, a look that crossed the room, the way she is standing. The register is suspicious: he is a man who reads rooms and she is his, so the detail does not escape him and his attention closes on her like a hand. He does not say anything yet; the beat is the watching starting."],"mustNot":["physical contact between anyone","the other man in this beat\u0027s contact with her","undressing","any sexual act","an accusation made out loud"],"stopCondition":"Stop when he has noticed and started watching her.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":2,"max":3},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
