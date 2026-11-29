---
kind: Storylet
entryId: reawaken.attention-lands
scope: Global
title: Attention that lands
---

## Description
The other man gives her his whole attention and holds it: he looks at her the way nobody in the room is looking at her, and she feels it land.

## Source
- generated: THEME-FOCUS-ACTS (2026-11-22) (theme focus act wife-reawakening/attention-lands)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003E= 0","strength":"1 \u002B agent(wife).need.attention"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}],"preconditions":"exists(fact(\u0027theme-ignited\u0027, {theme: \u0027wife-reawakening\u0027})) and present(wife) and present(other) and together(wife, other) and not exists(fact(\u0027attention-taken\u0027, {a: wife, b: other}))","interest":"clamp(6 \u002B 14 * (agent(wife).need.attention / 100) \u002B 10 * (agent(wife).affect.thrill / 100) \u002B 8 * (agent(other).need.intimacy / 100), 0, 34)","tags":["agenda:attention-seeking","theme:wife-reawakening"],"checks":[],"effects":["fact(\u0027attention-taken\u0027, {a: wife, b: other, what: \u0027held through the noise of the room\u0027}, channel: \u0027Public\u0027)","add(agent(wife).affect.thrill, 6)","add(agent(wife).affect.arousal, 2)"],"contract":{"mustInclude":["He gives her his whole attention and keeps it: he listens to what she actually said, he does not look past her at the room, and she notices that he is not looking anywhere else. It lands on her and she lets it."],"mustNot":["physical contact between them","undressing","any sexual act","him saying what he wants"],"stopCondition":"Stop when the attention has landed and she has felt it.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":5,"max":15},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":2},"cooldown":{"minutes":null,"steps":0,"scope":"Storylet"},"milestones":[],"closesBasins":null}
```
