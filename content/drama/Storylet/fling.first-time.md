---
kind: Storylet
entryId: fling.first-time
scope: Global
title: The Affair: The first time with him
---

## Description
The first time: what has been approached becomes what happens, and it is new for both of them. The contract enforces the first-time framing — the prose may not read as an established affair, because the theme is that nothing is established.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (fling focus act first-time)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty >= 0","strength":"1 + agent(wife).need.novelty"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"present(wife) and present(other) and together(wife, other) and not exists(fact(\u0027lovers-before\u0027, {a: wife, b: other})) and exists(fact(\u0027theme-ignited\u0027, {theme: \u0027fling\u0027})) and exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other})) and exists(fact(\u0027intimacy-step\u0027, {a: wife, b: other})) and not exists(fact(\u0027finish\u0027, {a: other}))","interest":"clamp(8 + 16 * (agent(wife).disposition.receptivity / 100) + 14 * (agent(wife).need.novelty / 100) + 10 * (agent(other).affect.arousal / 100), 0, 44)","tags":["agenda:intimacy","theme:fling"],"checks":[],"effects":["fact(\u0027intimacy-step\u0027, {a: wife, b: other, code: \u00272b\u0027, scene: world.scene.number}, channel: \u0027Private\u0027)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.arousal, 8)","add(agent(other).affect.arousal, 6)"],"contract":{"mustInclude":["The first time with this man: nothing between them has happened before tonight, so every discovery is new — she does not know his body and he does not know hers, and the beat must read as a first time and not as a return. Show the newness in the body and in what she has to learn."],"mustNot":["the way they always do it","as they always had","their usual","the familiar rhythm","again, as before","a practised routine","every time they do this","she knows exactly what he likes","the ease of longstanding lovers","they pick up where they left off"],"stopCondition":"Stop at the first time — do not carry the encounter past what a first time would reach.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":3,"max":4},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
