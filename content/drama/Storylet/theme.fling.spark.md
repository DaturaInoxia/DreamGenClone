---
kind: Storylet
entryId: theme.fling.spark
scope: Global
title: The Fling: the first time with this man
---

## Description
The first time: nothing has happened between these two before tonight, so nothing here is practised. The theme's husband component is that he is present, absent or indifferent — he is not what makes it possible.

## Source
- generated: THE AFFAIR AND THE FLING (2026-11-23) (the family's spark; its two halves are the finalised formula in SparkFormulas)

## Payload
```json
{"initiator":{"role":"wife","world":null},"intention":{"predicate":"agent(wife).need.novelty \u003E= 0","strength":"agent(wife).need.novelty"},"roles":[{"name":"wife","eligibility":"true","renders":true,"order":0},{"name":"other","eligibility":"true","renders":true,"order":1},{"name":"husband","eligibility":"true","renders":true,"order":2}],"preconditions":"not exists(fact(\u0027lovers-before\u0027, {a: wife, b: other}))","interest":"7","tags":["agenda:pursue","content:theme","theme:fling"],"checks":[],"effects":[],"contract":{"mustInclude":["a man she has never been with: the first time, not a return","the novelty of him \u2014 she does not know what he is like"],"mustNot":[],"stopCondition":"Stop when the moment has passed.","covertActions":[]},"tempo":"tempo.steady","duration":{"min":15,"max":30},"gap":{"min":0,"max":0},"intensityBand":{"min":1,"max":3},"cooldown":{"minutes":null,"steps":3,"scope":"Storylet"},"milestones":[],"closesBasins":null,"themeClass":"scene-transforming","themeStage":"spark","themeCondition":"The husband is occupied, looking the other way, or not here yet \u2014 and this man is new."}
```
