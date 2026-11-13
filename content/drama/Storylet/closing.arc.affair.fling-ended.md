---
kind: Storylet
entryId: closing.arc.affair.fling-ended
scope: Global
title: The fling ends
---

## Description
The fling runs its course and stops there; nothing is said and nothing continues.

## Source
- generated: B-193-DESIGN-SPEC.md (section 7.2 arc.affair:fling-ended)

## Payload
```json
{"initiator":{"role":null,"world":true},"intention":null,"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"true","interest":"1","tags":["content:closing","closing:fling-ended"],"checks":[],"effects":["move_to(\u0027other\u0027, \u0027wife\u0027)","move_to(\u0027husband\u0027, \u0027wife\u0027)"],"contract":{"mustInclude":["The fling runs its course and stops there; nothing is said and nothing continues."],"mustNot":[],"stopCondition":"Stop when the closing is told.","covertActions":[]},"tempo":"tempo.linger","duration":{"min":10,"max":20},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":5},"cooldown":{"minutes":null,"steps":1,"scope":"Storylet"},"milestones":[],"closesBasins":["arc.affair:fling-ended"]}
```
