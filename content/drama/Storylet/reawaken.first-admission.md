---
kind: Storylet
entryId: reawaken.first-admission
scope: Global
title: The first admission of wanting
---

## Description
She says it, or says it nearly: out loud, to him or under her breath to herself, that she wants something here. The first time in the night it is in words.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act wife-reawakening/first-admission)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.intimacy \u003E= 0","strength":"1 \u002B agent(wife).need.intimacy"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and exists(fact(\u0027admired-detail\u0027, {a: other, b: wife})) and not exists(fact(\u0027desire-spoken\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 14 * (agent(wife).affect.arousal / 100) \u002B 12 * (agent(wife).affect.thrill / 100) \u002B 8 * (1 - agent(wife).disposition.boundaryFirmness / 100), 0, 36)","tags":["agenda:attention-seeking","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027desire-spoken\u0027, {a: wife, b: other}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["She admits it in words - to him, or half under her breath to herself - that she wants this, or wants him. It is the first time it is said out loud and the room does not hear it; nothing follows it but her own knowledge that she said it."],"mustNot":["physical contact between them","undressing","any sexual act","him answering with a demand"],"stopCondition":"Stop when the admission is out and she has heard herself say it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
