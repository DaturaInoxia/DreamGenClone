---
kind: Storylet
entryId: wife.opportunity
scope: Global
title: Cross the house to him
---

## Description
A pre-advance, not an act: she crosses the house and joins him where he is, instead of waiting for him to come to her. Nothing is touched and the encounter does not open.

## Source
- generated: D-446 (2026-12-18, mirrored pre-advance parity for the advance/response model)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.attention \u003e= 0","strength":"1 + agent(wife).need.attention"},"preconditions":"not together(wife, other)","interest":"clamp(9 + 8 * (agent(wife).drive.pursuit / 100) + 5 * (agent(wife).disposition.assertiveness / 100) + 5 * (dyad(wife, other).attraction / 100), 0, 30)","tags":["agenda:opportunity","agenda:attention-seeking","content:flirt"],"checks":[],"effects":["move_to(\u0027wife\u0027, \u0027other\u0027)","fact(\u0027stepped-out\u0027, {a: wife}, channel: \u0027Public\u0027)"],"contract":{"mustInclude":["Cross the house and join him where he is, instead of waiting for him to come to her."],"mustNot":["a kiss","sexual contact","a confession of the affair","a discovery of the affair"],"stopCondition":"Stop when the moment has passed.","covertActions":[],"mustIncludeByRung":null},"tempo":"tempo.steady","duration":{"min":10,"max":25},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1}]}
```
